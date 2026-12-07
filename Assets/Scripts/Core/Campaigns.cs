using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Reklam şirketinin tek günlük kampanyası: sadece o gün, o dükkâna fazladan müşteri getirir.</summary>
    public sealed class CampaignDef
    {
        public readonly string Id;
        public readonly string Name;
        public readonly string Description;
        public readonly long BaseCost;
        public readonly int Customers;

        public CampaignDef(string id, string name, string description, long baseCost, int customers)
        {
            Id = id;
            Name = name;
            Description = description;
            BaseCost = baseCost;
            Customers = customers;
        }
    }

    /// <summary>
    /// Reklam şirketi: kalıcı "Reklam" geliştirmesinin yanında, sabahları o güne özel kampanya da satar.
    /// Günde bir kampanya alınabilir; fiyatlar semte göre pahalanır.
    /// </summary>
    public static class Campaigns
    {
        public static readonly IReadOnlyList<CampaignDef> All = new List<CampaignDef>
        {
            new CampaignDef("ilan", "El İlanı", "Sokakta broşür dağıtılır. Ucuz ama etkisi sınırlı.", 300, 2),
            new CampaignDef("gazete", "Gazete İlanı", "Semt gazetesinde yarım sayfa ilan.", 900, 4),
            new CampaignDef("radyo", "Radyo Reklamı", "Sabah programında dükkânın anons edilir.", 2_500, 7),
            new CampaignDef("fenomen", "Fenomen Tanıtımı", "Ünlü bir sosyal medya fenomeni dükkânını paylaşır!", 6_000, 11),
        };

        public static CampaignDef Get(string id)
        {
            foreach (var c in All)
                if (c.Id == id) return c;
            return null;
        }

        public static long Cost(CampaignDef def, District district)
        {
            double multiplier = district != null ? district.UpgradeCostMultiplier : 1.0;
            return Money.RoundNice(def.BaseCost * multiplier);
        }
    }
}
