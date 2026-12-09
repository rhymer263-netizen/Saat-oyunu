using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Kararsız müşterinin gösterilen saate tepkisi.</summary>
    public enum Taste
    {
        Like = 0,    // beğendi: hemen pazarlığa geçer
        Meh = 1,     // kararsız: "İKNA ET" ile bir kez ikna etmeyi deneyebilirsin
        Dislike = 2, // beğenmedi
    }

    /// <summary>Kararsız müşterinin ne kadar zor beğendiği (oyuncu görmez, konuşmasından sezer).</summary>
    public enum Pickiness
    {
        Kolay = 0,
        Normal = 1,
        Secici = 2,
        Begenmez = 3, // hepsine bakar, hiçbirini beğenmez
    }

    /// <summary>Beğenmeme (ya da kararsız kalma) sebebi.</summary>
    public enum TasteReason
    {
        None = 0,
        Broken = 1,
        TooExpensive = 2,
        Pricey = 3,
        TooSimple = 4,
        TooFancy = 5,
        Category = 6,
        Worn = 7,
        Fake = 8,
    }

    /// <summary>
    /// Ne alacağını bilmeyen müşteri: vitrinden ona saat gösterirsin. Beğenirse pazarlık başlar; kararsız kalırsa
    /// bir kez ikna etmeyi deneyebilirsin; birkaç saatten sonra sıkılıp gider. Bazısı hemen beğenir, bazısı hepsine
    /// bakıp hiçbirini beğenmez.
    /// </summary>
    public sealed class BrowseState
    {
        internal readonly List<int> ShownIds = new List<int>();
        internal readonly Dictionary<int, Taste> Reactions = new Dictionary<int, Taste>();
        internal readonly HashSet<int> Pitched = new HashSet<int>();

        internal Rng Rng;
        internal Pickiness Pickiness;
        internal WatchCategory[] Likes = new WatchCategory[0];
        internal WatchCategory[] Dislikes = new WatchCategory[0];
        internal double Willingness;
        internal bool Haggler;
        internal int Patience;

        /// <summary>Daha kaç saate bakar (gösterilen ve ikna denemesi tutmayan her saat bir azaltır).</summary>
        public int Left { get; internal set; }
        public int MaxLeft { get; internal set; }

        /// <summary>Hâlâ saat bakıyor (pazarlığa geçmedi, gitmedi).</summary>
        public bool Active { get; internal set; } = true;

        /// <summary>En son gösterilen saat (yoksa -1).</summary>
        public int LastShown { get; internal set; } = -1;
        public TasteReason LastReason { get; internal set; }

        /// <summary>Konuşmasından çıkan ipucu (ilk cümlesi).</summary>
        public string Hint { get; internal set; }

        public IReadOnlyList<int> Shown => ShownIds;
        public bool WasShown(int watchId) => ShownIds.Contains(watchId);

        public Taste? ReactionTo(int watchId)
        {
            Taste t;
            return Reactions.TryGetValue(watchId, out t) ? t : (Taste?)null;
        }

        /// <summary>Son gösterilen saatte kararsız kaldı ve henüz ikna denemedin.</summary>
        public bool CanPitch => Active && LastShown >= 0 && ReactionTo(LastShown) == Taste.Meh && !Pitched.Contains(LastShown);
    }

    public static class Browsing
    {
        public const int FirstDay = 3;
        /// <summary>Alıcıların ne kadarı kararsız gelir.</summary>
        public const double Chance = 0.14;
        public const int MinInventory = 2;

        /// <summary>İkna ederek satışta müşteri biraz daha az ister (pazarlıkta biraz daha sıkı).</summary>
        public const double PitchedWillingness = -0.04;
        /// <summary>İlk görüşte beğendiği saate biraz daha fazla verir.</summary>
        public const double LoveWillingness = 0.03;

        private static readonly int[] PickinessWeights = { 30, 36, 21, 13 };

        public static Pickiness RollPickiness(Rng rng, Persona persona)
        {
            var w = (int[])PickinessWeights.Clone();
            switch (persona)
            {
                case Persona.Turist: w[0] += 20; w[3] -= 6; break;
                case Persona.Merakli: w[2] += 18; w[0] -= 15; break;
                case Persona.Teyze: w[3] += 8; break;
                case Persona.IsInsani: w[0] += 10; w[2] += 6; break;
                case Persona.Sanatci: w[2] += 10; break;
            }
            return (Pickiness)rng.WeightedIndex(w);
        }

        public static int RollLooks(Rng rng, Pickiness p)
        {
            switch (p)
            {
                case Pickiness.Kolay: return rng.NextInt(3, 5);
                case Pickiness.Normal: return 4;
                case Pickiness.Secici: return 5;
                default: return rng.NextInt(4, 7);
            }
        }

        /// <summary>Beğenme eşiği ve kararsızlık eşiği (puan bunların üstündeyse beğenir / kararsız kalır).</summary>
        public static void Thresholds(Pickiness p, out double like, out double meh)
        {
            switch (p)
            {
                case Pickiness.Kolay: like = 0.6; meh = -1.0; break;
                case Pickiness.Normal: like = 1.4; meh = -0.4; break;
                case Pickiness.Secici: like = 2.2; meh = 0.2; break;
                default: like = double.MaxValue; meh = -0.2; break;
            }
        }

        public static double PitchChance(Pickiness p)
        {
            switch (p)
            {
                case Pickiness.Kolay: return 0.75;
                case Pickiness.Normal: return 0.5;
                case Pickiness.Secici: return 0.28;
                default: return 0.0;
            }
        }

        // =====================================================================
        //  Konuşma
        // =====================================================================

        private static readonly string[] Unsure =
        {
            "Ne alacağımı bilmiyorum açıkçası. ",
            "Bir saat almak istiyorum ama hangisi, bilmiyorum. ",
            "Şöyle bir bakınayım dedim. ",
            "Kararsızım, bana biraz yardım eder misiniz? ",
            "Saatten pek anlamam, siz bir şeyler gösterin. ",
            "Doğum günümde kendime bir şey alayım dedim ama aklımda bir model yok. ",
        };

        private static readonly string[] LikesHint =
        {
            "{2} saatlere bayılırım. ",
            "Hep {2} saatlere bakarım. ",
            "{2} bir şey olsa güzel olur. ",
        };

        private static readonly string[] DislikesHint =
        {
            "Ama {2} saatleri hiç sevmem. ",
            "Yalnız {2} olmasın lütfen. ",
        };

        private static readonly string[] EasyHint =
        {
            "Güzel bir şey olsun yeter, ben kolay beğenirim.",
            "Göz zevkinize güveniyorum!",
        };

        private static readonly string[] NormalHint =
        {
            "Gönlüme göre bir şey bulursam alırım.",
            "Bakalım neler var.",
        };

        private static readonly string[] PickyHint =
        {
            "Ama söyleyeyim, ben zor beğenirim.",
            "Kolay kolay beğenmem, baştan söyleyeyim.",
        };

        private static readonly string[] NeverHint =
        {
            "Eşim 'kendine bir saat al' dedi, ondan geldim aslında...",
            "Aslında saate ihtiyacım yok ama bir bakayım.",
            "Ben pek bir şey beğenmem ama bakalım.",
        };

        private static readonly string[] BudgetHint =
        {
            " Bütçem {0} civarı.",
            " {0} kadar harcayabilirim.",
            " Cebimde {0} var.",
        };

        private static readonly string[] Love =
        {
            "İşte bu! Şu {1} tam aradığım gibi. {0} veririm.",
            "Vay, bu çok güzelmiş! {1} için {0} olur mu?",
            "Tamam, buldum! {1}, {0}?",
            "Aa, bu bileğime çok yakıştı! {0} versem?",
        };

        private static readonly string[] Meh =
        {
            "Hmm... fena değil ama tam içime sinmedi.",
            "Güzel ama bilmiyorum... Kararsız kaldım.",
            "Olabilir de, olmayabilir de...",
            "Bir şey eksik gibi, ne bileyim.",
        };

        private static readonly string[] MehPricey =
        {
            "Güzel ama bütçemi biraz zorluyor...",
            "Bu biraz pahalı sanki, emin olamadım.",
        };

        private static readonly string[] MehSimple =
        {
            "Hoş ama biraz sade kaldı sanki.",
        };

        private static readonly string[] PitchWin =
        {
            "Haklısınız aslında... Bileğimde güzel durdu. {0} olur mu?",
            "Siz öyle anlatınca... Tamam, {1} için {0} veririm.",
            "İkna oldum! {0} diyelim.",
            "Tamam, gönlüm yattı. {0}?",
        };

        private static readonly string[] PitchFail =
        {
            "Yok, ne deseniz içime sinmiyor.",
            "Anlatışınız güzel ama ben almayayım bunu.",
            "Siz satıcısınız, öyle dersiniz tabii...",
            "Bilmiyorum, olmadı sanki.",
        };

        private static readonly string[] GiveUp =
        {
            "Hepsine baktım ama hiçbiri içime sinmedi. Kusura bakmayın.",
            "Kafam karıştı, bir düşüneyim, belki sonra gelirim.",
            "Bugün beğenme günüm değilmiş, hoşça kalın.",
            "Hepsi güzel ama hiçbiri benim değil. İyi günler.",
        };

        private static readonly string[] NothingLeft =
        {
            "Başka saatiniz yok galiba. Teşekkürler, hoşça kalın.",
            "Vitrinin hepsine baktık. Ben bir düşüneyim.",
        };

        public static string Hint(Rng rng, Pickiness p, WatchCategory[] likes, WatchCategory[] dislikes, long budget)
        {
            string s = rng.Pick(Unsure);
            if (likes.Length > 0) s += Capital(string.Format(rng.Pick(LikesHint), "", "", Trends.Adjective(likes[0])));
            if (dislikes.Length > 0) s += string.Format(rng.Pick(DislikesHint), "", "", Trends.Adjective(dislikes[0]));
            switch (p)
            {
                case Pickiness.Kolay: s += rng.Pick(EasyHint); break;
                case Pickiness.Normal: s += rng.Pick(NormalHint); break;
                case Pickiness.Secici: s += rng.Pick(PickyHint); break;
                default: s += rng.Pick(NeverHint); break;
            }
            s += string.Format(rng.Pick(BudgetHint), Money.Format(budget));
            return s;
        }

        internal static IReadOnlyList<string> LoveLines => Love;
        internal static IReadOnlyList<string> PitchWinLines => PitchWin;
        internal static IReadOnlyList<string> PitchFailLines => PitchFail;
        internal static IReadOnlyList<string> GiveUpLines => GiveUp;
        internal static IReadOnlyList<string> NothingLeftLines => NothingLeft;

        internal static IReadOnlyList<string> MehLines(TasteReason reason)
        {
            switch (reason)
            {
                case TasteReason.Pricey: return MehPricey;
                case TasteReason.TooSimple: return MehSimple;
                default: return Meh;
            }
        }

        public static string DislikeLine(Rng rng, TasteReason reason, WatchCategory? category)
        {
            switch (reason)
            {
                case TasteReason.Broken: return rng.Pick(new[] { "Bu saat çalışmıyor ki!", "Akrebi yelkovanı durmuş bunun." });
                case TasteReason.TooExpensive: return rng.Pick(new[] { "Yok yok, bu bütçemi çok aşar.", "Bunun fiyatını duyunca başım döndü." });
                case TasteReason.TooSimple: return rng.Pick(new[] { "Bu bana biraz basit kaldı.", "Daha iddialı bir şey olsun." });
                case TasteReason.TooFancy: return rng.Pick(new[] { "Bu bana fazla gösterişli.", "Ben bunu taksam herkes bakar, olmaz." });
                case TasteReason.Category:
                    return category.HasValue
                        ? Capital(Trends.Adjective(category.Value)) + rng.Pick(new[] { " saat sevmem ben.", " saat bana göre değil." })
                        : "Bu tarz bana göre değil.";
                case TasteReason.Fake: return rng.Pick(new[] { "Bunun sahte olduğu belli, istemem.", "Taklit saat mi gösteriyorsunuz bana?" });
                case TasteReason.Worn: return rng.Pick(new[] { "Çok yıpranmış bu, olmaz.", "Kasası çizik içinde, istemem." });
                default: return rng.Pick(new[] { "Yok, bu bana göre değil.", "Hiç içim ısınmadı.", "Bu olmadı." });
            }
        }

        private static string Capital(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            char c = s[0];
            string up = c == 'i' ? "İ" : c == 'ı' ? "I" : char.ToUpperInvariant(c).ToString();
            return up + s.Substring(1);
        }
    }
}
