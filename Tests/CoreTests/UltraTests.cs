using System.Linq;
using SaatOyunu.Core;

namespace SaatOyunu.Tests
{
    public static partial class Program
    {
        /// <summary>Ultra lüks sınıfı: katalog, semt, güvenlik, bayi, koleksiyon, kutular, zanaat.</summary>
        private static void TestUltraLuxury()
        {
            var ultra = Catalog.ModelsOfTier(WatchTier.UltraLuks);
            Check(ultra.Count == 10, "On ultra lüks model: " + ultra.Count);
            long maxLux = Catalog.ModelsOfTier(WatchTier.Luks).Max(m => m.BasePrice);
            Check(ultra.All(m => m.IsBranded && m.BasePrice > maxLux), "Ultra lüks en pahalı lüksten pahalı");
            Check(Catalog.TypicalPrice(WatchTier.UltraLuks) > Catalog.TypicalPrice(WatchTier.Luks) * 3, "Ultra lüksün tipik fiyatı");
            Check(Catalog.TierName(WatchTier.UltraLuks) == "Ultra Lüks", "Sınıf adı");
            Check(ultra.All(m => !Crafting.CanDonate(m)), "Ultra lüks parça vermez");
            Check(ultra.All(m => Fx.Of(m) != null), "Ultra lüks ithal (kurdan etkilenir)");

            // Sadece Nişantaşı'nda ve Sv.3 güvenlikle
            Check(Districts.All.Where(d => d.Id != "nisantasi").All(d => d.MaxTier < (int)WatchTier.UltraLuks)
                  && Districts.Get("nisantasi").MaxTier == (int)WatchTier.UltraLuks, "Ultra lüks sadece Nişantaşı'nda");
            Check(Upgrades.SecurityTierCap(3) == (int)WatchTier.UltraLuks && Upgrades.Get(UpgradeType.Guvenlik).MaxLevel == 3, "Sv.3 güvenlik");

            // Bayi ultra lüks satmaz
            var m0 = ultra[0];
            Check(ultra.All(m => !Dealer.Sells(m)) && Dealer.Sells(Catalog.ModelsOfTier(WatchTier.Luks)[0]), "Ultra lüks bayide yok");

            // Koleksiyon prestiji ve merdiven
            var w = new WatchItem { id = 1, modelId = m0.Id, condition = (int)WatchCondition.Sifir };
            var lw = new WatchItem { id = 2, modelId = Catalog.ModelsOfTier(WatchTier.Luks)[0].Id, condition = (int)WatchCondition.Sifir };
            Check(Collection.Prestige(w) > Collection.Prestige(lw), "Ultra lüks prestiji yüksek");
            Check(Collection.GetSet("merdiven").Needed == 5, "Merdiven beş basamak");

            // Kumarhane müşterisi: Nişantaşı'nda Sv.3 ile ultra lüks müşteri gelir; satabilir mi?
            var g = ShopGame.NewGame(55);
            g.DebugAddMoney(200_000_000);
            g.State.reputation = 20_000;
            Check(g.OpenNewShop("nisantasi").Ok && g.SwitchActiveShop(g.State.shops.Count - 1).Ok, "Nişantaşı");
            Check(g.BuyUpgrade(UpgradeType.Guvenlik).Ok, "Sv.3");
            int ultraCustomers = 0, ultraSellers = 0;
            for (int day = 0; day < 20; day++)
            {
                g.StartDay();
                int guard = 0;
                while (g.Phase == DayPhase.Open && guard++ < 500)
                {
                    var n = g.Current;
                    if (n == null) { g.CloseDay(); break; }
                    if (n.IsOpen)
                    {
                        if (n.Customer.Tier == WatchTier.UltraLuks) ultraCustomers++;
                        if (n.Customer.Kind == CustomerKind.Seller && n.Customer.Watch != null && n.Customer.Watch.Model.Tier == WatchTier.UltraLuks) ultraSellers++;
                        g.Reject();
                    }
                    else g.NextCustomer();
                }
                g.AdvanceToNextDay();
            }
            Check(ultraCustomers > 0, "Nişantaşı'na ultra lüks müşteri gelir: " + ultraCustomers);
            Check(ultraSellers > 0, "Ultra lüks saat satmaya gelen müşteri olur: " + ultraSellers);

            // Bayi kataloğunda açılmaz, sipariş verilemez (bir tane satmış olsan da)
            g.State.soldModels.Add(m0.Id);
            Check(!g.DealerModels.Contains(m0) && !g.CanOrderFromDealer(m0).Ok, "Ultra lüks bayiden sipariş edilemez");

            // Hile tuşu ultra lüks saat verir
            g.State.inventory.Clear();
            Check(g.CheatWatch(WatchTier.UltraLuks).Ok && g.State.inventory.Any(x => x.Model.Tier == WatchTier.UltraLuks), "Hile: ultra lüks saat");
            Check(Reload(g).State.inventory.Any(x => x.Model.Tier == WatchTier.UltraLuks), "Ultra lüks saat kayıtta kalır");
        }
    }
}
