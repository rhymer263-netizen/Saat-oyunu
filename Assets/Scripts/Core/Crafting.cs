using System;
using System.Collections.Generic;
using System.Text;

namespace SaatOyunu.Core
{
    /// <summary>Bir saatin atölyede ayrılan parçaları.</summary>
    public enum PartKind
    {
        Kasa = 0,
        Bezel = 1,
        Kadran = 2,
        Ibre = 3,   // akrep-yelkovan
        Kayis = 4,
    }

    /// <summary>Saat yapılan yerler: Bağdat Caddesi'nde atölye (günde 1), Nişantaşı'nda fabrika (günde 3+).</summary>
    public enum CraftSite
    {
        Atolye = 0,
        Fabrika = 1,
    }

    /// <summary>Atölyenin ya da fabrikanın kendi geliştirmesi.</summary>
    public sealed class CraftUpgradeDef
    {
        public readonly string Id;
        public readonly CraftSite Site;
        public readonly string Name;
        public readonly string Description;
        public readonly string Icon;
        public readonly long[] Costs;

        public CraftUpgradeDef(string id, CraftSite site, string name, string description, string icon, params long[] costs)
        {
            Id = id;
            Site = site;
            Name = name;
            Description = description;
            Icon = icon;
            Costs = costs;
        }

        public int MaxLevel => Costs.Length;
    }

    /// <summary>Parça kutusundaki bir parça türü (aynı modelin aynı parçası üst üste sayılır).</summary>
    [Serializable]
    public class PartStock
    {
        public int kind;        // PartKind
        public string modelId;  // parçanın geldiği saat
        public int count;
        public long cost;       // kutudaki bu parçaların toplam maliyeti (saatin alış fiyatından pay ya da sipariş)

        public PartKind Kind => (PartKind)kind;
        public WatchModel Model => Catalog.Get(modelId);
        public long UnitCost => count > 0 ? cost / count : 0;
    }

    /// <summary>Kaydedilmiş bir tasarım: hangi parça hangi saatten.</summary>
    [Serializable]
    public class CraftDesign
    {
        public string name;
        public string[] parts = new string[Crafting.PartCount]; // PartKind sırasıyla model kimlikleri
        public int made;
    }

    /// <summary>Atölyeye ya da fabrikaya verilen iş: bir tasarımdan kaç saat yapılacak.</summary>
    [Serializable]
    public class CraftOrder
    {
        public string name;
        public string brand;
        public string[] parts = new string[Crafting.PartCount];
        public int count;
        public int done;
        public long unitCost;   // bir saatin parça + işçilik maliyeti
        public int day;
        public int bonus;       // elle toplanan numunenin değere katkısı (yüzde puan)

        public int Left => Math.Max(0, count - done);
    }

    /// <summary>Atölyenin / fabrikanın durumu.</summary>
    [Serializable]
    public class CraftSiteState
    {
        public int site;                // CraftSite
        public bool open;
        public int openedDay;
        public int[] upgrades = new int[Crafting.UpgradesPerSite];
        public List<CraftOrder> queue = new List<CraftOrder>();
        public List<WatchItem> output = new List<WatchItem>(); // yapılıp teslim alınmayı bekleyen saatler
        public int made;                // şimdiye kadar yapılan saat
        public int madeLastNight;       // dün gece yapılan saat (sabah gösterilir)
        public int handDay;             // en son elle saat toplanan gün (o gece usta ayrıca saat yapmaz)

        public CraftSite Site => (CraftSite)site;

        public int Level(int upgrade) => upgrades != null && upgrade >= 0 && upgrade < upgrades.Length ? upgrades[upgrade] : 0;

        public int Queued
        {
            get
            {
                int n = 0;
                foreach (var o in queue) n += o.Left;
                return n;
            }
        }
    }

    /// <summary>Oyuncunun kendi saati: parçaları, değeri, logosu ve adı model kimliğinin içinde saklanır.</summary>
    public sealed class CustomWatch
    {
        public readonly string[] Parts;
        public readonly int ValuePercent;
        public readonly string Brand;
        public readonly string Name;

        public CustomWatch(string[] parts, int valuePercent, string brand, string name)
        {
            Parts = parts;
            ValuePercent = valuePercent;
            Brand = brand;
            Name = name;
        }

