using System;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Dedenin kayıp saati: defter (4. gün) → Rahmi Usta (3 gün sonra) → bit pazarında Kerem → fuarda Rüştü Bey →
    /// Zaman Mezat (2-4 gün sonra) → (kaçarsa alan kişiden pahalıya) → atölyede onarım → müze duvarı ve son.
    /// </summary>
    public sealed partial class ShopGame
    {
        private const int SaltHeirloom = 14000;

        public HeirloomStep HeirloomStage => (HeirloomStep)State.heirloomStep;

        public bool HeirloomStarted => HeirloomStage != HeirloomStep.None;

        public bool HeirloomDone => HeirloomStage == HeirloomStep.Done;

        /// <summary>Dedenin saati elinde mi (onarılıyor ya da onarıldı)?</summary>
        public WatchItem HeirloomWatch => State.heirloom;

        /// <summary>Mezat adımında saatin satışa çıkacağı gün (değilse 0).</summary>
        public int HeirloomAuctionDay => HeirloomStage == HeirloomStep.Auction ? State.heirloomDay : 0;

        /// <summary>Mezatı kaçırınca saati alan kişinin istediği fiyat.</summary>
        public long HeirloomOffer
        {
            get
            {
                if (State.heirloomOffer <= 0) State.heirloomOffer = Money.RoundNice(Heirloom.LotValue * Heirloom.BuyerPremium);
                return State.heirloomOffer;
            }
        }

        public string HeirloomBuyer => string.IsNullOrEmpty(State.heirloomBuyer) ? "bir koleksiyoner" : State.heirloomBuyer;

        /// <summary>Görevde şimdi ne yapılmalı (günlükte ve haberlerde gösterilir).</summary>
        public string HeirloomLead
        {
            get
            {
                switch (HeirloomStage)
                {
                    case HeirloomStep.Notebook:
                        return "Rahmi Usta'ya haber saldın. Birkaç gün içinde dükkâna uğrar.";
                    case HeirloomStep.Flea:
                        return FleaOpen
                            ? "Bit pazarı bugün açık: Kerem'in tezgâhına git, dedenin saatini sor."
                            : "Bit pazarı her ayın 7'si ve 28'i kurulur (sıradaki: " + Calendar.DateText(NextFleaDay) + "). Kerem'e sor.";
                    case HeirloomStep.Fair:
                        return FairOpen
                            ? "Saat fuarı bugün açık: Koleksiyoner Masası'nda Rüştü Bey'e sor."
                            : "Saat fuarı açılınca (" + Calendar.DateText(NextFairDay) + ") Koleksiyoner Masası'nda Rüştü Bey'e sor.";
                    case HeirloomStep.Auction:
                        return State.heirloomDay == State.day
                            ? "Dedenin saati bugün Zaman Mezat'ta! Telefondan mezatı aç."
                            : "Dedenin saati " + Calendar.DateText(State.heirloomDay) + " (" + Calendar.Relative(State.heirloomDay, State.day) +
                              ") Zaman Mezat'ta satışa çıkıyor. Para biriktir, o gün telefondan mezatı aç.";
                    case HeirloomStep.Buyer:
                        return HeirloomBuyer + " saati " + Money.Format(HeirloomOffer) + "'ye geri vermeye razı. Zaman Mezat'tan satın al.";
                    case HeirloomStep.Repair:
                        return HeirloomRepairLead();
                    case HeirloomStep.Done:
                        return "Saat müze duvarının başköşesinde. Hikâye tamam!";
                    default:
                        return "";
                }
            }
        }

        private string HeirloomRepairLead()
        {
            var w = State.heirloom;
            if (w == null) return "";
            if (w.defects == 0) return "Saat hazır.";
            string text = "Vitrin'deki DEDENİN SAATİ kartından bakıma al: " + Repairs.Names(w.defects).ToLowerInvariant() + ".";
            foreach (var r in Repairs.All)
            {
                if (!w.HasDefect(r.Defect) || CanDoRepair(r.Defect)) continue;
                var tool = Repairs.ToolFor(r.Defect);
                text += " " + r.Name + " için " + tool.Name + " gerekir" +
                        (ToolUnlocked(tool) ? " (toptancıda satışta)." : " (önce " + ToolNeedText(tool) + ").");
            }
            return text;
        }

        private int NextFleaDay
        {
            get
            {
                for (int d = State.day; d < State.day + Calendar.MonthLength + 1; d++)
                    if (Calendar.IsFleaMarketDay(d) && (d > State.day || Phase != DayPhase.Evening)) return d;
                return State.day;
            }
        }

        private int NextFairDay
        {
            get
            {
                for (int d = State.day; d < State.day + Calendar.MonthLength * 2; d++)
                    if (Calendar.IsFairDay(State.seed, d) && (d > State.day || Phase != DayPhase.Evening)) return d;
                return State.day;
            }
        }

        // =====================================================================
        //  Sabah
        // =====================================================================

        /// <summary>Yeni gün: defter bulunur, Rahmi Usta uğrar, mezat günü hatırlatılır, kaçan mezat alıcıya geçer.</summary>
        private void HeirloomMorning()
        {
            switch (HeirloomStage)
            {
                case HeirloomStep.None:
                    if (State.day < Heirloom.NotebookDay) return;
                    State.heirloomStep = (int)HeirloomStep.Notebook;
                    State.heirloomDay = State.day;
                    AddNews(Heirloom.NotebookTitle, Heirloom.NotebookBody, false, "doc");
                    break;
                case HeirloomStep.Notebook:
                    if (State.day < State.heirloomDay + Heirloom.RahmiDelay) return;
                    State.heirloomStep = (int)HeirloomStep.Flea;
                    State.heirloomDay = State.day;
                    AddNews(Heirloom.RahmiTitle, Heirloom.RahmiBody, false, "people");
                    break;
                case HeirloomStep.Auction:
                    if (State.day == State.heirloomDay) AddNews("DEDENİN SAATİ MEZATTA", Heirloom.AuctionNewsBody, false, "gavel");
                    else if (State.day > State.heirloomDay) MissHeirloomAuction(null, 0);
                    break;
            }
        }

        /// <summary>Mezat kaçtı: saati alan kişi onu sana daha pahalıya verir.</summary>
        private void MissHeirloomAuction(string winner, long finalPrice)
        {
            if (HeirloomStage != HeirloomStep.Auction) return;
            var rng = Rng.For(State.seed, State.heirloomDay, SaltHeirloom + 1);
            State.heirloomBuyer = !string.IsNullOrEmpty(winner) && winner != Auctions.PlayerName ? winner : rng.Pick(Auctions.Nicknames);
            long value = Heirloom.LotValue;
            State.heirloomOffer = Money.RoundNice(Math.Max(value * Heirloom.BuyerPremium, finalPrice * 1.25));
            State.heirloomStep = (int)HeirloomStep.Buyer;
            AddNews("DEDENİN SAATİ BAŞKASINDA", Heirloom.BuyerBody(HeirloomBuyer, State.heirloomOffer), true, "gavel");
        }

        // =====================================================================
        //  Bit pazarı ve fuar
        // =====================================================================

        /// <summary>Bit pazarında Kerem'e sorulabilir mi?</summary>
        public bool CanAskAtFlea => HeirloomStage == HeirloomStep.Flea && FleaOpen && Phase != DayPhase.Evening;

        public ActionResult AskAtFlea()
        {
            if (HeirloomStage != HeirloomStep.Flea) return ActionResult.Fail("Kerem'e soracak bir şeyin yok.");
            var hours = CheckBusinessHours();
            if (!hours.Ok) return hours;
            if (!FleaOpen) return ActionResult.Fail("Bit pazarı bugün kurulmadı.");
            State.heirloomStep = (int)HeirloomStep.Fair;
            State.heirloomDay = State.day;
            NotifyChanged();
            return ActionResult.Success(Heirloom.FleaAnswer);
        }

        /// <summary>Fuarda Rüştü Bey'e sorulabilir mi?</summary>
        public bool CanAskAtFair => HeirloomStage == HeirloomStep.Fair && FairOpen && Phase != DayPhase.Evening;

        public ActionResult AskAtFair()
        {
            if (HeirloomStage != HeirloomStep.Fair) return ActionResult.Fail("Rüştü Bey'e soracak bir şeyin yok.");
            var hours = CheckBusinessHours();
            if (!hours.Ok) return hours;
            if (!FairOpen) return ActionResult.Fail("Fuar bugün açık değil.");
            var rng = Rng.For(State.seed, State.day, SaltHeirloom);
            State.heirloomStep = (int)HeirloomStep.Auction;
            State.heirloomDay = State.day + rng.NextInt(Heirloom.AuctionDelayMin, Heirloom.AuctionDelayMax + 1);
            NotifyChanged();
            return ActionResult.Success(Heirloom.FairAnswer(State.heirloomDay));
        }

        // =====================================================================
        //  Mezat
        // =====================================================================

        /// <summary>Mezat günü dedenin saati de lotlar arasına girer.</summary>
        private void AddHeirloomLot()
        {
            if (HeirloomStage != HeirloomStep.Auction || State.day != State.heirloomDay) return;
            if (State.auctionLots.Exists(l => l.heirloom)) return;
            var rng = Rng.For(State.seed, State.day, SaltHeirloom + 2);
            State.auctionLots.Insert(0, new AuctionLot
            {
                modelId = Heirloom.ModelId,
                condition = (int)Heirloom.Condition,
                defects = Heirloom.Defects,
                startPrice = Math.Max(10, Money.RoundNice(Heirloom.LotValue * Heirloom.StartRate)),
                seller = rng.NextInt(0, Auctions.Nicknames.Length),
                heirloom = true,
            });
        }

        /// <summary>Dedenin saatine teklif verebilir mi? (Vitrine girmez: yalnızca para yetmeli.)</summary>
        public ActionResult CanAffordHeirloom(long price) =>
            State.money < price ? ActionResult.Fail("Kasada yeterli para yok.") : ActionResult.Success();

        /// <summary>Mezatı kazandın: saat vitrine değil, atölyene gelir.</summary>
        private ActionResult WinHeirloom(AuctionSession a, AuctionLot lot, long price)
        {
            State.money -= price;
            State.today.spent += price;
            GiveHeirloom(price);
            lot.result = 1;
            lot.finalPrice = price;
            lot.winner = Auctions.PlayerName;
            a.PlayerWon = true;
            a.ResultText = "Dedenin saati " + Money.Format(price) + "'ye senin! Atölyene gönderildi.";
            NotifyChanged();
            return ActionResult.Success(a.ResultText);
        }

        /// <summary>Mezatı başkası kazandı: saati alan kişi sana daha pahalıya teklif eder.</summary>
        private void LoseHeirloomLot(AuctionLot lot) => MissHeirloomAuction(lot.winner, lot.finalPrice);

        private void GiveHeirloom(long price)
        {
            var w = Heirloom.MakeWatch(State.day, price);
            w.id = State.nextWatchId++;
            State.heirloom = w;
            State.heirloomStep = (int)HeirloomStep.Repair;
            State.heirloomDay = State.day;
            State.heirloomEndingSeen = false;
        }

        /// <summary>Mezatı kaçırdın: saati alan kişiden geri satın al.</summary>
        public ActionResult BuyHeirloomFromBuyer()
        {
            if (HeirloomStage != HeirloomStep.Buyer) return ActionResult.Fail("Saati satan biri yok.");
            var hours = CheckBusinessHours();
            if (!hours.Ok) return hours;
            long price = HeirloomOffer;
            if (State.money < price) return ActionResult.Fail("Kasada yeterli para yok (" + Money.Format(price) + ").");
            State.money -= price;
            State.today.spent += price;
            GiveHeirloom(price);
            NotifyChanged();
            return ActionResult.Success(Heirloom.WonText);
        }

        // =====================================================================
        //  Onarım ve son
        // =====================================================================

        /// <summary>Atölyede dedenin saatine bakım yapıldı: bütün kusurlar gidince görev biter.</summary>
        private void HeirloomRepaired()
        {
            var w = State.heirloom;
            if (w == null || HeirloomStage != HeirloomStep.Repair || w.defects != 0) return;
            State.heirloomStep = (int)HeirloomStep.Done;
            State.heirloomDay = State.day;
            State.heirloomEndingSeen = false;
            AddReputation(Heirloom.Reputation);
            AddNews(Heirloom.DoneTitle, Heirloom.DoneBody, false, "museum");
        }

        /// <summary>Son kartı henüz gösterilmedi mi?</summary>
        public bool HeirloomEndingPending => HeirloomDone && !State.heirloomEndingSeen;

        public void MarkHeirloomEndingSeen()
        {
            if (State.heirloomEndingSeen) return;
            State.heirloomEndingSeen = true;
            NotifyChanged();
        }
    }
}
