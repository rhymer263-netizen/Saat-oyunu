using System;
using System.Collections.Generic;
using System.Linq;
using SaatOyunu.Core;

namespace SaatOyunu.Tests
{
    /// <summary>Şehir mekanikleri: Saatgram'da mesajla ticaret, film seti, toplu sipariş, mezat salonu, saat kulesi.</summary>
    public static partial class Program
    {
        private static WatchItem GiveWatch(ShopGame g, string model, WatchCondition c = WatchCondition.CokIyi, bool fake = false)
        {
            var w = new WatchItem
            {
                id = g.State.nextWatchId++, modelId = model, condition = (int)c, fake = fake, acquiredDay = g.State.day,
                fakeTells = fake ? 7 : 0,
            };
            w.purchasePrice = Math.Max(10, w.MarketValue / 2);
            w.listPrice = Math.Max(20, w.MarketValue);
            g.State.inventory.Add(w);
            return w;
        }

        /// <summary>Gelen herkesi reddederek günü geçir.</summary>
        private static void PassDay(ShopGame g)
        {
            g.StartDay();
            int guard = 0;
            while (g.Phase == DayPhase.Open && guard++ < 500)
            {
                if (g.PendingChase != null) g.FinishChase(true);
                var n = g.Current;
                if (n != null && n.IsOpen) { if (!g.Reject().Ok && !g.ReturnServiceUnfinished().Ok) g.TakeBackWatch(); }
                else if (!g.NextCustomer().Ok) break;
            }
            if (g.Phase == DayPhase.Open) g.CloseDay();
            g.AdvanceToNextDay();
        }

