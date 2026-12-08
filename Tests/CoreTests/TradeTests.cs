using System;
using System.Linq;
using SaatOyunu.Core;

namespace SaatOyunu.Tests
{
    public static partial class Program
    {
        /// <summary>Takas: müşteri kendi saatini getirir, vitrindeki bir saati ister; aradaki para el değiştirir.</summary>
        private static void TestTrades()
        {
            // Takasçılar arada bir gelir (vitrin doluyken)
            Action<ShopGame> stock = x =>
            {
                if (x.State.money < 50_000) x.DebugAddMoney(50_000 - x.State.money);
                while (x.State.inventory.Count < 4) AddWatch(x, x.State.inventory.Count % 2 == 0 ? WatchTier.Markasiz : WatchTier.Ekonomik);
            };
            int total = 0, traders = 0;
            for (int seed = 1; seed <= 25; seed++)
            {
                var g = ShopGame.NewGame(seed);
                for (int d = 0; d < 8; d++)
                {
                    stock(g);
                    g.StartDay();
                    int guard = 0;
                    while (g.Phase == DayPhase.Open && guard++ < 300)
                    {
                        var n = g.Current;
                        if (n != null && n.IsOpen)
                        {
                            total++;
                            if (n.IsTrade)
                            {
                                traders++;
                                Check(g.State.day >= Trades.FirstDay, "Takasçı ilk günlerde gelmez");
                                Check(n.PlayerBuys && n.Customer.Kind == CustomerKind.Trader, "Takasçı kendi saatini verir");
                                Check(n.Customer.Wants != null && g.FindWatch(n.Customer.Wants.id) != null, "İstediği saat vitrinde");
                                Check(n.TradeLabel <= n.Customer.Wants.listPrice && n.TradeLabel > 0, "Takasta senin saatin en fazla etiketinden gider");
                                Check(n.TradeLabel <= Money.RoundNice(g.TrendValue(n.Customer.Wants) * Trades.LabelMax) + 1, "Fahiş etiketi saymaz");
                                Check(!n.Customer.Wants.IsBroken && !n.Customer.Wants.KnownFake, "Bozuk ya da sahte olduğu bilinen saati istemez");
                                Check(n.Customer.Watch != null && n.Customer.Watch.id == 0 && n.Customer.Watch.modelId != n.Customer.Wants.modelId,
                                    "Getirdiği saat başka bir model, henüz vitrinde değil");
                                Check(n.Offer >= n.Reservation && n.Reservation > 0, "Takas değeri sınırın üstünde başlar");
                                Check(!string.IsNullOrEmpty(n.Line) && n.Line.Contains(n.Customer.Wants.Model.FullName), "Takasçı istediği saati söyler");
                                Check(n.Customer.Celebrity == null && !n.TryOn, "Ünlü ve deneme yok");
                            }
                            g.Reject();
                        }
                        else if (!g.NextCustomer().Ok) break;
                    }
                    if (g.Phase == DayPhase.Open) g.CloseDay();
                    g.AdvanceToNextDay();
                }
            }
            double share = traders / (double)Math.Max(1, total);
            Check(share > 0.025 && share < 0.12, $"Takasçı arada bir gelir ({traders}/{total})");

            // Üstüne para veren takasçı: kasa farkı kadar artar, saatler yer değiştirir
            var t = FindCustomer(n => n.IsTrade && n.TradeCash(n.Offer) > 0 && !n.Customer.Watch.fake, stock, 60, 10);
            Check(t != null, "Üstüne para veren takasçı geldi");
            if (t != null)
            {
                var n = t.Current;
                var mine = n.Customer.Wants;
                var theirs = n.Customer.Watch;
                long money = t.State.money, credit = n.Offer, label = n.TradeLabel;
                int count = t.State.inventory.Count, trades = t.State.stats.trades;
                int sold = t.State.today.sold, bought = t.State.today.bought;
                Check(t.CanAfford(n, credit).Ok, "Üstüne para alırken kasa yeterli");
                Check(t.AcceptOffer().Ok && n.State == DealState.Deal, "Takas kabul edildi");
                Check(t.State.money == money + label - credit, "Kasa aradaki fark kadar arttı");
                Check(t.FindWatch(mine.id) == null, "Senin saatin gitti");
                Check(theirs.id > 0 && t.FindWatch(theirs.id) == theirs, "Onun saati vitrinde");
                Check(theirs.purchasePrice == credit && theirs.listPrice > 0, "Alış fiyatı takas değeri");
                Check(t.State.inventory.Count == count, "Vitrindeki saat sayısı değişmez");
                Check(t.State.stats.trades == trades + 1 && t.State.today.trades >= 1, "Takas sayıldı");
                Check(t.State.today.sold == sold + 1 && t.State.today.bought == bought + 1, "Hem satış hem alış sayılır");
                Check(n.ResultText.StartsWith("Takas:"), "Sonuç yazısı: " + n.ResultText);
            }

            // Farkı senin verdiğin takas: kasa yetmezse olmaz
            var d2 = FindCustomer(n => n.IsTrade && n.TradeCash(n.Reservation) < 0, stock, 80, 10);
            Check(d2 != null, "Farkı senin verdiğin takasçı geldi");
            if (d2 != null)
            {
                var n = d2.Current;
                long pay = -n.TradeCash(n.Offer);
                d2.DebugAddMoney(-d2.State.money); // kasa boş
                Check(!d2.CanAfford(n, n.Offer).Ok && !d2.AcceptOffer().Ok && n.IsOpen, "Kasa boşken farkı veremezsin");
                d2.DebugAddMoney(pay);
                long money = d2.State.money;
                Check(d2.AcceptOffer().Ok && n.State == DealState.Deal, "Para gelince takas olur");
                Check(d2.State.money == money - pay && d2.State.money == 0, "Fark kasadan çıktı");
            }

            // Pazarlık: takas değerini düşürmeye çalış, sınırın altında anlaşma olmaz; reddetmek itibarı düşürmez
            var p = FindCustomer(n => n.IsTrade, stock, 60, 10);
            if (p != null)
            {
                var n = p.Current;
                long reservation = n.Reservation;
                int guard = 0;
                while (n.IsOpen && guard++ < 20)
                {
                    var prices = n.CounterPrices();
                    if (prices.Count == 0) break;
                    p.Counter(prices[0]);
                }
                if (n.State == DealState.Deal) Check(n.FinalPrice >= reservation, "Takas değeri sınırın altına inmez");
                var q = FindCustomer(x => x.IsTrade, stock, 60, 10);
                int rep = q.State.reputation;
                Check(q.Reject().Ok && q.State.reputation == rep && q.Current.ResultText == "Takas yapmadın.", "Takası reddetmek");
            }

            // Taklit getiren takasçı: suçlarsan yakalanır
            var f = FindCustomer(n => n.IsTrade && n.Customer.Watch.fake, x =>
            {
                stock(x);
                foreach (var w in x.State.inventory) if (w.Model.Tier < WatchTier.Premium) { w.modelId = Catalog.ModelsOfTier(WatchTier.Premium).First().Id; w.listPrice = Money.RoundNice(w.MarketValue * ShopGame.DefaultMarkup); }
                x.State.reputation = Math.Max(x.State.reputation, 100);
            }, 200, 12);
            if (f != null)
            {
                int caught = f.State.stats.fakesCaught;
                Check(f.AccuseFake().Ok && f.State.stats.fakesCaught == caught + 1, "Takasçının taklidi yakalandı");
            }

            // Kayıttan dönünce aynı takasçı gelir
            var r = FindCustomer(n => n.IsTrade, stock, 60, 10);
            if (r != null)
            {
                var before = r.Current;
                var after = Reload(r).Current;
                Check(after != null && after.IsTrade && after.Offer == before.Offer && after.Customer.Wants.id == before.Customer.Wants.id &&
                      after.Customer.Watch.modelId == before.Customer.Watch.modelId, "Kayıttan sonra aynı takas");
            }
            Check(Achievements.All.Any(a => a.Id == "takas"), "Takas rozeti var");
        }
    }
}
