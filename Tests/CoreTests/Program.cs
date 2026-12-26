using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Threading;
using SaatOyunu.Core;

namespace SaatOyunu.Tests
{
    /// <summary>
    /// Basit test koşucusu + ekonomi simülasyonu (harici test kütüphanesi gerektirmez).
    ///   dotnet run --project Tests/CoreTests          -> testler + simülasyon özeti
    ///   dotnet run --project Tests/CoreTests -- sim   -> ayrıntılı simülasyon
    /// </summary>
    public static partial class Program
    {
        private static int _passed;
        private static readonly List<string> Failures = new List<string>();

        public static int Main(string[] args)
        {
            // Türkçe cihaz kültürü ("I/ı" sorunu vb.) altında da doğru çalışmalı.
            Thread.CurrentThread.CurrentCulture = new CultureInfo("tr-TR");
            Thread.CurrentThread.CurrentUICulture = new CultureInfo("tr-TR");
            if (args.Length > 0 && args[0] == "kutular")
            {
                for (int k = 1; k <= MysteryBoxes.KindCount; k++)
                    for (int t = 0; t < Catalog.TierCount; t++)
                    {
                        if (!MysteryBoxes.Allowed(k, t)) continue;
                        var vals = Enumerable.Range(0, 2000).Select(i => MysteryBoxes.Open(k, t, 9_000 + i).Value).OrderBy(v => v).ToList();
                        Console.WriteLine($"{MysteryBoxes.Name(k),-22} risk {MysteryBoxes.Risk(k)} sınıf {t}: ort {MysteryBoxes.Estimate(k, t),10:N0}  " +
                                          $"medyan {vals[1000],10:N0}  en iyi %5 {vals[1900],10:N0}  max {vals[1999],12:N0}");
                    }
                return 0;
            }

            if (args.Length > 0 && args[0] == "clips")
            {
                // "Nasıl oynanır" filmlerinin önizlemesi (Tools/ArtGen/clips-preview.js) için sahne verisi.
                Console.OutputEncoding = System.Text.Encoding.UTF8;
                Console.WriteLine(OnboardingTests.ClipsJson());
                return 0;
            }

            if (args.Length > 2 && args[0] == "mini")
            {
                // Mini oyun karelerinin çizim listesi (Tests/MiniPreview/render.js).
                Console.OutputEncoding = System.Text.Encoding.UTF8;
                Console.WriteLine(MiniTests.Dump(args));
                return 0;
            }

            if (args.Contains("catalog"))
            {
                // Çizim üreticisi (Tools/ArtGen) için saat kataloğu.
                Console.OutputEncoding = System.Text.Encoding.UTF8;
                Console.WriteLine(CatalogJson());
                return 0;
            }

            if (args.Length > 0 && args[0] == "shape3d")
            {
                // 3D önizleme (Tools/ArtGen/preview3d) için saat şekilleri.
                Console.OutputEncoding = System.Text.Encoding.UTF8;
                int di = Array.IndexOf(args, "--defects");
                int defects = di > 0 && di + 1 < args.Length ? int.Parse(args[di + 1], CultureInfo.InvariantCulture) : 0;
                var ids = args.Skip(1).Where((a, i) => !a.StartsWith("--") && (di < 0 || i + 1 != di + 1)).ToList();
                if (ids.Count == 0) ids = Catalog.Models.Select(m => m.Id).ToList();
                Console.WriteLine(ShapeJson(ids, defects));
                return 0;
            }

            if (args.Length > 0 && args[0] == "music")
            {
                // Müzik önizleme: parçaları WAV olarak dışa aktarır ve seviyeleri yazar.
                int oi = Array.IndexOf(args, "--out");
                string dir = oi > 0 && oi + 1 < args.Length ? args[oi + 1] : ".";
                var names = args.Skip(1).Where((a, i) => !a.StartsWith("--") && (oi < 0 || i + 1 != oi + 1)).ToList();
                var tracks = names.Count == 0
                    ? Enum.GetValues(typeof(MusicTrack)).Cast<MusicTrack>().ToList()
                    : names.Select(n => (MusicTrack)Enum.Parse(typeof(MusicTrack), n, true)).ToList();
                if (args.Contains("--stems"))
                    foreach (var t in tracks)
                    {
                        Console.WriteLine(t + " çalgıları (rms / tepe):");
                        foreach (var kv in MusicSynth.StemLevels(t))
                            Console.WriteLine($"  {kv.Key,-8} {kv.Value[0]:0.0000}  {kv.Value[1]:0.000}");
                    }
                foreach (var t in tracks)
                {
                    var sw = System.Diagnostics.Stopwatch.StartNew();
                    var data = MusicSynth.Render(t);
                    sw.Stop();
                    double peak = 0, sum = 0;
                    foreach (float f in data) { peak = Math.Max(peak, Math.Abs(f)); sum += f * f; }
                    double rms = Math.Sqrt(sum / data.Length);
                    string path = System.IO.Path.Combine(dir, "muzik_" + t.ToString().ToLowerInvariant() + ".wav");
                    WriteWav(path, data, MusicSynth.DefaultRate, 2);
                    Console.WriteLine($"{t,-8} {data.Length / (double)MusicSynth.DefaultRate,6:0.0} sn  tepe {peak:0.000}  rms {rms:0.000}  üretim {sw.ElapsedMilliseconds} ms  -> {path}");
                }
                return 0;
            }

            if (args.Length > 0 && args[0] == "sube")
            {
                BranchCalibration();
                return 0;
            }

            // Yalnızca adı verilen testler (simülasyonsuz): dotnet run -- test TestService TestFx
            if (args.Length > 1 && args[0] == "test")
            {
                foreach (string name in args.Skip(1))
                {
                    var method = typeof(Program).GetMethod(name, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
                    if (method == null || method.GetParameters().Length != 0)
                    {
                        Console.WriteLine("Böyle bir test yok: " + name);
                        return 2;
                    }
                    method.Invoke(null, null);
                }
                Console.WriteLine($"Testler: {_passed} geçti, {Failures.Count} başarısız");
                foreach (var f in Failures) Console.WriteLine("  HATA: " + f);
                return Failures.Count == 0 ? 0 : 1;
            }

            bool simOnly = args.Contains("sim");
            if (!simOnly)
            {
                RunTests();
                Console.WriteLine();
                Console.WriteLine($"Testler: {_passed} geçti, {Failures.Count} başarısız");
                foreach (var f in Failures) Console.WriteLine("  HATA: " + f);
            }

            Console.WriteLine();
            Simulation.Run(verbose: simOnly);
            return Failures.Count == 0 ? 0 : 1;
        }

        /// <summary>
        /// Saat kataloğunu JSON olarak verir (Tools/ArtGen/catalog.json):
        ///   dotnet run --project Tests/CoreTests -- catalog > Tools/ArtGen/catalog.json
        /// </summary>
        private static string CatalogJson()
        {
            string Hex(uint c) => "#" + c.ToString("X6", CultureInfo.InvariantCulture);
            var models = Catalog.Models.Select(m => new
            {
                id = m.Id,
                brand = m.Brand,
                name = m.Name,
                tier = (int)m.Tier,
                style = new
                {
                    caseColor = Hex(m.Style.CaseColor),
                    dialColor = Hex(m.Style.DialColor),
                    strapColor = Hex(m.Style.StrapColor),
                    square = m.Style.Shape == CaseShape.Square,
                    digital = m.Style.Digital,
                    features = m.Style.Features,
                    bezel = m.Style.Bezel != 0 ? Hex(m.Style.Bezel) : "",
                    bezel2 = m.Style.Bezel2 != 0 ? Hex(m.Style.Bezel2) : "",
                },
            });
            return JsonSerializer.Serialize(models, new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            });
        }

        private static void TestMini() => MiniTests.Run(Check, _verboseMini ? Console.WriteLine : (Action<string>)null);

        private static void TestMiniCity() => MiniTests.RunCity(Check);

        private static void TestMiniContests() => MiniTests.RunContests(Check);

        private static void TestMiniVenues() => MiniTests.RunVenues(Check);

        private static void TestMiniKnock() => MiniTests.RunKnock(Check);

        /// <summary>Toptancının sepeti: hepsi tek seferde ödenir; para yetmezse hiçbiri alınmaz.</summary>
        private static void TestSupplyBasket()
        {
            var g = ShopGame.NewGame(91);
            var basket = new int[Repairs.SupplySlots];
            Check(!g.BuySupplies(basket).Ok, "Boş sepet ödenmez");
            basket[Repairs.SupplySlot(WatchDefect.Kirli, 1)] = 3;
            basket[Repairs.SupplySlot(WatchDefect.Bozuk, 2)] = 2;
            long cost = Repairs.SupplyPrice(WatchDefect.Kirli, 1) * 3 + Repairs.SupplyPrice(WatchDefect.Bozuk, 2) * 2;
            Check(ShopGame.BasketCost(basket) == cost, "Sepet tutarı doğru");
            int clean = g.SupplyCount(WatchDefect.Kirli, 1), parts = g.SupplyCount(WatchDefect.Bozuk, 2);
            g.State.money = cost - 1;
            Check(!g.BuySupplies(basket).Ok && g.SupplyCount(WatchDefect.Kirli, 1) == clean && g.State.money == cost - 1, "Para yetmezse sepet alınmaz");
            g.State.money = cost + 50;
            long spent = g.State.today.repairs;
            Check(g.BuySupplies(basket).Ok, "Sepet ödenir");
            Check(g.State.money == 50 && g.State.today.repairs == spent + cost, "Sepetin parası kasadan çıkar ve deftere yazılır");
            Check(g.SupplyCount(WatchDefect.Kirli, 1) == clean + 3 && g.SupplyCount(WatchDefect.Bozuk, 2) == parts + 2, "Sepetteki malzeme atölyeye gelir");
        }

        private static readonly bool _verboseMini = Environment.GetEnvironmentVariable("MINI_LOG") != null;

        // ------------------------------------------------------------------
        private static void Check(bool condition, string what)
        {
            if (condition) _passed++;
            else Failures.Add(what);
        }

        /// <summary>16 bit PCM WAV yazar; döngüyü dinlemek için "loops" kez art arda ekler.</summary>
        private static void WriteWav(string path, float[] data, int rate, int loops)
        {
            int n = data.Length * loops;
            using (var w = new System.IO.BinaryWriter(System.IO.File.Create(path)))
            {
                w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                w.Write(36 + n * 2);
                w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
                w.Write(16);
                w.Write((short)1);
                w.Write((short)1);
                w.Write(rate);
                w.Write(rate * 2);
                w.Write((short)2);
                w.Write((short)16);
                w.Write(System.Text.Encoding.ASCII.GetBytes("data"));
                w.Write(n * 2);
                for (int l = 0; l < loops; l++)
                    foreach (float f in data)
                        w.Write((short)Math.Round(Math.Max(-1f, Math.Min(1f, f)) * 32767));
            }
        }

        private static void RunTests()
        {
            TestMoney();
            TestRng();
            TestCatalog();
            TestNewGame();
            TestDayInvariants();
            TestDeterminismAndReload();
            TestNegotiationRules();
            TestCounterPrices();
            TestShopsAndUpgrades();
            TestSariSite();
            TestCloseAndMove();
            TestBranchStock();
            TestCheats();
            TestChase();
            TestNormalize();
            TestFurniture();
            TestDayVariety();
            TestMigrationFromVersion1();
            TestSwitchShopOffers();
            TestCampaigns();
            TestRepairs();
            TestSocial();
            TestPostScenes();
            TestBank();
            TestBankruptcy();
            TestLoanCollection();
            TestPersonas();
            TestStories();
            TestBrowsing();
            TestAuctions();
            TestLiveAuction();
            TestAuctionNoDoubleSale();
            TestMysteryBoxes();
            TestTrends();
            TestOrders();
            TestTools();
            TestSupplies();
            TestFakes();
            TestLuxuryDistrictSecurity();
            TestCalendar();
            TestCalendarAndBank();
            TestWeatherEffects();
            TestGiftWrap();
            TestNightRobbery();
            TestStolenLotBuyBack();
            TestPickpocket();
            TestPolice();
            TestRegulars();
            TestCelebrity();
            TestFair();
            TestFleaMarket();
            TestMasterExam();
            TestAnySeed();
            TestCompetition();
            TestPriceShow();
            TestBrandShow();
            TestLooks();
            TestAchievements();
            TestNewStateReload();
            TestWatchShapes();
            TestTrades();
            TestFullSet();
            TestSpareBox();
            TestDealer();
            TestCollection();
            TestService();
            TestFx();
            TestHeirloom();
            TestMusic();
            TestCraftModels();
            TestCraftSites();
            TestCraftDismantle();
            TestCraftRules();
            TestCraftFameAndNormalize();
            TestUltraLuxury();
            OnboardingTests.Run(Check);
            TestCars();
            TestVehicleJobs();
            TestSocialTrade();
            TestFilmSets();
            TestBulkOrders();
            TestAuctionHall();
            TestOwnAuction();
            TestClockTower();
            TestPolish();
            TestMini();
            TestMiniCity();
            TestMiniContests();
            TestMiniVenues();
            TestSupplyBasket();
            TestPowerCuts();
            TestOddballs();
            TestNightKnocks();
            TestMiniKnock();
        }

        private static void TestMoney()
        {
            Check(Money.Digits(0) == "0", "Digits(0)");
            Check(Money.Digits(999) == "999", "Digits(999)");
            Check(Money.Digits(1000) == "1.000", "Digits(1000)");
            Check(Money.Digits(1250000) == "1.250.000", "Digits(1250000)");
            Check(Money.Format(-1500) == "-1.500 TL", "Format(-1500)");
            Check(Money.FormatSigned(1500) == "+1.500 TL", "FormatSigned(+)");
            Check(Money.FormatSigned(0) == "0 TL", "FormatSigned(0)");
            Check(Money.RoundNice(1237) == 1250, "RoundNice(1237) = " + Money.RoundNice(1237));
            Check(Money.RoundNice(48310) == 48500, "RoundNice(48310) = " + Money.RoundNice(48310));
            Check(Money.RoundNice(3) == 10, "RoundNice(3)");
            Check(Money.RoundNice(0) == 0, "RoundNice(0)");
            Check(Money.RoundNice(1_234_567) == 1_230_000, "RoundNice(1234567) = " + Money.RoundNice(1_234_567));

            // Sayıya gelen iyelik eki (okunuşa göre)
            var suffixes = new (long n, string s)[]
            {
                (0, "ı"), (1, "i"), (2, "si"), (3, "ü"), (4, "ü"), (5, "i"), (6, "sı"), (7, "si"), (8, "i"), (9, "u"),
                (10, "u"), (20, "si"), (30, "u"), (40, "ı"), (50, "si"), (60, "ı"), (70, "i"), (80, "i"), (90, "ı"),
                (62, "si"), (93, "ü"), (85, "i"), (76, "sı"), (59, "u"), (41, "i"), (100, "ü"), (110, "u"),
                (120, "si"), (300, "ü"), (1_000, "i"), (2_500, "ü"), (1_000_000, "u"), (3_000_000_000, "ı"), (-4, "ü"),
            };
            foreach (var (n, s) in suffixes)
                Check(Money.PossessiveSuffix(n) == s, "PossessiveSuffix(" + n + ") = " + Money.PossessiveSuffix(n) + ", beklenen " + s);
            Check(Money.PercentPossessive(62) == "%62'si", "PercentPossessive(62)");
            Check(Money.PercentPossessive(93) == "%93'ü", "PercentPossessive(93)");
        }

        private static void TestRng()
        {
            var a = Rng.For(42, 3, 7);
            var b = Rng.For(42, 3, 7);
            bool same = true;
            for (int i = 0; i < 100; i++) same &= a.NextULong() == b.NextULong();
            Check(same, "Rng aynı tohumla aynı diziyi üretmeli");

            var c = Rng.For(42, 4, 7);
            Check(Rng.For(42, 3, 7).NextULong() != c.NextULong(), "Rng farklı günde farklı olmalı");

            var r = new Rng(1);
            bool inRange = true;
            for (int i = 0; i < 10000; i++)
            {
                int v = r.NextInt(-1, 2);
                inRange &= v >= -1 && v <= 1;
                double d = r.NextDouble();
                inRange &= d >= 0 && d < 1;
            }
            Check(inRange, "Rng aralık dışına çıkmamalı");

            int[] counts = new int[3];
            for (int i = 0; i < 30000; i++) counts[r.WeightedIndex(new[] { 1, 0, 3 })]++;
            Check(counts[1] == 0, "Ağırlığı 0 olan seçilmemeli");
            Check(counts[2] > counts[0] * 2, "Ağırlıklar oranı korunmalı");
        }

        private static void TestCatalog()
        {
            for (int t = 0; t < Catalog.TierCount; t++)
                Check(Catalog.ModelsOfTier((WatchTier)t).Count >= 3, "Her sınıfta en az 3 model olmalı: " + t);
            // Başlangıçta sık görülen sınıflar kalabalık olsun (tekrar etmesin)
            Check(Catalog.ModelsOfTier(WatchTier.Markasiz).Count >= 10 && Catalog.ModelsOfTier(WatchTier.Ekonomik).Count >= 20 &&
                  Catalog.ModelsOfTier(WatchTier.OrtaSegment).Count >= 20, "İlk üç sınıfta bol çeşit");
            foreach (var m in Catalog.Models)
                Check(m.BasePrice > 0 && !string.IsNullOrEmpty(m.Name) && m.Id.StartsWith("t" + (int)m.Tier + "_"), "Model kimliği sınıfıyla başlar: " + m.Id);
            // Marka setleri tamamlanabilir: en çok 6 model istenir, duvar 12 yer
            foreach (var set in Collection.Sets)
                Check(set.Needed >= 2 && set.Needed <= Collection.MaxSlots, "Set tamamlanabilir: " + set.Id);
            Check(Catalog.Get("yok_boyle_saat") == null, "Bilinmeyen model null dönmeli");
            for (int t = 1; t < Catalog.TierCount; t++)
                Check(Catalog.TypicalPrice((WatchTier)t) > Catalog.TypicalPrice((WatchTier)(t - 1)),
                    "Sınıf fiyatları artan olmalı");
            foreach (var d in Districts.All)
                Check(d.TierWeights.Length == Catalog.TierCount, "Semt ağırlık sayısı: " + d.Id);
            for (int i = 1; i < Districts.All.Count; i++)
            {
                Check(Districts.All[i].OpenCost > Districts.All[i - 1].OpenCost, "Semt açılışı pahalanmalı");
                Check(Districts.All[i].DailyRent > Districts.All[i - 1].DailyRent, "Semt kirası pahalanmalı");
            }
        }

        private static void TestNewGame()
        {
            var g = ShopGame.NewGame(123);
            Check(g.Phase == DayPhase.Morning, "Yeni oyun sabah başlamalı");
            Check(g.State.money == ShopGame.StartingMoney, "Başlangıç parası");
            Check(g.State.inventory.Count == 3, "Başlangıçta 3 saat");
            Check(g.State.inventory.All(w => w.Model.Tier == WatchTier.Markasiz), "Başlangıç saatleri markasız");
            Check(g.State.inventory.Select(w => w.modelId).Distinct().Count() == 3, "Başlangıç saatleri farklı modeller");
            var starts = new HashSet<string>();
            for (int seed = 1; seed <= 40; seed++)
                foreach (var w in ShopGame.NewGame(seed).State.inventory) starts.Add(w.modelId);
            Check(starts.Count >= 8, "Başlangıç vitrini oyundan oyuna değişir (" + starts.Count + " farklı model)");
            Check(g.State.supplierOffers.Count == ShopGame.SupplierOfferCount, "Toptancı teklif sayısı");
            Check(g.State.supplierOffers.All(o => (int)o.Model.Tier <= 1), "Mahallede toptancı en fazla Ekonomik getirir");
            Check(g.State.shops.Count == 1 && g.ActiveDistrict.Id == Districts.StartId, "Mahalle dükkanı");
            foreach (var m in Catalog.Models)
                Check(m.Tier == WatchTier.Markasiz ? !m.IsBranded : m.IsBranded, "Sadece en ucuzlar markasız: " + m.Id);
            Check(g.DisplayCapacity == 6, "Vitrin kapasitesi 6");
            Check(g.State.inventory.Select(w => w.id).Distinct().Count() == 3, "Saat kimlikleri benzersiz");
        }

        /// <summary>Gün sonu raporu kasadaki değişimle birebir tutmalı.</summary>
        private static void TestDayInvariants()
        {
            for (int seed = 1; seed <= 30; seed++)
            {
                var g = ShopGame.NewGame(seed);
                var bot = new Bot();
                for (int day = 0; day < 60; day++)
                {
                    long start = g.State.money;
                    bot.Morning(g);
                    if (day == 3) g.Borrow(1_000);
                    if (day == 5) g.Repay(300);
                    if (day == 6) g.Repay(g.State.bankDebt); // kısmi ödeme, sonra kapat (aynı anda tek kredi)
                    if (day == 8) g.Deposit(Math.Min(500, Math.Max(0, g.State.money)));
                    if (day == 12) g.Withdraw(200);
                    var started = g.StartDay();
                    Check(started.Ok, "StartDay");
                    int guard = 0;
                    while (g.Phase == DayPhase.Open && guard++ < 1000)
                    {
                        var n = g.Current;
                        if (n == null) { g.CloseDay(); break; }
                        bot.Phone(g);
                        if (n.IsOpen) bot.Negotiate(g, n);
                        else g.NextCustomer();

                        // Vitrin yalnızca bir kutudan çıkan saatlerle taşabilir (kutu için bir boş yer gerekir).
                        if (g.State.inventory.Count > g.DisplayCapacity - 1 + MysteryBoxes.MaxWatchesAny && g.State.shops.Count == 1)
                            Failures.Add($"Vitrin kapasiteyi aştı (seed {seed})");
                        // (Takasta müşteri üstüne para verdiyse kasa eksideyken de olur: oyuncu para ödemedi.)
                        if (g.State.money < 0 && g.State.today.spent > 0 && g.Current != null && g.Current.State == DealState.Deal && g.Current.PlayerBuys
                            && !(g.Current.IsTrade && g.Current.TradeCash(g.Current.FinalPrice) >= 0))
                            Failures.Add($"Parası yetmeden saat aldı (seed {seed}, gün {g.State.day}, kasa {g.State.money}, takas {g.Current.IsTrade}, fiyat {g.Current.FinalPrice}, başlangıç {g.State.today.moneyStart})");
                    }
                    Check(g.Phase == DayPhase.Evening, "Gün akşamla bitmeli");
                    var r = g.State.today;
                    Check(r.customers == g.State.customersToday, $"Tüm müşteriler işlenmeli (seed {seed})");
                    long expected = r.moneyStart + r.revenue - r.spent - r.invested - r.rent + r.branchIncome
                                    - r.repairs + r.bank + r.other - r.wages + r.collection + r.service;
                    Check(expected == g.State.money && r.moneyEnd == g.State.money,
                        $"Rapor kasayla tutmalı (seed {seed}, gün {g.State.day}): {expected} != {g.State.money}");
                    // Gece olanlar (sigorta ödemesi, polis cezası) sabah kasaya işler ve günün "diğer" kalemine yazılır.
                    Check(r.moneyStart == start || day == 0 || g.TodayNews.Count > 0, "moneyStart");
                    Check(!g.Bankrupt, $"Bot iflas etmemeli (seed {seed}, gün {g.State.day}, kasa {g.State.money}, borç {g.State.bankDebt}, kira {r.rent}, alış {r.spent}, banka {r.bank}, kapanış {g.State.loanClosedDay})");
                    Check(g.AdvanceToNextDay().Ok, "AdvanceToNextDay");
                    Check(g.State.lastReport.day == g.State.day - 1, "lastReport günü");
                }
            }
        }

        private static readonly JsonSerializerOptions JsonOpts = new JsonSerializerOptions
        {
            IncludeFields = true,
            IgnoreReadOnlyProperties = true,
        };

        private static string Snapshot(ShopGame g) => JsonSerializer.Serialize(g.State, JsonOpts);

        private static ShopGame Reload(ShopGame g)
        {
            var copy = JsonSerializer.Deserialize<GameState>(Snapshot(g), JsonOpts);
            return new ShopGame(copy);
        }

        private static void TestDeterminismAndReload()
        {
            // Aynı tohum + aynı kararlar = aynı sonuç
            string RunGame(int seed)
            {
                var g = ShopGame.NewGame(seed);
                var bot = new Bot();
                for (int d = 0; d < 40; d++) Simulation.PlayDay(g, bot);
                return Snapshot(g);
            }
            Check(RunGame(77) == RunGame(77), "Oyun deterministik olmalı");
            Check(RunGame(77) != RunGame(78), "Farklı tohum farklı oyun");

            // Gün ortasında kaydet/yükle: aynı müşteri, aynı teklif gelmeli
            var game = ShopGame.NewGame(99);
            var b = new Bot();
            for (int d = 0; d < 5; d++) Simulation.PlayDay(game, b);
            game.StartDay();
            // Vitrinde aradığını bulamayan alıcılar anında gider; açık bir pazarlığa kadar ilerle
            while (game.Current != null && !game.Current.IsOpen) game.NextCustomer();
            var before = game.Current;
            var reloaded = Reload(game);
            var after = reloaded.Current;
            Check(before != null && after != null, "Yükleme sonrası müşteri olmalı");
            if (before != null && after != null)
            {
                Check(before.Customer.Name == after.Customer.Name, "Aynı müşteri adı");
                Check(before.Customer.Kind == after.Customer.Kind, "Aynı müşteri türü");
                Check(before.Offer == after.Offer, "Aynı teklif");
                Check(before.State == after.State, "Aynı durum");
            }

            // Sonucu belli olmuş müşteri, yüklemeden sonra tekrar gelmemeli
            var g2 = ShopGame.NewGame(5);
            g2.StartDay();
            int guard = 0;
            while (g2.Current != null && g2.Current.IsOpen == false && guard++ < 50) g2.NextCustomer();
            if (g2.Current != null && g2.Current.IsOpen)
            {
                int idx = g2.Current.Customer.Index;
                g2.Reject();
                var g3 = Reload(g2);
                Check(g3.Current == null || g3.Current.Customer.Index > idx, "Reddedilen müşteri yüklemeden sonra geri gelmemeli");
            }
        }

