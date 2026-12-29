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
                ? "Usta, kule bitti! Meydan doldu taştı, herkes seni bekliyor. Örtüyü sen indireceksin!"
                : ClockTower.FirstWords[State.tower.Stage == TowerStage.None ? 0 : 1];

        private void TowerMorning()
        {
            var t = State.tower;
            if (t.Done)
            {
                if (Property.IsSunday(State.day) && State.day > t.openedDay) AddReputation(ClockTower.SundayReputation);
                return;
            }
            if (TowerJobReady(TowerJob.Insaat) && t.readyDay == State.day)
                AddNews("VİNÇ MEYDANDA", "Taşlar yığıldı, işçiler hazır. Haritadan meydana git, kuleyi kat kat diz.", false, "clock");
            if (t.Stage == TowerStage.Building && t.StarsOf(TowerJob.Makine) > 0 && State.day >= t.readyDay)
            {
                t.stage = (int)TowerStage.Opening;
                t.visitDay = OtherMorningGuest ? State.day + 1 : State.day; // davet için dükkâna gelir
                AddNews("KULE BİTTİ", TowerName + " tamamlandı. Belediye başkanı seni açılışa çağırıyor.", false, "clock");
            }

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

        public string TowerName => string.IsNullOrEmpty(State.tower.name) ? ClockTower.DefaultName : State.tower.name;

        public ActionResult AcceptTower()
        {
            var t = State.tower;
            if (!MayorVisitToday || t.Stage == TowerStage.Opening) return ActionResult.Fail("Başkan şu an burada değil.");
            t.stage = (int)TowerStage.Design;
            t.flow = 1;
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

        /// <summary>Tasarımı onayla ve payını öde: atölyede çan ve kadran işi başlar.</summary>
        public ActionResult ApproveTower()
        {
            var hours = CheckBusinessHours();
            if (!hours.Ok) return hours;
            var t = State.tower;
            if (t.Stage != TowerStage.Design) return ActionResult.Fail("Onaylanacak bir tasarım yok.");
            long cost = TowerCost;
            if (State.money < cost) return ActionResult.Fail("Payın " + Money.Format(cost) + ", kasada o kadar yok. Biriktir, belediye bekler.");
            State.money -= cost;
            State.today.other -= cost;
            State.today.tower += cost;
            t.spent += cost;
            t.stage = (int)TowerStage.Casting;
            NotifyChanged();
            return ActionResult.Success("Tasarım onaylandı! Belediye de payını ödedi. Sıra sende: çanı dök, kadranı birleştir.");
        }

        /// <summary>Kendi besten (melodi silindirindeki pimler).</summary>
        public ActionResult SetTowerTune(string tune)
        {
            State.tower.tune = ClockTower.CleanTune(tune);
            NotifyChanged();
            return ActionResult.Success();
        }

        /// <summary>Bitmiş kuleyi yeniden süsle: yalnız ClockTower.Decor bölümleri değişir, değişenlerin parası ödenir.</summary>
        public ActionResult RedecorateTower(int[] wanted)
        {
            var hours = CheckBusinessHours();
            if (!hours.Ok) return hours;
            var t = State.tower;
            if (!t.Done) return ActionResult.Fail("Önce kulenin açılışı yapılmalı.");
            if (wanted == null || wanted.Length != ClockTower.PartCount) return ActionResult.Fail("Böyle bir tasarım yok.");
            foreach (var part in ClockTower.Decor)
                if (wanted[(int)part] < 0 || wanted[(int)part] >= ClockTower.Options[(int)part].Length) return ActionResult.Fail("Böyle bir seçenek yok.");
            long cost = ClockTower.RedoCost(t.choice, wanted);
            if (State.money < cost) return ActionResult.Fail("Payın " + Money.Format(cost) + ", kasada o kadar yok.");
            State.money -= cost;
            State.today.other -= cost;
            State.today.tower += cost;
            t.spent += cost;
            foreach (var part in ClockTower.Decor) t.choice[(int)part] = wanted[(int)part];
            NotifyChanged();
            return ActionResult.Success(cost > 0 ? "Kule yeni süsleriyle meydanda!" : "Kule yenilendi.");
        }

        // ------------------------------------------------------------------
        //  İşler: çan, kadran, inşaat, makine
        // ------------------------------------------------------------------

        /// <summary>Bu iş şimdi yapılabilir mi? Çan ve kadran istediğin sırayla; vinç ertesi gün gelir; makine inşaattan hemen sonra.</summary>
        public bool TowerJobReady(TowerJob job)
        {
            var t = State.tower;
            if (t.StarsOf(job) > 0) return false;
            if (job == TowerJob.Can || job == TowerJob.Kadran) return t.Stage == TowerStage.Casting;
            if (t.Stage != TowerStage.Building) return false;
            return job == TowerJob.Insaat ? State.day >= t.readyDay : t.StarsOf(TowerJob.Insaat) > 0;
        }

        /// <summary>Oyuncuyu bekleyen bir kule işi var mı?</summary>
        public bool TowerWork
        {
            get
            {
                for (int i = 0; i < ClockTower.JobCount; i++) if (TowerJobReady((TowerJob)i)) return true;
                return false;
            }
        }

        public ActionResult CanDoTowerJob(TowerJob job)
        {
            var hours = CheckBusinessHours();
            if (!hours.Ok) return hours;
            if (TowerJobReady(job)) return ActionResult.Success();
            return ActionResult.Fail(State.tower.StarsOf(job) > 0 ? "Bu iş tamam." : job == TowerJob.Insaat ? "Vinç yarın sabah geliyor." : "Sırası henüz gelmedi.");
        }

        /// <summary>İş bitti: yıldızı kaydet. Çan ve kadran tamamsa ertesi gün vinç gelir; makine kurulduysa ertesi gün açılış.</summary>
        public ActionResult FinishTowerJob(TowerJob job, int stars)
        {
            var can = CanDoTowerJob(job);
            if (!can.Ok) return can;
            var t = State.tower;
            t.cast[(int)job] = Math.Max(1, Math.Min(3, stars));
            string message;
            if (job == TowerJob.Insaat) message = "Kule dikildi! Şimdi içine gir, makinesini kur.";
            else if (job == TowerJob.Makine)
            {
                t.readyDay = State.day + 1;
                message = "Makine tıkır tıkır! Kulenin üstü örtüldü, yarın açılış var.";
            }
            else if (t.StarsOf(TowerJob.Can) > 0 && t.StarsOf(TowerJob.Kadran) > 0)
            {
                t.stage = (int)TowerStage.Building;
                t.readyDay = State.day + 1;
                message = "Çan da kadran da hazır! Vinç yarın sabah meydanda.";
            }
            else message = job == TowerJob.Can ? "Çan döküldü, sesi pek güzel. Sıra kadranda." : "Kadran hazır. Sıra çanda.";
            NotifyChanged();
            return ActionResult.Success(message);
        }

        // ------------------------------------------------------------------
        //  Açılış
        // ------------------------------------------------------------------

        /// <summary>Örtü iner: kule çalışmaya başlar.</summary>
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
