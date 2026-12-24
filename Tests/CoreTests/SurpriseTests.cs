using System;
using System.Collections.Generic;
using System.Linq;
using SaatOyunu.Core;

namespace SaatOyunu.Tests
{
    /// <summary>Sürprizler: elektrik kesintisi, deli müşteriler, gece kapıyı çalan.</summary>
    public static partial class Program
    {
        private static void TestPowerCuts()
        {
            int total = 0;
            for (int seed = 1; seed <= 60; seed++)
            {
                var days = Enumerable.Range(1, 260).Where(d => PowerCuts.On(seed, d)).ToList();
                total += days.Count;
                Check(days.Count >= 2 && days.Count <= 5, $"Kesinti nadir olmalı (tohum {seed}: {days.Count})");
                Check(days.All(d => d >= PowerCuts.FirstDay && Calendar.SpecialOn(d) == null), "Kesinti ilk günlere ya da özel güne denk geldi");
                for (int i = 1; i < days.Count; i++)
                    Check(days[i] - days[i - 1] > PowerCuts.Period - PowerCuts.Window, "İki kesinti çok yakın");
            }

            // Kesinti ancak o sabah haber olur; o gün az müşteri gelir, ertesi gün biter.
            const int start = 5;
            int cut = Enumerable.Range(1, 160).First(d => PowerCuts.On(start, d));
            var g = ShopGame.NewGame(start);
            while (g.State.day < cut - 1) { CloseToEvening(g); g.AdvanceToNextDay(); }
            Check(!g.PowerCutToday && g.State.news.All(n => !n.title.Contains("ELEKTRİK")), "Kesinti önceden haber olmaz");
            Check(g.CalendarEntries(g.State.day, g.State.day + 5).All(e => !e.Title.Contains("lektrik")), "Kesinti takvimde görünmez");
            CloseToEvening(g);
            g.AdvanceToNextDay();
            Check(g.PowerCutToday && g.TodayEvent == PowerCuts.Event && g.TodayNews.Any(n => n.title.Contains("ELEKTRİK")), "Kesinti o sabah öğrenilir");
            CloseToEvening(g);
            g.AdvanceToNextDay();
            Check(!g.PowerCutToday && g.TodayEvent != PowerCuts.Event, "Kesinti ertesi gün biter");

            // Hile: bugün keser, ikinci kez kesmez; kayıttan dönünce sürer
            var c = ShopGame.NewGame(77);
            Check(c.CheatPowerCut().Ok && c.PowerCutToday && !c.CheatPowerCut().Ok, "Kesinti hilesi");
            Check(Reload(c).PowerCutToday, "Kesinti kayıttan dönünce sürmeli");
        }

        private static void TestOddballs()
        {
            // Yazılar: iki cevap, dolmamış yer tutucu yok, isimler tek
            Check(Oddballs.All.Select(o => o.Id).Distinct().Count() == Oddballs.All.Count, "Deli müşteri kimlikleri tek olmalı");
            foreach (var o in Oddballs.All)
            {
                Check(o.Replies.Length == 2 && o.Replies.All(r => r.Label.Length <= 21 && r.Line.Length > 0 && r.Result.Length > 0), o.Id + ": cevapları eksik ya da uzun");
                Check(o.Line.Length <= 80 && o.Replies.All(r => r.Line.Length <= 80), o.Id + ": sözü balona sığmaz");
                Check(o.After == null || Oddballs.Get(o.After) != null, o.Id + ": önceki ziyaret yok");
                Check(o.Replies.All(r => r.Label == Crafting.UpperTr(r.Label)), o.Id + ": düğme yazısı büyük harf olmalı");
            }

            int days = 0, visits = 0;
            var seen = new HashSet<string>();
            for (int seed = 1; seed <= 12; seed++)
            {
                var g = ShopGame.NewGame(seed * 131);
                var order = new List<string>();
                for (int d = 1; d <= 90; d++)
                {
                    g.State.money = Math.Max(g.State.money, 5_000); // hiç satmadan batmasın
                    g.StartDay();
                    int today = 0, guard = 0;
                    while (g.Phase == DayPhase.Open && guard++ < 500)
                    {
                        var n = g.Current;
                        if (n == null) { g.CloseDay(); break; }
                        if (!n.IsOpen) { if (!g.NextCustomer().Ok) break; continue; }
                        if (!n.IsVisit) { g.Reject(); continue; }
                        today++;
                        Check(n.Customer.Index > 0 && n.Customer.Watch == null && !n.PlayerBuys && !n.IsTrade && !n.IsService && !n.TryOn, "Deli müşteri alışverişe karışmamalı");
                        Check(!n.Line.Contains("{") && n.CounterOptions().Count == 0 && !g.Counter(100).Ok && !g.AccuseFake().Ok, "Deli müşteriyle pazarlık olmaz");
                        long money = g.State.money;
                        int rep = g.State.reputation, reply = d % 2;
                        string id = n.Odd.Id;
                        if (d % 5 == 0)
                        {
                            var r = Reload(g);
                            Check(r.Current.IsVisit && r.Current.Odd.Id == id && r.Current.Line == n.Line, "Deli müşteri kayıttan aynı dönmeli");
                        }
                        Check(!g.AnswerVisitor(2).Ok && g.AnswerVisitor(reply).Ok && n.State == DealState.Visited && !g.AnswerVisitor(0).Ok, "Cevap bir kez verilir");
                        Check(g.State.money == money + n.Odd.Replies[reply].Tip && g.State.reputation == rep + n.Odd.Replies[reply].Reputation, "Cevabın karşılığı");
                        Check(!n.Line.Contains("{") && n.ResultText.Length > 0, "Karşılığı boş");
                        order.Add(id);
                        seen.Add(id);
                    }
                    Check(today <= 1, "Günde en çok bir deli müşteri");
                    Check(g.State.today.customers == g.State.customersToday, "Gün eksiksiz biter");
                    if (d == 1) Check(today == 0, "İlk gün deli müşteri gelmez");
                    days++;
                    visits += today;
                    g.AdvanceToNextDay();
                }
                var riza = order.Where(i => i.StartsWith("riza")).ToList();
                Check(riza.SequenceEqual(riza.OrderBy(i => i)) && riza.Distinct().Count() == riza.Count, "Rıza'nın hikâyesi sırayla gider");
                for (int i = 0; i < order.Count; i++)
                    Check(order.LastIndexOf(order[i], Math.Max(0, i - 1), Math.Min(i, Oddballs.Memory)) < 0 || i == 0, "Aynı deli müşteri çabuk döndü");
            }
            double share = visits / (double)days;
            Check(share > 0.2 && share < 0.4, "Deli müşteri arada bir gelmeli: " + share.ToString("0.00"));
            Check(seen.Count == Oddballs.All.Count, "Gelmeyen deli müşteri var: " + string.Join(", ", Oddballs.All.Select(o => o.Id).Where(i => !seen.Contains(i))));

            // Hile: açıkken sıradaki, kapalıyken yarın
            var c = ShopGame.NewGame(9);
            c.StartDay();
            Check(c.CheatOddball().Ok && !c.CheatOddball().Ok, "Deli müşteri hilesi");
            c.Reject();
            c.NextCustomer();
            Check(c.Current.IsVisit, "Hileyle sıradaki müşteri deli müşteri olmalı");
            c.Reject();
            Check(c.Current.State == DealState.Visited, "Reddetmek de cevaptır");
        }

