using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Dükkânın görünüşündeki bir seçenek: duvar rengi, vitrin camı ya da tabela.</summary>
    public sealed class LookOption
    {
        public readonly string Name;
        public readonly string Description;
        public readonly int Color;     // 0xRRGGBB (arayüz bununla boyar)
        public readonly long BaseCost; // 0: hazır gelir
        public readonly int Quality;   // 0..2: zengin müşteri çeker

        public LookOption(string name, string description, int color, long baseCost, int quality)
        {
            Name = name;
            Description = description;
            Color = color;
            BaseCost = baseCost;
            Quality = quality;
        }
    }

    public enum LookPart
    {
        Wall = 0,
        Glass = 1,
        Sign = 2,
    }

    /// <summary>
    /// Dükkân görünüşü: duvar rengi, vitrin camı ve tabela. Her dükkân kendininkini seçer. Kaliteli seçenekler
    /// varlıklı müşterilerin gözünü dükkâna çeker (bir üst sınıftan müşteri şansı). Her yeni seçim ödenir
    /// (boya, cam, tabela işçiliği); hazır gelen seçeneğe dönmek ücretsizdir.
    /// </summary>
    public static class Looks
    {
        /// <summary>Her kalite puanı zengin müşteri şansına bu kadar ekler.</summary>
        public const double RichPerQuality = 0.025;

        public static readonly IReadOnlyList<LookOption> Walls = new List<LookOption>
        {
            new LookOption("Krem badana", "Sade ve temiz. Dükkân ilk açıldığında böyleydi.", 0xF1E6CF, 0, 0),
            new LookOption("Adaçayı yeşili", "Ferah, huzurlu bir yeşil.", 0x9DB89A, 300, 0),
            new LookOption("Gece mavisi", "Koyu lacivert duvar saatleri parlatır.", 0x2C3E66, 1_500, 1),
            new LookOption("Bordo", "Klasik saatçi dükkânı havası.", 0x7A2638, 1_500, 1),
            new LookOption("Antrasit", "Modern butik görünüşü.", 0x3A3D42, 2_500, 1),
            new LookOption("Altın varak", "Duvarlar altın yaldızlı. Zengin müşteri bayılır.", 0xC9A24A, 12_000, 2),
        };

        public static readonly IReadOnlyList<LookOption> Glasses = new List<LookOption>
        {
            new LookOption("Düz cam", "Sıradan vitrin camı.", 0xDDEBF0, 0, 0),
            new LookOption("Füme cam", "Hafif koyu, şık bir cam. Saatler daha gizemli görünür.", 0x8E9AA6, 3_000, 1),
            new LookOption("Kristal cam", "Yansımasız kristal cam: saatler pırıl pırıl.", 0xBFE6FF, 15_000, 2),
        };

        public static readonly IReadOnlyList<LookOption> Signs = new List<LookOption>
        {
            new LookOption("Boyalı tahta tabela", "Elle boyanmış tahta tabela.", 0x8A5A2B, 0, 0),
            new LookOption("Pirinç levha", "Kapının yanında parlayan pirinç levha.", 0xB8862E, 4_000, 1),
            new LookOption("Altın harfli tabela", "Siyah mermer üstüne altın harfler. Uzaktan bile lüks.", 0x1E1A17, 20_000, 2),
        };

        public static IReadOnlyList<LookOption> Options(LookPart part)
        {
            switch (part)
            {
                case LookPart.Glass: return Glasses;
                case LookPart.Sign: return Signs;
                default: return Walls;
            }
        }

        public static string PartName(LookPart part)
        {
            switch (part)
            {
                case LookPart.Glass: return "Vitrin camı";
                case LookPart.Sign: return "Tabela";
                default: return "Duvar rengi";
            }
        }

        public static int Clamp(int index, int count) => Math.Max(0, Math.Min(count - 1, index));

        public static int Selected(ShopState shop, LookPart part)
        {
            if (shop == null) return 0;
            switch (part)
            {
                case LookPart.Glass: return Clamp(shop.glass, Glasses.Count);
                case LookPart.Sign: return Clamp(shop.sign, Signs.Count);
                default: return Clamp(shop.wall, Walls.Count);
            }
        }

        public static LookOption Current(ShopState shop, LookPart part) => Options(part)[Selected(shop, part)];

        /// <summary>Dükkânın toplam görünüş kalitesi (0..6).</summary>
        public static int Quality(ShopState shop)
        {
            if (shop == null) return 0;
            return Current(shop, LookPart.Wall).Quality + Current(shop, LookPart.Glass).Quality + Current(shop, LookPart.Sign).Quality;
        }

        public static double RichBonus(ShopState shop) => Quality(shop) * RichPerQuality;

        public static long Cost(LookOption option, District district)
        {
            if (option.BaseCost <= 0) return 0;
            double m = district != null ? district.UpgradeCostMultiplier : 1.0;
            return Money.RoundNice(option.BaseCost * m);
        }
    }
}