        public WatchModel Donor(PartKind kind) => Catalog.Get(Parts[(int)kind]);
    }

    /// <summary>
    /// Saat yapımı: başka saatlerin parçaları (kasa, bezel, kadran, akrep-yelkovan, kayış) birleştirilip oyuncunun
    /// logosuyla yeni bir saat yapılır. Saatin bütün bilgisi model kimliğine yazılır ("oz|kasa|bezel|kadran|ibre|kayış|
    /// değer%|logo|ad"); böylece kayıtta ayrıca model listesi tutulmaz, Catalog.Get her yerde çalışır.
    /// </summary>
    public static class Crafting
    {
        public const string Prefix = "oz|";
        public const int PartCount = 5;
        public const int UpgradesPerSite = 3;
        public const string AtolyeDistrict = "bagdat";
        public const string FabrikaDistrict = "nisantasi";
        public const int MaxBrandLength = 14;
        public const int MaxDesigns = 12;
        public const int MaxFame = 100;

        public static readonly string[] PartNames = { "Kasa", "Bezel", "Kadran", "Akrep-yelkovan", "Kayış" };
        public static readonly string[] PartIcons = { "watch", "clock", "sun", "clock", "tag" };

        /// <summary>Parçaların saatin değerindeki payı (toplam 1).</summary>
        public static readonly double[] Shares = { 0.30, 0.15, 0.25, 0.10, 0.20 };

        public static readonly string[] SiteNames = { "Atölye", "Fabrika" };
        public static readonly string[] SiteDistricts = { AtolyeDistrict, FabrikaDistrict };
        private static readonly string[] SitePlaces = { "Bağdat Caddesi'nde", "Nişantaşı'nda" };
        public static readonly long[] OpenCosts = { 150_000, 2_500_000 };
        /// <summary>Saat başına işçilik (usta yevmiyesi / bant işçileri).</summary>
        public static readonly long[] LaborCosts = { 1_000, 2_500 };
        /// <summary>Teslim alınmayı bekleyen saatler için depo yeri.</summary>
        public static readonly int[] OutputCapacity = { 10, 40 };
        /// <summary>Sırada bekleyebilecek en fazla saat.</summary>
        public static readonly int[] QueueCapacity = { 5, 60 };

        public const int AtolyePerDay = 1;
        public const int FabrikaBasePerDay = 3;
        public const int FabrikaPerBelt = 2;

        // Geliştirme sırası (her yerin kendi 3 geliştirmesi)
        public const int UpUsta = 0, UpLogo = 1, UpSokum = 2;     // atölye
        public const int UpBant = 0, UpKalite = 1, UpToplu = 2;   // fabrika

        public static readonly CraftUpgradeDef[] AtolyeUpgrades =
        {
            new CraftUpgradeDef("usta", CraftSite.Atolye, "Usta tezgâhı", "Daha ince işçilik: atölye saatinin değeri seviye başına +%5.", "wrench",
                80_000, 200_000, 450_000),
            new CraftUpgradeDef("logo", CraftSite.Atolye, "Lazer gravür", "Logon kadranda pırıl pırıl: tüm saatlerinin değeri +%3, her satışta marka daha çok duyulur.", "sparkle",
                60_000, 150_000, 350_000),
            new CraftUpgradeDef("sokum", CraftSite.Atolye, "Söküm takımı", "Saat sökerken parçalar daha az zarar görür (önce yarısı, sonra hiçbiri).", "hammer",
                40_000, 120_000),
        };

        public static readonly CraftUpgradeDef[] FabrikaUpgrades =
        {
            new CraftUpgradeDef("bant", CraftSite.Fabrika, "Bant hattı", "Fabrika günde +2 saat daha yapar.", "gear",
                600_000, 1_500_000, 3_500_000),
            new CraftUpgradeDef("kalite", CraftSite.Fabrika, "Kalite kontrol", "Hatasız seri üretim: fabrika saatinin değeri seviye başına +%4.", "check",
                500_000, 1_200_000, 3_000_000),
            new CraftUpgradeDef("toplu", CraftSite.Fabrika, "Toplu parça alımı", "Parça siparişleri seviye başına %10 ucuz (atölye dahil).", "box",
                400_000, 1_000_000, 2_500_000),
        };