        private static void TestSocialTrade()
        {
            var model = Catalog.ModelsOfTier(WatchTier.OrtaSegment)[0].Id;
            int buyers = 0, listings = 0, days = 0, sold = 0, fakeListings = 0, hiding = 0, talks = 0, refunds = 0;
            bool priceOk = true, limitOk = true, moneyOk = true, dead = true, arriveOk = true;
            for (int seed = 1; seed <= 30; seed++)
            {
                var g = ShopGame.NewGame(seed * 313);
                g.DebugAddMoney(5_000_000);
                g.DebugAddReputation(500);
                if (seed % 2 == 0) { g.RentShop("carsi"); g.RentShop("kadikoy"); g.RentShop("bagdat"); g.SwitchActiveShop(g.IndexOfShop("bagdat")); }
                var keep = GiveWatch(g, model);
                for (int d = 0; d < 30; d++)
                {
                    days++;
                    if (g.FindWatch(keep.id) == null) keep = GiveWatch(g, model);
                    if (g.State.posts.All(p => p.day != g.State.day)) g.PostWatch(keep.id);
                    foreach (var deal in g.State.socialDeals.Where(x => x.day == g.State.day && !x.IsBuy && x.Talking).ToList())
                    {
                        buyers++;
                        long value = g.ValueToday(keep);
                        if (deal.watchId != keep.id || deal.price > value * 1.02 || deal.price < value * 0.8) priceOk = false;
                        long before = g.State.money, first = deal.price;
                        while (deal.Talking)
                        {
                            var prices = g.SocialPrices(deal);
                            if (prices.Count == 0 || prices.Any(p => p <= deal.price)) { limitOk = false; break; }
                            if (!g.CounterSocial(deal.id, prices[0]).Ok) break;
                            talks++;
                            if (deal.price > deal.limit) limitOk = false;
                        }
                        if (deal.Status == SocialDealStatus.Done)
                        {
                            sold++;
                            if (g.State.money != before + deal.agreed || deal.agreed < first || g.FindWatch(keep.id) != null) moneyOk = false;
                        }
                        else if (deal.Status != SocialDealStatus.Dead || g.State.money != before) dead = false;
                    }
                    while (g.State.inventory.Count > g.DisplayCapacity - 2) g.State.inventory.RemoveAt(g.State.inventory.FindIndex(x => x != keep));
                    var l = g.SocialListing;
                    if (l != null && l.day == g.State.day)
                    {
                        listings++;
                        if (l.watch.fake) fakeListings++;
                        if (l.hides) hiding++;
                        long before = g.State.money;
                        if (!g.MessageSeller(l.id).Ok || !l.Talking) arriveOk = false;
                        g.AskSeller(l.id, SocialAsk.Kadran);
                        g.AskSeller(l.id, SocialAsk.Seri);
                        if (l.Last.mine || !l.Asked(SocialAsk.Kadran) || g.AskSeller(l.id, SocialAsk.Kadran).Ok) arriveOk = false;
                        if (d % 2 == 0)
                        {
                            long price = l.price;
                            if (!g.AcceptSocial(l.id).Ok || g.State.money != before - price || l.Status != SocialDealStatus.Shipping) arriveOk = false;
                            int stock = g.State.inventory.Count;
                            var r = Reload(g);
                            PassDay(r);
                            var got = r.FindWatch(r.FindSocialDeal(l.id).watchId);
                            if (got == null || got.purchasePrice != price || got.modelId != l.modelId) arriveOk = false;
                        }
                        else if (!g.DeclineSocial(l.id).Ok || g.State.money != before) arriveOk = false;
                    }
                    PassDay(g);
                }
            }
            Check(buyers >= 60 && buyers <= 150, "Talip seyrek çıkar: " + buyers + " / " + days + " gün");
            Check(listings >= 60 && listings <= 140, "Satılık gönderi seyrek: " + listings + " / " + days + " gün");
            Check(priceOk, "Talibin ilk fiyatı değere yakın");
            Check(limitOk, "Talip sınırını aşmaz, öneriler hep yukarı");
            Check(moneyOk && sold > buyers / 5, "Mesajla satış parayı ve saati doğru taşır: " + sold);
            Check(dead, "Anlaşma olmazsa konuşma biter");
            Check(arriveOk, "Alış: mesaj, soru, kurye");
            Check(hiding > listings / 8 && hiding < listings * 6 / 10 && fakeListings > 0 && fakeListings < listings / 3, "Dürüst / saklayan / sahte dağılımı: " + hiding + ", " + fakeListings);

            // Sahte satarsan çoğu geri döner
            for (int seed = 1; seed <= 40; seed++)
            {
                var g = ShopGame.NewGame(seed * 71);
                var brand = Catalog.Models.First(m => Fakes.CanBeFaked(m) && (int)m.Tier <= 3);
                var w = GiveWatch(g, brand.Id, WatchCondition.CokIyi, true);
                var deal = new SocialDeal
                {
                    id = g.State.nextSocialId++, status = (int)SocialDealStatus.Open, day = g.State.day, who = "test", modelId = w.modelId, watchId = w.id,
                    price = 5000, limit = 6000, patience = 3,
                };
                g.State.socialDeals.Add(deal);
                g.AcceptSocial(deal.id);
                if (deal.Status == SocialDealStatus.Done) continue;
                PassDay(g);
                PassDay(g);
                if (g.State.inventory.Any(x => x.id == w.id && x.KnownFake) && deal.Status == SocialDealStatus.Done) refunds++;
            }
            Check(refunds >= 20 && refunds < 40, "Sahte satılan saat çoğu zaman iade edilir: " + refunds);

            // Saat bu arada satıldıysa konuşma kapanır
            var s = ShopGame.NewGame(5);
            var sw = GiveWatch(s, model);
            var sd = new SocialDeal { id = 1, status = (int)SocialDealStatus.Open, day = 1, who = "x", modelId = model, watchId = sw.id, price = 100, limit = 120, patience = 3 };
            s.State.socialDeals.Add(sd);
            s.State.inventory.Remove(sw);
            Check(!s.AcceptSocial(1).Ok && sd.Status == SocialDealStatus.Dead, "Satılan saate mesajla alıcı kapanır");
        }

