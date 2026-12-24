using System;

namespace SaatOyunu.Core
{
    /// <summary>Saat kulesi görevi (bkz. <see cref="ClockTower"/>).</summary>
    public sealed partial class ShopGame
    {
        public TowerState Tower => State.tower;

        /// <summary>Görev açılabilir mi: Nişantaşı'nda dükkân ve çalışan bir fabrika.</summary>
        public bool TowerUnlocked => Owns(Crafting.FabrikaDistrict) && SiteOpen(CraftSite.Fabrika);

        /// <summary>Bu sabah başkan dükkânda mı (teklif ya da açılış daveti)?</summary>
        public bool MayorVisitToday =>
            Phase == DayPhase.Morning && State.tower.visitDay == State.day &&
            (State.tower.Stage == TowerStage.None || State.tower.Stage == TowerStage.Offered || State.tower.Stage == TowerStage.Opening);

        /// <summary>Başkanın sözü.</summary>
        public string MayorLine =>
            State.tower.Stage == TowerStage.Opening
                ? "Usta, kule bitti! Meydan doldu taştı, herkes seni bekliyor. Kurdeleyi birlikte keselim."
                : ClockTower.FirstWords[State.tower.Stage == TowerStage.None ? 0 : 1];

        private void TowerMorning()
        {
            var t = State.tower;
            if (t.Done)
            {
                if (Property.IsSunday(State.day) && State.day > t.openedDay) AddReputation(ClockTower.SundayReputation);
                return;
            }
            if (t.Stage == TowerStage.Building && State.day >= t.readyDay)
            {
                t.stage = (int)TowerStage.Opening;
                t.visitDay = OtherMorningGuest ? State.day + 1 : State.day; // davet için dükkâna gelir
                AddNews("KULE BİTTİ", TowerName + " tamamlandı. Belediye başkanı seni açılışa çağırıyor.", false, "clock");
            }
            if (t.Stage == TowerStage.Casting && CastingReady)
                AddNewsOnce("ÇARKLAR SOĞUDU", "Kulenin çarkları ve çanı hazır. Haritadan meydana gidip makineyi kur.", "gear");

            if (t.Stage != TowerStage.None && t.Stage != TowerStage.Offered || !TowerUnlocked) return;
            if (t.visitDay <= 0) t.visitDay = State.day + ClockTower.FirstVisitWait;
            if (t.visitDay < State.day)
            {
                // Geçen sefer cevap almadan gitti: birkaç gün sonra yine uğrar.
                t.stage = (int)TowerStage.Offered;
                t.visitDay = State.day + ClockTower.VisitGap;
            }
            // Aynı sabah başka misafir varsa ertesi gün gelir.
            if (t.visitDay == State.day && OtherMorningGuest) t.visitDay++;
        }

        private bool OtherMorningGuest =>
            CollectorVisitToday || SeizureToday || OfferedOrder != null || MasterVisitToday || CompetitionToday || ShowToday || BrandToday || FilmOffer != null || BulkOffer != null;

        private void AddNewsOnce(string title, string body, string icon)
        {
            if (State.news.Exists(n => n.title == title)) return;
            AddNews(title, body, false, icon);
        }

        public string TowerName => string.IsNullOrEmpty(State.tower.name) ? ClockTower.DefaultName : State.tower.name;

        public ActionResult AcceptTower()
        {
            var t = State.tower;
            if (!MayorVisitToday || t.Stage == TowerStage.Opening) return ActionResult.Fail("Başkan şu an burada değil.");
            t.stage = (int)TowerStage.Design;
            t.visitDay = 0;
            AddNews("SAAT KULESİ GÖREVİ", "Meydan senin! Haritadan kule alanına git, kuleyi istediğin gibi tasarla. Acelesi yok, para yettikçe.", false, "clock");
            NotifyChanged();
            return ActionResult.Success("Anlaştınız! Kule alanı haritada: tasarıma oradan başla.");
        }

        /// <summary>"Sonra konuşalım": başkan birkaç gün sonra yine uğrar.</summary>
        public ActionResult PostponeTower()
        {
            var t = State.tower;
            if (!MayorVisitToday || t.Stage == TowerStage.Opening) return ActionResult.Fail("Başkan şu an burada değil.");
            t.stage = (int)TowerStage.Offered;
            t.visitDay = State.day + ClockTower.VisitGap;
            NotifyChanged();
            return ActionResult.Success(ClockTower.MayorName + ": \"Peki usta, birkaç güne yine uğrarım.\"");
        }

        // ------------------------------------------------------------------
        //  Tasarım
        // ------------------------------------------------------------------

        public ActionResult SetTowerPart(TowerPart part, int option)
        {
            var t = State.tower;
            if (t.Stage != TowerStage.Design) return ActionResult.Fail("Tasarım bitti, artık değişmez.");
            if (option < 0 || option >= ClockTower.Options[(int)part].Length) return ActionResult.Fail("Böyle bir seçenek yok.");
            t.choice[(int)part] = option;
            NotifyChanged();
            return ActionResult.Success();
        }

        public ActionResult SetTowerName(string name)
        {
            State.tower.name = ClockTower.CleanName(name);
            NotifyChanged();
            return ActionResult.Success();
        }

        public long TowerCost => ClockTower.Cost(State.tower.choice);

