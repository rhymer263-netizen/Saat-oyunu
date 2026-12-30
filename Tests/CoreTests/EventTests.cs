using System;
using System.Collections.Generic;
using System.Linq;
using SaatOyunu.Core;

namespace SaatOyunu.Tests
{
    /// <summary>Takvim, hırsızlık, müşteri hafızası, fuar, bit pazarı, usta sınavı, yarışma, görünüş, başarımlar.</summary>
    public static partial class Program
    {
        // ------------------------------------------------------------------
        //  Yardımcılar
        // ------------------------------------------------------------------

        /// <summary>Günü herkesi reddederek geçirir.</summary>
        private static void SkipDay(ShopGame g)
        {
            if (g.Phase == DayPhase.Morning) g.StartDay();
            int guard = 0;
            while (g.Phase == DayPhase.Open && guard++ < 500)
            {
                var n = g.Current;
                if (n != null && n.IsOpen) g.Reject();
                else if (!g.NextCustomer().Ok) break;
            }
            if (g.Phase == DayPhase.Open) g.CloseDay();
            g.AdvanceToNextDay();
        }

        /// <summary>Koşula uyan müşteriye kadar oynar (o müşteriyle bekler). Bulamazsa null.</summary>
        private static ShopGame FindCustomer(Func<Negotiation, bool> match, Action<ShopGame> setup, int seeds = 300, int days = 12)
        {
            for (int seed = 1; seed <= seeds; seed++)
            {
                var g = ShopGame.NewGame(seed);
                setup?.Invoke(g);
                for (int d = 0; d < days; d++)
                {
                    g.StartDay();
                    int guard = 0;
                    while (g.Phase == DayPhase.Open && guard++ < 500)
                    {
                        var n = g.Current;
                        if (n != null && n.IsOpen)
                        {
                            if (match(n)) return g;
                            g.Reject();
                        }
                        else if (!g.NextCustomer().Ok) break;
                    }
                    if (g.Phase == DayPhase.Open) g.CloseDay();
                    g.AdvanceToNextDay();
                    setup?.Invoke(g);
                }
            }
            return null;
        }

        /// <summary>Vitrine belli bir sınıftan saat koyar.</summary>
        private static WatchItem AddWatch(ShopGame g, WatchTier tier, long purchase = 100, WatchCondition c = WatchCondition.CokIyi)
        {
            var model = Catalog.ModelsOfTier(tier).First();
            var w = new WatchItem
            {
                id = g.State.nextWatchId++, modelId = model.Id, condition = (int)c, purchasePrice = purchase,
                acquiredDay = g.State.day, serial = Fakes.MakeSerial(model, g.State.nextWatchId),
            };
            w.listPrice = Money.RoundNice(w.MarketValue * ShopGame.DefaultMarkup);
            g.State.inventory.Add(w);
            return w;
        }

        // ------------------------------------------------------------------
        //  Takvim
        // ------------------------------------------------------------------

        private static void TestCalendar()
        {
            Check(Calendar.DateText(1) == "1 Şubat" && Calendar.DateText(28) == "28 Şubat" && Calendar.DateText(29) == "1 Mart",
                "Takvim: ay 28 gün, oyun 1 Şubat'ta başlar");
            Check(Calendar.MonthOf(1 + 28 * 11) == 0 && Calendar.MonthOf(1 + 28 * 12) == 1, "Takvim: yıl döner");
            Check(DayEvents.WeekdayIndex(Calendar.FirstDayOfMonth(5)) == 0, "Her ay pazartesi başlar");
            Check(Calendar.SpecialOn(14)?.Id == "sevgililer", "14 Şubat Sevgililer Günü");
            int left;
            Check(Calendar.GiftSeason(11, out left)?.Id == "sevgililer" && left == 3, "Sevgililer Günü'ne 3 gün");
            Check(Calendar.GiftSeason(5, out left) == null, "Hediye sezonu dışı");
            Check(Calendar.SpecialCustomers(14) > Calendar.SpecialCustomers(12) && Calendar.SpecialCustomers(12) > 1.0,
                "Özel günde ve öncesinde kalabalık");
            Check(Calendar.GiftChance(14) > Calendar.GiftChance(5), "Özel günde hediye arayan çok");
            foreach (var s in Calendar.SpecialDays)
                Check(s.Date >= 1 && s.Date <= Calendar.MonthLength && s.Month >= 0 && s.Month < 12, "Özel gün tarihi geçerli: " + s.Id);

            for (int seed = 1; seed <= 20; seed++)
            {
                for (int m = 0; m < 14; m++)
                {
                    int first = Calendar.FirstDayOfMonth(m);
                    var days = Enumerable.Range(first, Calendar.MonthLength).ToList();
                    var fair = days.Where(d => Calendar.IsFairDay(seed, d)).ToList();
                    Check(fair.Count == 2 && DayEvents.WeekdayIndex(fair[0]) == 5 && fair[1] == fair[0] + 1, "Fuar cumartesi-pazar");
                    var comp = days.Where(d => Calendar.IsCompetitionDay(seed, d)).ToList();
                    Check(comp.Count == 1 && DayEvents.WeekdayIndex(comp[0]) == 2, "Yarışma ayda bir çarşamba");
                    Check((comp[0] - first) / 7 != (fair[0] - first) / 7, "Yarışma fuar haftasında değil");
                    var master = days.Where(d => Calendar.IsMasterVisitDay(seed, d)).ToList();
                    Check(master.Count == 1 && DayEvents.WeekdayIndex(master[0]) == 3 && master[0] > 1, "Usta ayda bir perşembe");
                    var show = days.Where(d => Calendar.IsShowDay(seed, d)).ToList();
                    Check(show.Count == 1 && DayEvents.WeekdayIndex(show[0]) == 1 && show[0] > 7, "Yayın ayda bir salı");
                    Check((show[0] - first) / 7 != (comp[0] - first) / 7, "Yayın kupa haftasında değil");
                    var flea = days.Where(Calendar.IsFleaMarketDay).ToList();
                    Check(flea.Count == 2 && flea.All(d => DayEvents.WeekdayIndex(d) == 6), "Bit pazarı ayda iki pazar");
                    Check(!flea.Intersect(fair).Any(), "Bit pazarı fuarla çakışmaz");
                }
            }

            // Hava: kış aylarında kar, yazın yok; deterministik
            int snowWinter = 0, snowSummer = 0, rain = 0, total = 0;
            for (int seed = 1; seed <= 30; seed++)
                for (int day = 3; day <= 336; day++)
                {
                    var w = Calendar.WeatherOn(seed, day);
                    Check(w == Calendar.WeatherOn(seed, day), "Hava deterministik");
                    int month = Calendar.MonthOf(day);
                    if (w == Weather.Karli && (month <= 1 || month == 11)) snowWinter++;
                    if (w == Weather.Karli && month >= 4 && month <= 8) snowSummer++;
                    if (w == Weather.Yagmurlu) rain++;
                    total++;
                }
            Check(snowWinter > 50 && snowSummer == 0, $"Kar kışın yağar ({snowWinter}/{snowSummer})");
            Check(rain > total * 0.08 && rain < total * 0.25, $"Yağmur oranı ({rain}/{total})");

            var g = ShopGame.NewGame(5);
            var entries = g.CalendarEntries(1, 28);
            Check(entries.Any(e => e.Kind == CalendarKind.Fair) && entries.Any(e => e.Kind == CalendarKind.Special)
                  && entries.Any(e => e.Kind == CalendarKind.FleaMarket) && entries.Any(e => e.Kind == CalendarKind.Competition),
                "Takvimde fuar, özel gün, bit pazarı, yarışma");
            Check(entries.Any(e => e.Kind == CalendarKind.Show), "Takvimde yayın");
            Check(entries.Any(e => e.Kind == CalendarKind.Brand), "Takvimde marka yayını");
            Check(entries.Select(e => e.Day).SequenceEqual(entries.Select(e => e.Day).OrderBy(d => d)), "Takvim sıralı");
        }