        /// <summary>Müşteri tipleri: belirlenimci, sınırlara uyar, her tipin cümleleri var, cümleler tekrar etmez.</summary>
        private static void TestPersonas()
        {
            Check(Personas.All.Count == Enum.GetValues(typeof(Persona)).Length, "Her tipin bilgisi olmalı");
            for (int i = 0; i < Personas.All.Count; i++) Check((int)Personas.All[i].Id == i, "Tip sırası enum ile aynı");

            var seen = new HashSet<Persona>();
            var districts = new[] { "mahalle", "carsi", "kadikoy", "bagdat", "nisantasi" };
            var counts = new Dictionary<string, Dictionary<Persona, int>>();
            foreach (var d in districts) counts[d] = new Dictionary<Persona, int>();
            for (int look = 1; look < 6000; look++)
            {
                bool female = look % 2 == 0;
                int tier = look % 5;
                foreach (var d in districts)
                {
                    var p = Personas.Roll(look * 7919, female, tier, d);
                    Check(p == Personas.Roll(look * 7919, female, tier, d), "Tip aynı tohumda aynı olmalı");
                    var info = Personas.Get(p);
                    Check(tier >= info.MinTier && tier <= info.MaxTier, "Tip saat sınıfına uymalı: " + p);
                    Check(info.Gender != 1 || female, "Teyze sadece kadın: " + p);
                    seen.Add(p);
                    counts[d][p] = counts[d].TryGetValue(p, out int c) ? c + 1 : 1;
                }
            }
            Check(seen.Count == Personas.All.Count, "Bütün tipler gelebilmeli (" + seen.Count + ")");
            int Count(string d, Persona p) => counts[d].TryGetValue(p, out int c) ? c : 0;
            Check(Count("carsi", Persona.Turist) > Count("mahalle", Persona.Turist) * 4, "Kapalıçarşı'da turist çok olmalı");
            Check(Count("mahalle", Persona.Esnaf) > Count("nisantasi", Persona.Esnaf), "Mahallede esnaf çok olmalı");
            Check(Count("kadikoy", Persona.Rockci) > Count("bagdat", Persona.Rockci), "Kadıköy'de müzisyen çok olmalı");

            // Her tipin ana cümleleri var ve hepsi biçimlenebilir.
            var main = new[] { LineKind.SellerOpening, LineKind.SellerCounter, LineKind.SellerDeal, LineKind.SellerLeaves,
                LineKind.BuyerOpening, LineKind.BuyerCounter, LineKind.BuyerDeal, LineKind.BuyerLeaves, LineKind.BuyerNoMatch };
            foreach (var info in Personas.All)
            {
                if (info.Id == Persona.Siradan) continue;
                Check(info.Titles.Length > 0, "Tipin tanımı olmalı: " + info.Id);
                foreach (var k in main) Check(info.LinesFor(k) != null && info.LinesFor(k).Count > 0, "Tipin cümlesi eksik: " + info.Id + " " + k);
                foreach (var pair in info.Lines)
                    foreach (var t in pair.Value) CheckTemplate(t, pair.Key, info.Id.ToString());
                foreach (var tic in info.Tics) Check(tic.EndsWith(" "), "Tik boşlukla bitmeli: " + tic);
            }
            foreach (LineKind k in Enum.GetValues(typeof(LineKind)))
            {
                var lines = Dialogue.Lines(k);
                if (k == LineKind.StoryExact) { Check(lines == null, "Genel havuzda hikâye cümlesi yok"); continue; }
                Check(lines != null && lines.Count >= 2, "Genel cümle havuzu: " + k);
                foreach (var t in lines) CheckTemplate(t, k, "genel");
            }

            // İsim ve hitap
            Check(Personas.Address(Persona.Emekli, "Rıza", false, AddressStyle.Samimi) == "Rıza Amca", "Emekliye amca denir");
            Check(Personas.Address(Persona.Teyze, "Nermin", true, AddressStyle.Duz) == "Nermin Teyze", "Teyze");
            Check(Personas.Address(Persona.Emekli, "Rıza", false, AddressStyle.Kibar) == "Rıza Bey", "Kibar semtte bey");
            Check(Personas.Address(Persona.Turist, "John", false, AddressStyle.Kibar) == "John", "Turiste sadece ismi");
            Check(Personas.Address(Persona.Siradan, "Ali", false, AddressStyle.Samimi) == "Ali Abi", "Sıradan müşteri eski hitap");
            foreach (Persona p in Enum.GetValues(typeof(Persona)))
                foreach (bool female in new[] { false, true })
                    for (int seed = 1; seed <= 20; seed++)
                    {
                        // Aynı listeden art arda 20 müşteri (bir günlük kalabalık) hep farklı isimde
                        var names = Enumerable.Range(seed * 31, 20).Select(turn => Personas.NameFor(p, female, seed, turn)).ToList();
                        Check(names.Distinct().Count() == names.Count, "İsimler art arda tekrar etmez: " + p);
                    }
            Check(Personas.NameFor(Persona.Siradan, false, 7, 30) == Personas.NameFor(Persona.Siradan, false, 7, 30), "İsim aynı tohumla aynı");
            Check(Personas.TitleFor(Persona.Siradan, 5, false) == "", "Sıradan müşterinin tanımı yok");

            // Tik: virgülle biten lafın ardından cümle küçük harfle başlar (Türkçe İ/I kuralıyla).
            Check(Voice.WithTic("Evladım, ", "Bu saati satıyorum.") == "Evladım, bu saati satıyorum.", "Tik küçük harf");
            Check(Voice.WithTic("Kanka, ", "İyi saat bu.") == "Kanka, iyi saat bu.", "Tik: İ -> i");
            Check(Voice.WithTic("Kanka, ", "Işıl ışıl.") == "Kanka, ışıl ışıl.", "Tik: I -> ı");
            Check(Voice.WithTic("Oh, ", "İstanbul çok güzel.") == "Oh, İstanbul çok güzel.", "Özel isim küçülmez");
            Check(Voice.WithTic("Hey, ", "{1} çok iyi.") == "Hey, {1} çok iyi.", "Saat adı küçülmez");
            Check(Voice.WithTic("Ah... ", "Bu güzel.") == "Ah... Bu güzel.", "Üç noktadan sonra büyük harf kalır");
            Check(Voice.WithTic("Valla ", "Bu saati satıyorum.") == "Valla bu saati satıyorum.", "Noktalamasız tik: cümle küçük harfle sürer");
            Check(Voice.WithTic("Merhaba, merhaba! ", "Bu güzel.") == "Merhaba, merhaba! Bu güzel.", "Ünlemden sonra büyük harf kalır");

            // Görünüş: her katmanın çizimi var; özel yüzler (tahsildar) eski görünüşünü korur.
            string dir = System.IO.Directory.GetCurrentDirectory();
            while (dir != null && !System.IO.File.Exists(System.IO.Path.Combine(dir, "Assets/Scripts/Views/ArtManifest.cs")))
                dir = System.IO.Path.GetDirectoryName(dir);
            Check(dir != null, "ArtManifest bulunmalı");
            if (dir != null)
            {
                string manifest = System.IO.File.ReadAllText(System.IO.Path.Combine(dir, "Assets/Scripts/Views/ArtManifest.cs"));
                var known = new HashSet<string>(System.Text.RegularExpressions.Regex.Matches(manifest, "CustomerPartInfo\\(\"([^\"]+)\"")
                    .Select(x => x.Groups[1].Value));
                Check(known.Count > 100, "Müşteri parçaları okunmalı");
                var missing = new HashSet<string>();
                var outfits = new HashSet<string>();
                var hats = new HashSet<string>();
                var hairs = new HashSet<string>();
                foreach (Persona p in Enum.GetValues(typeof(Persona)))
                    for (int look = 1; look < 400; look++)
                        foreach (bool female in new[] { false, true })
                        {
                            var st = CustomerStyle.For(look * 104729, female, look % 5, p);
                            outfits.Add(st.Outfit);
                            hats.Add(st.Hat);
                            hairs.Add(st.HairStyle);
                            foreach (var ex in new[] { "bigsmile", "happy", "neutral", "annoyed", "angry" })
                                foreach (var layer in st.Layers(ex))
                                    if (!known.Contains(layer)) missing.Add(layer);
                            if (female) Check(st.Facial == "none", "Kadında sakal olmaz");
                            if (st.Hat == "headscarf") Check(st.HairStyle == "none" && !st.Earrings, "Başörtüsünde saç görünmez");
                        }
                Check(missing.Count == 0, "Çizimi olmayan katman: " + string.Join(", ", missing));
                Check(outfits.Count >= 14 && hats.Count >= 7 && hairs.Count >= 14,
                    "Görünüş çeşitliliği (" + outfits.Count + " kıyafet, " + hats.Count + " şapka, " + hairs.Count + " saç)");
            }
            var collector = CustomerStyle.For(Bank.CollectorLook, false, (int)WatchTier.Premium);
            Check(collector.Outfit == "jacket" && collector.Tie && collector.Glasses && collector.Facial == "mustache" && collector.HairStyle == "sidepart",
                "Tahsildar takım elbiseli, kravatlı, gözlüklü ve bıyıklı kalmalı");
            Check(CustomerStyle.For(77, true, 2).Hat == "none", "Sıradan müşteride yeni şapka yok");

            // Tekrar önleme: 10 cümlelik havuzdan 10 seçim hep farklı olmalı.
            var voice = new Voice();
            var pool = Enumerable.Range(0, 10).Select(i => "Cümle " + i).ToArray();
            var rng = new Rng(5);
            var picked = new HashSet<string>();
            for (int i = 0; i < 10; i++) picked.Add(voice.Pick(rng, new IReadOnlyList<string>[] { pool }));
            Check(picked.Count == 10, "Aynı cümle kısa sürede tekrar etmemeli");
            // Öncelikli havuz bitince sonrakine geçer.
            var first = new[] { "A" };
            var second = new[] { "B" };
            voice = new Voice();
            Check(voice.Pick(rng, new IReadOnlyList<string>[] { first, second }) == "A", "Önce öncelikli havuz");
            Check(voice.Pick(rng, new IReadOnlyList<string>[] { first, second }) == "B", "Söylenen atlanır");

            // Oyunda: tipler, isimler ve cümleler çeşitli olmalı; açılış cümleleri pek tekrar etmemeli.
            var g = ShopGame.NewGame(31);
            var bot = new Bot();
            var personas = new HashSet<Persona>();
            var openings = new List<string>();
            int guardDays = 0;
            while (g.State.day < 40 && guardDays++ < 60)
            {
                bot.Morning(g);
                g.StartDay();
                int guard = 0;
                int lastIndex = -1;
                while (g.Phase == DayPhase.Open && guard++ < 1000)
                {
                    var n = g.Current;
                    if (n == null) { g.CloseDay(); break; }
                    if (n.Customer.Index != lastIndex)
                    {
                        lastIndex = n.Customer.Index;
                        personas.Add(n.Customer.Persona);
                        if (n.Customer.Celebrity == null) Check(n.Customer.Title != null, "Tanım boş da olsa null olmamalı");
                        if (n.IsOpen && !n.TryOn && n.Customer.Regular == null) openings.Add(n.Line);
                    }
                    bot.Phone(g);
                    if (n.IsOpen) bot.Negotiate(g, n);
                    else g.NextCustomer();
                }
                g.AdvanceToNextDay();
            }
            Check(personas.Count >= 6, "Oyunda çeşitli müşteri tipleri gelmeli (" + personas.Count + ")");
            Check(openings.Count > 100, "Yeterince müşteri");
            double distinct = openings.Distinct().Count() / (double)Math.Max(1, openings.Count);
            Check(distinct > 0.9, "Açılış cümleleri çeşitli olmalı (" + distinct.ToString("0.00") + ")");
        }

        private static void CheckTemplate(string t, LineKind kind, string owner)
        {
            try { string.Format(t, "1.000 TL", "Saat", "Başka Saat"); }
            catch (FormatException) { Failures.Add("Bozuk cümle (" + owner + ", " + kind + "): " + t); }
            Check(!t.Contains("{3}"), "Fazla yer tutucu: " + t);
            bool priced = kind != LineKind.SellerDeal && kind != LineKind.BuyerDeal && kind != LineKind.SellerLeaves
                          && kind != LineKind.BuyerLeaves && kind != LineKind.SellerRejected && kind != LineKind.BuyerRejected
                          && kind != LineKind.BuyerNoMatch;
            if (priced) Check(t.Contains("{0}"), "Fiyat söylenmeli (" + owner + ", " + kind + "): " + t);
        }

        /// <summary>Hikâyeli müşteriler: aradıklarına uyan saati seçer, bulamazsa eli boş gider; hepsinin cümleleri tamam.</summary>
        private static void TestStories()
        {
            foreach (var st in Stories.All)
            {
                Check(st.Summary.Length > 0, "Hikâye özeti: " + st.Id);
                var open = st.LinesFor(st.ForSeller ? LineKind.SellerOpening : LineKind.BuyerOpening);
                Check(open != null && open.Count > 0, "Hikâyenin açılışı: " + st.Id);
                foreach (var pair in st.Lines)
                    foreach (var t in pair.Value) CheckTemplate(t, pair.Key, st.Id);
                if (st.WantsModel) Check(st.LinesFor(LineKind.StoryExact) != null, "Aynısını bulma cümlesi: " + st.Id);
            }
            Check(Stories.Roll(new Rng(3), false, Persona.Turist) == null || Stories.Roll(new Rng(3), false, Persona.Turist).Allows(Persona.Turist),
                "Hikâye tipe uymalı");
            var any = Catalog.Models.First(m => m.IsBranded);
            Check(Stories.Similarity(any, any) == 8, "Aynı model");

            int storyCustomers = 0, exact = 0, similar = 0, sellers = 0, noMatch = 0;
            var ids = new HashSet<string>();
            for (int seed = 1; seed <= 12; seed++)
            {
                var g = ShopGame.NewGame(seed);
                var bot = new Bot();
                for (int day = 0; day < 30; day++)
                {
                    bot.Morning(g);
                    g.StartDay();
                    int guard = 0;
                    int lastIndex = -1;
                    while (g.Phase == DayPhase.Open && guard++ < 1000)
                    {
                        var n = g.Current;
                        if (n == null) { g.CloseDay(); break; }
                        var c = n.Customer;
                        if (c.Index != lastIndex && c.Story != null)
                        {
                            lastIndex = c.Index;
                            storyCustomers++;
                            ids.Add(c.Story.Id);
                            Check(g.State.day >= Stories.FirstDay, "Hikâyeli müşteri erken gelmemeli");
                            Check(c.Celebrity == null, "Ünlü hikâyeyle gelmez");
                            Check(c.Story.Allows(c.Persona), "Hikâye tipe uymalı");
                            Check(c.Kind != CustomerKind.Trader, "Takasçı hikâyeyle gelmez");
                            if (c.Story.ForSeller)
                            {
                                sellers++;
                                Check(c.Kind == CustomerKind.Seller, "Satıcı hikâyesi satıcıda");
                                Check(c.Watch == null || !c.Watch.hot, "Çalıntı mal getiren hikâye anlatmaz");
                            }
                            else
                            {
                                Check(c.Kind == CustomerKind.Buyer, "Alıcı hikâyesi alıcıda");
                                if (n.State == DealState.NoMatch) noMatch++;
                                if (c.Watch != null && n.State != DealState.NoMatch)
                                {
                                    Check(c.Story.Accepts(c.Watch.Model), "Hikâyeye uyan saat seçilmeli: " + c.Story.Id);
                                    if (c.Story.WantsModel)
                                    {
                                        Check(c.StoryModel != null, "Kırılan saat belli olmalı");
                                        int sim = Stories.Similarity(c.StoryModel, c.Watch.Model);
                                        Check(sim >= Stories.SimilarEnough, "Benzer saat seçilmeli");
                                        if (sim >= 8) exact++; else similar++;
                                        Check(n.Line.Contains(c.StoryModel.FullName) || n.TryOn, "Kırılan saatin adı geçmeli: " + n.Line);
                                    }
                                }
                            }
                        }
                        bot.Phone(g);
                        if (n.IsOpen) bot.Negotiate(g, n);
                        else g.NextCustomer();
                    }
                    g.AdvanceToNextDay();
                }
                Check(g.State.stats.storyDeals >= 0, "Sayaç");
            }
            Check(storyCustomers > 50, "Hikâyeli müşteriler gelmeli (" + storyCustomers + ")");
            Check(ids.Count >= 10, "Farklı hikâyeler gelmeli (" + ids.Count + ")");
            Check(sellers > 5, "Satıcı hikâyeleri de gelmeli");
            Check(exact > 0, "Kırılan saatin aynısı bazen vitrinde bulunmalı");
            Check(similar + noMatch > 0, "Bazen sadece benzeri bulunur ya da hiç bulunmaz");
        }

        /// <summary>Kararsız müşteri: saat göster, ikna et; bazısı hemen beğenir, bazısı hiçbirini beğenmez.</summary>
        private static void TestBrowsing()
        {
            int browsers = 0, loved = 0, pitchedWin = 0, pitchFail = 0, gaveUp = 0, neverBought = 0, rejectedChecks = 0;
            var picks = new HashSet<Pickiness>();
            bool reloadChecked = false;
            for (int seed = 1; seed <= 16; seed++)
            {
                var g = ShopGame.NewGame(seed);
                var bot = new Bot();
                for (int day = 0; day < 30; day++)
                {
                    bot.Morning(g);
                    g.StartDay();
                    int guard = 0;
                    while (g.Phase == DayPhase.Open && guard++ < 1000)
                    {
                        var n = g.Current;
                        if (n == null) { g.CloseDay(); break; }
                        if (n.Browsing)
                        {
                            browsers++;
                            var b = n.Browse;
                            picks.Add(b.Pickiness);
                            Check(g.State.day >= Browsing.FirstDay, "Kararsız müşteri erken gelmemeli");
                            Check(n.Customer.Kind == CustomerKind.Buyer && n.Customer.Watch == null, "Kararsız alıcının saati henüz yok");
                            Check(n.Offer == 0 && n.CounterPrices().Count == 0 && n.CounterOptions().Count == 0, "Saat seçmeden teklif yok");
                            Check(!g.AcceptOffer().Ok && !g.Counter(1_000).Ok, "Saat seçmeden pazarlık olmaz");
                            Check(!g.Pitch().Ok, "Saat göstermeden ikna edilemez");
                            Check(!g.ShowWatch(-12345).Ok, "Olmayan saat gösterilemez");
                            Check(!string.IsNullOrEmpty(b.Hint) && n.Line.Contains(b.Hint.Substring(Math.Min(10, b.Hint.Length))),
                                "İpucu söylenmeli");
                            Check(b.Left == b.MaxLeft && b.Left >= 3, "Bakma hakkı");

                            if (!reloadChecked)
                            {
                                var again = Reload(g);
                                Check(again.Current != null && again.Current.Browsing && again.Current.Line == n.Line,
                                    "Yüklemeden sonra aynı kararsız müşteri gelmeli");
                                reloadChecked = true;
                            }

                            int customers = g.State.today.customers, missed = g.State.today.missedBuyers;
                            int steps = 0;
                            bool shownTwiceChecked = false;
                            while (n.Browsing && steps++ < 30)
                            {
                                bool canPitch = b.CanPitch;
                                int shownBefore = b.Shown.Count;
                                bot.Browse(g, n);
                                if (!shownTwiceChecked && n.Browsing && b.Shown.Count > 0)
                                {
                                    Check(!g.ShowWatch(b.Shown[0]).Ok, "Aynı saat iki kez gösterilmez");
                                    shownTwiceChecked = true;
                                }
                                if (canPitch)
                                {
                                    if (n.Browsing || n.State != DealState.Negotiating) pitchFail++;
                                    else pitchedWin++;
                                }
                                else if (b.Shown.Count > shownBefore && !n.Browsing && n.IsOpen) loved++;
                            }
                            Check(!n.Browsing, "Kararsız müşteri sonunda karar vermeli");
                            if (b.Pickiness == Pickiness.Begenmez)
                            {
                                Check(!n.IsOpen || n.Customer.Watch == null, "Hiç beğenmeyen müşteri saat seçmemeli");
                                if (!n.IsOpen && n.State == DealState.NoMatch) neverBought++;
                            }
                            if (n.IsOpen)
                            {
                                var w = n.Customer.Watch;
                                Check(w != null && g.FindWatch(w.id) != null, "Beğenilen saat vitrinde");
                                Check(n.ListPrice == w.listPrice && n.Offer > 0 && n.Offer <= n.ListPrice, "Beğenilen saat için teklif");
                                Check(b.ReactionTo(w.id) == Taste.Like, "Beğendiği saat 'beğendi' olarak işaretli");
                                Check(n.History.Count == 1 && n.Rounds == 0, "Pazarlık baştan başlar");
                            }
                            else if (n.State == DealState.NoMatch)
                            {
                                gaveUp++;
                                Check(g.State.today.missedBuyers == missed + 1, "Beğenmeden giden kaçan müşteri sayılır");
                                Check(g.State.today.customers == customers + 1, "Müşteri işlendi");
                            }
                            else if (n.State == DealState.Rejected) rejectedChecks++;
                        }
                        bot.Phone(g);
                        if (n.IsOpen) bot.Negotiate(g, n);
                        else g.NextCustomer();
                    }
                    g.AdvanceToNextDay();
                }
            }
            Check(browsers > 30, "Kararsız müşteriler gelmeli (" + browsers + ")");
            Check(picks.Count == 4, "Her zorlukta kararsız müşteri gelmeli");
            Check(loved > 0, "Bazısı hemen beğenmeli");
            Check(pitchedWin > 0, "Bazısı ikna olmalı");
            Check(pitchFail > 0, "Bazısı ikna olmamalı");
            Check(gaveUp > 0 && neverBought > 0, "Bazısı hepsine bakıp hiçbirini beğenmemeli");

            // Kararsız müşteriyi uğurlamak itibar kaybettirmez.
            var g2 = ShopGame.NewGame(4);
            var bot2 = new Bot();
            bool found = false;
            for (int day = 0; day < 40 && !found; day++)
            {
                bot2.Morning(g2);
                g2.StartDay();
                int guard = 0;
                while (g2.Phase == DayPhase.Open && guard++ < 1000)
                {
                    var n = g2.Current;
                    if (n == null) { g2.CloseDay(); break; }
                    if (n.Browsing && !found)
                    {
                        found = true;
                        int rep = g2.State.reputation;
                        Check(g2.Reject().Ok && n.State == DealState.Rejected && !n.Browsing, "Kararsız müşteri uğurlanabilir");
                        Check(g2.State.reputation == rep, "Uğurlamak itibar kaybettirmez");
                        continue;
                    }
                    if (n.IsOpen) bot2.Negotiate(g2, n);
                    else g2.NextCustomer();
                }
                g2.AdvanceToNextDay();
            }
            Check(found, "Uğurlama testi için kararsız müşteri bulunmalı");
        }

        /// <summary>Kaydırma çubuğunun fiyat aralığı (Negotiation.CounterPrices / SuggestedCounter).</summary>
        private static void TestCounterPrices()
        {
            int buyRounds = 0, sellRounds = 0, listPriceAsked = 0;
            for (int seed = 1; seed <= 300; seed++)
            {
                var g = ShopGame.NewGame(seed);
                g.DebugAddMoney(10_000_000);
                g.StartDay();
                int guard = 0;
                while (g.Phase == DayPhase.Open && g.Current != null && guard++ < 100)
                {
                    var n = g.Current;
                    int rounds = 0;
                    while (n.IsOpen && rounds++ < 12)
                    {
                        var prices = n.CounterPrices();
                        long step = Money.StepFor(n.Offer);
                        Check(prices.SequenceEqual(prices.OrderBy(p => p)) && prices.Distinct().Count() == prices.Count,
                            "Kaydırma fiyatları artan ve tekrarsız olmalı");
                        if (n.PlayerBuys)
                        {
                            double floor = Math.Min(n.Offer * Negotiation.MinBuyCounterFactor, Money.RoundNice(n.Offer * Negotiation.MinBuyCounterFactor));
                            Check(prices.All(p => p < n.Offer && p >= floor && p > n.LastPlayerPrice),
                                $"Alış aralığı (seed {seed})");
                        }
                        else
                        {
                            double ceiling = Math.Max(n.Offer * Negotiation.MaxSellCounterFactor, Money.RoundNice(n.Offer * Negotiation.MaxSellCounterFactor));
                            Check(prices.All(p => p > n.Offer && p <= n.ListPrice && p <= ceiling &&
                                                  (n.LastPlayerPrice == 0 || p < n.LastPlayerPrice)),
                                $"Satış aralığı (seed {seed})");
                            if (prices.Count > 0 && prices[prices.Count - 1] == n.ListPrice) listPriceAsked++;
                        }
                        var opts = n.CounterOptions();
                        if (prices.Count > 0)
                            Check(opts.All(o => o >= prices[0] - step && o <= prices[prices.Count - 1] + step),
                                "Eski hazır seçenekler kaydırma aralığında kalmalı: " + (n.PlayerBuys ? "alış" : "satış") +
                                $" teklif {n.Offer}, etiket {n.ListPrice}, son {n.LastPlayerPrice}, aralık {prices[0]}..{prices[prices.Count - 1]}, seçenekler " +
                                string.Join("/", opts));
                        else
                            Check(opts.Count == 0 || opts.All(o => Math.Abs(o - n.Offer) <= step), "Aralık yoksa anlamlı seçenek de olmamalı");

                        long suggested = n.SuggestedCounter();
                        if (prices.Count == 0)
                        {
                            Check(suggested == 0, "Aralık yoksa öneri 0 olmalı");
                            break;
                        }
                        Check(prices.Contains(suggested), "Öneri izinli fiyatlardan biri olmalı");
                        if (n.PlayerBuys && !g.CanBuyWatch(suggested).Ok) break;

                        var result = g.Counter(suggested);
                        Check(result.Ok, "Önerilen karşı teklif geçerli olmalı: " + result.Message);
                        if (n.PlayerBuys) buyRounds++;
                        else sellRounds++;
                    }
                    if (n.IsOpen) g.Reject();
                    g.NextCustomer();
                }
            }
            Check(buyRounds > 50 && sellRounds > 50, $"Kaydırma aralığı yeterince denenmeli ({buyRounds}/{sellRounds})");
            Check(listPriceAsked > 0, "Satarken etiket fiyatı da istenebilmeli");
        }

        private static void TestNegotiationRules()
        {
            int buyerSeen = 0, sellerSeen = 0, walkouts = 0;
            for (int seed = 1; seed <= 200; seed++)
            {
                var g = ShopGame.NewGame(seed);
                g.DebugAddMoney(1_000_000);
                g.StartDay();
                var n = g.Current;
                if (n == null || !n.IsOpen) continue;

                if (n.PlayerBuys)
                {
                    sellerSeen++;
                    var opts = n.CounterOptions();
                    Check(opts.All(p => p < n.Offer && p > 0), "Alış karşı teklifleri satıcının fiyatından düşük olmalı");
                    Check(opts.SequenceEqual(opts.OrderByDescending(p => p)), "Seçenekler sıralı");

                    // Sürekli en düşük teklifi ver: ya anlaşma ya da müşteri gider; sonsuza kadar sürmez
                    int rounds = 0;
                    int repBefore = g.State.reputation;
                    while (n.IsOpen && rounds++ < 10)
                    {
                        var o = n.CounterOptions();
                        if (o.Count == 0) { g.AcceptOffer(); break; }
                        g.Counter(o[o.Count - 1]);
                    }
                    Check(!n.IsOpen, "Pazarlık bitmeli");
                    if (n.State == DealState.Left)
                    {
                        walkouts++;
                        Check(g.State.reputation == Math.Max(0, repBefore - 1), "Giden müşteri itibar düşürür");
                    }
                    if (n.State == DealState.Deal)
                    {
                        Check(g.State.inventory.Any(w => w.id == n.Customer.Watch.id), "Alınan saat vitrine girmeli");
                        Check(n.FinalPrice >= n.Reservation, "Satıcı sınırının altına satmaz");
                    }
                }
                else
                {
                    buyerSeen++;
                    long list = n.ListPrice;
                    Check(n.Offer <= list, "Alıcı etiketten fazla teklif etmez");
                    var opts = n.CounterOptions();
                    Check(opts.All(p => p > n.Offer && p <= list), "Satış karşı teklifleri teklif ile etiket arasında");
                    int countBefore = g.State.inventory.Count;
                    long moneyBefore = g.State.money;
                    long offer = n.Offer;
                    g.AcceptOffer();
                    Check(n.State == DealState.Deal, "Kabul edilen teklif anlaşma olur");
                    Check(g.State.inventory.Count == countBefore - 1, "Satılan saat vitrinden çıkar");
                    Check(g.State.money == moneyBefore + offer, "Satış parası kasaya girer");
                }
            }
            Check(buyerSeen > 10 && sellerSeen > 10, $"Hem alıcı hem satıcı görülmeli ({buyerSeen}/{sellerSeen})");
            Check(walkouts > 0, "Sürekli düşük teklif bazen müşteriyi kaçırmalı");

            // Vitrin doluyken saat alınamaz
            var full = ShopGame.NewGame(3);
            full.DebugAddMoney(1_000_000);
            while (full.State.inventory.Count < full.DisplayCapacity)
            {
                int free = full.State.supplierOffers.FindIndex(o => !o.sold);
                if (free < 0) break;
                full.BuySupplierOffer(free);
            }
            if (full.InventoryFull)
            {
                int free = full.State.supplierOffers.FindIndex(o => !o.sold);
                if (free >= 0) Check(!full.BuySupplierOffer(free).Ok, "Vitrin doluyken toptancıdan alınamaz");
                Check(!full.CanBuyWatch(10).Ok, "Vitrin dolu kontrolü");
            }

            // Parası yetmeyen alamaz
            var poor = ShopGame.NewGame(4);
            poor.State.money = 5;
            Check(!poor.CanBuyWatch(10).Ok, "Para yetmezse alınamaz");
        }

