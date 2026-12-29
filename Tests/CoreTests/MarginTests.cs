using System;
using System.Collections.Generic;
using System.Linq;
using SaatOyunu.Core;

namespace SaatOyunu.Tests
{
    /// <summary>Alım satım kârı: pahalı saatte oran küçülür (tutar yine büyük kalır).</summary>
    internal static class MarginCheck
    {
        /// <summary>Trend dahil, en iyi pazarlıkla (karşı tarafın gizli sınırından) alış ve satışın değere oranı.</summary>
        internal static Dictionary<int, (double buy, double fix, double sell, double max)> Measure(int seeds, int days, bool furnished)
        {
            var buys = new Dictionary<int, List<double>>();
            var fixes = new Dictionary<int, List<double>>();
            var sells = new Dictionary<int, List<double>>();
            for (int seed = 1; seed <= seeds; seed++)
            {
                var g = ShopGame.NewGame(seed * 131);
                g.DebugAddMoney(5_000_000_000);
                g.DebugAddReputation(3000);
                foreach (var id in new[] { "carsi", "kadikoy", "bagdat", "nisantasi" }) g.RentShop(id);
                g.SwitchActiveShop(g.IndexOfShop("nisantasi"));
                g.ActiveShop.upgrades[(int)UpgradeType.Guvenlik] = Upgrades.Get(UpgradeType.Guvenlik).MaxLevel;
                if (furnished) foreach (var f in Furniture.All) if (!g.ActiveShop.furniture.Contains(f.Id)) g.ActiveShop.furniture.Add(f.Id);
                for (int d = 0; d < days; d++)
                {
                    g.State.day = 20 + d;
                    g.State.phase = (int)DayPhase.Morning;
                    g.State.inventory.Clear();
                    int k = 0;
                    foreach (var m in Catalog.Models.Where(m => m.Tier >= WatchTier.OrtaSegment).OrderBy(m => (m.BasePrice / 1000 * 31 + d * 17 + seed * 7) % 97).Take(12))
                        g.State.inventory.Add(new WatchItem { id = 9000 + d * 50 + k++, modelId = m.Id, condition = 3, listPrice = (long)(m.BasePrice * 1.5), purchasePrice = 1 });
                    if (!g.StartDay().Ok) continue;
                    for (int guard = 0; guard < 60 && g.Phase == DayPhase.Open && g.Current != null; guard++)
                    {
                        var n = g.Current;
                        var c = n.Customer;
                        if (n.IsOpen && c.Watch != null && !c.Watch.fake && !c.Watch.hot && !n.Browsing && c.MarketValue > 0)
                        {
                            int band = Band(c.Watch.Model.BasePrice);
                            if (c.Kind == CustomerKind.Seller)
                            {
                                double full = g.ValueToday(c.Watch) * (c.Watch.RepairedValue / (double)c.Watch.MarketValue);
                                double cost = Repairs.All.Where(r => Repairs.Has(c.Watch.defects, r.Defect)).Sum(r => (double)Repairs.Cost(r, c.Watch.Model));
                                Add(buys, band, n.Reservation / (double)c.MarketValue);
                                Add(fixes, band, (n.Reservation + cost) / full * g.TrendMultiplier(c.Watch.Model));
                            }
                            else if (c.Kind == CustomerKind.Buyer) Add(sells, band, n.Reservation / (double)c.MarketValue * g.TrendMultiplier(c.Watch.Model));
                        }
                        if (n.IsOpen) g.Reject();
                        if (n.IsOpen) break;
                        g.NextCustomer();
                    }
                }
            }
            var r2 = new Dictionary<int, (double, double, double, double)>();
            foreach (var b in buys.Keys.Where(sells.ContainsKey))
                r2[b] = (buys[b].Average(), fixes[b].Average(), sells[b].Average(), Q(sells[b], 0.95) / Q(fixes[b], 0.05));
            return r2;
        }

        internal static readonly string[] Names = { "0-50 bin", "50-300 bin", "300 bin-1,5 m", "1,5-6 m", "6-15 m", "15 m üstü" };
        private static int Band(long p) => p < 50_000 ? 0 : p < 300_000 ? 1 : p < 1_500_000 ? 2 : p < 6_000_000 ? 3 : p < 15_000_000 ? 4 : 5;
        private static void Add(Dictionary<int, List<double>> d, int k, double v) { if (!d.TryGetValue(k, out var l)) d[k] = l = new List<double>(); l.Add(v); }
        private static double Q(List<double> l, double q) { var s = l.OrderBy(x => x).ToList(); return s[(int)((s.Count - 1) * q)]; }

        internal static void Print()
        {
            foreach (bool f in new[] { false, true })
            {
                Console.WriteLine(f ? "Bütün eşyalar alınmış:" : "Eşyasız:");
                foreach (var kv in Measure(12, 60, f).OrderBy(x => x.Key))
                    Console.WriteLine($"  {Names[kv.Key],-14} alış {kv.Value.buy:0.00}  bakım dahil {kv.Value.fix:0.00}  satış {kv.Value.sell:0.00}  ortalama kâr %{(kv.Value.sell / kv.Value.fix - 1) * 100:0}  en şanslı %{(kv.Value.max - 1) * 100:0}");
            }
        }
    }
}
