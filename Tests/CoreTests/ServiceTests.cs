using System;
using System.Collections.Generic;
using System.Linq;
using SaatOyunu.Core;

namespace SaatOyunu.Tests
{
    /// <summary>Servis tezgâhı, döviz kuru, dedenin kayıp saati.</summary>
    public static partial class Program
    {
        // ------------------------------------------------------------------
        //  Servis tezgâhı
        // ------------------------------------------------------------------

        /// <summary>
        /// Günü geçirir: saatini almaya gelen müşteride önce pickup çağrılır; müşteri hâlâ bekliyorsa saat hazırsa teslim
        /// edilir, değilse yarına kalır (olmazsa olduğu gibi geri verilir). Diğer herkes reddedilir.
        /// </summary>
        private static void ServiceDay(ShopGame g, Action<ShopGame, Negotiation> pickup = null)
        {
            if (g.Phase == DayPhase.Morning) g.StartDay();
            int guard = 0;
            while (g.Phase == DayPhase.Open && guard++ < 500)
            {
                var n = g.Current;
                if (n != null && n.IsOpen)
                {
                    if (n.IsPickup)
                    {
                        pickup?.Invoke(g, n);
                        if (!n.IsOpen || g.Current != n) continue;
                        if (n.Service.Delivered) g.SeeOffService();
                        else if (g.CanDeliverService) g.DeliverService();
                        else if (g.CanPostponeService) g.PostponeService();
                        else g.ReturnServiceUnfinished();
                    }
                    else g.Reject();
                }
                else if (!g.NextCustomer().Ok) break;
            }
            if (g.Phase == DayPhase.Open) g.CloseDay();
            g.AdvanceToNextDay();
        }