        /// <summary>Şube ekonomisi: her semtte, her yıldızdaki tezgâhtarın günlük ortalama getirisi (geliştirici aracı).</summary>
        private static void BranchCalibration()
        {
            for (int t = 0; t < Catalog.TierCount; t++) Console.WriteLine($"Sınıf {t}: tipik {Catalog.TypicalPrice((WatchTier)t):N0}");
            foreach (var d in Districts.All)
            {
                if (d.Id == "mahalle") continue;
                foreach (int stars in new[] { 1, 3, 5 })
                {
                    double sumCash = 0, sumProfit = 0, sumNet = 0, sumCust = 0, sumSold = 0, sumBought = 0, sumGuess = 0;
                    long wage = 0;
                    int runs = 6, days = 60;
                    for (int r = 0; r < runs; r++)
                    {
                        var g = ShopGame.NewGame(500 + r * 31 + stars);
                        g.DebugAddMoney(d.OpenCost * 3 + 200_000);
                        g.DebugAddReputation(d.RequiredReputation);
                        g.RentShop(d.Id);
                        int bi = g.IndexOfShop(d.Id);
                        var shop = g.State.shops[bi];
                        var e = new Employee { id = 9000, name = "Deneme", role = (int)EmployeeRole.Tezgahtar, stars = stars };
                        g.State.employees.Add(e);
                        e.shop = shop.districtId;
                        wage = g.WageAt(e, shop);
                        sumGuess += g.ExpectedBranchProfit(shop);
                        long cash = 0, profit = 0;
                        long stock0 = g.StockValueOf(shop);
                        for (int k = 0; k < days; k++)
                        {
                            g.State.reputation = Math.Max(g.State.reputation, d.RequiredReputation);
                            PlainDay(g);
                            if (g.State.bankrupt) break;
                            cash += shop.branchCash;
                            foreach (var c in g.State.calls)
                                if (c.day == g.State.day - 1 && c.shop == shop.districtId) cash += c.result;
                            profit += shop.branchProfit;
                            sumCust += shop.branchCustomers;
                            sumSold += shop.branchSold;
                            sumBought += shop.branchBought;
                        }
                        long stock1 = g.StockValueOf(shop);
                        sumCash += cash / (double)days;
                        sumProfit += profit / (double)days;
                        sumNet += (cash + stock1 - stock0) / (double)days;
                    }
                    Console.WriteLine($"{d.Name,-16} {stars}★  müşteri {sumCust / runs / days,4:F1}  sat {sumSold / runs / days,4:F2}  al {sumBought / runs / days,4:F2}  " +
                                      $"nakit {sumCash / runs,9:N0}  kâr {sumProfit / runs,9:N0}  net(+stok) {sumNet / runs,9:N0}  maaş {wage,7:N0}  " +
                                      $"tahmin {sumGuess / runs,9:N0}  eski {d.BranchIncome * 1.5 * Property.Skill(stars),9:N0}");
                }
            }
        }

        private static void PlainDay(ShopGame g)
        {
            g.StartDay();
            int guard = 0;
            while (g.Phase == DayPhase.Open && guard++ < 200)
            {
                var c = g.IncomingCall;
                if (c != null) g.DelegateCall(c.id);
                var n = g.Current;
                if (n == null) { g.CloseDay(); break; }
                if (n.IsOpen) g.Reject(); else g.NextCustomer();
            }
            g.AdvanceToNextDay();
        }

        /// <summary>Yankesici kaçınca kovalamaca: yakalarsan saat döner, kaçarsa çalınır, oynamazsan kaçmış sayılır.</summary>
        private static void TestChase()
        {
            // Geliştirici kısayolu: en ucuz saat kaçar, yakalanınca geri gelir
            var dg = ShopGame.NewGame(77);
            int count = dg.State.inventory.Count;
            long cheapest = dg.State.inventory.Min(w => w.MarketValue);
            var dr = dg.DebugStartChase();
            Check(dr.Ok && dg.PendingChase != null && dg.PendingChase.MarketValue == cheapest &&
                  dg.State.inventory.Count == count - 1, "Test kapkaçı en ucuz saati kaçırır");
            Check(!dg.DebugStartChase().Ok, "Kovalamaca sürerken ikinci test kapkaçı başlamaz");
            dg.FinishChase(true);
            Check(dg.PendingChase == null && dg.State.inventory.Count == count, "Test kapkaçında yakalanan saat geri gelir");
            dg.DebugSetDirt(80);
            Check(dg.ActiveShop.dirt == 80, "Test: dükkân kirletilebilir");

            int found = 0;
            for (int seed = 1; seed < 400 && found < 3; seed++)
            {
                var g = ShopGame.NewGame(seed);
                g.State.day = 10;
                g.DebugAddMoney(50_000);
                for (int day = 0; day < 6 && found < 3; day++)
                {
                    g.StartDay();
                    int guard = 0;
                    while (g.Phase == DayPhase.Open && guard++ < 200)
                    {
                        var n = g.Current;
                        if (n == null) { g.CloseDay(); break; }
                        if (n.IsOpen && n.TryOn && n.Thief)
                        {
                            var watch = n.Customer.Watch;
                            int rep = g.State.reputation, stolen = g.State.stolen.Count;
                            g.LetTryOn();
                            Check(g.PendingChase == watch && !g.State.inventory.Contains(watch) && !n.IsOpen, "Kovalamaca başlar");
                            if (found == 0)
                            {
                                Check(g.FinishChase(true).Ok, "Yakalandı");
                                Check(g.State.inventory.Contains(watch) && g.State.reputation == rep + Security.ChaseCatchReputation, "Saat döner, itibar artar");
                            }
                            else if (found == 1)
                            {
                                Check(!g.FinishChase(false).Ok, "Kaçtı");
                                Check(!g.State.inventory.Contains(watch) && g.State.stolen.Count == stolen + 1, "Çalınmış sayılır");
                            }
                            else
                            {
                                g.NextCustomer(); // oynamadan geçti
                                Check(g.PendingChase == null && g.State.stolen.Count == stolen + 1, "Oynanmayan kovalamaca kaçmış sayılır");
                            }
                            Check(g.PendingChase == null && !g.FinishChase(true).Ok, "Kovalamaca bir kez biter");
                            found++;
                            continue;
                        }
                        if (n.IsOpen) { if (n.TryOn) g.TakeBackWatch(); else g.Reject(); }
                        else g.NextCustomer();
                    }
                    g.AdvanceToNextDay();
                }
            }
            Check(found == 3, "Kovalamaca testi için yankesici bulunmalı");
        }

        private static void TestSariSite()
        {
            var g = ShopGame.NewGame(77);
            var home = g.State.shops[0];
            Check(!home.owned && home.weeklyRent == Districts.Get("mahalle").DailyRent * 7, "Mahalle kiralık başlar");
            Check(g.ShopListings.Count == Districts.All.Count - 1, "Sarı Site ilanları");
            g.DebugAddMoney(10_000_000);
            g.DebugAddReputation(200);
            long before = g.State.money;
            var listing = g.ListingFor(Districts.Get("kadikoy"));
            Check(g.BuyShop("kadikoy").Ok && g.State.money == before - listing.BuyPrice, "Satın alma");
            Check(g.State.shops[1].owned && g.RentDueOf(g.State.shops[1]) == 0, "Mülkte kira yok");
            Check(g.RentShop("carsi").Ok, "Kiralama");
            // Kira yalnız pazar akşamı ödenir
            long rentPaid = 0; int sundays = 0;
            for (int d = 0; d < 14; d++)
            {
                bool sunday = Property.IsSunday(g.State.day);
                PlainDay(g);
                rentPaid += g.State.lastReport.rent;
                if (sunday) { sundays++; Check(g.State.lastReport.rent > 0, "Pazar kira"); }
                else Check(g.State.lastReport.rent == 0, "Hafta içi kira yok");
            }
            Check(sundays == 2 && rentPaid > 0, "İki pazar");
            Check(g.State.shops[0].weeklyRent > Districts.Get("mahalle").DailyRent * 7, "Kira her hafta artar");
            // Tezgâhtarsız şube kazanmaz, maaş yok
            Check(g.State.lastReport.wages == 0 && g.State.lastReport.branchIncome == 0, "Elemansız şube kapalı");
            var t = g.Candidates.Where(c => c.IsTeller).OrderByDescending(c => c.stars).First();
            Check(g.Hire(t.id, 1).Ok, "Kadıköy'e tezgâhtar");
            var cl = g.Candidates.First(c => !c.IsTeller);
            Check(g.Hire(cl.id, 1).Ok, "Temizlikçi");
            PlainDay(g);
            var kd = g.State.shops[1];
            Check(g.State.lastReport.wages == g.WageAt(t, kd) + g.WageAt(cl, kd), "Maaş ödenir");
            Check(kd.branchCustomers >= 1 && kd.branchDays == 1 && kd.dirt == 0, "Şubeye müşteri gelir, temizlikçi temizler");
            Check(g.State.shops[0].dirt > 0 && g.State.shops[2].dirt == 0, "Aktif dükkân kirlenir, kapalı şube kirlenmez");
            // Kir ve temizlik
            g.ActiveShop.dirt = 90;
            double avgDirty = g.TodayCustomerAverage;
            Check(g.Clean(1.0).Ok && g.ActiveShop.dirt == 0, "Temizlik");
            Check(g.TodayCustomerAverage > avgDirty, "Pis dükkâna az müşteri");
            // Zam: reddet → yumuşar ya da tahliye
            g.State.shops[2].hikeRent = g.State.shops[2].weeklyRent * 2;
            g.RejectHike(2);
            Check(g.State.shops[2].hikeRent == 0, "Zam cevaplandı");
            g.State.shops[2].evictionDay = g.State.day + 1;
            Check(g.BuyOutShop(2).Ok && g.State.shops[2].owned && g.State.shops[2].evictionDay == 0, "Satın alınca tahliye biter");
            g.State.shops[0].evictionDay = g.State.day + 1;
            g.SwitchActiveShop(1);
            int count = g.State.shops.Count;
            PlainDay(g);
            Check(g.State.shops.Count == count - 1 && !g.Owns("mahalle"), "Tahliye: dükkân gider");
            Check(g.ActiveDistrict.Id == "kadikoy", "Aktif dükkân korunur");
            // Aramalar: kabul/ret kasaya işler
            var kshop = g.State.shops[g.IndexOfShop("kadikoy")];
            var sw = new WatchItem { id = g.State.nextWatchId++, modelId = Catalog.Models[0].Id, condition = (int)WatchCondition.Iyi, purchasePrice = 500 };
            g.StockOf(kshop).Add(sw);
            var call = new BranchCall { id = 999, day = g.State.day, shop = "kadikoy", employeeId = t.id, kind = (int)CallKind.Sell,
                modelId = sw.modelId, watchId = sw.id, cost = 500, price = 2000, trueValue = 1000, estimate = 1000 };
            g.State.calls.Add(call);
            long m = g.State.money; int rep = g.State.reputation;
            Check(g.AnswerCall(999, true).Ok && g.State.money == m + 2000 && g.State.reputation == rep - 2 && !g.StockOf(kshop).Contains(sw),
                "Kazık satış itibarı düşürür, saat vitrinden çıkar");
            Check(!g.AnswerCall(999, false).Ok, "Arama bir kez cevaplanır");
            // Kayıt / yükleme
            var copy = Snapshot(g);
            Check(copy.Contains("employees") && copy.Contains("weeklyRent"), "Kayda yazılır");
        }

        /// <summary>Hileler: para, itibar, saat, tamir, temizlik, aletler, kredi; kullanım sayılır.</summary>
        private static void TestCheats()
        {
            var g = ShopGame.NewGame(55);
            long m = g.State.money; int rep = g.State.reputation;
            Check(g.CheatMoney(1_000_000).Ok && g.State.money == m + 1_000_000, "Hile: para");
            Check(g.CheatReputation(100).Ok && g.State.reputation > rep, "Hile: itibar");
            int n = g.State.inventory.Count;
            Check(g.CheatWatch(WatchTier.Luks).Ok && g.State.inventory.Count == n + 1 &&
                  g.State.inventory.Last().Model.Tier == WatchTier.Luks && g.State.inventory.Last().box, "Hile: lüks saat");
            g.State.inventory[0].defects = (int)WatchDefect.Bozuk;
            Check(g.CheatRepairAll().Ok && g.State.inventory.All(w => w.defects == 0), "Hile: tamir");
            g.ActiveShop.dirt = 90;
            Check(g.CheatClean().Ok && g.ActiveShop.dirt == 0, "Hile: temizlik");
            Check(g.CheatTools().Ok && Repairs.Tools.All(t => g.State.tools.Contains(t.Id)), "Hile: aletler");
            Check(!g.CheatPayDebt().Ok, "Borç yoksa silinecek kredi yok");
            g.State.bankDebt = 5000; g.State.loanDay = g.State.day;
            Check(g.CheatPayDebt().Ok && g.State.bankDebt == 0 && g.State.loanDay == 0, "Hile: kredi silinir");
            Check(g.State.cheatsUsed == 7, "Hile sayısı kayda yazılır");
            while (!g.InventoryFull) g.CheatWatch(WatchTier.Markasiz);
            Check(!g.CheatWatch(WatchTier.Markasiz).Ok, "Vitrin doluysa hile saati gelmez");
            Check(Reload(g).State.cheatsUsed == g.State.cheatsUsed, "Hile sayısı kayıttan döner");
            // Hurda: saat gider, değerinin %10'u gelir
            var sw = g.State.inventory[0];
            long pay = g.ScrapValue(sw), before = g.State.money;
            Check(pay > 0 && g.ScrapWatch(sw.id).Ok && !g.State.inventory.Contains(sw) && g.State.money == before + pay, "Hurdaya yolla");
            Check(!g.ScrapWatch(sw.id).Ok, "Aynı saat iki kez hurdaya gitmez");

            // Dükkân adı
            Check(g.RenameShop(g.State.activeShop, "  Zaman   <b>Ustası</b>\n ").Ok && g.ActiveShop.name == "Zaman bUstası/b", "Dükkân adı temizlenir");
            Check(ShopNames.Clean("123456789012345678901234567890").Length == ShopNames.MaxLength, "Dükkân adı kısaltılır");
            Check(Reload(g).ActiveShop.name == g.ActiveShop.name, "Dükkân adı kayıttan döner");
            Check(g.RenameShop(g.State.activeShop, "   ").Ok && g.ActiveShop.name == null && ShopNames.Title(g.ActiveShop) == ShopNames.Default,
                "Boş ad tabelayı SAATÇİ yapar");
            Check(!g.RenameShop(99, "x").Ok, "Olmayan dükkâna ad verilmez");

            // Yeni oyunda ilk sabah ad sorulur, bir kez
            var fresh = ShopGame.NewGame(5);
            Check(fresh.NeedsShopName, "Yeni oyunda dükkân adı sorulur");
            fresh.MarkNamePrompted();
            Check(!fresh.NeedsShopName && !Reload(fresh).NeedsShopName, "Ad bir kez sorulur, kayıttan sonra da sorulmaz");
            var old = ShopGame.NewGame(6);
            old.State.day = 9;
            Check(!Reload(old).NeedsShopName, "Eski kayıtlarda ad sorulmaz");
        }

        /// <summary>Her dükkânın kendi vitrini: saatler dükkânla gezmez, kuryeyle gider gelir, şubede tezgâhtar alıp satar.</summary>
        private static void TestBranchStock()
        {
            var g = ShopGame.NewGame(123);
            g.DebugAddMoney(500_000);
            g.DebugAddReputation(200);
            Check(g.RentShop("carsi").Ok, "Çarşı kiralandı");
            var home = g.State.shops[0];
            var carsi = g.State.shops[1];
            int n0 = g.State.inventory.Count;
            Check(n0 > 0 && carsi.stock.Count == 0, "Yeni şubenin vitrini boş");

            // Dükkân değiştirince tezgâhtaki saatler eski dükkânda kalır.
            var sw = g.SwitchActiveShop(1);
            Check(sw.Ok && g.State.inventory.Count == 0 && home.stock.Count == n0, "Saatler Mahalle'de kaldı");
            Check(g.StockOf(home).Count == n0 && g.TotalWatchCount == n0, "Şube stoku sayılır");
            Check(g.SwitchActiveShop(0).Ok && g.State.inventory.Count == n0 && home.stock.Count == 0 && carsi.stock.Count == 0,
                "Geri dönünce saatler tezgâhta");

            // Kuryeyle gönder / getir
            var w = g.State.inventory[0];
            Check(g.SendToShop(w.id, 1).Ok && carsi.stock.Contains(w) && !g.State.inventory.Contains(w), "Saat Çarşı'ya gitti");
            Check(!g.SendToShop(w.id, 1).Ok, "Tezgâhta olmayan saat gönderilmez");
            Check(!g.SendToShop(g.State.inventory[0].id, 0).Ok, "Aynı dükkâna gönderilmez");
            Check(g.BringFromShop(1, w.id).Ok && g.State.inventory.Contains(w) && carsi.stock.Count == 0, "Saat geri geldi");
            for (int i = 0; i < g.CapacityOf(carsi); i++)
                carsi.stock.Add(new WatchItem { id = g.State.nextWatchId++, modelId = Catalog.Models[0].Id, condition = (int)WatchCondition.Iyi });
            Check(!g.SendToShop(w.id, 1).Ok, "Dolu vitrine saat gönderilmez");
            carsi.stock.Clear();
            Check(g.SendToShop(w.id, 1).Ok, "Saat yine Çarşı'da");

            // Tezgâhtarsız şube kapalı: saat yerinde bekler.
            PlainDay(g);
            Check(carsi.stock.Count == 1 && carsi.branchNote != null && carsi.branchCustomers == 0, "Tezgâhtarsız şube kapalı");

            // Tezgâhtar şubeyi işletir: alır, satar, tamir eder, deftere yazar; her gün farklı geçer.
            var teller = g.Candidates.Where(c => c.IsTeller).OrderByDescending(c => c.stars).First();
            Check(g.Hire(teller.id, 1).Ok, "Çarşı'ya tezgâhtar");
            for (int i = 0; i < 3 && g.State.inventory.Count > 0; i++) g.SendToShop(g.State.inventory[0].id, 1);
            int sold = 0, bought = 0, logs = 0;
            var customers = new HashSet<int>();
            var profits = new HashSet<long>();
            long cashSum = 0, profitSum = 0;
            for (int d = 0; d < 14; d++)
            {
                PlainDay(g);
                Check(carsi.branchDay == g.State.day - 1 && carsi.branchCustomers >= 1, "Şube her gün açık");
                Check(carsi.stock.Count <= g.CapacityOf(carsi) + 1, "Şube vitrini taşmaz");
                sold += carsi.branchSold;
                bought += carsi.branchBought;
                logs += carsi.branchLog.Count;
                customers.Add(carsi.branchCustomers);
                profits.Add(carsi.branchProfit);
                cashSum += carsi.branchCash;
                profitSum += carsi.branchProfit;
            }
            Check(sold > 0 && bought > 0 && logs > 0, $"Tezgâhtar alıp satıyor (satış {sold}, alış {bought})");
            Check(customers.Count > 1 && profits.Count > 1, "Her gün farklı geçer");
            Check(profitSum > 0, "Usta tezgâhtar kâr eder");
            Check(carsi.branchDays == 14 && g.ExpectedBranchProfit(carsi) == Math.Max(0, carsi.branchAvg), "Tahmin gerçek ortalamadan");
            foreach (var x in carsi.stock) Check(!x.KnownFake, "Bilinen taklit vitrinde kalmaz");

            // Kayıt / yükleme şube vitrinini korur.
            var copy = Reload(g);
            Check(copy.State.shops[1].stock.Count == carsi.stock.Count && copy.State.shops[1].branchLog.Count == carsi.branchLog.Count,
                "Şube vitrini kayda yazılır");

            // Büyük iş: tezgâhtar arar. Alışta saat şube vitrinine girer.
            var kc = new BranchCall { id = 4242, day = g.State.day, shop = "carsi", employeeId = teller.id, kind = (int)CallKind.Buy,
                modelId = Catalog.Models[5].Id, condition = (int)WatchCondition.Iyi, price = 300, trueValue = 500, estimate = 500 };
            g.State.calls.Add(kc);
            long before = g.State.money;
            int stockBefore = carsi.stock.Count;
            Check(g.AnswerCall(4242, true).Ok && g.State.money == before - 300 && carsi.stock.Count == stockBefore + 1 &&
                  carsi.stock.Exists(x => x.id == kc.watchId && x.purchasePrice == 300), "Telefonla alınan saat şube vitrinine girer");
            // Satış aramasında saat o arada getirildiyse iş olmaz.
            var gone = new BranchCall { id = 4243, day = g.State.day, shop = "carsi", employeeId = teller.id, kind = (int)CallKind.Sell,
                modelId = Catalog.Models[0].Id, watchId = -5, price = 1000, trueValue = 900, estimate = 900 };
            g.State.calls.Add(gone);
            before = g.State.money;
            var ans = g.AnswerCall(4243, true);
            Check(ans.Ok && gone.gone && g.State.money == before && ShopGame.CallOutcome(gone).Contains("vitrininde değil"), "Olmayan saat satılmaz");
            var poor = new BranchCall { id = 4244, day = g.State.day, shop = "carsi", employeeId = teller.id, kind = (int)CallKind.Buy,
                modelId = Catalog.Models[0].Id, price = g.State.money + 1, trueValue = 900, estimate = 900 };
            g.State.calls.Add(poor);
            Check(!g.AnswerCall(4244, true).Ok && poor.Status == CallStatus.Pending, "Kasada para yoksa alınmaz");

            // Şube kapanınca saatleri bugünkü dükkâna taşınır.
            int inv = g.State.inventory.Count, moving = carsi.stock.Count;
            var left = g.LeaveShop(1);
            Check(left.Ok && g.State.inventory.Count == inv + moving && (moving == 0 || left.Message.Contains("taşındı")), "Kapanan şubenin saatleri taşınır");
        }

        /// <summary>Dükkân kapatma ve taşınma: kira biter, para geri gelir, temizlikçi gelir, tezgâhtar boşta kalır.</summary>
        private static void TestCloseAndMove()
        {
            var g = ShopGame.NewGame(91);
            g.DebugAddMoney(50_000_000);
            g.DebugAddReputation(200);
            Check(g.RentShop("carsi").Ok, "Çarşı kiralandı");
            var home = g.State.shops[0];
            var carsi = g.State.shops[1];
            var cl = g.Candidates.FirstOrDefault(c => !c.IsTeller);
            var t = g.Candidates.FirstOrDefault(c => c.IsTeller);
            Check(cl != null && t != null, "İlanda temizlikçi ve tezgâhtar var");
            if (cl == null || t == null) return;
            Check(g.Hire(cl.id, 0).Ok && g.Hire(t.id, 0).Ok, "Mahalle'ye eleman");
            Check(!g.LeaveShop(0).Ok, "Çalıştığın dükkân kapatılamaz");
            Check(g.IdleRentedShop(carsi) && !g.IdleRentedShop(home), "Tezgâhtarsız kiralık şube boşuna kira öder");

            // Taşın: Mahalle kapanır, Çarşı'da çalışırsın
            long refund = g.CloseRefund(home);
            Check(refund >= home.deposit, "İade depozitoyu içerir");
            long before = g.State.money;
            Check(g.MoveToShop(1).Ok, "Çarşı'ya taşın");
            Check(g.State.shops.Count == 1 && g.ActiveDistrict.Id == "carsi" && !g.Owns("mahalle"), "Eski dükkân kapandı");
            Check(g.State.money == before + refund, "Depozito geri geldi");
            Check(g.TotalWeeklyRent == carsi.weeklyRent, "Eski dükkânın kirası bitti");
            Check(g.State.employees.Find(e => e.id == cl.id).shop == "carsi", "Temizlikçi yeni dükkâna geçer");
            Check(g.State.employees.Find(e => e.id == t.id).shop == null, "Tezgâhtar boşta kalır");
            Check(!g.MoveToShop(0).Ok, "Zaten buradasın");
            Check(!g.LeaveShop(0).Ok, "Tek dükkân kapatılamaz");

            // Tapulu dükkân satılır (ilan fiyatının %85'i)
            var listing = g.ListingFor(Districts.Get("kadikoy"));
            Check(g.BuyShop("kadikoy").Ok, "Kadıköy satın alındı");
            int kd = g.IndexOfShop("kadikoy");
            Check(g.CloseRefund(g.State.shops[kd]) == Money.RoundNice(listing.BuyPrice * Property.SellBackShare), "Satış bedeli");
            before = g.State.money;
            Check(g.LeaveShop(kd).Ok && g.State.money == before + Money.RoundNice(listing.BuyPrice * Property.SellBackShare),
                "Tapulu dükkân satıldı");

            // Gün içinde de boş dükkân kapatılır, ama taşınma sabah olur
            Check(g.RentShop("mahalle").Ok, "Mahalle yeniden");
            g.StartDay();
            Check(g.Phase == DayPhase.Open, "Gün açıldı");
            int mh = g.IndexOfShop("mahalle");
            Check(!g.MoveToShop(mh).Ok, "Gün içinde taşınılmaz");
            Check(g.LeaveShop(mh).Ok && !g.Owns("mahalle") && g.ActiveDistrict.Id == "carsi", "Gün içinde kapatılır, aktif dükkân korunur");
            int guard = 0;
            while (g.Phase == DayPhase.Open && guard++ < 200)
            {
                var c = g.IncomingCall;
                if (c != null) g.DelegateCall(c.id);
                var n = g.Current;
                if (n == null) { g.CloseDay(); break; }
                if (n.IsOpen) g.Reject(); else g.NextCustomer();
            }
            g.AdvanceToNextDay();
            Check(g.State.shops.Count == 1, "Ertesi gün tek dükkân");
        }