        /// <summary>Tasarımı onayla ve payını öde: fabrikada döküm başlar.</summary>
        public ActionResult ApproveTower()
        {
            var hours = CheckBusinessHours();
            if (!hours.Ok) return hours;
            var t = State.tower;
            if (t.Stage != TowerStage.Design) return ActionResult.Fail("Onaylanacak bir tasarım yok.");
            long cost = TowerCost;
            if (State.money < cost) return ActionResult.Fail("Payın " + Money.Format(cost) + ", kasada o kadar yok. Biriktir, belediye bekler.");
            PayTower(cost);
            t.stage = (int)TowerStage.Casting;
            NotifyChanged();
            return ActionResult.Success("Tasarım onaylandı! Belediye de payını ödedi. Sıra fabrikada: üç çark ve çan dökülecek.");
        }

        private void PayTower(long cost)
        {
            State.money -= cost;
            State.today.other -= cost;
            State.today.tower += cost;
            State.tower.spent += cost;
        }

        // ------------------------------------------------------------------
        //  Döküm
        // ------------------------------------------------------------------

        /// <summary>Bugün boş kalıp sayısı.</summary>
        public int MoldsLeft
        {
            get
            {
                int used = 0;
                for (int i = 0; i < ClockTower.CastCount; i++) if (State.tower.castDay[i] == State.day && State.tower.cast[i] > 0) used++;
                return Math.Max(0, ClockTower.MoldsPerDay - used);
            }
        }

        /// <summary>Parça soğudu mu (döküldüğünün ertesi günü)?</summary>
        public bool CastCool(int piece) => State.tower.cast[piece] > 0 && State.tower.castDay[piece] < State.day;

        /// <summary>Bütün parçalar döküldü ve soğudu: makine kurulabilir.</summary>
        public bool CastingReady
        {
            get
            {
                for (int i = 0; i < ClockTower.CastCount; i++) if (!CastCool(i)) return false;
                return true;
            }
        }

        public ActionResult CanCast(int piece)
        {
            var hours = CheckBusinessHours();
            if (!hours.Ok) return hours;
            var t = State.tower;
            if (t.Stage != TowerStage.Casting) return ActionResult.Fail("Şu an döküm yapılmıyor.");
            if (piece < 0 || piece >= ClockTower.CastCount) return ActionResult.Fail("Böyle bir parça yok.");
            if (t.cast[piece] >= 3) return ActionResult.Fail("Bu parça zaten kusursuz.");
            if (t.cast[piece] > 0 && t.castDay[piece] == State.day) return ActionResult.Fail("Parça soğuyor, beğenmezsen yarın yeniden dök.");
            if (MoldsLeft <= 0) return ActionResult.Fail("Bugünkü iki kalıp da dolu. Metal soğusun, yarın devam.");
            if (State.money < ClockTower.CastCosts[piece]) return ActionResult.Fail("Metal için " + Money.Format(ClockTower.CastCosts[piece]) + " lazım.");
            return ActionResult.Success();
        }

        /// <summary>Döküm bitti: yıldızı kaydet (metal parası ödenir). Yeniden dökümde iyi olan kalır.</summary>
        public ActionResult FinishCast(int piece, int stars)
        {
            var can = CanCast(piece);
            if (!can.Ok) return can;
            stars = Math.Max(1, Math.Min(3, stars));
            var t = State.tower;
            PayTower(ClockTower.CastCosts[piece]);
            bool better = stars > t.cast[piece];
            if (better) t.cast[piece] = stars;
            t.castDay[piece] = State.day;
            NotifyChanged();
            return ActionResult.Success(ClockTower.CastNames[piece] + (better ? " döküldü. Yarına soğur." : ": eskisi daha iyiydi, onu kullanacağız."));
        }

        /// <summary>Çarklar millere dizildi: meydanda inşaat başlar.</summary>
        public ActionResult FinishTowerMovement()
        {
            var hours = CheckBusinessHours();
            if (!hours.Ok) return hours;
            var t = State.tower;
            if (t.Stage != TowerStage.Casting || !CastingReady) return ActionResult.Fail("Önce bütün parçalar dökülüp soğumalı.");
            t.stage = (int)TowerStage.Building;
            int days = ClockTower.BuildDays(t.choice);
            t.readyDay = State.day + days;
            NotifyChanged();
            return ActionResult.Success("Makine tıkır tıkır! Kule meydanda yükseliyor, " + days + " güne biter.");
        }

        // ------------------------------------------------------------------
        //  Açılış
        // ------------------------------------------------------------------

        /// <summary>Kurdele kesilir: kule çalışmaya başlar.</summary>
        public ActionResult OpenTower()
        {
            var t = State.tower;
            if (t.Stage != TowerStage.Opening) return ActionResult.Fail("Kule henüz bitmedi.");
            t.stage = (int)TowerStage.Done;
            t.openedDay = State.day;
            t.visitDay = 0;
            int rep = ClockTower.OpeningReputation(t);
            AddReputation(rep);
            State.followers += 300;
            AddNews("KULE AÇILDI", TowerName + " artık şehrin kalbi! Makinen " + ClockTower.Accuracy(t.Stars) + ". İtibar +" + rep + ".", false, "clock");
            NotifyChanged();
            return ActionResult.Success("Kule çalıştı! İtibar +" + rep + ". Meydana gelenler dükkânına da uğrayacak (+" +
                                        ClockTower.ExtraCustomers + " müşteri / gün).");
        }

        /// <summary>Kulenin getirdiği günlük müşteri.</summary>
        public int TowerCustomers => State.tower.Done ? ClockTower.ExtraCustomers : 0;
    }
}
