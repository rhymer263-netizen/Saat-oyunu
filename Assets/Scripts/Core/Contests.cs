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
    ///  - Ünlü usta ayda bir sabah dükkâna uğrar, seni kendi tezgâhına götürür. Önce saatin derdini bulursun (üç
    ///    muayeneden ikisi hakkın), sonra onarırsın (mini oyun, normalden hızlı olmak gerekir). 3 yıldızla geçersen
    ///    çıraklık defterine mühür basar ve sıradaki hediyesini verir.
    ///  - Tamirciler Kupası ayda bir: sekiz ustalık eleme ağacı (Tournament.cs). Üç turu da geçersen kupa dükkânının
    ///    rafına konur ve kalıcı itibar kazanırsın.
    /// </summary>
    public static class Contests
    {
        public const string MasterName = "Hikmet Usta";
        public const int MasterLook = 316;
        /// <summary>Sınavda mini oyun bu kadar zor (süre puanı bu katla hesaplanır).</summary>
        public const float ExamHardness = 1.35f;
        /// <summary>Saatin derdini doğru bilirsen usta acele ettirmez.</summary>
        public const float ExamKnownHardness = 1.15f;
        /// <summary>Teşhisten önce kaç muayene hakkın var.</summary>
        public const int ExamLooks = 2;
        public const int ExamGoodReputation = 4;   // 2 yıldız
        public const int ExamTryReputation = 1;

        public const float CompetitionHardness = 1.15f;
        public const int CompetitionRounds = 3;
        public static readonly int[] PlaceReputation = { 15, 6, 3 };
        public static readonly int[] PrizeMultiplier = { 6, 2, 0 };
        /// <summary>Her kupa anlaşmalarda +1 itibar şansına bu kadar ekler.</summary>
        public const double TrophyRepChance = 0.05;

        public static Customer Master() => new Customer { Index = -2, Name = MasterName, Look = MasterLook, Tier = WatchTier.Ekonomik, Persona = Persona.Emekli };

        public static readonly IReadOnlyList<RareTool> RareTools = new List<RareTool>
        {
            new RareTool("usta_lupu", "Hikmet Usta'nın Lupu", "search",
                "Bit pazarında +3 yakından bakma hakkı. Satıcının saatini incelerken sabrı tükenmez."),
            new RareTool("altin_tornavida", "Altın Tornavida", "wrench",
                "Kendi yaptığın bakımlarda 3 yıldız için %25 daha fazla süren olur."),
            new RareTool("cay_bardagi", "Ustanın Çay Bardağı", "heart",
                "Dükkânda ikram ettiğin çay müşteriyi yumuşatır: pazarlıkta +1 tur sabır."),
            new RareTool("usta_muhru", "Usta Mührü", "star",
                "Garanti kartlarına bastığın mühür güven verir: her anlaşmada +1 itibar şansı %8 artar."),
            new RareTool("isvicre_parca", "İsviçre Parça Seti", "box",
                "Premium ve lüks saatler için her türden 2'şer atölye malzemesi."),
        };

        // ------------------------------------------------------------------
        //  Çıraklık defteri

        /// <summary>Defterdeki mühür sayısına göre unvan.</summary>
        public static readonly string[] RankNames = { "Çırak", "Kalfa", "Usta", "Başusta" };
        private static readonly int[] RankSeals = { 0, 1, 3, 5 };
        /// <summary>Defterin bir sayfasındaki mühür yeri.</summary>
        public const int SealPage = 5;

        public static int Rank(int seals)
        {
            int r = 0;
            for (int i = 0; i < RankSeals.Length; i++) if (seals >= RankSeals[i]) r = i;
            return r;
        }

        public static string RankName(int seals) => RankNames[Rank(seals)];

        /// <summary>Sonraki unvana kaç mühür kaldı (0: en üstte).</summary>
        public static int SealsToNext(int seals)
        {
            int r = Rank(seals);
            return r + 1 < RankSeals.Length ? RankSeals[r + 1] - seals : 0;
        }

        /// <summary>Ustanın getirdiği saatin hikâyesi.</summary>
        public static readonly string[] ExamStories =
        {
            "Bu saat bir vapur kaptanındaydı evlat. Kırk yıl Boğaz'ı bununla geçti.",
            "Bunu bana ilk ustam bıraktı. Tamir eden ele yarar, derdi.",
            "Bir gelin getirdi bunu. Düğün sabahı babasının koluna takacakmış.",
            "Haydarpaşa'nın son makinistinindi. Treni hiç geç kaldırmamış.",
            "Bir öğretmen emekli olurken öğrencileri almış. Sınıfın ismi içinde yazar.",
            "Bunu Eminönü'nde bir balıkçı ağından çıkardı desem inanır mısın?",
            "Eski bir futbolcunun saati bu. Doksanıncı dakikayı hep doğru göstermiş.",
            "Komşumuz doktorundu. Kaç bebek bu saatle doğdu, sayısını bilen yok.",
        };

        /// <summary>Muayeneler: her biri bir ya da iki derdi ele verir.</summary>
        public enum Look { Dinle = 0, Isik = 1, Kayis = 2 }

        public static readonly string[] LookNames = { "Kulağına daya", "Işığa tut", "Kayışı yokla" };
        public static readonly string[] LookIcons = { "music", "sun", "watch" };

        /// <summary>Muayenede görülen: saatin gerçek derdine göre.</summary>
        public static string LookText(Look look, WatchDefect defect)
        {
            switch (look)
            {
                case Look.Dinle:
                    return defect == WatchDefect.Bozuk ? "Tik... tak... sonra uzun bir sessizlik. Makine takılıyor." : "Tıkır tıkır çalışıyor, makinesi sağlam.";
                case Look.Isik:
                    return defect == WatchDefect.Cizik ? "Işıkta camın üstünde ince ince çizgiler parladı."
                        : defect == WatchDefect.Kirli ? "Camın kenarında kir birikmiş, kadran buğulu görünüyor." : "Cam pırıl pırıl, kasada iz yok.";
                default:
                    return defect == WatchDefect.KayisEski ? "Kayış çatır çatır, dikişleri atmış." : "Kayış yumuşak, dikişleri sağlam.";
            }
        }

        /// <summary>Sınavın zorluğu: derdi bildiysen usta acele ettirmez.</summary>
        public static float HardnessOf(bool known) => known ? ExamKnownHardness : ExamHardness;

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
    }
}