        private static void TestShopsAndUpgrades()
        {
            var g = ShopGame.NewGame(11);
            Check(!g.OpenNewShop("carsi").Ok, "İtibarsız/parasız çarşı açılmaz");
            g.DebugAddReputation(50);
            Check(!g.OpenNewShop("carsi").Ok, "Parasız çarşı açılmaz");
            g.DebugAddMoney(100_000);
            long before = g.State.money;
            Check(g.OpenNewShop("carsi").Ok, "Çarşı açılmalı");
            Check(g.State.money == before - Property.DepositFor(Districts.Get("carsi")), "Depozito düşülmeli");
            Check(!g.State.shops[1].owned && g.State.shops[1].weeklyRent > 0 && g.State.shops[1].deposit > 0, "Kiralık dükkân");
            Check(!g.OpenNewShop("carsi").Ok, "Aynı semt iki kez açılmaz");
            Check(g.SwitchActiveShop(1).Ok && g.ActiveDistrict.Id == "carsi", "Çarşıya geçilmeli");
            Check(g.TotalBranchIncome == 0, "Tezgâhtarsız şube kazanmaz");
            var teller = g.Candidates.First(c => c.IsTeller);
            Check(g.Hire(teller.id, 0).Ok && g.TellerOf(g.State.shops[0]) != null, "Tezgâhtar işe alınmalı");
            Check(g.TotalBranchIncome > 0, "Tezgâhtarlı mahalle şubesi kazanmalı");
            Check(g.TotalWeeklyRent == g.State.shops[0].weeklyRent + g.State.shops[1].weeklyRent, "Kira toplamı");

            int cap = g.DisplayCapacity;
            Check(g.BuyUpgrade(UpgradeType.Vitrin).Ok, "Vitrin geliştirilmeli");
            Check(g.DisplayCapacity == cap + Upgrades.DisplayPerLevel, "Kapasite artmalı");
            Check(g.State.shops[0].Level(UpgradeType.Vitrin) == 0, "Geliştirme sadece aktif dükkana");

            g.DebugAddMoney(10_000_000);
            while (g.BuyUpgrade(UpgradeType.Guvenlik).Ok) { }
            Check(g.IsMaxed(UpgradeType.Guvenlik), "Güvenlik maksimuma çıkmalı");
            Check(!g.BuyUpgrade(UpgradeType.Guvenlik).Ok, "Maksimumdan sonra geliştirme olmaz");

            g.StartDay();
            Check(!g.SwitchActiveShop(0).Ok, "Gün içinde dükkan değiştirilemez");

            // Güvenlik: Kadıköy'de güvenliksiz Premium/Lüks müşteri gelmez
            var k = ShopGame.NewGame(12);
            k.DebugAddReputation(500);
            k.DebugAddMoney(1_000_000);
            k.OpenNewShop("kadikoy");
            k.SwitchActiveShop(1);
            Check(k.MaxTradeTier == 2 && k.SecurityLimitsCustomers, "Güvenliksiz en fazla Orta Segment");
            int highTier = 0;
            for (int day = 0; day < 20; day++)
            {
                k.StartDay();
                int guard = 0;
                while (k.Phase == DayPhase.Open && guard++ < 100)
                {
                    var n = k.Current;
                    if (n == null) { k.CloseDay(); break; }
                    if ((int)n.Customer.Tier > 2) highTier++;
                    if (n.IsOpen) k.Reject(); else k.NextCustomer();
                }
                k.AdvanceToNextDay();
            }
            Check(highTier == 0, "Güvenlik yokken Premium/Lüks müşteri gelmemeli");
        }

        private static void TestNormalize()
        {
            var s = new GameState
            {
                inventory = null,
                shops = new List<ShopState> { new ShopState { districtId = "yok", upgrades = null } },
                supplierOffers = null,
                today = null,
                lastReport = null,
                stats = null,
                phase = 9,
                activeShop = 5,
                day = 0,
            };
            var g = new ShopGame(s);
            Check(g.State.shops.Count == 1 && g.ActiveDistrict != null, "Bozuk kayıt düzeltilmeli");
            Check(g.State.inventory != null && g.State.supplierOffers != null && g.State.stats != null, "Listeler oluşturulmalı");
            Check(g.Phase == DayPhase.Morning && g.State.day == 1, "Faz/gün düzeltilmeli");

            var shop = new ShopState { districtId = "mahalle", upgrades = new[] { 99, -3 } };
            shop.Normalize();
            Check(shop.upgrades.Length == Upgrades.Count, "Geliştirme dizisi boyutu");
            Check(shop.upgrades[0] == Upgrades.Get(UpgradeType.Vitrin).MaxLevel && shop.upgrades[1] == 0, "Seviyeler sınırlanmalı");
        }

        private static void TestFurniture()
        {
            var g = ShopGame.NewGame(21);
            var guguklu = Furniture.Get("guguklu");
            Check(guguklu != null && guguklu.Effect == FurnitureEffect.SellPrice, "Guguklu saat satış fiyatını artırır");
            Check(Furniture.All.Select(f => f.Id).Distinct().Count() == Furniture.All.Count, "Eşya kimlikleri benzersiz");
            Check(!g.BuyFurniture("yok").Ok, "Olmayan eşya alınamaz");

            // Her semtin kendine özel yedi eşyası var: her etki türünden bir tane, başka semtle ortak eşya yok
            long prevAvg = 0;
            foreach (var d in Districts.All)
            {
                var list = Furniture.ForDistrict(d.Id);
                Check(list.Count == 7, d.Name + " mobilyacısında 7 eşya olmalı (" + list.Count + ")");
                foreach (FurnitureEffect e in System.Enum.GetValues(typeof(FurnitureEffect)))
                    Check(list.Count(f => f.Effect == e) == 1, d.Name + ": her etkiden bir eşya (" + e + ")");
                for (int i = 1; i < list.Count; i++) Check(list[i - 1].Price <= list[i].Price, "Liste ucuzdan pahalıya");
                long avg = (long)list.Average(f => f.Price);
                Check(avg > prevAvg, d.Name + " eşyaları bir önceki semtinkilerden pahalı olmalı");
                prevAvg = avg;
            }
            Check(Furniture.All.All(f => Districts.Get(f.DistrictId) != null), "Her eşyanın semti var");
            foreach (FurnitureEffect e in System.Enum.GetValues(typeof(FurnitureEffect)))
            {
                double low = Furniture.ForDistrict("mahalle").First(f => f.Effect == e).Value;
                double high = Furniture.ForDistrict("nisantasi").First(f => f.Effect == e).Value;
                Check(high > low, "Üst semtin eşyası daha güçlü (" + e + ")");
            }

            g.DebugAddMoney(1_000_000);
            Check(g.FurnitureForSale.All(f => f.DistrictId == "mahalle"), "Mahalle mobilyacısı mahalle eşyası satar");
            Check(!g.BuyFurniture("piyano").Ok, "Nişantaşı eşyası mahallede alınamaz");
            int expected = g.ExpectedCustomers;
            long money = g.State.money;
            long cost = g.FurnitureCost(Furniture.Get("kedi"));
            Check(g.BuyFurniture("kedi").Ok, "Kedi sepeti alınmalı");
            Check(g.State.money == money - cost && g.State.today.invested == cost, "Eşya bedeli düşülmeli");
            Check(g.ExpectedCustomers == expected + 2, "Kedi müşteri getirmeli");
            Check(!g.BuyFurniture("kedi").Ok, "Aynı eşya iki kez alınmaz");
            Check(Furniture.OwnedInDistrict(g.ActiveShop) == 1, "Semt eşyası sayılmalı");

            long branchBefore = g.BranchIncomeOf(g.ActiveShop);
            g.BuyFurniture("guguklu");
            Check(g.BranchIncomeOf(g.ActiveShop) >= branchBefore, "Eşya şube gelirini düşürmemeli");

            // Eski kayıttan kalan başka semt eşyası etkisini korur
            var legacy = new ShopState { districtId = "mahalle", furniture = new List<string> { "kasa", "buyuk_kasa" } };
            legacy.Normalize();
            Check(Furniture.Total(legacy, FurnitureEffect.Safe) == 10 && Furniture.OwnedInDistrict(legacy) == 1,
                "Başka semtin eşyası korunur ama semt sayısına girmez");

            // Guguklu saat alıcıları cömertleştirir: aynı tohumla eşyasız/eşyalı alıcı tavanı karşılaştır
            long plain = 0, decorated = 0;
            for (int seed = 1; seed <= 40; seed++)
            {
                plain += SumBuyerCeilings(seed, false);
                decorated += SumBuyerCeilings(seed, true);
            }
            Check(decorated > plain, $"Guguklu saat satış fiyatını artırmalı ({decorated} > {plain})");

            // Normalize: bilinmeyen ve tekrar eden eşyalar silinir
            var shop = new ShopState { districtId = "mahalle", furniture = new List<string> { "guguklu", "guguklu", "yok", null } };
            shop.Normalize();
            Check(shop.furniture.Count == 1 && shop.furniture[0] == "guguklu", "Eşya listesi düzeltilmeli");
        }

        private static long SumBuyerCeilings(int seed, bool paintings)
        {
            var g = ShopGame.NewGame(seed);
            g.DebugAddMoney(100_000);
            if (paintings) g.BuyFurniture("guguklu");
            g.StartDay();
            long sum = 0;
            int guard = 0;
            while (g.Phase == DayPhase.Open && guard++ < 100)
            {
                var n = g.Current;
                if (n == null) { g.CloseDay(); break; }
                if (n.IsOpen)
                {
                    if (!n.PlayerBuys) sum += n.Reservation;
                    g.Reject();
                }
                else g.NextCustomer();
            }
            return sum;
        }

        private static void TestDayVariety()
        {
            Check(DayEvents.WeekdayName(1) == "Pazartesi" && DayEvents.WeekdayName(7) == "Pazar"
                  && DayEvents.WeekdayName(8) == "Pazartesi", "Haftanın günleri");
            Check(DayEvents.For(5, 1).IsQuiet, "İlk gün sakin");
            Check(DayEvents.For(5, 17).Id == DayEvents.For(5, 17).Id, "Olay deterministik");

            var counts = new HashSet<int>();
            var events = new HashSet<string>();
            var g = ShopGame.NewGame(77);
            for (int day = 0; day < 60; day++)
            {
                int min = g.TodayCustomersMin, max = g.TodayCustomersMax;
                Check(min >= ShopGame.MinCustomersPerDay && max >= min, "Müşteri aralığı geçerli");
                events.Add(g.TodayEvent.Id);
                g.StartDay();
                counts.Add(g.State.customersToday);
                int shoppers = g.State.customersToday - (g.State.oddSlot > 0 ? 1 : 0); // deli müşteri sayılmaz
                Check(shoppers >= min && shoppers <= max,
                    $"Müşteri sayısı aralıkta olmalı ({min}-{max}: {g.State.customersToday})");
                int guard = 0;
                while (g.Phase == DayPhase.Open && guard++ < 200)
                {
                    var n = g.Current;
                    if (n == null) { g.CloseDay(); break; }
                    if (n.IsOpen) g.Reject(); else g.NextCustomer();
                }
                g.AdvanceToNextDay();
            }
            Check(counts.Count >= 5, $"Müşteri sayısı günden güne değişmeli ({counts.Count} farklı değer)");
            Check(events.Count >= 5, $"Farklı günlük olaylar çıkmalı ({events.Count})");
        }

        private static void TestRepairs()
        {
            var model = Catalog.Get("t0_klasik");
            int all = (int)(WatchDefect.Kirli | WatchDefect.Bozuk);
            Check(Catalog.MarketValue(model, WatchCondition.Iyi, 0) == Catalog.MarketValue(model, WatchCondition.Iyi),
                "Kusursuz saatin değeri değişmemeli");
            Check(Catalog.MarketValue(model, WatchCondition.Iyi, all) < Catalog.MarketValue(model, WatchCondition.Iyi),
                "Kusurlu saat ucuz olmalı");
            Check(Repairs.Names(all) == "Kirli, Bozuk", "Kusur adları: " + Repairs.Names(all));

            // Satıcılar bazen kusurlu saat getirmeli; sıfır saat kusursuz olmalı.
            int defective = 0, sellers = 0;
            for (int seed = 1; seed <= 40; seed++)
            {
                var g = ShopGame.NewGame(seed);
                g.StartDay();
                int guard = 0;
                while (g.Phase == DayPhase.Open && guard++ < 100)
                {
                    var n = g.Current;
                    if (n == null) { g.CloseDay(); break; }
                    if (n.IsOpen && n.PlayerBuys)
                    {
                        sellers++;
                        if (n.Customer.Watch.defects != 0) defective++;
                        if (n.Customer.Watch.Condition == WatchCondition.Sifir)
                            Check(n.Customer.Watch.defects == 0, "Sıfır saat kusursuz olmalı");
                        Check(n.Customer.MarketValue == n.Customer.Watch.MarketValue, "Satıcı değeri kusurları içermeli");
                    }
                    if (n.IsOpen) g.Reject(); else g.NextCustomer();
                }
            }
            Check(defective > 0 && defective < sellers, $"Bazı satıcılar kusurlu saat getirmeli ({defective}/{sellers})");

            // Bakım: para düşer, değer ve etiket artar, maliyete eklenir, rapora yazılır.
            var game = ShopGame.NewGame(5);
            game.DebugAddMoney(10_000);
            GiveAllTools(game);
            var w = game.State.inventory[0];
            w.defects = (int)(WatchDefect.Kirli | WatchDefect.Cizik);
            long value = w.MarketValue, list = w.listPrice, buy = w.purchasePrice, money = game.State.money;
            long cost = ShopGame.RepairCost(w, WatchDefect.Kirli);
            Check(!game.Repair(w.id, WatchDefect.Bozuk).Ok, "Olmayan kusur tamir edilmemeli");
            Check(game.Repair(w.id, WatchDefect.Kirli).Ok, "Temizlik yapılmalı");
            Check(game.State.money == money - cost && game.State.today.repairs == cost, "Temizlik bedeli");
            Check(!w.HasDefect(WatchDefect.Kirli) && w.HasDefect(WatchDefect.Cizik), "Sadece kir gitmeli");
            Check(w.MarketValue > value && w.listPrice > list, "Değer ve etiket artmalı");
            Check(w.purchasePrice == buy + cost, "Bakım maliyete eklenmeli");
            Check(game.RepairAll(w.id).Ok && w.defects == 0, "Hepsini yap");
            Check(!game.RepairAll(w.id).Ok, "Temiz saat tekrar bakıma girmemeli");

            // Bozuk saati alıcılar almaz.
            var g2 = ShopGame.NewGame(9);
            foreach (var item in g2.State.inventory) item.defects = (int)WatchDefect.Bozuk;
            g2.StartDay();
            int guard2 = 0;
            while (g2.Phase == DayPhase.Open && guard2++ < 100)
            {
                var n = g2.Current;
                if (n == null) { g2.CloseDay(); break; }
                if (n.State != DealState.NoMatch && !n.PlayerBuys)
                    Check(!n.Customer.Watch.IsBroken, "Alıcı bozuk saati seçmemeli");
                if (n.IsOpen) g2.Reject(); else g2.NextCustomer();
            }

            // Para yetmezse bakım yapılmaz.
            var g3 = ShopGame.NewGame(6);
            g3.DebugAddMoney(-g3.State.money);
            g3.State.inventory[0].defects = (int)WatchDefect.Bozuk;
            Check(!g3.CanRepair(g3.State.inventory[0].id, WatchDefect.Bozuk).Ok, "Parasız ustaya verilmez");
            GiveAllTools(g3);
            Check(!g3.CanRepair(g3.State.inventory[0].id, WatchDefect.Bozuk, true).Ok, "Malzemesiz mini oyun açılmaz");

            // Mini oyun puanları: kusursuz iş değere bonus ekler, kötü tamir tutmaz.
            Check(Repairs.Grade(WatchDefect.Kirli, Repairs.MasterScore) == RepairGrade.Ok, "Usta bonussuz");
            Check(Repairs.Grade(WatchDefect.Kirli, 0.1) == RepairGrade.Ok, "Kötü temizlik yine de biter");
            Check(Repairs.Grade(WatchDefect.Bozuk, 0.1) == RepairGrade.Failed, "Kötü tamir tutmaz");
            Check(Repairs.Grade(WatchDefect.Cizik, 0.95) == RepairGrade.Perfect, "Kusursuz iş");
            var g4 = ShopGame.NewGame(8);
            g4.DebugAddMoney(50_000);
            GiveAllTools(g4);
            var m = g4.State.inventory[0];
            m.defects = (int)(WatchDefect.Kirli | WatchDefect.Bozuk);
            long clean = Catalog.MarketValue(m.Model, m.Condition);
            int sg = Repairs.SupplyGrade(m.Model);
            long kit = Repairs.SupplyPrice(WatchDefect.Bozuk, sg);
            Check(g4.BuySupply(WatchDefect.Bozuk, sg, 2).Ok, "Parça kiti alınır");
            Check(g4.State.today.repairs == kit * 2, "Malzeme parası bakım giderine yazılır");
            long cash = g4.State.money, buyCost = m.purchasePrice;
            Check(!g4.Repair(m.id, WatchDefect.Bozuk, 0.2).Ok, "Başarısız tamir hata döner");
            Check(m.IsBroken && g4.State.money == cash && g4.SupplyCount(WatchDefect.Bozuk, sg) == 1 &&
                  m.purchasePrice == buyCost + kit, "Başarısız tamirde malzeme gider");
            Check(g4.Repair(m.id, WatchDefect.Bozuk, 0.95).Ok && !m.IsBroken && m.craft == 4, "Kusursuz tamir +%4");
            Check(g4.SupplyCount(WatchDefect.Bozuk, sg) == 0 && !g4.CanRepair(m.id, WatchDefect.Kirli, true).Ok == (g4.SuppliesFor(m, WatchDefect.Kirli) == 0),
                "Malzeme biter");
            if (g4.SuppliesFor(m, WatchDefect.Kirli) == 0) g4.BuySupply(WatchDefect.Kirli, sg, 1);
            Check(g4.Repair(m.id, WatchDefect.Kirli, 0.8).Ok && m.craft == 6, "Temiz iş +%2");
            Check(m.MarketValue == Repairs.WithCraft(clean, 6) && m.MarketValue > clean, "Ustalık değere yansır");
            m.defects = (int)(WatchDefect.Cizik | WatchDefect.KayisEski);
            g4.BuySupply(WatchDefect.Cizik, sg, 1);
            g4.BuySupply(WatchDefect.KayisEski, sg, 1);
            long master = ShopGame.RepairCost(m, WatchDefect.Cizik);
            Check(Repairs.SupplyPrice(WatchDefect.Cizik, sg) < master || master <= 20, "Malzeme ustadan ucuz");
            g4.Repair(m.id, WatchDefect.Cizik, 1.0);
            g4.Repair(m.id, WatchDefect.KayisEski, 1.0);
            Check(m.craft == Repairs.MaxCraft, "Ustalık bonusu sınırlı");
            Check(Reload(g4).State.inventory[0].craft == Repairs.MaxCraft, "Ustalık kayıtta kalır");
        }

        /// <summary>Lüks semtte açılan dükkânda güvenlik hazır gelir: premium/lüks müşteriler orta segmente düşmez.</summary>
        private static void TestLuxuryDistrictSecurity()
        {
            var g = ShopGame.NewGame(41);
            g.DebugAddMoney(10_000_000);
            g.State.reputation = 5000;
            Check(g.OpenNewShop("nisantasi").Ok, "Nişantaşı açıldı");
            Check(g.SwitchActiveShop(g.State.shops.Count - 1).Ok, "Nişantaşı'na geç");
            Check(g.MaxTradeTier == (int)WatchTier.Luks && g.SecurityLimitsCustomers, "Nişantaşı'nda lüks müşteri gelir, ultra lüks için Sv.3 gerekir");
            g.DebugAddMoney(20_000_000);
            Check(g.BuyUpgrade(UpgradeType.Guvenlik).Ok, "Sv.3 güvenlik");
            Check(g.MaxTradeTier == (int)WatchTier.UltraLuks && !g.SecurityLimitsCustomers, "Sv.3 ile ultra lüks müşteri gelir");
            var old = new ShopState { districtId = "bagdat", openedDay = 1 };
            old.Normalize();
            Check(old.Level(UpgradeType.Guvenlik) == 1, "Eski Bağdat dükkânına güvenlik");
            int luxury = 0, total = 0;
            g.StartDay();
            while (g.Phase == DayPhase.Open)
            {
                var n = g.Current;
                if (n != null && n.IsOpen) { total++; if (n.Customer.Tier >= WatchTier.Premium) luxury++; g.Reject(); }
                else if (!g.NextCustomer().Ok) break;
            }
            Check(total == 0 || luxury * 2 >= total, $"Nişantaşı müşterilerinin çoğu premium/lüks ({luxury}/{total})");
        }

        /// <summary>Yeni oyunda başlangıç temizlik malzemesi; eski kayıtlara da verilir.</summary>
        private static void TestSupplies()
        {
            var g = ShopGame.NewGame(77);
            Check(g.SupplyCount(WatchDefect.Kirli, 0) == 3 && g.SupplyCount(WatchDefect.Kirli, 1) == 2, "Başlangıç temizlik malzemesi");
            Check(Reload(g).SupplyCount(WatchDefect.Kirli, 0) == 3, "Malzeme kayıtta kalır");
            var old = new GameState { seed = 3, money = 100, saveVersion = 5 };
            old.Normalize();
            Check(old.supplies != null && old.supplies.Length == Repairs.SupplySlots && old.supplies[Repairs.SupplySlot(WatchDefect.Kirli, 0)] == 3,
                "Eski kayda malzeme");
            for (int d = 0; d < Repairs.SupplyKinds; d++)
                for (int gr = 1; gr < Repairs.SupplyGrades; gr++)
                {
                    var def = Repairs.All[d].Defect;
                    Check(Repairs.SupplyPrice(def, gr) >= Repairs.SupplyPrice(def, gr - 1), "Kaliteli malzeme daha pahalı");
                }
            g.DebugAddMoney(-g.State.money);
            Check(!g.BuySupply(WatchDefect.Kirli, 0, 1).Ok, "Parasız malzeme alınmaz");
            Check(!g.BuySupply(WatchDefect.Kirli, 9, 1).Ok, "Geçersiz kalite");

            // Raf önerisi: vitrindeki kusurlu saatler için eksik malzeme (stok düşülür, aleti olmayan bakım sayılmaz)
            var s = ShopGame.NewGame(78);
            foreach (var w in s.State.inventory) w.defects = 0;
            for (int i = 0; i < s.State.supplies.Length; i++) s.State.supplies[i] = 0;
            Check(s.MissingSupplies().Count == 0 && !s.BuyMissingSupplies().Ok, "Kusursuz vitrinde eksik yok");
            var w0 = s.State.inventory[0];
            var w1 = s.State.inventory[1];
            w0.defects = (int)(WatchDefect.Kirli | WatchDefect.Cizik);
            w1.defects = (int)WatchDefect.Kirli;
            int g0 = Repairs.SupplyGrade(w0.Model), g1 = Repairs.SupplyGrade(w1.Model);
            var need = s.MissingSupplies();
            Check(need.TrueForAll(n => n.Defect == WatchDefect.Kirli), "Aletsiz polisaj eksik sayılmaz");
            int kirli = 0;
            foreach (var n in need) kirli += n.Count;
            Check(kirli == 2 && s.WatchesNeeding(WatchDefect.Kirli, g0) == (g0 == g1 ? 2 : 1), "İki saate iki solüsyon");
            s.State.supplies[Repairs.SupplySlot(WatchDefect.Kirli, g0)] = 1;
            Check(s.MissingSupplies().Count == 1 && s.MissingSupplies()[0].Count == 1 && s.MissingSupplies()[0].Grade == g1, "Stoktaki düşülür");
            long cost = s.MissingSuppliesCost();
            Check(cost == Repairs.SupplyPrice(WatchDefect.Kirli, g1), "Eksik fiyatı: " + cost);
            s.DebugAddMoney(-s.State.money + cost - 1);
            Check(!s.BuyMissingSupplies().Ok && s.SupplyCount(WatchDefect.Kirli, g1) == (g0 == g1 ? 1 : 0), "Para yetmezse hiçbiri alınmaz");
            s.DebugAddMoney(1);
            long repairs = s.State.today.repairs;
            Check(s.BuyMissingSupplies().Ok && s.State.money == 0 && s.State.today.repairs == repairs + cost, "Hepsini al");
            Check(s.MissingSupplies().Count == 0, "Artık eksik yok");
            GiveAllTools(s);
            need = s.MissingSupplies();
            Check(need.Count == 1 && need[0].Defect == WatchDefect.Cizik && need[0].Grade == g0 && need[0].Count == 1,
                "Alet gelince polisaj pastası eksik görünür");
            Check(need[0].ShortText == "1 " + Repairs.SupplyGradeName(g0) + " pasta", "Kısa yazı: " + need[0].ShortText);
        }

        private static void GiveAllTools(ShopGame g)
        {
            foreach (var t in Repairs.Tools)
                if (!g.State.tools.Contains(t.Id)) g.State.tools.Add(t.Id);
        }

        /// <summary>Başta yalnızca temizlik; diğer bakımlar alet ve tecrübe (yapılan bakım sayısı) ister.</summary>
        private static void TestTools()
        {
            var g = ShopGame.NewGame(31);
            g.DebugAddMoney(100_000);
            var w = g.State.inventory[0];
            w.defects = Repairs.AllMask;
            Check(g.State.tools.Count == 0, "Yeni oyunda alet yok");
            Check(g.CanDoRepair(WatchDefect.Kirli) && !g.CanDoRepair(WatchDefect.Bozuk), "Sadece temizlik açık");
            Check(!g.Repair(w.id, WatchDefect.Cizik).Ok && w.HasDefect(WatchDefect.Cizik), "Aletsiz polisaj olmaz");
            Check(g.RepairableMask(w) == (int)WatchDefect.Kirli, "Yapılabilen: temizlik");
            long money = g.State.money;
            Check(g.RepairAll(w.id).Ok && w.defects == Repairs.AllMask - (int)WatchDefect.Kirli, "Hepsini yap: sadece aleti olanlar");
            Check(g.State.money == money - ShopGame.RepairCost(w, WatchDefect.Kirli), "Sadece temizlik ödenir");
            Check(!g.RepairAll(w.id).Ok, "Aleti olmayan kusurlar kalır");

            // Tecrübe zinciri: kayış 4 temizlikten, polisaj 10 temizlik + 3 kayıştan, tamir 5 polisajdan sonra açılır
            var strap = Repairs.ToolFor(WatchDefect.KayisEski);
            var polish = Repairs.ToolFor(WatchDefect.Cizik);
            var bench = Repairs.ToolFor(WatchDefect.Bozuk);
            Check(g.RepairsDone(WatchDefect.Kirli) == 1, "Hepsini yap da temizliği sayar");
            g.State.reputation = 10_000; // itibar artık alet açmaz
            Check(!g.ToolUnlocked(strap) && !g.BuyTool(strap.Id).Ok, "İtibar yetse de tecrübesiz kayış seti alınmaz");
            Check(g.ToolNeedText(strap) == "4 temizlik (1/4)", "Şart yazısı: " + g.ToolNeedText(strap));
            Action<WatchDefect, int> doMany = (d, n) =>
            {
                for (int i = 0; i < n; i++)
                {
                    w.defects |= (int)d;
                    Check(g.Repair(w.id, d).Ok, Repairs.Get(d).Name + " yapıldı");
                }
            };
            doMany(WatchDefect.Kirli, 2);
            Check(!g.ToolUnlocked(strap), "3 temizlik yetmez");
            doMany(WatchDefect.Kirli, 1);
            Check(g.ToolUnlocked(strap) && g.RepairsDone(WatchDefect.Kirli) == 4, "4 temizlikle kayış seti açıldı");
            Check(g.TodayNews.Exists(n => n.title == "YENİ ALET AÇILDI"), "Yeni alet haberi");
            Check(!g.ToolUnlocked(polish) && !g.ToolUnlocked(bench), "Polisaj ve tezgâh hâlâ kilitli");
            money = g.State.money;
            long invested = g.State.today.invested;
            Check(g.BuyTool(strap.Id).Ok && g.HasTool(strap.Id), "Alet alındı");
            Check(g.State.money == money - strap.Cost && g.State.today.invested == invested + strap.Cost, "Alet parası yatırım");
            Check(!g.BuyTool(strap.Id).Ok, "Aynı alet iki kez alınmaz");
            doMany(WatchDefect.KayisEski, 3);
            Check(!g.ToolUnlocked(polish), "3 kayış var ama 10 temizlik yok");
            Check(g.ToolNeedText(polish) == "10 temizlik (4/10) ve 3 kayış değişimi (3/3)", "Polisaj şartı: " + g.ToolNeedText(polish));
            doMany(WatchDefect.Kirli, 6);
            Check(g.ToolUnlocked(polish) && !g.ToolUnlocked(bench), "10 temizlik + 3 kayışla polisaj açıldı");
            Check(!g.Repair(w.id, WatchDefect.Cizik).Ok, "Alet alınmadan polisaj olmaz");
            Check(g.BuyTool(polish.Id).Ok, "Polisaj motoru alındı");
            doMany(WatchDefect.Cizik, 4);
            Check(!g.ToolUnlocked(bench), "4 polisaj yetmez");
            doMany(WatchDefect.Cizik, 1);
            Check(g.ToolUnlocked(bench) && g.BuyTool(bench.Id).Ok, "5 polisajla saatçi tezgâhı açıldı");
            // Tutmayan tamir sayılmaz
            w.defects |= (int)WatchDefect.Bozuk;
            g.State.supplies[Repairs.SupplySlot(WatchDefect.Bozuk, Repairs.SupplyGrade(w.Model))] += 1;
            Check(!g.Repair(w.id, WatchDefect.Bozuk, 0.0).Ok && g.RepairsDone(WatchDefect.Bozuk) == 0, "Tutmayan tamir sayılmaz");
            var re = Reload(g);
            Check(re.State.tools.Contains(polish.Id) && re.RepairsDone(WatchDefect.Kirli) == 10 && re.RepairsDone(WatchDefect.Cizik) == 5,
                "Alet ve bakım sayıları kayıtta kalır");
            var older = new GameState { seed = 3, day = 5, money = 1000, saveVersion = 10 };
            older.shops.Add(new ShopState { districtId = Districts.StartId, openedDay = 1 });
            older.stats.repairsDone = null;
            older.Normalize();
            Check(older.stats.repairsDone != null && older.stats.repairsDone.Length == Repairs.SupplyKinds, "Eski kayıtta sayaç kurulur");

            // Eski kayıt: itibarı yeten aletler hediye
            var old = new GameState { seed = 3, day = 5, money = 1000, reputation = 200, saveVersion = 4 };
            old.shops.Add(new ShopState { districtId = Districts.StartId, openedDay = 1 });
            old.Normalize();
            Check(old.tools.Contains("kayis_seti") && old.tools.Contains("polisaj") && !old.tools.Contains("saatci_tezgahi"),
                "Eski kayda itibara göre aletler");
        }

