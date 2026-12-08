using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Ustanın sınavından kazanılan nadir alet ya da parça.</summary>
    public sealed class RareTool
    {
        public readonly string Id;
        public readonly string Name;
        public readonly string Icon;
        public readonly string Description;

        public RareTool(string id, string name, string icon, string description)
        {
            Id = id;
            Name = name;
            Icon = icon;
            Description = description;
        }
    }

    /// <summary>
    /// Usta-çırak sınavı ve tamirci yarışması.
    ///  - Ünlü usta ayda bir sabah dükkâna uğrar, zor bir tamir getirir (mini oyun, normalden hızlı olmak gerekir).
    ///    3 yıldızla geçersen nadir bir alet ya da parça hediye eder.
    ///  - Tamirci yarışması ayda bir: art arda üç tamir, süre yarışı. Puanın rakiplerle karşılaştırılır. Birinci
    ///    olursan kupa dükkânının rafına konur ve kalıcı itibar kazanırsın.
    /// </summary>
    public static class Contests
    {
        public const string MasterName = "Hikmet Usta";
        public const int MasterLook = 19451;
        /// <summary>Sınavda mini oyun bu kadar zor (süre puanı bu katla hesaplanır).</summary>
        public const float ExamHardness = 1.35f;
        public const int ExamGoodReputation = 4;   // 2 yıldız
        public const int ExamTryReputation = 1;

        public const float CompetitionHardness = 1.15f;
        public const int CompetitionRounds = 3;
        public static readonly int[] PlaceReputation = { 15, 6, 3 };
        public static readonly int[] PrizeMultiplier = { 6, 2, 0 };
        /// <summary>Her kupa anlaşmalarda +1 itibar şansına bu kadar ekler.</summary>
        public const double TrophyRepChance = 0.05;

        public static readonly string[] RivalNames = { "Tamirci Sabri", "Saatçi Nermin", "Usta Ferhat", "Genç Arda" };

        public static readonly IReadOnlyList<RareTool> RareTools = new List<RareTool>
        {
            new RareTool("usta_lupu", "Hikmet Usta'nın Lupu", "search",
                "Bit pazarında +3 yakından bakma hakkı. Satıcının saatini incelerken sabrı tükenmez."),
            new RareTool("altin_tornavida", "Altın Tornavida", "wrench",
                "Kendi yaptığın bakımlarda 3 yıldız için %25 daha fazla süren olur."),
            new RareTool("isvicre_parca", "İsviçre Parça Seti", "box",
                "Premium ve lüks saatler için her türden 2'şer atölye malzemesi."),
        };

        public static RareTool GetRareTool(string id)
        {
            foreach (var t in RareTools)
                if (t.Id == id) return t;
            return null;
        }

        /// <summary>Kendi bakımlarında mini oyunun zorluğu (altın tornavidayla daha rahat).</summary>
        public static float RepairHardness(IList<string> rareTools) =>
            rareTools != null && rareTools.Contains("altin_tornavida") ? 0.8f : 1f;

        /// <summary>Yarışmaya katılım ücreti (dükkânın sınıfına göre).</summary>
        public static long EntryFee(int maxTier) => Money.RoundNice(150 * Math.Pow(3.2, Math.Max(0, maxTier)));

        /// <summary>Sınavda ustanın getirdiği saat (kusurlu, pahalı bir model).</summary>
        public static WatchItem ExamWatch(Rng rng, int maxTier, out WatchDefect defect)
        {
            int tier = Math.Max(2, Math.Min((int)WatchTier.Luks, maxTier + 1));
            var model = rng.Pick(Catalog.ModelsOfTier((WatchTier)tier));
            var kinds = new[] { WatchDefect.Bozuk, WatchDefect.Cizik, WatchDefect.Kirli, WatchDefect.KayisEski };
            defect = kinds[rng.NextInt(0, rng.Chance(0.5) ? 1 : kinds.Length)];
            return new WatchItem
            {
                id = -1,
                modelId = model.Id,
                condition = (int)WatchCondition.Iyi,
                defects = (int)defect,
                serial = Fakes.MakeSerial(model, rng),
            };
        }

        /// <summary>Yarışmadaki üç tamir: her biri farklı bir kusur.</summary>
        public static List<WatchItem> CompetitionWatches(Rng rng, int maxTier, out List<WatchDefect> defects)
        {
            var kinds = new List<WatchDefect> { WatchDefect.Kirli, WatchDefect.Cizik, WatchDefect.KayisEski, WatchDefect.Bozuk };
            defects = new List<WatchDefect>();
            var watches = new List<WatchItem>();
            for (int i = 0; i < CompetitionRounds; i++)
            {
                var d = kinds[rng.NextInt(0, kinds.Count)];
                kinds.Remove(d);
                defects.Add(d);
                var model = rng.Pick(Catalog.ModelsOfTier((WatchTier)Math.Max(1, Math.Min(4, maxTier))));
                watches.Add(new WatchItem
                {
                    id = -2 - i,
                    modelId = model.Id,
                    condition = (int)WatchCondition.Iyi,
                    defects = (int)d,
                    serial = Fakes.MakeSerial(model, rng),
                });
            }
            return watches;
        }

        /// <summary>Rakiplerin puanları (0-1, ortalama).</summary>
        public static double[] RivalScores(Rng rng)
        {
            var s = new double[3];
            s[0] = rng.NextRange(0.78, 0.93);
            s[1] = rng.NextRange(0.66, 0.84);
            s[2] = rng.NextRange(0.5, 0.72);
            return s;
        }

        /// <summary>Oyuncunun derecesi (1..4).</summary>
        public static int Place(double playerScore, double[] rivals)
        {
            int place = 1;
            foreach (var r in rivals)
                if (r > playerScore) place++;
            return place;
        }
    }
}