        private static void TestFilmSets()
        {
            int offers = 0, hits = 0, scratched = 0, lost = 0, done = 0, days = 0;
            bool feeOk = true, backOk = true, one = true;
            for (int seed = 1; seed <= 60; seed++)
            {
                var g = ShopGame.NewGame(seed * 97);
                g.DebugAddMoney(1_000_000);
                g.DebugAddReputation(100);
                for (int d = 0; d < 60; d++)
                {
                    days++;
                    while (g.State.inventory.Count < 3) GiveWatch(g, Catalog.ModelsOfTier(WatchTier.OrtaSegment)[g.State.inventory.Count].Id);
                    var j = g.FilmOffer;
                    if (j != null)
                    {
                        offers++;
                        if (g.State.day < FilmSets.FirstDay) one = false;
                        var c = g.FilmCandidates(j);
                        if (c.Count == 0) { one = false; continue; }
                        var w = c[0];
                        long fee = g.FilmFee(j, w), before = g.State.money, value = g.ValueToday(w);
                        if (!g.RentToFilm(w.id).Ok || g.State.money != before + fee || g.FindWatch(w.id) != null || fee < value * 0.05 || fee > value * 0.15) feeOk = false;
                        if (g.FilmOffer != null || g.FilmAway != j) one = false;
                        var r = Reload(g);
                        for (int k = 0; k < j.days; k++) PassDay(r);
                        var rj = r.State.films.Find(x => x.day == j.day);
                        done++;
                        var back = r.FindWatch(w.id);
                        if (rj.Status == FilmStatus.Lost) { lost++; if (back != null || rj.extra < value) backOk = false; }
                        else
                        {
                            if (back == null) { backOk = false; continue; }
                            if (rj.hit) { hits++; if (back.fame < FilmSets.FameMin || string.IsNullOrEmpty(back.fameNote)) backOk = false; }
                            if (rj.scratched) { scratched++; if (!back.HasDefect(WatchDefect.Cizik)) backOk = false; }
                            if (rj.hit && !rj.scratched && back.fame <= 0) backOk = false;
                        }
                    }
                    PassDay(g);
                }
            }
            Check(offers >= 60 && offers <= 160, "Film seti nadir gelir: " + offers + " / " + days + " gün");
            Check(feeOk, "Kira peşin ve değere orantılı");
            Check(one, "Aynı anda tek saat kirada, her teklifte uygun saat var");
            Check(backOk, "Saat setten döner ya da bedeli ödenir");
            Check(hits > done / 5 && hits < done * 6 / 10 && scratched > 0 && lost < done / 6, "Tutan " + hits + ", çizik " + scratched + ", kayıp " + lost + " / " + done);
            Check(WatchItem.WithFame(1000, 20) == 1200 && WatchItem.WithFame(1000, 400) == 1400 && WatchItem.WithFame(1000, 0) == 1000, "Ünlü saatin değeri");
        }

        private static ShopGame CraftGame(int seed, bool factory)
        {
            var g = ShopGame.NewGame(seed);
            g.DebugAddMoney(500_000_000);
            g.DebugAddReputation(1000);
            foreach (var id in factory ? new[] { "carsi", "kadikoy", "bagdat", "nisantasi" } : new[] { "carsi", "kadikoy", "bagdat" })
                Check(g.RentShop(id).Ok, "Semt açıldı " + id);
            Check(g.OpenSite(CraftSite.Atolye).Ok, "Atölye açıldı");
            if (factory) Check(g.OpenSite(CraftSite.Fabrika).Ok, "Fabrika açıldı");
            return g;
        }

        private static string[] CheapParts(ShopGame g)
        {
            foreach (var id in WatchParts.Donors) if (!g.State.soldModels.Contains(id)) g.State.soldModels.Add(id);
            var donor = WatchParts.Donors.Select(Catalog.Get).Where(m => g.CanBuyPart(m) && m.Tier <= WatchTier.Ekonomik).OrderBy(m => m.BasePrice).First();
            return Enumerable.Repeat(donor.Id, Crafting.PartCount).ToArray();
        }