        /// <summary>Taklit saatler: izler, kontroller, suçlama, alıcının yakalaması, mezat ekspertizi.</summary>
        private static void TestFakes()
        {
            // İzler ve kontrol sonuçları
            var model = Catalog.Models.First(m => m.Tier == WatchTier.Luks);
            for (int i = 0; i < 300; i++)
            {
                var rng = Rng.For(i, 1, 99);
                int tells = Fakes.RollTells(rng);
                Check(tells != 0 && (tells & ~7) == 0, "En az bir iz");
                var f = new WatchItem { id = i + 1, modelId = model.Id, condition = 3, fake = true, fakeTells = tells,
                    serial = Fakes.MakeSerial(model, rng) };
                var real = new WatchItem { id = i + 1, modelId = model.Id, condition = 3, serial = f.serial };
                Check((Fakes.DialText(f) != Fakes.DialText(real)) == Fakes.Has(tells, FakeTell.Dial), "Kadran izi");
                Check(Fakes.Sweeps(real) && Fakes.Sweeps(f) == !Fakes.Has(tells, FakeTell.Movement), "Makine izi");
                Check(Fakes.SerialRegistered(real) && Fakes.SerialRegistered(f) == !Fakes.Has(tells, FakeTell.Serial), "Seri izi");
                Check(f.MarketValue == real.MarketValue && f.TrueValue < real.MarketValue / 10, "Taklit gizli değer");
            }
            Check(!Fakes.CanBeFaked(Catalog.Models.First(m => m.Tier == WatchTier.Markasiz)), "Markasız saat taklit edilmez");

            // Satıcılar arada taklit getirir; suçlama
            int fakes = 0, sellers = 0, caught = 0, wrong = 0;
            for (int seed = 1; seed <= 60 && (caught == 0 || wrong == 0); seed++)
            {
                var g = ShopGame.NewGame(seed);
                g.DebugAddMoney(5_000_000);
                g.State.reputation = 5000;
                g.State.shops[0].districtId = Districts.All[Districts.All.Count - 1].Id;
                g.State.shops[0].upgrades[(int)UpgradeType.Guvenlik] = 3;
                for (int d = 0; d < 6; d++)
                {
                    if (g.Phase == DayPhase.Morning) g.StartDay();
                    while (g.Phase == DayPhase.Open)
                    {
                        var n = g.Current;
                        if (n != null && n.IsOpen && n.PlayerBuys)
                        {
                            sellers++;
                            var w = n.Customer.Watch;
                            if (w.fake) fakes++;
                            Check(!w.fake || (w.Model.Tier >= WatchTier.OrtaSegment && w.defects == 0), "Taklit: markalı, temiz");
                            if (w.fake || (w.Model.Tier >= WatchTier.OrtaSegment && wrong == 0))
                            {
                                int rep = g.State.reputation;
                                Check(g.InspectCurrent(FakeCheck.Movement).Ok && n.Checked(FakeCheck.Movement), "Kontrol");
                                Check(g.AccuseFake().Ok && !n.IsOpen, "Suçlama");
                                if (w.fake) { caught++; Check(g.State.reputation == rep + Fakes.CatchReputation, "Yakaladın +itibar"); }
                                else { wrong++; Check(g.State.reputation == rep - Fakes.FalseAccuseReputation, "Haksız suçlama -itibar"); }
                                continue;
                            }
                        }
                        if (n != null && n.IsOpen) g.Reject();
                        else if (!g.NextCustomer().Ok) break;
                    }
                    if (g.Phase == DayPhase.Evening) g.AdvanceToNextDay();
                }
            }
            Check(caught > 0 && wrong > 0, $"Suçlama iki yönlü denendi ({caught}/{wrong}, {fakes}/{sellers} taklit)");

            // Fark edilmeyen taklit: alıcı yakalar, itibar düşer, saat artık satılmaz
            var g2 = ShopGame.NewGame(77);
            var t = g2.State.inventory[0];
            t.fake = true;
            t.fakeTells = (int)FakeTell.Serial;
            long apparent = t.MarketValue;
            g2.State.reputation = 50;
            g2.StartDay();
            bool spotted = false;
            while (g2.Phase == DayPhase.Open)
            {
                var n = g2.Current;
                if (n != null && n.State == DealState.NoMatch && n.Customer.Watch == t) spotted = true;
                if (n != null && n.IsOpen && !n.PlayerBuys) Check(n.Customer.Watch != t, "Taklidi alıcı almaz");
                if (n != null && n.IsOpen) g2.Reject(); else if (!g2.NextCustomer().Ok) break;
            }
            if (spotted)
                Check(t.KnownFake && t.MarketValue < apparent && g2.State.reputation <= 50 - Fakes.SoldFakeReputation + 5, "Alıcı sahteyi yakalar");

            // Ekspertiz
            var g3 = ShopGame.NewGame(78);
            g3.DebugAddMoney(10_000);
            var a = g3.State.inventory[0];
            var b = g3.State.inventory[1];
            a.fake = true;
            a.fakeTells = 1;
            long cash = g3.State.money, fee = Fakes.AppraisalCost(a);
            Check(!g3.Appraise(a.id).Ok && a.KnownFake && g3.State.money == cash - fee, "Ekspertiz sahteyi bulur");
            Check(a.listPrice <= Money.RoundNice(Fakes.FakeValue(a.Model) * 2), "Etiket taklit fiyatına iner");
            Check(g3.Appraise(b.id).Ok && b.verified && !b.KnownFake, "Orijinal belgesi");
            Check(Reload(g3).State.inventory[0].KnownFake, "Sahtelik kayıtta kalır");

            // Mezat ekspertizi taklidi gerçek değerinden satar
            var g4 = ShopGame.NewGame(79);
            var m = g4.State.inventory[0];
            m.fake = true;
            m.fakeTells = 2;
            AuctionSale sale;
            Check(g4.SellAtAuction(m.id, out sale).Ok && sale.Fake, "Mezatta sahte çıktı");
            Check(sale.FinalPrice <= Money.RoundNice(Fakes.FakeValue(m.Model) * 1.6), "Taklit fiyatına satılır");
        }

        private static void TestSocial()
        {
            var g = ShopGame.NewGame(12);
            int expected = g.ExpectedCustomers;
            var w = g.State.inventory[0];
            Check(g.PostWatch(w.id).Ok, "Paylaşım yapılmalı");
            Check(g.State.followers == 0 && g.State.posts.Count == 1 && !g.State.posts[0].revealed, "Beğeniler ertesi gün belli olur");
            Check(!g.PostWatch(w.id).Ok, "Günde bir paylaşım");
            Check(g.UnseenPostResults.Count == 0, "Bugün sonuç yok");
            var reloaded = Reload(g);
            Check(!reloaded.State.posts[0].revealed, "Bekleyen gönderi kayıtta kalır");
            g.StartDay();
            while (g.Phase == DayPhase.Open)
            {
                if (g.Current != null && g.Current.IsOpen) g.Reject();
                else g.NextCustomer();
            }
            g.AdvanceToNextDay();
            var post = g.State.posts[0];
            Check(post.revealed && g.State.followers == post.gained && post.gained > 0, "Sabah takipçiler eklenir");
            Check(g.UnseenPostResults.Count == 1, "Telefonda yeni sonuç");
            g.MarkPostResultsSeen();
            Check(g.UnseenPostResults.Count == 0 && post.seen, "Sonuç görüldü");
            g.AdvanceToNextDay();
            Check(g.State.followers == post.gained, "Takipçi bir kez eklenir");
            g.State.followers = SocialMedia.FollowersPerCustomer * 3;
            Check(g.ExpectedCustomers == expected + 3, "Takipçiler müşteri getirmeli");
            g.State.followers = 1_000_000;
            Check(g.SocialCustomers == SocialMedia.MaxCustomers, "Takipçi müşterisinin üst sınırı");
            var feed = SocialMedia.Feed(1, 4, 6);
            Check(feed.Count == 6 && feed.All(p => Catalog.Get(p.ModelId) != null), "Akış");
            Check(SocialMedia.Feed(1, 4, 6)[2].Text == feed[2].Text, "Akış deterministik");

            // Kusurlu saatin gönderisi daha az takipçi getirir (aynı zar).
            var clean = new WatchItem { modelId = "t2_sekio_kaplumbaga", condition = (int)WatchCondition.Iyi };
            var dirty = new WatchItem { modelId = "t2_sekio_kaplumbaga", condition = (int)WatchCondition.Iyi, defects = 1 };
            if (Catalog.Get("t2_sekio_kaplumbaga") != null)
                Check(SocialMedia.PostGain(Rng.For(1, 1, 1), dirty, 0) < SocialMedia.PostGain(Rng.For(1, 1, 1), clean, 0),
                    "Kirli saatin gönderisi az beğenilmeli");
        }

        /// <summary>Saatgram çekim yerleri: günlük seçenekler, sahneye uyum, tezgâhta kusur, akış çeşitliliği, kayıtta sahne.</summary>
        private static void TestPostScenes()
        {
            // Günlük seçenekler
            int trayDays = 0;
            for (int day = 1; day <= 150; day++)
            {
                foreach (Weather weather in Enum.GetValues(typeof(Weather)))
                {
                    var few = PostScenes.Daily(5, day, weather, 2);
                    var many = PostScenes.Daily(5, day, weather, 8);
                    Check(few.Count == PostScenes.DailyChoices && many.Count == PostScenes.DailyChoices, "Sahne: her gün 4 çekim yeri");
                    Check(few[0] == PostScene.Bilek && few.Distinct().Count() == few.Count, "Sahne: bilek her zaman var, tekrar yok");
                    Check(!few.Contains(PostScene.Tepsi), "Sahne: tepsi için en az 3 saat gerekir");
                    Check(few.Contains(PostScene.Yagmur) == (weather == Weather.Yagmurlu), "Sahne: yağmurlu pencere yalnız yağmurda");
                    if (weather == Weather.Karli) Check(few.Contains(PostScene.Zirve), "Sahne: karlı günde zirve");
                    Check(few.SequenceEqual(PostScenes.Daily(5, day, weather, 2)), "Sahne: seçenekler deterministik");
                    if (many.Contains(PostScene.Tepsi)) trayDays++;
                }
            }
            Check(trayDays > 0, "Sahne: tepsi de çıkar");

            // Akış: başkalarının gönderileri farklı yerlerde
            var seen = new HashSet<PostScene>();
            int shops = 0, comments = 0, total = 0;
            for (int day = 1; day <= 150; day++)
            {
                var weather = SaatOyunu.Core.Calendar.WeatherOn(5, day);
                var feed = SocialMedia.Feed(5, day, 6, weather, 1);
                Check(feed.Count == 6, "Akış: 6 gönderi");
                Check(feed.Select(p => p.Author).Distinct().Count() == feed.Count, "Akış: herkes günde bir kez paylaşır");
                foreach (var p in feed)
                {
                    total++;
                    Check(PostScenes.IsValid((int)p.Scene) && Catalog.Get(p.ModelId) != null && p.DaysAgo == 1, "Akış: gönderi geçerli");
                    Check(p.Scene != PostScene.Yagmur || weather == Weather.Yagmurlu, "Akış: yağmurlu pencere yalnız yağmurlu günde");
                    if (p.Scene == PostScene.Tepsi)
                        Check(p.Extras.Count == 3 && p.Extras.All(id => Catalog.Get(id) != null), "Akış: tepside 3 saat daha");
                    if (p.Comment != null)
                    {
                        comments++;
                        Check(p.CommentAuthor != p.Author, "Akış: kişi kendi gönderisine yorum yazmaz");
                    }
                    if (p.Shop) shops++;
                    seen.Add(p.Scene);
                }
                Check(SocialMedia.Feed(5, day, 6, weather, 1)[3].Text == feed[3].Text, "Akış: deterministik");
            }
            Check(seen.Count >= 12, "Akış: en az 12 farklı çekim yeri (" + seen.Count + ")");
            Check(shops > 0 && shops < total / 3, "Akış: arada dükkân hesapları");
            Check(comments > total / 2, "Akış: çoğu gönderinin yorumu var");

            // Uyum: dalgıç saat denizde daha çok, kutusuz kutu açılışında daha az beğenilir.
            var diver = Catalog.Models.FirstOrDefault(m => Trends.Matches(m, WatchCategory.Dalgic) && !Trends.Matches(m, WatchCategory.Dijital) &&
                                                           !Trends.Matches(m, WatchCategory.DeriKayis) && !Trends.Matches(m, WatchCategory.AltinKasa));
            Check(diver != null, "Uyum: katalogda dalgıç saat var");
            var item = new WatchItem { modelId = diver.Id, condition = (int)WatchCondition.Iyi };
            Check(PostScenes.Fit(PostScene.Dalis, diver) == 2 && PostScenes.Fit(PostScene.KutuAcilisi, diver) == 0 &&
                  PostScenes.Fit(PostScene.KutuAcilisi, diver, 0, true) == 2, "Uyum değerleri");
            int sea = SocialMedia.PostGain(Rng.For(1, 1, 1), item, 0, PostScene.Dalis);
            int wrist = SocialMedia.PostGain(Rng.For(1, 1, 1), item, 0, PostScene.Bilek);
            int box = SocialMedia.PostGain(Rng.For(1, 1, 1), item, 0, PostScene.KutuAcilisi);
            Check(sea > wrist && wrist > box, "Uyum: yakışan yer daha çok takipçi getirir (" + sea + "/" + wrist + "/" + box + ")");

            // Tezgâhta "restorasyon" gönderisi: kusur cezası yok.
            var dirty = new WatchItem { modelId = diver.Id, condition = (int)WatchCondition.Iyi, defects = 1 };
            int bench = SocialMedia.PostGain(Rng.For(1, 1, 1), dirty, 0, PostScene.Tezgah);
            Check(bench > SocialMedia.PostGain(Rng.For(1, 1, 1), dirty, 0, PostScene.Bilek), "Tezgâh: kusurlu saat tezgâhta daha çok beğenilir");
            Check(bench >= wrist, "Tezgâh: kusur cezası yok");

            // Oyuncu bugünkü yerlerden birini seçer.
            var g = ShopGame.NewGame(12);
            while (g.State.inventory.Count < 4) g.State.inventory.Add(new WatchItem { id = 900 + g.State.inventory.Count, modelId = diver.Id });
            int dayWithTray = 1;
            while (!PostScenes.Daily(g.State.seed, dayWithTray, SaatOyunu.Core.Calendar.WeatherOn(g.State.seed, dayWithTray), 4).Contains(PostScene.Tepsi))
                dayWithTray++;
            g.State.day = dayWithTray;
            var options = g.TodayPostScenes;
            Check(options.Contains(PostScene.Tepsi), "Paylaşım: tepsili gün");
            var w = g.State.inventory[0];
            for (int s = 0; s < PostScenes.Count; s++)
                if (!options.Contains((PostScene)s)) Check(!g.PostWatch(w.id, s).Ok, "Paylaşım: bugün olmayan yerde çekilmez");
            Check(!g.PostWatch(w.id, 99).Ok && g.State.posts.Count == 0, "Paylaşım: geçersiz yer");
            Check(options.Contains(g.BestSceneFor(w)), "Paylaşım: en iyi yer bugünkülerden");
            Check(g.PostWatch(w.id, (int)PostScene.Tepsi).Ok, "Paylaşım: tepside");
            var post = g.State.posts[0];
            Check(post.scene == (int)PostScene.Tepsi && post.caption.Contains(PostScenes.Tag(PostScene.Tepsi)), "Paylaşım: yeri ve etiketi kaydedilir");
            var extras = post.extras.Split(',');
            Check(extras.Length == 3 && extras.All(id => Catalog.Get(id) != null), "Paylaşım: tepside yanındaki 3 saat");
            Check(!g.PostWatch(g.State.inventory[1].id, (int)PostScene.Bilek).Ok, "Paylaşım: günde bir kez");
            var reloaded = Reload(g);
            Check(reloaded.State.posts[0].scene == (int)PostScene.Tepsi && reloaded.State.posts[0].extras == post.extras, "Paylaşım: yer kayıtta kalır");
            post.scene = 77;
            Check(Reload(g).State.posts[0].scene == (int)PostScene.Vitrin, "Paylaşım: bozuk yer vitrine döner");

            // Yorumlar deterministik
            SocialMedia.OwnComment(3, 7, out var a1, out var t1);
            SocialMedia.OwnComment(3, 7, out var a2, out var t2);
            Check(a1 == a2 && t1 == t2 && !string.IsNullOrEmpty(t1), "Gönderi yorumu deterministik");
        }

        /// <summary>Pazar akşamı kiraya kasa yetmezse önce vadeli hesap kullanılır; o da yetmezse iflas ve oyun biter.</summary>
        private static void TestBankruptcy()
        {
            ShopGame Sunday(long money, long savings)
            {
                var g = ShopGame.NewGame(31);
                while (!Property.IsSunday(g.State.day)) g.State.day++;
                g.State.bankSavings = savings;
                g.DebugAddMoney(money - g.State.money);
                Check(g.StartDay().Ok, "İflas: gün açılır");
                int guard = 0;
                while (g.Phase == DayPhase.Open && guard++ < 200)
                {
                    var n = g.Current;
                    if (n == null) { g.CloseDay(); break; }
                    if (n.IsOpen) g.Reject(); // kimseyle iş yapma: kasa değişmesin
                    else g.NextCustomer();
                }
                return g;
            }

            long rent = ShopGame.NewGame(31).State.shops[0].weeklyRent;
            Check(rent > 0, "İflas: başlangıç dükkânının kirası var");

            var ok = Sunday(rent + 5_000, 0);
            Check(ok.Phase == DayPhase.Evening && !ok.Bankrupt && ok.State.money >= 0, "Kira ödenebiliyorsa iflas yok");
            Check(ok.AdvanceToNextDay().Ok, "Ertesi güne geçilir");

            var saved = Sunday(0, rent * 2);
            Check(!saved.Bankrupt && saved.State.money >= 0 && saved.State.today.rescued > 0 &&
                  saved.State.bankSavings < rent * 2, "Kasa yetmezse vadeli hesaptan karşılanır");

            var broke = Sunday(0, 0);
            Check(broke.Bankrupt && broke.State.money < 0, "Kira ödenemezse iflas");
            Check(!broke.AdvanceToNextDay().Ok && broke.Phase == DayPhase.Evening, "İflasta yeni gün yok");
        }

        /// <summary>Kredi: tek kredi, kapanınca 2 gün bekleme, 10 günde ödenmezse görevli, 2 gün sonra haciz, sonra kesinti.</summary>
        private static void TestLoanCollection()
        {
            // Kimseyle iş yapmadan bir gün geçir (kira iflası olmasın diye kasa dolu).
            void PassDay(ShopGame x)
            {
                if (x.State.money < 1_000_000) x.DebugAddMoney(1_000_000);
                Check(x.StartDay().Ok, "Kredi: gün açılır");
                int guard = 0;
                while (x.Phase == DayPhase.Open && guard++ < 200)
                {
                    var n = x.Current;
                    if (n == null) { x.CloseDay(); break; }
                    if (n.IsOpen) x.Reject();
                    else x.NextCustomer();
                }
                Check(x.AdvanceToNextDay().Ok, "Kredi: yeni gün");
            }

            var g = ShopGame.NewGame(41);
            Check(g.Borrow(1_000).Ok && g.State.loanDay == g.State.day, "Kredi çekilir, vade başlar");
            Check(!g.Borrow(500).Ok && g.LoanAvailable == 0, "Borç varken ikinci kredi yok");
            Check(g.LoanDueDay == g.State.day + Bank.LoanDays, "Vade 10 gün");
            Check(g.Repay(g.State.bankDebt).Ok && g.State.bankDebt == 0, "Kredi kapanır");
            Check(!g.Borrow(500).Ok && g.CooldownLeft == Bank.LoanCooldownDays, "Kapanınca 2 gün yeni kredi yok");
            PassDay(g);
            Check(!g.Borrow(500).Ok && g.CooldownLeft == 1, "Ertesi gün de yok");
            PassDay(g);
            Check(g.CooldownLeft == 0 && g.Borrow(500).Ok, "2 gün sonra kredi çekilir");

            // Vade geçer: görevli gelir, 2 gün süre verir, sonra borç kadar saate el koyar.
            int start = g.State.day;
            for (int i = 0; i < Bank.LoanDays; i++)
            {
                Check(g.State.collectorDay == 0, "Vade dolmadan görevli gelmez");
                PassDay(g);
            }
            Check(g.State.day == start + Bank.LoanDays && g.CollectorVisitToday && g.State.collectorDay == g.State.day,
                "10. gün sabahı tahsilat görevlisi gelir");
            int stock = g.State.inventory.Count;
            PassDay(g);
            Check(!g.SeizureToday && g.State.inventory.Count == stock, "Süre içinde haciz yok");
            long debt = g.State.bankDebt;
            long stockValue = 0;
            foreach (var w in g.State.inventory) stockValue += Bank.SeizeValue(w);
            PassDay(g);
            Check(g.SeizureToday && g.State.seizedWatches.Count > 0 && g.State.inventory.Count < stock, "2 gün sonra haciz");
            if (stockValue >= debt)
                Check(g.State.bankDebt == 0 && !g.State.garnish && g.State.loanClosedDay == g.State.day, "Saatler borcu kapatır");

            // Saatler yetmez: borç bitene kadar her satıştan yarısı kesilir.
            var h = ShopGame.NewGame(42);
            Check(h.Borrow(1_000).Ok, "Kredi (2)");
            h.State.bankDebt = 10_000_000; // saatlerin hepsi yetmeyecek
            for (int i = 0; i < Bank.LoanDays + Bank.CollectorGraceDays; i++) PassDay(h);
            Check(h.SeizureToday && h.State.inventory.Count == 0 && h.State.garnish && h.State.bankDebt > 0,
                "Saatlerin hepsi alınır, kesinti başlar");
            h.State.inventory.Add(new WatchItem { id = h.State.nextWatchId++, modelId = "t1_kasi_retro", condition = (int)WatchCondition.Iyi });
            long before = h.State.bankDebt, cash = h.State.money;
            Check(h.SellAtAuction(h.State.inventory[0].id, out var sale).Ok, "Mezatta satış");
            long cut = before - h.State.bankDebt;
            Check(cut > 0 && Math.Abs(cut - sale.Net * Bank.GarnishRatio) <= 1 && h.State.money == cash + sale.Net - cut &&
                  h.State.today.garnished == cut, "Satışın yarısı borca kesilir");
        }

        private static void TestBank()
        {
            var g = ShopGame.NewGame(14);
            long money = g.State.money;
            long limit = g.LoanLimit;
            Check(limit >= 3_000, "Kredi limiti");
            Check(!g.Borrow(limit + 10).Ok, "Limit aşılmamalı");
            Check(g.Borrow(2_000).Ok && g.State.money == money + 2_000 && g.State.bankDebt == 2_000, "Kredi");
            Check(g.Deposit(1_000).Ok && g.State.bankSavings == 1_000, "Mevduat");
            Check(!g.Deposit(g.State.money + 1).Ok, "Olmayan para yatırılmaz");
            g.StartDay();
            int guard = 0;
            while (g.Phase == DayPhase.Open && guard++ < 100)
            {
                var n = g.Current;
                if (n == null) { g.CloseDay(); break; }
                if (n.IsOpen) g.Reject(); else g.NextCustomer();
            }
            Check(g.State.bankDebt == 2_020 && g.State.today.interestPaid == 20, "Kredi faizi: " + g.State.bankDebt);
            Check(g.State.bankSavings == 1_002 && g.State.today.interestEarned == 2, "Mevduat faizi: " + g.State.bankSavings);
            Check(!g.Borrow(100).Ok, "Akşam banka işlemi yok");
            g.AdvanceToNextDay();
            long before = g.State.money;
            Check(g.Repay(100_000).Ok && g.State.bankDebt == 0 && g.State.money == before - 2_020, "Borcun tamamı ödenmeli");
            Check(!g.Repay(10).Ok, "Borç yokken ödeme olmaz");
            Check(g.Withdraw(100_000).Ok && g.State.bankSavings == 0, "Hepsini çek");
            Check(g.State.today.bank == -2_020 + 1_002, "Rapordaki banka akışı");
            var copy = Reload(g);
            Check(copy.State.bankDebt == g.State.bankDebt && copy.State.followers == g.State.followers, "Banka kaydı");
        }


