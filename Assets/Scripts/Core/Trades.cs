using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Takas: arada bir müşteri kendi saatini getirir ve vitrindeki bir saatini ister. Senin saatin etiket fiyatından
    /// verilir; pazarlık onun saatine kaç para sayacağın (takas değeri) üzerinedir. Aradaki farkı müşteri öder ya da
    /// (onun saati daha değerliyse) sen eklersin. Getirdiği saat de satıcılarınki gibi kusurlu ya da taklit olabilir.
    /// </summary>
    public static class Trades
    {
        /// <summary>Takas isteyen müşterilerin ilk gelebileceği gün.</summary>
        public const int FirstDay = 2;

        /// <summary>Bir müşterinin takasçı olma olasılığı (vitrinde ona uygun saat varsa).</summary>
        public const double Chance = 0.06;

        /// <summary>Takasçının saati çoğunlukla seninkinden ucuzdur ("üstüne para veririm"); bazen de pahalıdır.</summary>
        public const double UpgradeChance = 0.7;

        /// <summary>Onun saatinin değeri / senin saatinin etiketi.</summary>
        public const double UpgradeMin = 0.35, UpgradeMax = 0.85, DowngradeMin = 0.95, DowngradeMax = 1.45;

        /// <summary>
        /// Takasçı senin saatine en fazla piyasa değerinin bu katını sayar (rastgele arada): etiketin daha yüksekse
        /// "etiketiniz biraz yüksek" deyip bu fiyattan sayar.
        /// </summary>
        public const double LabelMin = 1.0, LabelMax = 1.2;

        /// <summary>Takasçıyla anlaşınca fazladan itibar (iki işlem birden: hem alış hem satış).</summary>
        public const int Reputation = 1;

        /// <summary>
        /// Takasta aradaki para: müşterinin ödediği (+) ya da senin eklediğin (-).
        /// label: senin saatinin etiketi, credit: onun saatine saydığın.
        /// </summary>
        public static long Cash(long label, long credit) => label - credit;

        /// <summary>"Üstüne 3.000 TL verir" / "3.000 TL eklersin" / "başa baş".</summary>
        public static string CashText(long cash)
        {
            if (cash > 0) return "müşteri üstüne " + Money.Format(cash) + " verir";
            if (cash < 0) return "sen " + Money.Format(-cash) + " eklersin";
            return "başa baş, para el değiştirmez";
        }

        // ---- Konuşmalar ({0}: takas değeri, {1}: istediği saat, {2}: kendi saati, {3}: aradaki para) ----

        private static readonly string[] OpeningUp =
        {
            "Vitrindeki {1} gözüme takıldı. Benim {2} saatimi {0} sayın, üstüne {3} vereyim, değişelim mi?",
            "Şu {1} için geldim. {2} saatimi {0}'ye alın, kalan {3}'yi nakit veririm.",
            "Bende bir {2} var, sıkıldım. {0} sayarsanız {1} için üstüne {3} öderim.",
        };

        private static readonly string[] OpeningDown =
        {
            "Paraya ihtiyacım var. {2} saatimi {0} sayın; {1} saatinizi alayım, aradaki {3}'yi siz verin.",
            "Takas yapalım mı? {2} benden, {1} sizden. Saatimi {0} sayarsanız farkı, {3}, siz ödersiniz.",
        };

        private static readonly string[] OpeningEven =
        {
            "{2} saatimi {1} ile değişelim mi? Başa baş, {0} sayın, kimse kimseye para vermesin.",
        };

        private static readonly string[] Counter =
        {
            "Peki, saatime {0} sayın, olsun.",
            "Bu saat az bulunur ama... {0} diyelim.",
            "Biraz iniyorum: {0}.",
            "{0} sayın, hemen değişelim.",
        };

        private static readonly string[] Floor =
        {
            "Saatime {0}'den azını sayamam.",
            "Son sözüm: {0}. Yoksa saatim bende kalsın.",
        };

        private static readonly string[] Insulted =
        {
            "O fiyata saatimi hurdacıya mı veriyorum? {0}.",
            "Saatimin kayışı bile o kadar eder! {0}.",
        };

        private static readonly string[] Halfway =
        {
            "Ortada buluşalım: {0} sayın, el sıkışalım.",
            "{0} derseniz takas tamam.",
        };

        private static readonly string[] Deal =
        {
            "Anlaştık! Yeni saatim hayırlı olsun.",
            "Harika takas oldu, hemen takıyorum!",
            "Eski saatime iyi bakın, hayırlı olsun!",
        };

        private static readonly string[] Leaves =
        {
            "Bu şartlarla takas olmaz. İyi günler.",
            "Saatim bende kalsın, başka yere sorarım.",
        };

        private static readonly string[] Rejected =
        {
            "Takas istemiyorsanız peki...",
            "Hmm, anladım. Saatim bende kalsın o zaman.",
        };

        private static readonly string[] SpotsFake =
        {
            "Bir dakika... Sizin {1} taklit! Takas falan yok, ben gidiyorum.",
            "{1} saatiniz sahte çıktı! Benim saatim orijinal, takas olmaz.",
        };

        private static readonly string[] HighLabel =
        {
            "Etiketiniz biraz yüksek; {1} saatinizi {0} sayalım. ",
            "{1} güzel ama o etiket fazla, ben {0} sayarım. ",
        };

        public static string OpeningLine(Rng rng, long credit, string wanted, string own, long cash, long tradePrice, long listPrice)
        {
            var lines = cash > 0 ? OpeningUp : cash < 0 ? OpeningDown : OpeningEven;
            string high = tradePrice < listPrice ? string.Format(rng.Pick(HighLabel), Money.Format(tradePrice), wanted) : "";
            return high + string.Format(rng.Pick(lines), Money.Format(credit), wanted, own, Money.Format(Math.Abs(cash)));
        }

        public static string CounterLine(Rng rng, long credit) => Say(rng, Counter, credit);
        public static string FloorLine(Rng rng, long credit) => Say(rng, Floor, credit);
        public static string InsultedLine(Rng rng, long credit) => Say(rng, Insulted, credit);
        public static string HalfwayLine(Rng rng, long credit) => Say(rng, Halfway, credit);
        public static string DealLine(Rng rng) => rng.Pick(Deal);
        public static string LeavesLine(Rng rng) => rng.Pick(Leaves);
        public static string RejectedLine(Rng rng) => rng.Pick(Rejected);
        public static string SpotsFakeLine(Rng rng, string watch) => string.Format(rng.Pick(SpotsFake), "", watch);

        private static string Say(Rng rng, IReadOnlyList<string> lines, long price) => string.Format(rng.Pick(lines), Money.Format(price));
    }
}
