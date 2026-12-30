using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Bir oyuncu eyleminin sonucu. Message doluysa arayüz kısa bir bildirim gösterir.</summary>
    public readonly struct ActionResult
    {
        public readonly bool Ok;
        public readonly string Message;

        private ActionResult(bool ok, string message)
        {
            Ok = ok;
            Message = message;
        }

        public static ActionResult Success(string message = null) => new ActionResult(true, message);
        public static ActionResult Fail(string message) => new ActionResult(false, message);
    }

    /// <summary>
    /// Oyunun beyni. Unity'den tamamen bağımsızdır (test edilebilir).
    ///
    /// Gün döngüsü:
    ///   Sabah (Morning)  -> StartDay()      -> Açık (Open)
    ///   Açık: her müşteri için AcceptOffer() / Counter() / Reject(), sonra NextCustomer()
    ///   Son müşteriden sonra NextCustomer() -> CloseDay() -> Akşam (Evening, gün sonu raporu)
    ///   Akşam -> AdvanceToNextDay() -> ertesi günün sabahı
    /// </summary>
    public sealed partial class ShopGame
    {
        public const long StartingMoney = 3_000;
        public const double DefaultMarkup = 1.3;     // yeni alınan saatin etiket fiyatı = piyasa x 1.3
        public const int SupplierOfferCount = 4;
        public const int MinCustomersPerDay = 3;
        public const double BranchIncomePerLevel = 0.15;
        public const double FairPurchaseRatio = 0.7; // piyasa değerinin %70'i ve üstü "adil" alış sayılır
        public const double CustomerSpread = 0.25;   // günlük müşteri sayısı ortalamanın ±%25'i kadar oynar
        public const double FurnitureBranchLevels = 0.5; // şube gelirinde her eşya yarım geliştirme sayılır

        // Deterministik rastgelelik için "amaç" anahtarları
        private const int SaltDayPlan = 1;
        private const int SaltSupplier = 2;
        private const int SaltStartingStock = 3;
        private const int SaltCustomerBase = 1000;
        private const int SaltTradeBase = 7000;

        private Negotiation _current;

        public GameState State { get; }

        /// <summary>Durum her değiştiğinde tetiklenir (arayüz yenileme + kayıt).</summary>
        public event Action Changed;

        public ShopGame(GameState state)
        {
            State = state ?? throw new ArgumentNullException(nameof(state));
            State.Normalize();
            if (Phase == DayPhase.Open) BeginCurrentCustomer();
            EnsureAuctionLots();
            EnsureHallLots();
            AbandonChase();
        }

        public static ShopGame NewGame(int seed)
        {
            var state = new GameState
            {
                seed = seed,
                day = 1,
                money = StartingMoney,
                reputation = 0,
                phase = (int)DayPhase.Morning,
                guideOn = true,
                supplies = new int[Repairs.SupplySlots],
            };
            Repairs.GiveStarterSupplies(state.supplies);
            state.shops.Add(new ShopState
            {
                districtId = Districts.StartId, openedDay = 1, leaseDay = 1,
                weeklyRent = Property.BaseWeeklyRent(Districts.Get(Districts.StartId)),
                landlord = Property.LandlordOf(seed, Districts.StartId, 0),
                goods = new List<string>(RoomGoods.Starter),
            });

            var game = new ShopGame(state);
            game.GiveStartingStock();
            game.GenerateSupplierOffers();
            game.ResetTodayReport();
            return game;
        }

        // =====================================================================
        //  Türetilmiş bilgiler (arayüz bunları okur)
        // =====================================================================

        public DayPhase Phase => (DayPhase)State.phase;
        public ShopState ActiveShop => State.shops[State.activeShop];
        public District ActiveDistrict => ActiveShop.District;

        public int DisplayCapacity => Upgrades.DisplayCapacity(ActiveShop.Level(UpgradeType.Vitrin));
        public int StockCount => State.inventory.Count;
        public bool InventoryFull => State.inventory.Count >= DisplayCapacity;

        /// <summary>Aktif dükkanda müşterilerin gelebileceği en yüksek saat sınıfı (semt + güvenlik).</summary>
        public int MaxTradeTier =>
            Math.Min(ActiveDistrict.MaxTier, Upgrades.SecurityTierCap(ActiveShop.Level(UpgradeType.Guvenlik)));

        /// <summary>Semtin sunduğu ama güvenlik yetersiz olduğu için gelmeyen sınıf var mı?</summary>
        public bool SecurityLimitsCustomers => ActiveDistrict.MaxTier > MaxTradeTier;

        public int ReputationCustomerBonus => Math.Min(5, Math.Max(0, State.reputation) / 60);

        /// <summary>Sıradan bir günde beklenen müşteri (semt + reklam + eşya + itibar).</summary>
        public int ExpectedCustomers =>
            ActiveDistrict.BaseCustomers
            + Upgrades.ExtraCustomers(ActiveShop.Level(UpgradeType.Reklam))
            + FurnitureCustomers
            + ReputationCustomerBonus
            + CampaignCustomers
            + SocialCustomers;

        /// <summary>Sosyal medyadaki takipçilerin getirdiği müşteri.</summary>
        public int SocialCustomers => SocialMedia.CustomersFrom(State.followers);

        /// <summary>Bugün bu dükkân için alınmış kampanya (yoksa null).</summary>
        public CampaignDef TodayCampaign =>
            State.campaignDay == State.day && State.campaignDistrict == ActiveShop.districtId
                ? Campaigns.Get(State.campaignId)
                : null;

        public bool CampaignBoughtToday => State.campaignDay == State.day && Campaigns.Get(State.campaignId) != null;

        public int CampaignCustomers => TodayCampaign != null ? TodayCampaign.Customers : 0;

        public int FurnitureCustomers => (int)Math.Round(Furniture.Total(ActiveShop, FurnitureEffect.Customers));

        /// <summary>Bugünün olayı (yağmur, maaş günü, turist kafilesi...).</summary>
        public DayEvent TodayEvent => EventFor(State.day);

        public string WeekdayName => DayEvents.WeekdayName(State.day);

        /// <summary>Haftanın günü ve günün olayı hesaba katılmış ortalama müşteri sayısı.</summary>
        public double TodayCustomerAverage =>
            ExpectedCustomers * DayEvents.WeekdayFactor(State.day) * TodayEvent.CustomerFactor
            * Calendar.WeatherCustomers(TodayWeather) * Calendar.SpecialCustomers(State.day)
            * Property.DirtCustomers(ActiveShop.dirt);

        /// <summary>Bugün gelebilecek en az / en çok müşteri (sabah panelinde gösterilir).</summary>
        public int TodayCustomersMin => Math.Max(MinCustomersPerDay, (int)Math.Round(TodayCustomerAverage * (1 - CustomerSpread)));
        public int TodayCustomersMax => Math.Max(TodayCustomersMin, (int)Math.Round(TodayCustomerAverage * (1 + CustomerSpread)));

        /// <summary>Sen başka dükkandayken bu şubenin kazandırdığı günlük gelir.</summary>
        public long BranchIncomeOf(ShopState shop)
        {
            int furniture = shop.furniture != null ? shop.furniture.Count : 0;
            double levels = shop.TotalLevels + FurnitureBranchLevels * furniture;
            return Money.RoundNice(shop.District.BranchIncome * (1.0 + BranchIncomePerLevel * levels));
        }

        public long TotalBranchIncome
        {
            get
            {
                long sum = 0;
                for (int i = 0; i < State.shops.Count; i++)
                    if (i != State.activeShop) sum += ExpectedBranchProfit(State.shops[i]);
                return sum;
            }
        }

        public long StockMarketValue
        {
            get
            {
                long sum = 0;
                foreach (var w in State.inventory) sum += w.MarketValue;
                return sum;
            }
        }

        public int IndexOfShop(string districtId)
        {
            for (int i = 0; i < State.shops.Count; i++)
                if (State.shops[i].districtId == districtId) return i;
            return -1;
        }

        public bool Owns(string districtId) => IndexOfShop(districtId) >= 0;

        /// <summary>Şu anki müşteri (pazarlık sürüyor ya da sonucu gösteriliyor). Yoksa null.</summary>
        public Negotiation Current => _current;

        public bool HasMoreCustomers => State.customerIndex < State.customersToday;

        public WatchItem FindWatch(int watchId)
        {
            foreach (var w in State.inventory)
                if (w.id == watchId) return w;
            return null;
        }

        /// <summary>Vitrine yeni saat koymak için gerekli koşullar.</summary>
        public ActionResult CanBuyWatch(long price)
        {
            if (InventoryFull) return ActionResult.Fail("Vitrin dolu! Önce saat sat ya da vitrini büyüt.");
            if (State.money < price) return ActionResult.Fail("Kasada yeterli para yok.");
            return ActionResult.Success();
        }

        /// <summary>
        /// Pazarlıktaki fiyatı karşılayabilir misin? Alışta: kasa ve vitrinde yer. Takasta: vitrinde yer açılır
        /// (bir saat çıkar, bir saat girer); kasadan yalnızca aradaki fark (onun saati daha değerliyse) çıkar.
        /// </summary>
        public ActionResult CanAfford(Negotiation n, long price)
        {
            if (n == null || !n.PlayerBuys) return ActionResult.Success();
            if (!n.IsTrade) return CanBuyWatch(price);
            long pay = -n.TradeCash(price);
            if (pay > 0 && State.money < pay) return ActionResult.Fail("Kasada yeterli para yok: aradaki " + Money.Format(pay) + "'yi sen vermelisin.");
            return ActionResult.Success();
        }

        public long UpgradeCost(UpgradeType type) => Upgrades.Cost(type, ActiveShop.Level(type), ActiveDistrict);

        public bool IsMaxed(UpgradeType type) => ActiveShop.Level(type) >= Upgrades.Get(type).MaxLevel;

        /// <summary>Etiket fiyatını bir kademe değiştirmenin büyüklüğü (piyasa değerinin ~%5'i).</summary>
        public static long PriceStep(WatchItem watch)
        {
            return Math.Max(10, Money.RoundNice(watch.MarketValue * 0.05));
        }

        // =====================================================================
        //  Gün döngüsü
        // =====================================================================

        public ActionResult StartDay()
        {
            if (Phase != DayPhase.Morning) return ActionResult.Fail("Dükkan zaten açık.");

            var rng = Rng.For(State.seed, State.day, SaltDayPlan);
            int min = TodayCustomersMin, max = TodayCustomersMax;
            // İki zarın ortalaması: uçlar daha seyrek, ortalamaya yakın günler daha sık.
            double roll = (rng.NextDouble() + rng.NextDouble()) / 2.0;
            State.customersToday = Math.Max(MinCustomersPerDay, min + (int)Math.Floor(roll * (max - min + 1)));
            if (State.customersToday > max) State.customersToday = max;
            if (PartyToday) State.customersToday += Vehicles.PartyExtraCustomers; // dünkü yat partisi dilden dile
            State.customersToday += TowerCustomers; // meydandaki kuleyi görmeye gelenler
            State.customersToday += ShowCustomers;  // seni televizyonda görenler
            State.customerIndex = 0;
            var offered = OfferedOrder;
            if (offered != null) offered.status = (int)OrderStatus.Declined; // cevap vermeden dükkânı açtın: gitti
            if (MasterVisitToday)
            {
                State.examMonth = MonthNumber + 1; // usta bekledi, sonra gitti
                State.examStars = -1;
            }
            State.phase = (int)DayPhase.Open;
            State.serviceCounter.Clear();
            PlanServicePickups(); // bakımdaki saatlerini almaya gelenler günün müşterilerine katılır
            PlanOddball();        // arada bir, saat almaya gelmeyen biri de araya girer
            PlanBranchCalls();
            BeginCurrentCustomer();
            NotifyChanged();
            return ActionResult.Success();
        }

        /// <summary>Sonucu gösterilen müşteriden sonra sıradakini çağırır; kimse kalmadıysa günü kapatır.</summary>
        public ActionResult NextCustomer()
        {
            if (Phase != DayPhase.Open) return ActionResult.Fail("Dükkan kapalı.");
            if (_current != null && _current.IsOpen) return ActionResult.Fail("Önce bu müşteriyle işini bitir.");
            AbandonChase();
            if (!HasMoreCustomers) return CloseDay();

            BeginCurrentCustomer();
            NotifyChanged();
            return ActionResult.Success();
        }

        /// <summary>Günü kapatır: kira ödenir, şube gelirleri kasaya girer, rapor hazırlanır.</summary>
        /// <summary>Gün sonunda borcunu ödeyemedin: oyun bitti (sadece yeni oyun başlatılabilir).</summary>
        public bool Bankrupt => State.bankrupt;

        /// <summary>
        /// Bu akşam ödenecek kira ve maaşlar (kira sadece pazar). Kasa ve vadeli hesap buna yetmiyorsa akşam iflas
        /// edilir: sabah ve gün içinde uyarı gösterilir.
        /// </summary>
        public long DueTonight => (Property.IsSunday(State.day) ? RentDueThisWeek : 0) + TotalWages;

        /// <summary>Bu akşamki ödemeye kasa ve vadeli hesap yetmiyor mu? (şubelerden gelecek para hesaba katılmaz)</summary>
        public bool ShortTonight => DueTonight > 0 && State.money + State.bankSavings < DueTonight;

        public ActionResult CloseDay()
        {
            if (Phase != DayPhase.Open) return ActionResult.Fail("Dükkan zaten kapalı.");
            if (_current != null && _current.IsOpen) return ActionResult.Fail("İçeride bekleyen bir müşteri var.");
            AbandonChase();

            long branch = RunBranches();
            ServiceEvening(); // başka dükkânlarda teslim günü gelen servis saatleri
            RunCraftSites();  // atölye ve fabrika gece saat yapar
            YachtEvening();   // Bodrum sezonunda yattaki vitrin turistlere satar
            long rent = 0;
            if (Property.IsSunday(State.day))
                foreach (var shop in State.shops)
                {
                    rent += RentDueOf(shop);
                    if (shop.hikeRent > 0) { shop.weeklyRent = shop.hikeRent; shop.hikeRent = 0; } // cevap vermedin: kabul
                }
            long wages = TotalWages;
            State.money -= rent + wages; // şubelerin alış-satışı RunBranches içinde kasaya işlendi
            CollectionEvening(); // koleksiyon ziyaretçileri (bilet geliri kasaya ve rapora yazılır)

            var report = State.today;
            // Banka: krediye ve vadeli hesaba günlük faiz (kasadan değil, hesaplara işler).
            report.interestPaid = Bank.LoanInterest(State.bankDebt);
            report.interestEarned = Bank.SavingsInterest(State.bankSavings);
            State.bankDebt += report.interestPaid;
            State.bankSavings += report.interestEarned;

            // Kasa eksiye düştüyse önce vadeli hesaptan karşılanır; o da yetmezse iflas: oyun biter.
            if (State.money < 0 && State.bankSavings > 0)
            {
                long take = Math.Min(State.bankSavings, -State.money);
                State.bankSavings -= take;
                State.money += take;
                report.rescued = take;
                report.bank += take;
            }
            if (State.money < 0) State.bankrupt = true;

            report.day = State.day;
            report.rent = rent;
            report.branchIncome += branch;
            report.wages = wages;
            report.moneyEnd = State.money;
            report.reputationEnd = State.reputation;

            State.phase = (int)DayPhase.Evening;
            _current = null;
            KnockEvening(); // nadiren: dükkân kapanınca camda bir gölge belirir
            NotifyChanged();
            return ActionResult.Success();
        }

        public ActionResult AdvanceToNextDay()
        {
            if (Phase != DayPhase.Evening) return ActionResult.Fail("Gün henüz bitmedi.");
            if (State.bankrupt) return ActionResult.Fail("İflas ettin: dükkân kapandı. Yeni oyuna başla.");
            LeaveKnock(); // kapıdakine cevap vermediysen çekip gitti

            State.lastReport = State.today.Clone();
            LogWealth();
            State.day++;
            State.phase = (int)DayPhase.Morning;
            State.customersToday = 0;
            State.customerIndex = 0;
            ResetTodayReport();
            LastGarnish = 0;
            LoanMorning();
            WeeklyLandlords();
            NightRobbery();
            PoliceMorning();
            KnockMorning();   // dün gece kapıyı açmadığın kişi kimmiş
            PowerCutMorning();
            GenerateSupplierOffers();
            DeliverDealerOrders();
            EnsureAuctionLots();
            RevealPosts();
            RollTrend();
            FxMorning();
            HeirloomMorning();
            UpdateOrders();
            SocialMorning();
            FilmMorning();
            BulkMorning();
            EnsureHallLots();
            TowerMorning();
            NotifyChanged();
            return ActionResult.Success();
        }

        // =====================================================================
        //  Koleksiyoner siparişleri
        // =====================================================================

        private const int SaltOrder = 10;
        private const int SaltOrderName = 11;

        /// <summary>Kabul edilmiş, süresi işleyen sipariş (yoksa null).</summary>
        public CollectorOrder ActiveOrder => State.orders.Find(o => o.Status == OrderStatus.Accepted);

        /// <summary>Bu sabah dükkâna gelen koleksiyonerin teklifi (cevap bekliyor; yoksa null).</summary>
        public CollectorOrder OfferedOrder =>
            State.orders.Find(o => o.Status == OrderStatus.Offered && o.offeredDay == State.day && Phase == DayPhase.Morning);

        /// <summary>Bu sabah süresi dolduğu için kaçan sipariş (sabah notunda gösterilir).</summary>
        public CollectorOrder FailedToday => State.orders.Find(o => o.Status == OrderStatus.Failed && o.resultDay == State.day);

        /// <summary>Yeni gün: süresi dolan sipariş başarısız olur, arada bir yeni koleksiyoner gelir.</summary>
        private void UpdateOrders()
        {
            foreach (var o in State.orders)
            {
                if (o.Status == OrderStatus.Offered && o.offeredDay < State.day) o.status = (int)OrderStatus.Declined;
                if (o.Status == OrderStatus.Accepted && State.day > o.LastDay)
                {
                    o.status = (int)OrderStatus.Failed;
                    o.resultDay = State.day;
                    AddReputation(-Orders.FailReputation);
                }
            }
            if (ActiveOrder != null) return;
            var order = Orders.Roll(Rng.For(State.seed, State.day, SaltOrder), State.day, MaxTradeTier,
                Rng.For(State.seed, State.day, SaltOrderName));
            if (order == null) return;
            State.orders.Add(order);
            if (State.orders.Count > 10) State.orders.RemoveAt(0);
        }

        /// <summary>
        /// Siparişe uyan saati nerede bulacağını söyler: bugün toptancıda varsa adıyla ve fiyatıyla, yoksa örnek
        /// modellerle.
        /// </summary>
        public string OrderHint(CollectorOrder o)
        {
            if (o == null) return "";
            SupplierOffer best = null;
            foreach (var s in State.supplierOffers)
                if (!s.sold && Orders.ModelFits(o, s.Model) && (best == null || s.price < best.price)) best = s;
            if (best != null) return "Toptancıda bugün var: " + best.Model.FullName + " (" + Money.Format(best.price) + ").";
            var examples = Orders.Examples(o, MaxTradeTier, 2);
            if (examples.Count == 0) return "Müşterilerden ve mezattan çıkabilir.";
            var names = new List<string>();
            foreach (var m in examples) names.Add(m.FullName);
            return "Mesela " + string.Join(" ya da ", names) + ". Toptancının saatleri her sabah değişir, müşteriler de getirebilir.";
        }

        public ActionResult AcceptOrder()
        {
            var o = OfferedOrder;
            if (o == null) return ActionResult.Fail("Bekleyen bir sipariş yok.");
            o.status = (int)OrderStatus.Accepted;
            NotifyChanged();
            return ActionResult.Success("Sipariş alındı! " + o.days + " gün içinde uygun saati vitrinden teslim et.");
        }

        public ActionResult DeclineOrder()
        {
            var o = OfferedOrder;
            if (o == null) return ActionResult.Fail("Bekleyen bir sipariş yok.");
            o.status = (int)OrderStatus.Declined;
            NotifyChanged();
            return ActionResult.Success(o.name + " başka dükkâna sormaya gitti.");
        }

        /// <summary>Vitrindeki, aktif siparişe uyan saatler.</summary>
        public List<WatchItem> OrderMatches()
        {
            var o = ActiveOrder;
            return o == null ? new List<WatchItem>() : State.inventory.FindAll(w => Orders.Fits(o, w));
        }

        /// <summary>Saati koleksiyonere teslim et: ödül kasaya, itibar artar. Taklit verirsen koleksiyoner anlar!</summary>
        public ActionResult DeliverOrder(int watchId)
        {
            var hours = CheckBusinessHours();
            if (!hours.Ok) return hours;
            var o = ActiveOrder;
            if (o == null) return ActionResult.Fail("Aktif bir sipariş yok.");
            var watch = FindWatch(watchId);
            if (watch == null) return ActionResult.Fail("Saat bulunamadı.");
            if (IsInNegotiation(watch)) return ActionResult.Fail("Müşteri şu an bu saate bakıyor.");
            if (!Orders.Fits(o, watch)) return ActionResult.Fail("Bu saat koleksiyonerin istediği gibi değil: " + Orders.Summary(o));

            if (watch.fake)
            {
                RevealFake(watch);
                o.status = (int)OrderStatus.Failed;
                o.resultDay = State.day;
                AddReputation(-Orders.FakeReputation);
                NotifyChanged();
                return ActionResult.Fail(o.name + " saati lupla inceledi: SAHTE! Sipariş iptal, itibar -" + Orders.FakeReputation + ".");
            }

            long price = o.reward;
            State.money += price;
            State.inventory.RemoveAll(w => w.id == watch.id);
            RecordSold(watch);
            Garnish(price);
            long profit = price - watch.purchasePrice;
            State.today.sold++;
            State.today.revenue += price;
            State.today.profit += profit;
            State.stats.watchesSold++;
            State.stats.totalRevenue += price;
            State.stats.totalProfit += profit;
            if (price > State.stats.bestSale) State.stats.bestSale = price;
            AddReputation(o.reputation);
            State.stats.ordersDelivered++;
            o.status = (int)OrderStatus.Delivered;
            o.resultDay = State.day;
            NotifyChanged();
            return ActionResult.Success(o.name + " çok mutlu! " + watch.Model.FullName + " için " + Money.Format(price) +
                                        " ödedi (kâr " + Money.FormatSigned(profit) + "), itibar +" + o.reputation + ".");
        }

        // =====================================================================
        //  Trendler (Saatgram gündemi)
        // =====================================================================

        private const int SaltTrend = 9;

        private void RollTrend()
        {
            State.trends.RemoveAll(t => t.endDay < State.day - 3);
            var t = Trends.Roll(Rng.For(State.seed, State.day, SaltTrend), State.day, State.trends);
            if (t != null) State.trends.Add(t);
        }

        /// <summary>Bugün Saatgram'da görünen gündem (süren trendler ve yarın başlayacak söylentiler), yeniden eskiye.</summary>
        public List<TrendState> VisibleTrends
        {
            get
            {
                var list = State.trends.FindAll(t => t.VisibleOn(State.day));
                list.Sort((a, b) => b.announceDay.CompareTo(a.announceDay));
                return list;
            }
        }

        /// <summary>Bu modelin bugünkü trend çarpanı (trend yoksa 1; pahalı saatte artış küçülür).</summary>
        public double TrendMultiplier(WatchModel model)
        {
            double m = 1.0;
            foreach (var t in State.trends)
                if (t.ActiveOn(State.day) && Trends.Matches(model, t.Category)) m = Math.Max(m, t.Multiplier);
            return Margins.Trend(m, model); // milyonluk saat gündemden daha az etkilenir
        }

        /// <summary>Bugün trend olan saatin artmış değeri (sahte olduğu bilinen saate trend işlemez).</summary>
        public long TrendValue(WatchItem watch)
        {
            if (watch == null) return 0;
            if (watch.KnownFake) return watch.MarketValue;
            return Money.RoundNice(watch.MarketValue * TrendMultiplier(watch.Model));
        }

        /// <summary>Saatgram'da henüz görülmemiş gündem haberi sayısı.</summary>
        public int UnseenTrends => VisibleTrends.FindAll(t => !t.seen).Count;

        public void MarkTrendsSeen()
        {
            foreach (var t in State.trends) if (t.VisibleOn(State.day)) t.seen = true;
        }

        /// <summary>Vitrindeki, bu kategoriye uyan saatler.</summary>
        public List<WatchItem> WatchesIn(WatchCategory c) => State.inventory.FindAll(w => !w.KnownFake && Trends.Matches(w.Model, c));

        public bool IsTrending(WatchItem watch) => watch != null && !watch.KnownFake && TrendMultiplier(watch.Model) > 1.0;

        // =====================================================================
        //  Müşteri ve pazarlık
        // =====================================================================

        /// <summary>Müşterinin şu anki teklifini kabul et.</summary>
        public ActionResult AcceptOffer()
        {
            var n = _current;
            if (Phase != DayPhase.Open || n == null || !n.IsOpen) return ActionResult.Fail("Bekleyen bir teklif yok.");
            if (n.IsPickup) return n.Service.Delivered ? SeeOffService() : DeliverService(); // saatini almaya gelen
            if (n.IsVisit) return AnswerVisitor(0);
            if (n.Browsing) return ActionResult.Fail("Önce müşteriye vitrinden bir saat göster.");
            if (n.TryOn)
            {
                var tried = LetTryOn(); // saat hâlâ bileğinde: yankesiciyse kaçar
                if (!n.IsOpen) return tried;
            }
            var check = CanAfford(n, n.Offer);
            if (!check.Ok) return check;
            return CloseDeal(n, n.Offer);
        }

        /// <summary>Karşı teklif ver. Müşteri ya kabul eder, ya yeni fiyat söyler, ya da sabrı biter ve gider.</summary>
        public ActionResult Counter(long price)
        {
            var n = _current;
            if (Phase != DayPhase.Open || n == null || !n.IsOpen) return ActionResult.Fail("Bekleyen bir teklif yok.");
            if (price <= 0) return ActionResult.Fail("Geçersiz teklif.");
            if (n.IsPickup) return ActionResult.Fail("Bu müşteri pazarlığa değil, saatini almaya geldi.");
            if (n.IsVisit) return ActionResult.Fail("Bu müşteri pazarlığa gelmedi, senden bir cevap bekliyor.");
            if (n.Browsing) return ActionResult.Fail("Önce müşteriye vitrinden bir saat göster.");
            if (n.TryOn)
            {
                var tried = LetTryOn();
                if (!n.IsOpen) return tried;
            }
            var afford = CanAfford(n, price);
            if (!afford.Ok) return afford;

            n.Rounds++;
            n.LastPlayerPrice = price;
            n.History.Add(new PriceMove(true, price));

            if (n.PlayerBuys)
            {
                // Satıcı müşteri: fiyatın onun alt sınırına ulaştı mı?
                if (price >= n.Reservation)
                {
                    // Sınırın içinde ama ilk pazarlıkta hemen "tamam" demez: ortada buluşmayı dener.
                    if (WillAccept(n, price, n.Offer)) return CloseDeal(n, Math.Min(price, n.Offer));
                    n.Offer = MeetHalfway(n.Offer, price, n.Reservation, true);
                    n.History.Add(new PriceMove(false, n.Offer));
                    n.Line = n.IsTrade ? Trades.HalfwayLine(n.Rng, n.Offer) : Say(n, LineKind.SellerHalfway, n.Offer);
                    NotifyChanged();
                    return ActionResult.Success();
                }

                bool insult = price < n.Offer * InsultRatio;
                n.Patience -= insult ? 2 : 1;
                if (n.Patience <= 0) return Walkout(n);

                long next = Concede(n, n.Offer, Math.Max(price, n.Reservation), true);
                n.Offer = next;
                n.History.Add(new PriceMove(false, next));
                if (n.IsTrade)
                    n.Line = insult ? Trades.InsultedLine(n.Rng, next)
                        : next == n.Reservation ? Trades.FloorLine(n.Rng, next)
                        : Trades.CounterLine(n.Rng, next);
                else
                    n.Line = Say(n, insult ? LineKind.SellerInsulted
                        : next == n.Reservation ? LineKind.SellerFloor
                        : LineKind.SellerCounter, next);
            }
            else
            {
                // Alıcı müşteri: istediğin fiyat onun üst sınırının altında mı?
                if (price <= n.Reservation)
                {
                    if (WillAccept(n, n.Offer, price)) return CloseDeal(n, Math.Max(price, n.Offer));
                    n.Offer = MeetHalfway(n.Offer, price, n.Reservation, false);
                    n.History.Add(new PriceMove(false, n.Offer));
                    n.Line = Say(n, LineKind.BuyerHalfway, n.Offer);
                    NotifyChanged();
                    return ActionResult.Success();
                }

                bool insult = price > n.Offer / InsultRatio;
                n.Patience -= insult ? 2 : 1;
                if (n.Patience <= 0) return Walkout(n);

                long next = Concede(n, n.Offer, Math.Min(price, n.Reservation), false);
                n.Offer = next;
                n.History.Add(new PriceMove(false, next));
                n.Line = Say(n, insult ? LineKind.BuyerInsulted
                    : next == n.Reservation ? LineKind.BuyerCeiling
                    : LineKind.BuyerCounter, next);
            }

            NotifyChanged();
            return ActionResult.Success();
        }

        /// <summary>Müşterinin fiyatından bu kadar uzak (ve sınırının dışındaki) teklif onu kızdırır: sabrı iki kat azalır.</summary>
        private const double InsultRatio = 0.75;

        /// <summary>Bu teklif müşterinin son fiyatından çok mu uzak? (Sınırının da dışındaysa gücenir: sabrı iki kat azalır.)</summary>
        public static bool RisksInsult(Negotiation n, long price) =>
            n != null && n.Offer > 0 && (n.PlayerBuys ? price < n.Offer * InsultRatio : price > n.Offer / InsultRatio);

        /// <summary>
        /// Oyuncunun fiyatı müşterinin sınırı içinde: hemen kabul mü, yoksa bir tur daha pazarlık mı?
        /// low/high: alıştan satışa iki fiyat (low &lt;= high). Fiyatlar birbirine yakınsa ya da pazarlık uzadıysa kabul eder.
        /// </summary>
        private static bool WillAccept(Negotiation n, long high, long low)
        {
            if (high <= 0) return true;
            double gap = (double)(high - low) / high;
            if (gap <= 0.05 || n.Rounds >= 4) return true;
            return n.Rng.Chance(0.3 + 0.15 * n.Rounds);
        }

        /// <summary>"Ortada buluşalım": müşterinin fiyatı ile oyuncunun fiyatının ortası (sınırı aşmadan).</summary>
        private static long MeetHalfway(long offer, long price, long reservation, bool playerBuys)
        {
            long mid = Money.RoundNice((offer + price) / 2.0);
            if (playerBuys)
            {
                if (mid >= offer) mid = offer - Money.StepFor(offer);
                if (mid < price) mid = price;
            }
            else
            {
                if (mid <= offer) mid = offer + Money.StepFor(offer);
                if (mid > price) mid = price;
            }
            return mid;
        }

        /// <summary>
        /// Müşteri biraz geri adım atar: kendi fiyatından oyuncunun fiyatına doğru (sınırını geçmeden) yaklaşık
        /// %20-45 yaklaşır. Sabrı azaldıkça daha büyük adım atar. Her turda en az bir kademe yer değiştirir.
        /// </summary>
        private static long Concede(Negotiation n, long offer, long toward, bool playerBuys)
        {
            double tired = n.MaxPatience > 0 ? 1.0 - (double)n.Patience / n.MaxPatience : 0;
            double c = n.Rng.NextRange(0.2, 0.4) + 0.25 * tired;
            long next = Money.RoundNice(offer + (toward - offer) * c);
            long step = Money.StepFor(offer);
            if (playerBuys)
            {
                if (next >= offer) next = offer - step;
                if (next < n.Reservation) next = n.Reservation;
            }
            else
            {
                if (next <= offer) next = offer + step;
                if (next > n.Reservation) next = n.Reservation;
            }
            return next;
        }

        /// <summary>Teklifi reddet: müşteri gider (itibar kaybı yok).</summary>
        public ActionResult Reject()
        {
            var n = _current;
            if (Phase != DayPhase.Open || n == null || !n.IsOpen) return ActionResult.Fail("Bekleyen bir teklif yok.");
            if (n.IsVisit) return AnswerVisitor(1);
            if (n.IsPickup)
            {
                // Saatini almaya gelen müşteri geri çevrilemez: teslim edildiyse uğurlanır, saat hazırsa teslim edilir;
                // değilse yarına kalır (müşteri artık beklemiyorsa saat olduğu gibi geri verilir).
                if (n.Service.Delivered) return SeeOffService();
                if (n.Service.Job.Ready) return DeliverService();
                return CanPostponeService ? PostponeService() : ReturnServiceUnfinished();
            }
            if (n.TryOn)
            {
                var back = TakeBackWatch(); // önce saati geri al
                if (!n.IsOpen) return back;
            }

            bool browsing = n.Browsing;
            if (browsing) n.Browse.Active = false;
            n.State = DealState.Rejected;
            n.Line = n.IsTrade ? Trades.RejectedLine(n.Rng) : Say(n, n.PlayerBuys ? LineKind.SellerRejected : LineKind.BuyerRejected);
            n.ResultText = n.IsTrade ? "Takas yapmadın." : n.IsService ? "Servis işini almadın, müşteri saatini başka yere götürdü."
                : n.PlayerBuys ? "Saati almadın." : browsing ? "Müşteriyi uğurladın." : "Saati satmadın.";
            Resolve(n);
            NotifyChanged();
            return ActionResult.Success();
        }

        // =====================================================================
        //  Sahte saatler: inceleme, suçlama, ekspertiz
        // =====================================================================

        /// <summary>
        /// Pazarlıktaki saate bir kontrol yap (büyüteç, arka kapak, seri no). Satıcının önünde kapağı açmak ve kayıt
        /// sorgulamak onu biraz sabırsızlandırır (ama sırf bu yüzden gitmez).
        /// </summary>
        public ActionResult InspectCurrent(FakeCheck check)
        {
            var n = _current;
            if (Phase != DayPhase.Open || n == null || !n.IsOpen || n.Customer.Watch == null) return ActionResult.Fail("İncelenecek saat yok.");
            int bit = 1 << (int)check;
            if ((n.Checks & bit) != 0) return ActionResult.Success();
            n.Checks |= bit;
            // Taklidi yapılmayan saatte bakacak bir şey yok: satıcının sabrı boşuna gitmesin.
            if (n.PlayerBuys && check != FakeCheck.Dial && n.Patience > 1 && !State.rareTools.Contains("usta_lupu")
                && Fakes.CanBeFaked(n.Customer.Watch.Model)) n.Patience--;
            NotifyChanged();
            return ActionResult.Success();
        }

        /// <summary>Satıcıya "bu saat sahte" de. Haklıysan itibar kazanırsın; orijinale sahte dersen itibar kaybedersin.</summary>
        public ActionResult AccuseFake()
        {
            var n = _current;
            if (Phase != DayPhase.Open || n == null || !n.IsOpen || !n.PlayerBuys)
                return ActionResult.Fail("Şu an saat satan bir müşteri yok.");
            var watch = n.Customer.Watch;
            if (watch.fake)
            {
                n.State = DealState.Rejected;
                n.Line = Dialogue.FakeCaughtLine(n.Rng);
                n.ResultText = "Sahteciyi yakaladın! " + watch.Model.FullName + " taklitti. İtibar +" + Fakes.CatchReputation;
                AddReputation(Fakes.CatchReputation);
                State.stats.fakesCaught++;
            }
            else
            {
                n.State = DealState.Left;
                n.Line = Dialogue.FalseAccusedLine(n.Rng, watch);
                n.ResultText = "Saat orijinaldi! " + (n.IsTrade ? "Müşteri" : "Satıcı") + " kırıldı ve gitti. İtibar -" + Fakes.FalseAccuseReputation;
                AddReputation(-Fakes.FalseAccuseReputation);
            }
            Resolve(n);
            NotifyChanged();
            return ActionResult.Success(n.ResultText);
        }

        /// <summary>Vitrindeki saati ekspertize gönder (ücretli): sahteyse ortaya çıkar, orijinalse belgesi gelir.</summary>
        public ActionResult Appraise(int watchId)
        {
            if (Phase == DayPhase.Evening) return ActionResult.Fail("Mesai bitti. Yarın sabah devam edebilirsin.");
            var watch = FindWatch(watchId);
            if (watch == null) return ActionResult.Fail("Saat bulunamadı.");
            if (watch.KnownFake) return ActionResult.Fail("Bu saatin sahte olduğu zaten belli.");
            if (watch.verified) return ActionResult.Fail("Bu saatin orijinal belgesi zaten var.");
            if (_current != null && _current.IsOpen && _current.Customer.Watch != null && _current.Customer.Watch.id == watch.id)
                return ActionResult.Fail("Müşteri şu an bu saate bakıyor.");
            long cost = Fakes.AppraisalCost(watch);
            if (State.money < cost) return ActionResult.Fail("Yeterli paran yok (" + Money.Format(cost) + ").");

            State.money -= cost;
            State.today.repairs += cost;
            watch.purchasePrice += cost;
            if (watch.fake)
            {
                long before = watch.MarketValue;
                RevealFake(watch);
                NotifyChanged();
                return ActionResult.Fail("Ekspertiz: SAHTE! Değeri " + Money.Format(before) + " değil, " + Money.Format(watch.MarketValue) +
                                         ". En azından müşteriye satıp adını kötüye çıkarmadın.");
            }
            watch.verified = true;
            NotifyChanged();
            return ActionResult.Success("Ekspertiz: orijinal! Saatin belgesi hazır.");
        }

        /// <summary>Taklit ortaya çıktı: değeri taklit fiyatına iner, etiketi de ona göre ayarlanır.</summary>
        private void RevealFake(WatchItem watch)
        {
            if (watch.fakeKnown) return;
            watch.fakeKnown = true;
            watch.listPrice = Math.Max(PriceStep(watch), Money.RoundNice(watch.MarketValue * DefaultMarkup));
        }

        private void BeginCurrentCustomer()
        {
            _current = null;
            LastGarnish = 0;
            if (State.customerIndex >= State.customersToday) return;

            _current = CreateNegotiation(State.customerIndex);
            if (_current.State == DealState.NoMatch)
            {
                State.today.missedBuyers++;
                Resolve(_current);
            }
        }

        private Negotiation CreateNegotiation(int index)
        {
            // Saatini teslim almış, henüz tezgâhtan ayrılmamış müşteri (kayıttan dönüş)
            var counter = CounterAt(index);
            if (counter != null) return RestoreCounter(counter, index);
            // Bakımdaki saatini almaya gelen müşteri (sabah sırası belirlendi)
            var pickup = PickupAt(index);
            if (pickup != null) return CreatePickup(pickup, index);
            // Saat almaya da satmaya da gelmeyen deli müşteri
            if (index > 0 && index == State.oddSlot) return CreateVisit(index);

            // Müşteri; gün + sıra numarasından deterministik üretilir.
            var rng = Rng.For(State.seed, State.day, SaltCustomerBase + index);
            var district = ActiveDistrict;
            var shop = ActiveShop;

            var customer = new Customer { Index = index };
            customer.Female = rng.Chance(0.5);
            rng.NextInt(0, 25); // eski isim zarı: müşterinin geri kalanı aynı çıksın diye yerinde duruyor
            customer.Look = rng.NextInt(0, int.MaxValue);

            var dayEvent = TodayEvent;
            int tier = rng.WeightedIndex(district.TierWeights);
            double richChance = Furniture.Total(shop, FurnitureEffect.RichCustomers) + dayEvent.RichChance + Looks.RichBonus(shop)
                                + Collection.RichChance(CollectionPrestige)  // koleksiyonunun ünü zenginleri çeker
                                + CarRichChance                               // garajdaki vasıtaların prestiji
                                + ParkRichChance                              // kapının önüne park edilen araba
                                + (PartyToday ? Vehicles.PartyRichChance : 0); // dünkü yat partisi
            if (tier < district.MaxTier && rng.Chance(richChance))
                tier++;
            tier = Math.Min(tier, MaxTradeTier);
            customer.Tier = (WatchTier)tier;
            ApplyPersona(customer, district); // öğrenci, emekli, turist... (ismi de tipine göre)

            // Vitrin boşalınca satıcı, dolunca alıcı daha sık gelir.
            double fill = DisplayCapacity > 0 ? (double)State.inventory.Count / DisplayCapacity : 1.0;
            double sellerChance = 0.42 + dayEvent.SellerChance;
            if (fill < 0.25) sellerChance += 0.15;
            else if (fill >= 1.0) sellerChance -= 0.15;
            var special = Calendar.ActiveSpecial(State.day);
            if (special != null) sellerChance -= 0.1; // özel günlerde herkes almaya gelir
            sellerChance = Math.Max(0.1, Math.Min(0.85, sellerChance));
            customer.Kind = rng.Chance(sellerChance) ? CustomerKind.Seller : CustomerKind.Buyer;
            ApplyIdentity(customer, index); // ünlü müşteri ya da seni hatırlayan biri olabilir
            RollStory(customer); // arada bir müşteri bir hikâyeyle gelir

            // Arada bir müşteri saatini bakıma getirir (servis tezgâhı).
            if (customer.Celebrity == null && customer.Story == null && WantsService(index))
            {
                var service = CreateServiceDeal(customer, shop);
                if (service != null) return service;
            }

            // Arada bir takas isteyen gelir: kendi saatini getirir, vitrindeki bir saatini ister.
            if (customer.Celebrity == null && customer.Story == null && State.day >= Trades.FirstDay
                && Rng.For(State.seed, State.day, SaltTradeBase + index).Chance(Trades.Chance))
            {
                var trade = CreateTraderDeal(customer, rng, shop);
                if (trade != null) return trade;
            }

            customer.Vehicle = RollVehicleRemark(index, shop); // kapıdaki arabayı görüp laf atar mı
            return WithVehicleRemark(customer.Kind == CustomerKind.Seller
                ? CreateSellerDeal(customer, rng, shop)
                : CreateBuyerDeal(customer, rng, district, shop, dayEvent));
        }

        private Negotiation CreateSellerDeal(Customer customer, Rng rng, ShopState shop)
        {
            var model = rng.Pick(Catalog.ModelsOfTier(customer.Tier));
            // Markalı pahalı saatlerde bazen çok iyi bir taklit gelir: temiz görünür, fiyatı da cazip.
            bool fake = Fakes.CanBeFaked(model) && rng.Chance(Fakes.Chance(model.Tier) * (PowerCutToday ? PowerCuts.FakeFactor : 1.0));
            var condition = fake
                ? (WatchCondition)rng.NextInt((int)WatchCondition.Iyi, (int)WatchCondition.Sifir + 1)
                : (WatchCondition)rng.WeightedIndex(Catalog.SellerConditionWeights);
            int defects = fake ? 0 : Repairs.Roll(rng, condition); // kirli, çizik, kayışı eski ya da bozuk olabilir
            // Arada çalıntı mal getiren olur: belgesiz, acelesi var, çok ucuz.
            bool hot = !fake && State.day >= Security.FirstHotDay && model.Tier >= WatchTier.Ekonomik && rng.Chance(Security.HotChance);
            // Kutusu ve garanti belgesi varsa (tam takım) saat daha değerlidir.
            FullSet.Roll(rng, model, condition, fake, hot, out bool box, out bool papers);
            long value = FullSet.Value(model, condition, defects, box, papers); // taklitte: orijinal sanılan değer
            // Trend varsa satıcı da duymuştur: biraz daha pahalı ister (alıcılar kadar abartmaz).
            double trend = TrendMultiplier(model);
            if (trend > 1.0) value = Money.RoundNice(value * (1 + (trend - 1) * Trends.SellerShare));
            // Kur: satıcı da bugünkü fiyatları bilir (ithal saat pahalandıysa o da pahalı ister).
            value = Money.RoundNice(value * FxMultiplier(model));

            // Pahalı saat sahipleri saatlerinin değerini daha iyi bilir: daha az iner.
            double k = MarketKnowledge(customer.Tier);
            long ask = fake
                ? Money.RoundNice(value * rng.NextRange(0.72, 0.92))
                : Money.RoundNice(value * rng.NextRange(Lerp(0.75, 0.85, k), 1.1));
            long floor = fake
                ? Money.RoundNice(value * rng.NextRange(0.45, 0.62))
                : Money.RoundNice(value * rng.NextRange(Lerp(0.45, 0.65, k), Lerp(0.8, 0.9, k)));
            // Çay ikramı, ekspertiz masası gibi eşyalar satıcıyı yumuşatır.
            double discount = Math.Min(0.3, Furniture.Total(shop, FurnitureEffect.BuyDiscount));
            if (discount > 0)
            {
                ask = Money.RoundNice(ask * (1 - discount));
                floor = Money.RoundNice(floor * (1 - discount));
            }
            // Tipine ve hikâyesine göre: meraklı değerini bilir, boşanan "alın gitsin" der, mirasçı değerini bulsun ister.
            var persona = Personas.Get(customer.Persona);
            var story = hot ? null : customer.Story;
            customer.Story = story;
            ask = Money.RoundNice(ask * persona.Ask * (story != null ? story.Ask : 1.0));
            floor = Money.RoundNice(floor * persona.Floor * (story != null ? story.Floor : 1.0));
            if (hot)
            {
                ask = Money.RoundNice(value * rng.NextRange(0.45, 0.6));
                floor = Money.RoundNice(value * rng.NextRange(0.32, 0.42));
            }
            // Seni hatırlayan müşteri: memnunsa daha ucuza verir, kazıklandıysa daha pahalı.
            if (customer.LikesYou)
            {
                ask = Money.RoundNice(ask * 0.95);
                floor = Money.RoundNice(floor * 0.95);
            }
            else if (customer.HatesYou)
            {
                ask = Money.RoundNice(ask * 1.06);
                floor = Money.RoundNice(floor * 1.1);
            }
            // Kapıdaki Ferari'yi gören satıcı "paran çok" der: biraz pahalı ister.
            if (customer.Vehicle != null)
            {
                double more = 1 + Vehicles.RemarkAsk(customer.Vehicle);
                ask = Money.RoundNice(ask * more);
                floor = Money.RoundNice(floor * more);
            }
            if (!fake && !hot)
            {
                // Pahalı saatte kâr oranı dar kalır (çalıntı ve taklit kendi riskiyle ucuz)
                ask = Margins.Ask(ask, value, model);
                floor = Margins.Floor(floor, value, model);
            }
            if (floor > ask) floor = ask;
            int patience = rng.NextInt(4, 8) + FurniturePatience(shop) + Calendar.WeatherPatience(TodayWeather) + RegularPatience(customer)
                           + Property.DirtPatience(shop.dirt) + persona.SellerPatience + (story != null ? story.Patience : 0);
            patience = Math.Max(2, patience);

            customer.Watch = new WatchItem
            {
                modelId = model.Id,
                condition = (int)condition,
                defects = defects,
                acquiredDay = State.day,
                fake = fake,
                fakeTells = fake ? Fakes.RollTells(rng) : 0,
                serial = Fakes.MakeSerial(model, rng),
                hot = hot,
                box = box,
                papers = papers,
            };
            customer.MarketValue = value;

            var n = NewDeal(customer, rng, ask, floor, patience, 0);
            n.Line = RegularGreeting(customer, rng) + Say(n, LineKind.SellerOpening, ask) + Repairs.SellerRemark(defects)
                     + (hot ? rng.Pick(Security.HotSellerLines) : FullSet.SellerRemark(rng, model, box, papers));
            return n;
        }

        /// <summary>
        /// Takasçı: vitrinden kendi sınıfına yakın bir saat ister, karşılığında kendi saatini verir. Vitrinde uygun saat
        /// yoksa null (müşteri normal alıcı ya da satıcı olarak gelir).
        /// </summary>
        private Negotiation CreateTraderDeal(Customer customer, Rng rng, ShopState shop)
        {
            int tier = (int)customer.Tier;
            WatchItem wanted = null;
            double bestScore = double.MinValue;
            foreach (var item in State.inventory)
            {
                if (item.IsBroken || item.KnownFake || item.listPrice <= 0) continue;
                int diff = (int)item.Model.Tier - tier;
                if (diff < -1 || diff > 1) continue;
                double score = (diff == 0 ? 2.0 : 1.0) + rng.NextDouble() + (TrendMultiplier(item.Model) > 1.0 ? 1.5 : 0.0);
                if (score > bestScore)
                {
                    bestScore = score;
                    wanted = item;
                }
            }
            if (wanted == null) return null;

            customer.Kind = CustomerKind.Trader;
            customer.Wants = wanted;
            // Senin saatin etiketinden gider; etiket piyasaya göre fazla yüksekse takasçı kendi fiyatını sayar.
            long label = Math.Min(wanted.listPrice, Money.RoundNice(ValueToday(wanted) * rng.NextRange(Trades.LabelMin, Trades.LabelMax)));
            if (label <= 0) label = wanted.listPrice;

            if (wanted.fake)
            {
                // Takasçı da senin saatini inceler: taklit olduğunu anlarsa dükkânın adı kötüye çıkar.
                RevealFake(wanted);
                AddReputation(-Fakes.SoldFakeReputation);
                customer.Watch = wanted;
                customer.MarketValue = wanted.MarketValue;
                var caught = NewDeal(customer, rng, 0, 0, 0, 0);
                caught.State = DealState.NoMatch;
                caught.Line = Trades.SpotsFakeLine(rng, wanted.Model.FullName);
                caught.ResultText = "Takas için gelen müşteri vitrindeki " + wanted.Model.FullName + " saatinin sahte olduğunu anladı! İtibar -" +
                                    Fakes.SoldFakeReputation + ". Saat artık taklit fiyatında (" + Money.Format(wanted.MarketValue) + ").";
                return caught;
            }

            // Getirdiği saat: çoğunlukla seninkinden ucuz ("üstüne veririm"), bazen pahalı ("farkı siz verin").
            bool fake = false;
            var condition = (WatchCondition)rng.WeightedIndex(Catalog.SellerConditionWeights);
            int defects = Repairs.Roll(rng, condition);
            double ratio = rng.Chance(Trades.UpgradeChance)
                ? rng.NextRange(Trades.UpgradeMin, Trades.UpgradeMax)
                : rng.NextRange(Trades.DowngradeMin, Trades.DowngradeMax);
            double target = Math.Max(1.0, label * ratio);
            WatchModel own = null;
            double ownScore = double.MaxValue;
            int maxTier = Math.Min(MaxTradeTier, (int)wanted.Model.Tier + 1);
            for (int t = Math.Max(0, (int)wanted.Model.Tier - 1); t <= maxTier; t++)
            {
                foreach (var m in Catalog.ModelsOfTier((WatchTier)t))
                {
                    if (m.Id == wanted.modelId) continue;
                    long v = Catalog.MarketValue(m, condition, defects);
                    if (v <= 0) continue;
                    double score = Math.Abs(Math.Log(v / target)) + rng.NextRange(0.0, 0.35);
                    if (score < ownScore)
                    {
                        ownScore = score;
                        own = m;
                    }
                }
            }
            if (own == null) return null;

            // Markalı saatlerde bazen taklit getirir: temiz görünür, takas değeri cazip.
            if (Fakes.CanBeFaked(own) && rng.Chance(Fakes.Chance(own.Tier)))
            {
                fake = true;
                condition = (WatchCondition)rng.NextInt((int)WatchCondition.Iyi, (int)WatchCondition.Sifir + 1);
                defects = 0;
            }
            FullSet.Roll(rng, own, condition, fake, false, out bool ownBox, out bool ownPapers);
            long value = FullSet.Value(own, condition, defects, ownBox, ownPapers);
            double trend = TrendMultiplier(own);
            if (trend > 1.0) value = Money.RoundNice(value * (1 + (trend - 1) * Trends.SellerShare));
            value = Money.RoundNice(value * FxMultiplier(own));

            // Takasçı, senin saatini etiketinden aldığı için kendi saatine satıcılardan daha fazla sayılmasını bekler.
            double k = MarketKnowledge((WatchTier)Math.Max(tier, (int)own.Tier));
            long ask = fake
                ? Money.RoundNice(value * rng.NextRange(0.8, 0.98))
                : Money.RoundNice(value * rng.NextRange(Lerp(0.9, 0.95, k), 1.15));
            long floor = fake
                ? Money.RoundNice(value * rng.NextRange(0.55, 0.7))
                : Money.RoundNice(value * rng.NextRange(Lerp(0.7, 0.8, k), Lerp(0.88, 0.95, k)));
            double discount = Math.Min(0.3, Furniture.Total(shop, FurnitureEffect.BuyDiscount));
            if (discount > 0)
            {
                ask = Money.RoundNice(ask * (1 - discount));
                floor = Money.RoundNice(floor * (1 - discount));
            }
            if (customer.LikesYou)
            {
                ask = Money.RoundNice(ask * 0.95);
                floor = Money.RoundNice(floor * 0.95);
            }
            else if (customer.HatesYou)
            {
                ask = Money.RoundNice(ask * 1.06);
                floor = Money.RoundNice(floor * 1.1);
            }
            if (!fake)
            {
                ask = Margins.Ask(ask, value, own);
                floor = Margins.Floor(floor, value, own);
            }
            if (floor > ask) floor = ask;
            int patience = rng.NextInt(4, 8) + FurniturePatience(shop) + Calendar.WeatherPatience(TodayWeather) + RegularPatience(customer)
                           + Property.DirtPatience(shop.dirt);

            customer.Watch = new WatchItem
            {
                modelId = own.Id,
                condition = (int)condition,
                defects = defects,
                acquiredDay = State.day,
                fake = fake,
                fakeTells = fake ? Fakes.RollTells(rng) : 0,
                serial = Fakes.MakeSerial(own, rng),
                box = ownBox,
                papers = ownPapers,
            };
            customer.MarketValue = value;

            var n = NewDeal(customer, rng, ask, floor, patience, 0);
            n.TradeLabel = label;
            n.Line = RegularGreeting(customer, rng) + Trades.OpeningLine(rng, ask, wanted.Model.FullName, own.FullName, n.TradeCash(ask),
                         label, wanted.listPrice)
                     + Repairs.SellerRemark(defects) + FullSet.SellerRemark(rng, own, ownBox, ownPapers);
            return n;
        }

        private Negotiation CreateBuyerDeal(Customer customer, Rng rng, District district, ShopState shop, DayEvent dayEvent)
        {
            int tier = (int)customer.Tier;
            var persona = Personas.Get(customer.Persona);
            var story = customer.Story;
            customer.Budget = Money.RoundNice(
                Catalog.TypicalPrice(customer.Tier) * rng.NextRange(0.7, 1.7) * district.BudgetMultiplier
                * persona.Budget * (story != null ? story.Budget : 1.0));
            // Pahalı saat alıcıları piyasayı daha iyi bilir: fazladan ödemeye daha az isteklidir.
            double k = MarketKnowledge(customer.Tier);
            double willingness = rng.NextRange(Lerp(0.95, 0.9, k), Lerp(1.35, 1.2, k))
                                 + Furniture.Total(shop, FurnitureEffect.SellPrice)
                                 + dayEvent.Willingness
                                 + Calendar.WeatherWillingness(TodayWeather)
                                 + Property.DirtWillingness(shop.dirt)
                                 + persona.Willingness + (story != null ? story.Willingness : 0);
            var weather = TodayWeather;
            var special = Calendar.ActiveSpecial(State.day);
            double haggleChance = (special != null && !special.Gift ? 0.85 : Calendar.HagglerChance(weather))
                                  + persona.Haggle + (story != null ? story.Haggle : 0);
            bool haggler = rng.Chance(Math.Max(0.05, Math.Min(0.97, haggleChance)));
            if (special != null && !special.Gift) willingness -= 0.05; // indirim günü: herkes pazarlıkçı
            int patience = rng.NextInt(4, 8) + FurniturePatience(shop) + Calendar.WeatherPatience(weather) + RegularPatience(customer)
                           + Property.DirtPatience(shop.dirt) + persona.Patience + (story != null ? story.Patience : 0);
            patience = Math.Max(2, patience);
            bool giftRoll = rng.Chance(GiftChanceToday);
            customer.Gift = customer.Celebrity == null && (giftRoll || story != null && story.Gift);
            if (customer.LikesYou) willingness += Regulars.GoodWillingness;
            else if (customer.HatesYou) willingness += Regulars.BadWillingness;
            willingness += Vehicles.RemarkWillingness(customer.Vehicle); // kapıdaki arabayı gördü: dükkâna güveni arttı
            if (customer.Celebrity != null)
            {
                // Ünlü: cüzdan kalın, pazarlıkla uğraşmaz. Fiyatı fazla yüksek tutarsan basına konuşur!
                customer.Budget = Money.RoundNice(customer.Budget * 3);
                willingness = rng.NextRange(1.45, 1.6);
                haggler = rng.Chance(0.3);
            }
            // Yankesici: saati "denemek" ister, sonra kaçar. Dürüst müşteri de arada denemek ister.
            bool thief = false, tryOn = false;
            if (State.day >= Security.FirstPickpocketDay && customer.Celebrity == null && customer.Regular == null)
            {
                thief = rng.Chance(Security.PickpocketChance(district, SecurityLevel));
                tryOn = thief || rng.Chance(Security.TryOnChance);
            }

            // Ne alacağını bilmeyen kararsız müşteri: vitrinden saat göstermeni bekler.
            if (!thief && !tryOn && story == null && customer.Celebrity == null && State.day >= Browsing.FirstDay
                && State.inventory.Count >= Browsing.MinInventory)
            {
                var browse = Rng.For(State.seed, State.day, SaltBrowseBase + customer.Index);
                if (browse.Chance(Browsing.Chance)) return StartBrowsing(customer, rng, browse, willingness, haggler, patience);
            }

            // Arkadaşının saatini kırmış: o saatin aynısını ya da benzerini arar.
            if (story != null && story.WantsModel) customer.StoryModel = PickStoryModel(customer);

            // Vitrinden kendi sınıfına (ya da bir alt/üst sınıfa) ve bütçesine uyan saati seçer.
            WatchItem best = null;
            double bestScore = double.MinValue;
            int bestSimilarity = 0;
            foreach (var item in State.inventory)
            {
                if (item.IsBroken) continue; // çalışmayan saati kimse almaz
                if (item.KnownFake) continue; // sahte olduğu bilinen saati de
                if (!StoryAndTasteScore(customer, item, out double taste, out int similarity)) continue;
                bool exact = similarity >= 8;
                int diff = (int)item.Model.Tier - tier;
                if (!exact && (diff < -1 || diff > 1)) continue;
                double trend = item.KnownFake ? 1.0 : TrendMultiplier(item.Model);
                double budget = customer.Budget * trend; // trenddeki saate bütçesini zorlar
                if (item.listPrice > budget * (exact ? 1.6 : 1.3)) continue;
                if (!exact && diff == 1 && item.listPrice > budget) continue;

                double score = (diff == 0 ? 3.0 : 1.0) + (item.listPrice <= budget ? 1.0 : 0.0) + rng.NextDouble()
                               + (trend > 1.0 ? 2.0 : 0.0) // herkes trenddeki saati soruyor
                               + (customer.Gift && special != null && special.Likes(item.Model) ? 1.5 : 0.0)
                               + ((!item.Model.IsBranded || Crafting.IsCustom(item.Model)) && ImportsExpensive ? Fx.LocalScore : 0.0) // ithal pahalı: yerliye yönelir
                               + (thief ? item.MarketValue / (double)Math.Max(1, customer.Budget) : 0.0) // hırsız pahalıya göz diker
                               + taste; // tipinin zevki ve hikâyesi
                if (score > bestScore)
                {
                    bestScore = score;
                    best = item;
                    bestSimilarity = similarity;
                }
            }

            if (best == null)
            {
                var none = NewDeal(customer, rng, 0, 0, 0, 0);
                none.State = DealState.NoMatch;
                bool empty = State.inventory.Count == 0;
                none.Line = empty ? Dialogue.BuyerNoMatchLine(rng, true) : Say(none, LineKind.BuyerNoMatch);
                none.ResultText = story != null && !empty
                    ? Voice.Format(story.NoMatchResult, 0, "", customer.StoryModel != null ? customer.StoryModel.FullName : "")
                    : "Aradığını bulamadı, eli boş gitti.";
                return none;
            }

            if (best.fake && !thief)
            {
                // Alıcı saati inceler ve taklit olduğunu anlar: dükkânın adı kötüye çıkar.
                RevealFake(best);
                AddReputation(-Fakes.SoldFakeReputation);
                customer.Watch = best;
                customer.MarketValue = best.MarketValue;
                var caught = NewDeal(customer, rng, 0, 0, 0, 0);
                caught.State = DealState.NoMatch;
                caught.Line = Dialogue.BuyerSpotsFakeLine(rng, best.Model.FullName);
                caught.ResultText = "Müşteri vitrindeki " + best.Model.FullName + " saatinin sahte olduğunu anladı! İtibar -" +
                                    Fakes.SoldFakeReputation + ". Saat artık taklit fiyatında (" + Money.Format(best.MarketValue) + ").";
                return caught;
            }

            customer.Watch = best;
            customer.MarketValue = ValueToday(best); // trend ve kur dahil
            double bestTrend = TrendMultiplier(best.Model);
            if (bestTrend > 1.0) customer.Budget = Money.RoundNice(customer.Budget * bestTrend);

            bool exactFind = story != null && story.WantsModel && bestSimilarity >= 8;
            if (exactFind)
            {
                // Kırdığı saatin tıpatıp aynısı: biraz fazlasını da gözden çıkarır, pek pazarlık etmez.
                willingness += Stories.ExactWillingness;
                customer.Budget = Math.Max(customer.Budget, Money.RoundNice(best.listPrice * 1.05));
                haggler = false;
            }
            else if (story != null && story.WantsModel) willingness += Stories.SimilarWillingness;

            if (customer.Gift && special != null && special.Likes(best.Model)) willingness += 0.06; // tam aradığı hediye
            long list = best.listPrice;
            long reservation = Math.Min(customer.Budget, Money.RoundNice(customer.MarketValue * Margins.Willing(willingness, best.Model)));
            long ceiling = Math.Min(reservation, list); // etiketin üstüne asla çıkmaz

            long offer = list <= reservation && !haggler
                ? list
                : Money.RoundNice(ceiling * rng.NextRange(0.8, 0.95));
            if (offer > ceiling) offer = ceiling;

            var n = NewDeal(customer, rng, offer, ceiling, patience, list);
            string watchName = best.Model.FullName;
            n.Line = Say(n, exactFind ? LineKind.StoryExact : offer == list ? LineKind.BuyerFullPrice : LineKind.BuyerOpening, offer, watchName);
            if (best.FullSetComplete && FullSet.Applies(best.Model) && rng.Chance(0.6)) n.Line = FullSet.BuyerLikesLine(rng) + n.Line;
            if (customer.Gift && story == null) n.Line = Dialogue.GiftOpeningLine(rng) + n.Line;
            if (customer.Celebrity != null) n.Line = rng.Pick(Regulars.CelebrityLines) + " " + n.Line;
            n.Line = RegularGreeting(customer, rng) + n.Line;
            if (tryOn)
            {
                n.TryOn = true;
                n.Thief = thief;
                if (thief) n.Tells.AddRange(Security.RollTells(rng, Security.ThiefTells));
                else if (rng.Chance(Security.HonestTellChance)) n.Tells.AddRange(Security.RollTells(rng, 1));
                n.Line = rng.Pick(Security.TryOnLines);
            }
            return n;
        }

        private ActionResult CloseDeal(Negotiation n, long price)
        {
            if (n.IsTrade) return CloseTrade(n, price);
            if (n.IsService) return CloseService(n, price);
            var customer = n.Customer;
            var watch = customer.Watch;
            var model = watch.Model;
            n.State = DealState.Deal;
            n.FinalPrice = price;

            if (n.PlayerBuys)
            {
                State.money -= price;
                watch.id = State.nextWatchId++;
                watch.purchasePrice = price;
                watch.listPrice = DefaultListPrice(watch); // trendsiz değer üstünden (bugünkü kurla)
                watch.acquiredDay = State.day;
                if (watch.hot) watch.hotNoticeDay = State.day + n.Rng.NextInt(1, 4); // polis birkaç gün içinde ilan eder
                State.inventory.Add(watch);

                State.today.bought++;
                State.today.spent += price;
                State.stats.watchesBought++;
                if (watch.fake) State.stats.fakesBought++;
                // Satıcıya adil fiyat verdiysen adın iyiye çıkar; kazık fiyata alırsan itibar kazanmazsın.
                if (price >= customer.MarketValue * FairPurchaseRatio) AddReputation(1);

                n.Line = Say(n, LineKind.SellerDeal);
                n.ResultText = model.FullName + " " + Money.Format(price) + "'ye alındı ve vitrine kondu.";
            }
            else if (FindWatch(watch.id) == null)
            {
                // Güvenlik: saat bu arada başka yoldan (ör. mezatta) satıldıysa ikinci kez satılamaz.
                n.State = DealState.Left;
                n.FinalPrice = 0;
                n.Line = Say(n, LineKind.BuyerNoMatch);
                n.ResultText = "Baktığı saat artık vitrinde yok, eli boş gitti.";
                Resolve(n);
                NotifyChanged();
                return ActionResult.Success();
            }
            else
            {
                State.money += price;
                State.inventory.RemoveAll(w => w.id == watch.id);
                RecordSold(watch);
                Garnish(price);
                long profit = price - watch.purchasePrice;

                State.today.sold++;
                State.today.revenue += price;
                State.today.profit += profit;
                State.stats.watchesSold++;
                State.stats.totalRevenue += price;
                State.stats.totalProfit += profit;
                if (price > State.stats.bestSale) State.stats.bestSale = price;
                AddReputation(model.Tier >= WatchTier.Premium ? 2 : 1);

                n.Line = Say(n, LineKind.BuyerDeal);
                n.ResultText = model.FullName + " " + Money.Format(price) + "'ye satıldı. Kâr: " + Money.FormatSigned(profit);
            }

            if (customer.Story != null) State.stats.storyDeals++;
            AfterDeal(n, price);

            // Sertifika duvarı, saksı bitkisi gibi eşyalar, kupalar ve ustanın mührü: anlaşmadan sonra fazladan itibar şansı.
            double repChance = Furniture.Total(ActiveShop, FurnitureEffect.Reputation) + TrophyRepChance + SealRepChance;
            if (repChance > 0 && n.Rng.Chance(Math.Min(1.0, repChance)))
            {
                AddReputation(1);
                n.ResultText += " (+1 itibar)";
            }

            Resolve(n);
            NotifyChanged();
            return ActionResult.Success();
        }

        /// <summary>Takas tamam: senin saatin etiketinden satılır, onunki takas değerinden alınır, aradaki para el değiştirir.</summary>
        private ActionResult CloseTrade(Negotiation n, long credit)
        {
            var customer = n.Customer;
            var theirs = customer.Watch;
            var mine = customer.Wants;
            if (mine == null || FindWatch(mine.id) == null)
            {
                // Güvenlik: istediği saat bu arada başka yoldan (ör. mezatta) gittiyse takas olmaz.
                n.State = DealState.Left;
                n.Line = Trades.RejectedLine(n.Rng);
                n.ResultText = "İstediği saat artık vitrinde yok, takas olmadı.";
                Resolve(n);
                NotifyChanged();
                return ActionResult.Success();
            }

            long label = n.TradeLabel;
            long cash = n.TradeCash(credit);
            n.State = DealState.Deal;
            n.FinalPrice = credit;
            State.money += cash;
            Garnish(cash);

            // Senin saatin: etiket fiyatından satıldı.
            State.inventory.RemoveAll(w => w.id == mine.id);
            RecordSold(mine);
            long profit = label - mine.purchasePrice;
            State.today.sold++;
            State.today.revenue += label;
            State.today.profit += profit;
            State.stats.watchesSold++;
            State.stats.totalRevenue += label;
            State.stats.totalProfit += profit;
            if (label > State.stats.bestSale) State.stats.bestSale = label;

            // Onun saati: takas değerinden alındı ve vitrine kondu.
            theirs.id = State.nextWatchId++;
            theirs.purchasePrice = credit;
            theirs.listPrice = DefaultListPrice(theirs);
            theirs.acquiredDay = State.day;
            State.inventory.Add(theirs);
            State.today.bought++;
            State.today.spent += credit;
            State.today.trades++;
            State.stats.watchesBought++;
            State.stats.trades++;
            if (theirs.fake) State.stats.fakesBought++;

            AddReputation(mine.Model.Tier >= WatchTier.Premium ? 2 : 1);
            if (credit >= customer.MarketValue * FairPurchaseRatio) AddReputation(Trades.Reputation);

            n.Line = Trades.DealLine(n.Rng);
            n.ResultText = "Takas: " + mine.Model.FullName + " gitti (" + Money.Format(label) + "), " + theirs.Model.FullName + " geldi (" +
                           Money.Format(credit) + "). " +
                           (cash > 0 ? "Üstüne " + Money.Format(cash) + " aldın. " : cash < 0 ? "Üstüne " + Money.Format(-cash) + " verdin. " : "") +
                           "Satış kârı: " + Money.FormatSigned(profit);

            AfterDeal(n, credit);
            double repChance = Furniture.Total(ActiveShop, FurnitureEffect.Reputation) + TrophyRepChance + SealRepChance;
            if (repChance > 0 && n.Rng.Chance(Math.Min(1.0, repChance)))
            {
                AddReputation(1);
                n.ResultText += " (+1 itibar)";
            }

            Resolve(n);
            NotifyChanged();
            return ActionResult.Success();
        }

        /// <summary>Dükkânın verdiği sabır: eşyalar ve ustanın çay bardağı.</summary>
        private int FurniturePatience(ShopState shop)
        {
            return (int)Math.Round(Furniture.Total(shop, FurnitureEffect.Patience)) + (State.rareTools.Contains("cay_bardagi") ? 1 : 0);
        }

        private ActionResult Walkout(Negotiation n)
        {
            n.State = DealState.Left;
            n.Line = n.IsTrade ? Trades.LeavesLine(n.Rng) : Say(n, n.PlayerBuys ? LineKind.SellerLeaves : LineKind.BuyerLeaves);
            n.ResultText = "Müşterinin sabrı tükendi ve gitti. İtibar -1";
            State.today.walkouts++;
            AddReputation(-1);
            Resolve(n);
            NotifyChanged();
            return ActionResult.Success();
        }

        /// <summary>Müşteriyle iş bitti: sıradaki müşteriye geç (kayıttan dönülse bile aynı müşteri tekrar gelmez).</summary>
        private void Resolve(Negotiation n)
        {
            State.customerIndex = n.Customer.Index + 1;
            if (State.serviceCounter.Count > 0) State.serviceCounter.Clear(); // servis müşterisi de tezgâhtan ayrıldı
            if (n.Customer.Celebrity != null) State.lastCelebrityDay = State.day;
            State.today.customers++;
            State.stats.customersServed++;
        }

        // =====================================================================
        //  Vitrin (envanter) ve fiyatlar
        // =====================================================================

        /// <summary>Etiket fiyatını bir kademe artır (+1) ya da azalt (-1).</summary>
        public ActionResult AdjustListPrice(int watchId, int direction)
        {
            var watch = FindWatch(watchId);
            if (watch == null) return ActionResult.Fail("Saat bulunamadı.");
            long next = watch.listPrice + Math.Sign(direction) * PriceStep(watch);
            return SetListPrice(watchId, Money.RoundNice(next));
        }

        public ActionResult SetListPrice(int watchId, long price)
        {
            var watch = FindWatch(watchId);
            if (watch == null) return ActionResult.Fail("Saat bulunamadı.");

            long min = PriceStep(watch);
            long max = Math.Max(min, watch.MarketValue * 5);
            if (price < min) price = min;
            if (price > max) price = max;
            if (price == watch.listPrice) return ActionResult.Success();

            watch.listPrice = price;
            MarkGuide(Onboarding.Price);
            NotifyChanged();
            return ActionResult.Success();
        }

        /// <summary>Tüm etiketleri piyasa değerinin belli bir katına ayarla (ör. 1.3 = %30 kâr marjı).</summary>
        public ActionResult SetAllListPrices(double markup)
        {
            if (State.inventory.Count == 0) return ActionResult.Fail("Vitrinde saat yok.");
            foreach (var watch in State.inventory)
                watch.listPrice = Math.Max(PriceStep(watch),
                    Money.RoundNice(watch.MarketValue * (watch.KnownFake ? 1.0 : FxMultiplier(watch.Model)) * markup));
            MarkGuide(Onboarding.Price);
            NotifyChanged();
            return ActionResult.Success("Tüm etiketler güncellendi.");
        }

        // =====================================================================
        //  Toptancı
        // =====================================================================

        public ActionResult BuySupplierOffer(int index)
        {
            if (index < 0 || index >= State.supplierOffers.Count) return ActionResult.Fail("Teklif bulunamadı.");
            var offer = State.supplierOffers[index];
            if (offer.sold) return ActionResult.Fail("Bu saat zaten satın alındı.");
            var check = CanBuyWatch(offer.price);
            if (!check.Ok) return check;

            var model = offer.Model;
            State.money -= offer.price;
            offer.sold = true;
            // Toptancı malı sıfır ve kutusundadır ama garanti belgesi yoktur (paralel ithalat).
            var w = new WatchItem
            {
                id = State.nextWatchId++,
                modelId = model.Id,
                condition = (int)WatchCondition.Sifir,
                purchasePrice = offer.price,
                acquiredDay = State.day,
                box = FullSet.Applies(model),
            };
            w.listPrice = DefaultListPrice(w);
            State.inventory.Add(w);
            State.today.bought++;
            State.today.spent += offer.price;
            State.stats.watchesBought++;
            NotifyChanged();
            return ActionResult.Success(model.FullName + " vitrine eklendi.");
        }

        private void GenerateSupplierOffers()
        {
            State.supplierOffers.Clear();
            var rng = Rng.For(State.seed, State.day, SaltSupplier);

            // Toptancı, aktif dükkanın müşteri profiline (ve güvenlik sınırına) uygun saat getirir.
            int maxTier = MaxTradeTier;
            var districtWeights = ActiveDistrict.TierWeights;
            var weights = new int[Catalog.TierCount];
            for (int t = 0; t <= maxTier && t < districtWeights.Length; t++) weights[t] = districtWeights[t];

            for (int i = 0; i < SupplierOfferCount; i++)
            {
                int tier = rng.WeightedIndex(weights);
                var model = rng.Pick(Catalog.ModelsOfTier((WatchTier)tier));
                long price = Money.RoundNice(model.BasePrice * FxMultiplier(model) * rng.NextRange(0.8, 0.92));
                State.supplierOffers.Add(new SupplierOffer { modelId = model.Id, price = price });
            }
        }

        // =====================================================================
        //  Dükkanlar ve geliştirmeler
        // =====================================================================

        public ActionResult BuyUpgrade(UpgradeType type)
        {
            var def = Upgrades.Get(type);
            var shop = ActiveShop;
            int level = shop.Level(type);
            if (level >= def.MaxLevel) return ActionResult.Fail(def.Name + " zaten en üst seviyede.");

            long cost = Upgrades.Cost(type, level, ActiveDistrict);
            if (State.money < cost) return ActionResult.Fail("Yeterli paran yok (" + Money.Format(cost) + ").");

            State.money -= cost;
            State.today.invested += cost;
            shop.upgrades[(int)type] = level + 1;
            NotifyChanged();
            return ActionResult.Success(def.Name + " seviye " + (level + 1) + " oldu!");
        }

        public long FurnitureCost(FurnitureDef def) => Furniture.Cost(def);

        /// <summary>Aktif dükkânın semtindeki mobilyacının sattığı eşyalar (ucuzdan pahalıya).</summary>
        public List<FurnitureDef> FurnitureForSale => Furniture.ForDistrict(ActiveShop.districtId);

        /// <summary>Mobilyacıdaki bir eşyanın bu dükkândaki fiyatı.</summary>
        public long GoodCost(RoomGood good) => RoomGoods.Cost(good, ActiveDistrict);

        /// <summary>Eşya mağazasından aktif dükkâna semte özel eşya al.</summary>
        public ActionResult BuyFurniture(string id) => BuyGood(id);

        /// <summary>
        /// Mobilyacıdan eşya al. Semte özel eşyalar kendi semtinde ve bir kez, diğerleri her semtte satılır. place: kendiliğinden
        /// yerleşsin (dükkân döşeme ekranında oyuncu yerini kendi seçer, yerleşimi SetRoom ile kaydeder).
        /// </summary>
        public ActionResult BuyGood(string id, int color = -1, bool place = true)
        {
            var good = RoomGoods.Get(id);
            if (good == null || good.Fixed) return ActionResult.Fail("Böyle bir eşya yok.");
            var shop = ActiveShop;
            if (shop.Owns(good) >= good.Max)
                return ActionResult.Fail(good.Max == 1 ? good.Name + " bu dükkânda zaten var." : "Aynı eşyadan en çok " + good.Max + " tane konur.");
            if (good.District != null && good.District != shop.districtId)
            {
                var home = Districts.Get(good.District);
                return ActionResult.Fail(good.Name + " sadece " + (home != null ? home.Name : "başka bir semt") + " mobilyacısında satılıyor.");
            }
            long cost = GoodCost(good);
            if (State.money < cost) return ActionResult.Fail("Yeterli paran yok (" + Money.Format(cost) + ").");

            var plan = place ? RoomPlan.Load(shop, HasTrophies) : null;
            State.money -= cost;
            State.today.invested += cost;
            (good.District != null ? shop.furniture : shop.goods).Add(id);
            bool placed = true;
            if (plan != null)
            {
                placed = plan.Put(good, color) != null;
                shop.room = plan.Write();
            }
            NotifyChanged();
            return ActionResult.Success(placed ? good.Name + " dükkâna yerleşti!" : good.Name + " alındı. Odada yer yok, depoda bekliyor.");
        }

        /// <summary>Kazanılmış kupa var mı (duvarda kupa rafı durur)?</summary>
        public bool HasTrophies => State.trophies.Count > 0;

        /// <summary>Aktif dükkânın yerleşimini kaydeder.</summary>
        public void SetRoom(RoomPlan plan)
        {
            ActiveShop.room = plan.Write();
            NotifyChanged();
        }

        public long CampaignCost(CampaignDef def) => Campaigns.Cost(def, ActiveDistrict);

        /// <summary>Reklam şirketinden bugüne özel kampanya al (sadece sabah, günde bir tane).</summary>
        public ActionResult BuyCampaign(string id)
        {
            var def = Campaigns.Get(id);
            if (def == null) return ActionResult.Fail("Böyle bir kampanya yok.");
            if (Phase != DayPhase.Morning) return ActionResult.Fail("Kampanya ancak sabah, dükkân açılmadan yapılabilir.");
            if (CampaignBoughtToday) return ActionResult.Fail("Bugün zaten bir kampanya yaptın.");

            long cost = CampaignCost(def);
            if (State.money < cost) return ActionResult.Fail("Yeterli paran yok (" + Money.Format(cost) + ").");

            State.money -= cost;
            State.today.invested += cost;
            State.campaignDay = State.day;
            State.campaignId = def.Id;
            State.campaignDistrict = ActiveShop.districtId;
            NotifyChanged();
            return ActionResult.Success(def.Name + " hazır: bugün +" + def.Customers + " müşteri bekleniyor!");
        }

        /// <summary>Bugün hangi dükkanda çalışacağını seç (sadece sabah).</summary>
        public ActionResult SwitchActiveShop(int shopIndex)
        {
            if (shopIndex < 0 || shopIndex >= State.shops.Count) return ActionResult.Fail("Böyle bir dükkan yok.");
            if (shopIndex == State.activeShop) return ActionResult.Success();
            if (Phase != DayPhase.Morning) return ActionResult.Fail("Dükkan değiştirmek için sabahı beklemelisin.");

            // Her dükkânın kendi vitrini var: tezgâhtaki saatler eski dükkânda kalır, yeni dükkânın saatleri tezgâha gelir.
            var old = ActiveShop;
            var target = State.shops[shopIndex];
            old.stock = State.inventory;
            State.activeShop = shopIndex;
            State.inventory = target.stock ?? new List<WatchItem>();
            target.stock = new List<WatchItem>();
            // Toptancı ve mezat o günün dükkânına (semtin müşterilerine) göre mal getirir.
            if (!State.supplierOffers.Exists(o => o.sold)) GenerateSupplierOffers();
            if (_auction == null && !State.auctionLots.Exists(l => l.Done))
            {
                State.auctionDay = 0;
                EnsureAuctionLots();
            }
            NotifyChanged();
            string message = "Bugün " + ActiveDistrict.Name + " dükkânındasın. " +
                             (State.inventory.Count == 0
                                 ? "Vitrin bomboş: toptancıdan mal al ya da başka dükkândan saat getirt."
                                 : "Vitrinde " + State.inventory.Count + " saat var.") +
                             (old.stock.Count > 0 ? " " + old.District.Name + " vitrinindeki " + old.stock.Count + " saat orada kaldı." : "");
            if (State.inventory.Count > DisplayCapacity)
                message += " Bu dükkânın vitrini taşıyor, önce saat satmalısın.";
            return ActionResult.Success(message);
        }

        // =====================================================================
        //  Geliştirici kısayolları (sadece Editor / Development build menüsünde)
        // =====================================================================

        public void DebugAddMoney(long amount)
        {
            State.money += amount;
            NotifyChanged();
        }

        public void DebugAddReputation(int amount)
        {
            AddReputation(amount);
            NotifyChanged();
        }

        /// <summary>Test: vitrindeki en ucuz saati bir yankesici kapıp kaçar (gerçek kovalamaca, sonuçlarıyla).</summary>
        public ActionResult DebugStartChase()
        {
            if (State.chaseWatch != null) return ActionResult.Fail("Zaten bir yankesici kovalanıyor.");
            WatchItem watch = null;
            foreach (var w in State.inventory)
                if (watch == null || w.MarketValue < watch.MarketValue) watch = w;
            if (watch == null) return ActionResult.Fail("Vitrinde saat yok, yankesici çalacak bir şey bulamadı.");
            State.inventory.Remove(watch);
            State.chaseWatch = watch;
            NotifyChanged();
            return ActionResult.Success("Yankesici " + watch.Model.FullName + " ile kaçıyor!");
        }

        /// <summary>Test: dükkânın kirini ayarla (temizlik oyununu ve kir görünümünü denemek için).</summary>
        public void DebugSetDirt(int dirt)
        {
            ActiveShop.dirt = Property.ClampDirt(dirt);
            NotifyChanged();
        }

        // =====================================================================

        private const int StartingWatches = 3;

        /// <summary>Başlangıç vitrini: her oyunda farklı 3 markasız saat (tohuma göre).</summary>
        private void GiveStartingStock()
        {
            var rng = Rng.For(State.seed, 0, SaltStartingStock);
            var pool = new List<WatchModel>(Catalog.ModelsOfTier(WatchTier.Markasiz));
            for (int n = 0; n < StartingWatches && pool.Count > 0; n++)
            {
                int k = rng.NextInt(0, pool.Count);
                var model = pool[k];
                pool.RemoveAt(k);
                string id = model.Id;
                var condition = rng.Chance(0.5) ? WatchCondition.Iyi : WatchCondition.CokIyi;
                long value = Catalog.MarketValue(model, condition);
                State.inventory.Add(new WatchItem
                {
                    id = State.nextWatchId++,
                    modelId = id,
                    condition = (int)condition,
                    purchasePrice = Money.RoundNice(value * 0.6),
                    listPrice = Money.RoundNice(value * DefaultMarkup),
                    acquiredDay = 1,
                });
            }
        }

        /// <summary>0 (markasız) ... 1 (lüks ve ultra lüks): müşterinin piyasa bilgisi; pazarlık marjını daraltır.</summary>
        private static double MarketKnowledge(WatchTier tier)
        {
            return Math.Min(1.0, (double)tier / (int)WatchTier.Luks);
        }

        private static double Lerp(double a, double b, double t)
        {
            return a + (b - a) * t;
        }

        private void ResetTodayReport()
        {
            State.today = new DayReport
            {
                day = State.day,
                moneyStart = State.money,
                reputationStart = State.reputation,
            };
        }

        private void AddReputation(int delta)
        {
            State.reputation = Math.Max(0, State.reputation + delta);
        }

        private void NotifyChanged()
        {
            CheckAchievements();
            Changed?.Invoke();
        }

        private static int RegularPatience(Customer c) =>
            c.LikesYou ? Regulars.GoodPatience : c.HatesYou ? -Regulars.BadPatience : 0;

        /// <summary>Hatırlayan müşterinin selamı (yoksa boş).</summary>
        private static string RegularGreeting(Customer c, Rng rng)
        {
            if (c.LikesYou) return rng.Pick(Regulars.GoodReturnLines) + " ";
            if (c.HatesYou) return rng.Pick(Regulars.BadReturnLines) + " ";
            return "";
        }
    }
}