        /// <summary>Takvimdeki kendi işlerin (kira, kredi, servis, bayi), gazete, banka hesapları ve toplu sigorta.</summary>
        private static void TestCalendarAndBank()
        {
            for (int seed = 1; seed <= 10; seed++)
                for (int m = 0; m < 12; m++)
                {
                    int first = Calendar.FirstDayOfMonth(m), start = Calendar.FairStart(seed, m);
                    var fair = Calendar.Entries(seed, first, first + 27).Where(e => e.Kind == CalendarKind.Fair).ToList();
                    Check(fair.Count == 2 && fair[0].Day == start && fair[1].Day == start + 1, "Takvim fuarın iki gününü de gösterir");
                    Check(Calendar.Entries(seed, first, first + 27).Where(e => e.Kind == CalendarKind.Special).All(e => Calendar.GetSpecial(e.Id)?.Name == e.Title),
                        "Özel günün kimliği takvimde");
                }
            Check(Calendar.SceneOf(1, Weather.Karli) == "kis_karli" && Calendar.SceneOf(29, Weather.Gunesli) == "ilkbahar_gunesli"
                  && Calendar.SceneOf(1 + 28 * 4, Weather.Bulutlu) == "yaz_bulutlu" && Calendar.SceneOf(1 + 28 * 7, Weather.Yagmurlu) == "sonbahar_yagmurlu"
                  && Calendar.SceneOf(1 + 28 * 10, Weather.Gunesli) == "kis_gunesli", "Mevsim resimleri");

            // Kira günü: her pazar, bu haftanın tutarıyla; tapulu dükkânda kira yok
            var g = ShopGame.NewGame(5);
            var rents = g.CalendarEntries(1, 28).Where(e => e.Kind == CalendarKind.Rent).ToList();
            Check(rents.Count == 4 && rents.All(e => Property.IsSunday(e.Day)) && rents[0].Detail.Contains(Money.Format(g.RentDueThisWeek)), "Takvimde kira günleri");
            g.State.shops[0].owned = true;
            Check(g.CalendarEntries(1, 28).All(e => e.Kind != CalendarKind.Rent), "Kendi dükkânında kira günü yok");
            g.State.shops[0].owned = false;

            // Kredi günü ve hesaplar
            Check(g.CalendarEntries(1, 28).All(e => e.Kind != CalendarKind.Loan), "Borç yoksa kredi günü yok");
            Check(g.Borrow(1_000).Ok, "Kredi");
            var loan = g.CalendarEntries(1, 28).Where(e => e.Kind == CalendarKind.Loan).ToList();
            Check(loan.Count == 1 && loan[0].Day == g.State.day + Bank.LoanDays, "Kredinin son günü takvimde");
            Check(Bank.DebtAfter(1_000, 0) == 1_000 && Bank.DebtAfter(1_000, 1) == 1_010 && Bank.DebtAfter(1_000, 10) > 1_100 && Bank.DebtAfter(0, 10) == 0, "Borcun on gün sonrası");
            Check(Bank.SavingsAfter(10_000, 1) == 10_020 && Bank.SavingsAfter(10_000, 7) >= 10_140 && Bank.SavingsAfter(0, 7) == 0, "Kumbaranın bir hafta sonrası");
            Check(g.Wealth == g.State.money + g.State.bankSavings - g.State.bankDebt, "Servet");

            // Servet defteri her gece bir satır yazar, eskisi düşer
            Check(g.State.wealthLog.Count == 0, "Servet defteri boş başlar");
            for (int day = 0; day < ShopGame.WealthDays + 3; day++)
            {
                g.State.bankDebt = 0; // haciz karışmasın
                g.StartDay();
                while (g.Phase == DayPhase.Open) { var n = g.Current; if (n != null && n.IsOpen) g.Reject(); else if (!g.NextCustomer().Ok) break; }
                g.State.money = Math.Max(g.State.money, 5_000);
                Check(g.AdvanceToNextDay().Ok && g.State.wealthLog.Count == Math.Min(ShopGame.WealthDays, day + 1), "Servet defteri");
            }
            var old = new GameState { wealthLog = null };
            old.shops.AddRange(g.State.shops);
            old.Normalize();
            Check(old.wealthLog != null, "Eski kayıtta servet defteri açılır");

            // Gazete: aynı haber üst üste günlerde tek haber olur
            var p = ShopGame.NewGame(9);
            p.State.news.Clear();
            for (int d = 3; d <= 6; d++) p.State.news.Add(new NewsItem { day = d, title = "ŞİKÂYET", body = "pis", bad = true });
            p.State.news.Add(new NewsItem { day = 6, title = "KUR", body = "yükseldi" });
            p.State.news.Add(new NewsItem { day = 9, title = "ŞİKÂYET", body = "pis", bad = true });
            var stories = p.NewsStories();
            Check(stories.Count == 3 && stories[0].Item.day == 9 && stories[0].Days == 1 && stories[1].Item.title == "KUR"
                  && stories[2].Item.day == 6 && stories[2].FirstDay == 3 && stories[2].Days == 4, "Gazete tekrarları birleştirir");

            // Toplu sigorta
            var i = ShopGame.NewGame(3);
            AddWatch(i, WatchTier.OrtaSegment);
            AddWatch(i, WatchTier.Premium);
            long sum = i.State.inventory.Sum(w => i.InsurancePremium(w));
            Check(i.InsureAllPremium == sum && sum > 0, "Toplu prim tek tek primlerin toplamı");
            i.State.money = sum - 1;
            Check(!i.InsureAll().Ok && i.InsuredCount == 0 && i.State.money == sum - 1, "Para yetmezse hiçbiri sigortalanmaz");
            i.State.money = sum + 500;
            Check(i.InsureAll().Ok && i.State.money == 500 && i.InsuredCount == i.State.inventory.Count && i.InsureAllPremium == 0, "Hepsi sigortalandı");
            Check(!i.InsureAll().Ok && i.State.money == 500, "İkinci kez para alınmaz");

            // Kura bağlı markalar: her marka tek dövizde
            var brands = Enumerable.Range(0, Fx.Count).SelectMany(c => Fx.BrandsOf((Currency)c)).ToList();
            Check(brands.Count > 0 && brands.Distinct().Count() == brands.Count
                  && Catalog.Models.Where(m => Fx.Of(m) != null).All(m => brands.Contains(m.Brand)), "Kura bağlı markalar");
        }

        private static void TestWeatherEffects()
        {
            // Aynı oyunda yağmurlu / karlı günler ortalama daha az müşteri getirir.
            double sunny = 0, bad = 0;
            int nSunny = 0, nBad = 0;
            var g = ShopGame.NewGame(77);
            for (int day = 3; day <= 200; day++)
            {
                g.State.day = day;
                if (Calendar.SpecialCustomers(day) != 1.0) continue;
                double avg = g.TodayCustomerAverage / (DayEvents.WeekdayFactor(day) * g.TodayEvent.CustomerFactor);
                if (g.TodayWeather == Weather.Gunesli) { sunny += avg; nSunny++; }
                if (g.TodayWeather == Weather.Karli) { bad += avg; nBad++; }
                Check(!(Calendar.IsBad(g.TodayWeather) && g.TodayEvent.Id == "festival"), "Kötü havada festival olmaz");
            }
            Check(nBad > 0 && bad / nBad < sunny / nSunny * 0.7, "Karda dükkân erken kapanır: az müşteri");
            Check(Calendar.HagglerChance(Weather.Yagmurlu) < Calendar.HagglerChance(Weather.Gunesli)
                  && Calendar.WeatherWillingness(Weather.Yagmurlu) > 0, "Yağmurda gelen ciddi müşteri");
        }

        // ------------------------------------------------------------------
        //  Hediye paketi
        // ------------------------------------------------------------------

        private static void TestGiftWrap()
        {
            var g = FindCustomer(n => !n.PlayerBuys && n.Customer.Gift && !n.TryOn, x =>
            {
                if (x.State.day < 10) x.State.day = 10; // Sevgililer Günü sezonu
                x.DebugAddMoney(0);
            }, 200, 5);
            Check(g != null, "Hediye arayan müşteri geldi");
            if (g == null) return;
            var n = g.Current;
            Check(!g.GiftWrap().Ok, "Anlaşmadan paket olmaz");
            long price = n.Offer;
            Check(g.AcceptOffer().Ok && n.State == DealState.Deal && g.CanGiftWrap, "Satış sonrası paket önerilir");
            g.State.giftBoxes = 0;
            Check(!g.GiftWrap().Ok, "Kutu yoksa paket yok");
            long money = g.State.money, other = g.State.today.other;
            Check(g.BuyGiftBoxes().Ok && g.State.giftBoxes == ShopGame.GiftBoxPack
                  && g.State.money == money - ShopGame.GiftBoxPackCost && g.State.today.other == other - ShopGame.GiftBoxPackCost,
                "Hediye kutusu alındı");
            money = g.State.money;
            long rev = g.State.today.revenue;
            long bonus = ShopGame.GiftWrapBonus(price);
            Check(g.GiftWrap().Ok && g.State.money == money + bonus && g.State.today.revenue == rev + bonus && n.Wrapped,
                "Paket: müşteri fazladan öder");
            Check(g.State.giftBoxes == ShopGame.GiftBoxPack - 1 && !g.GiftWrap().Ok && g.State.stats.giftWraps == 1, "Bir kez paketlenir");
            Check(ShopGame.GiftWrapBonus(100) >= 30 && ShopGame.GiftWrapBonus(10_000_000) <= 3_000, "Paket bonusu sınırlı");

            // Hediye sezonunda alıcılar daha çok, hediye arayanlar sezonda daha çok
            int giftIn = 0, giftOut = 0, buyersIn = 0, buyersOut = 0;
            for (int seed = 1; seed <= 40; seed++)
            {
                foreach (int day in new[] { 6, 13 })
                {
                    var t = ShopGame.NewGame(seed);
                    for (int i = 0; i < 5; i++) AddWatch(t, WatchTier.Ekonomik);
                    t.State.day = day;
                    t.StartDay();
                    int guard = 0;
                    while (t.Phase == DayPhase.Open && guard++ < 200)
                    {
                        var c = t.Current;
                        if (c != null && c.IsOpen)
                        {
                            if (!c.PlayerBuys)
                            {
                                if (day == 13) { buyersIn++; if (c.Customer.Gift) giftIn++; }
                                else { buyersOut++; if (c.Customer.Gift) giftOut++; }
                            }
                            t.Reject();
                        }
                        else if (!t.NextCustomer().Ok) break;
                    }
                }
            }
            Check(giftIn / (double)Math.Max(1, buyersIn) > 0.3 && giftOut / (double)Math.Max(1, buyersOut) < 0.2,
                $"Hediye sezonunda hediye arayan çok ({giftIn}/{buyersIn} - {giftOut}/{buyersOut})");
        }

