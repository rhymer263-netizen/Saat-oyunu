using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Şube ayarları. Her dükkânın kendi vitrini (saat stoku) vardır. Sen başka dükkândayken şubeyi tezgâhtar
    /// işletir: gelen müşteriye vitrindeki saatleri satar, saat getirenden saat alır, tamire bırakılan saatleri
    /// kabul eder, vitrindeki kusurlu saatleri onarır. Büyük işlerde seni telefonla arar.
    /// </summary>
    public static class Branches
    {
        public const double CustomerShare = 1.0;       // sen orada çalışsan gelecek müşterinin bu kadarı gelir
        public const double RepairJobChance = 0.14;    // müşteri saatini tamire getirmiş
        public const double RepairFeeMin = 0.03, RepairFeeMax = 0.07; // tamir ücreti: sınıfın tipik fiyatına oranla
        public const long MinRepairFee = 60;
        public const double SellerChance = 0.42;       // gelen müşterinin saat satmaya gelme ihtimali
        public const double BuyTarget = 0.72;          // tezgâhtar saati tahmini değerinin en fazla bu kadarına alır
        public const double CashShare = 0.25;          // tek bir saate kasadaki paranın en fazla bu kadarını verir
        public const double RestockBelow = 0.5;        // vitrinin yarısı boşalınca toptancıdan mal çeker
        public const int RestockCount = 3;
        public const int MaxLog = 9;
        public const double SoldFakeRepChance = 0.35;  // fark edilmemiş taklidi sattı: müşteri anlarsa adın çıkar
        public const double AvgWeight = 0.25;          // günlük kâr ortalaması (üstel ortalama)
        public const int AvgTrustDays = 4;             // bu kadar gün çalıştıktan sonra tahmin gerçek ortalamadır
        public const double BusyDayChance = 0.1, QuietDayChance = 0.08;
        public const double NoiseShare = 0.6;          // tezgâhtar kendi vitrinindeki ve getirilen saatleri telefondakinden iyi tartar
        public const double SellLimit = 1.5;           // limitinin bu katından pahalı saati sana sormadan satmaz (arar)

        /// <summary>Tezgâhtarın tek bir saate ödeyebileceği en yüksek fiyat (şubenin tipik saatine oranla).</summary>
        public static double LimitFactor(int stars) => 1.5 + 0.25 * Property.ClampStars(stars);

        /// <summary>Tezgâhtarın bir günde vitrindeki saatlerde giderebildiği kusur sayısı.</summary>
        public static int RepairsPerDay(int stars) => 1 + Property.ClampStars(stars) / 2;

        /// <summary>Bozuk saati (makine tamiri) ancak tecrübeli tezgâhtar yapar.</summary>
        public static bool CanFixBroken(int stars) => Property.ClampStars(stars) >= 3;

        /// <summary>Satışta inebileceği en düşük fiyat: tahmini değerinin bu katı.</summary>
        public static double SellFloor(int stars) => 0.85 + 0.02 * Property.ClampStars(stars);

        /// <summary>Pazarlıkta aradaki farkın ne kadarını kendi tarafına çeker.</summary>
        public static double HaggleShare(int stars) => 0.3 + 0.12 * Property.ClampStars(stars);
    }

    public sealed partial class ShopGame
    {
        // =====================================================================
        //  Dükkânların vitrinleri
        // =====================================================================

        /// <summary>Bu dükkânın vitrinindeki saatler (bugün çalıştığın dükkânınki tezgâhtaki saatlerdir).</summary>
        public List<WatchItem> StockOf(ShopState shop)
        {
            if (shop == ActiveShop) return State.inventory;
            if (shop.stock == null) shop.stock = new List<WatchItem>();
            return shop.stock;
        }

        public int CapacityOf(ShopState shop) => Upgrades.DisplayCapacity(shop.Level(UpgradeType.Vitrin));

        /// <summary>Bütün dükkânlarındaki saatlerin sayısı.</summary>
        public int TotalWatchCount
        {
            get
            {
                int n = 0;
                foreach (var shop in State.shops) n += StockOf(shop).Count;
                return n;
            }
        }

        /// <summary>Bütün dükkânlarındaki saatlerin piyasa değeri.</summary>
        public long AllStockMarketValue
        {
            get
            {
                long sum = 0;
                foreach (var shop in State.shops) sum += StockValueOf(shop);
                return sum;
            }
        }

        public long StockValueOf(ShopState shop)
        {
            long sum = 0;
            foreach (var w in StockOf(shop)) sum += w.MarketValue;
            return sum;
        }

        private ActionResult CanMoveWatches()
        {
            if (_current != null && _current.IsOpen) return ActionResult.Fail("Müşteri varken kurye çağıramazsın.");
            if (State.shops.Count < 2) return ActionResult.Fail("Başka dükkânın yok.");
            return ActionResult.Success();
        }

        /// <summary>Tezgâhtaki bir saati kuryeyle başka dükkânının vitrinine gönder.</summary>
        public ActionResult SendToShop(int watchId, int shopIndex)
        {
            var check = CanMoveWatches();
            if (!check.Ok) return check;
            if (shopIndex < 0 || shopIndex >= State.shops.Count) return ActionResult.Fail("Böyle bir dükkân yok.");
            if (shopIndex == State.activeShop) return ActionResult.Fail("Saat zaten bu dükkânda.");
            var w = State.inventory.Find(x => x.id == watchId);
            if (w == null) return ActionResult.Fail("Bu saat tezgâhta değil.");
            var shop = State.shops[shopIndex];
            var stock = StockOf(shop);
            if (stock.Count >= CapacityOf(shop))
                return ActionResult.Fail(shop.District.Name + " vitrini dolu (" + stock.Count + "/" + CapacityOf(shop) + ").");
            State.inventory.Remove(w);
            stock.Add(w);
            NotifyChanged();
            return ActionResult.Success(w.Model.FullName + " kuryeyle " + shop.District.Name + " vitrinine gitti." +
                                        (TellerOf(shop) == null ? " Orada tezgâhtar yok: saat satılmaz, öylece bekler." : ""));
        }

        /// <summary>Başka dükkânının vitrinindeki bir saati kuryeyle bugün çalıştığın dükkâna getir.</summary>
        public ActionResult BringFromShop(int shopIndex, int watchId)
        {
            var check = CanMoveWatches();
            if (!check.Ok) return check;
            if (shopIndex < 0 || shopIndex >= State.shops.Count) return ActionResult.Fail("Böyle bir dükkân yok.");
            if (shopIndex == State.activeShop) return ActionResult.Fail("Saat zaten bu dükkânda.");
            var shop = State.shops[shopIndex];
            var stock = StockOf(shop);
            var w = stock.Find(x => x.id == watchId);
            if (w == null) return ActionResult.Fail("Bu saat o vitrinde değil.");
            if (State.inventory.Count >= DisplayCapacity)
                return ActionResult.Fail("Tezgâhın dolu (" + State.inventory.Count + "/" + DisplayCapacity + ").");
            stock.Remove(w);
            State.inventory.Add(w);
            NotifyChanged();
            return ActionResult.Success(w.Model.FullName + " " + shop.District.Name + " vitrininden geldi, tezgâhta.");
        }

        // =====================================================================
        //  Dükkân adı
        // =====================================================================

        /// <summary>Dükkâna ad verir (tabelada yazar). Boş ad verilirse eski "SAATÇİ" tabelasına döner.</summary>
        /// <summary>Yeni oyunun ilk sabahı: dükkânın adı henüz sorulmadı.</summary>
        public bool NeedsShopName => !State.namePrompted;

        /// <summary>Ad soruldu (verildi ya da "SAATÇİ" kalsın denildi): bir daha sorulmaz.</summary>
        public void MarkNamePrompted()
        {
            if (State.namePrompted) return;
            State.namePrompted = true;
            NotifyChanged();
        }

        public ActionResult RenameShop(int shopIndex, string name)
        {
            if (shopIndex < 0 || shopIndex >= State.shops.Count) return ActionResult.Fail("Böyle bir dükkân yok.");
            var shop = State.shops[shopIndex];
            string clean = ShopNames.Clean(name);
            if (clean == shop.name) return ActionResult.Fail("Tabelada zaten bu yazıyor.");
            shop.name = clean;
            NotifyChanged();
            return ActionResult.Success(clean == null
                ? shop.District.Name + " dükkânının tabelası yine \"" + ShopNames.Default + "\" oldu."
                : "Tabelacı geldi: " + shop.District.Name + " dükkânının yeni adı \"" + clean + "\".");
        }

        // =====================================================================
        //  Hurda
        // =====================================================================

        /// <summary>Hurdacının saat için verdiği para: gerçek değerinin %10'u (taklitte taklit değeri üstünden).</summary>
        public const double ScrapShare = 0.1;

        public long ScrapValue(WatchItem w) => w == null || w.Model == null ? 0 : Money.RoundNice(w.TrueValue * ScrapShare);

        /// <summary>Tezgâhtaki saati hurdaya yollar: saat gider, hurdacı üç kuruş verir.</summary>
        public ActionResult ScrapWatch(int watchId)
        {
            if (_current != null && _current.IsOpen) return ActionResult.Fail("Müşteri varken hurdacı çağıramazsın.");
            var w = FindWatch(watchId);
            if (w == null) return ActionResult.Fail("Bu saat tezgâhta değil.");
            long pay = ScrapValue(w);
            State.inventory.Remove(w);
            State.money += pay;
            State.today.other += pay;
            NotifyChanged();
            return ActionResult.Success(w.Model.FullName + " hurdaya gitti. Hurdacı " + Money.Format(pay) + " verdi.");
        }

        // =====================================================================
        //  Şube tahmini
        // =====================================================================

        /// <summary>Şubenin sıradan bir müşterisinin aradığı saatin tipik fiyatı (semt + güvenlik).</summary>
        public long BranchTypicalPrice(ShopState shop)
        {
            var d = shop.District;
            int cap = BranchTierCap(shop);
            // Ağırlıklı geometrik ortalama: birkaç çok pahalı model "tipik" fiyatı şişirmesin.
            double sum = 0, weight = 0;
            for (int t = 0; t < d.TierWeights.Length && t <= cap; t++)
            {
                long p = Catalog.TypicalPrice((WatchTier)t);
                if (p <= 0 || d.TierWeights[t] <= 0) continue;
                sum += d.TierWeights[t] * Math.Log(p);
                weight += d.TierWeights[t];
            }
            return weight > 0 ? Money.RoundNice(Math.Exp(sum / weight)) : Catalog.TypicalPrice(WatchTier.Markasiz);
        }

        private int BranchTierCap(ShopState shop) =>
            Math.Min(shop.District.MaxTier, Math.Max(1, Upgrades.SecurityTierCap(shop.Level(UpgradeType.Guvenlik))));

        /// <summary>Tezgâhtarın sana sormadan tek bir saate verebileceği en yüksek para.</summary>
        public long TellerLimit(ShopState shop, Employee t) =>
            t == null ? 0 : Money.RoundNice(BranchTypicalPrice(shop) * Branches.LimitFactor(t.stars));

        /// <summary>Tezgâhtarlı bir şubenin ortalama günlük kârı (maaş hariç): ilk günler tahmin, sonra gerçek ortalama.</summary>
        public long ExpectedBranchProfit(ShopState shop)
        {
            var t = TellerOf(shop);
            if (t == null) return 0;
            long guess = Money.RoundNice(BranchIncomeOf(shop) * Property.BranchProfitFactor * Property.Skill(t.stars)
                                         * Property.DirtCustomers(shop.dirt));
            if (shop.branchDays <= 0) return guess;
            if (shop.branchDays >= Branches.AvgTrustDays) return Math.Max(0, shop.branchAvg);
            double k = (double)shop.branchDays / Branches.AvgTrustDays;
            return Math.Max(0, SignedRound(guess * (1 - k) + shop.branchAvg * k));
        }

        private static long SignedRound(double v) => v < 0 ? -Money.RoundNice(-v) : Money.RoundNice(v);

        // =====================================================================
        //  Telefon: şubeden gelen büyük işler
        // =====================================================================

        /// <summary>Şube vitrinindeki, büyük bir alıcının isteyebileceği en değerli saat.</summary>
        private static WatchItem MostValuableSellable(List<WatchItem> stock)
        {
            WatchItem best = null;
            foreach (var w in stock)
            {
                if (w.Model == null || w.IsBroken || w.KnownFake || w.hotNoticeDay > 0) continue;
                if (best == null || w.MarketValue > best.MarketValue) best = w;
            }
            return best;
        }

        /// <summary>Sabah: tezgâhtarlı şubelerden gün içinde gelecek büyük işler.</summary>
        private void PlanBranchCalls()
        {
            State.calls.RemoveAll(c => c.day < State.day - 3);
            for (int i = 0; i < State.shops.Count; i++)
            {
                if (i == State.activeShop) continue;
                var shop = State.shops[i];
                var t = TellerOf(shop);
                if (t == null) continue;
                var rng = Rng.For(State.seed, State.day, Property.SaltCalls + i * 13);
                if (!rng.Chance(Property.CallChance)) continue;
                var stock = StockOf(shop);
                var sellable = MostValuableSellable(stock);
                bool canBuy = stock.Count < CapacityOf(shop);
                bool sell = sellable != null && (!canBuy || rng.Chance(0.5));
                if (!sell && !canBuy) continue;

                var call = new BranchCall
                {
                    id = State.nextCallId++,
                    day = State.day,
                    shop = shop.districtId,
                    employeeId = t.id,
                    atCustomer = rng.NextInt(1, Math.Max(2, State.customersToday)),
                };
                double noise = Property.Noise(t.stars);
                if (sell)
                {
                    // Vitrindeki en değerli saate alıcı çıktı.
                    var w = sellable;
                    long value = ValueToday(w);
                    call.kind = (int)CallKind.Sell;
                    call.watchId = w.id;
                    call.modelId = w.modelId;
                    call.condition = w.condition;
                    call.defects = w.defects;
                    call.box = w.box;
                    call.papers = w.papers;
                    call.cost = w.purchasePrice;
                    call.fake = w.fake && !w.fakeKnown;
                    call.trueValue = w.fake ? w.TrueValue : Money.RoundNice(w.TrueValue * FxMultiplier(w.Model));
                    call.price = Money.RoundNice(value * rng.NextRange(0.85, 1.5));
                    call.estimate = Money.RoundNice(value * Math.Max(0.3, 1 + (rng.NextDouble() * 2 - 1) * noise * 1.7));
                }
                else
                {
                    // Şubeye pahalı bir saat getiren var: tezgâhtar senin onayın olmadan alamaz.
                    var d = shop.District;
                    int tier = Math.Max(0, d.MaxTier - (rng.Chance(0.3) ? 1 : 0));
                    tier = Math.Min(tier, BranchTierCap(shop));
                    var model = rng.Pick(Catalog.ModelsOfTier((WatchTier)tier));
                    bool fake = Fakes.CanBeFaked(model) && rng.Chance(Property.CallFakeChance);
                    var cond = fake
                        ? (WatchCondition)rng.NextInt((int)WatchCondition.Iyi, (int)WatchCondition.Sifir + 1)
                        : (WatchCondition)rng.WeightedIndex(Catalog.SellerConditionWeights);
                    int defects = fake ? 0 : Repairs.Roll(rng, cond);
                    FullSet.Roll(rng, model, cond, fake, false, out bool box, out bool papers);
                    long value = Money.RoundNice(FullSet.Value(model, cond, defects, box, papers) * FxMultiplier(model));
                    call.kind = (int)CallKind.Buy;
                    call.modelId = model.Id;
                    call.condition = (int)cond;
                    call.defects = defects;
                    call.box = box;
                    call.papers = papers;
                    call.fake = fake;
                    call.trueValue = fake ? Fakes.FakeValue(model) : value;
                    call.price = Money.RoundNice(value * rng.NextRange(0.45, 1.1));
                    call.suspicious = fake ? rng.Chance(Property.SenseFake(t.stars)) : rng.Chance(0.05);
                    call.estimate = Money.RoundNice(value * Math.Max(0.3, 1 + (rng.NextDouble() * 2 - 1) * noise * 1.7));
                }
                State.calls.Add(call);
            }
        }

        /// <summary>Telefonu aç ve kararı ver.</summary>
        public ActionResult AnswerCall(int callId, bool accept)
        {
            var c = State.calls.Find(x => x.id == callId);
            if (c == null || c.Status != CallStatus.Pending) return ActionResult.Fail("Bu arama bitti.");
            if (accept && c.Kind == CallKind.Buy && State.money < c.price)
                return ActionResult.Fail("Kasada " + Money.Format(c.price) + " yok.");
            ResolveCall(c, accept, false);
            NotifyChanged();
            return ActionResult.Success(CallOutcome(c));
        }

        /// <summary>"Sen karar ver" — tezgâhtar kendi bildiğini okur.</summary>
        public ActionResult DelegateCall(int callId)
        {
            var c = State.calls.Find(x => x.id == callId);
            if (c == null || c.Status != CallStatus.Pending) return ActionResult.Fail("Bu arama bitti.");
            ResolveCall(c, EmployeeWouldAccept(c), true);
            NotifyChanged();
            return ActionResult.Success(CallOutcome(c));
        }

        private bool EmployeeWouldAccept(BranchCall c)
        {
            if (c.Kind == CallKind.Buy) return !c.suspicious && c.price < c.estimate * 0.9 && c.price <= TellerCash;
            return c.price > c.estimate;
        }

        private void ResolveCall(BranchCall c, bool accept, bool auto)
        {
            c.result = 0;
            c.repDelta = 0;
            var shop = State.shops.Find(s => s.districtId == c.shop);
            if (accept && shop != null)
            {
                var stock = StockOf(shop);
                if (c.Kind == CallKind.Buy)
                {
                    if (State.money < c.price)
                    {
                        accept = false;
                        c.broke = true;
                    }
                    else
                    {
                        var model = c.Model;
                        var w = new WatchItem
                        {
                            id = State.nextWatchId++,
                            modelId = c.modelId,
                            condition = c.condition,
                            defects = c.defects,
                            purchasePrice = c.price,
                            acquiredDay = State.day,
                            fake = c.fake,
                            fakeKnown = c.fake, // akşam saate bakınca anlaşıldı
                            serial = Fakes.MakeSerial(model, c.id * 7919 + State.seed),
                            box = c.box,
                            papers = c.papers,
                        };
                        w.listPrice = DefaultListPrice(w);
                        stock.Add(w);
                        c.watchId = w.id;
                        c.result = -c.price;
                        if (!c.fake && c.price < c.trueValue * 0.5) c.repDelta = -1; // adamı soydun, çarşıda konuşulur
                    }
                }
                else
                {
                    var w = stock.Find(x => x.id == c.watchId);
                    if (w == null)
                    {
                        accept = false;
                        c.gone = true;
                    }
                    else
                    {
                        stock.Remove(w);
                        c.result = c.price;
                        if (w.fake && !w.fakeKnown) c.repDelta = -2;          // taklit sattın: adın çıkar
                        else if (c.price > c.trueValue * 1.4) c.repDelta = -2; // müşteriyi kazıkladın
                    }
                }
            }
            else accept = false;

            c.status = (int)(auto ? (accept ? CallStatus.AutoAccepted : CallStatus.AutoRejected)
                                  : (accept ? CallStatus.Accepted : CallStatus.Rejected));
            State.money += c.result;
            State.today.branchIncome += c.result;
            if (c.repDelta != 0) AddReputation(c.repDelta);
        }

        public static string CallOutcome(BranchCall c)
        {
            string who = c.Status == CallStatus.AutoAccepted || c.Status == CallStatus.AutoRejected ? "Tezgâhtar: " : "";
            var d = Districts.Get(c.shop);
            string where = d != null ? d.Name : "Şube";
            if (c.gone) return who + "Saat artık " + where + " vitrininde değil, alıcı eli boş gitti.";
            if (c.broke) return who + "Kasada " + Money.Format(c.price) + " yoktu, satıcı saatini alıp gitti.";
            if (c.Status == CallStatus.Rejected || c.Status == CallStatus.AutoRejected)
                return who + "İş olmadı, müşteri gitti.";
            string s;
            if (c.Kind == CallKind.Buy)
            {
                s = "Saat alındı, " + where + " vitrinine kondu. Kasadan " + Money.Format(c.price) + " çıktı.";
                if (c.fake) s += " Eyvah, saat TAKLİT çıktı! Ancak " + Money.Format(c.trueValue) + " eder.";
            }
            else
            {
                long gain = c.price - c.cost;
                s = "Saat satıldı, kasaya " + Money.Format(c.price) + " girdi" +
                    (c.cost > 0 ? " (" + (gain >= 0 ? "kâr " + Money.Format(gain) : "zarar " + Money.Format(-gain)) + ")" : "") + ".";
                if (c.fake) s += " Eyvah, müşteri saatin TAKLİT olduğunu anladı!";
            }
            if (c.repDelta < 0) s += " İtibar " + c.repDelta + ".";
            return who + s;
        }

        // =====================================================================
        //  Şube günü (akşam)
        // =====================================================================

        /// <summary>Akşam: şubeleri tezgâhtarlar işletir, kir birikir. Kasaya giren/çıkan parayı döndürür (kasaya işlenmiştir).</summary>
        private long RunBranches()
        {
            long total = 0;
            int repLoss = 0;
            // Cevapsız aramaları tezgâhtar kendisi karara bağlar.
            foreach (var c in State.calls)
                if (c.day == State.day && c.Status == CallStatus.Pending)
                {
                    ResolveCall(c, EmployeeWouldAccept(c), true);
                    if (c.repDelta < 0)
                        AddNews("ŞUBEDE YANLIŞ KARAR", "Telefonu açmadın, " + Districts.Get(c.shop).Name + " tezgâhtarı kendi karar verdi: " + CallOutcome(c), true, "phone");
                }

            for (int i = 0; i < State.shops.Count; i++)
            {
                var shop = State.shops[i];
                if (i == State.activeShop)
                {
                    shop.dirt = Property.ClampDirt(shop.dirt + Property.DirtPerCustomer * State.customersToday);
                    continue;
                }
                shop.branchDay = State.day;
                shop.branchNote = null;
                shop.branchCustomers = 0;
                shop.branchProfit = 0;
                shop.branchCash = 0;
                shop.branchSold = shop.branchBought = shop.branchRepaired = 0;
                shop.branchLog.Clear();
                var t = TellerOf(shop);
                if (t == null)
                {
                    shop.branchNote = "Kapalı: tezgâhtar yok";
                    continue;
                }
                total += RunBranch(shop, i, t, ref repLoss);
            }

            // Temizlikçiler akşam her yeri pırıl pırıl yapar.
            foreach (var shop in State.shops)
                if (CleanerOf(shop) != null) shop.dirt = 0;

            // Pis dükkân: müşteriler şikâyet eder.
            if (ActiveShop.dirt >= Property.FilthyLevel)
            {
                AddReputation(-1);
                AddNews("MÜŞTERİLER ŞİKÂYETÇİ", ActiveDistrict.Name + " dükkânı çok pis! Müşteriler internette yorum yazdı. İtibar -1.", true, "warning");
            }
            return total;
        }

        /// <summary>Şube müşterisinin saat sınıfı (semt, güvenlik, eşyalar).</summary>
        private int BranchCustomerTier(ShopState shop, Rng rng)
        {
            var d = shop.District;
            int tier = rng.WeightedIndex(d.TierWeights);
            double rich = Furniture.Total(shop, FurnitureEffect.RichCustomers) + Looks.RichBonus(shop);
            if (tier < d.MaxTier && rng.Chance(rich)) tier++;
            return Math.Min(tier, BranchTierCap(shop));
        }

        /// <summary>Bir şubenin günü: tezgâhtar gelenlere satar, saat getirenden alır, tamir eder.</summary>
        /// <summary>
        /// Elemanın mal almak için harcayabileceği para: bu akşamki kira ve maaşlar ayrılır (şube kira parasını harcayıp
        /// dükkânı iflasa sürüklemesin).
        /// </summary>
        private long TellerCash => Math.Max(0, State.money - DueTonight);

        private long RunBranch(ShopState shop, int index, Employee t, ref int repLoss)
        {
            var d = shop.District;
            var stock = StockOf(shop);
            var rng = Rng.For(State.seed, State.day, Property.SaltBranch + index * 17);
            int stars = Property.ClampStars(t.stars);
            double noise = Property.Noise(stars) * Branches.NoiseShare;
            int capacity = CapacityOf(shop);
            long limit = TellerLimit(shop, t);
            long cash = 0, profit = 0;
            var log = shop.branchLog;
            int missed = 0, refusedFake = 0, tooBig = 0;

            // Telefonla bugün yapılan büyük işler de şubenin defterine yazılır (parası zaten kasada).
            foreach (var c in State.calls)
            {
                if (c.day != State.day || c.shop != shop.districtId) continue;
                if (c.Status != CallStatus.Accepted && c.Status != CallStatus.AutoAccepted) continue;
                if (c.Kind == CallKind.Buy)
                {
                    shop.branchBought++;
                    Log(log, "Telefonla aldı: " + c.Model.FullName + " (" + Money.Format(c.price) + ")");
                }
                else
                {
                    shop.branchSold++;
                    profit += c.price - c.cost;
                    Log(log, "Telefonla sattı: " + c.Model.FullName + " (" + Money.Format(c.price) + ")");
                }
            }

            // Sabah: vitrin boşaldıysa toptancıdan birkaç saat çeker.
            if (stock.Count < capacity * Branches.RestockBelow)
            {
                for (int k = 0; k < Branches.RestockCount && stock.Count < capacity; k++)
                {
                    var model = rng.Pick(Catalog.ModelsOfTier((WatchTier)BranchCustomerTier(shop, rng)));
                    long price = Money.RoundNice(model.BasePrice * FxMultiplier(model) * rng.NextRange(0.8, 0.92));
                    if (price > limit || price > TellerCash * Branches.CashShare) continue;
                    var w = new WatchItem
                    {
                        id = State.nextWatchId++,
                        modelId = model.Id,
                        condition = (int)WatchCondition.Sifir,
                        purchasePrice = price,
                        acquiredDay = State.day,
                        box = FullSet.Applies(model),
                    };
                    w.listPrice = DefaultListPrice(w);
                    stock.Add(w);
                    State.money -= price;
                    cash -= price;
                    shop.branchBought++;
                    Log(log, "Toptancıdan aldı: " + model.FullName + " (" + Money.Format(price) + ")");
                }
            }

            // Günün havası: bazen şube çok kalabalık, bazen sokak bomboş.
            double mood = 1.0;
            string moodNote = null;
            double roll = rng.NextDouble();
            if (roll < Branches.BusyDayChance)
            {
                mood = 1.5;
                moodNote = rng.Pick(new[] { "Bugün şube çok kalabalıktı", "Sokakta pazar kuruldu, şubeye çok müşteri uğradı", "Bir turist kafilesi şubeye doldu" });
            }
            else if (roll < Branches.BusyDayChance + Branches.QuietDayChance)
            {
                mood = 0.5;
                moodNote = rng.Pick(new[] { "Sokakta kazı vardı, müşteri az geldi", "Elektrik kesildi, şube yarım gün açık kaldı", "Karşıya yeni bir saatçi açıldı, müşteri azdı" });
            }

            double avg = (d.BaseCustomers + Upgrades.ExtraCustomers(shop.Level(UpgradeType.Reklam))
                          + Furniture.Total(shop, FurnitureEffect.Customers) + ReputationCustomerBonus / 2.0)
                         * Branches.CustomerShare * DayEvents.WeekdayFactor(State.day)
                         * Calendar.WeatherCustomers(TodayWeather) * Property.DirtCustomers(shop.dirt) * mood;
            int customers = Math.Max(1, (int)Math.Round(avg * rng.NextRange(0.75, 1.25)));
            double buyDiscount = Math.Min(0.3, Furniture.Total(shop, FurnitureEffect.BuyDiscount));
            double sellBonus = Furniture.Total(shop, FurnitureEffect.SellPrice);

            for (int k = 0; k < customers; k++)
            {
                int tier = BranchCustomerTier(shop, rng);
                if (rng.Chance(Branches.RepairJobChance))
                {
                    // Saatini tamire bırakan müşteri: ücret peşin.
                    long fee = Math.Max(Branches.MinRepairFee,
                        Money.RoundNice(Catalog.TypicalPrice((WatchTier)tier) * rng.NextRange(Branches.RepairFeeMin, Branches.RepairFeeMax)));
                    State.money += fee;
                    cash += fee;
                    profit += fee;
                    shop.branchRepaired++;
                    Log(log, "Tamire saat bıraktılar: +" + Money.Format(fee));
                    continue;
                }

                double fill = capacity > 0 ? (double)stock.Count / capacity : 1.0;
                double sellerChance = Branches.SellerChance + (fill < 0.25 ? 0.15 : fill >= 1.0 ? -0.15 : 0);
                if (rng.Chance(sellerChance))
                {
                    // Saat satmaya gelen: tezgâhtar değerini tahmin eder, ucuza alabilirse alır.
                    var model = rng.Pick(Catalog.ModelsOfTier((WatchTier)tier));
                    bool fake = Fakes.CanBeFaked(model) && rng.Chance(Fakes.Chance(model.Tier));
                    var condition = fake
                        ? (WatchCondition)rng.NextInt((int)WatchCondition.Iyi, (int)WatchCondition.Sifir + 1)
                        : (WatchCondition)rng.WeightedIndex(Catalog.SellerConditionWeights);
                    int defects = fake ? 0 : Repairs.Roll(rng, condition);
                    FullSet.Roll(rng, model, condition, fake, false, out bool box, out bool papers);
                    long value = Money.RoundNice(FullSet.Value(model, condition, defects, box, papers) * FxMultiplier(model));
                    long floor = Money.RoundNice(value * (fake ? rng.NextRange(0.45, 0.62) : rng.NextRange(0.5, 0.85)) * (1 - buyDiscount));
                    if (!fake) floor = Margins.Floor(floor, value, model); // pahalı saatte tezgâhtar da az kârla alır
                    long estimate = Money.RoundNice(value * Math.Max(0.3, 1 + (rng.NextDouble() * 2 - 1) * noise));
                    long target = Margins.Floor(Money.RoundNice(estimate * Branches.BuyTarget), estimate, model);
                    if (fake && rng.Chance(Property.SenseFake(stars)))
                    {
                        refusedFake++;
                        Log(log, "Taklit " + model.FullName + " getirdiler, fark edip geri çevirdi");
                        continue;
                    }
                    if (floor > target || stock.Count >= capacity) continue;
                    if (Repairs.Has(defects, WatchDefect.Bozuk) && !Branches.CanFixBroken(stars)) continue; // tamir edemeyeceği saati almaz
                    long price = Money.RoundNice(Math.Max(floor, target * rng.NextRange(0.82, 1.0)));
                    if (price > limit)
                    {
                        tooBig++;
                        continue;
                    }
                    if (price > TellerCash * Branches.CashShare) continue;
                    var w = new WatchItem
                    {
                        id = State.nextWatchId++,
                        modelId = model.Id,
                        condition = (int)condition,
                        defects = defects,
                        purchasePrice = price,
                        acquiredDay = State.day,
                        fake = fake,
                        fakeTells = fake ? Fakes.RollTells(rng) : 0,
                        serial = Fakes.MakeSerial(model, rng),
                        box = box,
                        papers = papers,
                    };
                    w.listPrice = DefaultListPrice(w, w.RepairedValue);
                    stock.Add(w);
                    State.money -= price;
                    cash -= price;
                    shop.branchBought++;
                    Log(log, "Aldı: " + model.FullName + " (" + Money.Format(price) + ")" + (defects != 0 ? ", " + Repairs.Names(defects).ToLowerInvariant() : ""));
                }
                else
                {
                    // Saat almaya gelen: vitrinde sınıfına ve cebine uyan saati arar.
                    long budget = Money.RoundNice(Catalog.TypicalPrice((WatchTier)tier) * rng.NextRange(0.7, 1.7) * d.BudgetMultiplier);
                    double willingness = rng.NextRange(1.0, 1.4) + sellBonus + Property.DirtWillingness(shop.dirt);
                    WatchItem best = null;
                    long bestPrice = 0;
                    double bestScore = double.MinValue;
                    foreach (var w in stock)
                    {
                        if (w.Model == null || w.IsBroken || w.KnownFake || w.hotNoticeDay > 0) continue;
                        int diff = (int)w.Model.Tier - tier;
                        if (diff < -1 || diff > 1) continue;
                        long value = ValueToday(w);
                        long ceiling = Math.Min(budget, Money.RoundNice(value * Margins.Willing(willingness, w.Model)));
                        long list = w.listPrice > 0 ? w.listPrice : DefaultListPrice(w);
                        long estimate = Money.RoundNice(value * Math.Max(0.3, 1 + (rng.NextDouble() * 2 - 1) * noise));
                        long sellFloor = Math.Min(list, Math.Max(1, Money.RoundNice(estimate * Branches.SellFloor(stars))));
                        if (ceiling < sellFloor || sellFloor > limit * Branches.SellLimit) continue;
                        long price = ceiling >= list ? list : Money.RoundNice(sellFloor + (ceiling - sellFloor) * Branches.HaggleShare(stars));
                        double score = (diff == 0 ? 1.0 : 0.6) * price * rng.NextRange(0.8, 1.2);
                        if (score > bestScore)
                        {
                            bestScore = score;
                            best = w;
                            bestPrice = price;
                        }
                    }
                    if (best == null)
                    {
                        missed++;
                        continue;
                    }
                    stock.Remove(best);
                    State.money += bestPrice;
                    cash += bestPrice;
                    profit += bestPrice - best.purchasePrice;
                    shop.branchSold++;
                    NoteCustomSold(best);
                    Log(log, "Sattı: " + best.Model.FullName + " (" + Money.Format(bestPrice) + ")");
                    if (best.fake && !best.fakeKnown && rng.Chance(Branches.SoldFakeRepChance) && repLoss < Property.MaxBranchRepLoss)
                    {
                        repLoss++;
                        AddReputation(-1);
                        Log(log, "Satılan " + best.Model.FullName + " taklit çıktı, müşteri olay çıkardı (itibar -1)");
                    }
                }
            }

            // Hata: tecrübesiz tezgâhtar arada çam devirir.
            string mistake = null;
            if (rng.Chance(Property.Mistake(stars)))
            {
                int kind = rng.NextInt(0, 4);
                var victim = MostValuableSellable(stock);
                if ((kind == 1 || kind == 3) && victim == null) kind = 2;
                if (kind == 0)
                {
                    // Taklidi orijinal diye aldı (akşam anlaşıldı).
                    var models = new List<WatchModel>();
                    foreach (var m in Catalog.ModelsOfTier((WatchTier)Math.Max(1, BranchTierCap(shop))))
                        if (Fakes.CanBeFaked(m)) models.Add(m);
                    if (models.Count == 0 || stock.Count >= capacity) kind = 2;
                    else
                    {
                        var model = rng.Pick(models);
                        long price = Money.RoundNice(model.BasePrice * rng.NextRange(0.35, 0.6));
                        if (price > TellerCash * Branches.CashShare) kind = 2;
                        else
                        {
                            var w = new WatchItem
                            {
                                id = State.nextWatchId++,
                                modelId = model.Id,
                                condition = (int)WatchCondition.CokIyi,
                                purchasePrice = price,
                                acquiredDay = State.day,
                                fake = true,
                                fakeKnown = true,
                                fakeTells = Fakes.RollTells(rng),
                                serial = Fakes.MakeSerial(model, rng),
                            };
                            w.listPrice = DefaultListPrice(w);
                            stock.Add(w);
                            State.money -= price;
                            cash -= price;
                            profit -= price - w.MarketValue;
                            shop.branchBought++;
                            mistake = t.name + " taklit bir " + model.FullName + " saatini orijinal diye " + Money.Format(price) + "'ye aldı";
                        }
                    }
                }
                if (kind == 1)
                {
                    // En değerli saati yok pahasına sattı.
                    long price = Money.RoundNice(victim.MarketValue * rng.NextRange(0.45, 0.65));
                    stock.Remove(victim);
                    State.money += price;
                    cash += price;
                    profit += price - victim.purchasePrice;
                    shop.branchSold++;
                    NoteCustomSold(victim);
                    mistake = t.name + " " + victim.Model.FullName + " saatini yok pahasına sattı (" + Money.Format(price) + ")";
                }
                else if (kind == 3)
                {
                    // Vitrini açık unuttu: bir saat kayboldu.
                    stock.Remove(victim);
                    long pay = InsurancePayout(new[] { victim });
                    profit -= victim.purchasePrice - pay;
                    mistake = t.name + " vitrini açık unuttu, " + victim.Model.FullName + " kayboldu" +
                              (pay > 0 ? " (sigorta " + Money.Format(pay) + " ödedi)" : "");
                }
                else if (kind == 2)
                {
                    mistake = t.name + " müşteriye ters cevap verdi, adam kavga edip gitti";
                    if (repLoss < Property.MaxBranchRepLoss)
                    {
                        repLoss++;
                        AddReputation(-1);
                        mistake += ", itibar -1";
                    }
                }
                AddNews("ŞUBEDE YANLIŞ KARAR", d.Name + ": " + mistake + ".", true, "phone");
            }

            // Akşam: vitrindeki kusurlu saatleri onarır (en çok değer kazanacak olandan başlar).
            int jobs = Branches.RepairsPerDay(stars);
            var fix = stock.FindAll(w => w.defects != 0 && !w.KnownFake && w.Model != null);
            fix.Sort((a, b) => (b.RepairedValue - b.MarketValue).CompareTo(a.RepairedValue - a.MarketValue));
            foreach (var w in fix)
            {
                if (jobs <= 0) break;
                var done = new List<string>();
                foreach (var r in Repairs.All)
                {
                    if (jobs <= 0) break;
                    if (!w.HasDefect(r.Defect)) continue;
                    if (r.Defect == WatchDefect.Bozuk && !Branches.CanFixBroken(stars)) continue;
                    long cost = Repairs.Cost(r, w.Model);
                    if (cost > TellerCash * Branches.CashShare) continue;
                    w.defects &= ~(int)r.Defect;
                    State.money -= cost;
                    cash -= cost;
                    profit -= cost;
                    jobs--;
                    done.Add(r.Name.ToLowerInvariant());
                }
                if (done.Count == 0) continue;
                w.listPrice = Math.Max(w.listPrice, DefaultListPrice(w));
                shop.branchRepaired++;
                Log(log, "Onardı: " + w.Model.FullName + " (" + string.Join(", ", done) + ")");
            }

            // Sahte olduğu anlaşılan saatleri vitrinde tutmaz: taklitçiye üç kuruşa verir.
            foreach (var w in stock.FindAll(x => x.KnownFake))
            {
                long price = Money.RoundNice(w.MarketValue * 0.8);
                stock.Remove(w);
                State.money += price;
                cash += price;
                profit += price - w.purchasePrice;
                Log(log, "Taklit " + w.Model.FullName + " saati taklitçiye verdi (" + Money.Format(price) + ")");
            }

            if (missed > 0) Log(log, missed + " müşteri aradığını bulamadı" + (stock.Count < 3 ? ": vitrin boş kalıyor" : ""));
            if (tooBig > 0) Log(log, tooBig + " pahalı saat geldi, limitini (" + Money.Format(limit) + ") aştığı için almadı");

            if (CleanerOf(shop) == null)
                shop.dirt = Property.ClampDirt(shop.dirt + Property.DirtPerBranchCustomer * customers);

            var notes = new List<string>();
            if (moodNote != null) notes.Add(moodNote);
            if (mistake != null) notes.Add(mistake);
            shop.branchNote = notes.Count > 0 ? string.Join(". ", notes) : null;
            shop.branchCustomers = customers;
            shop.branchProfit = profit;
            shop.branchCash = cash;
            shop.branchAvg = shop.branchDays <= 0 ? profit : SignedRound(shop.branchAvg * (1 - Branches.AvgWeight) + profit * Branches.AvgWeight);
            shop.branchDays++;
            return cash;
        }

        private static void Log(List<string> log, string line)
        {
            if (log.Count < Branches.MaxLog) log.Add(line);
            else if (log.Count == Branches.MaxLog) log.Add("…");
        }
    }
}
