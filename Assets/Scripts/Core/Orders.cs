using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    public enum OrderStatus
    {
        Offered = 0,   // koleksiyoner bu sabah dükkânda, cevap bekliyor
        Accepted = 1,  // kabul edildi, süre işliyor
        Delivered = 2, // teslim edildi, ödül alındı
        Failed = 3,    // süre doldu ya da sahte saat verildi
        Declined = 4,  // oyuncu istemedi
    }

    /// <summary>Koleksiyonerin süreli özel siparişi (kaydedilir).</summary>
    [Serializable]
    public class CollectorOrder
    {
        public int status;          // OrderStatus
        public int offeredDay;
        public int days;            // kaç gün içinde (teklif günü dahil)
        public int category;        // WatchCategory
        public int minTier;
        public int minCondition;    // WatchCondition
        public bool flawless;       // hiç kusuru olmayacak (temiz, çizik yok...)
        public long reward;
        public int reputation;      // teslimde itibar ödülü
        public string name;         // koleksiyonerin adı (hitapla)
        public bool female;
        public int look;
        public int resultDay;       // teslim / başarısızlık günü
        public bool resultSeen;     // sonucu sabah notunda gösterildi mi

        public OrderStatus Status => (OrderStatus)status;
        public WatchCategory Category => (WatchCategory)category;
        public WatchTier MinTier => (WatchTier)minTier;
        public WatchCondition MinCondition => (WatchCondition)minCondition;
        public int LastDay => offeredDay + days - 1;
        public int DaysLeft(int today) => LastDay - today + 1;
    }

    /// <summary>
    /// Koleksiyoner siparişleri: arada bir sabah dükkâna bir koleksiyoner gelir ve "Bana 3 gün içinde altın kasalı,
    /// çalışır durumda bir saat bul" der. Kabul edersen süre işler; şartlara uyan saati vitrinden teslim edince
    /// piyasa değerinin çok üstünde ödül ve itibar alırsın. Süre dolarsa koleksiyoner küser (itibar kaybı).
    /// </summary>
    public static class Orders
    {
        public const double DailyChance = 0.12;
        public const int FirstDay = 4;
        public const int FailReputation = 3;
        public const int FakeReputation = 6;

        /// <summary>Saat siparişe uyuyor mu? (Sahte olduğu bilinen saat hiç uymaz.)</summary>
        public static bool Fits(CollectorOrder o, WatchItem w)
        {
            if (o == null || w == null || w.Model == null) return false;
            if (w.KnownFake || w.IsBroken) return false;
            if ((int)w.Model.Tier < o.minTier) return false;
            if (w.condition < o.minCondition) return false;
            if (o.flawless && w.defects != 0) return false;
            return Trends.Matches(w.Model, o.Category);
        }

        /// <summary>Koleksiyonerin isteği, tek cümle.</summary>
        public static string Request(CollectorOrder o)
        {
            string cond = o.flawless ? "tertemiz, hiç kusuru olmayan" : "çalışır durumda";
            string tier = o.minTier >= (int)WatchTier.Premium ? " " + Catalog.TierName(o.MinTier).ToLowerInvariant() + " ya da daha iyi"
                : o.minTier >= (int)WatchTier.OrtaSegment ? " en az orta segment"
                : "";
            return "Bana " + o.days + " gün içinde " + Trends.Adjective(o.Category) + ", " + cond + tier + " bir saat bul" +
                   (o.minCondition >= (int)WatchCondition.CokIyi ? " (durumu en az Çok İyi)" : "") + ". " +
                   Money.Format(o.reward) + " veririm!";
        }

        /// <summary>Kısa şart listesi: "Dalgıç · Orta segment+ · İyi+ · çalışır".</summary>
        public static string Summary(CollectorOrder o)
        {
            var parts = new List<string> { Trends.Name(o.Category) };
            if (o.minTier > 0) parts.Add(Catalog.TierName(o.MinTier) + "+");
            parts.Add(Catalog.ConditionName(o.MinCondition) + "+");
            parts.Add(o.flawless ? "kusursuz" : "çalışır");
            return string.Join("  ·  ", parts);
        }

        /// <summary>Model siparişe uyuyor mu (durum ve kusur saatin kendisine bakar, bkz. Fits)?</summary>
        public static bool ModelFits(CollectorOrder o, WatchModel model) =>
            o != null && model != null && (int)model.Tier >= o.minTier && Trends.Matches(model, o.Category);

        /// <summary>Siparişe uyan modellerden örnekler, ucuzdan pahalıya: oyuncu ne arayacağını bilsin.</summary>
        public static List<WatchModel> Examples(CollectorOrder o, int maxTier, int count = 3)
        {
            var list = new List<WatchModel>();
            foreach (var m in Catalog.Models)
                if ((int)m.Tier <= maxTier && ModelFits(o, m)) list.Add(m);
            list.Sort((a, b) => a.BasePrice != b.BasePrice ? a.BasePrice.CompareTo(b.BasePrice) : string.CompareOrdinal(a.Id, b.Id));
            if (list.Count > count) list.RemoveRange(count, list.Count - count);
            return list;
        }

        /// <summary>Bu sabah gelen koleksiyoner (gelmezse null). maxTier: dükkânın saat sınıfı sınırı.</summary>
        public static CollectorOrder Roll(Rng rng, int day, int maxTier, Rng nameRng)
        {
            if (day < FirstDay || !rng.Chance(DailyChance)) return null;
            maxTier = Catalog.ClampTier(maxTier);
            int minTier = Math.Max(0, maxTier - rng.NextInt(0, 2));

            var cats = new List<int>();
            for (int c = 0; c < Trends.CategoryCount; c++)
                if (Trends.Exists((WatchCategory)c, minTier, maxTier)) cats.Add(c);
            if (cats.Count == 0) return null;
            int cat = rng.Pick(cats);

            var o = new CollectorOrder
            {
                status = (int)OrderStatus.Offered,
                offeredDay = day,
                days = rng.NextInt(3, 5),
                category = cat,
                minTier = minTier,
                minCondition = rng.Chance(0.35) ? (int)WatchCondition.CokIyi : (int)WatchCondition.Iyi,
                flawless = rng.Chance(0.4),
            };

            // Ödül: şartlara uyan en ucuz saatin değerinin ~2 katı
            long cheapest = long.MaxValue;
            foreach (var m in Catalog.Models)
                if ((int)m.Tier >= minTier && (int)m.Tier <= maxTier && Trends.Matches(m, (WatchCategory)cat))
                    cheapest = Math.Min(cheapest, Catalog.MarketValue(m, o.MinCondition));
            o.reward = Money.RoundNice(cheapest * rng.NextRange(1.8, 2.5));
            o.reputation = 4 + 2 * minTier;

            o.female = nameRng.Chance(0.4);
            o.name = Dialogue.Address(Dialogue.RandomName(nameRng, o.female), o.female, AddressStyle.Kibar);
            o.look = nameRng.NextInt(0, int.MaxValue);
            return o;
        }
    }
}
