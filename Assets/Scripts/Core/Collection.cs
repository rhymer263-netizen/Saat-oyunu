using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    public enum CollectionSetKind
    {
        Brand = 0,    // bir markanın bütün modelleri
        Category = 1, // bir kategoriden (dalgıç, kronograf...) üç farklı model
        Ladder = 2,   // her sınıftan birer saat
    }

    /// <summary>Koleksiyon seti: tamamlanınca bir kerelik ödül, tamamken prestij ve ziyaretçi geliri artar.</summary>
    public sealed class CollectionSet
    {
        public readonly string Id;
        public readonly string Name;
        public readonly CollectionSetKind Kind;
        public readonly string Brand;            // Brand türünde
        public readonly WatchCategory Category;  // Category türünde
        public readonly int Reputation;

        public CollectionSet(string id, string name, CollectionSetKind kind, string brand, WatchCategory category, int reputation)
        {
            Id = id;
            Name = name;
            Kind = kind;
            Brand = brand;
            Category = category;
            Reputation = reputation;
        }

        /// <summary>Tamamlamak için gereken saat sayısı.</summary>
        public int Needed
        {
            get
            {
                switch (Kind)
                {
                    case CollectionSetKind.Brand: return Math.Min(Collection.BrandSetMax, Collection.BrandModels(Brand).Count);
                    case CollectionSetKind.Category: return Collection.CategoryNeeded;
                    default: return Collection.LadderTiers;
                }
            }
        }

        public string Description
        {
            get
            {
                switch (Kind)
                {
                    case CollectionSetKind.Brand:
                        return (Brand.Length == 0 ? "Markasız saatlerin" : Brand + " markasının") +
                               (Collection.BrandModels(Brand).Count > Needed ? " " + Needed + " farklı modeli." : " bütün modelleri (" + Needed + ").");
                    case CollectionSetKind.Category:
                        return Collection.CategoryNeeded + " farklı " + Trends.Adjective(Category) + " saat.";
                    default:
                        return "Her sınıftan birer saat: markasızdan lükse.";
                }
            }
        }
    }

    /// <summary>
    /// Koleksiyon (müze duvarı): vitrinden seçtiğin saatleri satıştan çekip sergilersin.
    ///  - Koleksiyondaki saat satılmaz, vitrinde yer kaplamaz, gece hırsızı ona dokunamaz (evdeki kasada durur).
    ///  - Her gün ziyaretçiler gelir: koleksiyonun değerinin binde biri kadar bilet geliri (tamam setlerle artar).
    ///  - Prestij (sınıf, tam takım ve sıfır saatler, tamamlanan setler) zengin müşteri getirir.
    ///  - Setler: bir markanın bütün modelleri (en çok 6 farklı model), bir kategoriden üç model, her sınıftan bir saat. İlk tamamlanışta
    ///    ödül (setteki saatlerin değerinin %5'i ve itibar).
    ///  - Taklidi koleksiyona koyarsan gelen meraklılardan biri anlayabilir: itibar kaybı.
    ///  - Yer sayısı itibarla artar. Saat istenince vitrine geri alınır.
    /// </summary>
    public static class Collection
    {
        public const int BaseSlots = 4;
        public const int MaxSlots = 12;
        public const int ReputationPerSlot = 75;
        public const double DailyIncomeRate = 0.001;
        public const double SetIncomeBonus = 0.1;
        public const int SetPrestige = 5;
        public const double SetRewardRate = 0.05;
        public const int CategoryNeeded = 3;
        /// <summary>Sınıf Merdiveni: markasızdan lükse beş sınıf (ultra lüks da bir basamak sayılır).</summary>
        public const int LadderTiers = 5;
        public const int BrandSetMax = 6;     // marka setinde en çok bu kadar model istenir (fazlası varsa herhangi 6'sı)
        public const double FakeSpotChance = 0.08;
        public const int FakeReputation = 3;
        /// <summary>Prestij başına zengin müşteri şansı (üst sınır RichMax).</summary>
        public const double RichPerPrestige = 0.004;
        public const double RichMax = 0.12;

        private static readonly int[] TierPrestige = { 1, 2, 3, 5, 8, 14 };

        public static int Capacity(int reputation) => Math.Min(MaxSlots, BaseSlots + Math.Max(0, reputation) / ReputationPerSlot);

        /// <summary>Bir sonraki yer için gereken itibar (en üstteyse -1).</summary>
        public static int NextSlotReputation(int reputation)
        {
            if (Capacity(reputation) >= MaxSlots) return -1;
            return (Capacity(reputation) - BaseSlots + 1) * ReputationPerSlot;
        }

        /// <summary>Saatin prestij puanı: sınıfı, tam takım olması, sıfır olması.</summary>
        public static int Prestige(WatchItem w)
        {
            if (w == null || w.Model == null || w.KnownFake) return 0;
            int p = TierPrestige[Catalog.ClampTier((int)w.Model.Tier)];
            if (FullSet.Applies(w.Model)) p += (w.box ? 1 : 0) + (w.papers ? 1 : 0);
            if (w.Condition == WatchCondition.Sifir && w.defects == 0) p += 1;
            return p;
        }

        // ------------------------------------------------------------------
        //  Setler
        // ------------------------------------------------------------------

        public static readonly IReadOnlyList<CollectionSet> Sets = BuildSets();

        private static List<CollectionSet> BuildSets()
        {
            var list = new List<CollectionSet>();
            var brands = new List<string>();
            foreach (var m in Catalog.Models)
                if (!brands.Contains(m.Brand)) brands.Add(m.Brand);
            foreach (string b in brands)
            {
                if (BrandModels(b).Count < 2) continue;
                list.Add(new CollectionSet("marka_" + (b.Length == 0 ? "markasiz" : b.ToLowerInvariant()),
                    b.Length == 0 ? "Markasız Klasikler" : b + " Ailesi", CollectionSetKind.Brand, b, 0, 5));
            }
            for (int c = 0; c < Trends.CategoryCount; c++)
            {
                var cat = (WatchCategory)c;
                list.Add(new CollectionSet("kategori_" + c, Trends.Name(cat), CollectionSetKind.Category, "", cat, 3));
            }
            list.Add(new CollectionSet("merdiven", "Sınıf Merdiveni", CollectionSetKind.Ladder, "", 0, 8));
            return list;
        }

        public static CollectionSet GetSet(string id)
        {
            foreach (var s in Sets)
                if (s.Id == id) return s;
            return null;
        }

        public static List<WatchModel> BrandModels(string brand)
        {
            var list = new List<WatchModel>();
            foreach (var m in Catalog.Models)
                if (m.Brand == brand) list.Add(m);
            return list;
        }

        /// <summary>Koleksiyondaki (sahte olduğu bilinmeyen) saatlerden bu sete sayılanlar: farklı modeller.</summary>
        public static List<WatchItem> Contributing(CollectionSet set, IList<WatchItem> collection)
        {
            var result = new List<WatchItem>();
            var models = new HashSet<string>();
            var tiers = new HashSet<int>();
            foreach (var w in collection)
            {
                if (w == null || w.Model == null || w.KnownFake) continue;
                bool fits;
                switch (set.Kind)
                {
                    case CollectionSetKind.Brand:
                        fits = w.Model.Brand == set.Brand && !models.Contains(w.modelId);
                        break;
                    case CollectionSetKind.Category:
                        fits = Trends.Matches(w.Model, set.Category) && !models.Contains(w.modelId);
                        break;
                    default:
                        fits = !tiers.Contains((int)w.Model.Tier);
                        break;
                }
                if (!fits) continue;
                models.Add(w.modelId);
                tiers.Add((int)w.Model.Tier);
                result.Add(w);
            }
            return result;
        }

        public static int Progress(CollectionSet set, IList<WatchItem> collection)
        {
            return Math.Min(set.Needed, Contributing(set, collection).Count);
        }

        public static bool Complete(CollectionSet set, IList<WatchItem> collection)
        {
            return Progress(set, collection) >= set.Needed;
        }

        /// <summary>Şu an tamam olan setler.</summary>
        public static List<CollectionSet> CompleteSets(IList<WatchItem> collection)
        {
            var list = new List<CollectionSet>();
            foreach (var s in Sets)
                if (Complete(s, collection)) list.Add(s);
            return list;
        }

        /// <summary>İlk tamamlanışın para ödülü: setteki saatlerin değerinin %5'i.</summary>
        public static long SetReward(CollectionSet set, IList<WatchItem> collection)
        {
            long sum = 0;
            var items = Contributing(set, collection);
            for (int i = 0; i < Math.Min(items.Count, set.Needed); i++) sum += items[i].MarketValue;
            return Money.RoundNice(sum * SetRewardRate);
        }

        public static int TotalPrestige(IList<WatchItem> collection)
        {
            int p = 0;
            foreach (var w in collection) p += Prestige(w);
            p += SetPrestige * CompleteSets(collection).Count;
            return p;
        }

        public static long TotalValue(IList<WatchItem> collection)
        {
            long sum = 0;
            foreach (var w in collection) sum += w.MarketValue;
            return sum;
        }

        /// <summary>Günlük ziyaretçi (bilet) geliri.</summary>
        public static long DailyIncome(IList<WatchItem> collection)
        {
            if (collection.Count == 0) return 0;
            double rate = DailyIncomeRate * (1 + SetIncomeBonus * CompleteSets(collection).Count);
            return Math.Max(10, Money.RoundNice(TotalValue(collection) * rate));
        }

        /// <summary>Prestijin getirdiği zengin müşteri şansı.</summary>
        public static double RichChance(int prestige) => Math.Min(RichMax, Math.Max(0, prestige) * RichPerPrestige);

        public static readonly string[] FakeSpottedLines =
        {
            "Koleksiyonunu gezen emekli bir saatçi {0} saatine uzun uzun baktı: \"Evladım, bu taklit.\" Ziyaretçiler fısıldaştı.",
            "Müze duvarını gezen bir koleksiyoncu {0} saatinin sahte olduğunu fark etti ve Saatgram'a yazdı.",
        };
    }
}