        // ------------------------------------------------------------------
        //  Gece soygunu, kasa, sigorta
        // ------------------------------------------------------------------

        private static ShopGame RobbedGame(bool insured, int safes, int watches = 6)
        {
            for (int seed = 1; seed <= 3000; seed++)
            {
                var g = ShopGame.NewGame(seed);
                g.State.inventory.Clear();
                for (int i = 0; i < watches; i++) AddWatch(g, (WatchTier)(i % 3), 100, WatchCondition.Sifir);
                g.State.day = 20;
                foreach (var w in g.State.inventory) w.insured = insured;
                if (safes >= 2) g.ActiveShop.furniture.Add("kasa");
                if (safes >= 6) g.ActiveShop.furniture.Add("buyuk_kasa");
                g.State.phase = (int)DayPhase.Evening;
                g.AdvanceToNextDay();
                if (g.State.lastRobberyDay == g.State.day) return g;
            }
            return null;
        }

        private static void TestNightRobbery()
        {
            Check(Security.RobberyChance(Districts.Get("carsi"), 0, 100_000) > Security.RobberyChance(Districts.Get("carsi"), 1, 100_000)
                  && Security.RobberyChance(Districts.Get("carsi"), 1, 100_000) > Security.RobberyChance(Districts.Get("carsi"), 2, 100_000),
                "Güvenlik soygunu azaltır");
            Check(Security.RobberyChance(Districts.Get("carsi"), 0, 1_000_000) > Security.RobberyChance(Districts.Get("carsi"), 0, 2_000),
                "Değerli vitrin hırsız çeker");

            var g = RobbedGame(true, 0);
            Check(g != null, "Gece soygunu oldu");
            if (g == null) return;
            var news = g.TodayNews.FirstOrDefault();
            Check(news != null && news.bad && news.title.Contains("HIRSIZ"), "Sabah haberi: dükkâna hırsız girdi");
            var stolen = g.State.stolen.Where(s => s.day == g.State.day).ToList();
            Check(stolen.Count >= 1 && stolen.Count <= 2 && g.State.inventory.Count == 6 - stolen.Count, "1-2 saat çalındı");
            long maxLeft = g.State.inventory.Max(w => w.MarketValue);
            Check(stolen.All(s => s.watch.MarketValue >= maxLeft), "En pahalıları çaldı");
            long value = stolen.Sum(s => s.watch.MarketValue);
            Check(g.State.today.other == Money.RoundNice(value * Security.InsurancePayout) && g.State.today.stolen == value,
                "Sigorta %70 öder");
            Check(g.State.today.moneyStart + g.State.today.other == g.State.money, "Ödeme kasaya");

            // Güvenlik kamerası kaydı: sabah izlenir, ne gittiğini ve sigortayı gösterir
            var rec = g.TodayRobbery;
            Check(rec != null && g.PendingFootage == rec && rec.shop == g.ActiveShop.districtId, "Soygunun kamera kaydı var");
            Check(rec != null && rec.taken.Count == stolen.Count && rec.value == value && rec.insurance == g.State.today.other,
                "Kayıtta çalınanlar ve sigorta doğru");
            Check(rec != null && rec.minute >= 60 && rec.minute < 300 && rec.TimeText.Length == 5, "Kayıt gece 01:00-04:59 arası");
            Check(rec != null && rec.clue >= 0 && rec.clue < Security.FootageClues.Length, "Kayıtta bir ipucu var");
            var show = g.FootageShowcase(rec);
            Check(show.Count == 6 && show.Take(stolen.Count).All(w => stolen.Any(s => s.watch == w)), "Tezgâhta önce çalınanlar, sonra kalanlar");
            g.MarkFootageSeen();
            Check(g.PendingFootage == null && g.TodayRobbery == rec, "İzlenince tekrar kendiliğinden açılmaz ama tekrar izlenebilir");
            g.State.robbery.taken.Add(null);
            g.State.Normalize();
            Check(g.TodayRobbery != null && g.TodayRobbery.taken.Count == stolen.Count && g.PendingFootage == null, "Yüklemede kayıt düzgün kalır");
            g.State.phase = (int)DayPhase.Evening;
            g.AdvanceToNextDay();
            Check(g.TodayRobbery == null, "Ertesi gün kayıt bitmiş olur");

            var safe = RobbedGame(false, 2);
            Check(safe != null, "Kasalı dükkânda da hırsız girer");
            if (safe != null)
            {
                var st = safe.State.stolen.Where(s => s.day == safe.State.day).ToList();
                var top2 = safe.State.inventory.OrderByDescending(w => w.TrueValue).Take(2).ToList();
                Check(st.All(s => top2.All(t => t.TrueValue >= s.watch.TrueValue)), "Kasadaki en değerli 2 saat kurtuldu");
                Check(safe.State.today.other == 0, "Sigortasız ödeme yok");
            }
            var allSafe = RobbedGame(false, 6, 6);
            Check(allSafe != null && allSafe.State.inventory.Count == 6 && allSafe.TodayNews.Any(n => !n.bad), "Hepsi kasadaysa hırsız eli boş");
            Check(allSafe != null && allSafe.TodayRobbery != null && allSafe.TodayRobbery.EmptyHanded && allSafe.TodayRobbery.safeSaved == 6,
                "Eli boş soygunun da kaydı var, kasa 6 saati kurtardı");

            // Saatler tek tek sigortalanır: prim piyasa değerinin %10'u, bir kerelik
            var p = ShopGame.NewGame(3);
            p.State.money = 1_000_000;
            var iw = p.State.inventory[0];
            long premium = p.InsurancePremium(iw);
            long before = p.State.money;
            Check(premium == Math.Max(Security.InsuranceMinPremium, Money.RoundNice(iw.MarketValue * 0.10)), "Prim piyasa değerinin %10'u");
            Check(p.InsureWatch(iw.id).Ok && iw.insured && p.State.money == before - premium, "Saat sigortalanır, prim bir kere ödenir");
            Check(!p.InsureWatch(iw.id).Ok && p.State.money == before - premium, "Aynı saat iki kez sigortalanmaz");
            Check(p.InsuredCount == 1 && p.State.inventory.Skip(1).All(w => !w.insured), "Diğer saatler sigortasız kalır");
            p.StartDay();
            while (p.Phase == DayPhase.Open) { var n = p.Current; if (n != null && n.IsOpen) p.Reject(); else if (!p.NextCustomer().Ok) break; }
            Check(p.InsuredCount == 1 && iw.insured, "Sigorta gün geçince sürer");
            var poor = ShopGame.NewGame(3);
            poor.State.money = 0;
            Check(!poor.InsureWatch(poor.State.inventory[0].id).Ok, "Parası yetmezse sigorta yapılmaz");

            // Sadece sigortalı saat ödenir
            var half = RobbedGame(false, 0);
            if (half != null)
            {
                var st = half.State.stolen.Where(s => s.day == half.State.day).ToList();
                Check(half.State.today.other == 0, "Sigortasız çalınan saate ödeme yok");
            }

            // İlk günlerde soygun olmaz; art arda da olmaz
            int early = 0;
            for (int seed = 1; seed <= 200; seed++)
            {
                var e = ShopGame.NewGame(seed);
                for (int d = 0; d < Security.FirstRobberyDay - 2; d++) SkipDay(e);
                if (e.State.stats.robberies > 0) early++;
            }
            Check(early == 0, "İlk günlerde soygun yok");
        }

        private static void TestStolenLotBuyBack()
        {
            var g = RobbedGame(false, 0);
            if (g == null) return;
            var st = g.State.stolen.First(s => s.day == g.State.day);
            string serial = st.watch.serial;
            st.auctionDay = g.State.day + 1;
            SkipDay(g);
            int lotIndex = g.State.auctionLots.FindIndex(l => l.stolenId == st.id);
            Check(lotIndex >= 0, "Çalınan saat mezatta çıktı");
            if (lotIndex < 0) return;
            g.DebugAddMoney(1_000_000);
            g.State.inventory.RemoveRange(0, Math.Min(2, g.State.inventory.Count));
            Check(g.StartAuction(lotIndex).Ok && g.AuctionBid().Ok, "Çalınan saate teklif");
            Check(g.AuctionClose().Ok && st.result == 1, "Çalınan saat geri alındı");
            Check(g.State.inventory.Any(w => w.serial == serial), "Aynı seri numaralı saat vitrinde");
        }

        // ------------------------------------------------------------------
        //  Yankesici
        // ------------------------------------------------------------------

        private static void SetupThieves(ShopGame g)
        {
            if (g.State.day < Security.FirstPickpocketDay) g.State.day = Security.FirstPickpocketDay;
            if (g.State.inventory.Count < 3) AddWatch(g, WatchTier.Ekonomik);
        }

