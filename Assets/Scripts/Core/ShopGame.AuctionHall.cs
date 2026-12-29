using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Mezat salonu ve kendi müzayeden (bkz. <see cref="AuctionHall"/>).</summary>
    public sealed partial class ShopGame
    {
        private const int SaltHallLots = 18500;
        private const int SaltHallRivals = 18510; // + parça sırası
        private const int SaltOwnAuction = 18530;

        private OwnAuction _own;

        /// <summary>Salon bugün açık mı (pazar, mesai saatinde)?</summary>
        public bool HallOpen => Property.IsSunday(State.day) && Phase != DayPhase.Evening;

        /// <summary>Sıradaki mezat günü (bugün pazarsa bugün).</summary>
        public int NextHallDay
        {
            get
            {
                int d = State.day;
                while (!Property.IsSunday(d)) d++;
                return d;
            }
        }

        public IReadOnlyList<AuctionLot> HallLots => State.hallDay == State.day ? State.hallLots : new List<AuctionLot>();

        /// <summary>Salonda satılmayı bekleyen parça sayısı.</summary>
        public int HallLotsLeft
        {
            get { int n = 0; foreach (var l in HallLots) if (!l.Done) n++; return n; }
        }

        private void EnsureHallLots()
        {
            if (!Property.IsSunday(State.day) || State.hallDay == State.day) return;
            State.hallDay = State.day;
            State.hallLots = AuctionHall.Generate(Rng.For(State.seed, State.day, SaltHallLots), ActiveDistrict.TierWeights, MarketMaxTier);
            // Açılış fiyatı günün kuruyla
            foreach (var l in State.hallLots) l.startPrice = Math.Max(10, Money.RoundNice(l.startPrice * FxMultiplier(l.Model)));
        }

        /// <summary>Salondaki bir parçanın mezatını başlat (telefondakiyle aynı kurallar, rakipler daha bilgili).</summary>
        public ActionResult StartHallAuction(int index)
        {
            var hours = CheckBusinessHours();
            if (!hours.Ok) return hours;
            if (!HallOpen) return ActionResult.Fail("Salon pazar günleri açık.");
            if (index < 0 || index >= HallLots.Count) return ActionResult.Fail("Böyle bir parça yok.");
            var lot = State.hallLots[index];
            if (lot.Done) return ActionResult.Fail("Bu parça satıldı.");
            if (_own != null && !_own.Finished) return ActionResult.Fail("Önce kendi müzayedeni bitir.");
            if (_auction != null && !_auction.Finished)
            {
                if (_auction.Hall && _auction.LotIndex == index) return ActionResult.Success();
                return ActionResult.Fail("Önce süren mezatı bitir.");
            }

            var rng = Rng.For(State.seed, State.day, SaltHallRivals + index);
            bool star = lot.fame > 0;
            long max = Money.RoundNice(lot.MarketValue * FxMultiplier(lot.Model) * rng.NextRange(star ? 0.9 : 0.84, star ? 1.14 : 1.1));
            max = Margins.NotTooCheap(max, Money.RoundNice(lot.MarketValue * FxMultiplier(lot.Model)), lot.Model);
            var a = new AuctionSession(index, lot, rng, Math.Max(max, lot.startPrice), true);
            a.Rivals.AddRange(Auctions.MakeRivals(rng, a.RivalMax, lot.startPrice, true));
            a.Viewers = 40 + rng.NextInt(0, 35);
            var opener = a.Rivals.FindAll(r => r.Style != RivalStyle.SonSaniye);
            a.Add(rng.Pick(opener).Name, lot.startPrice, false);
            _auction = a;
            NotifyChanged();
            return ActionResult.Success();
        }

        // ------------------------------------------------------------------
        //  Kendi müzayeden
        // ------------------------------------------------------------------

        public OwnAuction OwnAuction => _own;

        /// <summary>Bir sonraki müzayedeye kaç gün var (0: beklemeye gerek yok)?</summary>
        public int OwnAuctionWait =>
            State.ownAuctionDay <= 0 ? 0 : Math.Max(0, State.ownAuctionDay + AuctionHall.OwnEveryDays - State.day);

        /// <summary>Bugün kendi müzayedeni düzenleyebilir misin (değilse nedeni)?</summary>
        public ActionResult CanHoldAuction()
        {
            if (State.reputation < AuctionHall.OwnReputation)
                return ActionResult.Fail("Salon müzayede için " + AuctionHall.OwnReputation + " itibar istiyor (senin: " + State.reputation + ").");
            if (!HallOpen) return ActionResult.Fail("Müzayede pazar günü yapılır.");
            if (OwnAuctionWait > 0) return ActionResult.Fail("Salon iki haftada bir sana ayrılıyor: " + OwnAuctionWait + " gün sonra.");
            if (_auction != null && !_auction.Finished) return ActionResult.Fail("Önce süren mezatı bitir.");
            if (OwnAuctionStock().Count < AuctionHall.OwnMin)
                return ActionResult.Fail("Vitrinde en az " + AuctionHall.OwnMin + " sağlam saat olmalı.");
            return ActionResult.Success();
        }

        /// <summary>Müzayedeye konabilecek saatler (bozuk, sahte olduğu bilinen ve aranan saat alınmaz), değerliler başta.</summary>
        public List<WatchItem> OwnAuctionStock()
        {
            var list = State.inventory.FindAll(w => !w.IsBroken && !w.KnownFake && !IsWanted(w) && !IsInNegotiation(w));
            list.Sort((a, b) => ValueToday(b).CompareTo(ValueToday(a)));
            return list;
        }

        /// <summary>Müzayedeyi başlat: seçilen saatler ucuzdan pahalıya kürsüye çıkar.</summary>
        public ActionResult StartOwnAuction(List<int> watchIds)
        {
            var can = CanHoldAuction();
            if (!can.Ok) return can;
            var stock = OwnAuctionStock();
            var picked = new List<WatchItem>();
            foreach (int id in watchIds ?? new List<int>())
            {
                var w = stock.Find(x => x.id == id);
                if (w != null && !picked.Contains(w)) picked.Add(w);
            }
            if (picked.Count < AuctionHall.OwnMin || picked.Count > AuctionHall.OwnMax)
                return ActionResult.Fail("Müzayede için " + AuctionHall.OwnMin + "-" + AuctionHall.OwnMax + " saat seç.");
            // Salonun ekspertizi taklidi kapıda yakalar.
            foreach (var w in picked)
                if (w.fake)
                {
                    w.fakeKnown = true;
                    AddReputation(-1);
                    NotifyChanged();
                    return ActionResult.Fail("Salonun eksperi " + w.Model.FullName + " için sahte dedi! O saat müzayedeye giremez.");
                }

            picked.Sort((a, b) => ValueToday(a).CompareTo(ValueToday(b)));
            var rng = Rng.For(State.seed, State.day, SaltOwnAuction);
            var auction = new OwnAuction(rng);
            // İtibarın salonu ısıtır (en fazla +%6)
            double crowd = 1.0 + Math.Min(0.06, Math.Max(0, State.reputation - AuctionHall.OwnReputation) / 20_000.0);
            foreach (var w in picked)
            {
                long value = ValueToday(w);
                var lot = new OwnLot
                {
                    WatchId = w.id,
                    Watch = w,
                    Value = value,
                    OpenPrice = Math.Max(10, Money.RoundNice(value * 0.5)),
                    Step = Math.Max(10, Money.RoundNice(value * 0.05)),
                };
                // Ortalaması değerinin ~%117'si: salon payı düşünce vitrin fiyatına yakın.
                lot.Max = Money.RoundNice(value * crowd * (0.88 + 0.29 * (rng.NextDouble() + rng.NextDouble())));
                auction.Lots.Add(lot);
            }
            var people = new List<HallPerson>(AuctionHall.People);
            while (auction.Crowd.Count < 6 && people.Count > 0)
            {
                int i = rng.NextInt(0, people.Count);
                auction.Crowd.Add(people[i]);
                people.RemoveAt(i);
            }
            State.ownAuctionDay = State.day;
            State.ownAuctions++;
            _own = auction;
            NotifyChanged();
            return ActionResult.Success();
        }

        /// <summary>Salonda bir tur: biri artırır, kimse artırmaz ya da öndeki vazgeçer.</summary>
        public OwnBeat OwnAuctionBeat()
        {
            var o = _own;
            var lot = o?.Current;
            if (lot == null || o.Finished || lot.Done) return OwnBeat.None;
            var rng = o.Rng;
            long next = lot.Bids.Count == 0 ? lot.OpenPrice : lot.Price + lot.Step;
            if (next <= lot.Max && rng.Chance(lot.Bids.Count == 0 ? 1.0 : 0.86))
            {
                int room = (int)Math.Min(4, (lot.Max - next) / Math.Max(1, lot.Step));
                int jump = room >= 2 && rng.Chance(0.3) ? rng.NextInt(1, room) : 0;
                string who;
                do who = rng.Pick(o.Crowd).Name; while (who == lot.Leader);
                lot.Bids.Add(new AuctionBid { Name = who, Amount = next + jump * lot.Step, Jump = 1 + jump });
                lot.Silence = 0;
                return OwnBeat.Bid;
            }
            lot.Silence++;
            if (lot.Silence > AuctionHall.SilenceRisk && lot.Bids.Count > 1 && rng.Chance(AuctionHall.WithdrawChance))
            {
                lot.Bids.RemoveAt(lot.Bids.Count - 1);
                lot.Max = Math.Min(lot.Max, lot.Price); // salon soğudu: bundan sonrası düşer
                lot.Silence = 1;
                return OwnBeat.Withdraw;
            }
            return OwnBeat.Silence;
        }

        /// <summary>Saatin hikâyesini anlat (parça başına bir kez): salon biraz daha ısınabilir.</summary>
        public ActionResult OwnAuctionStory()
        {
            var lot = _own?.Current;
            if (lot == null || lot.Done) return ActionResult.Fail("Kürsüde saat yok.");
            if (lot.StoryTold) return ActionResult.Fail("Hikâyesini zaten anlattın.");
            lot.StoryTold = true;
            double bonus = _own.Rng.NextRange(0.0, 0.1) + (lot.Watch.fame > 0 ? 0.05 : 0) + (lot.Watch.FullSetComplete ? 0.02 : 0);
            lot.Max += Money.RoundNice(lot.Value * bonus);
            lot.Silence = 0;
            return ActionResult.Success();
        }

        /// <summary>Çekici vur: öndeki teklife satılır, salon payını alır.</summary>
        public ActionResult OwnAuctionHammer()
        {
            var lot = _own?.Current;
            if (lot == null || lot.Done) return ActionResult.Fail("Kürsüde saat yok.");
            if (lot.Bids.Count == 0) return ActionResult.Fail("Henüz teklif yok.");
            var w = FindWatch(lot.WatchId);
            lot.Done = true;
            if (w == null) return ActionResult.Fail("Saat artık vitrinde değil.");
            long price = lot.Price;
            long share = Money.RoundNice(price * AuctionHall.HallShare);
            lot.Sold = true;
            lot.Net = price - share;
            long profit = lot.Net - w.purchasePrice;
            State.money += lot.Net;
            State.inventory.Remove(w);
            RecordSold(w);
            Garnish(lot.Net);
            State.ownAuctionTotal += price;
            State.today.sold++;
            State.today.revenue += lot.Net;
            State.today.profit += profit;
            State.stats.watchesSold++;
            State.stats.totalRevenue += lot.Net;
            State.stats.totalProfit += profit;
            if (lot.Net > State.stats.bestSale) State.stats.bestSale = lot.Net;
            if (price >= lot.Value) _own.Reputation++;
            NotifyChanged();
            return ActionResult.Success();
        }

        /// <summary>Saati geri çek: satılmaz, vitrinde kalır.</summary>
        public ActionResult OwnAuctionPass()
        {
            var lot = _own?.Current;
            if (lot == null || lot.Done) return ActionResult.Fail("Kürsüde saat yok.");
            lot.Done = true;
            NotifyChanged();
            return ActionResult.Success();
        }

        /// <summary>Sıradaki saate geç; hepsi bittiyse müzayede kapanır.</summary>
        public void OwnAuctionNext()
        {
            var o = _own;
            if (o == null || o.Finished) return;
            if (o.Current != null && !o.Current.Done) return;
            o.Index++;
            if (o.Index >= o.Lots.Count) FinishOwn();
            NotifyChanged();
        }

        private void FinishOwn()
        {
            var o = _own;
            if (o == null || o.Finished) return;
            foreach (var l in o.Lots) l.Done = true;
            o.Finished = true;
            if (o.SoldCount == 0) { o.Reputation = 0; return; }
            o.Reputation = Math.Min(8, o.Reputation + 2);
            AddReputation(o.Reputation);
        }

        /// <summary>Müzayede ekranını kapat (yarım kaldıysa kalan saatler satılmadan döner).</summary>
        public void OwnAuctionDismiss()
        {
            if (_own == null) return;
            FinishOwn();
            _own = null;
            NotifyChanged();
        }
    }
}
