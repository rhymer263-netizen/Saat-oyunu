using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Dükkânın görünüşündeki bir seçenek: duvar, zemin, tezgâh, vitrin camı ya da tabela.</summary>
    public sealed class LookOption
    {
        public readonly string Name;
        public readonly string Description;
        public readonly int Color;     // 0xRRGGBB (arayüz bununla boyar)
        public readonly long BaseCost; // 0: hazır gelir
        public readonly int Quality;   // 0..2: zengin müşteri çeker
        public readonly string Art;    // duvar, zemin ve tezgâhın çizimi (cam ve tabelada boş)

        public LookOption(string name, string description, int color, long baseCost, int quality, string art = null)
        {
            Name = name;
            Description = description;
            Color = color;
            BaseCost = baseCost;
            Quality = quality;
            Art = art;
        }
    }

    public enum LookPart
    {
        Wall = 0,
        Glass = 1,
        Sign = 2,
        Floor = 3,
        Counter = 4,
    }

    /// <summary>
    /// Dükkân görünüşü: duvar, zemin, tezgâh, vitrin camı ve tabela. Her dükkân kendininkini seçer; duvar ve zemin seçenekleri
    /// semte göredir. Kaliteli seçenekler varlıklı müşterilerin gözünü dükkâna çeker (bir üst sınıftan müşteri şansı).
    /// Bir seçenek bir kez ödenir, sonra istendiği kadar değiştirilir.
    /// </summary>
    public static class Looks
    {
        /// <summary>Her kalite puanı zengin müşteri şansına bu kadar ekler.</summary>
        public const double RichPerQuality = 0.025;
        /// <summary>Beş parçadan alınabilecek en yüksek kalite.</summary>
        public const int MaxQuality = 8;
        public static readonly LookPart[] Parts = { LookPart.Wall, LookPart.Floor, LookPart.Counter, LookPart.Glass, LookPart.Sign };

        private static readonly long[] WallCost = { 0, 1_500, 2_500, 12_000 }, FloorCost = { 0, 1_200, 2_000, 9_000 };
        private static readonly int[] PaintQuality = { 0, 1, 1, 2 };
        private const long CounterCost = 1_000;

        /// <summary>Semtlerin duvarları ve zeminleri (sıra RoomPlan.Districts).</summary>
        private static readonly IReadOnlyList<LookOption>[] Walls =
        {
            Paint("d", 0, WallCost, new[] { "Şeftali çizgili", "Mavi badana", "Hardal çiçekli", "Vişne kâğıt" }, new[] { 0xF2CFB0, 0x9DBFD0, 0xDDB25A, 0x8E3240 }),
            Paint("d", 1, WallCost, new[] { "Küfeki taşı", "Turkuaz çini", "Kırmızı beyaz kemer", "Lacivert ve altın" }, new[] { 0xD9C49C, 0x3E9C9A, 0xB4553F, 0x24365E }),
            Paint("d", 2, WallCost, new[] { "Kırmızı tuğla", "Beyaz tuğla", "Beton ve sprey", "Petrol mavisi" }, new[] { 0xA4553C, 0xE4DDD0, 0x9A9A98, 0x1F5560 }),
            Paint("d", 3, WallCost, new[] { "Krem lambri", "Mermer plaka", "Pudra", "Meşe lata" }, new[] { 0xEBDFC8, 0xE3E2DE, 0xE2B9AC, 0xB98A58 }),
            Paint("d", 4, WallCost, new[] { "Gece mavisi", "Bordo kadife", "Siyah mermer", "Fildişi" }, new[] { 0x22304F, 0x6B2233, 0x26262B, 0xEFE6D2 }),
        };

        private static readonly IReadOnlyList<LookOption>[] Floors =
        {
            Paint("z", 0, FloorCost, new[] { "Ceviz tahta", "Karo mozaik", "Damalı", "Açık meşe" }),
            Paint("z", 1, FloorCost, new[] { "Eski taş", "Çini yıldız", "Tuğla döşeme", "Mermer, lacivert" }),
            Paint("z", 2, FloorCost, new[] { "Şap beton", "Eski parke", "Siyah beyaz karo", "Renkli karo" }),
            Paint("z", 3, FloorCost, new[] { "Geniş meşe", "Beyaz mermer", "Terrazzo", "Balıksırtı" }),
            Paint("z", 4, FloorCost, new[] { "Koyu balıksırtı", "Siyah mermer", "Satranç mermer", "Bej, altın çıta" }),
        };

        /// <summary>Tezgâhlar: her semtte önce kendininki (hazır gelir), sonra diğerleri.</summary>
        private static readonly IReadOnlyList<LookOption>[] Counters = CounterLists();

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

        private static List<LookOption> Paint(string letter, int district, long[] cost, string[] names, int[] colors = null)
        {
            var list = new List<LookOption>();
            for (int i = 0; i < names.Length; i++)
                list.Add(new LookOption(names[i], "", colors != null ? colors[i] : 0xC9A66B, cost[i], PaintQuality[i], "Oda/" + RoomPlan.Districts[district] + "_" + letter + i));
            return list;
        }

        private static List<LookOption>[] CounterLists()
        {
            string[] names = { "Ceviz", "Çinili", "Çelik, ağaç", "Mermer, meşe", "Siyah lake" };
            var all = new List<LookOption>[names.Length];
            for (int d = 0; d < names.Length; d++)
            {
                all[d] = new List<LookOption>();
                for (int i = 0; i < names.Length; i++)
                {
                    int k = i == 0 ? d : i <= d ? i - 1 : i;
                    all[d].Add(new LookOption(names[k], "", 0x7C4A2B, i == 0 ? 0 : CounterCost, 0, "Oda/tezgah" + k));
                }
            }
            return all;
        }

        public static IReadOnlyList<LookOption> Options(LookPart part, string districtId)
        {
            int d = Math.Max(0, Array.IndexOf(RoomPlan.Districts, districtId));
            switch (part)
            {
                case LookPart.Glass: return Glasses;
                case LookPart.Sign: return Signs;
                case LookPart.Floor: return Floors[d];
                case LookPart.Counter: return Counters[d];
                default: return Walls[d];
            }
        }

        public static string PartName(LookPart part)
        {
            switch (part)
            {
                case LookPart.Glass: return "Vitrin camı";
                case LookPart.Sign: return "Tabela";
                case LookPart.Floor: return "Zemin";
                case LookPart.Counter: return "Tezgâh";
                default: return "Duvar";
            }
        }

        public static int Clamp(int index, int count) => Math.Max(0, Math.Min(count - 1, index));

        public static int Selected(ShopState shop, LookPart part)
        {
            if (shop == null) return 0;
            int i = part == LookPart.Glass ? shop.glass : part == LookPart.Sign ? shop.sign : part == LookPart.Floor ? shop.floor : part == LookPart.Counter ? shop.counter : shop.wall;
            return Clamp(i, Options(part, shop.districtId).Count);
        }

        public static void Select(ShopState shop, LookPart part, int index)
        {
            switch (part)
            {
                case LookPart.Glass: shop.glass = index; break;
                case LookPart.Sign: shop.sign = index; break;
                case LookPart.Floor: shop.floor = index; break;
                case LookPart.Counter: shop.counter = index; break;
                default: shop.wall = index; break;
            }
        }

        public static LookOption Current(ShopState shop, LookPart part) => Options(part, shop?.districtId)[Selected(shop, part)];

        private static string Key(LookPart part, int index) => "" + "dcszt"[(int)part] + index;

        /// <summary>Bu seçenek daha önce ödendi mi (hazır gelenler hep senindir)?</summary>
        public static bool Owned(ShopState shop, LookPart part, int index) =>
            Options(part, shop.districtId)[index].BaseCost <= 0 || Selected(shop, part) == index || shop.looks != null && shop.looks.Contains(Key(part, index));

        /// <summary>Seçeneği satın alınmışlara yazar.</summary>
        public static void Keep(ShopState shop, LookPart part, int index)
        {
            if (Options(part, shop.districtId)[index].BaseCost > 0 && !shop.looks.Contains(Key(part, index))) shop.looks.Add(Key(part, index));
        }

        /// <summary>Dükkânın toplam görünüş kalitesi (0..8).</summary>
        public static int Quality(ShopState shop)
        {
            if (shop == null) return 0;
            int sum = 0;
            foreach (var part in Parts) sum += Current(shop, part).Quality;
            return sum;
        }

        public static double RichBonus(ShopState shop) => Quality(shop) * RichPerQuality;

        public static long Cost(LookOption option, District district)
        {
            if (option.BaseCost <= 0) return 0;
            double m = district != null ? district.UpgradeCostMultiplier : 1.0;
            return Money.RoundNice(option.BaseCost * m);
        }

        /// <summary>Eski kayıtlardaki altı duvar renginin yeni karşılığı (17 ve öncesi).</summary>
        public static int OldWall(int wall) => wall <= 0 ? 0 : wall <= 2 ? 1 : wall <= 4 ? 2 : 3;
    }
}