        private static void TestPickpocket()
        {
            var g = FindCustomer(n => n.TryOn && n.Thief, SetupThieves, 400, 10);
            Check(g != null, "Yankesici geldi");
            if (g == null) return;
            var n = g.Current;
            Check(n.Tells.Count == Security.ThiefTells && !n.PlayerBuys, "Yankesicinin iki hareketi göze batar");
            var watch = n.Customer.Watch;
            var g2 = Reload(g);
            int rep = g.State.reputation;
            Check(g.TakeBackWatch().Ok && n.State == DealState.Left && g.FindWatch(watch.id) != null
                  && g.State.reputation == rep + Security.CatchReputation && g.State.stats.thievesCaught == 1, "\"Bir bakayım\": saat geri alındı");

            var n2 = g2.Current;
            Check(n2.Thief && n2.TryOn, "Kayıttan dönünce aynı yankesici");
            g2.ActiveShop.upgrades[(int)UpgradeType.Guvenlik] = 0;
            g2.LetTryOn();
            Check(n2.State == DealState.Left && g2.FindWatch(watch.id) == null && g2.PendingChase != null && !g2.GuardChases,
                "Aldırmazsan saatle kaçar, peşinden koşarsın");
            g2.FinishChase(false);
            Check(g2.State.stolen.Any(s => s.pickpocket), "Yetişemezsen saat çalınmış sayılır");

            var honest = FindCustomer(x => x.TryOn && !x.Thief, SetupThieves, 400, 10);
            Check(honest != null, "Dürüst müşteri de dener");
            if (honest != null)
            {
                var h = honest.Current;
                int patience = h.Patience;
                var h2 = Reload(honest);
                Check(honest.LetTryOn().Ok && h.IsOpen && !h.TryOn && h.Patience == patience + 1, "Dürüst müşteri deneyince memnun");
                var hh = h2.Current;
                Check(h2.TakeBackWatch().Ok && hh.IsOpen && hh.Patience <= patience, "Dürüst müşteriden geri almak sabrını biraz azaltır");
            }

            // Kabul etmek de denemeye izin vermek demektir
            var g3 = FindCustomer(x => x.TryOn && x.Thief, SetupThieves, 400, 10);
            if (g3 != null)
            {
                var w3 = g3.Current.Customer.Watch;
                g3.ActiveShop.upgrades[(int)UpgradeType.Guvenlik] = 0;
                g3.AcceptOffer();
                Check(g3.FindWatch(w3.id) == null && g3.State.today.sold == 0, "Yankesiciye 'tamam' dersen saatle kaçar");
            }
        }

        // ------------------------------------------------------------------
        //  Çalıntı mal ve polis
        // ------------------------------------------------------------------

        private static void TestPolice()
        {
            var g = FindCustomer(n => n.PlayerBuys && n.Customer.Watch.hot, x =>
            {
                if (x.State.day < Security.FirstHotDay) x.State.day = Security.FirstHotDay;
                x.DebugAddMoney(50_000 - x.State.money);
                x.State.inventory.Clear();
            }, 600, 10);
            Check(g != null, "Çalıntı saat getiren satıcı");
            if (g == null) return;
            var n = g.Current;
            var w = n.Customer.Watch;
            Check(n.Offer <= n.Customer.MarketValue * 0.6, "Çalıntı mal çok ucuz");
            Check(g.AcceptOffer().Ok && w.hot && w.hotNoticeDay > g.State.day && w.hotNoticeDay <= g.State.day + 3, "İlan birkaç gün içinde");
            Check(!g.IsWanted(w), "İlan henüz yok");
            int guard = 0;
            while (!g.IsWanted(w) && guard++ < 5) SkipDay(g);
            if (g.FindWatch(w.id) == null) return; // (çok nadir) ilan gecesi baskın olmaz ama soyulmuş olabilir
            Check(g.IsWanted(w) && g.TodayNews.Any(x => x.title.Contains("KAYIP MAL")), "Kayıp mal ilanı çıktı");
            AuctionSale sale;
            Check(!g.SellAtAuction(w.id, out sale).Ok, "Mezat çalıntı malı kabul etmez");

            var keep = Reload(g);
            int rep = g.State.reputation;
            Check(g.TurnInToPolice(w.id).Ok && g.FindWatch(w.id) == null && g.State.reputation == rep + Security.TurnInReputation,
                "Polise teslim: itibar");

            // Saklarsan baskın gelebilir
            keep.State.reputation = 100;
            var kw = keep.FindWatch(w.id);
            for (int i = 0; i < 40 && keep.FindWatch(w.id) != null; i++) SkipDay(keep);
            Check(keep.FindWatch(w.id) == null && keep.State.reputation < 100, "Polis baskını: saate el konur, itibar düşer");
        }

        // ------------------------------------------------------------------
        //  Müşteri hafızası, ünlü müşteri
        // ------------------------------------------------------------------

        private static void TestRegulars()
        {
            var c = new Customer { Name = "Ahmet Abi", Look = 42, Female = false, Tier = WatchTier.Ekonomik };
            var list = new List<RegularCustomer>();
            Regulars.Remember(list, c, "mahalle", 3, 1);
            Regulars.Remember(list, c, "mahalle", 5, 1);
            Check(list.Count == 1 && list[0].visits == 2 && list[0].mood == 1, "Müşteri hatırlanır");
            Check(Regulars.IsRipOff(true, 40, 100) && !Regulars.IsRipOff(true, 70, 100) && Regulars.IsRipOff(false, 150, 100),
                "Kazık fiyat tanımı");
            Check(Regulars.IsFair(true, 70, 100) && Regulars.IsFair(false, 120, 100) && !Regulars.IsFair(false, 140, 100), "Adil fiyat");

            // Hatırlanan müşteriler geri döner, onları tanırız
            int returning = 0, good = 0, total = 0;
            double goodPatience = 0, normalPatience = 0;
            int nGood = 0, nNormal = 0;
            for (int seed = 1; seed <= 30; seed++)
            {
                var g = ShopGame.NewGame(seed);
                for (int i = 0; i < 20; i++)
                    g.State.regulars.Add(new RegularCustomer
                    {
                        name = "Sadık " + i, look = 1000 + i, tier = 1, district = g.ActiveShop.districtId, mood = i % 2 == 0 ? 1 : -1, lastDay = -10,
                    });
                for (int d = 0; d < 5; d++)
                {
                    g.StartDay();
                    int guard = 0;
                    while (g.Phase == DayPhase.Open && guard++ < 300)
                    {
                        var n = g.Current;
                        if (n != null && n.IsOpen)
                        {
                            total++;
                            if (n.Customer.IsRegular)
                            {
                                returning++;
                                Check(n.Customer.Name.StartsWith("Sadık"), "Geri gelen müşterinin adı hatırlanır");
                                if (n.Customer.LikesYou) { good++; goodPatience += n.MaxPatience; nGood++; }
                            }
                            else if (!n.TryOn) { normalPatience += n.MaxPatience; nNormal++; }
                            g.Reject();
                        }
                        else if (!g.NextCustomer().Ok) break;
                    }
                    g.AdvanceToNextDay();
                }
            }
            Check(returning > total * 0.05 && returning < total * 0.25, $"Bazı müşteriler geri döner ({returning}/{total})");
            Check(nGood > 0 && goodPatience / nGood > normalPatience / nNormal + 1, "Memnun müşteri daha sabırlı");

            // Kazık fiyata alınca itibar düşer ve müşteri küser
            var r = FindCustomer(n => n.PlayerBuys && !n.Customer.Watch.fake && !n.Customer.Watch.hot && n.Customer.Celebrity == null, x =>
            {
                x.DebugAddMoney(10_000 - x.State.money);
                x.State.inventory.Clear();
            }, 50, 3);
            if (r != null)
            {
                var n = r.Current;
                n.Reservation = 1; // satıcı ne verirsen razı (test)
                int rep = r.State.reputation;
                long low = Money.RoundNice(n.Customer.MarketValue * 0.3);
                while (n.IsOpen && n.Patience > 0) r.Counter(Math.Max(10, low));
                if (n.State == DealState.Deal && n.FinalPrice < n.Customer.MarketValue * Regulars.RipOffBuyRatio)
                {
                    Check(r.State.reputation <= rep - Regulars.RipOffReputation + 1, "Kazık: itibar düşer");
                    Check(r.State.regulars.Any(x => x.name == n.Customer.Name && x.mood < 0), "Kazıklanan müşteri küser");
                }
            }
        }

        private static void TestCelebrity()
        {
            var g = FindCustomer(n => n.Customer.Celebrity != null, x =>
            {
                x.State.reputation = Math.Max(x.State.reputation, 200);
                if (x.State.day < 10) x.State.day = 10;
                if (x.State.inventory.Count < 4) { AddWatch(x, WatchTier.Ekonomik); AddWatch(x, WatchTier.Markasiz); }
            }, 60, 40);
            Check(g != null, "Ünlü müşteri geldi");
            if (g == null) return;
            var n = g.Current;
            Check(!n.PlayerBuys && n.Customer.Kind == CustomerKind.Buyer && !n.TryOn, "Ünlü saat almaya gelir");
            var bad = Reload(g);
            int followers = g.State.followers, rep = g.State.reputation;
            // Adil fiyat: değerine yakın sat
            n.Reservation = n.Customer.MarketValue * 2;
            var check = g.Counter(Money.RoundNice(n.Customer.MarketValue * 1.0));
            if (n.State == DealState.Deal && n.FinalPrice <= n.Customer.MarketValue * Regulars.CelebrityFairRatio)
                Check(g.State.followers > followers && g.State.stats.celebrityPhotos == 1 && g.State.reputation > rep,
                    "Ünlüyle fotoğraf: takipçi ve itibar");

            // Kazık: basına yansır
            var bn = bad.Current;
            bn.Reservation = bn.Customer.MarketValue * 3;
            bn.ListPrice = bn.Customer.MarketValue * 3;
            bad.Customer().Watch.listPrice = bn.ListPrice;
            int brep = bad.State.reputation;
            bad.Counter(Money.RoundNice(bn.Customer.MarketValue * 2));
            if (bn.State == DealState.Deal)
                Check(bad.State.reputation < brep && bad.TodayNews.Any(x => x.bad), "Ünlüyü kazıklarsan kötü basın");
            Check(bad.State.lastCelebrityDay == bad.State.day || bn.IsOpen, "Ünlü günü kaydedilir");
        }