        /// <summary>Servis tezgâhı: müşteri saatini bakıma bırakır, söz verilen gün gelip ücretini ödeyerek alır.</summary>
        private static void TestService()
        {
            // Servis müşterisi arada bir gelir, ilk günlerde gelmez; saati vitrine girmez.
            int total = 0, drops = 0;
            for (int seed = 1; seed <= 20; seed++)
            {
                var g = ShopGame.NewGame(seed);
                for (int d = 0; d < 21; d++)
                {
                    g.StartDay();
                    int guard = 0;
                    while (g.Phase == DayPhase.Open && guard++ < 300)
                    {
                        var n = g.Current;
                        if (n != null && n.IsOpen)
                        {
                            total++;
                            if (n.IsService)
                            {
                                drops++;
                                var v = n.Service;
                                var w = n.Customer.Watch;
                                Check(!n.IsPickup && !n.PlayerBuys, "Saatini bırakmaya gelen müşteri");
                                Check(g.State.day >= Services.FirstDay, "Servis müşterisi ilk günlerde gelmez");
                                Check(v != null && v.Work != 0 && w != null && (w.defects & v.Work) == v.Work, "İstenen bakımlar saatte var");
                                Check(w.id == 0 && !g.State.inventory.Contains(w), "Saat henüz dükkâna girmedi");
                                Check(v.DueDays >= 1, "Teslim en erken yarın");
                                Check(n.Offer > 0 && n.Offer <= n.ListPrice, "Ücret teklifi tarifeyi aşmaz");
                                Check(v.MasterCost > 0, "Ustaya verme maliyeti belli");
                                Check(!string.IsNullOrEmpty(n.Line), "Müşteri derdini anlatır");
                            }
                            g.Reject();
                        }
                        else if (!g.NextCustomer().Ok) break;
                    }
                    if (g.Phase == DayPhase.Open) g.CloseDay();
                    g.AdvanceToNextDay();
                }
            }
            double week = drops / (20 * 3.0);
            Check(week > 1.8 && week <= 3.0, $"Haftada 2-3 servis müşterisi gelir ({week:0.0}, {drops}/{total})");
            for (int seed = 1; seed <= 200; seed++)
            {
                int visits7 = Enumerable.Range(8, 7).Count(day => Services.VisitSlot(seed, day, 6) >= 0);
                if (visits7 < Services.WeekMin || visits7 > Services.WeekMax) Check(false, "Haftalık servis sayısı: " + visits7);
            }

            // İşi al: saat servis rafına girer, ücret teslimde alınır.
            Action<ShopGame> setup = x =>
            {
                if (x.State.money < 20_000) x.DebugAddMoney(20_000 - x.State.money);
                if (x.State.reputation < 30) x.State.reputation = 30;
            };
            var game = FindCustomer(n => n.IsService && !n.IsPickup, setup, 100, 12);
            Check(game != null, "Servis müşterisi geldi");
            if (game == null) return;
            var deal = game.Current;
            var watch = deal.Customer.Watch;
            int work = deal.Service.Work, dueDays = deal.Service.DueDays;
            long money = game.State.money;
            int stock = game.State.inventory.Count, taken = game.State.stats.servicesTaken;
            var accept = game.AcceptOffer();
            Check(accept.Ok && deal.State == DealState.Deal, "Servis işi alındı");
            var job = game.ServiceJobOf(watch.id);
            Check(job != null && game.ServiceShelf.Contains(job), "Saat servis rafında");
            if (job == null) return;
            Check(job.fee == deal.FinalPrice && job.fee > 0, "Ücret anlaşılan fiyat");
            Check(job.work == work && job.dueDay == game.State.day + Math.Max(1, dueDays), "Bakım ve teslim günü");
            Check(job.shop == game.ActiveShop.districtId && job.name == deal.Customer.Name, "Müşteri bu dükkâna gelecek");
            Check(game.State.money == money, "Ücret teslimde alınır");
            Check(game.State.inventory.Count == stock && game.FindWatch(watch.id) == null, "Müşterinin saati vitrine girmez");
            Check(watch.id > 0 && game.FindWorkbenchWatch(watch.id) == watch && game.IsWorkbenchOnly(watch.id), "Saat atölyede bulunur");
            Check(game.State.stats.servicesTaken == taken + 1 && game.State.today.serviceIn == 1, "Servis işi sayıldı");
            Check(game.ServiceShelfFree == game.ServiceCapacity - 1, "Rafta bir yer doldu");

            var re = Reload(game);
            var rj = re.FindServiceJob(job.id);
            Check(rj != null && rj.fee == job.fee && rj.dueDay == job.dueDay && rj.work == job.work && rj.watch != null &&
                  rj.watch.id == watch.id && rj.watch.defects == watch.defects && rj.name == job.name, "Servis işi kayıtla gelir");
            Check(re.State.nextServiceId == game.State.nextServiceId, "Servis numarası kayıtla gelir");

            ServiceDay(game); // günün kalanı
            var late = Reload(game);   // bakımı yapmadan teslim gününe giden
            var closed = Reload(game); // müşteri gelmeden dükkânı kapatan
            var rej = Reload(game);    // almaya geleni "reddeden"

            // A) Bakımı yap, zamanında teslim et.
            Check(game.RepairAll(watch.id).Ok && job.Ready && watch.purchasePrice > 0, "Servis saatinin bakımı yapıldı, masrafı işe yazıldı");
            int deliveredOn = -1, days = 0;
            while (game.FindServiceJob(job.id) != null && days++ < 6)
            {
                ServiceDay(game, (x, n) =>
                {
                    deliveredOn = x.State.day;
                    Check(n.Customer.Name == job.name && n.Service.Job == job, "Saatini almaya gelen doğru müşteri");
                    Check(x.CanDeliverService && !x.CanPostponeService, "Hazır saat teslim edilir");
                    Check(!x.Counter(100).Ok, "Teslimde pazarlık yok");
                    long before = x.State.money;
                    int rep = x.State.reputation, done = x.State.stats.servicesDone;
                    var r = x.DeliverService();
                    Check(r.Ok && n.Service.Delivered && n.Service.Paid == job.fee + n.Service.Tip, "Saat teslim edildi");
                    Check(x.State.money == before + n.Service.Paid, "Ücret kasaya girdi");
                    Check(x.State.reputation == rep + Services.OnTimeReputation, "Zamanında teslim itibar getirir");
                    Check(x.State.stats.servicesDone == done + 1 && x.State.today.serviceOut == 1 && x.State.today.service == n.Service.Paid,
                        "Teslim sayıldı");
                    Check(x.FindServiceJob(job.id) == null && x.FindWorkbenchWatch(watch.id) == null, "Saat raftan çıktı");
                    // Teslimden sonra oyun kapanıp açılırsa müşteri aynen tezgâhtadır (ücret iki kez alınmaz, yerine yenisi gelmez).
                    var back = Reload(x);
                    var bn = back.Current;
                    Check(bn != null && bn.IsPickup && bn.Service.Delivered && bn.Service.Paid == n.Service.Paid
                          && bn.Customer.Name == n.Customer.Name && back.State.money == x.State.money
                          && back.State.customerIndex == x.State.customerIndex && back.CanOfferNewWatch == x.CanOfferNewWatch
                          && !back.DeliverService().Ok, "Teslimden sonra kayıttan dönünce aynı müşteri");
                    if (!x.CanOfferNewWatch) return;
                    int ups = x.State.stats.serviceUpsells;
                    Check(x.OfferNewWatch().Ok, "Yeni saat önerildi");
                    var c = x.Current;
                    if (c != null && c != n && c.IsOpen)
                        Check(c.Browsing && c.Customer.Kind == CustomerKind.Buyer && x.State.stats.serviceUpsells == ups + 1,
                            "İkna olan müşteri vitrine bakar");
                    else
                        Check(!n.IsOpen && x.State.stats.serviceUpsells == ups, "İkna olmayan müşteri teşekkür edip gider");
                    Check(!x.CanOfferNewWatch, "Yeni saat bir kez önerilir");
                });
            }
            Check(deliveredOn == job.dueDay, "Müşteri söz verilen gün gelir");

            // B) Bakım yapılmadı: iki kez yarına kalır, üçüncüde saat olduğu gibi geri verilir.
            var lj = late.FindServiceJob(job.id);
            int visits = 0;
            days = 0;
            while (lj != null && late.FindServiceJob(lj.id) != null && days++ < 8)
            {
                ServiceDay(late, (x, n) =>
                {
                    visits++;
                    var j = n.Service.Job;
                    Check(!x.CanDeliverService && !x.DeliverService().Ok, "Bitmemiş saat teslim edilemez");
                    int rep = x.State.reputation;
                    if (visits <= Services.MaxDelays)
                    {
                        Check(x.CanPostponeService, "Müşteri yarına razı olur");
                        long fee = j.fee;
                        var r = x.PostponeService();
                        Check(r.Ok && !n.IsOpen && j.delays == visits && j.dueDay == x.State.day + 1, "Saat yarına kaldı");
                        Check(j.fee == Math.Max(Money.StepFor(fee), Money.RoundNice(fee * (1 - Services.LateDiscount))), "Ertelenince ücret düşer");
                        Check(x.State.reputation == rep - Services.LateReputation, "Ertelemek itibar götürür");
                    }
                    else
                    {
                        Check(!x.CanPostponeService, "Müşteri artık beklemez");
                        long m = x.State.money;
                        var r = x.ReturnServiceUnfinished();
                        Check(r.Ok && !n.IsOpen && x.FindServiceJob(j.id) == null, "Saat olduğu gibi geri verildi");
                        Check(x.State.money == m && x.State.reputation == rep - Services.ReturnReputation, "Ücret yok, itibar düşer");
                    }
                });
            }
            Check(visits == Services.MaxDelays + 1, "Müşteri iki kez bekler, üçüncüde saatini geri alır");

            // C) Müşteri gelmeden dükkân kapanırsa kapıdan döner: yarın yine gelir, itibar düşer.
            var cj = closed.FindServiceJob(job.id);
            days = 0;
            while (cj != null && closed.State.day < cj.dueDay && days++ < 6) ServiceDay(closed);
            if (cj != null)
            {
                closed.StartDay();
                Check(cj.pickupDay == closed.State.day && cj.pickupSlot > 0, "Müşteri gün içinde gelecek");
                var first = closed.Current;
                if (first != null && first.IsOpen && !first.IsPickup) closed.Reject();
                closed.ActiveShop.dirt = 0; // pis dükkân şikâyeti karışmasın
                int rep = closed.State.reputation;
                Check(closed.CloseDay().Ok, "Dükkân erken kapandı");
                Check(cj.delays == 1 && cj.dueDay == closed.State.day + 1 && cj.pickupSlot == -1, "Müşteri kapıdan döndü, yarın gelir");
                Check(closed.State.reputation == rep - Services.LateReputation, "Kapalı kapı itibar götürür");
            }

            // D) "Reddet" saatini almaya geleni geri çevirmez: saat hazır değilse yarına kalır, hazırsa teslim edilir.
            var rjob = rej.FindServiceJob(job.id);
            bool rejected = false;
            days = 0;
            while (!rejected && rjob != null && days++ < 6)
            {
                ServiceDay(rej, (x, n) =>
                {
                    if (rejected) return;
                    rejected = true;
                    int rep = x.State.reputation;
                    Check(x.Reject().Ok && !n.IsOpen && rjob.delays == 1 && x.FindServiceJob(rjob.id) == rjob &&
                          x.State.reputation == rep - Services.LateReputation, "Reddet: hazır olmayan saat yarına kalır");
                });
            }
            Check(rejected, "Reddedilecek servis müşterisi geldi");
            if (rjob != null && rej.FindServiceJob(rjob.id) != null)
            {
                Check(rej.RepairAll(rjob.watch.id).Ok && rjob.Ready, "Ertesi sabah bakım yapıldı");
                bool paid = false;
                days = 0;
                while (!paid && days++ < 4)
                {
                    ServiceDay(rej, (x, n) =>
                    {
                        if (paid) return;
                        paid = true;
                        long m = x.State.money;
                        Check(x.Reject().Ok && n.Service.Delivered && x.State.money == m + n.Service.Paid && x.FindServiceJob(rjob.id) == null,
                            "Reddet: hazır saat teslim edilir");
                    });
                }
                Check(paid, "Ertelenen müşteri ertesi gün geldi");
            }

            // Raf dolunca yeni servis müşterisi gelmez; saatçi tezgâhı rafı büyütür.
            var full = ShopGame.NewGame(3);
            Check(full.ServiceCapacity == Services.ShelfCapacity, "Servis rafı başta " + Services.ShelfCapacity + " saatlik");
            full.State.tools.Add("saatci_tezgahi");
            Check(full.ServiceCapacity == Services.ShelfCapacity + Services.BenchShelfBonus, "Saatçi tezgâhı rafı büyütür");
            full.State.tools.Remove("saatci_tezgahi");
            var model = Catalog.ModelsOfTier(WatchTier.Ekonomik).First();
            for (int i = 0; i < Services.ShelfCapacity; i++)
                full.State.serviceJobs.Add(new ServiceJob
                {
                    id = full.State.nextServiceId++,
                    watch = new WatchItem
                    {
                        id = full.State.nextWatchId++, modelId = model.Id, condition = (int)WatchCondition.Iyi,
                        defects = (int)WatchDefect.Kirli,
                    },
                    work = (int)WatchDefect.Kirli, fee = 100, dayIn = 1, dueDay = 200, shop = full.ActiveShop.districtId,
                    name = "Test " + i,
                });
            Check(full.ServiceShelfFree == 0, "Servis rafı doldu");
            int fullDrops = 0;
            for (int d = 0; d < 12; d++)
            {
                full.StartDay();
                int guard = 0;
                while (full.Phase == DayPhase.Open && guard++ < 300)
                {
                    var n = full.Current;
                    if (n != null && n.IsOpen)
                    {
                        if (n.IsService) fullDrops++;
                        full.Reject();
                    }
                    else if (!full.NextCustomer().Ok) break;
                }
                if (full.Phase == DayPhase.Open) full.CloseDay();
                full.AdvanceToNextDay();
            }
            Check(fullDrops == 0, "Raf doluyken servis müşterisi gelmez");

            // Bozuk kayıttaki servis işi atılır.
            full.State.serviceJobs[0].watch.modelId = "yok_boyle_saat";
            full.State.Normalize();
            Check(full.State.serviceJobs.Count == Services.ShelfCapacity - 1, "Bilinmeyen saatli servis işi kayıttan atılır");

            // Teslimden sonra yeni saate bakmaya razı olan müşteri: oyun kapanıp açılsa da aynı müşteri, aynı bütçe.
            int upsold = 0;
            for (int seed = 1; seed <= 16 && upsold < 3; seed++)
            {
                var u = ShopGame.NewGame(seed);
                var ubot = new Bot();
                for (int day = 0; day < 40 && upsold < 3; day++)
                {
                    ubot.Morning(u);
                    u.StartDay();
                    int guard = 0;
                    while (u.Phase == DayPhase.Open && guard++ < 1000)
                    {
                        var n = u.Current;
                        if (n == null) { u.CloseDay(); break; }
                        if (n.Browsing && n.Browse.Shown.Count == 0 && u.State.serviceCounter.Count == 1 && u.State.serviceCounter[0].upsold)
                        {
                            var back = Reload(u);
                            var bn = back.Current;
                            Check(bn != null && bn.Browsing && bn.Line == n.Line && bn.Customer.Budget == n.Customer.Budget
                                  && bn.Customer.Name == n.Customer.Name && back.State.money == u.State.money,
                                  "Yeni saate bakan servis müşterisi kayıttan dönünce de aynı");
                            upsold++;
                        }
                        if (n.IsOpen) ubot.Negotiate(u, n);
                        else u.NextCustomer();
                    }
                    Check(u.State.serviceCounter.Count == 0, "Gün sonunda tezgâhta servis müşterisi kalmaz");
                    u.AdvanceToNextDay();
                }
            }
            Check(upsold > 0, "Yeni saate ikna olan servis müşterisi görüldü");

            // Bot: uzun oyunda servis işleri teslim edilir.
            var bg = ShopGame.NewGame(42);
            var bot = new Bot();
            for (int d = 0; d < 60; d++) Simulation.PlayDay(bg, bot);
            Check(bg.State.stats.servicesTaken > 0 && bg.State.stats.servicesDone > 0 && bg.State.stats.serviceIncome > 0,
                $"Botun servis işleri ({bg.State.stats.servicesTaken} alındı, {bg.State.stats.servicesDone} teslim)");
        }