        public static CraftUpgradeDef[] UpgradesOf(CraftSite site) => site == CraftSite.Fabrika ? FabrikaUpgrades : AtolyeUpgrades;

        public static string SiteName(CraftSite site) => SiteNames[(int)site];

        /// <summary>Kurulduğu semt, ekiyle: "Nişantaşı'nda".</summary>
        public static string SitePlace(CraftSite site) => SitePlaces[(int)site];

        public static string PartName(PartKind kind) => PartNames[(int)kind];

        public static bool IsCustom(string modelId) => modelId != null && modelId.StartsWith(Prefix, StringComparison.Ordinal);

        public static bool IsCustom(WatchModel model) => model != null && IsCustom(model.Id);

        /// <summary>Bu saat parçalarına ayrılabilir mi (yuvarlak, ibreli, katalogdaki bir saat)?</summary>
        public static bool CanDonate(WatchModel model) => model != null && !IsCustom(model) && WatchParts.Has(model.Id);

        // =====================================================================
        //  Fiyatlar
        // =====================================================================

        /// <summary>Lüks saatlerin parçası satılmaz: ancak sökerek çıkar.</summary>
        public static bool CanBuy(WatchModel donor) => donor != null && CanDonate(donor) && donor.Tier < WatchTier.Luks;

        /// <summary>Bu sınıf ve üstündeki (mor: Premium, altın: Lüks) saatler yalnızca fabrikada yapılır.</summary>
        public const WatchTier FabrikaOnlyTier = WatchTier.Premium;

        /// <summary>Bu sınıfta bir saat bu yerde yapılabilir mi?</summary>
        public static bool CanMakeAt(CraftSite site, WatchTier tier) => site == CraftSite.Fabrika || tier < FabrikaOnlyTier;

        /// <summary>Bir parçanın sipariş fiyatı (sıfır saatin fiyatındaki payının %45-60'ı).</summary>
        public static long BuyPrice(WatchModel donor, PartKind kind, int bulkLevel)
        {
            if (!CanBuy(donor)) return 0;
            double rate = donor.Tier <= WatchTier.Ekonomik ? 0.45 : donor.Tier == WatchTier.OrtaSegment ? 0.5 : 0.6;
            double discount = 1.0 - 0.1 * Math.Max(0, Math.Min(3, bulkLevel));
            return Math.Max(10, Money.RoundNice(donor.BasePrice * Shares[(int)kind] * rate * discount));
        }

        /// <summary>
        /// Yeni saatin değeri, parçaların geldiği saatlerin sıfır fiyatının yüzde kaçı: yeni marka %50'den başlar,
        /// bilinirlik (en fazla +%30), ustalık / kalite kontrol ve logo gravürüyle artar.
        /// </summary>
        public static int ValuePercent(int fame, int quality, int logo)
        {
            fame = Math.Max(0, Math.Min(MaxFame, fame));
            return 50 + fame * 3 / 10 + quality + logo * 3;
        }

        /// <summary>Kendi elinle topladığın saatin değerine katkı (yüzde puan): iyi toplama +6'ya kadar.</summary>
        public static int HandBonus(double score) => score >= 0.9 ? 6 : score >= 0.7 ? 4 : score >= 0.4 ? 2 : 0;

        /// <summary>Elle sökümde özenin parça kırılmasına etkisi (çarpan).</summary>
        public static double CareFactor(double score) => score < 0 ? 1.0 : score >= 0.9 ? 0.5 : score >= 0.7 ? 0.75 : score >= 0.4 ? 1.0 : 1.2;

        /// <summary>Söküm makinesi: saatleri kendi söker, elle özenli sökümün kırılma avantajı yoktur.</summary>
        public const string MachineName = "Sökmatik 3000";
        public const long MachineCost = 250_000;
        public const int MachinePerDay = 5;

        /// <summary>Yerin ustalık katkısı (yüzde): atölyede usta tezgâhı 5, fabrikada kalite kontrol 4 puan.</summary>
        public static int QualityPercent(CraftSite site, int level) => site == CraftSite.Fabrika ? 4 * level : 5 * level;

        public static int Capacity(CraftSite site, int beltLevel) =>
            site == CraftSite.Atolye ? AtolyePerDay : FabrikaBasePerDay + FabrikaPerBelt * Math.Max(0, beltLevel);