        private static Customer Customer(this ShopGame g) => g.Current.Customer;

        // ------------------------------------------------------------------
        //  Fuar ve bit pazarı
        // ------------------------------------------------------------------

        private static void TestFair()
        {
            var g = ShopGame.NewGame(9);
            g.DebugAddMoney(1_000_000);
            g.State.inventory.Clear();
            int start = Calendar.FairStart(g.State.seed, 0);
            g.State.day = start - 1;
            Check(!g.FairOpen && g.FairOfferIndices(0).Count == 0 && !g.BuyFairOffer(0).Ok, "Fuar günü değil");
            g.State.day = start;
            Check(g.FairOpen, "Fuar açık");
            for (int s = 0; s < Markets.PartsStand; s++)
                Check(g.FairOfferIndices(s).Count == Markets.StandWatches, "Her standda 4 saat");
            var vintage = g.FairOfferIndices(2).Select(i => g.State.fairOffers[i]).ToList();
            Check(vintage.All(o => o.defects != 0 && o.price < o.MarketValue * 0.7), "Vintage: bakım ister, ucuz");
            var swiss = g.FairOfferIndices(0).Select(i => g.State.fairOffers[i]).ToList();
            Check(swiss.All(o => o.price >= o.MarketValue * 0.79 && o.price <= o.MarketValue * 0.91), "İsviçre: fuar fiyatı");

            int idx = g.FairOfferIndices(1)[0];
            var offer = g.State.fairOffers[idx];
            long money = g.State.money;
            Check(g.BuyFairOffer(idx).Ok && offer.sold && g.State.inventory.Count == 1 && g.State.money == money - offer.price
                  && g.State.today.spent == offer.price, "Fuardan saat alındı");
            Check(!g.BuyFairOffer(idx).Ok, "Satılan saat ikinci kez alınamaz");

            // Pazar günü stok aynı kalır
            g.State.day = start + 1;
            Check(g.FairOpen && g.State.fairOffers[idx].sold && g.FairOfferIndices(0).Count == Markets.StandWatches, "Fuarın 2. günü aynı stok");
            // Malzeme indirimli
            long fairPrice = ShopGame.FairSupplyPrice(WatchDefect.Kirli, 1);
            Check(fairPrice < Repairs.SupplyPrice(WatchDefect.Kirli, 1), "Fuarda malzeme indirimli");
            int have = g.SupplyCount(WatchDefect.Kirli, 1);
            Check(g.BuyFairSupply(WatchDefect.Kirli, 1, 2).Ok && g.SupplyCount(WatchDefect.Kirli, 1) == have + 2, "Fuardan malzeme");

            // Sonraki ay yeni fuar
            g.State.day = Calendar.FairStart(g.State.seed, 1);
            Check(g.FairOpen && g.FairOfferIndices(1).All(i => !g.State.fairOffers[i].sold), "Gelecek ay yeni fuar");
        }

        private static void TestFleaMarket()
        {
            // İstatistik: çoğu hurda, arada taklit, nadiren cevher
            int gems = 0, fakes = 0, junk = 0, total = 0;
            for (int seed = 1; seed <= 200; seed++)
            {
                foreach (var item in Markets.GenerateFlea(Rng.For(seed, 7, 44), 2))
                {
                    total++;
                    if (item.fake) { fakes++; Check(item.price < Catalog.MarketValue(item.Model, WatchCondition.Iyi) * 0.35, "Taklit kelepir görünür"); }
                    else if (item.Model.Tier >= WatchTier.OrtaSegment) { gems++; Check(item.price <= item.TrueValue * 0.31, "Cevher çok ucuz"); }
                    else { junk++; Check(item.price >= item.TrueValue * 0.8, "Hurda değerinden pahalı"); }
                    Check(!string.IsNullOrEmpty(Markets.VagueName(item)) && !Markets.VagueName(item).Contains(item.Model.Name),
                        "Uzaktan bakınca model belli olmaz");
                }
            }
            Check(junk > total * 0.6 && gems > total * 0.1 && gems < total * 0.25 && fakes > 0, $"Bit pazarı dağılımı ({junk}/{gems}/{fakes})");

            var g = ShopGame.NewGame(4);
            g.DebugAddMoney(100_000);
            g.State.inventory.Clear();
            g.State.day = 6;
            Check(!g.FleaOpen && g.FleaItems.Count == 0, "Bit pazarı sadece pazar");
            g.State.day = 7;
            Check(g.FleaOpen && g.FleaItems.Count == Markets.FleaStalls * Markets.FleaItemsPerStall && g.FleaLooksLeft == Markets.FleaLooks,
                "Bit pazarı kuruldu");
            var items = g.FleaItems;
            Check(g.LookAtFlea(0).Ok && items[0].looked && g.FleaLooksLeft == Markets.FleaLooks - 1, "Yakından bakıldı");
            for (int i = 1; i < items.Count; i++) g.LookAtFlea(i);
            Check(g.FleaLooksLeft == 0 && items.Count(x => x.looked) == Markets.FleaLooks && !g.LookAtFlea(items.Count - 1).Ok,
                "Bakma hakkı sınırlı");
            int gem = items.FindIndex(x => !x.fake && x.Model.Tier >= WatchTier.OrtaSegment);
            if (gem >= 0)
            {
                Check(g.BuyFlea(gem).Ok && g.State.stats.gemsFound == 1, "Hazine bulundu");
                Check(!g.BuyFlea(gem).Ok, "Satılan ikinci kez alınamaz");
            }
            int fake = items.FindIndex(x => x.fake && !x.sold);
            if (fake >= 0)
            {
                bool looked = items[fake].looked;
                Check(g.BuyFlea(fake).Ok && g.State.inventory.Last().fake && g.State.inventory.Last().fakeKnown == looked,
                    "Bakılan taklit belli, bakılmayan sürpriz");
            }
            g.State.rareTools.Add("usta_lupu");
            g.State.day = 28;
            Check(g.FleaLooksLeft == Markets.FleaLooks + 3, "Usta lupu: daha çok bakma hakkı");
        }

        // ------------------------------------------------------------------
        //  Usta sınavı ve tamirci yarışması
        // ------------------------------------------------------------------

        private static ShopGame AtMasterVisit(int seed, int month)
        {
            var g = ShopGame.NewGame(seed);
            g.State.day = Calendar.MasterVisitDay(seed, month);
            return g;
        }

        private static void TestMasterExam()
        {
            var g = AtMasterVisit(11, 0);
            Check(g.MasterVisitToday, "Usta sabah geldi");
            WatchDefect d1, d2;
            var w1 = g.ExamWatch(out d1);
            var w2 = g.ExamWatch(out d2);
            Check(w1.modelId == w2.modelId && d1 == d2 && Repairs.Has(w1.defects, d1), "Sınav saati her seferinde aynı");
            Check(g.FindWatch(w1.id) == null, "Sınav saati vitrine girmez");

            var look = Reload(g);
            Check(look.ExamLooksLeft == 2 && look.ExamInspect(Contests.Look.Dinle).Ok && look.ExamInspect(Contests.Look.Dinle).Ok && look.ExamLooksLeft == 1,
                "Aynı yere iki kez bakmak hak yemez");
            Check(look.ExamInspect(Contests.Look.Kayis).Ok && !look.ExamInspect(Contests.Look.Isik).Ok && look.ExamLooksLeft == 0, "İki muayene hakkı");
            look = Reload(look);
            Check(look.ExamLooked(Contests.Look.Kayis) && !look.ExamDiagnosed, "Muayene kayıtta kalır");
            Check(look.ExamDiagnose(d1).Ok && look.ExamKnown && !look.ExamDiagnose(d1).Ok && !look.ExamInspect(Contests.Look.Isik).Ok, "Doğru teşhis, tek cevap");
            var wrong = Reload(g);
            Check(!wrong.ExamDiagnose(Repairs.All.First(r => r.Defect != d1).Defect).Ok && wrong.ExamDiagnosed && !wrong.ExamKnown, "Yanlış teşhis");

            var fail = Reload(g);
            Check(!fail.FinishExam(0.5).Ok && !fail.State.rareTools.Any() && !fail.MasterVisitToday, "2 yıldız ya da az: nadir alet yok");

            var declined = Reload(g);
            declined.StartDay();
            Check(declined.State.examStars == -1 && !declined.MasterVisitToday, "Cevap vermeden açarsan usta gider");

            int rep = g.State.reputation;
            Check(g.FinishExam(1.0).Ok && g.State.rareTools.Contains("usta_lupu") && g.State.examsPassed == 1 && g.State.reputation > rep,
                "3 yıldız: ustanın lupu");
            Check(!g.MasterVisitToday && !g.FinishExam(1.0).Ok, "Ayda bir sınav");

            g.State.day = Calendar.MasterVisitDay(11, 1);
            g.State.phase = (int)DayPhase.Morning;
            Check(g.FinishExam(1.0).Ok && g.State.rareTools.Contains("altin_tornavida"), "İkinci sınav: altın tornavida");
            Check(Contests.RepairHardness(g.State.rareTools) < 1f, "Altın tornavida bakımı kolaylaştırır");
            foreach (var id in new[] { "cay_bardagi", "usta_muhru" })
            {
                g.State.day = Calendar.MasterVisitDay(11, g.State.examsPassed);
                Check(g.NextExamReward.Id == id && g.FinishExam(1.0).Ok && g.State.rareTools.Contains(id), "Sıradaki hediye: " + id);
            }
            g.State.day = Calendar.MasterVisitDay(11, g.State.examsPassed);
            int before = g.SupplyCount(WatchDefect.Bozuk, 4);
            Check(g.FinishExam(1.0).Ok && g.SupplyCount(WatchDefect.Bozuk, 4) == before + 2, "Sonra: İsviçre parça seti");
            Check(g.State.examsPassed == 5 && Contests.RankName(5) == "Başusta" && Contests.SealsToNext(5) == 0, "Beş mühür: Başusta");
            Check(Contests.RankName(0) == "Çırak" && Contests.RankName(1) == "Kalfa" && Contests.SealsToNext(1) == 2 && Contests.RankName(4) == "Usta",
                "Defterdeki unvanlar");

            // Teşhis: iki muayeneyle dört derdin hepsi ayırt edilebilir (kulak + ışık + kayış: her dert bir yerde görünür)
            foreach (var r in Repairs.All)
            {
                var others = Repairs.All.Where(x => x.Defect != r.Defect).ToList();
                Check(others.All(o => Enumerable.Range(0, 3).Any(k =>
                    Contests.LookText((Contests.Look)k, r.Defect) != Contests.LookText((Contests.Look)k, o.Defect))), "Muayene derdi ele verir: " + r.Name);
            }
            Check(Contests.HardnessOf(true) < Contests.HardnessOf(false), "Doğru teşhis tamiri rahatlatır");

            // Lupla satıcının saatini incelemek sabrını yemez
            var lupu = FindCustomer(n => n.PlayerBuys, x => { if (!x.State.rareTools.Contains("usta_lupu")) x.State.rareTools.Add("usta_lupu"); }, 20, 2);
            if (lupu != null)
            {
                var n = lupu.Current;
                int p = n.Patience;
                lupu.InspectCurrent(FakeCheck.Serial);
                lupu.InspectCurrent(FakeCheck.Movement);
                Check(n.Patience == p, "Lupla inceleme sabır yemez");
            }
        }