        /// <summary>Mezatta satılan saat bir daha hiçbir müşteriye satılamamalı (kayıttan dönüşte de).</summary>
        /// <summary>Gizemli kutular: beş tür (farklı risk), içinden yalnızca saat ve malzeme çıkar, ortalamada kârlı.</summary>
        private static void TestMysteryBoxes()
        {
            for (int kind = 1; kind <= MysteryBoxes.KindCount; kind++)
                for (int tier = 0; tier < Catalog.TierCount; tier++)
                {
                    if (!MysteryBoxes.Allowed(kind, tier)) continue;
                    long ev = MysteryBoxes.Estimate(kind, tier);
                    MysteryBoxes.TypicalRange(kind, tier, out long low, out long high);
                    Check(ev > 0 && low > 0 && low <= high, $"Kutu değeri ({kind}/{tier})");
                    MysteryBoxes.RivalRange(kind, out double rlo, out double rhi);
                    Check(rlo < rhi && rhi < 1.0, "Rakipler kutuya ortalamanın altında çıkar");
                    var rng = new Rng(4242);
                    int n = 1500;
                    double net = 0;
                    for (int i = 0; i < n; i++)
                    {
                        var b = MysteryBoxes.Open(kind, tier, 7_000 + i);
                        Check(b.Items.Count > 0 && b.Value > 0, "Kutu boş çıkmaz");
                        Check(b.Watches.Count <= MysteryBoxes.MaxWatches(kind) && b.Watches.Count <= MysteryBoxes.MaxWatchesAny, "En fazla saat sayısı");
                        Check(b.Items.All(it => it.IsWatch ? it.Watch.Model != null && it.Supply < 0
                                : it.Supply >= 0 && it.Supply < Repairs.SupplySlots && it.Count > 0), "Kutudan sadece saat ve malzeme çıkar");
                        Check(b.Items.Count(it => it.IsWatch) == b.Watches.Count &&
                              b.Items.Where(it => !it.IsWatch).Sum(it => it.Count) == b.SupplySlots.Count, "Kartlar içerikle aynı");
                        for (int k = 1; k < b.Items.Count; k++)
                            Check(b.Items[k - 1].Value <= b.Items[k].Value, "En değerli kart en sonda açılır");
                        Check(b.Jackpot == b.Watches.Any(w => w.Rare), "Sürpriz parça");
                        Check(b.Items.All(it => !it.IsWatch || !it.Watch.Rare || it.Rarity >= BoxRarity.Nadir), "Sürpriz en az nadir");
                        if (kind == MysteryBoxes.Pallet || kind == MysteryBoxes.Chest || kind == MysteryBoxes.Heirloom)
                            Check(b.Watches.All(w => (w.Defects & (int)WatchDefect.Bozuk) == 0), "Bu kutulardan bozuk saat çıkmaz");
                        if (kind == MysteryBoxes.Chest)
                            Check(b.Watches.Select(w => w.Model.Brand).Distinct().Count() == 1, "Sandıktaki saatler tek marka");
                        long price = (long)(ev * rng.NextRange(rlo, rhi)) + Auctions.Step(ev);
                        net += b.Value - price;
                    }
                    Check(net > 0, $"Kutular ortalamada kârlı ({kind}/{tier}: {net / n:0})");
                    Check(MysteryBoxes.Open(kind, tier, 5).Value == MysteryBoxes.Open(kind, tier, 5).Value, "İçerik tohuma bağlı");
                }
            Check(!MysteryBoxes.Allowed(MysteryBoxes.Safe, 0), "En ucuz semtte kasa çıkmaz");

            // Risk: kasanın kötü çıkanı ortalamasına göre çekmeceninkinden çok daha düşük.
            MysteryBoxes.TypicalRange(MysteryBoxes.Safe, 2, out long safeLow, out _);
            MysteryBoxes.TypicalRange(MysteryBoxes.Drawer, 2, out long drawerLow, out _);
            Check((double)safeLow / MysteryBoxes.Estimate(MysteryBoxes.Safe, 2) < 0.5 * drawerLow / MysteryBoxes.Estimate(MysteryBoxes.Drawer, 2),
                "Kasa çekmeceden riskli");
            Check(MysteryBoxes.Risk(MysteryBoxes.Drawer) < MysteryBoxes.Risk(MysteryBoxes.Safe), "Risk yıldızları");

            // Mezatta kutu kazan ve aç
            int found = 0, doubles = 0;
            for (int seed = 1; seed < 80 && found < 8; seed++)
            {
                var g = ShopGame.NewGame(seed);
                g.DebugAddMoney(1_000_000);
                g.StartDay();
                var boxes = g.State.auctionLots.Where(l => l.IsBox).ToList();
                if (boxes.Count == 2)
                {
                    doubles++;
                    Check(boxes[0].box != boxes[1].box, "Aynı gün iki kutu farklı türden");
                }
                int idx = g.State.auctionLots.FindIndex(l => l.IsBox);
                if (idx < 0) continue;
                found++;
                var lot = g.State.auctionLots[idx];
                Check(lot.Model == null && lot.MarketValue > 0 && lot.startPrice < lot.MarketValue, "Kutu lotu");
                Check(MysteryBoxes.IsKind(lot.box) && MysteryBoxes.Allowed(lot.box, lot.boxTier), "Kutu türü");
                Check(Reload(g).State.auctionLots[idx].IsBox, "Kutu kayıtta kalır");
                // vitrinde tek boş yer bırak: kutu yine alınabilir, saatler vitrine girer (vitrin taşabilir)
                bool fill = found % 2 == 0;
                if (fill)
                {
                    while (!g.InventoryFull) g.State.inventory.Add(new WatchItem { id = g.State.nextWatchId++, modelId = g.State.inventory[0].modelId, condition = 2, purchasePrice = 1, listPrice = 10 });
                    Check(!g.CanBidOn(lot, lot.startPrice).Ok, "Vitrin tamamen doluysa kutuya teklif verilmez");
                    g.State.inventory.RemoveAt(g.State.inventory.Count - 1);
                    Check(g.CanBidOn(lot, lot.startPrice).Ok, "Bir boş yer kutu için yeter");
                }
                int invBefore = g.State.inventory.Count;
                int supBefore = g.State.supplies.Sum();
                long before = g.State.money;
                var r = g.State.today;
                long revBefore = r.revenue, spentBefore = r.spent;
                Check(g.StartAuction(idx).Ok, "Kutu mezatına katıl");
                var a = g.Auction;
                if (!a.PlayerLeads) Check(g.AuctionBid().Ok, "Kutuya teklif (vitrin dolu olsa da)");
                Check(g.AuctionClose().Ok && a.PlayerWon && a.Opened != null, "Kutu açıldı");
                var box = a.Opened;
                Check(a.Revealed == 0 && !a.AllRevealed && box.Items.Count > 0, "Kartlar kapalı başlar");
                Check(g.State.inventory.Count == invBefore + box.Watches.Count, "Kutudan çıkan saatler vitrine (dolu olsa da)");
                Check(g.State.supplies.Sum() == supBefore + box.SupplySlots.Count, "Malzemeler atölyeye");
                Check(g.State.money == before - a.Price, "Kasa: sadece ödenen para çıkar (hurda yok)");
                Check(r.revenue == revBefore && r.spent - spentBefore == a.Price, "Rapor tutar");
                if (box.Watches.Count > 0)
                {
                    long cost = g.State.inventory.Skip(invBefore).Sum(w => w.purchasePrice);
                    long watchValue = box.Items.Where(it => it.IsWatch).Sum(it => it.Value);
                    long expected = (long)Math.Round((double)a.Price * watchValue / Math.Max(1, box.Value));
                    Check(Math.Abs(cost - expected) <= box.Watches.Count, "Ödenen para eşyalara değerleri oranında paylaştırılır");
                }
                string before2 = a.ResultText;
                Check(g.RevealBoxItem().Ok && a.Revealed == 1, "Sıradaki kart açılır");
                if (box.Items.Count > 1) Check(a.ResultText == before2, "Sonuç hepsi açılınca yazılır");
                Check(g.RevealAllBoxItems().Ok && a.AllRevealed && a.ResultText != before2, "Hepsini aç");
                if (fill && box.Watches.Count > 1) Check(a.ResultText.Contains("Vitrin taştı"), "Vitrin taşınca uyarı");
                g.AuctionDismiss();
                Check(g.Auction == null, "Mezat listesine dön");
            }
            Check(found >= 6, "Mezatta kutular görülmeli");
            Check(doubles >= 1, "Bazı günler iki kutu çıkar");
        }

        /// <summary>Saatgram gündemi: bir kategorinin fiyatı 1-2 gün fırlar; alıcılar ve mezat daha çok öder.</summary>
        private static void TestTrends()
        {
            // Saat kartlarındaki kategori yazısı
            int withCat = 0, maxCats = 0;
            foreach (var m in Catalog.Models)
            {
                var cats = Trends.CategoriesOf(m);
                if (cats.Count > 0) withCat++;
                maxCats = Math.Max(maxCats, cats.Count);
                foreach (var c in cats) Check(Trends.Matches(m, c) && Trends.CategoryText(m).Contains(Trends.Label(c)), "Kategori yazısı: " + m.Id);
                Check(cats.Count == 0 ? Trends.CategoryText(m) == "" : Trends.CategoryText(m, 2).Split('·').Length == Math.Min(2, cats.Count),
                    "Kategori sınırı: " + m.Id);
            }
            Check(withCat > Catalog.Models.Count / 2, "Saatlerin çoğunun kategorisi var (" + withCat + ")");
            Console.WriteLine("  (kategori: " + withCat + "/" + Catalog.Models.Count + " saatte, en çok " + maxCats + ")");
            for (int c = 0; c < Trends.CategoryCount; c++)
                Check(Catalog.Models.Count(m => Trends.Matches(m, (WatchCategory)c)) >= 2, "Kategoride saat var: " + (WatchCategory)c);
            Check(Trends.Matches(Catalog.Get("t1_kasi_dalgic"), WatchCategory.Dalgic) && Trends.Matches(Catalog.Get("t4_roler_gunluk"), WatchCategory.AltinKasa),
                "Kategori eşleşmesi");

            // Üretim: sık ama her gün değil, 1-2 gün, en fazla 2 tane
            var list = new List<TrendState>();
            int rolled = 0, rumors = 0;
            for (int day = 1; day <= 400; day++)
            {
                var t = Trends.Roll(Rng.For(5, day, 9), day, list);
                Check(list.Count(x => x.endDay >= day) <= Trends.MaxActive, "En fazla iki trend");
                if (t == null) continue;
                rolled++;
                if (t.startDay > day) rumors++;
                Check(t.endDay - t.startDay <= 1 && t.endDay >= t.startDay, "Trend 1-2 gün");
                Check(t.percent >= 35 && t.percent <= 80, "Artış %35-80");
                Check(!string.IsNullOrEmpty(Trends.Headline(t)), "Haber metni");
                Check(!list.Any(x => x.endDay >= day && x.category == t.category), "Aynı anda aynı kategori iki kez olmaz");
                list.Add(t);
            }
            Check(rolled > 60 && rolled < 160 && rumors > 10, $"Trend sıklığı ({rolled}, söylenti {rumors})");

            // Fiyat etkisi
            var g = ShopGame.NewGame(55);
            g.DebugAddMoney(100_000);
            var w = g.State.inventory[0];
            w.modelId = "t1_kasi_dalgic";
            w.defects = 0;
            w.listPrice = 99_999; // etiketi yüksek tut, alıcı sınırına baksın
            long normal = w.MarketValue;
            Check(!g.IsTrending(w) && g.TrendValue(w) == normal, "Trend yokken normal değer");
            g.State.trends.Add(new TrendState { category = (int)WatchCategory.Dalgic, announceDay = 1, startDay = 1, endDay = 1, percent = 60 });
            Check(g.IsTrending(w) && g.TrendValue(w) == Money.RoundNice(normal * 1.6), "Trend değeri +%60");
            Check(Reload(g).State.trends.Count == 1 && Reload(g).IsTrending(Reload(g).State.inventory[0]), "Trend kayıtta kalır");
            var rumor = new TrendState { category = (int)WatchCategory.Pilot, announceDay = 1, startDay = 2, endDay = 2, percent = 50 };
            g.State.trends.Add(rumor);
            Check(rumor.Rumor(1) && g.TrendMultiplier(Catalog.Get("t1_people_pilot")) == 1.0, "Söylenti bugün fiyatı değiştirmez");
            Check(g.VisibleTrends.Count == 2 && g.UnseenTrends == 2, "Gündemde iki haber");
            g.MarkTrendsSeen();
            Check(g.UnseenTrends == 0, "Haberler görüldü");

            long min, max, min2, max2;
            ShopGame.AuctionSaleRange(w, out min, out max);
            g.AuctionSaleRangeToday(w, out min2, out max2);
            Check(min2 > min && max2 > max, "Mezat tahmini trendle yükselir");

            // Mezatta trendli satış daha pahalıya gider (aynı tohum, trendsiz kopya ile karşılaştır)
            var plain = Reload(g);
            plain.State.trends.Clear();
            g.StartDay(); plain.StartDay();
            AuctionSale s1, s2;
            int id = w.id;
            if (g.SellAtAuction(id, out s1).Ok && plain.SellAtAuction(id, out s2).Ok)
                Check(s1.FinalPrice > s2.FinalPrice, "Trenddeki saat mezatta daha pahalı");

            // Alıcı: trenddeki saati tercih eder ve daha çok değer biçer
            int seen = 0;
            for (int seed = 100; seed < 160 && seen < 5; seed++)
            {
                var b = ShopGame.NewGame(seed);
                b.DebugAddMoney(50_000);
                foreach (var item in b.State.inventory) { item.modelId = "t1_kasi_dalgic"; item.defects = 0; item.condition = 3; item.listPrice = 1_800; }
                b.State.trends.Add(new TrendState { category = 0, announceDay = 1, startDay = 1, endDay = 1, percent = 80 });
                b.StartDay();
                while (b.Phase == DayPhase.Open)
                {
                    var n = b.Current;
                    if (n == null) break;
                    if (n.IsOpen && !n.PlayerBuys)
                    {
                        seen++;
                        Check(n.Customer.MarketValue == b.ValueToday(n.Customer.Watch) && n.Customer.MarketValue > n.Customer.Watch.MarketValue,
                            "Alıcı trend değerini bilir");
                        b.Reject();
                    }
                    else if (n.IsOpen) b.Reject();
                    else if (!b.NextCustomer().Ok) break;
                }
            }
            Check(seen >= 3, "Trendli saate alıcı geldi");
        }

        /// <summary>Koleksiyoner siparişleri: kabul, teslim, süre dolunca itibar kaybı, sahte saat, rapor.</summary>
        private static void TestOrders()
        {
            int offered = 0;
            for (int day = 1; day <= 500; day++)
            {
                var o = Orders.Roll(Rng.For(3, day, 10), day, day % 5, Rng.For(3, day, 11));
                if (o == null) continue;
                offered++;
                Check(day >= Orders.FirstDay && o.days >= 3 && o.days <= 4 && o.reward > 0, "Sipariş şartları");
                Check(Catalog.Models.Any(m => (int)m.Tier >= o.minTier && (int)m.Tier <= day % 5 && Trends.Matches(m, o.Category)),
                    "Siparişe uyan saat katalogda var");
                Check(!string.IsNullOrEmpty(Orders.Request(o)) && !string.IsNullOrEmpty(o.name), "Koleksiyonerin isteği");
                // ödül, en ucuz uygun saatin değerinden yüksek
                long cheapest = Catalog.Models.Where(m => (int)m.Tier >= o.minTier && (int)m.Tier <= day % 5 && Trends.Matches(m, o.Category))
                    .Min(m => Catalog.MarketValue(m, o.MinCondition));
                Check(o.reward >= cheapest * 1.7, "Ödül yüksek");
            }
            Check(offered > 25 && offered < 100, $"Sipariş sıklığı ({offered})");

            // Akış
            ShopGame g = null;
            for (int seed = 1; seed < 400 && g == null; seed++)
            {
                var t = ShopGame.NewGame(seed);
                for (int d = 0; d < 30 && t.OfferedOrder == null; d++) { t.StartDay(); while (t.Phase == DayPhase.Open) { var n = t.Current; if (n != null && n.IsOpen) t.Reject(); else if (!t.NextCustomer().Ok) break; } t.AdvanceToNextDay(); }
                if (t.OfferedOrder != null) g = t;
            }
            Check(g != null, "Koleksiyoner geldi");
            if (g == null) return;
            var order = g.OfferedOrder;
            Check(Reload(g).OfferedOrder != null, "Sipariş kayıtta kalır");

            // Cevap vermeden dükkânı açarsan gider
            var g2 = Reload(g);
            g2.StartDay();
            Check(g2.State.orders.Last().Status == OrderStatus.Declined && g2.ActiveOrder == null, "Cevapsız koleksiyoner gider");

            Check(g.AcceptOrder().Ok && g.ActiveOrder != null && g.OfferedOrder == null, "Sipariş kabul");
            var model = Catalog.Models.First(m => (int)m.Tier >= order.minTier && Trends.Matches(m, order.Category));
            var watch = new WatchItem { id = g.State.nextWatchId++, modelId = model.Id, condition = (int)WatchCondition.Sifir, purchasePrice = 100, listPrice = 1 };
            var bad = new WatchItem { id = g.State.nextWatchId++, modelId = model.Id, condition = (int)WatchCondition.Sifir, defects = (int)WatchDefect.Bozuk, purchasePrice = 1, listPrice = 1 };
            g.State.inventory.Add(watch);
            g.State.inventory.Add(bad);
            Check(g.OrderMatches().Count == 1 && !g.DeliverOrder(bad.id).Ok, "Bozuk saat siparişe uymaz");

            // Sahte verirsen koleksiyoner anlar
            var g3 = Reload(g);
            g3.State.inventory.First(w => w.id == watch.id).fake = true;
            int rep3 = g3.State.reputation;
            Check(!g3.DeliverOrder(watch.id).Ok && g3.ActiveOrder == null && g3.State.reputation == Math.Max(0, rep3 - Orders.FakeReputation)
                  && g3.FindWatch(watch.id).KnownFake, "Sahte saat yakalanır");

            long money = g.State.money, rev = g.State.today.revenue;
            int rep = g.State.reputation;
            Check(g.DeliverOrder(watch.id).Ok, "Teslim");
            Check(g.State.money == money + order.reward && g.State.today.revenue == rev + order.reward, "Ödül kasaya, rapora");
            Check(g.State.reputation == rep + order.reputation && g.FindWatch(watch.id) == null, "İtibar ve vitrin");
            Check(order.Status == OrderStatus.Delivered && g.ActiveOrder == null, "Sipariş bitti");

            // Süre dolarsa itibar gider
            var g4 = Reload(g);
            var late = g4.State.orders.Last();
            late.status = (int)OrderStatus.Accepted;
            g4.State.reputation = 100;
            for (int i = 0; i < late.days + 1; i++)
            {
                if (g4.Phase == DayPhase.Morning) g4.StartDay();
                while (g4.Phase == DayPhase.Open) { var n = g4.Current; if (n != null && n.IsOpen) g4.Reject(); else if (!g4.NextCustomer().Ok) break; }
                g4.AdvanceToNextDay();
                if (late.Status == OrderStatus.Failed) break;
            }
            Check(late.Status == OrderStatus.Failed && g4.FailedToday == late, "Süre doldu");
            Check(g4.State.reputation < 100, "Kaçan sipariş itibar düşürür");
        }

        private static void TestAuctionNoDoubleSale()
        {
            for (int seed = 1; seed <= 150; seed++)
            {
                var g = ShopGame.NewGame(seed);
                g.DebugAddMoney(100_000);
                var rnd = new Random(seed);
                var sold = new HashSet<int>();
                for (int day = 0; day < 8; day++)
                {
                    if (g.Phase == DayPhase.Morning) g.StartDay();
                    int sellAt = rnd.Next(0, 6);
                    int step = 0;
                    while (g.Phase == DayPhase.Open && step < 1000)
                    {
                        if (step++ == sellAt && g.State.inventory.Count > 0)
                        {
                            var w = g.State.inventory[rnd.Next(g.State.inventory.Count)];
                            AuctionSale sale;
                            if (g.SellAtAuction(w.id, out sale).Ok)
                            {
                                sold.Add(w.id);
                                if (rnd.Next(2) == 0) g = Reload(g);
                            }
                        }
                        var n = g.Current;
                        if (n != null && n.IsOpen)
                        {
                            if (!n.PlayerBuys && !n.IsService && n.Customer.Watch != null)
                            {
                                Check(!sold.Contains(n.Customer.Watch.id), "Mezatta satılan saat müşteriye gösterilmemeli");
                                Check(g.FindWatch(n.Customer.Watch.id) == n.Customer.Watch, "Müşterinin baktığı saat vitrinde olmalı");
                            }
                            if (!g.AcceptOffer().Ok) g.Reject();
                        }
                        else if (!g.NextCustomer().Ok) break;
                    }
                    if (g.Phase == DayPhase.Evening) g.AdvanceToNextDay();
                }
            }
        }

        /// <summary>Canlı mezat: rakipler kendi aralarında artırır, son saniyeci girer, sınırlar aşılmaz.</summary>
        private static void TestLiveAuction()
        {
            int sessions = 0, rose = 0, snipes = 0, jumps = 0, chats = 0, quits = 0;
            for (int seed = 1; seed <= 60; seed++)
            {
                var g = ShopGame.NewGame(seed);
                g.DebugAddMoney(100_000_000);
                g.State.inventory.Clear();
                for (int i = 0; i < g.State.auctionLots.Count; i++)
                {
                    var lot = g.State.auctionLots[i];
                    if (lot.Done || !g.StartAuction(i).Ok) continue;
                    var a = g.Auction;
                    sessions++;
                    Check(a.Rivals.Count >= Auctions.MinRivals && a.Rivals.Count <= Auctions.MaxRivals, "Rakip sayısı");
                    Check(a.Rivals.Select(r => r.Name).Distinct().Count() == a.Rivals.Count, "Rakip adları farklı");
                    bool playerJoins = seed % 2 == 0;
                    int guard = 0;
                    while (guard++ < 300)
                    {
                        if (playerJoins && !a.PlayerLeads && a.NextBid <= lot.MarketValue * 1.2)
                        {
                            var bid = g.AuctionBid();
                            if (!bid.Ok) playerJoins = false; // vitrin doldu (kutu için boş yer gerekir)
                            continue;
                        }
                        if (g.AuctionRivalTurn()) continue;
                        if (!g.AuctionSnipe()) break;
                    }
                    Check(guard < 300, "Mezat biter");
                    if (a.Price > lot.startPrice) rose++;
                    for (int k = 1; k < a.Bids.Count; k++)
                    {
                        Check(a.Bids[k].Amount > a.Bids[k - 1].Amount, "Teklifler artar");
                        Check(a.Bids[k].Name != a.Bids[k - 1].Name, "Kimse kendi teklifini geçmez");
                        if (!a.Bids[k].Player) Check(a.Bids[k].Amount <= RivalLimit(a, a.Bids[k].Name), "Rakip kendi sınırını aşmaz");
                    }
                    snipes += a.Bids.Count(b => b.Snipe);
                    jumps += a.Bids.Count(b => b.Jump > 1);
                    chats += a.Chat.Count;
                    quits += a.Rivals.Count(r => r.Out);
                    foreach (var r in a.Rivals)
                        Check(a.Bids.Count(b => b.Snipe && b.Name == r.Name) <= Auctions.MaxSnipes, "En çok iki son saniye");
                    if (a.PlayerLeads) Check(a.Price <= RivalTop(a) + a.Step, "Oyuncu en çok en güçlü rakibin sınırı + bir adım öder");
                    g.AuctionClose();
                    g.AuctionDismiss();
                }
            }
            Check(rose >= sessions * 0.8, "Oyuncu girmese de fiyat çoğu mezatta yükselir (" + rose + "/" + sessions + ")");
            Check(snipes > 0 && jumps > 0 && chats > 0 && quits > 0, "Son saniye, atlama, sohbet ve çekilme görülür");

            // Aynı tohum aynı mezat
            string Run()
            {
                var g = ShopGame.NewGame(5);
                g.StartAuction(0);
                while (g.AuctionRivalTurn() || g.AuctionSnipe()) { }
                return string.Join(",", g.Auction.Bids.Select(b => b.Name + ":" + b.Amount));
            }
            Check(Run() == Run(), "Mezat tekrarlanabilir");
        }