        /// <summary>Sökülen saatin bir parçasının kırılma olasılığı (durumuna ve söküm takımına göre).</summary>
        public static double BreakChance(WatchCondition condition, int defects, PartKind kind, int toolLevel)
        {
            double[] byCondition = { 0.45, 0.25, 0.1, 0.03, 0.0 };
            double p = byCondition[Math.Max(0, Math.Min(4, (int)condition))];
            if ((kind == PartKind.Kasa || kind == PartKind.Bezel) && Repairs.Has(defects, WatchDefect.Cizik)) p += 0.2;
            if (kind == PartKind.Kayis && Repairs.Has(defects, WatchDefect.KayisEski)) p = 1.0;
            if (kind == PartKind.Ibre && Repairs.Has(defects, WatchDefect.Bozuk)) p += 0.25;
            if (toolLevel >= 2) p = kind == PartKind.Kayis && Repairs.Has(defects, WatchDefect.KayisEski) ? 1.0 : 0.0;
            else if (toolLevel == 1) p *= 0.5;
            return Math.Min(1.0, p);
        }

        // =====================================================================
        //  Logo ve adlar
        // =====================================================================

        /// <summary>Kadrana basılan logo: büyük harf, en fazla 14 karakter, ayıraç (|) yok.</summary>
        public static string CleanBrand(string brand)
        {
            if (string.IsNullOrEmpty(brand)) return null;
            var sb = new StringBuilder();
            bool space = false;
            foreach (char c in brand)
            {
                if (char.IsWhiteSpace(c)) { space = sb.Length > 0; continue; }
                if (char.IsControl(c) || c == '|' || c == '<' || c == '>' || char.IsSurrogate(c)) continue;
                if (space) { sb.Append(' '); space = false; }
                sb.Append(c);
                if (sb.Length >= MaxBrandLength) break;
            }
            string s = UpperTr(sb.ToString().Trim());
            return s.Length == 0 ? null : s;
        }

        public static string UpperTr(string s) => (s ?? "").Replace('i', 'İ').Replace('ı', 'I').ToUpperInvariant();

        public const int MaxNameLength = 24;

        /// <summary>Tasarımın adı: en fazla 24 karakter, ayıraç yok.</summary>
        public static string CleanName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "Model";
            var sb = new StringBuilder();
            foreach (char c in name)
            {
                if (char.IsControl(c) || c == '|' || char.IsSurrogate(c)) continue;
                sb.Append(c);
                if (sb.Length >= MaxNameLength) break;
            }
            string s = sb.ToString().Trim();
            return s.Length == 0 ? "Model" : s;
        }

        /// <summary>Yeni tasarımın adı: atölyede "Bağdat No.7", fabrikada "Nişantaşı Seri 12".</summary>
        public static string DesignName(CraftSite site, int number) =>
            site == CraftSite.Fabrika ? "Nişantaşı Seri " + number : "Bağdat No." + number;

        // =====================================================================
        //  Model kimliği
        // =====================================================================

        public static bool ValidParts(string[] parts)
        {
            if (parts == null || parts.Length != PartCount) return false;
            foreach (var id in parts)
                if (!CanDonate(Catalog.Get(id))) return false;
            return true;
        }

        public static string BuildId(string[] parts, int valuePercent, string brand, string name)
        {
            var sb = new StringBuilder(Prefix);
            for (int i = 0; i < PartCount; i++) sb.Append(parts[i]).Append('|');
            sb.Append(Math.Max(1, Math.Min(300, valuePercent))).Append('|');
            sb.Append(CleanBrand(brand) ?? "SAATÇİ").Append('|');
            sb.Append(CleanName(name));
            return sb.ToString();
        }

        /// <summary>Kimliği çözer; bozuksa null.</summary>
        public static CustomWatch Parse(string id)
        {
            if (!IsCustom(id)) return null;
            var f = id.Substring(Prefix.Length).Split('|');
            if (f.Length != PartCount + 3) return null;
            var parts = new string[PartCount];
            Array.Copy(f, parts, PartCount);
            if (!ValidParts(parts)) return null;
            if (!int.TryParse(f[PartCount], out int value) || value < 1 || value > 300) return null;
            string brand = f[PartCount + 1], name = f[PartCount + 2];
            if (string.IsNullOrEmpty(brand) || string.IsNullOrEmpty(name)) return null;
            return new CustomWatch(parts, value, brand, name);
        }