        /// <summary>
        /// Telefonda oyun tohumu her sayı olabilir (eksi de). Günler oynanırken oyunun ekranlara verdiği bütün bilgiler
        /// her aşamada okunur; hiçbiri hata vermemeli.
        /// </summary>
        private static void TestAnySeed()
        {
            var infos = typeof(ShopGame).GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)
                .Where(p => p.CanRead && p.GetIndexParameters().Length == 0).ToList();
            Check(infos.Count > 40, "Okunacak bilgi var: " + infos.Count);
            foreach (int seed in new[] { int.MinValue, int.MinValue + 1, -987654321, -7919, -97, -12, -1, 0, int.MaxValue })
            {
                var broken = new HashSet<string>();
                void Look(ShopGame x)
                {
                    foreach (var p in infos)
                        try
                        {
                            p.GetValue(x);
                        }
                        catch (System.Reflection.TargetInvocationException e)
                        {
                            broken.Add(p.Name + " (" + e.InnerException.GetType().Name + ")");
                        }
                }

                var g = ShopGame.NewGame(seed);
                for (int d = 0; d < 45; d++)
                {
                    g.DebugAddMoney(5_000); // iflas etmesin
                    Look(g);
                    g.StartDay();
                    Look(g);
                    int guard = 0;
                    while (g.Phase == DayPhase.Open && guard++ < 500)
                    {
                        if (g.Current != null && g.Current.IsOpen) g.Reject();
                        else if (!g.NextCustomer().Ok) break;
                    }
                    if (g.Phase == DayPhase.Open) g.CloseDay();
                    Look(g);
                    g.AdvanceToNextDay();
                }
                Check(broken.Count == 0, "Tohum " + seed + ": okunamayan bilgi " + string.Join(", ", broken));
                Check(g.State.day == 46, "Tohum " + seed + ": günler ilerledi (" + g.State.day + ")");
                for (int month = 0; month < 14; month++)
                {
                    var u = AtMasterVisit(seed, month);
                    Check(u.MasterVisitToday && Contests.ExamStories.Contains(u.ExamStory), "Tohum " + seed + ": ustanın hikâyesi, ay " + month);
                }
            }
        }

        private static ShopGame AtCup(int seed, int month)
        {
            var g = ShopGame.NewGame(seed);
            g.State.day = Calendar.CompetitionDay(seed, month);
            g.DebugAddMoney(100_000);
            return g;
        }

        private static void TestCompetition()
        {
            var g = ShopGame.NewGame(13);
            int day = Calendar.CompetitionDay(13, 0);
            g.State.day = day - 1;
            Check(!g.CompetitionToday && !g.EnterCompetition().Ok, "Kupa günü değil");
            g = AtCup(13, 0);
            Check(g.CompetitionToday && g.PlayMatch(1.0) == null, "Kupa bugün; girmeden maç yok");
            Check(g.Cup.Watches.Count == Bracket.Rounds && g.Cup.Defects.Distinct().Count() == Bracket.Rounds, "Üç farklı tamir");
            Check(g.LastChampion.Id == "kenan", "İlk kupanın son şampiyonu Kenan");
            var lose = Reload(g);
            long money = g.State.money, fee = g.CompetitionFee;
            Check(g.EnterCompetition().Ok && g.State.money == money - fee && g.State.today.other == -fee && g.CompetitionRunning,
                "Katılım ücreti");
            Check(!g.CompetitionToday && !g.EnterCompetition().Ok, "İki kez katılınmaz");
            int rep = g.State.reputation;
            var leaves = g.Cup.Leaves.ToList();
            for (int k = 0; k < Bracket.Rounds; k++)
            {
                var rival = g.CupRival;
                Check(g.CupRound == k && rival != null, "Sıradaki rakip belli");
                g = Reload(g); // kupanın ortasında oyunu kapatıp aç: ağaç ve rakip aynı
                Check(g.CompetitionRunning && g.Cup.Leaves.SequenceEqual(leaves) && g.CupRival == rival, "Kayıttan dönünce ağaç aynı");
                var m = g.PlayMatch(1.0);
                Check(m.Won && m.Rival == rival && m.Round == k && m.Over == (k == 2) && g.RecordOf(rival.Id).wins == 1, "Tur geçildi");
            }
            Check(g.State.competitionPlace == 1 && g.Cups == 1 && g.State.reputation == rep + Contests.PlaceReputation[0]
                  && g.LastChampion == null && g.State.cupChampion == "sen", "Birincilik: kupa ve itibar");
            Check(g.State.money == money - fee + fee * Contests.PrizeMultiplier[0], "Birincilik ödülü");
            Check(g.PlayMatch(1.0) == null && !g.CompetitionRunning && g.CompetitionDoneToday, "Sonuç bir kez");

            lose.EnterCompetition();
            var first = lose.PlayMatch(0.1);
            Check(!first.Won && first.Over && first.Place == 5 && lose.State.trophies.Count == 0 && lose.RecordOf(first.Rival.Id).losses == 1,
                "Çeyrek finalde elendi: derece yok");
            Check(lose.LastChampion != null && lose.PlayMatch(1.0) == null, "Kupayı bir rakip aldı");

            var second = AtCup(13, 1);
            second.EnterCompetition();
            second.PlayMatch(1.0);
            int before = second.State.reputation;
            var semi = second.PlayMatch(0.0);
            Check(semi.Over && semi.Place == 3 && semi.Prize == 0 && second.State.reputation == before + Contests.PlaceReputation[2], "Yarı finalde elendi: bronz");
            var third = AtCup(13, 2);
            third.EnterCompetition();
            third.PlayMatch(1.0);
            third.PlayMatch(1.0);
            long had = third.State.money;
            var fin = third.PlayMatch(0.0);
            Check(fin.Over && fin.Place == 2 && fin.Prize == third.CompetitionFee * Contests.PrizeMultiplier[1] && third.State.money == had + fin.Prize, "Final kaybı: gümüş");

            // Ağaç: her kupada herkes bir kez, ilk rakip acemilerden, Kenan öteki yarıda; sonuçlar tutarlı
            var easy = new HashSet<string> { "arda", "sabri", "ayten" };
            int kenanFinal = 0, kenanWins = 0, n = 0;
            for (int seed = 1; seed <= 60; seed++)
                for (int m = 0; m < 6; m++)
                {
                    var b = new Bracket(seed, Calendar.CompetitionDay(seed, m), 46, 2);
                    Check(b.Leaves.Distinct().Count() == Bracket.Size && b.Leaves[b.PlayerLeaf] == Bracket.Player, "Sekiz ayrı kişi");
                    var none = new List<double>();
                    Check(easy.Contains(Rivals.All[b.Opponent(0, none)].Id), "İlk rakip acemilerden");
                    Check(Array.IndexOf(b.Leaves, 0) / 4 != b.PlayerLeaf / 4, "Kenan öteki yarıda");
                    Check(b.Opponent(1, none) == Bracket.Unknown && b.Champion(none) == Bracket.Unknown && !b.Over(none), "Oynanmayan maç belli değil");
                    var all = new List<double> { 1, 1, 1 };
                    Check(b.PlaceOf(all) == 1 && b.Champion(all) == Bracket.Player && b.Opponent(2, new List<double> { 1, 1 }) >= 0, "Hepsini kazanan şampiyon");
                    var lost = new List<double> { 0 };
                    int champ = b.Champion(lost);
                    Check(b.Over(lost) && b.PlaceOf(lost) == 5 && champ >= 0, "Elenince ağacın kalanı oynanır");
                    n++;
                    if (Rivals.All[b.Opponent(2, new List<double> { 1, 1 })].Id == "kenan") kenanFinal++;
                    if (champ == 0) kenanWins++;
                    for (int r = 0; r < Rivals.All.Count; r++)
                        for (int k = 0; k < Bracket.Rounds; k++)
                            Check(b.ScoreOf(r, k) >= 0.3 && b.ScoreOf(r, k) <= 0.97, "Rakip puanı sınırda");
                }
            Check(kenanFinal > n * 0.75 && kenanFinal < n, $"Finalde çoğunlukla Kenan ({kenanFinal}/{n})");
            Check(kenanWins > n * 0.6, $"Kenan çoğu kupayı alır ({kenanWins}/{n})");
            Check(Rivals.All.Select(r => r.Id).Distinct().Count() == 7 && Rivals.All.All(r => r.Before.Length > 0 && r.Wins.Length > 0 && r.Loses.Length > 0),
                "Yedi rakip, hepsinin lafı var");

            // Kupa her anlaşmada itibar şansı ekler (sadece pozitif)
            Check(Contests.TrophyRepChance > 0, "Kupa kalıcı itibar getirir");
        }