        private static void TestBulkOrders()
        {
            int offers = 0, delivered = 0, failed = 0;
            bool early = false, countOk = true, moneyOk = true, failOk = true;
            for (int seed = 1; seed <= 12; seed++)
            {
                bool factory = seed % 2 == 0;
                var g = CraftGame(seed * 41, factory);
                var site = factory ? CraftSite.Fabrika : CraftSite.Atolye;
                g.OrderCraft(site, CheapParts(g), 2);
                int opened = g.State.day;
                bool take = seed % 3 != 0;
                for (int d = 0; d < 60; d++)
                {
                    var o = g.BulkOffer;
                    if (o != null)
                    {
                        offers++;
                        if (g.State.day < opened + BulkOrders.AfterOpenDays) early = true;
                        if (o.count < BulkOrders.MinCount || o.count > BulkOrders.MaxCount || o.Total <= 0 || o.deposit >= o.Total) countOk = false;
                        long before = g.State.money;
                        g.AcceptBulk();
                        if (g.State.money != before + o.deposit || g.ActiveBulk != o) moneyOk = false;
                        if (take)
                        {
                            Check(g.BulkQuote(o).Ok && g.OrderForBulk().Ok && !g.OrderForBulk().Ok && g.BulkMissing(o) == 0, "Toplu sipariş işe kondu");
                            Check(!g.DeliverBulk().Ok, "Hazır olmadan teslim edilmez");
                        }
                    }
                    var a = g.ActiveBulk;
                    if (a != null && g.BulkReady(a) >= a.count)
                    {
                        long before = g.State.money;
                        int rep = g.State.reputation;
                        if (!g.DeliverBulk().Ok || g.State.money != before + a.Remaining || a.packed.Count != 0 || g.State.reputation != rep + a.reputation) moneyOk = false;
                        delivered++;
                    }
                    if (d % 7 == 0) g = Reload(g);
                    int rep0 = g.State.reputation;
                    PassDay(g);
                    if (g.TodayNews.Any(n => n.title.Contains("YETİŞMEDİ") && n.day == g.State.day))
                    {
                        failed++;
                        if (g.ActiveBulk != null || g.State.reputation > rep0) failOk = false;
                    }
                }
            }
            Check(offers >= 12 && offers <= 48, "Toplu sipariş seyrek: " + offers + " / 720 gün");
            Check(!early, "Atölye açılır açılmaz gelmez");
            Check(countOk, "Adet ve fiyat makul");
            Check(moneyOk && delivered > 0, "Teslim edilen siparişin parası: " + delivered);
            Check(failOk && failed > 0, "Yetişmeyen siparişte kapora döner: " + failed);
            var none = ShopGame.NewGame(3);
            for (int d = 0; d < 40; d++) PassDay(none);
            Check(none.State.bulkOrders.Count == 0, "Atölyesi olmayana toplu sipariş gelmez");
        }

        private static void TestAuctionHall()
        {
            bool sunday = true, lotsOk = true, winOk = true;
            int won = 0, lost = 0;
            double ratio = 0;
            for (int seed = 1; seed <= 40; seed++)
            {
                var g = ShopGame.NewGame(seed * 131);
                g.DebugAddMoney(100_000_000);
                for (int d = 0; d < 21; d++)
                {
                    if (g.HallOpen != Property.IsSunday(g.State.day) || (g.HallLots.Count > 0) != g.HallOpen) sunday = false;
                    if (g.HallOpen)
                    {
                        if (g.HallLots.Count != AuctionHall.LotCount || g.HallLots.Last().fame <= 0 || string.IsNullOrEmpty(g.HallLots.Last().story)) lotsOk = false;
                        foreach (var l in g.HallLots)
                            if (l.condition < (int)WatchCondition.Yipranmis || l.startPrice > l.MarketValue * 0.8 || (int)l.Model.Tier > g.MaxTradeTier + 1) lotsOk = false;
                        for (int i = 0; i < g.HallLots.Count; i++)
                        {
                            var lot = g.HallLots[i];
                            while (g.State.inventory.Count >= g.DisplayCapacity) g.State.inventory.RemoveAt(0);
                            Check(g.StartHallAuction(i).Ok && g.Auction.Hall, "Salonda mezat başladı");
                            int guard = 0;
                            while (guard++ < 300)
                            {
                                if (!g.Auction.PlayerLeads) { if (g.Auction.NextBid > lot.MarketValue * 0.95 || !g.AuctionBid().Ok) break; }
                                else if (!g.AuctionRivalTurn()) break;
                            }
                            long paid = g.Auction.Price;
                            int rep = g.State.reputation;
                            g.AuctionClose();
                            if (g.Auction.PlayerWon)
                            {
                                won++;
                                ratio += paid / (double)lot.MarketValue;
                                var w = g.State.inventory.Last();
                                if (!w.verified || w.box != lot.fullBox || w.papers != lot.papers || w.fame != lot.fame || w.fake) winOk = false;
                                if (lot.fame > 0 && g.State.reputation != rep + 2) winOk = false;
                            }
                            else lost++;
                            g.AuctionDismiss();
                            if (g.StartHallAuction(i).Ok) winOk = false;
                        }
                        var r = Reload(g);
                        if (r.HallLotsLeft != 0) lotsOk = false;
                    }
                    PassDay(g);
                }
            }
            Check(sunday, "Salon sadece pazarları açık");
            Check(lotsOk, "Salonun saatleri temiz, son parça hikâyeli");
            Check(winOk, "Kazanılan saat ekspertizli, kutusu ve ünüyle gelir");
            Check(won > 60 && lost > won / 3 && ratio / won > 0.82, "Salonda ucuza kapatmak zor: " + won + " alındı, " + lost + " kaçtı, ort. %" + (int)(100 * ratio / won));
        }