        private static long RivalLimit(AuctionSession a, string name)
        {
            var f = typeof(AuctionRival).GetField("Max", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            return (long)f.GetValue(a.Rivals.First(r => r.Name == name));
        }

        private static long RivalTop(AuctionSession a) => a.Rivals.Max(r => RivalLimit(a, r.Name));

        private static void TestAuctions()
        {
            var g = ShopGame.NewGame(21);
            g.DebugAddMoney(50_000);
            Check(g.State.auctionLots.Count(l => !l.IsBox) == Auctions.LotCount && g.State.auctionDay == 1, "Mezat listesi");
            Check(g.State.auctionLots.All(l => l.startPrice > 0 && l.startPrice < l.MarketValue), "Açılış fiyatı");
            Check(Reload(g).State.auctionLots[1].modelId == g.State.auctionLots[1].modelId, "Mezat listesi kayıtta kalmalı");

            // Satın alma: oyuncu hep artırır, rakip pes edince kazanır.
            g.State.inventory.Clear();
            var lot = g.State.auctionLots[0];
            Check(g.StartAuction(0).Ok, "Mezata katıl");
            var a = g.Auction;
            Check(a != null && !a.PlayerLeads && a.Price == lot.startPrice, "Rakip açılışı yapar");
            Check(!g.StartAuction(1).Ok, "Aynı anda iki mezat olmaz");
            int guard = 0;
            while (guard++ < 200)
            {
                if (!a.PlayerLeads) Check(g.AuctionBid().Ok, "Teklif ver");
                else if (!g.AuctionRivalTurn()) break;
            }
            Check(a.PlayerLeads, "Sonunda oyuncu önde");
            Check(a.Bids.Zip(a.Bids.Skip(1), (x, y) => y.Amount > x.Amount).All(b => b), "Teklifler artmalı");
            long money = g.State.money;
            Check(g.AuctionClose().Ok && a.PlayerWon, "Mezatı kazan");
            Check(g.State.money == money - a.Price && g.State.inventory.Count == 1, "Saat vitrine gelmeli");
            Check(g.State.inventory[0].defects == lot.defects && lot.result == 1, "Kusurlarıyla gelir");
            g.AuctionDismiss();
            Check(!g.StartAuction(0).Ok, "Biten mezata tekrar girilmez");

            // Kaybetmek: oyuncu hiç teklif vermez.
            Check(g.StartAuction(1).Ok && g.AuctionClose().Ok, "Teklifsiz mezat");
            Check(g.State.auctionLots[1].result == 2 && !g.Auction.PlayerWon, "Rakip kazanır");
            g.AuctionDismiss();

            // Satış: günde bir, komisyonlu.
            var w = g.State.inventory[0];
            w.defects &= ~(int)WatchDefect.Bozuk; // bozuk saat mezata konamaz
            long before = g.State.money;
            AuctionSale sale;
            Check(g.SellAtAuction(w.id, out sale).Ok && sale != null, "Mezatta sat");
            Check(sale.Bids.Count >= 4 && sale.Bids.Last().Amount == sale.FinalPrice, "Satış teklifleri");
            Check(sale.Bids.Zip(sale.Bids.Skip(1), (x, y) => y.Amount > x.Amount).All(b => b), "Satış teklifleri artmalı");
            Check(sale.Commission == Auctions.Commission(sale.FinalPrice) && g.State.money == before + sale.Net, "Komisyon");
            Check(g.State.inventory.Count == 0 && g.State.today.revenue == sale.Net, "Satış rapora yazılmalı");
            g.DebugAddMoney(0);
            Check(!g.SellAtAuction(1, out sale).Ok, "Günde bir satış");

            // Ertesi gün yeni liste.
            g.StartDay();
            int guard2 = 0;
            while (g.Phase == DayPhase.Open && guard2++ < 100)
            {
                var n = g.Current;
                if (n == null) { g.CloseDay(); break; }
                if (n.IsOpen) g.Reject(); else g.NextCustomer();
            }
            Check(!g.StartAuction(2).Ok, "Akşam mezat yok");
            g.AdvanceToNextDay();
            Check(g.State.auctionDay == 2 && g.State.auctionLots.All(l => !l.Done), "Yeni günün mezatı");
        }

        private static void TestCampaigns()
        {
            var g = ShopGame.NewGame(31);
            g.DebugAddMoney(100_000);
            int expected = g.ExpectedCustomers;
            var radio = Campaigns.Get("radyo");
            long money = g.State.money;
            Check(g.BuyCampaign("radyo").Ok, "Kampanya alınmalı");
            Check(g.State.money == money - g.CampaignCost(radio), "Kampanya bedeli düşülmeli");
            Check(g.ExpectedCustomers == expected + radio.Customers, "Kampanya müşteri getirmeli");
            Check(!g.BuyCampaign("ilan").Ok, "Günde bir kampanya");
            g.StartDay();
            Check(g.State.customersToday >= g.TodayCustomersMin, "Kampanyalı gün");
            int guard = 0;
            while (g.Phase == DayPhase.Open && guard++ < 200)
            {
                var n = g.Current;
                if (n == null) { g.CloseDay(); break; }
                if (n.IsOpen) g.Reject(); else g.NextCustomer();
            }
            g.AdvanceToNextDay();
            Check(g.ExpectedCustomers == expected && g.TodayCampaign == null, "Kampanya ertesi gün biter");
            g.StartDay();
            Check(!g.BuyCampaign("ilan").Ok, "Dükkân açıkken kampanya alınamaz");
        }

        private static void TestSwitchShopOffers()
        {
            var g = ShopGame.NewGame(44);
            g.DebugAddMoney(10_000_000);
            g.DebugAddReputation(2_000);
            Check(g.OpenNewShop("nisantasi").Ok, "Nişantaşı açılmalı");
            Check(g.SwitchActiveShop(g.IndexOfShop("nisantasi")).Ok, "Nişantaşı'na geç");
            Check(g.State.supplierOffers.All(o => o.Model.Tier != WatchTier.Markasiz), "Nişantaşı toptancısı markasız getirmemeli");
            Check(g.State.auctionLots.All(l => l.IsBox || l.Model.Tier != WatchTier.Markasiz), "Nişantaşı mezatında markasız olmamalı");
        }

        private static void TestMigrationFromVersion1()
        {
            // Sürüm 1: [Vitrin, Dekorasyon, Reklam, Güvenlik]
            var s = new GameState
            {
                saveVersion = 1,
                money = 1_000,
                shops = new List<ShopState>
                {
                    new ShopState { districtId = "mahalle", upgrades = new[] { 2, 2, 1, 0 } },
                    new ShopState { districtId = "carsi", upgrades = new[] { 1, 1, 0, 1 }, furniture = null },
                },
            };
            var g = new ShopGame(s);
            var a = g.State.shops[0];
            var b = g.State.shops[1];
            Check(a.Level(UpgradeType.Vitrin) == 2 && a.Level(UpgradeType.Reklam) == 1 && a.Level(UpgradeType.Guvenlik) == 0,
                "Mahalle geliştirmeleri taşınmalı");
            Check(b.Level(UpgradeType.Vitrin) == 1 && b.Level(UpgradeType.Reklam) == 0 && b.Level(UpgradeType.Guvenlik) == 1,
                "Çarşı geliştirmeleri taşınmalı");
            long refund = 1_000 + 3_000 + Money.RoundNice(1_000 * 1.5);
            Check(g.State.money == 1_000 + refund, $"Dekorasyon parası iade edilmeli ({g.State.money})");
            Check(g.State.saveVersion == GameState.CurrentVersion && b.furniture != null, "Sürüm güncellenmeli");

            var again = new ShopGame(g.State);
            Check(again.State.money == 1_000 + refund, "İade bir kez yapılmalı");
            Check(a.Level(UpgradeType.Vitrin) == 2 && g.DisplayCapacity >= 8, "Vitrin kapasitesi azalmamalı");

            // Sürüm 2: vitrin 4 + 2/seviye idi; eski modeller yeni markalara taşınır.
            var s2 = new GameState
            {
                saveVersion = 2,
                shops = new List<ShopState> { new ShopState { districtId = "mahalle", upgrades = new[] { 4, 0, 0 } } },
                inventory = new List<WatchItem> { new WatchItem { id = 1, modelId = "t4_regalis_altin", condition = 4 } },
            };
            var g2 = new ShopGame(s2);
            Check(g2.DisplayCapacity >= 12, "Eski vitrin (12) korunmalı: " + g2.DisplayCapacity);
            Check(g2.State.inventory.Count == 1 && g2.State.inventory[0].modelId == "t4_roler_gunluk", "Eski model taşınmalı");
        }
    }

    /// <summary>Makul oynayan basit bir bot (ekonomi dengesini ölçmek için).</summary>
    public sealed class Bot
    {
        public void DeliverOrder(ShopGame g)
        {
            var m = g.OrderMatches().OrderBy(w => w.MarketValue).FirstOrDefault();
            if (m != null && g.DeliverOrder(m.id).Ok) OrdersDelivered++;
        }

        public int OrdersDelivered, OrdersFailed, OrdersOffered;
        public int Couriers;
        public int GiftWraps, ThievesCaught, TurnIns, ExamsTaken, Competitions, CupWins, Shows, FairBuys, FleaBuys;
        private readonly Random _hand = new Random(777);
        internal static readonly string Skip = Environment.GetEnvironmentVariable("BOT_SKIP") ?? "";

        /// <summary>Yeni sistemler: rozetler, polis, sigorta, hediye kutusu, usta, yarışma, fuar, bit pazarı, görünüş.</summary>
        private void Extras(ShopGame g)
        {
            foreach (var id in g.State.achievements.ToList())
                if (!g.IsClaimed(id)) g.ClaimAchievement(id);

            foreach (var w in g.WantedWatches.ToList())
                if (g.TurnInToPolice(w.id).Ok) TurnIns++;

            foreach (var w in g.State.inventory.ToList())
                if (!w.insured && w.MarketValue >= 20_000 && g.InsurancePremium(w) <= g.State.money * 0.03) g.InsureWatch(w.id);

            int left;
            if (g.UpcomingGiftDay(out left) != null && g.State.giftBoxes < 3 && g.State.money > 2_000) g.BuyGiftBoxes();

            // Usta sınavı: insan eli, 0.55-1.0 arası puan
            if (!Skip.Contains("exam"))
            if (g.MasterVisitToday)
            {
                ExamsTaken++;
                g.FinishExam(0.55 + _hand.NextDouble() * 0.45);
            }

            // Tamirciler Kupası: ücret paranın %10'undan azsa katıl
            if (!Skip.Contains("comp"))
            if (g.CompetitionToday && g.CompetitionFee <= g.State.money * 0.1 && g.EnterCompetition().Ok)
            {
                Competitions++;
                while (g.CompetitionRunning) if (g.PlayMatch(0.5 + _hand.NextDouble() * 0.45).Won) CupWins++;
            }

            // "Kaç Para Eder?": göz kararı, %30'a kadar şaşan tahminler
            if (!Skip.Contains("show"))
            if (g.ShowToday && g.EnterShow().Ok)
            {
                Shows++;
                while (g.ShowRunning)
                    g.GuessPrice((long)(g.ShowRounds[g.ShowRoundIndex].Value * Math.Exp((_hand.NextDouble() + _hand.NextDouble() - 1) * 0.5)));
            }

            // "Hangi Marka?": kadran görününce cevap verir, çoğunu bilir
            if (!Skip.Contains("show"))
            if (g.BrandToday && g.EnterBrand().Ok)
            {
                Shows++;
                while (g.BrandRunning)
                {
                    g.BrandReveal();
                    int answer = g.BrandRounds[g.BrandRoundIndex].Answer;
                    g.AnswerBrand(_hand.NextDouble() < 0.65 ? answer : (answer + 1) % BrandShow.ChoiceCount);
                }
            }

            // Fuar: vintage ve japon standından değerinin %75'inden ucuz olanı al
            if (!Skip.Contains("fair"))
            if (g.FairOpen)
            {
                for (int stand = 0; stand < Markets.PartsStand; stand++)
                    foreach (int i in g.FairOfferIndices(stand))
                    {
                        var o = g.State.fairOffers[i];
                        if (o.sold || g.State.inventory.Count >= g.DisplayCapacity - 1) continue;
                        if (g.ActiveDistrict.TierPercent((int)o.Model.Tier) < 10) continue;
                        if (o.price <= o.MarketValue * 0.75 && o.price <= g.State.money * 0.2 && g.BuyFairOffer(i).Ok) FairBuys++;
                    }
            }

            // Bit pazarı: bakabildiği kadar bak, gerçek ve orta segment olanı al
            if (!Skip.Contains("flea"))
            if (g.FleaOpen)
            {
                var items = g.FleaItems;
                for (int i = 0; i < items.Count && g.FleaLooksLeft > 0; i++) g.LookAtFlea(i);
                for (int i = 0; i < items.Count; i++)
                {
                    var it = items[i];
                    if (!it.looked || it.sold || it.fake || it.Model.Tier < WatchTier.OrtaSegment) continue;
                    if (g.State.inventory.Count >= g.DisplayCapacity - 1 || it.price > g.State.money * 0.2) continue;
                    if (g.BuyFlea(i).Ok) FleaBuys++;
                }
            }

            if (!Skip.Contains("fullset")) FullSetAndDealer(g);
            if (!Skip.Contains("museum")) Museum(g);
            if (!Skip.Contains("cars")) Garage(g);

            // Görünüş: sıradaki seçenek paranın %5'inden ucuzsa
            if (!Skip.Contains("looks"))
            foreach (LookPart part in new[] { LookPart.Sign, LookPart.Glass, LookPart.Wall })
            {
                var list = Looks.Options(part);
                int next = Looks.Selected(g.ActiveShop, part) + 1;
                while (next < list.Count && list[next].Quality <= Looks.Current(g.ActiveShop, part).Quality) next++;
                if (next < list.Count && g.LookCost(part, next) <= g.State.money * 0.05) g.BuyLook(part, next);
            }
        }

        public int SpareBoxes, DealerOrders, Collected, CarsBought;

        /// <summary>Vasıta: kasada fiyatının 20 katı birikince sıradaki arabayı al.</summary>
        private void Garage(ShopGame g)
        {
            var car = Cars.All.FirstOrDefault(c => !g.OwnsCar(c.Id));
            if (car != null && car.Price * 20 <= g.State.money && g.BuyCar(car.Id).Ok) CarsBought++;
        }

        /// <summary>Kutu ve bayi: temiz saate kayıp kutuyu al, bayiden gelenleri teslim al, parası boldan sipariş ver.</summary>
        private void FullSetAndDealer(ShopGame g)
        {
            foreach (var w in g.State.inventory.ToList())
            {
                if (w.box || !FullSet.Applies(w.Model) || w.Condition < WatchCondition.CokIyi || w.defects != 0) continue;
                long price = FullSet.SpareBoxPrice(w.Model);
                if (price <= g.State.money * 0.05 && g.BuySpareBox(w.id).Ok) SpareBoxes++;
            }
            foreach (var o in g.State.dealerOrders.Where(o => o.Status == DealerOrderStatus.Ready).ToList())
                g.ClaimDealerOrder(o.id);
            int free = g.DisplayCapacity - g.State.inventory.Count - g.OpenDealerOrders.Count;
            if (free < 2 || g.OpenDealerOrders.Count >= 1) return;
            var pick = g.DealerModels
                .Where(m => g.ActiveDistrict.TierPercent((int)m.Tier) >= 15 && g.DealerPrice(m) <= g.State.money * 0.15)
                .OrderByDescending(m => m.BasePrice).FirstOrDefault();
            if (pick != null && g.OrderFromDealer(pick.Id).Ok) DealerOrders++;
        }

        /// <summary>Koleksiyon: parası çok bol olunca vitrindeki en prestijli temiz saati duvara as.</summary>
        private void Museum(ShopGame g)
        {
            var w = g.State.inventory
                .Where(x => !x.IsBroken && !x.KnownFake && !x.hot && x.MarketValue * 30 <= g.State.money)
                .OrderByDescending(x => Collection.Prestige(x)).ThenByDescending(x => x.MarketValue).FirstOrDefault();
            if (w == null) return;
            if (g.CollectionFull)
            {
                // Duvar doluysa en sönük saati vitrine indir (sonra satılır), yerine daha prestijlisini as.
                var worst = g.State.collection.OrderBy(x => Collection.Prestige(x)).ThenBy(x => x.MarketValue).First();
                if (Collection.Prestige(worst) + 2 > Collection.Prestige(w) || !g.RemoveFromCollection(worst.id).Ok) return;
            }
            if (g.AddToCollection(w.id).Ok) Collected++;
        }

        public int CallsAnswered, Evictions, BuyOuts, Hires;

        /// <summary>Sarı Site: şubelere tezgâhtar, ev sahibine cevap, dükkânı temizle.</summary>
        public void Staff(ShopGame g)
        {
            if (Skip.Contains("staff")) return;
            for (int i = 0; i < g.State.shops.Count; i++)
            {
                var shop = g.State.shops[i];
                if (shop.hikeRent > 0)
                {
                    if (shop.hikeRent <= shop.weeklyRent * 1.25) g.AcceptHike(i); else g.RejectHike(i);
                }
                if (!shop.owned && (shop.evictionDay > 0 || Property.BuyOutPrice(g.State.seed, g.State.day, shop) <= g.State.money * 0.15))
                    if (g.BuyOutShop(i).Ok) BuyOuts++;
            }
            // Aktif dükkândaki tezgâhtar boşta kalmasın: tezgâhtarsız şubeye gönder.
            var idle = g.State.employees.Where(e => e.IsTeller && (string.IsNullOrEmpty(e.shop) || e.shop == g.ActiveShop.districtId))
                .OrderByDescending(e => e.stars).ToList();
            for (int i = 0; i < g.State.shops.Count; i++)
            {
                if (i == g.State.activeShop) continue;
                var shop = g.State.shops[i];
                if (g.TellerOf(shop) != null) continue;
                if (idle.Count > 0) { g.Transfer(idle[0].id, i); idle.RemoveAt(0); continue; }
                var best = g.Candidates.Where(c => c.IsTeller).OrderByDescending(c => c.stars).FirstOrDefault();
                if (best != null && g.WageAt(best, shop) * 10 <= g.State.money) { g.Hire(best.id, i); Hires++; }
            }
            for (int i = 0; i < g.State.shops.Count; i++)
            {
                var shop = g.State.shops[i];
                if (g.CleanerOf(shop) != null || shop.District.BranchIncome < 1500) continue;
                var c = g.Candidates.FirstOrDefault(x => !x.IsTeller);
                if (c != null && g.WageAt(c, shop) * 20 <= g.State.money) g.Hire(c.id, i);
            }
            if (g.ActiveShop.dirt >= 40) g.Clean(0.85); // temizlik mini oyunu
        }

        public void Phone(ShopGame g)
        {
            CoverTonight(g);
            if (g.PendingChase != null)
            {
                // Kovalamaca mini oyunu: güvenlik ne kadar iyiyse yakalama o kadar olası
                var rng = new Random(g.State.day * 131 + g.State.customerIndex);
                g.FinishChase(rng.NextDouble() < Security.ChaseCatchChance(g.SecurityLevel));
            }
            var c = g.IncomingCall;
            if (c == null) return;
            CallsAnswered++;
            bool accept = c.Kind == CallKind.Buy
                ? !c.suspicious && c.price < c.estimate * 0.8 && c.price <= g.State.money * 0.5
                : c.price > c.estimate && c.price < c.estimate * 1.35;
            g.AnswerCall(c.id, accept);
        }

        public int SocialSold, SocialBought, Films, Bulks, BulkAccepted, HallWon, OwnAuctionsHeld, TowerDay;
        public long HallProfit, OwnNet, BulkMoney, SocialProfit;

        /// <summary>Şehir: Saatgram mesajları, film seti, toplu sipariş, mezat salonu, kendi müzayede, saat kulesi.</summary>
        private void City(ShopGame g)
        {
            if (Skip.Contains("city")) return;
            var listing = g.SocialListing;
            if (!Skip.Contains("social") && listing != null && listing.price <= g.State.money * 0.25 && g.State.inventory.Count < g.DisplayCapacity - 1) g.MessageSeller(listing.id);
            foreach (var d in g.State.socialDeals.ToList())
            {
                if (Skip.Contains("social")) break;
                int guard = 0;
                while (d.Talking && guard++ < 12)
                {
                    var w = g.SocialWatch(d);
                    if (d.IsBuy)
                    {
                        if (!d.Asked(SocialAsk.Kadran)) { g.AskSeller(d.id, SocialAsk.Kadran); continue; }
                        if (!d.Asked(SocialAsk.Seri)) { g.AskSeller(d.id, SocialAsk.Seri); continue; }
                        bool bad = w.fake && _hand.NextDouble() < 0.8;
                        long seems = FullSet.Value(w.Model, w.Condition, SocialTrade.PhotoDefects(d), w.box, w.papers);
                        if (bad || d.price > g.State.money * 0.4) { g.DeclineSocial(d.id); break; }
                        if (d.patience > 1) { var p = g.SocialPrices(d); if (!g.CounterSocial(d.id, p[Math.Min(1, p.Count - 1)]).Ok) break; }
                        else if (d.price <= seems * 0.85) { if (!g.AcceptSocial(d.id).Ok) break; SocialBought++; }
                        else g.DeclineSocial(d.id);
                    }
                    else
                    {
                        if (w == null) { g.AcceptSocial(d.id); break; }
                        long cost = w.purchasePrice;
                        if (d.patience > 1) { var p = g.SocialPrices(d); if (!g.CounterSocial(d.id, p[Math.Min(1, p.Count - 1)]).Ok) break; }
                        else if (d.price > cost) g.AcceptSocial(d.id);
                        else g.DeclineSocial(d.id);
                        if (d.Status == SocialDealStatus.Done) { SocialSold++; SocialProfit += d.agreed - cost; }
                    }
                }
            }

            var film = g.FilmOffer;
            if (!Skip.Contains("film") && film != null)
            {
                var c = g.FilmCandidates(film);
                if (c.Count > 0 && g.RentToFilm(c[0].id).Ok) Films++; else g.DeclineFilm();
            }

            var offer = g.BulkOffer;
            if (!Skip.Contains("bulk") && offer != null) { Bulks++; if (g.AcceptBulk().Ok) BulkAccepted++; }
            var bulk = g.ActiveBulk;
            if (bulk != null)
            {
                if (g.BulkMissing(bulk) > 0) g.OrderForBulk();
                if (g.BulkReady(bulk) >= bulk.count && g.DeliverBulk().Ok) BulkMoney += bulk.Total;
            }

            if (g.HallOpen)
            {
                for (int i = 0; i < g.HallLots.Count && !Skip.Contains("hall"); i++)
                {
                    var lot = g.HallLots[i];
                    if (lot.Done || g.State.inventory.Count >= g.DisplayCapacity - 1 || lot.MarketValue * 0.9 > g.State.money * 0.35) continue;
                    if (!g.StartHallAuction(i).Ok) continue;
                    long limit = (long)(lot.MarketValue * 0.9);
                    int guard = 0;
                    while (guard++ < 200)
                    {
                        var a = g.Auction;
                        if (!a.PlayerLeads) { if (a.NextBid > limit || !g.AuctionBid().Ok) break; }
                        else if (!g.AuctionRivalTurn()) break;
                    }
                    long paid = g.Auction.Price;
                    g.AuctionClose(); if (g.Auction.PlayerWon) { HallWon++; HallProfit += lot.MarketValue - paid; }
                    g.AuctionDismiss();
                }
                if (!Skip.Contains("own") && g.CanHoldAuction().Ok)
                {
                    var pick = g.OwnAuctionStock().Where(w => !w.fake).Take(5).Select(w => w.id).ToList();
                    if (g.StartOwnAuction(pick).Ok)
                    {
                        OwnAuctionsHeld++;
                        while (!g.OwnAuction.Finished)
                        {
                            var lot = g.OwnAuction.Current;
                            while (lot.Silence < 2) g.OwnAuctionBeat();
                            if (!lot.StoryTold) { g.OwnAuctionStory(); while (lot.Silence < 2) g.OwnAuctionBeat(); }
                            if (lot.Price * 0.85 > lot.Watch.purchasePrice) g.OwnAuctionHammer(); else g.OwnAuctionPass();
                            g.OwnAuctionNext();
                        }
                        OwnNet += g.OwnAuction.Profit;
                        g.OwnAuctionDismiss();
                    }
                }
            }

            // Saat kulesi: her bölümün en pahalısı (oyuncu da gösterişli yapar)
            var t = g.Tower;
            if (g.MayorVisitToday && t.Stage != TowerStage.Opening) g.AcceptTower();
            if (t.Stage == TowerStage.Design)
            {
                for (int p = 0; p < ClockTower.PartCount; p++)
                {
                    int best = 0;
                    for (int o = 0; o < ClockTower.Options[p].Length; o++) if (ClockTower.Options[p][o].Cost > ClockTower.Options[p][best].Cost) best = o;
                    g.SetTowerPart((TowerPart)p, best);
                }
                if (g.TowerCost * 3 <= g.State.money) g.ApproveTower();
            }
            for (int i = 0; i < ClockTower.CastCount; i++) if (t.cast[i] == 0 && g.CanCast(i).Ok) g.FinishCast(i, 1 + _hand.Next(3));
            if (t.Stage == TowerStage.Casting && g.CastingReady) g.FinishTowerMovement();
            if (t.Stage == TowerStage.Opening && g.OpenTower().Ok) TowerDay = g.State.day;
        }

        public void Morning(ShopGame g)
        {
            Extras(g);
            City(g);
            Workshop(g);
            // 0) Koleksiyoner: siparişi kabul et, elinde uyan saat varsa hemen teslim et
            if (g.OfferedOrder != null)
            {
                OrdersOffered++;
                g.AcceptOrder();
            }
            if (g.FailedToday != null) OrdersFailed++;
            DeliverOrder(g);

            // 1) Sıradaki semti aç ve oraya geç
            foreach (var d in Districts.All)
            {
                if (g.Owns(d.Id)) continue;
                long reserve = (long)(d.OpenCost * 0.3) + d.DailyRent * 3;
                if (g.State.reputation >= d.RequiredReputation && g.State.money >= d.OpenCost + reserve
                    && g.Phase == DayPhase.Morning)
                {
                    if (g.RentShop(d.Id).Ok && g.SwitchActiveShop(g.IndexOfShop(d.Id)).Ok)
                    {
                        // Yeni dükkânın vitrini boş: eski dükkândan en değerli saatlerin bir kısmını kuryeyle getir.
                        for (int i = 0; i < g.State.shops.Count; i++)
                        {
                            if (i == g.State.activeShop) continue;
                            foreach (var w in g.StockOf(g.State.shops[i]).OrderByDescending(x => x.MarketValue).Take(3).ToList())
                                if (g.State.inventory.Count < g.DisplayCapacity / 2 && g.BringFromShop(i, w.id).Ok) Couriers++;
                        }
                    }
                }
                break; // sadece sıradaki semti dene
            }
            Staff(g);

            // 2) Geliştirmeler (paranın küçük bir kısmıyla)
            var order = new List<UpgradeType>();
            if (g.SecurityLimitsCustomers) order.Add(UpgradeType.Guvenlik);
            order.Add(UpgradeType.Vitrin);
            order.Add(UpgradeType.Reklam);
            foreach (var t in order)
            {
                if (g.IsMaxed(t)) continue;
                double share = t == UpgradeType.Guvenlik ? 0.6 : 0.35;
                if (g.UpgradeCost(t) <= g.State.money * share) g.BuyUpgrade(t);
            }

            // 2b) Eşya mağazası (semtin mobilyacısı): ucuzdan pahalıya, paranın küçük bir kısmıyla
            foreach (var f in g.FurnitureForSale)
            {
                if (g.ActiveShop.HasFurniture(f.Id)) continue;
                if (g.FurnitureCost(f) <= g.State.money * 0.2) g.BuyFurniture(f.Id);
            }

            // 3) Toptancıdan semte uygun saat al (bir boş yer bırak)
            for (int i = 0; i < g.State.supplierOffers.Count; i++)
            {
                var o = g.State.supplierOffers[i];
                if (o.sold) continue;
                if (g.State.inventory.Count >= g.DisplayCapacity - 1) break;
                if (g.ActiveDistrict.TierPercent((int)o.Model.Tier) < 15) continue;
                if (o.price <= g.State.money * 0.3) g.BuySupplierOffer(i);
            }

            // 4) Bakım: önce prestij yettikçe atölye aletleri, sonra değeri masraftan çok artıracak bakımlar
            foreach (var t in Repairs.Tools)
                if (!g.HasTool(t.Id) && t.Cost <= g.State.money * 0.25) g.BuyTool(t.Id);
            foreach (var w in g.State.inventory.ToList())
            {
                if (w.defects == 0 || w.KnownFake) continue;
                int mask = g.RepairableMask(w);
                if (mask == 0) continue;
                long cost = g.RepairableCost(w);
                long gain = Catalog.MarketValue(w.Model, w.Condition, w.defects & ~mask) - w.MarketValue;
                // Bozuk saat mezata konamaz, alıcı da almaz: değmese de tamir ettir
                if ((gain > cost || w.IsBroken) && cost <= g.State.money * 0.3) g.RepairAll(w.id);
            }

            // 4b) Sahte çıkan saati mezatta elden çıkar (bozuk saat mezata konamaz)
            var junk = g.State.inventory.Where(w => w.KnownFake && !w.IsBroken).FirstOrDefault();
            // Vitrin tıkandıysa bu semtte alıcısı olmayan en ucuz saati de mezatta sat
            if (junk == null && g.State.inventory.Count >= g.DisplayCapacity)
                junk = g.State.inventory.Where(w => !w.IsBroken).OrderBy(w => (int)w.Model.Tier).ThenBy(w => w.MarketValue).FirstOrDefault();
            if (junk != null) g.SellAtAuction(junk.id, out _);

            // 5) Sosyal medya: en değerli saati paylaş
            if (g.State.inventory.Count > 0)
                g.PostWatch(g.State.inventory.OrderByDescending(w => w.MarketValue).First().id);

            // 5b) Servis rafı ve dedenin saati
            ServiceShelf(g);
            HeirloomQuest(g);

            // 6) Canlı mezat: değerinin %70'ine kadar teklif ver (dedenin saatine 1,6 katına kadar)
            for (int i = 0; i < g.State.auctionLots.Count; i++)
            {
                var lot = g.State.auctionLots[i];
                if (lot.heirloom && !lot.Done && !Skip.Contains("dede"))
                {
                    long limit = Math.Min((long)(lot.MarketValue * 1.6), (long)(g.State.money * 0.8));
                    if (!g.StartAuction(i).Ok) continue;
                    HeirloomBids++;
                    int hg = 0;
                    while (hg++ < 200)
                    {
                        var a = g.Auction;
                        if (!a.PlayerLeads)
                        {
                            if (a.NextBid > limit || !g.AuctionBid().Ok) break;
                        }
                        else if (!g.AuctionRivalTurn()) break;
                    }
                    g.AuctionClose();
                    g.AuctionDismiss();
                    continue;
                }
                if (lot.Done || g.State.inventory.Count >= g.DisplayCapacity - 1) continue;
                if (lot.MarketValue * 0.7 > g.State.money * 0.4) continue;
                if (!g.StartAuction(i).Ok) continue;
                int guard = 0;
                while (guard++ < 100)
                {
                    var a = g.Auction;
                    if (!a.PlayerLeads)
                    {
                        if (a.NextBid > lot.MarketValue * 0.7 || !g.AuctionBid().Ok) break;
                    }
                    else if (!g.AuctionRivalTurn()) break;
                }
                g.AuctionClose();
                g.AuctionDismiss();
            }

            CoverTonight(g);
        }