        /// <summary>"Kaç Para Eder?": beş saat, en yakın tahmin, telefon hakkı, ödül ve üç günlük ün.</summary>
        private static void TestBrandShow()
        {
            for (int seed = 1; seed <= 40; seed++)
                for (int month = 0; month < 12; month++)
                {
                    int d = Calendar.BrandDay(seed, month);
                    Check(Calendar.MonthNumber(d) == month && d != Calendar.ShowDay(seed, month) && !Calendar.IsCompetitionDay(seed, d + 1), "Marka yayını kendi salısında");
                }
            var g = ShopGame.NewGame(17);
            int day = Calendar.BrandDay(17, 0);
            g.State.day = day - 1;
            Check(!g.BrandToday && !g.EnterBrand().Ok, "Yayın günü değil");
            g.State.day = day;
            Check(g.BrandToday && g.AnswerBrand(0) == null && !g.BrandReveal().Ok, "Yayın bugün; girmeden cevap yok");
            var bad = Reload(g);
            Check(g.EnterBrand().Ok && g.BrandRunning && !g.EnterBrand().Ok, "Yayına bir kez girilir");
            long money = g.State.money;
            BrandTurn t = null;
            for (int i = 0; i < BrandShow.Rounds; i++)
            {
                g = Reload(g);
                var r = g.BrandRounds[i];
                Check(g.BrandRoundIndex == i && g.BrandStage == 0, "Kayıttan dönünce aynı saat, baştan");
                if (i == 1)
                {
                    Check(g.UseBrandHint().Ok && g.BrandHintNow && !g.UseBrandHint().Ok && g.AnswerBrand(r.Removed[0]) == null, "Usta iki yanlış şıkkı eler");
                    Check(g.BrandReveal().Ok && Reload(g).BrandStage == 1, "Aşama kayıtta kalır");
                }
                if (i == 2) Check(g.BrandReveal().Ok && g.BrandReveal().Ok && !g.BrandReveal().Ok, "Üç aşama");
                t = g.AnswerBrand(r.Answer);
                Check(t.Right[0] && t.Points[0] == (i == 1 ? 2 : i == 2 ? 1 : i == 4 ? 6 : 3) && t.Brand == r.Model.Brand, "Erken bilen çok alır");
            }
            Check(t.Over && t.Place == 1 && g.State.brandWins == 1 && g.State.money == money + t.Prize && t.Prize == g.ShowPrize && g.AnswerBrand(0) == null, "Birincinin ödülü");
            Check(g.ShowCustomers == PriceShow.FameCustomers, "Ekranda görenler uğrar");

            bad.EnterBrand();
            BrandTurn last = null;
            for (int i = 0; i < BrandShow.Rounds; i++) last = bad.AnswerBrand((bad.BrandRounds[i].Answer + 1) % 4);
            Check(last.Over && last.Points[0] == 0 && last.Place > 1 && bad.State.brandWins == 0, "Hiç bilmeyen kazanamaz");

            foreach (var m in Catalog.Models)
                if (m.IsBranded) Check(WatchFaces.Get(m.Id)?.Brand != null, "Marka yazısının yeri belli (" + m.Id + ")");
            int points = 0, games = 0;
            for (int seed = 1; seed <= 60; seed++)
                for (int tier = 1; tier <= 5; tier++)
                {
                    var guests = PriceShow.PickGuests(Rng.For(seed, 9, 1));
                    var rounds = BrandShow.Make(Rng.For(seed, 9, 2), tier, guests);
                    Check(rounds.Count == BrandShow.Rounds && rounds.Select(r => r.Model.Id).Distinct().Count() == BrandShow.Rounds, "Beş ayrı saat");
                    for (int i = 0; i < rounds.Count; i++)
                    {
                        var r = rounds[i];
                        Check(r.Choices.Distinct().Count() == 4 && r.Choices[r.Answer] == r.Model.Brand && !r.Removed.Contains(r.Answer) && r.Removed[0] != r.Removed[1], "Dört ayrı şık");
                        var p = BrandShow.Points(r, i, 0);
                        points += p[1] + p[2];
                    }
                    games += 2;
                }
            Check(points > games * 4 && points < games * 8, $"Konuklar makul puan alır ({points / (double)games:0.0})");
        }

        private static void TestPriceShow()
        {
            var g = ShopGame.NewGame(17);
            int day = Calendar.ShowDay(17, 0);
            g.State.day = day - 1;
            Check(!g.ShowToday && !g.EnterShow().Ok, "Yayın günü değil");
            g.State.day = day;
            Check(g.ShowToday && g.GuessPrice(100) == null, "Yayın bugün; girmeden tahmin yok");
            var bad = Reload(g);
            Check(g.EnterShow().Ok && g.ShowRunning && !g.ShowToday && !g.EnterShow().Ok, "Yayına bir kez girilir");
            long money = g.State.money;
            int rep = g.State.reputation, followers = g.State.followers;
            Check(g.UseShowHint().Ok && g.ShowHintNow && !g.UseShowHint().Ok, "Telefon hakkı bir kez");
            ShowTurn t = null;
            for (int i = 0; i < PriceShow.Rounds; i++)
            {
                g = Reload(g);
                Check(g.ShowRoundIndex == i, "Kayıttan dönünce aynı saat");
                t = g.GuessPrice(g.ShowRounds[i].Value);
                Check(t.Winner == 0 && t.Bullseye[0] && t.Points[0] == (i == PriceShow.Rounds - 1 ? 3 : 2), "Tam isabet puanı");
            }
            Check(!g.ShowHintNow && t.Over && t.Place == 1 && g.State.showWins == 1 && g.State.money == money + t.Prize && t.Prize == g.ShowPrize
                  && g.State.reputation == rep + t.Reputation && g.State.followers == followers + t.Followers, "Birincinin ödülü");
            Check(g.ShowCustomers == PriceShow.FameCustomers && g.GuessPrice(1) == null, "Üç gün fazla müşteri; yayın bitti");
            g.State.day += PriceShow.FameDays;
            Check(g.ShowCustomers == 0, "Ün geçer");

            bad.EnterShow();
            ShowTurn last = null;
            for (int i = 0; i < PriceShow.Rounds; i++) last = bad.GuessPrice(0);
            Check(last.Over && last.Place == 3 && last.Prize == 0 && bad.ShowCustomers == 0, "En uzak tahminler: üçüncü");

            int guestBulls = 0, total = 0;
            for (int seed = 1; seed <= 60; seed++)
                for (int tier = 1; tier <= 4; tier++)
                {
                    var guests = PriceShow.PickGuests(Rng.For(seed, 9, 1));
                    Check(guests[0] != guests[1], "İki ayrı konuk");
                    var rounds = PriceShow.Make(Rng.For(seed, 9, 2), tier, guests);
                    Check(rounds.Count == PriceShow.Rounds && rounds.Select(r => r.Watch.modelId).Distinct().Count() == PriceShow.Rounds, "Beş ayrı saat");
                    foreach (var r in rounds)
                    {
                        Check(r.Low < r.HintLow && r.HintLow < r.Value && r.Value < r.HintHigh && r.HintHigh < r.High, "Fiyat cetvelin ve ipucunun içinde");
                        Check(PriceShow.PriceAt(r, 0) == r.Low && PriceShow.PriceAt(r, 1) == r.High, "Cetvelin uçları");
                        long prev = 0;
                        double best = 9;
                        for (int k = 0; k <= 200; k++)
                        {
                            long p = PriceShow.PriceAt(r, k / 200.0);
                            Check(p >= prev, "Cetvel artar");
                            prev = p;
                            best = Math.Min(best, PriceShow.Off(p, r.Value));
                        }
                        Check(best < 0.04, "Doğru fiyata cetvelden ulaşılır");
                        foreach (var x in r.Guesses) { total++; if (PriceShow.IsBull(x, r.Value)) guestBulls++; }
                    }
                }
            Check(guestBulls > total * 0.1 && guestBulls < total * 0.45, $"Konuklar bazen tam bilir ({guestBulls}/{total})");
        }

