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
        public bool hot;            // çalıntı mal (satıcı çalıntı getirmiş; oyuncu bilmez)
        public int hotNoticeDay;    // polisin kayıp mal ilanını yayınladığı gün (0: yok)
        public bool insured;        // Zaman Bank'ta sigortalı (bir kerelik prim: piyasa değerinin %10'u)
        public bool box;            // orijinal kutusu var (markalı saatte değere ek, bkz. FullSet)
        public bool papers;         // garanti belgesi var (kutuyla birlikte "tam takım")
        public int fame;            // ünü: dizide kullanıldı, ünlü birinin saatiydi... değere yüzde ek (en fazla MaxFame)
        public string fameNote;     // neden ünlü ("Akrep ile Yelkovan dizisi")

        public const int MaxFame = 40;

        public WatchModel Model => Catalog.Get(modelId);
        public WatchCondition Condition => (WatchCondition)condition;
        /// <summary>Görünen piyasa değeri (sahteliği ortaya çıkmamış taklitte orijinal sanılan değer).</summary>
        public long MarketValue => fake && fakeKnown ? Fakes.FakeValue(Model) : ApparentValue;
        /// <summary>Gerçek değer (taklitte taklit fiyatı).</summary>
        public long TrueValue => fake ? Fakes.FakeValue(Model) : ApparentValue;
        private long ApparentValue => WithFame(FullSet.Apply(Repairs.WithCraft(Catalog.MarketValue(Model, Condition, defects), craft), Model, box, papers), fame);
        /// <summary>Tüm kusurları giderilince (bakımdan sonra) değeri.</summary>
        public long RepairedValue => WithFame(FullSet.Apply(Repairs.WithCraft(Catalog.MarketValue(Model, Condition), craft), Model, box, papers), fame);

        /// <summary>Ünlü saatin değeri (fame yüzde ek).</summary>
        public static long WithFame(long value, int fame) =>
            fame <= 0 ? value : Money.RoundNice(value * (1.0 + Math.Min(MaxFame, fame) / 100.0));
        /// <summary>Kutu ve belgesi tam mı?</summary>
        public bool FullSetComplete => box && papers;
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
        public int wall;            // görünüş: duvar (Looks.Options sırası, semte göre)
        public int floor;           // görünüş: zemin
        public int counter;         // görünüş: tezgâh (0: semtin kendi tezgâhı)
        public int glass;           // görünüş: vitrin camı (Looks.Glasses)
        public int sign;            // görünüş: tabela (Looks.Signs)
        public List<string> looks = new List<string>();  // parası ödenmiş görünüşler (Looks.Keep)
        public List<string> goods = new List<string>();  // her semtte satılan mobilyalardan alınanlar (RoomGood.Id, aynısından birkaç tane olabilir)
        public string room;         // yerleşim (RoomPlan.Write); boşsa eşyalar kendiliğinden dizilir
        public string name;         // dükkânın adı (tabelada yazar; boşsa "SAATÇİ")

        // Sarı Site: kira / mülk
        public bool owned;          // dükkân senin malın (kira yok, tahliye yok)
        public long weeklyRent;     // haftalık kira (pazar akşamı ödenir)
        public long deposit;        // ev sahibindeki depozito (ayrılınca geri gelir)
        public int leaseDay;        // kiraya başladığın gün
        public string landlord;     // ev sahibinin adı
        public long hikeRent;       // ev sahibinin istediği yeni kira (0: istek yok)
        public int evictionDay;     // tahliye günü (0: ihtar yok)
        public int dirt;            // kirlilik 0..100
        public string parkedCar;    // kapının önüne park edilen araba (CarDef.Id; yoksa boş)

        /// <summary>
        /// Bu dükkânın vitrinindeki saatler. Bugün çalıştığın dükkânın saatleri GameState.inventory'de durur (bu liste o
        /// sırada boştur); başka dükkâna geçince yer değiştirirler. Şubede tezgâhtar bu saatleri satar.
        /// </summary>
        public List<WatchItem> stock = new List<WatchItem>();

        // Şube: dün ne oldu
        public int branchDay;
        public int branchCustomers;
        public long branchProfit;      // gerçekleşen kâr (satılan saatlerin alış fiyatı düşülür; stok alımı kâr sayılmaz)
        public string branchNote;      // tezgâhtarın hatası (varsa)
        public int branchSold;         // satılan saat
        public int branchBought;       // alınan saat
        public int branchRepaired;     // giderilen kusur
        public long branchCash;        // kasaya net giren (satış + usta parası - alış - tamir)
        public long branchAvg;         // günlük kârın yürüyen ortalaması (tahmin için)
        public int branchDays;         // tezgâhtarla açık geçen gün sayısı
        public List<string> branchLog = new List<string>(); // dün şubede olanlar (Sarı Site'de gösterilir)

        public District District => Districts.Get(districtId);

        public int Level(UpgradeType type)
        {
            int i = (int)type;
            return upgrades != null && i < upgrades.Length ? upgrades[i] : 0;
        }

        public bool HasFurniture(string id) => furniture != null && furniture.Contains(id);

        /// <summary>Bu eşyadan kaç tane var (odada ya da depoda)?</summary>
        public int Owns(RoomGood good)
        {
            if (good.Fixed) return 1;
            if (good.District != null) return HasFurniture(good.Id) ? 1 : 0;
            int n = 0;
            if (goods != null) foreach (string id in goods) if (id == good.Id) n++;
            return n;
        }

        [NonSerialized] private RoomPlan _plan;
        [NonSerialized] private string _planRoom;
        [NonSerialized] private int _planCount;

        /// <summary>Yerleşimin (köşeler, şıklık) bu etkiye katkısı.</summary>
        public double RoomBonus(FurnitureEffect effect)
        {
            int count = (furniture?.Count ?? 0) * 1000 + (goods?.Count ?? 0);
            if (count == 0) return 0;
            if (_plan == null || _planCount != count || _planRoom != room)
            {
                _plan = RoomPlan.Load(this);
                _planRoom = room;
                _planCount = count;
            }
            return _plan.Bonus(effect);
        }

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

            if (looks == null) looks = new List<string>();
            foreach (var part in Looks.Parts)
            {
                Looks.Select(this, part, Looks.Selected(this, part)); // geçersiz seçim düzelir
                Looks.Keep(this, part, Looks.Selected(this, part));
            }
            name = ShopNames.Clean(name);
            if (furniture == null) furniture = new List<string>();
            if (stock == null) stock = new List<WatchItem>();
            GameState.NormalizeWatches(stock);
            if (branchLog == null) branchLog = new List<string>();
            dirt = Property.ClampDirt(dirt);
            if (!owned && weeklyRent <= 0 && district != null) weeklyRent = Property.BaseWeeklyRent(district);
            if (owned) { weeklyRent = 0; hikeRent = 0; evictionDay = 0; }
            if (hikeRent < 0) hikeRent = 0;
            if (deposit < 0) deposit = 0;
            if (string.IsNullOrEmpty(landlord)) landlord = "Hacı Rıza";
            var seen = new HashSet<string>();
            furniture.RemoveAll(id => id == null || Furniture.Get(id) == null || !seen.Add(id));
            if (goods == null) goods = new List<string>();
            var copies = new Dictionary<string, int>();
            goods.RemoveAll(id =>
            {
                var good = id == null ? null : RoomGoods.Get(id);
                if (good == null || good.Price <= 0) return true;
                copies[id] = (copies.TryGetValue(id, out int n) ? n : 0) + 1;
                return copies[id] > good.Max;
            });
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
        public int trades;         // yapılan takaslar (satılan ve alınan saatler yukarıda da sayılır)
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
        public long other;          // diğer nakit akışı: sigorta, hediye kutusu, ödül, ceza, yarışma (+/-)
        public long stolen;         // çalınan saatlerin değeri (bilgi; kasadan çıkmaz)
        public long wages;          // eleman maaşları
        public long collection;     // koleksiyon ziyaretçilerinin bilet geliri
        public long rescued;        // kasa eksiye düşünce vadeli hesaptan kendiliğinden çekilen para
        public long garnished;      // haciz sonrası satışlardan bankanın kestiği (bank kalemine de yazılır)
        public long seized;         // hacizde alınan saatlerin borçtan düşülen değeri (bilgi; kasadan çıkmaz)
        public long service;        // servis tezgâhı: teslim edilen saatlerin ücreti (bahşiş dahil)
        public int serviceIn;       // bugün bakıma bırakılan saat
        public int serviceOut;      // bugün teslim edilen saat
        public int crafted;         // atölyede / fabrikada bu gece yapılan saat
        public long tower;          // saat kulesine harcanan (bilgi; other'a da yazılır)
        public long craftCost;      // bugün verilen işlerin parça + işçilik bedeli (bilgi; spent ve other'a da yazılır)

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
        public int scene;     // PostScene: fotoğrafın çekildiği yer
        public string extras; // tepside yanındaki saatler (model kimlikleri, virgülle)
        public bool revealed; // beğeniler belli oldu mu (ertesi sabah; takipçiler o zaman eklenir)
        public bool seen;     // oyuncu sonucu telefonda gördü mü
        public int watchId;   // paylaşılan saat (mesajla satın almak isteyen olursa hangisi olduğu bilinsin)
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
        public int box;          // MysteryBoxes: 0 saat, 1 çekmece, 2 miras, 3 kargo paleti, 4 koleksiyoner sandığı, 5 kasa
        public int boxTier;      // kutunun sınıfı (semtin en yüksek saat sınıfı)
        public int boxSeed;      // içeriği belirleyen tohum
        public int stolenId;     // senden çalınan saat geri satışa çıktıysa StolenWatch.id (0: değil)
        public bool heirloom;    // dedenin kayıp saati
        public bool fullBox;     // mezat salonu: orijinal kutusu var
        public bool papers;      // mezat salonu: garanti belgesi var
        public int fame;         // mezat salonu: ünlü birinin saati (değere yüzde ek)
        public string story;     // mezat salonu: saatin hikâyesi

        public bool IsBox => box != MysteryBoxes.None;
        public WatchModel Model => IsBox ? null : Catalog.Get(modelId);
        public WatchCondition Condition => (WatchCondition)condition;

        /// <summary>Saatin piyasa değeri; kutuda tahmini (ortalama) değer.</summary>
        public long MarketValue => IsBox ? MysteryBoxes.Estimate(box, boxTier)
            : WatchItem.WithFame(FullSet.Value(Model, Condition, defects, fullBox, papers), fame);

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
        public int thievesCaught;  // yakalanan / kovulan hırsızlar
        public int robberies;      // yaşanan soygunlar (gece + yankesici)
        public int giftWraps;      // yapılan hediye paketleri
        public int ordersDelivered;
        public int celebrityPhotos;
        public int perfectRepairs;
        public int gemsFound;      // bit pazarından çıkan değerli saatler
        public int policeTurnIns;  // polise teslim edilen çalıntı saatler
        public int regularsServed; // geri gelen müşterilerle yapılan anlaşmalar
        public int trades;         // yapılan takaslar
        public int fullSetsSold;   // kutusu ve belgesi tam satılan markalı saatler
        public int dealerOrders;   // bayiden teslim alınan siparişler
        public int collected;      // koleksiyona konan saatler
        public int pitchesWon;     // ikna edilen kararsız müşteriler
        public int storyDeals;     // hikâyeli müşterilerle yapılan anlaşmalar
        public int servicesTaken;  // servis tezgâhında bakıma alınan saatler
        public int servicesDone;   // zamanında ya da geç, ücreti alınıp teslim edilen saatler
        public long serviceIncome; // servis ücretlerinin toplamı
        public int serviceUpsells; // servisten sonra yeni saate bakmaya razı olan müşteriler
        public int socialSales;    // Saatgram'da mesajla satılan saatler
        public int socialBuys;     // Saatgram'da mesajla alınan saatler
        public int filmRentals;    // film setine kiralanan saatler
        public int filmHits;       // kiraladığın saatle tutan diziler
        public int bulkDelivered;  // teslim edilen toplu siparişler
        public int hallWins;       // mezat salonunda kazanılan saatler
        public int oddVisits;      // uğrayan deli müşteriler
        public int knocksOpened;   // gece çalınca açılan kapılar
        /// <summary>Yapılan bakım sayıları (Repairs.KindIndex sırasıyla: temizlik, pasta-polisaj, kayış, tamir). Aletleri açar.</summary>
        public int[] repairsDone = new int[Repairs.SupplyKinds];
    }

    /// <summary>Senden çalınan bir saat. Bazen birkaç gün sonra mezatta çıkar.</summary>
    [Serializable]
    public class StolenWatch
    {
        public int id;
        public WatchItem watch;
        public int day;
        public int auctionDay;    // mezatta çıkacağı gün (0: çıkmayacak)
        public bool pickpocket;   // gündüz yankesici mi aldı
        public int result;        // 0: kayıp, 1: geri alındı, 2: başkası aldı
    }

    /// <summary>Sabah izlenen güvenlik kamerası kaydı: gece hırsızın girdiği an ve neler aldığı.</summary>
    [Serializable]
    public class RobberyReport
    {
        public int day;
        public string shop;                                       // soyulan dükkânın semti
        public int minute;                                        // gece yarısından sonra kaçıncı dakika (01:00-04:59)
        public List<WatchItem> taken = new List<WatchItem>();     // çalınan saatler
        public List<int> leftIds = new List<int>();               // tezgâhta kalan (dokunulmayan) saatler
        public long value;
        public long insurance;
        public int safeSaved;                                     // kasada kurtulan saat sayısı
        public int camera;                                        // o geceki güvenlik seviyesi (0: kamera yok)
        public int clue;                                          // kayıtta görülen ipucu (Security.FootageClues)
        public bool seen;                                         // oyuncu kaydı izledi mi

        public string TimeText => (minute / 60).ToString("00") + ":" + (minute % 60).ToString("00");
        public bool EmptyHanded => taken == null || taken.Count == 0;
    }

    /// <summary>Sabah duvardaki notta / telefonda gösterilen haber (gece soygunu, polis baskını, basın...).</summary>
    [Serializable]
    public class NewsItem
    {
        public int day;
        public string title;
        public string body;
        public bool bad;
        public string icon;
    }

    /// <summary>Gazetedeki bir haber: art arda günlerde tekrarlanan aynı haberler birleşir (kayda yazılmaz).</summary>
    public sealed class NewsStory
    {
        public NewsItem Item;  // en yenisi
        public int FirstDay;   // ilk çıktığı gün
        public int Days => Item.day - FirstDay + 1;
    }

    /// <summary>Daha önce gelmiş, hatırlanan müşteri.</summary>
    [Serializable]
    public class RegularCustomer
    {
        public string name;
        public bool female;
        public int look;
        public int tier;
        public string district;
        public int mood;      // +1 memnun (adil fiyat), -1 kazıklanmış
        public int lastDay;
        public int visits;
    }

    /// <summary>Saat fuarında bir stantta satılan saat.</summary>
    [Serializable]
    public class FairOffer
    {
        public int stand;
        public string modelId;
        public int condition;
        public int defects;
        public long price;
        public bool sold;

        public WatchModel Model => Catalog.Get(modelId);
        public long MarketValue => Catalog.MarketValue(Model, (WatchCondition)condition, defects);
    }

    /// <summary>Bit pazarındaki bir tezgâhta duran eski saat. Yakından bakılmadan ne olduğu tam belli olmaz.</summary>
    [Serializable]
    public class FleaItem
    {
        public int stall;
        public string modelId;
        public int condition;
        public int defects;
        public bool fake;
        public int fakeTells;
        public long price;
        public bool looked;
        public bool sold;

        public WatchModel Model => Catalog.Get(modelId);
        public long TrueValue => fake ? Fakes.FakeValue(Model) : Catalog.MarketValue(Model, (WatchCondition)condition, defects);
    }

    /// <summary>Tamirci yarışmasından kazanılan derece.</summary>
    [Serializable]
    public class Trophy
    {
        public int day;
        public int place;   // 1, 2, 3
    }

    /// <summary>Oyunun kaydedilen tüm durumu.</summary>
    [Serializable]
    public class GameState
    {
        public const int CurrentVersion = 18;

        public int saveVersion = CurrentVersion;
        public int seed;
        public int day = 1;
        public long money;
        public int reputation;
        public int nextWatchId = 1;
        public bool bankrupt;        // gün sonunda kasa eksiye düştü ve vadeli hesap da yetmedi: oyun bitti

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
        public int giftBoxes;            // hediye paketi kutusu stoku
        public List<string> rareTools = new List<string>(); // ustanın sınavından kazanılan nadir aletler

        // Hırsızlık ve polis
        public bool insured;             // eski sürüm: tüm vitrini kapsayan sigorta (artık saat başına; yüklemede taşınır)
        public int nextStolenId = 1;
        public int lastRobberyDay;       // en son gece soygunu (art arda olmasın)
        public List<StolenWatch> stolen = new List<StolenWatch>();
        public WatchItem chaseWatch;     // yankesicinin kaçırdığı, peşinden koşulan saat (null: kovalamaca yok)
        public List<NewsItem> news = new List<NewsItem>();
        public RobberyReport robbery;    // son gece soygununun kamera kaydı
        public bool namePrompted;        // yeni oyunda dükkân adı soruldu mu (ilk sabah bir kez)

        // İlk günler rehberi (Onboarding): yalnız yeni oyunda açılır
        public bool guideOn;
        public List<string> guideDone = new List<string>();  // harçlığı alınan görevler
        public List<string> guideMarks = new List<string>(); // uğranan yerler / ilk kez yapılanlar

        // Müşteriler
        public List<RegularCustomer> regulars = new List<RegularCustomer>();
        public int lastCelebrityDay;

        // Fuar, bit pazarı, usta, yarışma (ay numaraları +1 saklanır: 0 = hiç)
        public int fairMonth;
        public List<FairOffer> fairOffers = new List<FairOffer>();
        public int fleaDay;
        public int fleaLooks;
        public List<FleaItem> fleaItems = new List<FleaItem>();
        public int examMonth;            // ustanın sınavına cevap verilen ay
        public int examStars;            // o sınavda alınan yıldız (-1: reddedildi)
        public int examsPassed;          // 3 yıldızla geçilen sınav sayısı
        public int examTryDay;           // ustanın tezgâhında teşhise başlanan gün
        public int examLooks;            // o günkü muayeneler (Contests.Look bitleri)
        public int examGuess;            // o günkü teşhis (WatchDefect; 0: söylenmedi)
        public int competitionMonth;     // katılınan son yarışmanın ayı
        public int competitionPlace;     // o yarışmadaki derece (0: bitmedi; 1, 2, 3, 5: çeyrek finalde elendi)
        public List<double> cupScores = new List<double>(); // süren kupada oynanan turların puanı
        public string cupChampion;       // son kupayı alan (Rival.Id; "sen": oyuncu)
        public List<RivalRecord> rivals = new List<RivalRecord>(); // rakiplerle aradaki skor
        public int showMonth;            // çıkılan son "Kaç Para Eder?" yayınının ayı
        public int showPlace;            // o yayındaki derece (0: bitmedi)
        public List<long> showGuesses = new List<long>(); // süren yayındaki tahminler
        public int showHint;             // telefon hakkının kullanıldığı tur (+1; 0: duruyor)
        public int showWins;
        public int brandMonth;           // çıkılan son "Hangi Marka?" yayınının ayı
        public int brandPlace;           // o yayındaki derece (0: bitmedi)
        public List<int> brandAnswers = new List<int>(); // süren yayındaki cevaplar (BrandShow.Code)
        public int brandStage;           // sıradaki saat kaçıncı aşamada
        public int brandHint;            // telefon hakkının kullanıldığı tur (+1; 0: duruyor)
        public int brandWins;
        public int showFameDay;          // yayını kazandığın gün: birkaç gün fazla müşteri
        public List<Trophy> trophies = new List<Trophy>();

        // Başarımlar
        public List<string> achievements = new List<string>();        // açılan rozetler
        public List<string> achievementsClaimed = new List<string>(); // ödülü alınanlar

        // Telefon: banka
        public long bankDebt;            // kredi borcu
        public long bankSavings;         // vadeli hesap
        public int loanDay;              // kredinin çekildiği gün (0: borç yok); Bank.LoanDays içinde kapatılmalı
        public int loanClosedDay;        // son kredinin kapandığı gün (Bank.LoanCooldownDays boyunca yeni kredi yok)
        public int collectorDay;         // tahsilat görevlisinin geldiği gün (0: gelmedi); süre bitince haciz
        public int seizeDay;             // haciz günü (sabah gösterilir)
        public List<string> seizedWatches = new List<string>(); // hacizde alınan saatlerin adları
        public bool garnish;             // haciz borcu kapatmadı: borç bitene kadar her satıştan kesinti

        public List<long> wealthLog = new List<long>(); // her günün sonunda servet: kasa + hesap - borç (bankadaki grafik)

        // Hileler (Ayarlar > Hileler): kaç kez kullanıldı
        public int cheatsUsed;

        // Telefon: canlı mezat
        public int auctionDay;           // auctionLots hangi günün
        public List<AuctionLot> auctionLots = new List<AuctionLot>();
        public int lastAuctionSellDay;   // mezatta en son saat satılan gün (günde bir)

        // Sarı Site: elemanlar ve şube aramaları
        public List<Employee> employees = new List<Employee>();
        public List<Employee> candidates = new List<Employee>();
        public int candidatesWeek = -1;
        public int nextEmployeeId = 1;
        public List<BranchCall> calls = new List<BranchCall>();
        public int nextCallId = 1;

        // Yetkili bayi: daha önce satılan modeller sipariş edilebilir
        public List<string> soldModels = new List<string>();     // en az bir kez satılan modeller (WatchModel.Id)
        public List<DealerOrder> dealerOrders = new List<DealerOrder>();
        public int nextDealerOrderId = 1;
        public List<string> dealerLoyalty = new List<string>();  // teslim alınan her sipariş için marka (markada en fazla Dealer.MaxLoyalty)

        // Sarı Site "Vasıta": garajdaki arabalar (CarDef.Id) ve ilk alışta itibarı alınmış arabalar
        public List<string> cars = new List<string>();
        public List<string> carHistory = new List<string>();
        public int yachtPartyDay;                                     // yatta son parti verilen gün (etkisi ertesi gün)
        public List<WatchItem> yachtStock = new List<WatchItem>();    // yattaki vitrin: Bodrum sezonunda turistlere satılır
        public List<string> yachtLog = new List<string>();            // yattaki vitrinin son satışları
        public int genevaDay;                                         // helikopterle Cenevre fuarına uçulan gün
        public List<FairOffer> genevaOffers = new List<FairOffer>();  // Cenevre fuarındaki saatler (uçulan gün)

        // Koleksiyon (müze duvarı)
        public List<WatchItem> collection = new List<WatchItem>();
        public List<string> collectionSets = new List<string>();  // ödülü alınmış (bir kez tamamlanmış) setler

        // Servis tezgâhı: müşterilerin bakıma bıraktığı saatler
        public List<ServiceJob> serviceJobs = new List<ServiceJob>();
        public int nextServiceId = 1;
        // Saatini teslim alıp henüz tezgâhtan ayrılmamış müşteri (en fazla bir; yeni saate bakıyor olabilir)
        public List<ServiceJob> serviceCounter = new List<ServiceJob>();

        // Dedenin kayıp saati (hikâye görevi)
        public int heirloomStep;          // HeirloomStep
        public int heirloomDay;           // son adımın günü (mezat adımında: saatin mezata düşeceği gün)
        public WatchItem heirloom;        // dedenin saati (eline geçince; vitrine girmez, satılmaz, çalınmaz)
        public long heirloomOffer;        // mezatı kaçırınca saati alan kişinin istediği fiyat
        public string heirloomBuyer;      // mezatı kazanan kullanıcı
        public bool heirloomEndingSeen;   // son kartı gösterildi

        // Saat yapımı: Bağdat Caddesi'nde atölye, Nişantaşı'nda fabrika (Crafting)
        public List<CraftSiteState> craftSites = new List<CraftSiteState>(); // [atölye, fabrika]
        public bool dismantler;      // söküm makinesi alındı mı
        public int dismantlerDay;    // makinenin en son çalıştığı gün
        public int dismantlerUsed;   // o gün söktüğü saat
        public List<PartStock> parts = new List<PartStock>();               // parça kutusu
        public List<CraftDesign> designs = new List<CraftDesign>();         // kayıtlı tasarımlar (son kullanılan başta)
        public string craftBrand;        // kadrana basılan logo (boşsa dükkânın adı)
        public int craftFame;            // markanın bilinirliği 0..100 (kendi saatin her satıldığında artar)
        public int craftSold;           // satılan kendi saatlerin
        public int nextDesignNo = 1;

        // Saatgram'dan mesajla alım satım (SocialTrade)
        public List<SocialDeal> socialDeals = new List<SocialDeal>();
        public int nextSocialId = 1;
        public int nextBuyerDay;         // paylaştığın bir saate en erken bu gün talip çıkar
        public int nextListingDay;       // başka biri en erken bu gün saatini satılığa koyar

        // Film setine kiralık saat (FilmSets)
        public List<FilmJob> films = new List<FilmJob>();
        public int nextFilmDay;

        // Şirketlerden toplu sipariş (BulkOrders)
        public List<BulkOrder> bulkOrders = new List<BulkOrder>();
        public int nextBulkDay;

        // Mezat salonu: pazar günleri (AuctionHall)
        public int hallDay;              // hallLots hangi pazarın
        public List<AuctionLot> hallLots = new List<AuctionLot>();
        public int ownAuctionDay;        // son düzenlediğin müzayedenin günü
        public int ownAuctions;          // düzenlediğin müzayede sayısı
        public long ownAuctionTotal;     // müzayedelerinde yapılan satışların toplamı

        // Saat kulesi (ClockTower)
        public TowerState tower = new TowerState();

        // Sürprizler: elektrik kesintisi, gece kapıyı çalan, deli müşteriler
        public int powerCutDay;          // hileyle elektriği kesilen gün (gerçek kesintiler tohumdan: PowerCuts)
        public KnockState knock = new KnockState(); // gece kapıyı çalan son kişi
        public int nextKnockDay;         // en erken bu gece yeniden çalınır (0: henüz belirlenmedi)
        public int oddSlot;              // bugün deli müşterinin sırası (0: gelmeyecek)
        public string oddId;             // hangi deli müşteri (Oddball.Id)
        public List<string> oddSeen = new List<string>(); // gelmiş olanlar, sırayla
        public bool oddForced;           // hile: yarın mutlaka gelsin

        public DayReport today = new DayReport();
        public DayReport lastReport = new DayReport(); // day == 0 ise henüz yok
        public LifetimeStats stats = new LifetimeStats();

        /// <summary>Atölye, fabrika, parça kutusu ve tasarımlar.</summary>
        private void NormalizeCrafting()
        {
            if (craftSites == null) craftSites = new List<CraftSiteState>();
            craftSites.RemoveAll(x => x == null);
            var sites = new List<CraftSiteState>();
            for (int i = 0; i < Crafting.SiteNames.Length; i++)
            {
                var site = craftSites.Find(x => x.site == i) ?? new CraftSiteState { site = i };
                var defs = Crafting.UpgradesOf((CraftSite)i);
                var levels = new int[Crafting.UpgradesPerSite];
                if (site.upgrades != null) Array.Copy(site.upgrades, levels, Math.Min(site.upgrades.Length, levels.Length));
                for (int k = 0; k < levels.Length; k++) levels[k] = Math.Max(0, Math.Min(levels[k], defs[k].MaxLevel));
                site.upgrades = site.open ? levels : new int[Crafting.UpgradesPerSite];
                if (site.queue == null) site.queue = new List<CraftOrder>();
                site.queue.RemoveAll(o => o == null || !Crafting.ValidParts(o.parts) || o.count <= 0 || o.done >= o.count);
                foreach (var o in site.queue)
                {
                    if (o.done < 0) o.done = 0;
                    if (o.unitCost < 0) o.unitCost = 0;
                    o.bonus = Math.Max(0, Math.Min(6, o.bonus));
                    o.brand = Crafting.CleanBrand(o.brand) ?? "SAATÇİ";
                    if (string.IsNullOrEmpty(o.name)) o.name = "Model";
                }
                if (!site.open) site.queue.Clear();
                if (site.output == null) site.output = new List<WatchItem>();
                NormalizeWatches(site.output);
                if (site.made < 0) site.made = 0;
                if (site.madeLastNight < 0) site.madeLastNight = 0;
                sites.Add(site);
            }
            craftSites = sites;

            if (parts == null) parts = new List<PartStock>();
            parts.RemoveAll(p => p == null || p.count <= 0 || p.kind < 0 || p.kind >= Crafting.PartCount || !Crafting.CanDonate(Catalog.Get(p.modelId)));
            var merged = new List<PartStock>();
            foreach (var p in parts)
            {
                if (p.cost < 0) p.cost = 0;
                var same = merged.Find(x => x.kind == p.kind && x.modelId == p.modelId);
                if (same == null) merged.Add(p);
                else { same.count += p.count; same.cost += p.cost; }
            }
            parts = merged;

            if (designs == null) designs = new List<CraftDesign>();
            designs.RemoveAll(d => d == null || !Crafting.ValidParts(d.parts));
            foreach (var d in designs) if (string.IsNullOrEmpty(d.name)) d.name = "Model";
            if (designs.Count > Crafting.MaxDesigns) designs.RemoveRange(Crafting.MaxDesigns, designs.Count - Crafting.MaxDesigns);
            craftBrand = Crafting.CleanBrand(craftBrand);
            craftFame = Math.Max(0, Math.Min(Crafting.MaxFame, craftFame));
            if (craftSold < 0) craftSold = 0;
            if (nextDesignNo < 1) nextDesignNo = 1;
        }

        /// <summary>Mesajlaşmalar, film seti, toplu siparişler, mezat salonu ve saat kulesi.</summary>
        private void NormalizeCity()
        {
            if (socialDeals == null) socialDeals = new List<SocialDeal>();
            foreach (var d in socialDeals)
            {
                if (d == null) continue;
                if (d.messages == null) d.messages = new List<SocialMessage>();
                d.messages.RemoveAll(m => m == null);
                d.watch = ValidWatch(d.watch);
            }
            // Karşıdan alınan saatte saatin kendisi kayıtlı olmalı; yoksa konuşma anlamsızdır.
            socialDeals.RemoveAll(d => d == null || Catalog.Get(d.modelId) == null || (d.IsBuy && d.watch == null) || string.IsNullOrEmpty(d.who));
            foreach (var d in socialDeals) if (d.id >= nextSocialId) nextSocialId = d.id + 1;

            if (films == null) films = new List<FilmJob>();
            foreach (var f in films) if (f != null) f.watch = ValidWatch(f.watch);
            films.RemoveAll(f => f == null || string.IsNullOrEmpty(f.title) || (f.Status == FilmStatus.Away && f.watch == null));

            if (bulkOrders == null) bulkOrders = new List<BulkOrder>();
            bulkOrders.RemoveAll(o => o == null || !Crafting.ValidParts(o.parts) || o.count <= 0);
            foreach (var o in bulkOrders)
            {
                if (o.packed == null) o.packed = new List<WatchItem>();
                NormalizeWatches(o.packed);
            }

            if (hallLots == null) hallLots = new List<AuctionLot>();
            foreach (var l in hallLots) if (l != null) l.modelId = Catalog.UpgradeId(l.modelId);
            hallLots.RemoveAll(l => l == null || l.IsBox || Catalog.Get(l.modelId) == null);
            if (ownAuctions < 0) ownAuctions = 0;

            if (tower == null) tower = new TowerState();
            tower.Normalize();

            if (oddSeen == null) oddSeen = new List<string>();
            oddSeen.RemoveAll(id => Oddballs.Get(id) == null);
            if (Oddballs.Get(oddId) == null) oddSlot = 0;
            if (knock == null) knock = new KnockState();
            knock.watch = ValidWatch(knock.watch);
            if (knock.kind < 0 || knock.kind >= NightKnocks.Weights.Length || knock.watch == null) knock = new KnockState();
        }

        /// <summary>Kayıttan gelen tek saat: JsonUtility boş (null) alanı boş nesne yapar, o yüzden modeli olmayan saat yok sayılır.</summary>
        private static WatchItem ValidWatch(WatchItem w)
        {
            if (w == null || string.IsNullOrEmpty(w.modelId)) return null;
            w.modelId = Catalog.UpgradeId(w.modelId);
            if (Catalog.Get(w.modelId) == null) return null;
            w.defects &= Repairs.AllMask;
            return w;
        }

        /// <summary>Saat listesini düzeltir: eski model kimliklerini günceller, bilinmeyenleri ve boşları atar.</summary>
        public static void NormalizeWatches(List<WatchItem> list)
        {
            foreach (var w in list) if (w != null) w.modelId = Catalog.UpgradeId(w.modelId);
            list.RemoveAll(w => w == null || Catalog.Get(w.modelId) == null);
            foreach (var w in list) w.defects &= Repairs.AllMask;
        }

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
            if (saveVersion < 18)
                foreach (var shop in shops) shop.wall = Looks.OldWall(shop.wall);
            foreach (var shop in shops) shop.Normalize();
            if (activeShop < 0 || activeShop >= shops.Count) activeShop = 0;
            // Bugün çalıştığın dükkânın saatleri inventory'dedir; onun stok listesi boş kalır.
            if (shops[activeShop].stock.Count > 0)
            {
                inventory.AddRange(shops[activeShop].stock);
                shops[activeShop].stock.Clear();
            }

            if (supplierOffers == null) supplierOffers = new List<SupplierOffer>();
            foreach (var o in supplierOffers) if (o != null) o.modelId = Catalog.UpgradeId(o.modelId);
            supplierOffers.RemoveAll(o => o == null || Catalog.Get(o.modelId) == null);

            foreach (var w in inventory) w.defects &= Repairs.AllMask;
            if (followers < 0) followers = 0;
            if (posts == null) posts = new List<SocialPost>();
            foreach (var p in posts) if (p != null) p.modelId = Catalog.UpgradeId(p.modelId);
            posts.RemoveAll(p => p == null || Catalog.Get(p.modelId) == null);
            foreach (var p in posts) if (!PostScenes.IsValid(p.scene)) p.scene = 0;
            if (tools == null) tools = new List<string>();
            tools.RemoveAll(t => Repairs.GetTool(t) == null);
            if (saveVersion < 5) // eski sürümde bütün bakımlar açıktı: itibarı yetenlere aletleri hediye
            {
                int[] oldPrestige = { 30, 120, 350 };
                for (int i = 0; i < Repairs.Tools.Count && i < oldPrestige.Length; i++)
                    if (reputation >= oldPrestige[i] && !tools.Contains(Repairs.Tools[i].Id)) tools.Add(Repairs.Tools[i].Id);
            }
            if (stats == null) stats = new LifetimeStats(); // (aşağıda yine bakılır)
            if (stats.repairsDone == null || stats.repairsDone.Length != Repairs.SupplyKinds)
            {
                var old = stats.repairsDone;
                stats.repairsDone = new int[Repairs.SupplyKinds];
                if (old != null) Array.Copy(old, stats.repairsDone, Math.Min(old.Length, stats.repairsDone.Length));
            }
            for (int i = 0; i < stats.repairsDone.Length; i++) stats.repairsDone[i] = Math.Max(0, stats.repairsDone[i]);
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
            if (giftBoxes < 0) giftBoxes = 0;
            if (rareTools == null) rareTools = new List<string>();
            rareTools.RemoveAll(t => Contests.GetRareTool(t) == null);
            if (chaseWatch != null && (string.IsNullOrEmpty(chaseWatch.modelId) || Catalog.Get(chaseWatch.modelId) == null)) chaseWatch = null;
            if (stolen == null) stolen = new List<StolenWatch>();
            stolen.RemoveAll(st => st == null || st.watch == null || Catalog.Get(st.watch.modelId) == null);
            if (stolen.Count > 20) stolen.RemoveRange(0, stolen.Count - 20);
            foreach (var st in stolen) if (st.id >= nextStolenId) nextStolenId = st.id + 1;
            if (news == null) news = new List<NewsItem>();
            if (wealthLog == null) wealthLog = new List<long>();
            news.RemoveAll(n => n == null);
            if (news.Count > 12) news.RemoveRange(0, news.Count - 12);
            if (regulars == null) regulars = new List<RegularCustomer>();
            regulars.RemoveAll(r => r == null || string.IsNullOrEmpty(r.name));
            if (regulars.Count > Regulars.MaxRemembered) regulars.RemoveRange(0, regulars.Count - Regulars.MaxRemembered);
            if (fairOffers == null) fairOffers = new List<FairOffer>();
            fairOffers.RemoveAll(o => o == null || Catalog.Get(o.modelId) == null);
            if (fleaItems == null) fleaItems = new List<FleaItem>();
            fleaItems.RemoveAll(o => o == null || Catalog.Get(o.modelId) == null);
            if (fleaLooks < 0) fleaLooks = 0;
            if (trophies == null) trophies = new List<Trophy>();
            trophies.RemoveAll(t => t == null);
            if (cupScores == null) cupScores = new List<double>();
            if (cupScores.Count > Bracket.Rounds) cupScores.RemoveRange(Bracket.Rounds, cupScores.Count - Bracket.Rounds);
            if (rivals == null) rivals = new List<RivalRecord>();
            rivals.RemoveAll(r => r == null || Rivals.Get(r.id) == null);
            if (showGuesses == null) showGuesses = new List<long>();
            if (brandAnswers == null) brandAnswers = new List<int>();
            if (brandAnswers.Count > BrandShow.Rounds) brandAnswers.RemoveRange(BrandShow.Rounds, brandAnswers.Count - BrandShow.Rounds);
            brandStage = Math.Max(0, Math.Min(BrandShow.Stages - 1, brandStage));
            if (showGuesses.Count > PriceShow.Rounds) showGuesses.RemoveRange(PriceShow.Rounds, showGuesses.Count - PriceShow.Rounds);
            if (achievements == null) achievements = new List<string>();
            achievements.RemoveAll(a => Achievements.Get(a) == null);
            if (achievementsClaimed == null) achievementsClaimed = new List<string>();
            achievementsClaimed.RemoveAll(a => !achievements.Contains(a));
            if (bankDebt < 0) bankDebt = 0;
            if (bankSavings < 0) bankSavings = 0;
            if (seizedWatches == null) seizedWatches = new List<string>();
            if (bankDebt > 0 && loanDay <= 0) loanDay = day; // eski kayıt: vade bugünden başlar
            if (bankDebt <= 0) { loanDay = 0; collectorDay = 0; garnish = false; }
            if (auctionLots == null) auctionLots = new List<AuctionLot>();
            foreach (var l in auctionLots) if (l != null && !l.IsBox) l.modelId = Catalog.UpgradeId(l.modelId);
            auctionLots.RemoveAll(l => l == null || (l.IsBox ? !MysteryBoxes.IsKind(l.box) : Catalog.Get(l.modelId) == null));

            if (employees == null) employees = new List<Employee>();
            employees.RemoveAll(e => e == null);
            if (candidates == null) candidates = new List<Employee>();
            candidates.RemoveAll(e => e == null);
            foreach (var e in employees)
            {
                e.stars = Property.ClampStars(e.stars);
                if (!string.IsNullOrEmpty(e.shop) && !shops.Exists(sh => sh.districtId == e.shop)) e.shop = null;
                if (e.id >= nextEmployeeId) nextEmployeeId = e.id + 1;
            }
            foreach (var e in candidates) if (e.id >= nextEmployeeId) nextEmployeeId = e.id + 1;
            if (calls == null) calls = new List<BranchCall>();
            calls.RemoveAll(c => c == null || Catalog.Get(c.modelId) == null || c.day < day - 3);
            foreach (var c in calls) if (c.id >= nextCallId) nextCallId = c.id + 1;
            if (saveVersion < 8 && shops.Count > 1)
                news.Add(new NewsItem { day = day, title = "ŞUBELER ELEMAN İSTİYOR", icon = "phone", bad = true,
                    body = "Artık şubeler elemansız çalışmıyor! Telefondaki Sarı Site'den tezgâhtar tut, yoksa şube kapalı kalır." });

            if (guideDone == null) guideDone = new List<string>();
            if (guideMarks == null) guideMarks = new List<string>();
            if (today == null) today = new DayReport { day = day, moneyStart = money, reputationStart = reputation };
            if (lastReport == null) lastReport = new DayReport();
            if (stats == null) stats = new LifetimeStats();

            if (customersToday < 0) customersToday = 0;
            if (customerIndex < 0) customerIndex = 0;

            if (cars == null) cars = new List<string>();
            if (carHistory == null) carHistory = new List<string>();
            var carSeen = new HashSet<string>();
            cars.RemoveAll(id => Cars.Get(id) == null || !carSeen.Add(id));
            var carHistSeen = new HashSet<string>();
            carHistory.RemoveAll(id => Cars.Get(id) == null || !carHistSeen.Add(id));
            foreach (var id in cars) if (carHistSeen.Add(id)) carHistory.Add(id);
            // Park: sadece garajdaki (araba türü) bir araba, tek bir dükkânın önünde durabilir.
            var parkSeen = new HashSet<string>();
            foreach (var shop in shops)
            {
                if (string.IsNullOrEmpty(shop.parkedCar)) { shop.parkedCar = null; continue; }
                var pc = Cars.Get(shop.parkedCar);
                if (pc == null || pc.Kind != VehicleKind.Car || !cars.Contains(pc.Id) || !parkSeen.Add(pc.Id)) shop.parkedCar = null;
            }
            if (yachtStock == null) yachtStock = new List<WatchItem>();
            if (yachtLog == null) yachtLog = new List<string>();
            if (genevaOffers == null) genevaOffers = new List<FairOffer>();
            // Eski kayıtlar: oyuna çoktan başlanmışsa ya da dükkânın adı varsa ad sorulmaz
            if (day > 1 || shops.Exists(s => !string.IsNullOrEmpty(s.name))) namePrompted = true;
            if (robbery != null)
            {
                if (robbery.taken == null) robbery.taken = new List<WatchItem>();
                if (robbery.leftIds == null) robbery.leftIds = new List<int>();
                robbery.taken.RemoveAll(w => w == null || w.Model == null);
            }
            yachtStock.RemoveAll(w => w == null || w.Model == null);
            genevaOffers.RemoveAll(o => o == null || o.Model == null);
            if (yachtStock.Count > 0 && !cars.Exists(id => Cars.Get(id) != null && Cars.Get(id).IsBoat))
            {
                inventory.AddRange(yachtStock); // yat yoksa saatler tezgâha döner
                yachtStock.Clear();
            }

            if (soldModels == null) soldModels = new List<string>();
            for (int i = 0; i < soldModels.Count; i++) soldModels[i] = Catalog.UpgradeId(soldModels[i]);
            soldModels.RemoveAll(id => Catalog.Get(id) == null);
            var soldSeen = new HashSet<string>();
            soldModels.RemoveAll(id => !soldSeen.Add(id));
            if (dealerOrders == null) dealerOrders = new List<DealerOrder>();
            foreach (var o in dealerOrders) if (o != null) o.modelId = Catalog.UpgradeId(o.modelId);
            dealerOrders.RemoveAll(o => o == null || Catalog.Get(o.modelId) == null);
            foreach (var o in dealerOrders) if (o.id >= nextDealerOrderId) nextDealerOrderId = o.id + 1;
            while (dealerOrders.Count > 12)
            {
                int old = dealerOrders.FindIndex(o => !o.Open);
                if (old < 0) break;
                dealerOrders.RemoveAt(old);
            }
            if (dealerLoyalty == null) dealerLoyalty = new List<string>();
            dealerLoyalty.RemoveAll(b => b == null);
            if (collection == null) collection = new List<WatchItem>();
            foreach (var w in collection) if (w != null) w.modelId = Catalog.UpgradeId(w.modelId);
            collection.RemoveAll(w => w == null || Catalog.Get(w.modelId) == null);
            foreach (var w in collection) w.defects &= Repairs.AllMask;
            if (collectionSets == null) collectionSets = new List<string>();
            collectionSets.RemoveAll(id => Collection.GetSet(id) == null);
            if (saveVersion < 10 && day > 1)
                news.Add(new NewsItem { day = day, title = "YENİLİKLER", icon = "box", bad = false,
                    body = "Kutusu ve garanti belgesi olan saatler artık daha değerli. Toptancıda Bayi dergisi açıldı: sattığın " +
                           "modelleri sipariş et. Vitrinde Koleksiyon'a saat koyup sergileyebilirsin." });

            if (saveVersion < 9 && insured) // eski genel sigorta: vitrindeki saatler sigortalı sayılır
                foreach (var w in inventory) w.insured = true;
            insured = false;

            if (serviceJobs == null) serviceJobs = new List<ServiceJob>();
            foreach (var j in serviceJobs)
                if (j != null && j.watch != null) j.watch.modelId = Catalog.UpgradeId(j.watch.modelId);
            serviceJobs.RemoveAll(j => j == null || j.watch == null || Catalog.Get(j.watch.modelId) == null || (j.work & Repairs.AllMask) == 0);
            foreach (var j in serviceJobs)
            {
                j.work &= Repairs.AllMask;
                j.watch.defects &= Repairs.AllMask;
                if (string.IsNullOrEmpty(j.shop) || !shops.Exists(sh => sh.districtId == j.shop)) j.shop = shops[activeShop].districtId;
                if (string.IsNullOrEmpty(j.name)) j.name = "Müşteri";
                if (j.dueDay < j.dayIn) j.dueDay = j.dayIn;
                if (j.delays < 0) j.delays = 0;
                if (j.fee < 0) j.fee = 0;
                if (j.id >= nextServiceId) nextServiceId = j.id + 1;
            }
            if (serviceCounter == null) serviceCounter = new List<ServiceJob>();
            serviceCounter.RemoveAll(j => j == null || j.watch == null || Catalog.Get(Catalog.UpgradeId(j.watch.modelId)) == null
                                          || j.pickupDay != day || j.pickupSlot < 0 || string.IsNullOrEmpty(j.shop));
            if (phase != (int)DayPhase.Open || serviceCounter.Count > 1) serviceCounter.Clear();
            foreach (var j in serviceCounter)
            {
                j.watch.modelId = Catalog.UpgradeId(j.watch.modelId);
                if (j.paid < 0) j.paid = 0;
                if (j.tip < 0 || j.tip > j.paid) j.tip = 0;
            }

            if (heirloom != null)
            {
                heirloom.modelId = Catalog.UpgradeId(heirloom.modelId);
                if (Catalog.Get(heirloom.modelId) == null) heirloom = null;
                else heirloom.defects &= Repairs.AllMask;
            }
            heirloomStep = Math.Max(0, Math.Min(heirloomStep, (int)HeirloomStep.Done));
            if (heirloom != null && heirloomStep < (int)HeirloomStep.Repair) heirloomStep = (int)HeirloomStep.Repair;
            if (heirloom == null && heirloomStep >= (int)HeirloomStep.Repair) heirloomStep = (int)HeirloomStep.Buyer;
            if (heirloomOffer < 0) heirloomOffer = 0;

            if (saveVersion < 13 && day > 1)
                news.Add(new NewsItem { day = day, title = "YENİLİKLER", icon = "wrench", bad = false,
                    body = "Servis tezgâhı açıldı: bazı müşteriler saatini bakıma getiriyor, ücretini teslimde ödüyor. Döviz kurları " +
                           "artık ithal saatlerin fiyatını oynatıyor (Zaman Bank'ta). Bir de... dükkânın arka odasında eski bir defter var." });

            if (saveVersion < 12 && shops.Count > 1)
                news.Add(new NewsItem { day = day, title = "ŞUBELERİN KENDİ VİTRİNİ VAR", icon = "shop", bad = false,
                    body = "Artık her dükkânın kendi saatleri var: başka dükkâna geçince saatlerin seninle gelmez, orada kalır. " +
                           "Şubedeki tezgâhtar gelen saatleri alıp satıyor, tamir ediyor. Vitrinden şubeye saat gönderebilirsin." });

            NormalizeCrafting();
            if (saveVersion < 14 && day > 1)
                news.Add(new NewsItem { day = day, title = "YENİLİKLER", icon = "wrench", bad = false,
                    body = "Kendi saatini yap! Bağdat Caddesi'nde dükkânın varsa Sarı Site'den ya da haritadan Atölye'yi kur: başka saatlerin kasasını, " +
                           "bezelini, kadranını, akrep-yelkovanını ve kayışını birleştir, kendi logonu bas. Nişantaşı'nda Fabrika açılıyor." });
            if (saveVersion < 15 && day > 1)
                news.Add(new NewsItem { day = day, title = "ULTRA LÜKS SAATLER", icon = "crown", bad = false,
                    body = "Lüksün de üstünde yeni bir sınıf: safir kasalar, rulet kadranlar, motorlu tourbillonlar... Milyonluk bu saatler " +
                           "sadece Nişantaşı'na gelir ve dükkânda en üst güvenlik (Sv.3) ister." });

            if (saveVersion < 16 && day > 1)
                news.Add(new NewsItem { day = day, title = "SARI SİTE'DE VASITA", icon = "car", bad = false,
                    body = "Kasada biriken parayı nereye harcayacağını bilmiyor musun? Sarı Site'nin yeni Vasıta sekmesinde Tofuş'tan " +
                           "Reync Rovır'a yedi araba satılık. Garajındaki her araba prestij katar: zengin müşteri gelir, ilk alışta itibar kazanırsın." });

            NormalizeCity();
            if (saveVersion < 17 && day > 1)
                news.Add(new NewsItem { day = day, title = "ŞEHİR HAREKETLENDİ", icon = "gavel", bad = false,
                    body = "Haritada mezat salonu açıldı: her pazar iyi saatler satılıyor, itibarın yeterse kendi müzayedeni de yaparsın. " +
                           "Saatgram'da mesajla alım satım başladı. Dizi setleri kiralık saat, şirketler toplu sipariş için uğrayabilir. " +
                           "Fabrikası olanı belediye başkanı da arıyor..." });
            if (saveVersion < 18 && day > 1)
                news.Add(new NewsItem { day = day, title = "DÜKKÂN BAŞTAN YAPILDI", icon = "sofa", bad = false,
                    body = "Dükkânının artık kapısı, zemini, tavanı var. DÖŞE düğmesiyle eşyalarını istediğin yere koy: yakışanlar yan yana gelince " +
                           "köşe olur, bonus verir. Mobilyacıda 24 yeni eşya, dört renk. Eski eşyaların yerli yerinde." });

            int maxId = 0;
            foreach (var d in socialDeals) if (d.watch != null) maxId = Math.Max(maxId, d.watch.id);
            foreach (var o in bulkOrders) foreach (var w in o.packed) maxId = Math.Max(maxId, w.id);
            foreach (var f in films) if (f.watch != null) maxId = Math.Max(maxId, f.watch.id);
            foreach (var w in inventory) maxId = Math.Max(maxId, w.id);
            foreach (var site in craftSites) foreach (var w in site.output) maxId = Math.Max(maxId, w.id);
            foreach (var shop in shops) foreach (var w in shop.stock) maxId = Math.Max(maxId, w.id);
            foreach (var w in collection) maxId = Math.Max(maxId, w.id);
            foreach (var w in yachtStock) maxId = Math.Max(maxId, w.id);
            foreach (var j in serviceJobs) maxId = Math.Max(maxId, j.watch.id);
            if (heirloom != null) maxId = Math.Max(maxId, heirloom.id);
            if (nextWatchId <= maxId) nextWatchId = maxId + 1;

            saveVersion = CurrentVersion;
        }
    }
}