        private static void TestOwnAuction()
        {
            var g = ShopGame.NewGame(17);
            Check(!g.CanHoldAuction().Ok, "İtibarsız müzayede olmaz");
            double sum = 0, fastSum = 0;
            int lots = 0, withdraws = 0, passes = 0;
            bool ok = true;
            for (int seed = 1; seed <= 120; seed++)
            {
                g = ShopGame.NewGame(seed * 211);
                g.DebugAddReputation(AuctionHall.OwnReputation + 500);
                g.DebugAddMoney(1_000_000);
                g.State.inventory.Clear();
                foreach (var m in Catalog.ModelsOfTier(WatchTier.Luks).Take(5)) GiveWatch(g, m.Id);
                Check(g.CanHoldAuction().Ok == g.HallOpen, "Müzayede pazar günü");
                while (!g.HallOpen) PassDay(g);
                var ids = g.State.inventory.Take(5).Select(w => w.id).ToList();
                if (ids.Count < 3) continue;
                Check(!g.StartOwnAuction(ids.Take(2).ToList()).Ok, "Az saatle başlamaz");
                Check(g.StartOwnAuction(ids).Ok && !g.StartHallAuction(0).Ok, "Müzayede başladı, aynı anda mezata girilmez");
                var o = g.OwnAuction;
                while (!o.Finished)
                {
                    var lot = o.Current;
                    if (g.OwnAuctionHammer().Ok) ok = false; // teklif yokken vurulmaz
                    int guard = 0;
                    bool patient = lots % 2 == 0;
                    while (guard++ < 300 && lot.Silence < (patient ? 8 : 2))
                    {
                        long before = lot.Price;
                        var beat = g.OwnAuctionBeat();
                        if (beat == OwnBeat.Bid && lot.Price <= before) ok = false;
                        if (beat == OwnBeat.Withdraw) { withdraws++; if (lot.Price >= before) ok = false; }
                    }
                    long money = g.State.money, price = lot.Price;
                    if (lots % 9 == 8) { g.OwnAuctionPass(); passes++; if (g.FindWatch(lot.WatchId) == null) ok = false; }
                    else
                    {
                        if (!g.OwnAuctionHammer().Ok || g.State.money != money + lot.Net || lot.Net >= price || g.FindWatch(lot.WatchId) != null) ok = false;
                        if (patient) sum += price / (double)lot.Value; else fastSum += price / (double)lot.Value;
                    }
                    lots++;
                    g.OwnAuctionNext();
                }
                Check(o.Reputation > 0 && o.SoldCount > 0, "Müzayede itibar getirir");
                g.OwnAuctionDismiss();
                Check(g.OwnAuction == null && !g.CanHoldAuction().Ok && g.OwnAuctionWait == AuctionHall.OwnEveryDays, "Salon iki haftada bir");
            }
            Check(ok, "Müzayede hesabı");
            double fast = fastSum / (lots / 2.0), slow = sum / (lots / 2.0);
            Check(fast > 0.85 && fast < 1.2, "Ortalama satış değerin %" + (int)(fast * 100) + "'i (çok bekleyince %" + (int)(slow * 100) + ")");
            Check(withdraws > 10 && slow < fast, "Çok beklersen alıcı vazgeçebilir: " + withdraws);

            // Sahte saat müzayedeye giremez
            g = ShopGame.NewGame(8);
            g.DebugAddReputation(AuctionHall.OwnReputation + 500);
            while (!g.HallOpen) PassDay(g);
            g.State.inventory.Clear();
            foreach (var m in Catalog.ModelsOfTier(WatchTier.Luks).Take(3)) GiveWatch(g, m.Id, WatchCondition.Iyi, m == Catalog.ModelsOfTier(WatchTier.Luks)[1]);
            Check(!g.StartOwnAuction(g.State.inventory.Select(w => w.id).ToList()).Ok && g.State.inventory.Any(w => w.KnownFake), "Salon eksperi sahteyi yakalar");
        }

