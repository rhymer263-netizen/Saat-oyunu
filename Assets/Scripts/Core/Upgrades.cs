using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Her dükkanın kendi geliştirme seviyeleri vardır.</summary>
    public enum UpgradeType
    {
        Vitrin = 0,     // kaç saat sergileyebildiğin (stok kapasitesi)
        Reklam = 1,     // günlük ekstra müşteri
        Guvenlik = 2,   // Premium, Lüks ve Ultra Lüks saatler için şart
        // Eski "Dekorasyon" geliştirmesinin yerini eşya mağazası aldı (bkz. Furniture.cs).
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
        public const int Count = 3;
        public const int BaseDisplayCapacity = 6;
        public const int DisplayPerLevel = 1;

        public static readonly IReadOnlyList<UpgradeDef> All = new List<UpgradeDef>
        {
            new UpgradeDef(UpgradeType.Vitrin, "Vitrin Dolabı",
                "Daha büyük camlı dolap: her seviye +1 saat yeri. Vitrin doluysa müşteriden saat alamazsın.",
                new long[] { 400, 900, 1_800, 3_500, 6_500, 12_000, 22_000, 40_000, 70_000, 120_000 }),
            new UpgradeDef(UpgradeType.Reklam, "Kalıcı Reklam",
                "Afiş, sosyal medya hesabı, yol tabelası... Her seviye her gün +1 müşteri getirir.",
                new long[] { 800, 2_500, 6_000, 15_000, 40_000 }),
            new UpgradeDef(UpgradeType.Guvenlik, "Güvenlik",
                "Kasa, alarm, kamera. Premium (Sv.1), Lüks (Sv.2) ve Ultra Lüks (Sv.3, sadece Nişantaşı'nda) saat müşterileri ancak güvenli dükkana gelir.",
                new long[] { 30_000, 200_000, 1_500_000 }),
        };

        /// <summary>Eski kayıtlarda (sürüm 1) Dekorasyon'un bedelleri; kayıt taşınırken parası iade edilir.</summary>
        public static readonly long[] LegacyDecorCosts = { 1_000, 3_000, 8_000, 20_000, 50_000 };

        public static UpgradeDef Get(UpgradeType type)
        {
            foreach (var def in All)
                if (def.Type == type) return def;
            return null;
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
