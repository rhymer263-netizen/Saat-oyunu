using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Kutudan çıkan bir saat (açılınca vitrine girer).</summary>
    public sealed class BoxWatch
    {
        public string ModelId;
        public WatchCondition Condition;
        public int Defects;
        public bool Rare;   // kutunun sürprizi (nadir mekanizma, baş parça, kasanın ikramiyesi)

        public WatchModel Model => Catalog.Get(ModelId);
        public long Value => Catalog.MarketValue(Model, Condition, Defects);
    }

    /// <summary>Kutudan çıkan eşyanın nadirliği (kartın rengi): kutunun ortalama değerine göre.</summary>
    public enum BoxRarity
    {
        Siradan = 0, // gri
        Iyi = 1,     // yeşil
        Nadir = 2,   // mavi
        Efsane = 3,  // altın
    }

    /// <summary>Kutudan çıkan tek kart: bir saat ya da bir çeşit tamir malzemesi (adediyle).</summary>
    public sealed class BoxItem
    {
        public BoxWatch Watch;   // saat (malzemede null)
        public int Supply = -1;  // malzeme yuvası (Repairs.SupplySlot), saatte -1
        public int Count = 1;    // malzeme adedi
        public long Value;
        public BoxRarity Rarity;

        public bool IsWatch => Watch != null;
        public WatchDefect SupplyDefect => Repairs.All[Supply / Repairs.SupplyGrades].Defect;
        public int SupplyGrade => Supply % Repairs.SupplyGrades;
    }

    /// <summary>Kutunun içinden çıkanlar: yalnızca saatler ve tamir malzemeleri.</summary>
    public sealed class BoxContents
    {
        public int Kind;
        public int Tier;
        public readonly List<BoxWatch> Watches = new List<BoxWatch>();
        public readonly List<int> SupplySlots = new List<int>(); // her kayıt bir adet malzeme
        /// <summary>Açılış sırasıyla kartlar: en değersizden en değerliye (en iyisi en sonda çıkar).</summary>
        public readonly List<BoxItem> Items = new List<BoxItem>();
        /// <summary>Kutunun sürprizi çıktı mı (nadir mekanizma, baş parça, ikramiye).</summary>
        public bool Jackpot;

        /// <summary>Kutunun toplam değeri (saatlerin piyasa değeri + malzemelerin toptancı fiyatı).</summary>
        public long Value
        {
            get
            {
                long v = 0;
                foreach (var item in Items) v += item.Value;
                return v;
            }
        }

        public BoxRarity BestRarity
        {
            get
            {
                var best = BoxRarity.Siradan;
                foreach (var item in Items)
                    if (item.Rarity > best) best = item.Rarity;
                return best;
            }
        }
    }

    /// <summary>
    /// Mezatta içi görünmeyen lotlar. Beş tür kutu vardır, her birinin riski farklıdır: saatçi çekmecesi (az risk,
    /// bol malzeme ve yıpranmış saatler), kargo paleti (aynı modelden birkaç yeni saat), miras kutusu, koleksiyoner
    /// sandığı (tek markadan saatler, belki markanın baş parçası) ve kilitli kasa (ya boş ya büyük ikramiye).
    /// İçinden yalnızca saat ve tamir malzemesi çıkar. İçerik kutunun tohumundan belirlenir: açmadan önce kimse bilmez.
    /// Rakipler içini bilmediği için kutuya temkinli teklif verir; ortalamada kutu ödediğinden biraz fazlasını verir.
    /// </summary>
    public static class MysteryBoxes
    {
        public const int None = 0;
        public const int Drawer = 1;   // saatçi çekmecesi
        public const int Heirloom = 2; // miras kutusu
        public const int Pallet = 3;   // kargo paleti
        public const int Chest = 4;    // koleksiyoner sandığı
        public const int Safe = 5;     // kilitli kasa
        public const int KindCount = 5;

        public static bool IsKind(int kind) => kind >= Drawer && kind <= KindCount;

        /// <summary>Mezat listesinde kutu lotu olma olasılığı (ve bir de ikinci kutu olma olasılığı).</summary>
        public const double LotChance = 0.65;
        public const double SecondLotChance = 0.35;

        /// <summary>Türlerin mezatta çıkma ağırlıkları (kasa en az 1. sınıf kutularda çıkar).</summary>
        private static readonly int[] KindWeights = { 0, 30, 25, 18, 15, 12 };

        private static readonly string[] Names = { "", "Eski Saatçi Çekmecesi", "Miras Kutusu", "Kargo Paleti", "Koleksiyoner Sandığı", "Kilitli Kasa" };
        private static readonly string[] Icons = { "box", "box", "key", "box", "museum", "lock" };
        private static readonly int[] Risks = { 0, 1, 3, 2, 2, 5 };
        private static readonly int[] MaxWatchCounts = { 0, 5, 4, 6, 4, 2 };

        private static readonly string[] Descriptions =
        {
            "",
            "Kapanan bir saatçinin tezgâh çekmecesi: bolca tamir malzemesi ve birkaç yıpranmış saat. Az risk, az sürpriz.",
            "Bir ailenin mirasından kilitli tahta kutu: birkaç saat, bazen içinden değerli bir parça çıkar.",
            "Gümrükte sahibi çıkmayan koli: aynı modelden birkaç yeni saat. Vitrinde yer aç!",
            "Bir koleksiyonerin sandığı: hep aynı markadan saatler, şanslıysan markanın baş parçası.",
            "Şifresi unutulmuş çelik kasa. Ya neredeyse boş çıkar ya da büyük bir ikramiye. Yüksek risk!",
        };

        private static readonly string[] Contents =
        {
            "",
            "2-4 yıpranmış saat + 3-6 tamir malzemesi",
            "1-3 saat (biri iyi), bazen değerli bir parça",
            "3-5 yeni saat, çoğu aynı model",
            "tek markadan 2-3 saat, belki baş parça",
            "boş, bir saat ya da büyük ikramiye",
        };

        private static readonly string[][] SellerLines =
        {
            new string[0],
            new[] { "Ustam emekli oldu, tezgâhtaki çekmeceyi satıyoruz.", "Kapalıçarşı'daki eski dükkândan, toz içinde.", "Ne var ne yok bilmem, çekmeceyi komple veriyorum." },
            new[] { "Dedemin sandığından çıktı, açmaya kıyamadım.", "Rahmetli halamın kutusu, anahtarı kayıp.", "Kilidi açılmadı, olduğu gibi satıyorum." },
            new[] { "Gümrükte sahibi çıkmadı, koli olduğu gibi satılık.", "Kargo deposundan, etiketi silinmiş.", "Paletin üstünde 'saat' yazıyor, gerisini bilmiyoruz." },
            new[] { "Eniştem koleksiyon yapardı, hepsi aynı marka.", "Bir koleksiyonerin evinden çıktı, sandık kapalı.", "Sandığın içi kadife, gerisi sürpriz." },
            new[] { "Babamın kasası, şifreyi kimse bilmiyor.", "Kapanan bir kuyumcudan çıktı, açtırmadık.", "Ağır mı ağır, içinde bir şey var ama ne?" },
        };

        public static string Name(int kind) => Names[Clamp(kind)];
        public static string Icon(int kind) => Icons[Clamp(kind)];
        public static string Description(int kind) => Descriptions[Clamp(kind)];
        /// <summary>İçinden genelde ne çıktığı (lot kartında).</summary>
        public static string ContentsHint(int kind) => Contents[Clamp(kind)];
        /// <summary>Risk: 1 (hep ödediğine yakın çıkar) .. 5 (çoğu zaman boş, nadiren büyük ikramiye).</summary>
        public static int Risk(int kind) => Risks[Clamp(kind)];
        public const int MaxRisk = 5;

        /// <summary>Bu kutudan en fazla kaç saat çıkar (vitrin taşabilir: kutu için en az bir boş yer yeter).</summary>
        public static int MaxWatches(int kind) => MaxWatchCounts[Clamp(kind)];
        public const int MaxWatchesAny = 6;

        public static string SellerLine(int kind, Rng rng) => rng.Pick(SellerLines[Clamp(kind)]);

        public static string RarityName(BoxRarity r)
        {
            switch (r)
            {
                case BoxRarity.Efsane: return "EFSANE";
                case BoxRarity.Nadir: return "NADİR";
                case BoxRarity.Iyi: return "İYİ";
                default: return "SIRADAN";
            }
        }

        private static int Clamp(int kind) => kind < Drawer || kind > KindCount ? Drawer : kind;

        /// <summary>Bu kutu türü bu sınıfta mezata çıkabilir mi? (Kasa en ucuz semtte çıkmaz.)</summary>
        public static bool Allowed(int kind, int tier) => kind != Safe || tier >= 1;

        /// <summary>Mezat için rastgele bir kutu türü (exclude: aynı gün ikinci kutu başka türden olsun).</summary>
        public static int RollKind(Rng rng, int tier, int exclude = None)
        {
            var w = (int[])KindWeights.Clone();
            for (int k = Drawer; k <= KindCount; k++)
                if (k == exclude || !Allowed(k, tier)) w[k] = 0;
            return rng.WeightedIndex(w);
        }

        /// <summary>Rakiplerin bu kutuya çıkabileceği en yüksek fiyat, ortalama değerin katı olarak (alt, üst).</summary>
        public static void RivalRange(int kind, out double min, out double max)
        {
            switch (Clamp(kind))
            {
                case Drawer: min = 0.62; max = 0.98; break;
                case Pallet: min = 0.62; max = 0.98; break;
                case Heirloom: min = 0.55; max = 0.95; break;
                case Chest: min = 0.6; max = 0.98; break;
                default: min = 0.4; max = 0.88; break; // kasaya kimse fazla para bağlamak istemez
            }
        }

        // =====================================================================
        //  Kutuyu aç
        // =====================================================================

        /// <summary>Kutunun içeriği (tohum, tür ve sınıf belirler).</summary>
        public static BoxContents Open(int kind, int tier, int seed)
        {
            kind = Clamp(kind);
            tier = Catalog.ClampTier(tier);
            var rng = new Rng((ulong)(uint)seed * 2654435761UL + (ulong)(kind * 97 + tier * 13 + 1));
            var box = new BoxContents { Kind = kind, Tier = tier };
            switch (kind)
            {
                case Drawer: FillDrawer(box, rng, tier); break;
                case Heirloom: FillHeirloom(box, rng, tier); break;
                case Pallet: FillPallet(box, rng, tier); break;
                case Chest: FillChest(box, rng, tier); break;
                default: FillSafe(box, rng, tier); break;
            }
            Finish(box, StatsFor(kind, tier).High);
            return box;
        }

        /// <summary>Kutunun sürpriz parçasının sınıfı: bir üst sınıf (lüks sadece lüks kutularda, çok pahalı olmasın).</summary>
        private static int SurpriseTier(int tier) => tier >= 4 ? 4 : Math.Min(3, tier + 1);

        private static int Below(int tier, int by = 1) => Math.Max(0, tier - by);

        /// <summary>Saatçi çekmecesi: 2-4 yıpranmış saat (kutunun bir alt sınıfından), 3-6 malzeme; arada bir nadir mekanizma.</summary>
        private static void FillDrawer(BoxContents box, Rng rng, int tier)
        {
            int watches = rng.NextInt(2, 5);
            for (int i = 0; i < watches; i++)
            {
                var cond = rng.Chance(0.5) ? WatchCondition.Yipranmis : WatchCondition.Hasarli;
                box.Watches.Add(Make(rng, Below(tier), cond, (int)WatchDefect.Kirli, rng.Chance(0.25)));
            }
            int supplies = rng.NextInt(3, 7);
            for (int i = 0; i < supplies; i++) AddSupply(box, rng, rng.Chance(0.25) ? tier : Below(tier));
            if (rng.Chance(0.06))
            {
                var w = Make(rng, tier == 0 ? 1 : tier, WatchCondition.Hasarli, (int)(WatchDefect.Bozuk | WatchDefect.Kirli), true);
                w.Rare = true;
                box.Watches.Add(w);
            }
        }

        /// <summary>Miras kutusu: 1-3 saat (ilki çoğunlukla iyi durumda), az malzeme; arada bir değerli parça.</summary>
        private static void FillHeirloom(BoxContents box, Rng rng, int tier)
        {
            int watches = rng.NextInt(1, 4);
            for (int i = 0; i < watches; i++)
            {
                int t = i == 0 ? tier : Below(tier, rng.NextInt(1, 3));
                var cond = (WatchCondition)rng.WeightedIndex(new[] { 15, 35, 35, 15, 0 });
                box.Watches.Add(Make(rng, t, cond, 0, false));
            }
            int supplies = rng.NextInt(0, 3);
            for (int i = 0; i < supplies; i++) AddSupply(box, rng, Below(tier));
            if (rng.Chance(0.07))
            {
                var w = Make(rng, SurpriseTier(tier), rng.Chance(0.6) ? WatchCondition.Yipranmis : WatchCondition.Iyi, 0, false);
                w.Rare = true;
                box.Watches.Add(w);
            }
        }

        /// <summary>Kargo paleti: 3-5 yeni saat (çoğu aynı model); ıslanmışsa hepsi kirli; dipte ayrı bir koli olabilir.</summary>
        private static void FillPallet(BoxContents box, Rng rng, int tier)
        {
            int t = Below(tier);
            var models = Catalog.ModelsOfTier((WatchTier)t);
            var first = rng.Pick(models);
            var second = rng.Chance(0.3) ? rng.Pick(models) : first;
            bool wet = rng.Chance(0.25);
            int count = rng.NextInt(3, 6);
            for (int i = 0; i < count; i++)
            {
                var model = i % 3 == 2 ? second : first;
                var cond = wet ? WatchCondition.CokIyi : rng.Chance(0.6) ? WatchCondition.Sifir : WatchCondition.CokIyi;
                box.Watches.Add(new BoxWatch { ModelId = model.Id, Condition = cond, Defects = wet ? (int)WatchDefect.Kirli : 0 });
            }
            if (rng.Chance(0.06))
            {
                var model = rng.Pick(Catalog.ModelsOfTier((WatchTier)Math.Min(tier, 3)));
                box.Watches.Add(new BoxWatch { ModelId = model.Id, Condition = WatchCondition.Sifir, Rare = true });
            }
        }

        /// <summary>Koleksiyoner sandığı: tek markadan 2-3 saat; %15 markanın baş parçası.</summary>
        private static void FillChest(BoxContents box, Rng rng, int tier)
        {
            // Markayı seç: bu sınıfta markalı saat yoksa (markasız sınıf) bir üst sınıftan.
            WatchModel seedModel = null;
            for (int t = tier; t < Catalog.TierCount && seedModel == null; t++)
            {
                var branded = new List<WatchModel>();
                foreach (var m in Catalog.ModelsOfTier((WatchTier)t))
                    if (m.IsBranded) branded.Add(m);
                if (branded.Count > 0) seedModel = rng.Pick(branded);
            }
            if (seedModel == null) seedModel = rng.Pick(Catalog.ModelsOfTier((WatchTier)tier));
            string brand = seedModel.Brand;
            int top = Math.Max((int)seedModel.Tier, tier);

            var family = new List<WatchModel>();
            WatchModel flagship = null;
            int surprise = SurpriseTier(top);
            foreach (var m in Catalog.Models)
            {
                if (m.Brand != brand) continue;
                if ((int)m.Tier <= top) family.Add(m);
                if ((int)m.Tier <= surprise && (flagship == null || m.BasePrice > flagship.BasePrice)) flagship = m;
            }
            if (family.Count == 0) family.Add(seedModel);

            int count = rng.NextInt(2, 4);
            for (int i = 0; i < count; i++)
            {
                var model = i == 0 ? seedModel : rng.Pick(family);
                var cond = (WatchCondition)rng.WeightedIndex(new[] { 0, 30, 45, 25, 0 });
                box.Watches.Add(new BoxWatch { ModelId = model.Id, Condition = cond, Defects = Defects(rng, cond, false) });
            }
            if (rng.NextInt(0, 2) == 1) AddSupply(box, rng, Below(tier));
            if (flagship != null && rng.Chance(0.15))
            {
                var cond = rng.Chance(0.5) ? WatchCondition.Iyi : WatchCondition.CokIyi;
                box.Watches.Add(new BoxWatch { ModelId = flagship.Id, Condition = cond, Defects = Defects(rng, cond, false), Rare = true });
            }
        }

        /// <summary>Kilitli kasa: %45 neredeyse boş, %35 bir saat, %14 iki saat, %6 büyük ikramiye.</summary>
        private static void FillSafe(BoxContents box, Rng rng, int tier)
        {
            int roll = rng.WeightedIndex(new[] { 45, 35, 14, 6 });
            switch (roll)
            {
                case 0:
                    int supplies = rng.NextInt(1, 3);
                    for (int i = 0; i < supplies; i++) AddSupply(box, rng, Below(tier));
                    if (rng.Chance(0.5)) box.Watches.Add(Make(rng, Below(tier, 2), WatchCondition.Hasarli, (int)WatchDefect.Kirli, true));
                    break;
                case 1:
                    box.Watches.Add(Make(rng, tier, rng.Chance(0.5) ? WatchCondition.Iyi : WatchCondition.CokIyi, 0, false));
                    break;
                case 2:
                    box.Watches.Add(Make(rng, tier, rng.Chance(0.5) ? WatchCondition.CokIyi : WatchCondition.Sifir, 0, false));
                    box.Watches.Add(Make(rng, tier, WatchCondition.Iyi, 0, false));
                    break;
                default:
                    var w = Make(rng, SurpriseTier(tier), rng.Chance(0.5) ? WatchCondition.CokIyi : WatchCondition.Sifir, 0, false);
                    w.Rare = true;
                    box.Watches.Add(w);
                    break;
            }
        }

        private static BoxWatch Make(Rng rng, int tier, WatchCondition cond, int extraDefects, bool allowBroken)
        {
            var model = rng.Pick(Catalog.ModelsOfTier((WatchTier)Catalog.ClampTier(tier)));
            return new BoxWatch { ModelId = model.Id, Condition = cond, Defects = Defects(rng, cond, allowBroken) | extraDefects };
        }

        /// <summary>Saatin kusurları; bozuk saat (tamir aleti ister) yalnızca izin verilirse.</summary>
        private static int Defects(Rng rng, WatchCondition cond, bool allowBroken)
        {
            if (cond == WatchCondition.Sifir) return 0;
            int d = Repairs.Roll(rng, cond);
            if (!allowBroken) d &= ~(int)WatchDefect.Bozuk;
            return d;
        }

        private static void AddSupply(BoxContents box, Rng rng, int grade)
        {
            var defect = Repairs.All[rng.NextInt(0, Repairs.SupplyKinds)].Defect;
            box.SupplySlots.Add(Repairs.SupplySlot(defect, Math.Max(0, Math.Min(Repairs.SupplyGrades - 1, grade))));
        }

        /// <summary>Kartları hazırla: malzemeler türüne göre toplanır, her karta nadirlik verilir, değersizden değerliye sıralanır.</summary>
        private static void Finish(BoxContents box, long typicalHigh)
        {
            foreach (var w in box.Watches)
            {
                box.Items.Add(new BoxItem { Watch = w, Value = w.Value });
                if (w.Rare) box.Jackpot = true;
            }
            var counts = new SortedDictionary<int, int>();
            foreach (int s in box.SupplySlots) counts[s] = counts.TryGetValue(s, out int n) ? n + 1 : 1;
            foreach (var kv in counts)
            {
                var item = new BoxItem { Supply = kv.Key, Count = kv.Value };
                item.Value = Repairs.SupplyPrice(item.SupplyDefect, item.SupplyGrade) * kv.Value;
                box.Items.Add(item);
            }
            foreach (var item in box.Items)
                item.Rarity = RarityOf(item.Value, typicalHigh, item.IsWatch && item.Watch.Rare);
            // Kararlı sıralama: değer, sonra eklenme sırası
            var ordered = new List<BoxItem>(box.Items);
            var index = new Dictionary<BoxItem, int>();
            for (int i = 0; i < ordered.Count; i++) index[ordered[i]] = i;
            ordered.Sort((a, b) => a.Value != b.Value ? a.Value.CompareTo(b.Value) : index[a].CompareTo(index[b]));
            box.Items.Clear();
            box.Items.AddRange(ordered);
        }

        /// <summary>
        /// Kartın nadirliği: tek başına, bu tür kutuların iyi çıkanının (dörtte birlik en üst dilimin başı) ne kadarı.
        /// Sürpriz parça en az "nadir"; değerliyse "efsane".
        /// </summary>
        public static BoxRarity RarityOf(long value, long typicalHigh, bool surprise)
        {
            double r = typicalHigh > 0 ? (double)value / typicalHigh : 0;
            var rarity = r >= 1.5 ? BoxRarity.Efsane : r >= 0.5 ? BoxRarity.Nadir : r >= 0.15 ? BoxRarity.Iyi : BoxRarity.Siradan;
            if (surprise) rarity = r >= 0.8 ? BoxRarity.Efsane : rarity < BoxRarity.Nadir ? BoxRarity.Nadir : rarity;
            return rarity;
        }

        // =====================================================================
        //  Değer tahmini (mezat listesinde gösterilir)
        // =====================================================================

        private const int Samples = 1200;

        private sealed class Stats
        {
            public long Mean, Low, High;
        }

        private static readonly Dictionary<int, Stats> Cache = new Dictionary<int, Stats>();

        private static Stats StatsFor(int kind, int tier)
        {
            kind = Clamp(kind);
            tier = Catalog.ClampTier(tier);
            int key = kind * 10 + tier;
            lock (Cache)
            {
                if (Cache.TryGetValue(key, out var s)) return s;
            }
            // Ortalama hesabı nadirlik ister, nadirlik de ortalamayı: değerleri nadirlik vermeden topla.
            var values = new List<long>(Samples);
            double sum = 0;
            for (int i = 0; i < Samples; i++)
            {
                long v = RawValue(kind, tier, 100_000 + i);
                values.Add(v);
                sum += v;
            }
            values.Sort();
            var stats = new Stats
            {
                Mean = Money.RoundNice(sum / Samples),
                Low = Money.RoundNice(values[Samples / 4]),
                High = Money.RoundNice(values[Samples * 3 / 4]),
            };
            lock (Cache) Cache[key] = stats;
            return stats;
        }

        private static long RawValue(int kind, int tier, int seed)
        {
            var rng = new Rng((ulong)(uint)seed * 2654435761UL + (ulong)(kind * 97 + tier * 13 + 1));
            var box = new BoxContents { Kind = kind, Tier = tier };
            switch (kind)
            {
                case Drawer: FillDrawer(box, rng, tier); break;
                case Heirloom: FillHeirloom(box, rng, tier); break;
                case Pallet: FillPallet(box, rng, tier); break;
                case Chest: FillChest(box, rng, tier); break;
                default: FillSafe(box, rng, tier); break;
            }
            long v = 0;
            foreach (var w in box.Watches) v += w.Value;
            foreach (int s in box.SupplySlots) v += Repairs.SupplyPrice(Repairs.All[s / Repairs.SupplyGrades].Defect, s % Repairs.SupplyGrades);
            return v;
        }

        /// <summary>Kutunun ortalama değeri (aynı tür ve sınıftaki birçok kutunun ortalaması; önbellekli).</summary>
        public static long Estimate(int kind, int tier) => StatsFor(kind, tier).Mean;

        /// <summary>Kutuların yarısı bu aralıkta çıkar (alttan ve üstten dörtte biri dışarıda).</summary>
        public static void TypicalRange(int kind, int tier, out long low, out long high)
        {
            var s = StatsFor(kind, tier);
            low = s.Low;
            high = s.High;
        }
    }
}