        private static readonly Dictionary<string, WatchModel> Cache = new Dictionary<string, WatchModel>();

        /// <summary>Kimlikten saat modeli (Catalog.Get çağırır); bozuk kimlikte null.</summary>
        public static WatchModel ModelOf(string id)
        {
            if (!IsCustom(id)) return null;
            if (Cache.TryGetValue(id, out var cached)) return cached;
            var c = Parse(id);
            var model = c != null ? Compose(id, c) : null;
            if (Cache.Count > 4000) Cache.Clear();
            Cache[id] = model;
            return model;
        }

        /// <summary>Parçalardan modelin fiyatı, sınıfı ve görünüşü.</summary>
        private static WatchModel Compose(string id, CustomWatch c)
        {
            double price = 0, tier = 0;
            for (int i = 0; i < PartCount; i++)
            {
                var d = Catalog.Get(c.Parts[i]);
                price += d.BasePrice * Shares[i];
                tier += (int)d.Tier * Shares[i];
            }
            long basePrice = Math.Max(50, Money.RoundNice(price * c.ValuePercent / 100.0));
            var t = (WatchTier)Catalog.ClampTier((int)Math.Floor(tier + 0.5));
            return new WatchModel(id, c.Brand, c.Name, t, basePrice, StyleOf(c));
        }

        // Özelliklerin hangi parçadan geldiği (geri kalanlar kadranındır)
        private static readonly HashSet<string> StrapFeatures = new HashSet<string>
            { "bracelet", "jubilee", "president", "halfmoon", "leather", "rubber", "nato", "checkerstrap", "integrated", "band" };
        private static readonly HashSet<string> BezelFeatures = new HashSet<string>
            { "diver", "tachy", "bezel24", "bezelnums", "sliderule", "fluted", "coinedge", "grip", "scallop", "dodeca", "claws", "bezelroman", "thin" };
        private static readonly HashSet<string> CaseFeatures = new HashSet<string>
            { "oversize", "cushion", "crown4", "leftcrown", "guards", "twocrown", "valve", "bigcrown", "screwpush", "ears", "screws", "dome" };
        private static readonly HashSet<string> HandFeatures = new HashSet<string>
            { "mercedes", "sword", "skelsword", "dauphine", "cathedral", "breguet", "arrow", "pencil", "baton", "bluehands", "goldhands", "bluesec", "redsec", "gmt" };

        /// <summary>Bir özelliğin hangi parçaya ait olduğu.</summary>
        public static PartKind FeatureSlot(string feature)
        {
            if (StrapFeatures.Contains(feature)) return PartKind.Kayis;
            if (BezelFeatures.Contains(feature)) return PartKind.Bezel;
            if (CaseFeatures.Contains(feature)) return PartKind.Kasa;
            if (HandFeatures.Contains(feature)) return PartKind.Ibre;
            return PartKind.Kadran;
        }

        private static WatchStyle StyleOf(CustomWatch c)
        {
            var features = new List<string>();
            for (int i = 0; i < PartCount; i++)
            {
                var d = Catalog.Get(c.Parts[i]);
                foreach (var raw in d.Style.Features.Split(','))
                {
                    string f = raw.Trim();
                    if (f.Length == 0 || (int)FeatureSlot(f) != i || features.Contains(f)) continue;
                    features.Add(f);
                }
            }
            var kasa = c.Donor(PartKind.Kasa).Style;
            var bezel = c.Donor(PartKind.Bezel).Style;
            return new WatchStyle(kasa.CaseColor, c.Donor(PartKind.Kadran).Style.DialColor, c.Donor(PartKind.Kayis).Style.StrapColor,
                CaseShape.Round, false, string.Join(",", features), bezel.Bezel, bezel.Bezel2);
        }

        /// <summary>Parçaların sıfır fiyatlı toplam değeri (yüzde 100'de).</summary>
        public static long FullValue(string[] parts)
        {
            if (!ValidParts(parts)) return 0;
            double sum = 0;
            for (int i = 0; i < PartCount; i++) sum += Catalog.Get(parts[i]).BasePrice * Shares[i];
            return Money.RoundNice(sum);
        }
    }
}
