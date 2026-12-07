using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Kutudan çıkan bir saat (henüz vitrine girmedi).</summary>
    public sealed class BoxWatch
    {
        public string ModelId;
        public WatchCondition Condition;
        public int Defects;
        public bool Rare;   // nadir mekanizma (kutunun büyük ikramiyesi)

        public WatchModel Model => Catalog.Get(ModelId);
        public long Value => Catalog.MarketValue(Model, Condition, Defects);
    }

    /// <summary>Gizemli kutunun içinden çıkanlar.</summary>
    public sealed class BoxContents
    {
        public long Scrap;                                     // hurdacıya giden parça (nakit)
        public readonly List<BoxWatch> Watches = new List<BoxWatch>();
        public readonly List<int> SupplySlots = new List<int>(); // her kayıt bir adet malzeme
        public bool Jackpot;

        /// <summary>Kutunun toplam değeri (saatlerin piyasa değeri + hurda + malzeme).</summary>
        public long Value
        {
            get
            {
                long v = Scrap;
                foreach (var w in Watches) v += w.Value;
                foreach (int s in SupplySlots) v += Repairs.SupplyPrice(Repairs.All[s / Repairs.SupplyGrades].Defect, s % Repairs.SupplyGrades);
                return v;
            }
        }
    }

    /// <summary>
    /// Mezatta içi görünmeyen lotlar: eski saatçi çekmeceleri ve miras kutuları. Çoğundan hurda, birkaç
    /// malzeme ve yıpranmış ucuz saatler çıkar; nadiren içinden pahalı bir mekanizma (bozuk premium/lüks saat) çıkar.
    /// İçerik kutunun tohumundan belirlenir: açmadan önce kimse bilmez.
    /// </summary>
    public static class MysteryBoxes
    {
        public const int None = 0;
        public const int Drawer = 1;   // saatçi çekmecesi: çok parça, çok hurda
        public const int Heirloom = 2; // miras kutusu: az ama daha iyi parça

        /// <summary>Kutunun "boyutu": semtin en yüksek saat sınıfına göre.</summary>
        private static readonly long[] BaseSize = { 300, 1_200, 4_000, 10_000, 22_000 };

        /// <summary>Büyük ikramiye (nadir mekanizma) olasılığı.</summary>
        public static double JackpotChance(int kind) => kind == Heirloom ? 0.08 : 0.05;

        /// <summary>Mezat listesinde bir kutu lotu olma olasılığı.</summary>
        public const double LotChance = 0.6;

        public static string Name(int kind) => kind == Heirloom ? "Miras Kutusu" : "Eski Saatçi Çekmecesi";

        public static string Icon(int kind) => kind == Heirloom ? "key" : "box";

        public static string Description(int kind) => kind == Heirloom
            ? "Bir koleksiyonerin mirasından, kilitli tahta kutu. İçinde ne olduğunu kimse bilmiyor."
            : "Kapanan bir saatçi dükkânının çekmecesi: vida, kadran, kayış, belki birkaç saat. Çoğu hurda çıkar.";

        public static string SellerLine(int kind, Rng rng)
        {
            string[] lines = kind == Heirloom
                ? new[] { "Dedemin sandığından çıktı, açmaya kıyamadım.", "Rahmetli halamın kutusu, anahtarı kayıp.", "Kilidi açılmadı, olduğu gibi satıyorum." }
                : new[] { "Ustam emekli oldu, tezgâhtaki çekmeceyi satıyoruz.", "Kapalıçarşı'daki eski dükkândan, toz içinde.", "Ne var ne yok bilmem, çekmeceyi komple veriyorum." };
            return rng.Pick(lines);
        }

        /// <summary>Kutunun içeriği (tohum ve kutunun sınıfı belirler).</summary>
        public static BoxContents Open(int kind, int tier, int seed)
        {
            var rng = new Rng((ulong)(uint)seed * 2654435761UL + (ulong)(kind * 97 + tier * 13 + 1));
            tier = Catalog.ClampTier(tier);
            var box = new BoxContents();
            long size = BaseSize[tier] * (kind == Heirloom ? 2 : 1);

            // Hurda: kırık kadranlar, eski kasalar, vidalar...
            box.Scrap = Money.RoundNice(size * rng.NextRange(kind == Heirloom ? 0.05 : 0.15, kind == Heirloom ? 0.25 : 0.5));

            // Malzeme: çekmecede bolca, mirasta az
            int supplies = kind == Heirloom ? rng.NextInt(0, 2) : rng.NextInt(1, 4);
            int maxGrade = Math.Min(tier, 2);
            for (int i = 0; i < supplies; i++)
            {
                var defect = Repairs.All[rng.NextInt(0, Repairs.SupplyKinds)].Defect;
                box.SupplySlots.Add(Repairs.SupplySlot(defect, rng.NextInt(0, maxGrade + 1)));
            }

            // Eski saatler: çoğu ucuz ve bakım ister
            int watches = kind == Heirloom ? rng.NextInt(1, 3) : rng.NextInt(0, 3);
            int oldMaxTier = Math.Min(tier, kind == Heirloom ? 3 : 2);
            for (int i = 0; i < watches; i++)
            {
                int t = rng.NextInt(0, oldMaxTier + 1);
                if (t > 0 && rng.Chance(0.5)) t--; // düşük sınıf daha olası
                var condition = rng.Chance(0.6) ? WatchCondition.Hasarli : WatchCondition.Yipranmis;
                int defects = Repairs.Roll(rng, condition) | (int)WatchDefect.Kirli;
                box.Watches.Add(new BoxWatch
                {
                    ModelId = rng.Pick(Catalog.ModelsOfTier((WatchTier)t)).Id,
                    Condition = condition,
                    Defects = defects,
                });
            }

            // Nadir mekanizma: bozuk ama değerli bir premium/lüks saat
            if (rng.Chance(JackpotChance(kind)))
            {
                int t = tier >= 4 && rng.Chance(0.35) ? 4 : 3;
                box.Watches.Add(new BoxWatch
                {
                    ModelId = rng.Pick(Catalog.ModelsOfTier((WatchTier)t)).Id,
                    Condition = WatchCondition.Hasarli,
                    Defects = (int)(WatchDefect.Bozuk | WatchDefect.Kirli | WatchDefect.Cizik),
                    Rare = true,
                });
                box.Jackpot = true;
            }
            return box;
        }

        /// <summary>Kutunun beklenen değeri (aynı tür ve sınıftaki birçok kutunun ortalaması).</summary>
        public static long ExpectedValue(int kind, int tier)
        {
            const int samples = 400;
            double sum = 0;
            for (int i = 0; i < samples; i++) sum += Open(kind, tier, 100_000 + i).Value;
            return Money.RoundNice(sum / samples);
        }

        private static readonly Dictionary<int, long> ExpectedCache = new Dictionary<int, long>();

        /// <summary>Beklenen değer (önbellekli).</summary>
        public static long Estimate(int kind, int tier)
        {
            int key = kind * 10 + tier;
            lock (ExpectedCache)
            {
                if (!ExpectedCache.TryGetValue(key, out long v))
                {
                    v = ExpectedValue(kind, tier);
                    ExpectedCache[key] = v;
                }
                return v;
            }
        }
    }
}