        /// <summary>Gece kapısı istenen türde çalana kadar arar.</summary>
        private static ShopGame KnockGame(KnockKind kind, int security = 0, long money = 60_000, int from = 1)
        {
            for (int seed = from; seed < from + 4000; seed++)
            {
                var g = ShopGame.NewGame(seed);
                g.State.money = money;
                g.State.reputation = 50;
                g.ActiveShop.upgrades[(int)UpgradeType.Guvenlik] = security;
                CloseToEvening(g);
                g.State.money = money;
                g.State.nextKnockDay = 0;
                g.CheatKnock();
                if (g.KnockPending && g.State.knock.Kind == kind) return g;
            }
            throw new Exception("Bu türde kapı çalan yok: " + kind);
        }

        private static void TestNightKnocks()
        {
            // Sıklık: ilk günlerden sonra, bir buçuk ayda bir kadar; açılmayan kapı oyunu tıkamaz
            var kinds = new Dictionary<KnockKind, int>();
            for (int seed = 1; seed <= 16; seed++)
            {
                var g = ShopGame.NewGame(seed * 77);
                var nights = new List<int>();
                for (int d = 1; d <= 200; d++)
                {
                    if (g.State.money < 5_000) g.State.money = 5_000;
                    CloseToEvening(g);
                    if (g.KnockPending)
                    {
                        nights.Add(g.State.day);
                        kinds.TryGetValue(g.State.knock.Kind, out int n);
                        kinds[g.State.knock.Kind] = n + 1;
                        if (seed % 3 == 0) g.OpenKnock(); // teklif cevapsız kalsa da sabah olur
                    }
                    if (g.Bankrupt) break;
                    Check(g.AdvanceToNextDay().Ok && !g.KnockPending, "Kapı çalınca sabah olmadı");
                }
                if (g.Bankrupt) continue;
                Check(nights.Count >= 3 && nights.Count <= 5, $"Gece kapısı nadir çalmalı (tohum {seed}: {nights.Count})");
                Check(nights[0] >= NightKnocks.FirstDay, "İlk günlerde kapı çalmaz");
                for (int i = 1; i < nights.Count; i++) Check(nights[i] - nights[i - 1] >= NightKnocks.GapMin, "Kapı çok sık çaldı");
            }
            Check(kinds.Count >= 5, "Kapıyı hep aynı kişiler çalıyor");

            foreach (KnockKind kind in Enum.GetValues(typeof(KnockKind)))
            {
                var g = KnockGame(kind);
                var k = g.State.knock;
                Check(!g.BuyKnock().Ok && !g.HaggleKnock().Ok && !g.DeclineKnock().Ok, "Kapı açılmadan alışveriş olmaz");
                Check(k.line.Length > 0 && !k.line.Contains("{") && NightKnocks.SignTexts(k).Count is >= 1 and <= 2, kind + ": sözü ya da gölgesi bozuk");
                Check(g.AskKnock(1).Ok && !g.AskKnock(2).Ok && !k.line.Contains("{"), "Tek soru hakkı");
                var r = Reload(g);
                Check(r.KnockPending && r.State.knock.Kind == kind && r.State.knock.watch.modelId == k.watch.modelId && r.State.knock.line == k.line, kind + ": kayıttan dönmeli");

                // Açmazsan: para gitmez, sabah kim olduğu duyulur
                long money = r.State.money;
                int stock = r.State.inventory.Count, news = r.State.news.Count;
                Check(r.IgnoreKnock().Ok && !r.KnockPending && r.State.money == money && r.State.inventory.Count == stock, kind + ": açmayınca bir şey olmamalı");
                r.AdvanceToNextDay();
                Check(r.TodayNews.Any(n => n.title.Contains("AÇMADIN") || n.title.Contains("KAPIYI ÇALAN")), kind + ": sabah haberi yok");

                // Açarsan
                int rep = g.State.reputation;
                money = g.State.money;
                stock = g.State.inventory.Count;
                Check(g.OpenKnock().Ok && !g.OpenKnock().Ok && !k.line.Contains("{"), kind + ": kapı açılır");
                switch (kind)
                {
                    case KnockKind.Robber:
                        Check(!g.KnockPending && (k.End == KnockEnd.Robbed || k.End == KnockEnd.Saved), "Hırsız konuşmaz, dalar");
                        Check(k.End == KnockEnd.Saved ? g.State.inventory.Count == stock && g.State.money == money
                            : g.State.inventory.Count == stock - 1 && g.State.stolen.Count > 0 || g.State.money < money, "Hırsızın götürdüğü");
                        break;
                    case KnockKind.Finder:
                        Check(!g.KnockPending && g.State.inventory.Count == stock + 1 && g.State.money == money && g.State.reputation == rep + 1, "Bulunan saat vitrine girer");
                        break;
                    case KnockKind.Riza:
                        Check(!g.KnockPending && g.State.inventory.Count == stock && g.State.money == money && g.State.reputation == rep + 1, "Rıza saati sorar gider");
                        break;
                    default:
                        Check(g.KnockPending && k.Stage == KnockStage.Offer && k.price > 0 && k.price <= money, kind + ": teklif");
                        double ratio = k.price / (double)k.watch.MarketValue;
                        Check(ratio > 0.2 && ratio < 0.75, kind + ": fiyat ucuz olmalı: " + ratio.ToString("0.00"));
                        Check(k.watch.fake == (kind == KnockKind.Fake) && k.watch.hot == (kind == KnockKind.Stolen), kind + ": saatin aslı");
                        long price = k.price;
                        Check(g.HaggleKnock().Ok, "Pazarlık");
                        Check(!g.HaggleKnock().Ok, "Pazarlık bir kez");
                        if (k.End == KnockEnd.WalkedOff) break;
                        Check(k.price == price || k.price == Money.RoundNice(price * NightKnocks.HaggleRatio), "İnen fiyat");
                        price = k.price;
                        Check(g.BuyKnock().Ok && g.State.money == money - price && g.State.inventory.Count == stock + 1, kind + ": alındı");
                        Check(g.State.today.moneyEnd == g.State.money, "Fiş gece alışverişini de saymalı");
                        var w = g.State.inventory.Last();
                        Check(w.id > 0 && w.listPrice > 0 && w.purchasePrice == price && (!w.hot || w.hotNoticeDay > g.State.day), kind + ": saat vitrinde");
                        break;
                }
                Check(g.AdvanceToNextDay().Ok, kind + ": sabah olur");
                Check(kind != KnockKind.Robber || g.State.robbery == null || g.State.robbery.day != g.State.day, "Aynı gece iki soygun olmaz");
            }

            // Güvenlik hırsızı kaçırır
            int savedPlain = 0, savedSecure = 0;
            for (int i = 0; i < 12; i++)
            {
                var a = KnockGame(KnockKind.Robber, 0, 60_000, 1 + i * 60);
                a.OpenKnock();
                if (a.State.knock.End == KnockEnd.Saved) savedPlain++;
                var b = KnockGame(KnockKind.Robber, 3, 60_000, 1 + i * 60);
                b.OpenKnock();
                if (b.State.knock.End == KnockEnd.Saved) savedSecure++;
            }
            Check(savedSecure > savedPlain, $"Güvenlik işe yaramalı ({savedPlain} / {savedSecure})");

            // İflas eden dükkânın kapısı çalmaz; teklifi cevapsız bırakıp sabah etmek reddetmektir
            var last = KnockGame(KnockKind.Bargain);
            last.OpenKnock();
            last.AdvanceToNextDay();
            Check(last.State.knock.End == KnockEnd.Declined && last.State.inventory.All(w => w.modelId != null), "Cevapsız teklif reddedilmiş sayılır");
            // Bozuk kayıt
            last.State.knock.kind = 99;
            Check(Reload(last).State.knock.day == 0, "Bozuk gece kaydı temizlenir");
        }
    }
}