        private static void TestClockTower()
        {
            var g = CraftGame(29, false);
            for (int d = 0; d < 12; d++) { Check(!g.MayorVisitToday && g.Tower.Stage == TowerStage.None, "Fabrika yokken başkan gelmez"); PassDay(g); }
            Check(g.RentShop("nisantasi").Ok, "Son dükkân");
            Check(g.OpenSite(CraftSite.Fabrika).Ok, "Fabrika");
            int wait = 0;
            while (!g.MayorVisitToday && wait++ < 20) PassDay(g);
            Check(g.MayorVisitToday && wait <= 6, "Başkan geldi: " + wait);
            Check(g.PostponeTower().Ok && !g.MayorVisitToday, "Sonra gel");
            wait = 0;
            while (!g.MayorVisitToday && wait++ < 20) PassDay(g);
            Check(g.MayorVisitToday && wait >= ClockTower.VisitGap && g.Tower.Stage == TowerStage.Offered, "Yine geldi");
            PassDay(g); // cevap vermeden dükkânı açtı
            wait = 0;
            while (!g.MayorVisitToday && wait++ < 20) PassDay(g);
            Check(g.MayorVisitToday && g.AcceptTower().Ok && g.Tower.Stage == TowerStage.Design, "Kabul");
            Check(!g.SetTowerPart(TowerPart.Cati, 9).Ok && g.SetTowerPart(TowerPart.Govde, 2).Ok && g.SetTowerPart(TowerPart.Boy, 2).Ok && g.SetTowerPart(TowerPart.Cati, 2).Ok, "Tasarım");
            g.SetTowerName("  <b>Koca Saat</b>  ");
            Check(g.TowerName == "bKoca Saat/b", "Ad temizlenir: " + g.TowerName);
            g.SetTowerName("Koca Saat");
            g = Reload(g);
            Check(g.Tower.Choice(TowerPart.Govde) == 2 && g.TowerName == "Koca Saat", "Tasarım kayıtta");
            long money = g.State.money, cost = g.TowerCost;
            Check(cost == ClockTower.Cost(g.Tower.choice) && cost > 20_000_000 && g.ApproveTower().Ok && g.State.money == money - cost, "Pay ödendi");
            Check(!g.SetTowerPart(TowerPart.Govde, 0).Ok && !g.OpenTower().Ok, "Onaydan sonra değişmez");
            Check(!g.FinishTowerJob(TowerJob.Insaat, 3).Ok && !g.FinishTowerJob(TowerJob.Makine, 3).Ok && g.TowerWork, "Önce çan ve kadran");
            Check(g.FinishTowerJob(TowerJob.Kadran, 2).Ok && !g.FinishTowerJob(TowerJob.Kadran, 3).Ok && g.Tower.Stage == TowerStage.Casting, "Kadran bir kez");
            g = Reload(g);
            Check(g.Tower.StarsOf(TowerJob.Kadran) == 2 && g.TowerJobReady(TowerJob.Can), "Yarım iş kayıtta");
            Check(g.FinishTowerJob(TowerJob.Can, 9).Ok && g.Tower.StarsOf(TowerJob.Can) == 3 && g.Tower.Stage == TowerStage.Building && !g.TowerWork, "Vinç yarın");
            Check(!g.CanDoTowerJob(TowerJob.Insaat).Ok && g.CalendarEntries(g.State.day, g.State.day + 3).Any(e => e.Title == "Vinç geliyor"), "Vinç takvimde");
            PassDay(g);
            Check(g.TowerJobReady(TowerJob.Insaat) && g.TodayNews.Any(n => n.title.Contains("VİNÇ")) && !g.TowerJobReady(TowerJob.Makine), "Vinç geldi");
            Check(g.FinishTowerJob(TowerJob.Insaat, 3).Ok && g.TowerJobReady(TowerJob.Makine) && g.FinishTowerJob(TowerJob.Makine, 3).Ok && !g.TowerWork, "Aynı gün kule ve makine");
            Check(!g.OpenTower().Ok && g.Tower.Stage == TowerStage.Building && g.CalendarEntries(g.State.day, g.State.day + 3).Any(e => e.Title == "Kulenin açılışı"), "Açılış yarın");
            PassDay(g);
            Check(g.Tower.Stage == TowerStage.Opening && g.Tower.Stars == 11, "Kule bitti");
            int rep = g.State.reputation;
            g = Reload(g);
            Check(g.OpenTower().Ok && g.State.reputation == rep + ClockTower.OpeningReputation(g.Tower) && g.Tower.Done && g.TowerCustomers == 2, "Açılış");
            Check(Achievements.All.First(a => a.Id == "kule").Progress(g.State) == 1, "Rozet");
            var plain = Reload(g);
            plain.State.tower = new TowerState();
            g.StartDay();
            plain.StartDay();
            Check(g.State.customersToday == plain.State.customersToday + ClockTower.ExtraCustomers, "Kule müşteri getirir");

            // Her gövdenin kendi renkleri: adları hep farklı, ilki bedava
            Check(ClockTower.Colors.Length == ClockTower.Options[(int)TowerPart.Govde].Length && ClockTower.Colors.All(c => c.Length == 5 && c[0].Cost == 0 && c.Skip(1).All(o => o.Cost > 0)), "Gövde renkleri");
            Check(ClockTower.Colors.SelectMany(c => c).Select(o => o.Name).Distinct().Count() == 20, "Renkler gövdeden gövdeye farklı");
            Check(ClockTower.Cost(new[] { 2, 0, 0, 0, 0, 0, 2, 0, 0, 0 }) - ClockTower.Cost(new[] { 2, 0, 0, 0, 0, 0, 0, 0, 0, 0 }) == 6_000_000
                  && ClockTower.Cost(new[] { 1, 0, 0, 0, 0, 0, 2, 0, 0, 0 }) - ClockTower.Cost(new[] { 1, 0, 0, 0, 0, 0, 0, 0, 0, 0 }) == 900_000, "Rengin fiyatı gövdeye göre");

            // Bitmiş kule yeniden süslenir: yapısına dokunulmaz, yalnız değişenin parası ödenir
            {
                var r = Reload(g);
                r.State.money = 50_000_000;
                var want = (int[])r.Tower.choice.Clone();
                int body = want[0];
                want[0] = (body + 1) % 4;
                foreach (var part in ClockTower.Decor) want[(int)part] = 2;
                long price = ClockTower.RedoCost(r.Tower.choice, want), sum = 0;
                foreach (var part in ClockTower.Decor) if (r.Tower.Choice(part) != 2) sum += ClockTower.OptionsOf(part, body)[2].Cost;
                Check(price == sum && price > 0 && r.RedecorateTower(want).Ok && r.State.money == 50_000_000 - price, "Süsleme bedeli");
                Check(r.Tower.choice[0] == body && r.Tower.Choice(TowerPart.Meydan) == 2 && r.Tower.Choice(TowerPart.Renk) == 2, "Süsler değişir, gövde değişmez");
                Check(ClockTower.RedoCost(r.Tower.choice, want) == 0, "Aynı süs bedava");
                want[(int)TowerPart.Meydan] = 9;
                Check(!r.RedecorateTower(want).Ok && !r.RedecorateTower(null).Ok, "Olmayan seçenek");
                want[(int)TowerPart.Meydan] = 3;
                r.State.money = 10;
                Check(!r.RedecorateTower(want).Ok && r.State.money == 10 && r.Tower.Choice(TowerPart.Meydan) == 2, "Para yetmezse değişmez");
                Check(r.SetTowerTune("7050x").Ok && r.Tower.tune == "705000000000" && Reload(r).Tower.tune == "705000000000", "Beste saklanır: " + r.Tower.tune);
                Check(ClockTower.CleanTune("0000") == ClockTower.DefaultTune && ClockTower.CleanTune(null) == ClockTower.DefaultTune, "Boş beste");
                Check(Math.Abs(ClockTower.BellPitch(5) - 2f) < 0.001f && ClockTower.BellPitch(0) == 1f, "Çan sesleri");
                var early = new ShopGame(new GameState());
                Check(!early.RedecorateTower(new int[ClockTower.PartCount]).Ok, "Açılmamış kule süslenmez");
            }

            // Eski kayıt / bozuk veri
            var t = new TowerState { stage = 99, choice = new[] { 7, -1 }, cast = null, name = "   " };
            t.Normalize();
            Check(t.stage == 0 && t.choice.Length == ClockTower.PartCount && t.choice[0] == 3 && t.choice[1] == 0 && t.cast.Length == 4 && t.name == null, "Kule kaydı onarılır");

            // Eski düzende yarım kalan görev kaldığı yerden sürer ve bitirilebilir
            foreach (int stage in new[] { 2, 3, 4, 5, 6 })
            {
                var old = Reload(g);
                old.State.tower = new TowerState { stage = stage, choice = new[] { 1, 2, 3, 1, 2, 0, 1 }, cast = stage == 2 ? new int[4] : new[] { 3, 2, stage > 3 ? 1 : 0, stage > 3 ? 3 : 0 }, readyDay = stage == 4 ? old.State.day + 4 : 0 };
                old = Reload(old);
                var o = old.Tower;
                Check(o.stage == stage && o.flow == 1 && o.choice.SequenceEqual(new[] { 1, 2, 3, 1, 0, 1, 0, 0, 0, 0 }) && o.tune == ClockTower.DefaultTune, "Eski kule kaydı açılır: " + stage);
                if (stage == 2) Check(old.ApproveTower().Ok, "Eski tasarım onaylanır");
                if (stage <= 3) Check(old.FinishTowerJob(TowerJob.Can, 2).Ok && old.FinishTowerJob(TowerJob.Kadran, 2).Ok, "Eski döküm atölyeden sürer");
                if (stage <= 3) PassDay(old);
                if (stage <= 4) Check(old.FinishTowerJob(TowerJob.Insaat, 2).Ok && old.FinishTowerJob(TowerJob.Makine, 2).Ok, "Eski inşaat vinçten sürer");
                if (stage <= 4) PassDay(old);
                if (stage <= 5) Check(old.OpenTower().Ok, "Eski kule açılır: " + stage);
                Check(o.Done || old.Tower.Done, "Eski kule biter: " + stage);
            }

            // Döküm: çan dolunca bırakan üç yıldız alır, bırakmayan taşırır, eksik bırakan sürdürebilir
            var c = new CastingPour();
            double time = 0;
            while (!c.Finished && time < 30) { c.Step(0.016, c.Level < 0.9 || c.Level < 0.985 && time % 1.0 < 0.2); time += 0.016; }
            Check(c.Finished && c.Stars >= 2 && time < 15, "Dikkatli döküm: " + c.Stars + ", " + time.ToString("0.0") + " sn, " + c.Level.ToString("0.00"));
            var over = new CastingPour();
            for (int i = 0; i < 2000 && !over.Finished; i++) over.Step(0.016, true);
            Check(over.Finished && over.Stars == 1 && over.Verdict.StartsWith("Taştı"), "Taşan döküm");
            var half = new CastingPour();
            for (int i = 0; i < 500; i++) half.Step(0.016, half.Level < 0.4 && i < 200);
            Check(!half.Finished && half.Level > 0.35 && half.Level < 0.7, "Yarım kalıp bitmez");
            var idle = new CastingPour();
            for (int i = 0; i < 500; i++) idle.Step(0.016, false);
            Check(!idle.Finished && idle.Level == 0, "Başlamadan bitmez");
        }
    }
}
