using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Günün havası: müşteri sayısını ve müşterilerin davranışını değiştiren olay.</summary>
    public sealed class DayEvent
    {
        public readonly string Id;
        public readonly string Name;
        public readonly string Description;
        public readonly string Icon;              // arayüz simgesi (Icons/<Icon>)
        public readonly int Weight;               // çıkma sıklığı
        public readonly double CustomerFactor;    // müşteri sayısı çarpanı
        public readonly double Willingness;       // alıcıların cömertliği (+/-)
        public readonly double SellerChance;      // satıcı gelme olasılığına eklenen
        public readonly double RichChance;        // bir üst sınıftan müşteri şansına eklenen
        public readonly bool Good;                // arayüzde yeşil mi kırmızı mı

        public DayEvent(string id, string name, string description, string icon, int weight, double customerFactor,
            double willingness, double sellerChance, double richChance, bool good)
        {
            Id = id;
            Name = name;
            Description = description;
            Icon = icon;
            Weight = weight;
            CustomerFactor = customerFactor;
            Willingness = willingness;
            SellerChance = sellerChance;
            RichChance = richChance;
            Good = good;
        }

        public bool IsQuiet => Id == DayEvents.NoneId;
    }

    /// <summary>
    /// Takvim ve günlük olaylar. Her gün aynı sayıda müşteri gelmesin diye müşteri sayısı
    /// haftanın gününe, günün olayına ve biraz da şansa göre değişir. Olay tohum + günden
    /// deterministik hesaplanır (kayda yazılmaz, kayıttan dönünce aynı olay görünür).
    /// </summary>
    public static class DayEvents
    {
        public const string NoneId = "none";
        private const int SaltDayEvent = 4;

        public static readonly string[] WeekdayNames =
            { "Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma", "Cumartesi", "Pazar" };

        // Hafta sonu çarşı kalabalık, pazartesi sakin.
        private static readonly double[] WeekdayFactors = { 0.85, 0.95, 1.0, 1.0, 1.1, 1.3, 1.2 };

        public static readonly IReadOnlyList<DayEvent> All = new List<DayEvent>
        {
            new DayEvent(NoneId, "Sıradan bir gün", "Bugün olağan bir gün.",
                "sun", 40, 1.0, 0, 0, 0, true),
            new DayEvent("yagmur", "Sağanak yağmur", "Yağmurda pek kimse dışarı çıkmaz.",
                "warning", 9, 0.7, 0, 0, 0, false),
            new DayEvent("maas", "Maaş günü", "Cüzdanlar dolu: alıcılar daha cömert.",
                "tag", 8, 1.1, 0.08, -0.08, 0, true),
            new DayEvent("turist", "Turist kafilesi", "Bir tur otobüsü yanaştı! Kalabalık ve varlıklı müşteriler.",
                "people", 7, 1.35, 0.03, -0.05, 0.10, true),
            new DayEvent("durgun", "Durgun piyasa", "Döviz oynadı, herkes temkinli. Alıcılar az ve pinti.",
                "arrowdown", 8, 0.8, -0.05, 0.05, 0, false),
            new DayEvent("koleksiyon", "Koleksiyoncu buluşması", "Yakında bir buluşma var; saatini satmak isteyen çok.",
                "search", 7, 1.0, 0, 0.22, 0.05, true),
            new DayEvent("hediye", "Hediye sezonu", "Sevgililer günü yaklaşıyor. Herkes hediye arıyor!",
                "sparkle", 6, 1.2, 0.04, -0.15, 0, true),
            new DayEvent("mac", "Derbi akşamı", "Herkes maça hazırlanıyor, sokaklar boş.",
                "flag", 6, 0.75, 0, 0, 0, false),
            new DayEvent("festival", "Sokak festivali", "Sokakta festival var, dükkâna akın var!",
                "megaphone", 4, 1.5, 0.02, 0, 0, true),
        };

        public static int WeekdayIndex(int day) => ((day - 1) % 7 + 7) % 7;

        public static string WeekdayName(int day) => WeekdayNames[WeekdayIndex(day)];

        public static double WeekdayFactor(int day) => WeekdayFactors[WeekdayIndex(day)];

        public static bool IsWeekend(int day) => WeekdayIndex(day) >= 5;

        public static DayEvent Get(string id)
        {
            foreach (var e in All)
                if (e.Id == id) return e;
            return All[0];
        }

        /// <summary>O günün olayı. İlk gün hep sakin geçer.</summary>
        public static DayEvent For(int seed, int day)
        {
            if (day <= 1) return All[0];
            var rng = Rng.For(seed, day, SaltDayEvent);
            var weights = new int[All.Count];
            for (int i = 0; i < weights.Length; i++) weights[i] = All[i].Weight;
            return All[rng.WeightedIndex(weights)];
        }
    }
}
