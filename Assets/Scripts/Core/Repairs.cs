using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Saatin giderilebilir kusurları (bir saatte birden fazlası olabilir).</summary>
    [Flags]
    public enum WatchDefect
    {
        None = 0,
        Kirli = 1,      // kir, toz, parmak izi
        Cizik = 2,      // camda / kasada çizikler
        KayisEski = 4,  // kayış yıpranmış ya da kopuk
        Bozuk = 8,      // çalışmıyor (makine arızası)
    }

    /// <summary>Bakım mini oyununun sonucu.</summary>
    public enum RepairGrade
    {
        Failed = 0,  // tamir tutmadı (yalnızca bozuk saatte): para gitti, saat hâlâ bozuk
        Ok = 1,      // iş bitti, bonus yok (ustaya verince de böyle)
        Good = 2,    // temiz iş: değer +%2
        Perfect = 3, // kusursuz iş: değer +%4
    }

    /// <summary>Bir aletin kilidini açmak için yapılmış olması gereken bakım sayısı (ör. 4 temizlik).</summary>
    public readonly struct RepairNeed
    {
        public readonly WatchDefect Defect;
        public readonly int Count;

        public RepairNeed(WatchDefect defect, int count)
        {
            Defect = defect;
            Count = count;
        }
    }

    /// <summary>Eksik atölye malzemesi: hangi bakım, hangi kalite, kaç adet.</summary>
    public readonly struct SupplyNeed
    {
        public readonly WatchDefect Defect;
        public readonly int Grade;
        public readonly int Count;

        public SupplyNeed(WatchDefect defect, int grade, int count)
        {
            Defect = defect;
            Grade = grade;
            Count = count;
        }

        public long Cost => Repairs.SupplyPrice(Defect, Grade) * Count;

        /// <summary>"2 Standart solüsyon" gibi kısa yazı.</summary>
        public string ShortText => Count + " " + Repairs.SupplyGradeName(Grade) + " " + Repairs.SupplyShortName(Defect);
    }

    /// <summary>Atölye aleti: bir bakımı yapabilmek için gerekir (temizlik için alet gerekmez).</summary>
    public sealed class ToolDef
    {
        public readonly string Id;
        public readonly WatchDefect Defect;   // hangi bakımı açar
        public readonly string Name;
        public readonly string Icon;
        public readonly string Description;
        public readonly long Cost;
        /// <summary>Tecrübe şartı: bu kadar bakım yapmadan alet satışa çıkmaz.</summary>
        public readonly IReadOnlyList<RepairNeed> Needs;

        public ToolDef(string id, WatchDefect defect, string name, string icon, string description, long cost, params RepairNeed[] needs)
        {
            Id = id;
            Defect = defect;
            Name = name;
            Icon = icon;
            Description = description;
            Cost = cost;
            Needs = needs ?? new RepairNeed[0];
        }
    }

    /// <summary>Bir kusuru gideren bakım işlemi.</summary>
    public sealed class RepairDef
    {
        public readonly WatchDefect Defect;
        public readonly string DefectName;   // "Kirli"
        public readonly string Name;         // "Temizlik"
        public readonly string Icon;         // arayüz simgesi
        public readonly string Description;
        public readonly double CostRate;     // modelin sıfır fiyatına oranla bedel
        public readonly long MinCost;
        public readonly double ValueMultiplier; // kusur varken değer çarpanı

        public RepairDef(WatchDefect defect, string defectName, string name, string icon, string description, double costRate,
            long minCost, double valueMultiplier)
        {
            Defect = defect;
            DefectName = defectName;
            Name = name;
            Icon = icon;
            Description = description;
            CostRate = costRate;
            MinCost = minCost;
            ValueMultiplier = valueMultiplier;
        }
    }

    /// <summary>
    /// Kusurlu saatler ve bakım: satıcılar bazen kirli, çizik, kayışı eskimiş ya da bozuk saat getirir. Kusurlu
    /// saatin piyasa değeri düşüktür; atölyede bakımını yapınca değeri yerine gelir. Bozuk saati alıcılar almaz.
    /// </summary>
    public static class Repairs
    {
        public static readonly IReadOnlyList<RepairDef> All = new List<RepairDef>
        {
            new RepairDef(WatchDefect.Kirli, "Kirli", "Temizlik", "sparkle",
                "Kasa, kayış ve cam fırçayla, ultrasonik banyoda temizlenir.", 0.02, 10, 0.88),
            new RepairDef(WatchDefect.Cizik, "Çizik", "Pasta-Polisaj", "sun",
                "Kasa ve cam pastayla parlatılır, çizikler kaybolur.", 0.04, 20, 0.85),
            new RepairDef(WatchDefect.KayisEski, "Kayışı eski", "Kayış Değişimi", "watch",
                "Yıpranmış kayış çıkarılır, yenisi takılır.", 0.04, 20, 0.9),
            new RepairDef(WatchDefect.Bozuk, "Bozuk", "Tamir", "hammer",
                "Makine açılır, arızalı parça değişir, ayarı yapılır. Bozuk saati kimse almaz!", 0.12, 30, 0.45),
        };

        /// <summary>
        /// Atölye aletleri. Başta yalnızca temizlik yapılabilir; diğer bakımlar için aleti alman gerekir. Aletler
        /// tecrübeyle (yapılan bakım sayısıyla) satışa çıkar ve bütün dükkânlarında geçerlidir:
        /// kayış seti 4 temizlikten, polisaj motoru 10 temizlik + 3 kayış değişiminden, saatçi tezgâhı 5 pasta-polisajdan sonra.
        /// </summary>
        public static readonly IReadOnlyList<ToolDef> Tools = new List<ToolDef>
        {
            new ToolDef("kayis_seti", WatchDefect.KayisEski, "Kayış Pim Seti", "watch",
                "Yay pimi çubuğu ve kayış takımı: eskiyen kayışları değiştirirsin.", 600,
                new RepairNeed(WatchDefect.Kirli, 4)),
            new ToolDef("polisaj", WatchDefect.Cizik, "Polisaj Motoru", "sun",
                "Pasta, keçe ve motor: kasa ve camdaki çizikleri giderirsin.", 2_500,
                new RepairNeed(WatchDefect.Kirli, 10), new RepairNeed(WatchDefect.KayisEski, 3)),
            new ToolDef("saatci_tezgahi", WatchDefect.Bozuk, "Saatçi Tezgâhı", "hammer",
                "Kapak açacağı, ince tornavidalar, cımbız, yedek parça: bozuk saatleri tamir edersin.", 9_000,
                new RepairNeed(WatchDefect.Cizik, 5)),
        };

        /// <summary>Sayaçta kullanılan ad: "temizlik", "kayış değişimi", "pasta-polisaj", "tamir".</summary>
        public static string CountName(WatchDefect defect)
        {
            switch (defect)
            {
                case WatchDefect.Kirli: return "temizlik";
                case WatchDefect.Cizik: return "pasta-polisaj";
                case WatchDefect.KayisEski: return "kayış değişimi";
                case WatchDefect.Bozuk: return "tamir";
                default: return "bakım";
            }
        }

        // ------------------------------------------------------------------
        //  Atölye malzemesi: bakımı kendin yaparken (mini oyun) stoktan bir adet harcanır.
        //  Toptancıdan toplu alınır; ustaya vermekten ucuzdur. Saatin sınıfına göre kalitesi değişir.
        // ------------------------------------------------------------------

        /// <summary>Malzeme kalitesi sayısı (saat sınıfı başına bir kalite: Markasız..Lüks).</summary>
        public const int SupplyGrades = 5;
        public const int SupplyKinds = 4;
        public const int SupplySlots = SupplyGrades * SupplyKinds;

        /// <summary>Malzeme ustanın aldığının bu oranına gelir (toptan alış).</summary>
        public const double SupplyDiscount = 0.6;

        private static readonly string[] GradeNames = { "Basit", "Standart", "Kaliteli", "Premium", "Lüks" };
        private static readonly long[] GradeRefPrice = { 400, 2_700, 10_000, 60_000, 1_500_000 };

        public static string SupplyGradeName(int grade) => GradeNames[Math.Max(0, Math.Min(SupplyGrades - 1, grade))];

        public static string SupplyName(WatchDefect defect)
        {
            switch (defect)
            {
                case WatchDefect.Kirli: return "Temizlik Solüsyonu";
                case WatchDefect.Cizik: return "Polisaj Pastası";
                case WatchDefect.KayisEski: return "Yedek Kayış";
                case WatchDefect.Bozuk: return "Yedek Parça Kiti";
                default: return "Malzeme";
            }
        }

        /// <summary>Raftaki kısa adı: solüsyon, pasta, kayış, parça kiti.</summary>
        public static string SupplyShortName(WatchDefect defect)
        {
            switch (defect)
            {
                case WatchDefect.Kirli: return "solüsyon";
                case WatchDefect.Cizik: return "pasta";
                case WatchDefect.KayisEski: return "kayış";
                case WatchDefect.Bozuk: return "parça kiti";
                default: return "malzeme";
            }
        }

        public static string SupplyIcon(WatchDefect defect) => Get(defect)?.Icon ?? "wrench";

        /// <summary>Saat için gereken malzeme kalitesi (sınıfına göre).</summary>
        public static int SupplyGrade(WatchModel model) => model == null ? 0 : Math.Max(0, Math.Min(SupplyGrades - 1, (int)model.Tier));

        public static int KindIndex(WatchDefect defect)
        {
            for (int i = 0; i < All.Count; i++)
                if (All[i].Defect == defect) return i;
            return -1;
        }

        public static int SupplySlot(WatchDefect defect, int grade) => KindIndex(defect) * SupplyGrades + grade;

        /// <summary>Bir adet malzemenin toptancı fiyatı.</summary>
        public static long SupplyPrice(WatchDefect defect, int grade)
        {
            var def = Get(defect);
            if (def == null) return 0;
            grade = Math.Max(0, Math.Min(SupplyGrades - 1, grade));
            return Math.Max(5, Money.RoundNice(Math.Max(def.MinCost, GradeRefPrice[grade] * def.CostRate) * SupplyDiscount));
        }

        /// <summary>Toptancı paketleri: bir seferde kaç adet alınır.</summary>
        public static readonly int[] PackSizes = { 1, 5 };

        /// <summary>Yeni oyunda atölyede hazır malzeme: biraz temizlik solüsyonu.</summary>
        public static void GiveStarterSupplies(int[] supplies)
        {
            supplies[SupplySlot(WatchDefect.Kirli, 0)] += 3;
            supplies[SupplySlot(WatchDefect.Kirli, 1)] += 2;
        }

        /// <summary>Bu bakımı açan alet (temizlikte null: alet gerekmez).</summary>
        public static ToolDef ToolFor(WatchDefect defect)
        {
            foreach (var t in Tools)
                if (t.Defect == defect) return t;
            return null;
        }

        public static ToolDef GetTool(string id)
        {
            foreach (var t in Tools)
                if (t.Id == id) return t;
            return null;
        }

        public static RepairDef Get(WatchDefect defect)
        {
            foreach (var r in All)
                if (r.Defect == defect) return r;
            return null;
        }

        /// <summary>Ustalık bonusunun üst sınırı (yüzde).</summary>
        public const int MaxCraft = 10;

        /// <summary>Usta: mini oyun oynanmadan, bonussuz bakım.</summary>
        public const double MasterScore = -1;

        /// <summary>Mini oyun puanından (0-1) sonuç. Puan yoksa (ustaya verildi) sonuç her zaman "Ok".</summary>
        public static RepairGrade Grade(WatchDefect defect, double score)
        {
            if (score < 0) return RepairGrade.Ok;
            if (defect == WatchDefect.Bozuk && score < 0.4) return RepairGrade.Failed;
            if (score >= 0.9) return RepairGrade.Perfect;
            if (score >= 0.7) return RepairGrade.Good;
            return RepairGrade.Ok;
        }

        public static int CraftBonus(RepairGrade grade) =>
            grade == RepairGrade.Perfect ? 4 : grade == RepairGrade.Good ? 2 : 0;

        public static string GradeName(RepairGrade grade)
        {
            switch (grade)
            {
                case RepairGrade.Failed: return "Tamir tutmadı";
                case RepairGrade.Good: return "Temiz iş";
                case RepairGrade.Perfect: return "Kusursuz iş";
                default: return "İş bitti";
            }
        }

        /// <summary>Ustalık bonusunu değere uygular.</summary>
        public static long WithCraft(long value, int craft)
        {
            if (craft <= 0) return value;
            return Money.RoundNice(value * (1 + Math.Min(craft, MaxCraft) / 100.0));
        }

        /// <summary>Bütün kusur bayrakları.</summary>
        public const int AllMask = 15;

        public static bool Has(int defects, WatchDefect defect) => (defects & (int)defect) != 0;

        /// <summary>Kusurların toplam değer çarpanı (kusursuz: 1).</summary>
        public static double ValueMultiplier(int defects)
        {
            double m = 1.0;
            foreach (var r in All)
                if (Has(defects, r.Defect)) m *= r.ValueMultiplier;
            return m;
        }

        public static long Cost(RepairDef def, WatchModel model)
        {
            if (def == null || model == null) return 0;
            return Math.Max(def.MinCost, Money.RoundNice(model.BasePrice * Margins.Repair(def.CostRate, model)));
        }

        /// <summary>Kusurların adları: "Kirli, Bozuk" (kusursuzsa boş).</summary>
        public static string Names(int defects)
        {
            var parts = new List<string>();
            foreach (var r in All)
                if (Has(defects, r.Defect)) parts.Add(r.DefectName);
            return string.Join(", ", parts);
        }

        // Duruma göre kusur olasılıkları: [Kirli, Çizik, KayışEski, Bozuk]
        private static readonly double[][] Chances =
        {
            new[] { 0.55, 0.6, 0.45, 0.55 }, // Hasarlı
            new[] { 0.45, 0.45, 0.35, 0.15 }, // Yıpranmış
            new[] { 0.3, 0.18, 0.15, 0.05 },  // İyi
            new[] { 0.15, 0.06, 0.05, 0.02 }, // Çok İyi
            new[] { 0.0, 0.0, 0.0, 0.0 },     // Sıfır
        };

        /// <summary>Satıcının getirdiği saatin kusurları (durumuna göre rastgele).</summary>
        public static int Roll(Rng rng, WatchCondition condition)
        {
            var c = Chances[Math.Max(0, Math.Min(Chances.Length - 1, (int)condition))];
            int defects = 0;
            for (int i = 0; i < All.Count; i++)
                if (rng.Chance(c[i])) defects |= (int)All[i].Defect;
            return defects;
        }

        /// <summary>Satıcının kusur hakkında söylediği (en ağır kusura göre).</summary>
        public static string SellerRemark(int defects)
        {
            if (Has(defects, WatchDefect.Bozuk)) return " Şu an çalışmıyor ama tamir edilir.";
            if (Has(defects, WatchDefect.Cizik)) return " Camında birkaç çizik var, söyleyeyim.";
            if (Has(defects, WatchDefect.KayisEski)) return " Kayışı biraz eskidi.";
            if (Has(defects, WatchDefect.Kirli)) return " Biraz temizlik ister.";
            return "";
        }
    }
}