        /// <summary>Bu akşamki kira ve maaşa kasa yetmeyecekse (iflas olmasın) krediyle tamamla.</summary>
        private static void CoverTonight(ShopGame g)
        {
            // Kredi borcu: para yetince kapat (vadesi yaklaştıysa elden geldiğince öde), tahsilata kalmasın.
            if (g.State.bankDebt > 0)
            {
                long spare = g.State.money - g.DueTonight - 2_000;
                if (spare >= g.State.bankDebt) g.Repay(g.State.bankDebt);
                else if (g.LoanDaysLeft <= 3 && spare > 0) g.Repay(spare);
            }
            long need = g.DueTonight + 2_000 - g.State.money - g.State.bankSavings;
            if (need > 0 && g.LoanAvailable > 0) g.Borrow(Math.Min(need, g.LoanAvailable));
        }

        public int Knocks, KnockRobbed;
        public long KnockProfit;

        /// <summary>Gece kapı çalınca: saate bakar, bariz sahteyi ve ikinci gölgeyi görürse açmaz; aldığı saatin değeri borsaya yazılır.</summary>
        public void Night(ShopGame g)
        {
            if (!g.KnockPending || Skip.Contains("gece")) return;
            var k = g.TonightKnock;
            Knocks++;
            g.AskKnock(2);
            if (Fakes.DialText(k.watch) != Crafting.UpperTr(k.watch.Model.Brand) || (k.Signs & KnockSign.Second) != 0) { g.IgnoreKnock(); return; }
            g.OpenKnock();
            if (k.End == KnockEnd.Robbed) { KnockRobbed++; KnockProfit -= k.lost - k.insurance; }
            if (k.Stage != KnockStage.Offer) return;
            if (k.voice % 2 == 0) g.HaggleKnock();
            if (k.Stage != KnockStage.Offer) return;
            if (k.price > g.State.money * 0.6 || g.State.inventory.Count >= g.DisplayCapacity) { g.DeclineKnock(); return; }
            g.BuyKnock();
            KnockProfit += k.watch.TrueValue - k.price;
        }

        private readonly Random _eye = new Random(12345);

        /// <summary>Bot pahalı saatleri inceler; izleri çoğu zaman (her biri %75) fark eder.</summary>
        private bool SpotsFake(ShopGame g, Negotiation n)
        {
            var w = n.Customer.Watch;
            if (!Fakes.CanBeFaked(w.Model)) return false;
            bool spotted = false;
            foreach (FakeCheck c in new[] { FakeCheck.Dial, FakeCheck.Movement, FakeCheck.Serial })
            {
                g.InspectCurrent(c);
                bool tell = c == FakeCheck.Dial ? Fakes.DialText(w) != Fakes.DialText(new WatchItem { modelId = w.modelId })
                    : c == FakeCheck.Movement ? Fakes.Sweeps(w) != Fakes.IsAutomatic(w.Model)
                    : !Fakes.SerialRegistered(w);
                if (tell && _eye.NextDouble() < 0.75) spotted = true;
            }
            return spotted;
        }

        public void AfterDeal(ShopGame g, Negotiation n)
        {
            if (n.State == DealState.Deal && g.CanGiftWrap && g.State.giftBoxes > 0 && g.GiftWrap().Ok) GiftWraps++;
        }

        public int Browsers, Pitches;

        /// <summary>Kararsız müşteri: önce ikna etmeyi dene, sonra bütçesine en yakın saati göster.</summary>
        public void Browse(ShopGame g, Negotiation n)
        {
            var b = n.Browse;
            if (b.Shown.Count == 0) Browsers++;
            if (b.CanPitch) { Pitches++; g.Pitch(); return; }
            var c = n.Customer;
            var next = g.State.inventory
                .Where(w => !b.WasShown(w.id) && !w.IsBroken && !w.KnownFake && w.listPrice <= c.Budget * 1.3)
                .OrderBy(w => Math.Abs((int)w.Model.Tier - (int)c.Tier))
                .ThenBy(w => Math.Abs(w.listPrice - c.Budget))
                .FirstOrDefault();
            if (next == null) { g.Reject(); return; }
            g.ShowWatch(next.id);
        }

        public int ServiceDelivered, ServicePostponed, ServiceReturned, ServiceOffers;

        /// <summary>Servis müşterisi saatini almaya geldi: hazır değilse ustaya yaptır, olmazsa ertele ya da geri ver.</summary>
        private void ServicePickup(ShopGame g, Negotiation n)
        {
            var v = n.Service;
            if (!v.Delivered)
            {
                if (!v.Job.Ready) g.RepairAll(v.Job.watch.id);
                if (g.CanDeliverService) { if (g.DeliverService().Ok) ServiceDelivered++; return; }
                if (g.CanPostponeService) { if (g.PostponeService().Ok) ServicePostponed++; return; }
                if (g.ReturnServiceUnfinished().Ok) ServiceReturned++;
                return;
            }
            if (g.CanOfferNewWatch && _hand.NextDouble() < 0.7) { ServiceOffers++; g.OfferNewWatch(); return; }
            g.SeeOffService();
        }

        /// <summary>Servis rafındaki saatlerin bakımını sabahtan ustaya yaptır (kendi aletin olan işler).</summary>
        private static void ServiceShelf(ShopGame g)
        {
            foreach (var j in g.ServiceShelf)
                if (!j.Ready && g.RepairableMask(j.watch) != 0 && g.RepairableCost(j.watch) <= g.State.money * 0.2) g.RepairAll(j.watch.id);
        }

        public int HeirloomAsked, HeirloomBids;

        /// <summary>Dedenin saati: fırsat çıktıkça sor, mezatta değerinin 1,6 katına kadar artır, kaçarsa geri al, onar.</summary>
        public int Dismantled, CraftOrders;
        public long CraftSpent;

        /// <summary>Atölye ve fabrika: kur, eski saatleri sök, iş ver, yapılanları dağıt, geliştir.</summary>
        private void Workshop(ShopGame g)
        {
            if (Skip.Contains("craft")) return;
            foreach (CraftSite site in Enum.GetValues(typeof(CraftSite)))
            {
                if (!g.SiteOpen(site))
                {
                    if (g.SiteUnlocked(site) && g.State.money > g.SiteOpenCost(site) * 4) g.OpenSite(site);
                    continue;
                }
                if (g.Site(site).output.Count > 0) g.DistributeCrafted(site);
                var defs = Crafting.UpgradesOf(site);
                for (int u = 0; u < defs.Length; u++)
                {
                    long cost = g.CraftUpgradeCost(site, u);
                    if (cost > 0 && g.State.money > cost * 6) { g.BuyCraftUpgrade(site, u); break; }
                }
            }
            if (!g.AnySiteOpen) return;

            // Hasarlı ucuz saatleri sök (günde en fazla bir)
            var junk = g.State.inventory.Where(w => w.Condition <= WatchCondition.Yipranmis && g.CanDismantle(w).Ok)
                .OrderBy(w => w.MarketValue).FirstOrDefault();
            if (junk != null && g.Dismantle(junk.id).Ok) Dismantled++;

            // Tasarım: elindeki parçalardan, eksikleri en pahalı orta sınıf bağışçıdan
            foreach (CraftSite site in Enum.GetValues(typeof(CraftSite)))
            {
                if (!g.SiteOpen(site) || g.Site(site).Queued > g.SiteCapacity(site)) continue;
                // Atölye mor (Premium) saat yapamaz: orta sınıfa kadar; fabrika premium parçaları da kullanır.
                var top = site == CraftSite.Fabrika ? WatchTier.Premium : WatchTier.OrtaSegment;
                var best = WatchParts.Donors.Select(Catalog.Get).Where(m => g.CanBuyPart(m) && m.Tier <= top)
                    .OrderByDescending(m => m.BasePrice).Take(3).ToList();
                if (best.Count == 0) continue;
                var parts = new string[Crafting.PartCount];
                for (int i = 0; i < parts.Length; i++)
                {
                    var stock = g.State.parts.Where(p => p.kind == i && Crafting.CanDonate(Catalog.Get(p.modelId)) && Catalog.Get(p.modelId).Tier <= top)
                        .OrderByDescending(p => Catalog.Get(p.modelId).BasePrice).FirstOrDefault();
                    parts[i] = stock != null ? stock.modelId : best[(i + g.State.day) % best.Count].Id;
                }
                int count = Math.Min(g.MaxOrderCount(site), g.SiteCapacity(site) * 2);
                var q = g.Quote(site, parts, count);
                if (q.Ok && q.Cash < g.State.money * 0.15 && g.OrderCraft(site, parts, count).Ok)
                {
                    CraftOrders++;
                    CraftSpent += q.Cash;
                }
            }
        }

        private void HeirloomQuest(ShopGame g)
        {
            if (Skip.Contains("dede")) return;
            if (g.CanAskAtFlea && g.AskAtFlea().Ok) HeirloomAsked++;
            if (g.CanAskAtFair && g.AskAtFair().Ok) HeirloomAsked++;
            if (g.HeirloomStage == HeirloomStep.Buyer && g.State.money >= g.HeirloomOffer * 2) g.BuyHeirloomFromBuyer();
            var h = g.HeirloomWatch;
            if (h != null && h.defects != 0 && g.RepairableMask(h) != 0 && g.RepairableCost(h) <= g.State.money * 0.3) g.RepairAll(h.id);
        }

        public void Negotiate(ShopGame g, Negotiation n)
        {
            if (n.IsPickup) { ServicePickup(g, n); return; }
            if (n.IsVisit) { g.AnswerVisitor(g.State.day % 2); return; }
            if (n.Browsing) { Browse(g, n); return; }
            // Saati takıp denemek isteyen: iki şüpheli hareket varsa geri al
            if (n.TryOn)
            {
                if (n.Tells.Count >= 2) { if (g.TakeBackWatch().Ok && n.State == DealState.Left) ThievesCaught++; }
                else g.LetTryOn();
                return;
            }
            var opts = n.CounterOptions();
            if (n.PlayerBuys && n.Rounds == 0 && n.Checks == 0 && SpotsFake(g, n))
            {
                g.AccuseFake();
                return;
            }
            if (n.PlayerBuys)
            {
                // Bozuk saat mezata konamaz: tamir edemiyorsan alma
                var sw = n.Customer.Watch;
                if (sw != null && sw.IsBroken && !g.CanDoRepair(WatchDefect.Bozuk)) { g.Reject(); return; }
                double value = n.Customer.MarketValue;
                // Haftanın kirası ve bugünün maaşı için para ayır (kredi çekilemiyorsa iflas olmasın).
                long reserve = g.LoanAvailable >= g.RentDueThisWeek + g.TotalWages ? 0 : g.RentDueThisWeek + g.TotalWages;
                Func<long, bool> afford = p => g.CanAfford(n, p).Ok && (n.IsTrade || g.State.money - p >= reserve);
                if (n.Offer <= value * 0.7 && afford(n.Offer)) { g.AcceptOffer(); return; }
                long pick = opts.Where(afford)
                    .OrderBy(p => Math.Abs(p - value * 0.62)).FirstOrDefault();
                if (pick > 0 && n.Patience > 1) g.Counter(pick);
                else if (n.Offer <= value * 0.85 && afford(n.Offer)) g.AcceptOffer();
                else g.Reject();
            }
            else
            {
                long cost = n.Customer.Watch.purchasePrice;
                if (n.Customer.Celebrity != null && n.Offer >= n.Customer.MarketValue && n.Offer <= n.Customer.MarketValue * Regulars.CelebrityFairRatio)
                { g.AcceptOffer(); return; }
                if (n.Offer >= n.ListPrice) { g.AcceptOffer(); return; }
                if (opts.Count > 0 && n.Patience > 1) g.Counter(opts[opts.Count / 2]);
                else if (n.Offer >= cost * 0.9) g.AcceptOffer();
                else g.Reject();
            }
        }
    }

    public static class Simulation
    {
        public static void PlayDay(ShopGame g, Bot bot)
        {
            bot.Morning(g);
            g.StartDay();
            int guard = 0;
            while (g.Phase == DayPhase.Open && guard++ < 1000)
            {
                var n = g.Current;
                if (n == null) { g.CloseDay(); break; }
                bot.Phone(g);
                if (n.IsOpen) { bot.Negotiate(g, n); if (!n.IsOpen) bot.AfterDeal(g, n); }
                else { bot.DeliverOrder(g); g.NextCustomer(); }
            }
            bot.Night(g);
            g.AdvanceToNextDay();
        }

        public static void Run(bool verbose)
        {
            const int days = 250;
            const int seeds = 40;
            var openDays = new Dictionary<string, List<int>>();
            var profitSum = new Dictionary<string, double>();
            var profitDays = new Dictionary<string, int>();
            foreach (var d in Districts.All)
            {
                openDays[d.Id] = new List<int>();
                profitSum[d.Id] = 0;
                profitDays[d.Id] = 0;
            }
            var moneyAt = new SortedDictionary<int, List<long>>();
            int[] checkpoints = { 10, 30, 60, 100, 150, 200, 250 };
            foreach (int c in checkpoints) moneyAt[c] = new List<long>();
            var repAt = new SortedDictionary<int, List<int>>();
            foreach (int c in checkpoints) repAt[c] = new List<int>();
            long totalSold = 0, totalBought = 0, totalCustomers = 0, totalWalkouts = 0, totalMissed = 0, negativeDays = 0;
            long ordersOffered = 0, ordersDelivered = 0, ordersFailed = 0;
            long robberies = 0, stolenValue = 0, caught = 0, pickpocketed = 0, photos = 0, cups = 0, trophies = 0, gems = 0;
            long hires = 0, buyOuts = 0, calls = 0, evicted = 0, hikes = 0, dirtyDays = 0, wagesSum = 0, rentSum = 0, branchSum = 0, branchSold = 0, couriers = 0;
            long trades = 0;
            long crafted = 0, craftSold = 0, craftFame = 0, craftSites = 0, dismantled = 0, craftSpent = 0, craftOrders = 0;
            long svcTaken = 0, svcDone = 0, svcIncome = 0, svcPostponed = 0, svcReturned = 0, svcUpsells = 0, svcOffers = 0;
            long heirloomDone = 0, heirloomRepair = 0, heirloomBuyer = 0;
            var heirloomDays = new List<int>();
            var towerDays = new List<int>();
            long socSold = 0, socBought = 0, socProfit = 0, films = 0, filmHits = 0, bulks = 0, bulkOk = 0, bulkMoney = 0, hallWon = 0, hallProfit = 0, ownHeld = 0, ownNet = 0;
            long knocks = 0, knockRobbed = 0, knockProfit = 0, oddVisits = 0;
            double fxMin = 9, fxMax = 0;
            long storyDeals = 0, pitchesWon = 0, browsers = 0;
            long wraps = 0, turnIns = 0, raids = 0, fairBuys = 0, fleaBuys = 0, regulars = 0, badges = 0, rareTools = 0, other = 0;
            long spareBoxes = 0, carsBought = 0, dealerOrders = 0, collected = 0, fullSetsSold = 0, museumSets = 0, museumIncome = 0, unlocked = 0;

            for (int seed = 1; seed <= seeds; seed++)
            {
                var g = ShopGame.NewGame(seed * 7919);
                var bot = new Bot();
                var seen = new HashSet<string>();
                for (int day = 1; day <= days; day++)
                {
                    long worthBefore = g.State.money + g.AllStockMarketValue;
                    PlayDay(g, bot);
                    if (day == days)
                    {
                        ordersOffered += bot.OrdersOffered;
                        ordersDelivered += bot.OrdersDelivered;
                        ordersFailed += bot.OrdersFailed;
                        var st = g.State.stats;
                        robberies += st.robberies; caught += st.thievesCaught; photos += st.celebrityPhotos;
                        pickpocketed += g.State.stolen.Count(x => x.pickpocket);
                        stolenValue += g.State.stolen.Sum(x => x.watch.MarketValue);
                        cups += g.Cups; trophies += g.State.trophies.Count; gems += st.gemsFound; wraps += st.giftWraps;
                        turnIns += st.policeTurnIns; fairBuys += bot.FairBuys; fleaBuys += bot.FleaBuys; regulars += st.regularsServed; trades += st.trades;
                        storyDeals += st.storyDeals; pitchesWon += st.pitchesWon; browsers += bot.Browsers;
                        badges += g.State.achievements.Count; rareTools += g.State.rareTools.Count;
                        spareBoxes += bot.SpareBoxes; carsBought += bot.CarsBought; dealerOrders += st.dealerOrders; collected += st.collected; fullSetsSold += st.fullSetsSold;
                        museumSets += g.State.collectionSets.Count; unlocked += g.State.soldModels.Count;
                        crafted += g.State.craftSites.Sum(x => x.made); craftSold += g.State.craftSold; craftFame += g.State.craftFame;
                        craftSites += g.State.craftSites.Count(x => x.open); dismantled += bot.Dismantled; craftSpent += bot.CraftSpent; craftOrders += bot.CraftOrders;
                        svcTaken += st.servicesTaken; svcDone += st.servicesDone; svcIncome += st.serviceIncome; svcUpsells += st.serviceUpsells;
                        svcPostponed += bot.ServicePostponed; svcReturned += bot.ServiceReturned; svcOffers += bot.ServiceOffers;
                        socSold += bot.SocialSold; socBought += bot.SocialBought; socProfit += bot.SocialProfit; films += bot.Films; filmHits += st.filmHits;
                        knocks += bot.Knocks; knockRobbed += bot.KnockRobbed; knockProfit += bot.KnockProfit; oddVisits += st.oddVisits;
                        bulks += bot.Bulks; bulkOk += st.bulkDelivered; bulkMoney += bot.BulkMoney; hallWon += bot.HallWon; hallProfit += bot.HallProfit;
                        ownHeld += bot.OwnAuctionsHeld; ownNet += bot.OwnNet;
                        if (bot.TowerDay > 0) towerDays.Add(bot.TowerDay);
                        if (g.HeirloomDone) { heirloomDone++; heirloomDays.Add(g.State.heirloomDay); }
                        else if (g.HeirloomStage == HeirloomStep.Repair) heirloomRepair++;
                        else if (g.HeirloomStage == HeirloomStep.Buyer) heirloomBuyer++;
                    }
                    foreach (Currency fc in Enum.GetValues(typeof(Currency)))
                    {
                        fxMin = Math.Min(fxMin, g.FxRate(fc));
                        fxMax = Math.Max(fxMax, g.FxRate(fc));
                    }
                    museumIncome += g.State.lastReport.collection;
                    if (g.State.lastReport.other < 0) other += g.State.lastReport.other;
                    evicted += g.TodayNews.Count(x => x.title.Contains("ÇIKARILDIN") && x.day == g.State.day);
                    hikes += g.TodayNews.Count(x => x.title.Contains("ZAM İSTİYOR") && x.day == g.State.day);
                    if (g.ActiveShop.dirt >= Property.DirtyLevel) dirtyDays++;
                    wagesSum += g.State.lastReport.wages; rentSum += g.State.lastReport.rent; branchSum += g.State.lastReport.branchIncome;
                    foreach (var shop in g.State.shops) if (shop.branchDay == g.State.day - 1) branchSold += shop.branchSold;
                    if (day == days) { hires += bot.Hires; buyOuts += bot.BuyOuts; calls += bot.CallsAnswered; couriers += bot.Couriers; }
                    raids += g.TodayNews.Count(x => x.title.Contains("BASKIN") && x.day == g.State.day);
                    var r = g.State.lastReport;
                    long worthAfter = g.State.money + g.AllStockMarketValue;
                    string active = g.ActiveDistrict.Id;
                    profitSum[active] += worthAfter - worthBefore + r.invested;
                    profitDays[active]++;

                    totalSold += r.sold;
                    totalBought += r.bought;
                    totalCustomers += r.customers;
                    totalWalkouts += r.walkouts;
                    totalMissed += r.missedBuyers;
                    if (r.moneyEnd < 0) negativeDays++;

                    foreach (var shop in g.State.shops)
                        if (seen.Add(shop.districtId)) openDays[shop.districtId].Add(day);
                    if (moneyAt.ContainsKey(day)) moneyAt[day].Add(g.State.money);
                    if (repAt.ContainsKey(day)) repAt[day].Add(g.State.reputation);

                    if (verbose && seed == 1 && (day <= 15 || day % 10 == 0))
                        Console.WriteLine($"  [seed1] Gün {day,3}: kasa {Money.Format(g.State.money),16}  itibar {g.State.reputation,4}  " +
                                          $"semt {g.ActiveDistrict.Name,-15} satış {r.sold} alış {r.bought} müşteri {r.customers} vitrin {g.State.inventory.Count}/{g.DisplayCapacity} " +
                                          $"şubeler {Money.Format(r.branchIncome)}");
                }
            }

            Console.WriteLine($"Simülasyon: {seeds} oyun x {days} gün (bot oyuncu)");
            foreach (var d in Districts.All)
            {
                var list = openDays[d.Id];
                string when = list.Count == 0 ? "hiç" : $"medyan gün {Median(list),3} ({list.Count}/{seeds} oyunda)";
                string profit = profitDays[d.Id] == 0 ? "-" : Money.Format((long)(profitSum[d.Id] / profitDays[d.Id]));
                Console.WriteLine($"  {d.Name,-15} açılış: {when}   burada çalışırken ort. günlük kâr: {profit}");
            }
            foreach (var kv in moneyAt)
                Console.WriteLine($"  Gün {kv.Key,3} medyan kasa: {Money.Format(Median(kv.Value)),16}   medyan itibar: {Median(repAt[kv.Key])}");
            double perDay = (double)seeds * days;
            Console.WriteLine($"  Günlük ort.: müşteri {totalCustomers / perDay:0.0}, satış {totalSold / perDay:0.0}, alış {totalBought / perDay:0.0}, " +
                              $"kaçan {totalMissed / perDay:0.0}, sabrı biten {totalWalkouts / perDay:0.0}");
            Console.WriteLine($"  Kasa eksiye düşen gün sayısı: {negativeDays}");
            Console.WriteLine($"  Koleksiyoner siparişleri (oyun başına): {ordersOffered / (double)seeds:0.0} geldi, " +
                              $"{ordersDelivered / (double)seeds:0.0} teslim, {ordersFailed / (double)seeds:0.0} kaçtı");
            double s = seeds;
            Console.WriteLine($"  Hırsızlık (oyun başına): gece soygunu {robberies / s:0.0}, yankesici kaçtı {pickpocketed / s:0.0}, yakalandı {caught / s:0.0}, " +
                              $"çalınan değer {Money.Format((long)(stolenValue / s))}, polis baskını {raids / s:0.0}, polise teslim {turnIns / s:0.0}");
            Console.WriteLine($"  Yeni sistemler (oyun başına): ünlü foto {photos / s:0.0}, kupa {cups / s:0.0}/{trophies / s:0.0} derece, nadir alet {rareTools / s:0.0}, " +
                              $"fuar alımı {fairBuys / s:0.0}, bit pazarı {fleaBuys / s:0.0} (hazine {gems / s:0.0}), hediye paketi {wraps / s:0.0}, " +
                              $"tanıdık müşteri {regulars / s:0.0}, takas {trades / s:0.0}, rozet {badges / s:0.0}/{Achievements.All.Count}");
            Console.WriteLine($"  Sarı Site (oyun başına): eleman alımı {hires / s:0.0}, ev sahibinden satın alma {buyOuts / s:0.0}, zam isteği {hikes / s:0.0}, " +
                              $"tahliye {evicted / s:0.0}, cevaplanan arama {calls / s:0.0}, kirli gün {dirtyDays / s:0.0}, " +
                              $"maaş {Money.Format((long)(wagesSum / s))}, kira {Money.Format((long)(rentSum / s))}");
            Console.WriteLine($"  Şubeler (oyun başına): tezgâhtarların sattığı saat {branchSold / s:0.0}, şubelerden net nakit {Money.Format((long)(branchSum / s))}, " +
                              $"kuryeyle getirilen saat {couriers / s:0.0}");
            Console.WriteLine($"  Diğer gider (prim, ücret, ceza) oyun başına: {Money.Format((long)(other / s))}");
            Console.WriteLine($"  Kutu/bayi/koleksiyon (oyun başına): kayıp kutu {spareBoxes / s:0.0}, tam takım satış {fullSetsSold / s:0.0}, " +
                              $"bayide açık model {unlocked / s:0.0}, bayi siparişi {dealerOrders / s:0.0}, koleksiyona konan {collected / s:0.0}, " +
                              $"tamamlanan set {museumSets / s:0.0}, bilet geliri {Money.Format((long)(museumIncome / s))}, alınan araba {carsBought / s:0.0}");
            Console.WriteLine($"  Müşteriler (oyun başına): hikâyeli anlaşma {storyDeals / s:0.0}, kararsız müşteri {browsers / s:0.0}, ikna edilen {pitchesWon / s:0.0}");
            Console.WriteLine($"  Servis (oyun başına): alınan iş {svcTaken / s:0.0}, teslim {svcDone / s:0.0}, ertelenen {svcPostponed / s:0.0}, " +
                              $"geri verilen {svcReturned / s:0.0}, gelir {Money.Format((long)(svcIncome / s))}, yeni saat önerisi {svcOffers / s:0.0}, " +
                              $"ikna olan {svcUpsells / s:0.0}");
            Console.WriteLine($"  Saat yapımı (oyun başına): kurulan yer {craftSites / s:0.00}, iş emri {craftOrders / s:0.0}, yapılan {crafted / s:0.0}, " +
                              $"satılan {craftSold / s:0.0}, ün {craftFame / s:0.0}, sökülen {dismantled / s:0.0}, harcanan {Money.Format(craftSpent / seeds)}");
            Console.WriteLine($"  Sürprizler (oyun başına): gece kapı {knocks / (double)seeds:0.0} kez çaldı, {knockRobbed / (double)seeds:0.0} soygun, kâr {Money.Format(knockProfit / seeds)}; deli müşteri {oddVisits / (double)seeds:0}");
            Console.WriteLine($"  Şehir (oyun başına): Saatgram satış {socSold / s:0.0} (kâr {Money.Format((long)(socProfit / s))}), alış {socBought / s:0.0}, film {films / s:0.0} (tutan {filmHits / s:0.0}), " +
                              $"toplu sipariş {bulks / s:0.0} geldi {bulkOk / s:0.0} teslim ({Money.Format((long)(bulkMoney / s))}), salonda alınan {hallWon / s:0.0} (değer farkı {Money.Format((long)(hallProfit / s))}), " +
                              $"kendi müzayede {ownHeld / s:0.0} (kâr {Money.Format((long)(ownNet / s))}), kule {towerDays.Count}/{seeds} oyunda" +
                              (towerDays.Count > 0 ? $" (medyan gün {Median(towerDays)})" : ""));
            Console.WriteLine($"  Dedenin saati: {heirloomDone}/{seeds} oyunda bitti" +
                              (heirloomDays.Count > 0 ? $" (medyan gün {Median(heirloomDays)})" : "") +
                              $", onarımda kalan {heirloomRepair}, alıcıda kalan {heirloomBuyer}");
            Console.WriteLine($"  Kur aralığı (bütün oyunlar): {fxMin:0.00} - {fxMax:0.00}");
        }

        private static T Median<T>(List<T> values)
        {
            var sorted = values.OrderBy(v => v).ToList();
            return sorted[sorted.Count / 2];
        }
    }
}
