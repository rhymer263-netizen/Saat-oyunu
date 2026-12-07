using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Her dükkanın kendi geliştirme seviyeleri vardır.</summary>
    public enum UpgradeType
    {
        Vitrin = 0,     // kaç saat sergileyebildiğin (stok kapasitesi)
        Dekorasyon = 1, // müşteriler daha cömert + zengin müşteri şansı
        Reklam = 2,     // günlük ekstra müşteri
        Guvenlik = 3,   // Premium ve Lüks saatler için şart
    }

    public sealed class UpgradeDef
    {
        public readonly UpgradeType Type;
        public readonly string Name;
        public readonly string Description;
        public readonly long[] BaseCosts; // BaseCosts[i] = i. seviyeden (i+1). seviyeye geçiş bedeli

        public UpgradeDef(UpgradeType type, string name, string description, long[] baseCosts)
        {
            Type = type;
            Name = name;
            Description = description;
            BaseCosts = baseCosts;
        }

        public int MaxLevel => BaseCosts.Length;
    }

    public static class Upgrades
    {
        public const int Count = 4;
        public const int BaseDisplayCapacity = 4;
        public const int DisplayPerLevel = 2;

        public static readonly IReadOnlyList<UpgradeDef> All = new List<UpgradeDef>
        {
            new UpgradeDef(UpgradeType.Vitrin, "Vitrin",
                "Daha fazla saat sergile. Vitrin doluysa müşteriden saat alamazsın.",
                new long[] { 600, 1_500, 4_000, 10_000, 25_000, 60_000 }),
            new UpgradeDef(UpgradeType.Dekorasyon, "Dekorasyon",
                "Şık bir dükkan müşteriyi daha cömert yapar ve zengin müşteri çeker.",
                new long[] { 1_000, 3_000, 8_000, 20_000, 50_000 }),
            new UpgradeDef(UpgradeType.Reklam, "Reklam",
                "Tabela, broşür, sosyal medya... Her seviye günde +1 müşteri getirir.",
                new long[] { 800, 2_500, 6_000, 15_000, 40_000 }),
            new UpgradeDef(UpgradeType.Guvenlik, "Güvenlik",
                "Kasa, alarm, kamera. Premium (Sv.1) ve Lüks (Sv.2) saat müşterileri ancak güvenli dükkana gelir.",
                new long[] { 30_000, 200_000 }),
        };

        public static UpgradeDef Get(UpgradeType type)
        {
            return All[(int)type];
        }

        /// <summary>Şu anki seviyeden bir sonrakine geçiş bedeli (semte göre pahalanır).</summary>
        public static long Cost(UpgradeType type, int currentLevel, District district)
        {
            var def = Get(type);
            if (currentLevel < 0 || currentLevel >= def.MaxLevel) return 0;
            double multiplier = district != null ? district.UpgradeCostMultiplier : 1.0;
            return Money.RoundNice(def.BaseCosts[currentLevel] * multiplier);
        }

        // ---------------- Kurallar (etkiler) ----------------

        public static int DisplayCapacity(int vitrinLevel)
        {
            return BaseDisplayCapacity + DisplayPerLevel * vitrinLevel;
        }

        public static double WillingnessBonus(int decorLevel)
        {
            return 0.04 * decorLevel;
        }

        public static double TierBumpChance(int decorLevel)
        {
            return 0.05 * decorLevel;
        }

        public static int ExtraCustomers(int adLevel)
        {
            return adLevel;
        }

        /// <summary>Güvenlik seviyesine göre ticaret yapılabilecek en yüksek saat sınıfı.</summary>
        public static int SecurityTierCap(int securityLevel)
        {
            return (int)WatchTier.OrtaSegment + securityLevel;
        }

        /// <summary>Bir seviyenin oyuncuya gösterilecek etkisi.</summary>
        public static string EffectText(UpgradeType type, int level)
        {
            switch (type)
            {
                case UpgradeType.Vitrin:
                    return "Vitrin kapasitesi: " + DisplayCapacity(level) + " saat";
                case UpgradeType.Dekorasyon:
                    return level == 0
                        ? "Sade dükkan"
                        : "Müşteriler %" + (int)(WillingnessBonus(level) * 100 + 0.5) + " daha cömert, zengin müşteri şansı +%"
                          + (int)(TierBumpChance(level) * 100 + 0.5);
                case UpgradeType.Reklam:
                    return level == 0 ? "Reklam yok" : "Günde +" + ExtraCustomers(level) + " müşteri";
                case UpgradeType.Guvenlik:
                    return "En üst sınıf: " + Catalog.TierName((WatchTier)SecurityTierCap(level));
                default:
                    return "";
            }
        }
    }
}