        // ------------------------------------------------------------------
        //  Döviz kuru
        // ------------------------------------------------------------------

        private static List<WatchModel> AllModels() =>
            Enumerable.Range(0, Catalog.TierCount).SelectMany(t => Catalog.ModelsOfTier((WatchTier)t)).ToList();

        /// <summary>Kur: tohumdan belirlenir, sınırlar içinde kalır, kulis bir gün önceden duyulur, fiyatlara yansır.</summary>
        private static void TestFx()
        {
            var a = ShopGame.NewGame(7);
            var b = ShopGame.NewGame(7);
            var c = ShopGame.NewGame(8);
            bool same = true, differ = false, bounded = true;
            for (int d = 1; d <= 300; d++)
            {
                var ra = a.FxRates(d);
                var rb = b.FxRates(d);
                var rc = c.FxRates(d);
                for (int i = 0; i < Fx.Count; i++)
                {
                    if (ra[i] != rb[i]) same = false;
                    if (ra[i] != rc[i]) differ = true;
                    if (ra[i] < Fx.MinRate - 1e-9 || ra[i] > Fx.MaxRate + 1e-9) bounded = false;
                }
            }
            Check(same, "Kur tohumdan belirlenir");
            Check(differ, "Farklı oyunda kur farklı");
            Check(bounded, "Kur sınırlar içinde kalır");
            Check(a.FxRates(1).All(r => r == 1.0) && a.FxChange(Currency.Frank) == 0, "İlk gün kur başlangıçta");

            // Kulis: çoğu doğru çıkar; doğru çıkan kulis kuru söylenen yöne oynatır.
            int events = 0, real = 0, moved = 0, checkedDays = 0;
            for (int seed = 1; seed <= 30; seed++)
            {
                var g = ShopGame.NewGame(seed);
                for (int d = Fx.FirstEventDay; d <= 200; d++)
                {
                    checkedDays++;
                    var ev = Fx.EventOn(g.State.seed, d);
                    if (ev == null) continue;
                    events++;
                    double size = Math.Abs(ev.Percent);
                    Check(ev.Day == d && size >= Fx.ShockMin && size <= Fx.ShockMax, "Kur şokunun büyüklüğü");
                    if (!ev.Real) continue;
                    real++;
                    double before = g.FxRates(d - 1)[(int)ev.Currency], after = g.FxRates(d)[(int)ev.Currency];
                    if (ev.Up ? after > before || after >= Fx.MaxRate - 1e-9 : after < before || after <= Fx.MinRate + 1e-9) moved++;
                }
            }
            Check(moved == real, $"Doğru kulis kuru söylenen yöne oynatır ({moved}/{real})");
            Check(events > checkedDays * 0.05 && events < checkedDays * 0.14, $"Kur kulisi arada bir çıkar ({events}/{checkedDays})");
            Check(real > events * 0.65 && real < events * 0.93, $"Kulislerin çoğu doğru çıkar ({real}/{events})");
            Check(Fx.EventOn(1, Fx.FirstEventDay - 1) == null, "İlk günlerde kur şoku yok");

            // Saat fiyatına etkisi
            var models = AllModels();
            var frank = models.First(m => Fx.Of(m) == Currency.Frank);
            var yen = models.First(m => Fx.Of(m) == Currency.Yen);
            var dollar = models.First(m => Fx.Of(m) == Currency.Dolar);
            var local = models.First(m => !m.IsBranded);
            Check(Fx.Of(local) == null && Fx.Label(local) == "Yerli" && Fx.Label(yen) == "Yen" && Fx.Label(dollar) == "Dolar",
                "Saatin bağlı olduğu döviz");
            var fx = ShopGame.NewGame(11);
            int high = 2;
            for (int d = 2; d <= 300; d++)
                if (fx.FxRates(d)[(int)Currency.Frank] > fx.FxRates(high)[(int)Currency.Frank]) high = d;
            fx.State.day = high;
            double rf = fx.FxRate(Currency.Frank);
            Check(rf > 1.05, "Frankın yüksek olduğu gün bulundu");
            Check(Math.Abs(fx.FxMultiplier(frank) - (1 + Fx.PassThrough * (rf - 1))) < 1e-9, "İsviçre saati frankı izler");
            Check(Math.Abs(fx.FxMultiplier(yen) - (1 + Fx.PassThrough * (fx.FxRate(Currency.Yen) - 1))) < 1e-9, "Japon saati yeni izler");
            Check(Math.Abs(fx.FxMultiplier(dollar) - (1 + Fx.PassThrough * (fx.FxRate(Currency.Dolar) - 1))) < 1e-9, "Amerikan saati doları izler");
            double avg = fx.FxAverage;
            Check(Math.Abs(fx.FxMultiplier(local) - (1 + Fx.LocalShare * Math.Max(0, avg - 1))) < 1e-9, "Yerli saat ithalin pahalılığına bakar");
            Check(fx.ImportsExpensive == avg >= Fx.ExpensiveAt && fx.ImportsCheap == avg <= Fx.CheapAt, "İthal pahalı/ucuz");
            Check(Math.Abs(fx.FxPercent(frank) - (fx.FxMultiplier(frank) - 1) * 100) < 1e-9 && fx.FxNotable(frank), "Frank etkisi gösterilir");
            Check(fx.FxChange(Currency.Frank) == (fx.FxRates(high)[0] / fx.FxRates(high - 1)[0] - 1) * 100, "Günlük değişim");
            Check(fx.FxHistory(Currency.Frank).Count == Math.Min(Fx.HistoryDays, high) &&
                  fx.FxHistory(Currency.Frank).Last() == rf, "Kur grafiği son günleri gösterir");
            Check(Reload(fx).FxRate(Currency.Frank) == rf, "Kur kayda gerek duymaz");

            var sw = new WatchItem { id = 1, modelId = frank.Id, condition = (int)WatchCondition.CokIyi };
            long expect = Math.Max(ShopGame.PriceStep(sw), Money.RoundNice(sw.MarketValue * fx.FxMultiplier(frank) * ShopGame.DefaultMarkup));
            Check(fx.DefaultListPrice(sw) == expect && expect > Money.RoundNice(sw.MarketValue * ShopGame.DefaultMarkup),
                "Yeni gelen saatin etiketi bugünkü kurla");
            Check(fx.ValueToday(sw) == Money.RoundNice(sw.MarketValue * fx.PriceFactor(frank)), "Bugünkü değer: trend x kur");
            sw.fake = true;
            sw.fakeKnown = true;
            Check(fx.ValueToday(sw) == sw.MarketValue &&
                  fx.DefaultListPrice(sw) == Math.Max(ShopGame.PriceStep(sw), Money.RoundNice(sw.MarketValue * ShopGame.DefaultMarkup)),
                "Sahte olduğu bilinen saate kur işlemez");

            // Toptancı fiyatı bugünkü kuru izler; sabah kulis ve kur haberleri düşer.
            var s = ShopGame.NewGame(5);
            s.DebugAddMoney(1_000_000);
            int offers = 0, rumors = 0, results = 0;
            for (int d = 0; d < 80; d++)
            {
                foreach (var o in s.State.supplierOffers)
                {
                    var m = Catalog.Get(o.modelId);
                    double ratio = o.price / (m.BasePrice * s.FxMultiplier(m));
                    Check(ratio > 0.72 && ratio < 1.0, "Toptancı fiyatı bugünkü kurla");
                    offers++;
                }
                var rumor = s.FxRumorToday;
                Check((rumor != null) == s.TodayNews.Any(n => n.title == Fx.RumorTitle), "Kulis haberlerde");
                if (rumor != null) rumors++;
                var ev = s.FxEventToday;
                if (ev != null)
                {
                    results++;
                    string title = ev.Real ? Fx.ResultTitle(ev) : Fx.FalseTitle;
                    Check(s.TodayNews.Any(n => n.title == title), "Kulisin sonucu haberlerde");
                }
                SkipDay(s);
            }
            Check(offers > 100 && rumors > 0 && results > 0, $"Kur haberleri ({rumors} kulis, {results} sonuç)");
        }