        // ------------------------------------------------------------------
        //  Görünüş ve başarımlar
        // ------------------------------------------------------------------

        private static void TestLooks()
        {
            var g = ShopGame.NewGame(21);
            g.DebugAddMoney(1_000_000);
            Check(Looks.Quality(g.ActiveShop) == 0 && Looks.RichBonus(g.ActiveShop) == 0, "Başta sade görünüş");
            long money = g.State.money;
            long cost = g.LookCost(LookPart.Wall, 3);
            Check(g.BuyLook(LookPart.Wall, 3).Ok && g.ActiveShop.wall == 3 && g.State.money == money - cost && g.State.today.invested == cost,
                "Duvar boyandı");
            Check(g.BuyLook(LookPart.Wall, 3).Ok && g.State.money == money - cost, "Aynı seçim tekrar ödenmez");
            g.BuyLook(LookPart.Glass, 2);
            g.BuyLook(LookPart.Sign, 2);
            g.BuyLook(LookPart.Floor, 3);
            Check(Looks.Quality(g.ActiveShop) == Looks.MaxQuality && Math.Abs(Looks.RichBonus(g.ActiveShop) - 0.2) < 1e-9, "Lüks görünüş zengin müşteri çeker");
            money = g.State.money;
            Check(g.LookCost(LookPart.Wall, 1) > 0 && g.BuyLook(LookPart.Wall, 0).Ok && g.BuyLook(LookPart.Wall, 3).Ok && g.State.money == money, "Bir kez ödenen duvara bedava dönülür");
            Check(g.BuyLook(LookPart.Counter, 2).Ok && Looks.Current(g.ActiveShop, LookPart.Counter).Art == "Oda/tezgah2" && g.State.money < money, "Tezgâh değişir");
            foreach (string d in RoomPlan.Districts)
            {
                var other = new ShopState { districtId = d };
                Check(Looks.Current(other, LookPart.Counter).Art == "Oda/tezgah" + Array.IndexOf(RoomPlan.Districts, d) && Looks.Cost(Looks.Current(other, LookPart.Counter), other.District) == 0,
                    d + ": hazır gelen tezgâh semtin kendininki");
                Check(Looks.Options(LookPart.Counter, d).Select(o => o.Art).Distinct().Count() == 5, d + ": beş ayrı tezgâh");
            }
            var wall = Looks.Options(LookPart.Wall, "mahalle")[3];
            Check(Looks.Cost(wall, Districts.Get("nisantasi")) > Looks.Cost(wall, Districts.Get("mahalle")), "Lüks semtte işçilik pahalı");
            g.ActiveShop.wall = 99;
            g.ActiveShop.Normalize();
            Check(g.ActiveShop.wall == 3, "Görünüş normalize edilir");
        }

        private static void TestAchievements()
        {
            Check(Achievements.All.Select(a => a.Id).Distinct().Count() == Achievements.All.Count, "Başarım kimlikleri benzersiz");
            // Madalyanın madeni ödülün büyüklüğünü izler; dört maden de dolapta var
            Check(Achievements.All.First(a => a.Id == "ilk_satis").Metal == MedalMetal.Bronz && Achievements.All.First(a => a.Id == "imparator").Metal == MedalMetal.Elmas,
                "İlk satış bronz, imparator elmas madalya");
            foreach (MedalMetal m in Enum.GetValues(typeof(MedalMetal)))
                Check(Achievements.All.Any(a => a.Metal == m), m + " madalyası var");
            Check(Achievements.All.All(a => Achievements.All.All(b => b.Money < a.Money || b.Reputation < a.Reputation || b.Metal >= a.Metal)),
                "Ödülü daha büyük olan rozetin madalyası daha değersiz olmaz");
            var g = ShopGame.NewGame(8);
            var unlocked = new List<string>();
            g.AchievementUnlocked += a => unlocked.Add(a.Id);
            var w = g.State.inventory[0];
            g.State.stats.watchesSold = 1;
            g.DebugAddMoney(0);
            Check(g.State.achievements.Contains("ilk_satis") && unlocked.Contains("ilk_satis") && g.UnclaimedAchievements == 1,
                "İlk satış rozeti açıldı");
            long money = g.State.money;
            int rep = g.State.reputation;
            var def = Achievements.Get("ilk_satis");
            Check(g.ClaimAchievement("ilk_satis").Ok && g.State.money == money + def.Money && g.State.reputation == rep + def.Reputation
                  && g.State.today.other == def.Money, "Rozet ödülü alındı");
            Check(!g.ClaimAchievement("ilk_satis").Ok && g.UnclaimedAchievements == 0, "Ödül bir kez");
            Check(!g.ClaimAchievement("imparator").Ok, "Açılmamış rozetin ödülü yok");
            unlocked.Clear();
            g.DebugAddMoney(0);
            Check(unlocked.Count == 0, "Açılan rozet bir kez bildirilir");

            // İlerleme: sayaç hedefe kadar sayılır, para hedefleri TL yazılır, tek adımlıklarda çubuk yok
            var seller = Achievements.Get("satici_25");
            g.State.stats.watchesSold = 7;
            Check(seller.Progress(g.State) == 7 && seller.ProgressText(g.State) == "7 / 25" && !seller.IsSingleStep, "Satış ilerlemesi");
            g.State.stats.watchesSold = 40;
            Check(seller.Progress(g.State) == 25 && seller.ProgressText(g.State) == "25 / 25", "İlerleme hedefte durur");
            var big = Achievements.Get("buyuk_satis");
            g.State.stats.bestSale = 4_200;
            Check(big.ProgressText(g.State) == Money.Format(4_200) + " / " + Money.Format(10_000), "Para hedefi: " + big.ProgressText(g.State));
            Check(Achievements.Get("kupa").IsSingleStep && Achievements.Get("kupa").Progress(g.State) == 0, "Kupa tek adımlı");
            Check(Achievements.Get("imparator").Target == Districts.All.Count && Achievements.Get("imparator").Progress(g.State) == 1,
                "Şube sayısı ilerlemesi");
            foreach (var a in Achievements.All)
                Check(a.Target >= 1 && a.Progress(g.State) >= 0 && a.Progress(g.State) <= a.Target, "İlerleme sınırlı: " + a.Id);
            g.DebugAddMoney(0);
            foreach (var a in Achievements.All)
                Check(g.State.achievements.Contains(a.Id) == (a.Progress(g.State) >= a.Target) || g.State.achievements.Contains(a.Id),
                    "Hedefe ulaşan rozet açılır: " + a.Id);
        }

        private static void TestNewStateReload()
        {
            var g = ShopGame.NewGame(17);
            g.State.giftBoxes = 3;
            g.State.inventory[0].insured = true;
            g.State.trophies.Add(new Trophy { day = 5, place = 1 });
            g.State.regulars.Add(new RegularCustomer { name = "X", look = 1, mood = 1, district = "mahalle" });
            g.State.rareTools.Add("usta_lupu");
            g.State.rareTools.Add("bilinmeyen");
            g.ActiveShop.wall = 2;
            g.State.stolen.Add(new StolenWatch { id = 5, watch = g.State.inventory[0], day = 3 });
            var r = Reload(g);
            Check(r.State.giftBoxes == 3 && r.State.inventory[0].insured && !r.State.inventory[1].insured && r.State.trophies.Count == 1 && r.State.regulars.Count == 1
                  && r.State.rareTools.Count == 1 && r.ActiveShop.wall == 2 && r.State.stolen.Count == 1 && r.State.nextStolenId == 6,
                "Yeni alanlar kayıtta kalır");

            var oldIns = ShopGame.NewGame(18);
            oldIns.State.insured = true;
            oldIns.State.saveVersion = 8;
            var mig = Reload(oldIns);
            Check(mig.State.inventory.Count > 0 && mig.State.inventory.All(w => w.insured) && !mig.State.insured,
                "Eski genel sigorta vitrindeki saatlere taşınır");

            var au = ShopGame.NewGame(19);
            au.StartDay();
            var bw = au.State.inventory[au.State.inventory.Count - 1];
            bw.defects |= (int)WatchDefect.Bozuk;
            AuctionSale sale;
            var ar = au.SellAtAuction(bw.id, out sale);
            Check(!ar.Ok && au.FindWatch(bw.id) != null, "Bozuk saat mezatta satılmaz: " + ar.Message);

            Check(Fakes.Chance(WatchTier.OrtaSegment) >= 0.15 && Fakes.Chance(WatchTier.Luks) >= 0.2, "Çakma saat daha sık gelir");

            var old = new GameState { seed = 1, saveVersion = 6, money = 100 };
            old.rareTools = null; old.stolen = null; old.news = null; old.regulars = null; old.fairOffers = null;
            old.fleaItems = null; old.trophies = null; old.achievements = null; old.achievementsClaimed = null;
            var og = new ShopGame(old);
            Check(og.State.rareTools != null && og.State.stolen != null && og.State.news != null && og.State.regulars != null
                  && og.State.achievements != null && og.State.trophies != null, "Eski kayıt yeni listelerle açılır");
        }
    }
}
