using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Müşterilere nasıl hitap edildiği (sadece süs, oyun dengesini etkilemez).</summary>
    public enum AddressStyle
    {
        Samimi = 0, // Ahmet Abi, Ayşe Abla
        Duz = 1,    // Ahmet, Ayşe
        Kibar = 2,  // Ahmet Bey, Ayşe Hanım
    }

    /// <summary>Dükkan açılabilecek bir semt.</summary>
    public sealed class District
    {
        public readonly string Id;
        public readonly string Name;
        public readonly string Description;
        public readonly long OpenCost;            // dükkan açılış bedeli
        public readonly int RequiredReputation;   // açmak için gereken itibar
        public readonly long DailyRent;           // her gün ödenen kira
        public readonly int BaseCustomers;        // günlük temel müşteri sayısı
        public readonly int[] TierWeights;        // müşterilerin saat sınıfı dağılımı (Markasız..Ultra Lüks)
        public readonly double BudgetMultiplier;  // alıcıların cüzdan kalınlığı
        public readonly long BranchIncome;        // sen başka dükkandayken bu şubenin günlük kazancı
        public readonly double UpgradeCostMultiplier;
        public readonly AddressStyle Address;

        /// <summary>
        /// Dükkânın hazır gelen güvenlik seviyesi: lüks semtlerde binada kasa, alarm ve özel güvenlik zaten vardır
        /// (yoksa premium ve lüks müşteriler gelmez, dükkân orta segmente sıkışır).
        /// </summary>
        public int BuiltInSecurity => Id == "nisantasi" ? 2 : Id == "bagdat" ? 1 : 0;

        public District(string id, string name, string description, long openCost, int requiredReputation,
            long dailyRent, int baseCustomers, int[] tierWeights, double budgetMultiplier, long branchIncome,
            double upgradeCostMultiplier, AddressStyle address)
        {
            Id = id;
            Name = name;
            Description = description;
            OpenCost = openCost;
            RequiredReputation = requiredReputation;
            DailyRent = dailyRent;
            BaseCustomers = baseCustomers;
            TierWeights = tierWeights;
            BudgetMultiplier = budgetMultiplier;
            BranchIncome = branchIncome;
            UpgradeCostMultiplier = upgradeCostMultiplier;
            Address = address;
        }

        /// <summary>Bu semtte müşterilerin gelebileceği en yüksek saat sınıfı.</summary>
        public int MaxTier
        {
            get
            {
                for (int t = TierWeights.Length - 1; t >= 0; t--)
                    if (TierWeights[t] > 0) return t;
                return 0;
            }
        }

        /// <summary>Sınıf ağırlığının yüzdesi (arayüzde müşteri profili göstermek için).</summary>
        public int TierPercent(int tier)
        {
            int total = 0;
            foreach (int w in TierWeights) total += w;
            if (total <= 0 || tier < 0 || tier >= TierWeights.Length) return 0;
            return (int)System.Math.Round(100.0 * TierWeights[tier] / total);
        }
    }

    /// <summary>
    /// Semt listesi: ucuz mahalle dükkanından Nişantaşı butiğine.
    /// Fiyat/kira dengesini değiştirmek için buradaki sayılarla oynamak yeterli.
    /// </summary>
    public static class Districts
    {
        public const string StartId = "mahalle";

        public static readonly IReadOnlyList<District> All = new List<District>
        {
            new District("mahalle", "Mahalle Arası",
                "Küçük, samimi bir dükkan. Ucuz saatler, sıcak müşteriler.",
                openCost: 0, requiredReputation: 0, dailyRent: 100, baseCustomers: 7,
                tierWeights: new[] { 60, 40, 0, 0, 0, 0 }, budgetMultiplier: 1.0,
                branchIncome: 400, upgradeCostMultiplier: 1.0, address: AddressStyle.Samimi),

            new District("carsi", "Kapalıçarşı",
                "Tarihi çarşıda kalabalık bir tezgâh. Markalı saatler burada döner.",
                openCost: 6_000, requiredReputation: 25, dailyRent: 400, baseCustomers: 7,
                tierWeights: new[] { 25, 50, 25, 0, 0, 0 }, budgetMultiplier: 1.05,
                branchIncome: 1_500, upgradeCostMultiplier: 1.5, address: AddressStyle.Duz),

            new District("kadikoy", "Kadıköy",
                "Hareketli bir çarşı. Orta segment saat meraklılarının uğrak yeri.",
                openCost: 75_000, requiredReputation: 120, dailyRent: 1_500, baseCustomers: 8,
                tierWeights: new[] { 5, 30, 45, 17, 3, 0 }, budgetMultiplier: 1.1,
                branchIncome: 5_000, upgradeCostMultiplier: 2.5, address: AddressStyle.Kibar),

            new District("bagdat", "Bağdat Caddesi",
                "Şık vitrinler, premium markalar ve seçici müşteriler.",
                openCost: 750_000, requiredReputation: 400, dailyRent: 6_000, baseCustomers: 8,
                tierWeights: new[] { 0, 6, 34, 50, 10, 0 }, budgetMultiplier: 1.2, // Lüks (sarı) %10
                branchIncome: 20_000, upgradeCostMultiplier: 4.0, address: AddressStyle.Kibar),

            new District("nisantasi", "Nişantaşı",
                "Lüks butikler sokağı. Koleksiyonerler ve seçkin müşteriler burada.",
                openCost: 5_000_000, requiredReputation: 900, dailyRent: 20_000, baseCustomers: 8,
                tierWeights: new[] { 0, 0, 15, 40, 40, 5 }, budgetMultiplier: 1.3,
                branchIncome: 70_000, upgradeCostMultiplier: 6.0, address: AddressStyle.Kibar),
        };

        /// <summary>Kimliğe göre semt; bulunamazsa null.</summary>
        public static District Get(string id)
        {
            foreach (var d in All)
                if (d.Id == id) return d;
            return null;
        }

        public static int IndexOf(string id)
        {
            for (int i = 0; i < All.Count; i++)
                if (All[i].Id == id) return i;
            return -1;
        }
    }
}
