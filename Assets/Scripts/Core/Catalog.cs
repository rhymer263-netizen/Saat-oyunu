using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Saat sınıfları: markasızdan lükse doğru ilerleme.</summary>
    public enum WatchTier
    {
        Markasiz = 0,
        Ekonomik = 1,
        OrtaSegment = 2,
        Premium = 3,
        Luks = 4,
    }

    /// <summary>Saatin durumu, piyasa değerini çarpan olarak etkiler.</summary>
    public enum WatchCondition
    {
        Hasarli = 0,
        Yipranmis = 1,
        Iyi = 2,
        CokIyi = 3,
        Sifir = 4,
    }

    public enum CaseShape
    {
        Round = 0,
        Square = 1,
    }

    /// <summary>Saat ikonunun prosedürel çizimi için renkler (0xRRGGBB).</summary>
    public sealed class WatchStyle
    {
        public readonly uint CaseColor;
        public readonly uint DialColor;
        public readonly uint StrapColor;
        public readonly CaseShape Shape;
        public readonly bool Digital;

        public WatchStyle(uint caseColor, uint dialColor, uint strapColor,
            CaseShape shape = CaseShape.Round, bool digital = false)
        {
            CaseColor = caseColor;
            DialColor = dialColor;
            StrapColor = strapColor;
            Shape = shape;
            Digital = digital;
        }
    }

    /// <summary>Katalogdaki bir saat modeli (ör. "Zamanix Krono").</summary>
    public sealed class WatchModel
    {
        public readonly string Id;
        public readonly string Brand;   // markasız saatlerde boş
        public readonly string Name;
        public readonly WatchTier Tier;
        public readonly long BasePrice; // sıfır (yeni) piyasa fiyatı
        public readonly WatchStyle Style;

        public WatchModel(string id, string brand, string name, WatchTier tier, long basePrice, WatchStyle style)
        {
            Id = id;
            Brand = brand ?? "";
            Name = name;
            Tier = tier;
            BasePrice = basePrice;
            Style = style;
        }

        public bool IsBranded => Brand.Length > 0;
        public string FullName => IsBranded ? Brand + " " + Name : Name;
        public string BrandLabel => IsBranded ? Brand : "Markasız";
    }

    /// <summary>
    /// Tüm saat modelleri. Markalar HAYALİDİR: gerçek marka adları (Rolex vb.) mağazada
    /// marka/telif sorunu çıkarabileceği için kullanılmadı. Yeni saat eklemek için
    /// aşağıdaki listeye bir satır eklemek yeterli.
    /// </summary>
    public static class Catalog
    {
        public const int TierCount = 5;

        // Sık kullanılan renkler
        private const uint Steel = 0xB8BEC6, Gold = 0xD4AF37, RoseGold = 0xC9897A, Titanium = 0x8C9196,
            Platinum = 0xE5E4E2, BlackPlastic = 0x2B2B2B, Gunmetal = 0x3A3F44, Mesh = 0xA0A6AD;
        private const uint White = 0xF5F5F0, Black = 0x1A1A1A, Blue = 0x1F4E8C, Green = 0x1E5631,
            Champagne = 0xE8D7A9, IceBlue = 0xBFDDEB, Lcd = 0x9DB39A, Silver = 0xD8D8D8;
        private const uint Rubber = 0x222222, Leather = 0x6B3E1F, DarkLeather = 0x3B2A1E, Red = 0xB03A2E,
            Silicone = 0x2E86DE, Tan = 0x8C5A3C;

        private static readonly string[] TierNames = { "Markasız", "Ekonomik", "Orta Segment", "Premium", "Lüks" };
        private static readonly uint[] TierColors = { 0x9AA4B2, 0x4CAF7A, 0x4A90E2, 0x9C6ADE, 0xE8B830 };

        private static readonly string[] ConditionNames = { "Hasarlı", "Yıpranmış", "İyi", "Çok İyi", "Sıfır" };
        private static readonly double[] ConditionMultipliers = { 0.35, 0.6, 0.8, 0.92, 1.0 };

        /// <summary>Müşterilerin satmaya getirdiği saatlerin durum dağılımı.</summary>
        public static readonly int[] SellerConditionWeights = { 8, 22, 38, 24, 8 };

        public static readonly IReadOnlyList<WatchModel> Models = new List<WatchModel>
        {
            // ---------------- Markasız ----------------
            new WatchModel("t0_dijital", "", "Dijital Spor Saat", WatchTier.Markasiz, 250,
                new WatchStyle(BlackPlastic, Lcd, Rubber, CaseShape.Square, digital: true)),
            new WatchModel("t0_klasik", "", "Klasik Kol Saati", WatchTier.Markasiz, 350,
                new WatchStyle(Steel, White, Leather)),
            new WatchModel("t0_silikon", "", "Renkli Silikon Saat", WatchTier.Markasiz, 200,
                new WatchStyle(Silicone, White, Silicone)),
            new WatchModel("t0_hasir", "", "Hasır Kordon Saat", WatchTier.Markasiz, 450,
                new WatchStyle(Mesh, Black, Mesh)),
            new WatchModel("t0_altin", "", "Altın Görünümlü Saat", WatchTier.Markasiz, 600,
                new WatchStyle(Gold, Champagne, Gold)),

            // ---------------- Ekonomik ----------------
            new WatchModel("t1_tiktak_spor", "Tiktak", "Spor", WatchTier.Ekonomik, 1_200,
                new WatchStyle(Black, Black, Red)),
            new WatchModel("t1_tiktak_klasik", "Tiktak", "Klasik", WatchTier.Ekonomik, 1_600,
                new WatchStyle(Steel, White, DarkLeather)),
            new WatchModel("t1_zamanix_dijital", "Zamanix", "Dijital Pro", WatchTier.Ekonomik, 1_900,
                new WatchStyle(Gunmetal, Lcd, Gunmetal, CaseShape.Square, digital: true)),
            new WatchModel("t1_zamanix_krono", "Zamanix", "Krono", WatchTier.Ekonomik, 2_800,
                new WatchStyle(Steel, Blue, Steel)),
            new WatchModel("t1_akrep_zarif", "Akrep", "Zarif", WatchTier.Ekonomik, 2_300,
                new WatchStyle(RoseGold, White, Tan)),
            new WatchModel("t1_akrep_celik", "Akrep", "Çelik", WatchTier.Ekonomik, 3_600,
                new WatchStyle(Steel, Black, Steel)),

            // ---------------- Orta Segment ----------------
            new WatchModel("t2_kadran_otomatik", "Kadran", "Otomatik", WatchTier.OrtaSegment, 6_500,
                new WatchStyle(Steel, White, Leather)),
            new WatchModel("t2_kadran_dalgic", "Kadran", "Dalgıç 200", WatchTier.OrtaSegment, 9_500,
                new WatchStyle(Steel, Green, Rubber)),
            new WatchModel("t2_meridyen_klasik", "Meridyen", "Klasik", WatchTier.OrtaSegment, 8_000,
                new WatchStyle(Gold, White, Black)),
            new WatchModel("t2_meridyen_krono", "Meridyen", "Kronograf", WatchTier.OrtaSegment, 14_000,
                new WatchStyle(Steel, Silver, Steel)),
            new WatchModel("t2_vega_pilot", "Vega", "Pilot", WatchTier.OrtaSegment, 11_500,
                new WatchStyle(Titanium, Black, Leather)),
            new WatchModel("t2_vega_titanyum", "Vega", "Titanyum", WatchTier.OrtaSegment, 18_000,
                new WatchStyle(Titanium, Blue, Titanium)),

            // ---------------- Premium ----------------
            new WatchModel("t3_monteva_okyanus", "Monteva", "Okyanus 300", WatchTier.Premium, 45_000,
                new WatchStyle(Steel, Blue, Steel)),
            new WatchModel("t3_monteva_hiz", "Monteva", "Hız Krono", WatchTier.Premium, 68_000,
                new WatchStyle(Steel, Black, Rubber)),
            new WatchModel("t3_valtore_yaris", "Valtore", "Yarış", WatchTier.Premium, 58_000,
                new WatchStyle(Steel, White, Red)),
            new WatchModel("t3_valtore_miras", "Valtore", "Miras", WatchTier.Premium, 88_000,
                new WatchStyle(RoseGold, Champagne, Leather)),
            new WatchModel("t3_lunaris_gmt", "Lunaris", "Seyyah GMT", WatchTier.Premium, 105_000,
                new WatchStyle(Steel, Black, Steel)),
            new WatchModel("t3_lunaris_tarih", "Lunaris", "Büyük Tarih", WatchTier.Premium, 140_000,
                new WatchStyle(Gold, Blue, Black)),

            // ---------------- Lüks ----------------
            new WatchModel("t4_regalis_kraliyet", "Regalis", "Kraliyet", WatchTier.Luks, 420_000,
                new WatchStyle(Steel, Black, Steel)),
            new WatchModel("t4_regalis_altin", "Regalis", "Altın Kadran", WatchTier.Luks, 780_000,
                new WatchStyle(Gold, Champagne, Gold)),
            new WatchModel("t4_imperia_ayfazi", "Imperia", "Ay Fazı", WatchTier.Luks, 650_000,
                new WatchStyle(Platinum, Blue, Black)),
            new WatchModel("t4_imperia_tourbillon", "Imperia", "Tourbillon", WatchTier.Luks, 1_400_000,
                new WatchStyle(RoseGold, White, Leather)),
            new WatchModel("t4_aurelius_platin", "Aurelius", "Platin", WatchTier.Luks, 980_000,
                new WatchStyle(Platinum, IceBlue, Platinum)),
            new WatchModel("t4_aurelius_elmas", "Aurelius", "Elmaslı", WatchTier.Luks, 1_900_000,
                new WatchStyle(Gold, White, Gold)),
        };

        private static readonly Dictionary<string, WatchModel> ById = new Dictionary<string, WatchModel>();
        private static readonly List<WatchModel>[] ByTier = new List<WatchModel>[TierCount];
        private static readonly long[] TypicalPrices = new long[TierCount];

        static Catalog()
        {
            for (int t = 0; t < TierCount; t++) ByTier[t] = new List<WatchModel>();
            foreach (var model in Models)
            {
                if (ById.ContainsKey(model.Id))
                    throw new InvalidOperationException("Katalogda aynı kimlik iki kez kullanılmış: " + model.Id);
                ById.Add(model.Id, model);
                ByTier[(int)model.Tier].Add(model);
            }
            for (int t = 0; t < TierCount; t++)
            {
                long sum = 0;
                foreach (var m in ByTier[t]) sum += m.BasePrice;
                TypicalPrices[t] = ByTier[t].Count > 0 ? sum / ByTier[t].Count : 0;
            }
        }

        /// <summary>Kimliğe göre model; bulunamazsa null.</summary>
        public static WatchModel Get(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            WatchModel model;
            return ById.TryGetValue(id, out model) ? model : null;
        }

        public static IReadOnlyList<WatchModel> ModelsOfTier(WatchTier tier)
        {
            return ByTier[ClampTier((int)tier)];
        }

        /// <summary>Bir sınıftaki saatlerin ortalama sıfır fiyatı (müşteri bütçesi hesabında kullanılır).</summary>
        public static long TypicalPrice(WatchTier tier)
        {
            return TypicalPrices[ClampTier((int)tier)];
        }

        public static string TierName(WatchTier tier)
        {
            return TierNames[ClampTier((int)tier)];
        }

        public static uint TierColor(WatchTier tier)
        {
            return TierColors[ClampTier((int)tier)];
        }

        public static string ConditionName(WatchCondition condition)
        {
            return ConditionNames[ClampCondition((int)condition)];
        }

        public static double ConditionMultiplier(WatchCondition condition)
        {
            return ConditionMultipliers[ClampCondition((int)condition)];
        }

        /// <summary>Bir saatin (model + durum) güncel piyasa değeri.</summary>
        public static long MarketValue(WatchModel model, WatchCondition condition)
        {
            return Money.RoundNice(model.BasePrice * ConditionMultiplier(condition));
        }

        /// <summary>Kusurları (kir, çizik, eski kayış, arıza) da hesaba katılmış piyasa değeri.</summary>
        public static long MarketValue(WatchModel model, WatchCondition condition, int defects)
        {
            if (defects == 0) return MarketValue(model, condition);
            return Money.RoundNice(model.BasePrice * ConditionMultiplier(condition) * Repairs.ValueMultiplier(defects));
        }

        public static int ClampTier(int tier)
        {
            return tier < 0 ? 0 : tier >= TierCount ? TierCount - 1 : tier;
        }

        private static int ClampCondition(int condition)
        {
            return condition < 0 ? 0 : condition >= ConditionNames.Length ? ConditionNames.Length - 1 : condition;
        }
    }
}
