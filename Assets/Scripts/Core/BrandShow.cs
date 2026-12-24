using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>"Hangi Marka?"da gösterilen bir saat: dört şık ve öteki konukların ne zaman, ne yazdığı.</summary>
    public sealed class BrandRound
    {
        public WatchModel Model;
        public string[] Choices;     // dört marka
        public int Answer;           // doğru şıkkın sırası
        public int[] Picks;          // iki konuğun şıkkı
        public int[] Stages;         // iki konuğun yazdığı aşama (BrandShow.Stage)
        /// <summary>Telefondaki ustanın elediği iki şık.</summary>
        public int[] Removed;
    }

    /// <summary>Bir turun sonucu; sıra: 0 oyuncu, 1 ve 2 konuklar.</summary>
    public sealed class BrandTurn : ShowResult
    {
        public int Round;
        public string Brand;
        public string[] Picks;
        public int[] Stages;
        public bool[] Right;
        public int[] Points;
    }

    /// <summary>
    /// "Hangi Marka?": "Kaç Para Eder?" ile aynı stüdyoda, ayda bir başka salı sabahı. Marka yazısı saklanmış beş saat gelir.
    /// Saat üç aşamada açılır: karartı, kadran (marka bantlı), modelin adı. Ne kadar erken bilirsen o kadar çok puan;
    /// yanlış cevap puansızdır. Son saatte puanlar ikiye katlanır.
    /// </summary>
    public static class BrandShow
    {
        public const string Title = "Hangi Marka?";
        public const int Rounds = 5;
        public const int Stages = 3;
        public const int ChoiceCount = 4;
        /// <summary>Aşamaların puanı: karartı, bantlı kadran, model adı.</summary>
        public static readonly int[] StagePoints = { 3, 2, 1 };
        public static readonly string[] StageNames = { "Karartı", "Kadran", "Model adı" };

        /// <summary>Şu turda, şu aşamada doğru bilmenin puanı.</summary>
        public static int PointsAt(int round, int stage) => StagePoints[Math.Max(0, Math.Min(Stages - 1, stage))] * (round == Rounds - 1 ? 2 : 1);

        /// <summary>Kataloğun markaları (atölye saatleri ve markasızlar yok).</summary>
        public static List<string> Brands()
        {
            var list = new List<string>();
            foreach (var m in Catalog.Models)
                if (m.IsBranded && !list.Contains(m.Brand)) list.Add(m.Brand);
            return list;
        }

        private static void Shuffle<T>(Rng rng, List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.NextInt(0, i + 1);
                T t = list[i];
                list[i] = list[j];
                list[j] = t;
            }
        }

        public static List<BrandRound> Make(Rng rng, int maxTier, ShowGuest[] guests)
        {
            var rounds = new List<BrandRound>();
            var usedModels = new HashSet<string>();
            var usedBrands = new HashSet<string>();
            int top = Math.Max(1, Math.Min((int)WatchTier.UltraLuks, maxTier + 1));
            for (int i = 0; i < Rounds; i++)
            {
                int tier = i == Rounds - 1 ? top : Math.Max(1, Math.Min(top, 1 + i * Math.Max(1, top - 1) / (Rounds - 1) + rng.NextInt(0, 2)));
                var pool = new List<WatchModel>();
                // Aynı marka iki kez sorulmaz; marka biterse yalnız model yenilenir
                for (int pass = 0; pass < 2 && pool.Count == 0; pass++)
                    foreach (var m in Catalog.ModelsOfTier((WatchTier)tier))
                        if (m.IsBranded && !usedModels.Contains(m.Id) && (pass > 0 || !usedBrands.Contains(m.Brand))) pool.Add(m);
                var model = rng.Pick(pool);
                usedModels.Add(model.Id);
                usedBrands.Add(model.Brand);

                // Şaşırtmaca: önce yakın sınıfların markaları
                var near = new List<string>();
                var far = new List<string>();
                foreach (string b in Brands())
                {
                    if (b == model.Brand) continue;
                    bool close = false;
                    foreach (var m in Catalog.Models) if (m.Brand == b && Math.Abs((int)m.Tier - tier) <= 1) close = true;
                    (close ? near : far).Add(b);
                }
                Shuffle(rng, near);
                Shuffle(rng, far);
                near.AddRange(far);
                var choices = new List<string> { model.Brand, near[0], near[1], near[2] };
                Shuffle(rng, choices);
                var r = new BrandRound { Model = model, Choices = choices.ToArray(), Answer = choices.IndexOf(model.Brand), Picks = new int[2], Stages = new int[2] };
                var wrong = new List<int>();
                for (int k = 0; k < ChoiceCount; k++) if (k != r.Answer) wrong.Add(k);
                Shuffle(rng, wrong);
                r.Removed = new[] { wrong[0], wrong[1] };
                for (int g = 0; g < 2; g++)
                {
                    double know = Math.Max(0.4, 1 - guests[g].Error * 1.3);
                    double roll = rng.NextDouble();
                    int stage = roll < 0.14 ? 0 : roll < 0.62 ? 1 : 2;
                    double right = stage == 0 ? 0.42 : stage == 1 ? know * 0.85 : 0.5 + know * 0.45;
                    r.Stages[g] = stage;
                    r.Picks[g] = rng.Chance(right) ? r.Answer : wrong[rng.NextInt(0, wrong.Count)];
                }
                rounds.Add(r);
            }
            return rounds;
        }

        /// <summary>Tahtaya yazılan cevap: aşama ve şık tek sayıda saklanır.</summary>
        public static int Code(int stage, int choice) => stage * ChoiceCount + choice;
        public static int StageOf(int code) => code / ChoiceCount;
        public static int ChoiceOf(int code) => code % ChoiceCount;

        /// <summary>Bir turun puanları (0 oyuncu, 1 ve 2 konuklar).</summary>
        public static int[] Points(BrandRound r, int round, int code)
        {
            var p = new int[3];
            if (ChoiceOf(code) == r.Answer) p[0] = PointsAt(round, StageOf(code));
            for (int g = 0; g < 2; g++) if (r.Picks[g] == r.Answer) p[g + 1] = PointsAt(round, r.Stages[g]);
            return p;
        }
    }
}
