using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    // Bu dosyadaki sınıflar kayıt dosyasına (JSON) yazılır.
    // Unity'nin JsonUtility'si yalnızca public alanları (field) kaydeder; property'ler kaydedilmez.
    // Alan eklemek güvenlidir; eski kayıtlarda yeni alan varsayılan değeriyle gelir (bkz. Normalize).

    public enum DayPhase
    {
        Morning = 0, // dükkan kapalı: hazırlık, alışveriş, geliştirme
        Open = 1,    // müşteriler geliyor
        Evening = 2, // gün sonu raporu
    }

    /// <summary>Envanterdeki (vitrindeki) tek bir saat.</summary>
    [Serializable]
    public class WatchItem
    {
        public int id;
        public string modelId;
        public int condition;       // WatchCondition
        public long purchasePrice;  // kaça aldın
        public long listPrice;      // etiket fiyatı
        public int acquiredDay;
        public int defects;         // WatchDefect bayrakları (kirli, çizik, eski kayış, bozuk)
        public int craft;           // bakımda gösterilen ustalık: değere yüzde bonus (en fazla Repairs.MaxCraft)
        public string serial;       // arka kapaktaki seri numarası (boşsa kimlikten türetilir)
        public bool fake;           // taklit mi (oyuncu bilmez!)
        public int fakeTells;       // taklidi ele veren izler (FakeTell)
        public bool fakeKnown;      // sahte olduğu ortaya çıktı
        public bool verified;       // ekspertizden orijinal belgesi aldı

        public WatchModel Model => Catalog.Get(modelId);
        public WatchCondition Condition => (WatchCondition)condition;
        /// <summary>Görünen piyasa değeri (sahteliği ortaya çıkmamış taklitte orijinal sanılan değer).</summary>
        public long MarketValue => fake && fakeKnown ? Fakes.FakeValue(Model) : ApparentValue;
        /// <summary>Gerçek değer (taklitte taklit fiyatı).</summary>
        public long TrueValue => fake ? Fakes.FakeValue(Model) : ApparentValue;
        private long ApparentValue => Repairs.WithCraft(Catalog.MarketValue(Model, Condition, defects), craft);
        public bool KnownFake => fake && fakeKnown;
        public bool HasDefect(WatchDefect d) => Repairs.Has(defects, d);
        public bool IsBroken => HasDefect(WatchDefect.Bozuk);
    }

    /// <summary>Sahip olunan bir dükkan (şube).</summary>
    [Serializable]
    public class ShopState
    {
        public string districtId;
        public int[] upgrades = new int[Upgrades.Count];
        public List<string> furniture = new List<string>(); // eşya mağazasından alınanlar (FurnitureDef.Id)
        public int openedDay;

        public District District => Districts.Get(districtId);

        public int Level(UpgradeType type)
        {
            int i = (int)type;
            return upgrades != null && i < upgrades.Length ? upgrades[i] : 0;
        }

        public bool HasFurniture(string id) => furniture != null && furniture.Contains(id);

        public int TotalLevels
        {
            get
            {
                int sum = 0;
                if (upgrades != null)
                    foreach (int l in upgrades) sum += l;
                return sum;
            }
        }

        public void Normalize()
        {
            if (upgrades == null || upgrades.Length != Upgrades.Count)
            {
                var fixedLevels = new int[Upgrades.Count];
                if (upgrades != null)
                    Array.Copy(upgrades, fixedLevels, Math.Min(upgrades.Length, fixedLevels.Length));
                upgrades = fixedLevels;
            }
            for (int i = 0; i < upgrades.Length; i++)
            {
                int max = Upgrades.All[i].MaxLevel;
                if (upgrades[i] < 0) upgrades[i] = 0;
                if (upgrades[i] > max) upgrades[i] = max;
            }

            // Lüks semtlerde güvenlik hazır gelir.
            var district = District;
            int security = (int)UpgradeType.Guvenlik;
            if (district != null && security < upgrades.Length && upgrades[security] < district.BuiltInSecurity)
                upgrades[security] = Math.Min(district.BuiltInSecurity, Upgrades.All[security].MaxLevel);

            if (furniture == null) furniture = new List<string>();
            var seen = new HashSet<string>();
            furniture.RemoveAll(id => id == null || Furniture.Get(id) == null || !seen.Add(id));
        }

        /// <summary>
        /// Sürüm 2 kaydı: vitrin 4 saatle başlayıp her seviyede +2 artıyordu; şimdi 6 ile başlayıp +1 artıyor.
        /// Seviye, kapasite azalmayacak şekilde yeniden hesaplanır.
        /// </summary>
        public void MigrateFromVersion2()
        {
            if (upgrades == null || upgrades.Length == 0) return;
            int level = upgrades[(int)UpgradeType.Vitrin];
            int oldCapacity = 4 + 2 * level;
            int needed = Math.Max(level, oldCapacity - Upgrades.BaseDisplayCapacity);
            upgrades[(int)UpgradeType.Vitrin] = Math.Min(needed, Upgrades.Get(UpgradeType.Vitrin).MaxLevel);
        }

        /// <summary>
        /// Sürüm 1 kaydı: geliştirmeler [Vitrin, Dekorasyon, Reklam, Güvenlik] sırasındaydı. Dekorasyon kalktı;
        /// diğerleri yeni yerlerine taşınır, Dekorasyon'a ödenen para geri verilir.
        /// </summary>
        public long MigrateFromVersion1()
        {
            if (upgrades == null || upgrades.Length != 4) return 0;
            int decor = Math.Max(0, Math.Min(upgrades[1], Upgrades.LegacyDecorCosts.Length));
            upgrades = new[] { upgrades[0], upgrades[2], upgrades[3] };

            var district = District;
            double multiplier = district != null ? district.UpgradeCostMultiplier : 1.0;
            long refund = 0;
            for (int i = 0; i < decor; i++) refund += Money.RoundNice(Upgrades.LegacyDecorCosts[i] * multiplier);
            return refund;
        }
    }

    /// <summary>Toptancının o günkü bir teklifi.</summary>
    [Serializable]
    public class SupplierOffer
    {
        public string modelId;
        public long price;
        public bool sold;

        public WatchModel Model => Catalog.Get(modelId);
    }

    /// <summary>Bir günün özeti (gün sonu raporu).</summary>
    [Serializable]
    public class DayReport
    {
        public int day;
        public int customers;
        public int sold;
        public long revenue;
        public long profit;
        public int bought;
        public long spent;
        public long invested;      // geliştirme + yeni dükkan
        public int missedBuyers;   // aradığını bulamayan alıcı
        public int walkouts;       // pazarlıkta sabrı tükenip giden
        public long rent;
        public long branchIncome;
        public long moneyStart;
        public long moneyEnd;
        public int reputationStart;
        public int reputationEnd;
        public long repairs;        // temizlik, polisaj, tamir masrafı
        public long bank;           // bankayla nakit akışı (+ kredi çekme / para çekme, - ödeme / yatırma)
        public long interestPaid;   // krediye işleyen faiz (borca eklenir, kasadan çıkmaz)
        public long interestEarned; // mevduata işleyen faiz (hesaba eklenir)

        public DayReport Clone()
        {
            return (DayReport)MemberwiseClone();
        }
    }

    /// <summary>Sosyal medyada paylaşılan bir gönderi.</summary>
    [Serializable]
    public class SocialPost
    {
        public int day;
        public string modelId;
        public int condition;
        public int defects;
        public int likes;
        public int gained;  // kazanılan takipçi
        public string caption;
        public bool revealed; // beğeniler belli oldu mu (ertesi sabah; takipçiler o zaman eklenir)
        public bool seen;     // oyuncu sonucu telefonda gördü mü
    }

    /// <summary>Canlı mezatta bugün açık artırmaya çıkan bir saat.</summary>
    [Serializable]
    public class AuctionLot
    {
        public string modelId;
        public int condition;
        public int defects;
        public long startPrice;
        public int seller;       // satıcı rumuzu (Auctions.Nicknames indeksi)
        public int result;       // 0: bekliyor, 1: sen aldın, 2: başkası aldı
        public long finalPrice;
        public string winner;
        public int box;          // MysteryBoxes: 0 saat, 1 saatçi çekmecesi, 2 miras kutusu
        public int boxTier;      // kutunun sınıfı (semtin en yüksek saat sınıfı)
        public int boxSeed;      // içeriği belirleyen tohum

        public bool IsBox => box != MysteryBoxes.None;
        public WatchModel Model => IsBox ? null : Catalog.Get(modelId);
        public WatchCondition Condition => (WatchCondition)condition;

        /// <summary>Saatin piyasa değeri; kutuda tahmini (ortalama) değer.</summary>
        public long MarketValue => IsBox ? MysteryBoxes.Estimate(box, boxTier) : Catalog.MarketValue(Model, Condition, defects);

        /// <summary>Listede görünen ad.</summary>
        public string Title => IsBox ? MysteryBoxes.Name(box) : Model?.FullName ?? "";
        public bool Done => result != 0;
    }

    [Serializable]
    public class LifetimeStats
    {
        public int watchesSold;
        public int watchesBought;
        public int customersServed;
        public long totalRevenue;
        public long totalProfit;
        public long bestSale;
        public int fakesCaught;    // yakalanan sahteciler
        public int fakesBought;    // fark etmeden alınan taklitler
    }

    /// <summary>Oyunun kaydedilen tüm durumu.</summary>
    [Serializable]
    public class GameState
    {
        public const int CurrentVersion = 6;

        public int saveVersion = CurrentVersion;
        public int seed;
        public int day = 1;
        public long money;
        public int reputation;
        public int nextWatchId = 1;

        public int phase;            // DayPhase
        public int activeShop;       // shops listesindeki indeks
        public int customersToday;
        public int customerIndex;    // bugün işi biten müşteri sayısı

        public int campaignDay;          // reklam kampanyasının geçerli olduğu gün (0: yok)
        public string campaignId;        // Campaigns kimliği
        public string campaignDistrict;  // kampanyanın yapıldığı dükkân (semt kimliği)

        public List<WatchItem> inventory = new List<WatchItem>();
        public List<ShopState> shops = new List<ShopState>();
        public List<SupplierOffer> supplierOffers = new List<SupplierOffer>();

        // Telefon: sosyal medya
        public int followers;
        public int lastPostDay;          // en son gönderi günü (günde bir gönderi)
        public List<SocialPost> posts = new List<SocialPost>();
        public List<string> tools = new List<string>(); // alınan atölye aletleri (ToolDef.Id)
        public List<TrendState> trends = new List<TrendState>(); // Saatgram gündemi: kategori fiyat artışları
        public List<CollectorOrder> orders = new List<CollectorOrder>(); // koleksiyoner siparişleri (son birkaçı)
        public int[] supplies;           // atölye malzemesi stoku: Repairs.SupplySlot(kusur, kalite) -> adet

        // Telefon: banka
        public long bankDebt;            // kredi borcu
        public long bankSavings;         // vadeli hesap

        // Telefon: canlı mezat
        public int auctionDay;           // auctionLots hangi günün
        public List<AuctionLot> auctionLots = new List<AuctionLot>();
        public int lastAuctionSellDay;   // mezatta en son saat satılan gün (günde bir)

        public DayReport today = new DayReport();
        public DayReport lastReport = new DayReport(); // day == 0 ise henüz yok
        public LifetimeStats stats = new LifetimeStats();

        /// <summary>Eksik/bozuk alanları düzeltir (eski kayıtlar ve elle oynanmış dosyalar için).</summary>
        public void Normalize()
        {
            if (day < 1) day = 1;
            if (phase < (int)DayPhase.Morning || phase > (int)DayPhase.Evening) phase = (int)DayPhase.Morning;

            if (inventory == null) inventory = new List<WatchItem>();
            foreach (var w in inventory) if (w != null) w.modelId = Catalog.UpgradeId(w.modelId);
            inventory.RemoveAll(w => w == null || Catalog.Get(w.modelId) == null);

            if (shops == null) shops = new List<ShopState>();
            shops.RemoveAll(s => s == null || Districts.Get(s.districtId) == null);
            if (shops.Count == 0) shops.Add(new ShopState { districtId = Districts.StartId, openedDay = day });
            if (saveVersion < 2)
                foreach (var shop in shops) money += shop.MigrateFromVersion1();
            if (saveVersion < 3)
                foreach (var shop in shops) shop.MigrateFromVersion2();
            foreach (var shop in shops) shop.Normalize();
            if (activeShop < 0 || activeShop >= shops.Count) activeShop = 0;

            if (supplierOffers == null) supplierOffers = new List<SupplierOffer>();
            foreach (var o in supplierOffers) if (o != null) o.modelId = Catalog.UpgradeId(o.modelId);
            supplierOffers.RemoveAll(o => o == null || Catalog.Get(o.modelId) == null);

            foreach (var w in inventory) w.defects &= Repairs.AllMask;
            if (followers < 0) followers = 0;
            if (posts == null) posts = new List<SocialPost>();
            foreach (var p in posts) if (p != null) p.modelId = Catalog.UpgradeId(p.modelId);
            posts.RemoveAll(p => p == null || Catalog.Get(p.modelId) == null);
            if (tools == null) tools = new List<string>();
            tools.RemoveAll(t => Repairs.GetTool(t) == null);
            if (saveVersion < 5) // eski sürümde bütün bakımlar açıktı: itibarı yetenlere aletleri hediye
                foreach (var t in Repairs.Tools)
                    if (reputation >= t.MinReputation && !tools.Contains(t.Id)) tools.Add(t.Id);
            if (supplies == null || supplies.Length != Repairs.SupplySlots)
            {
                var old = supplies;
                supplies = new int[Repairs.SupplySlots];
                if (old != null) Array.Copy(old, supplies, Math.Min(old.Length, supplies.Length));
            }
            for (int i = 0; i < supplies.Length; i++) if (supplies[i] < 0) supplies[i] = 0;
            if (saveVersion < 6) Repairs.GiveStarterSupplies(supplies);
            if (saveVersion < 4) // eski sürümde takipçiler paylaşınca hemen eklenirdi
                foreach (var p in posts) p.revealed = p.seen = true;
            if (orders == null) orders = new List<CollectorOrder>();
            orders.RemoveAll(o => o == null || o.category < 0 || o.category >= Trends.CategoryCount);
            if (orders.Count > 10) orders.RemoveRange(0, orders.Count - 10);
            if (trends == null) trends = new List<TrendState>();
            trends.RemoveAll(t => t == null || t.category < 0 || t.category >= Trends.CategoryCount || t.endDay < day - 3);
            if (bankDebt < 0) bankDebt = 0;
            if (bankSavings < 0) bankSavings = 0;
            if (auctionLots == null) auctionLots = new List<AuctionLot>();
            foreach (var l in auctionLots) if (l != null && !l.IsBox) l.modelId = Catalog.UpgradeId(l.modelId);
            auctionLots.RemoveAll(l => l == null || (l.IsBox ? l.box > MysteryBoxes.Heirloom : Catalog.Get(l.modelId) == null));

            if (today == null) today = new DayReport { day = day, moneyStart = money, reputationStart = reputation };
            if (lastReport == null) lastReport = new DayReport();
            if (stats == null) stats = new LifetimeStats();

            if (customersToday < 0) customersToday = 0;
            if (customerIndex < 0) customerIndex = 0;

            int maxId = 0;
            foreach (var w in inventory) maxId = Math.Max(maxId, w.id);
            if (nextWatchId <= maxId) nextWatchId = maxId + 1;

            saveVersion = CurrentVersion;
        }
    }
}