        // ------------------------------------------------------------------
        //  Dedenin kayıp saati
        // ------------------------------------------------------------------

        /// <summary>Hikâye: defter, Rahmi Usta, bit pazarı, fuar, mezat (ya da alan kişi), onarım, müze duvarı.</summary>
        private static void TestHeirloom()
        {
            Check(Heirloom.Model != null && Heirloom.LotValue > 0, "Dedenin saati katalogda");
            var g = ShopGame.NewGame(21);
            g.DebugAddMoney(5_000_000);
            Check(g.HeirloomStage == HeirloomStep.None && !g.HeirloomStarted && g.HeirloomWatch == null, "Görev başta yok");
            Check(!g.AskAtFlea().Ok && !g.AskAtFair().Ok && !g.BuyHeirloomFromBuyer().Ok, "Sırası gelmeyen adım yapılamaz");
            int guard = 0;
            while (g.State.day < Heirloom.NotebookDay && guard++ < 10) SkipDay(g);
            Check(g.HeirloomStage == HeirloomStep.Notebook && g.TodayNews.Any(n => n.title == Heirloom.NotebookTitle), "Defter bulundu");
            Check(Heirloom.Journal(g.HeirloomStage).Count == 1 && g.HeirloomLead.Length > 0, "Günlükte ilk ipucu");
            int found = g.State.day;
            guard = 0;
            while (g.State.day < found + Heirloom.RahmiDelay && guard++ < 10) SkipDay(g);
            Check(g.HeirloomStage == HeirloomStep.Flea && g.TodayNews.Any(n => n.title == Heirloom.RahmiTitle), "Rahmi Usta uğradı");
            Check(Reload(g).HeirloomStage == HeirloomStep.Flea, "Görev adımı kayıtla gelir");

            guard = 0;
            while (!g.FleaOpen && guard++ < 40) SkipDay(g);
            Check(g.FleaOpen && g.CanAskAtFlea, "Bit pazarında Kerem'e sorulur");
            var r = g.AskAtFlea();
            Check(r.Ok && r.Message == Heirloom.FleaAnswer && g.HeirloomStage == HeirloomStep.Fair, "Kerem fuarı söyledi");
            Check(!g.AskAtFlea().Ok && !g.CanAskAtFlea, "Kerem'e bir kez sorulur");

            guard = 0;
            while (!g.FairOpen && guard++ < 70) SkipDay(g);
            Check(g.FairOpen && g.CanAskAtFair, "Fuarda Rüştü Bey'e sorulur");
            r = g.AskAtFair();
            int auctionDay = g.State.heirloomDay;
            Check(r.Ok && g.HeirloomStage == HeirloomStep.Auction && auctionDay >= g.State.day + Heirloom.AuctionDelayMin &&
                  auctionDay <= g.State.day + Heirloom.AuctionDelayMax, "Rüştü Bey mezat gününü söyledi");
            Check(r.Message.Contains(Calendar.DateText(auctionDay)) && g.HeirloomAuctionDay == auctionDay, "Mezat günü belli");
            Check(!g.AuctionLots.Any(l => l.heirloom), "Saat mezat gününden önce çıkmaz");

            guard = 0;
            while (g.State.day < auctionDay && guard++ < 10) SkipDay(g);
            var lot = g.AuctionLots.FirstOrDefault(l => l.heirloom);
            Check(lot != null && g.AuctionLots[0] == lot && lot.modelId == Heirloom.ModelId && lot.defects == Heirloom.Defects &&
                  lot.startPrice < Heirloom.LotValue, "Dedenin saati mezatta");
            Check(g.TodayNews.Any(n => n.title == "DEDENİN SAATİ MEZATTA"), "Mezat günü haberi");
            if (lot == null) return;
            var lose = Reload(g);

            // Mezatı kaçır: ertesi gün saati alan kişi pahalıya verir.
            var miss = Reload(g);
            SkipDay(miss);
            Check(miss.HeirloomStage == HeirloomStep.Buyer && Auctions.Nicknames.Contains(miss.HeirloomBuyer) &&
                  miss.HeirloomOffer >= Money.RoundNice(Heirloom.LotValue * Heirloom.BuyerPremium), "Mezat kaçtı: alan kişi pahalıya verir");
            Check(Reload(miss).HeirloomOffer == miss.HeirloomOffer && Reload(miss).HeirloomBuyer == miss.HeirloomBuyer, "Teklif kayıtla gelir");
            var poor = Reload(miss);
            poor.State.money = poor.HeirloomOffer - 1;
            Check(!poor.BuyHeirloomFromBuyer().Ok && poor.HeirloomStage == HeirloomStep.Buyer, "Para yetmezse geri alınamaz");
            long money = miss.State.money, offer = miss.HeirloomOffer;
            r = miss.BuyHeirloomFromBuyer();
            Check(r.Ok && miss.State.money == money - offer && miss.HeirloomStage == HeirloomStep.Repair, "Alan kişiden geri alındı");
            var mw = miss.HeirloomWatch;
            Check(mw != null && mw.defects == Heirloom.Defects && mw.serial == Heirloom.Serial && miss.FindWatch(mw.id) == null &&
                  miss.FindWorkbenchWatch(mw.id) == mw, "Saat bozuk geldi, vitrine değil atölyeye");

            // Mezatı başkası kazanırsa: o kişi saati pahalıya verir.
            Check(lose.StartAuction(0).Ok, "Mezata katılındı");
            guard = 0;
            while (guard++ < 400)
            {
                if (lose.AuctionRivalTurn()) continue;
                if (!lose.AuctionSnipe()) break;
            }
            var lost = lose.AuctionClose();
            var ll = lose.AuctionLots[0];
            Check(lost.Ok && ll.result == 2 && lose.HeirloomStage == HeirloomStep.Buyer && lose.HeirloomBuyer == ll.winner &&
                  lose.HeirloomOffer >= Money.RoundNice(ll.finalPrice * 1.25), "Rakip kazandı, saati pahalıya verir");

            // Mezatı kazan: saat atölyeye gelir.
            Check(g.StartAuction(0).Ok, "Dedenin saatine teklif verilir");
            var a = g.Auction;
            guard = 0;
            while (guard++ < 400)
            {
                if (!a.PlayerLeads)
                {
                    if (!g.AuctionBid().Ok) break;
                    continue;
                }
                if (g.AuctionRivalTurn()) continue;
                if (!g.AuctionSnipe()) break;
            }
            Check(a.PlayerLeads && a.Price > lot.startPrice, "Oyuncu önde");
            money = g.State.money;
            long price = a.Price;
            int stock = g.State.inventory.Count;
            r = g.AuctionClose();
            var h = g.HeirloomWatch;
            Check(r.Ok && a.PlayerWon && g.HeirloomStage == HeirloomStep.Repair && g.State.money == money - price, "Mezat kazanıldı");
            Check(h != null && g.State.inventory.Count == stock && g.FindWatch(h.id) == null && g.FindWorkbenchWatch(h.id) == h,
                "Saat vitrine değil atölyeye geldi");
            if (h == null) return;
            Check(Reload(g).HeirloomWatch != null && Reload(g).HeirloomWatch.id == h.id && Reload(g).HeirloomStage == HeirloomStep.Repair,
                "Dedenin saati kayıtla gelir");

            // Onarım: kusurlar gidince görev biter, müze duvarının başköşesi.
            foreach (var t in Repairs.Tools)
                if (!g.State.tools.Contains(t.Id)) g.State.tools.Add(t.Id);
            int rep = g.State.reputation, prestige = g.CollectionPrestige;
            Check(!g.HeirloomEndingPending, "Son kartı henüz yok");
            r = g.RepairAll(h.id);
            Check(r.Ok && h.defects == 0 && g.HeirloomDone, "Dedenin saati onarıldı, görev bitti");
            Check(g.State.reputation == rep + Heirloom.Reputation, "Hikâye itibar getirir");
            Check(g.CollectionPrestige == prestige + Heirloom.Prestige, "Başköşe prestiji");
            Check(g.TodayNews.Any(n => n.title == Heirloom.DoneTitle) && Heirloom.Journal(g.HeirloomStage).Count == 6, "Bitiş haberi ve günlük");
            Check(g.HeirloomEndingPending && Reload(g).HeirloomEndingPending, "Son kartı bekliyor");
            Check(g.State.achievements.Contains("dede_saati"), "Dedenin Saati rozeti");
            g.MarkHeirloomEndingSeen();
            Check(!g.HeirloomEndingPending && !Reload(g).HeirloomEndingPending && Reload(g).HeirloomDone, "Son kartı bir kez gösterilir");
            SkipDay(g);
            Check(g.HeirloomDone && g.HeirloomWatch == h && !g.State.inventory.Contains(h), "Saat duvarda kalır, satılmaz");

            // Bozuk kayıt: saat varsa adım en az onarım; yoksa en çok alıcı.
            var bad = ShopGame.NewGame(4);
            bad.State.heirloomStep = (int)HeirloomStep.Done;
            bad.State.heirloom = null;
            bad.State.Normalize();
            Check(bad.HeirloomStage == HeirloomStep.Buyer, "Saati olmayan kayıt alıcı adımına döner");
            bad.State.heirloom = Heirloom.MakeWatch(5, 100);
            bad.State.heirloom.id = 999;
            bad.State.heirloomStep = (int)HeirloomStep.Flea;
            bad.State.Normalize();
            Check(bad.HeirloomStage == HeirloomStep.Repair && bad.State.nextWatchId > 999, "Saati olan kayıt onarım adımına geçer");

            // Bot: uzun oyunda hikâye biter.
            var bg = ShopGame.NewGame(9);
            var bot = new Bot();
            for (int d = 0; d < 250 && !bg.HeirloomDone; d++) Simulation.PlayDay(bg, bot);
            Check(bg.HeirloomDone, $"Bot dedenin saatini buldu (adım {bg.HeirloomStage})");
        }
    }
}
