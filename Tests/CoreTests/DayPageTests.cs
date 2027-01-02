using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SaatOyunu.Core;

namespace SaatOyunu.Tests
{
    public static partial class Program
    {
        /// <summary>Dükkândaki yaprak takvim: o günün bütün olayları önem sırasıyla, hiçbiri kaybolmadan.</summary>
        private static void TestDayPages()
        {
            string art = OnboardingTests.Root() == null ? null : Path.Combine(OnboardingTests.Root(), "Assets/Resources/Art/Calendar");
            var seen = new HashSet<string>();
            int busiest = 0, quiet = 0, collisions = 0;
            List<string> Ids(ShopGame x) => DayPages.For(x).Select(i => i.Id).ToList();
            void Look(ShopGame x)
            {
                var items = DayPages.For(x);
                string where = " (tohum " + x.State.seed + ", gün " + x.State.day + ")";
                Check(items.Count > 0, "Takvim yaprağı boş kalmaz" + where);
                busiest = Math.Max(busiest, items.Count);
                if (items[0].Id == DayPages.AdviceId) quiet++;
                Check(items.Count == 1 || items.All(i => i.Id != DayPages.AdviceId), "Öğüt yalnız olaysız günde" + where);
                Check(items.Where(i => i.Id != "haber" && i.Id != "trend").GroupBy(i => i.Id).All(q => q.Count() == 1), "Aynı olay iki kere yazılmaz" + where);
                foreach (var i in items)
                {
                    seen.Add(i.Id);
                    Check(!string.IsNullOrEmpty(i.Title) && i.Title.Length <= 30, "Takvim başlığı kısa: " + i.Title);
                    Check(i.Effect != null && i.Effect.Length <= 32, "Takvim etkisi kısa: " + i.Effect);
                    Check(!string.IsNullOrEmpty(i.Body), "Takvim açıklaması var: " + i.Title);
                    Check(art == null || File.Exists(Path.Combine(art, i.Art + ".jpg")), "Takvim resmi var: " + i.Art);
                }
            }

            // Aynı oyunun günlerini gezerek: fuar günü başka olaylara denk gelince ikisi de yazar.
            for (int seed = 1; seed <= 12; seed++)
            {
                var g = ShopGame.NewGame(seed);
                for (int day = 1; day <= 120; day++)
                {
                    g.State.day = day;
                    Look(g);
                    var ids = Ids(g);
                    if (g.FairOpen)
                    {
                        Check(ids.Contains("fuar"), "Fuar günü takvimde yazar");
                        if (!g.TodayEvent.IsQuiet)
                        {
                            collisions++;
                            Check(ids.Contains(g.TodayEvent.Id), "Fuarla çakışan olay kaybolmaz");
                            if (!g.PowerCutToday) Check(ids.IndexOf("fuar") < ids.IndexOf(g.TodayEvent.Id), "Yalnız bugün açık olan yer günün olayından önce");
                        }
                    }
                    if (g.PowerCutToday) Check(ids[0] == "elektrik", "Kesinti günün en önemli olayı");
                    if (DayEvents.IsWeekend(day)) Check(ids.Contains("haftasonu") && (ids.Count == 1 || ids[0] != "haftasonu"), "Hafta sonu en sonda");
                }
            }
            Check(collisions > 0, "Fuar başka olayla çakıştı (test anlamlı)");
            Check(quiet > 100, "Olaysız günlerde dedenin öğüdü");
            Check(busiest >= 4, "Kalabalık günler var: " + busiest);
            Check(DayPages.Advice.All(a => a.Length <= 170), "Öğütler yaprağa sığacak uzunlukta");

            // Haberler: kötü haber başa, iyi haber arkasına; kesinti haberi ikinci kere yazılmaz.
            var n = ShopGame.NewGame(5);
            int cut = Enumerable.Range(1, 160).First(d => PowerCuts.On(5, d));
            n.State.day = cut;
            n.State.news.Add(new NewsItem { day = cut, title = "ELEKTRİKLER KESİK!", body = "x", bad = true, icon = PowerCuts.Event.Icon });
            n.State.news.Add(new NewsItem { day = cut, title = "KUPA SENİN!", body = "x", icon = "trophy" });
            n.State.news.Add(new NewsItem { day = cut, title = "DÜKKÂNA HIRSIZ GİRDİ!", body = "x", bad = true, icon = "mask" });
            Look(n);
            var page = DayPages.For(n);
            Check(page[0].Title == "Dükkâna hırsız girdi!" && page[0].Art == "hirsiz" && page[0].Tone == DayTone.Bad, "Hırsız haberi başta: " + page[0].Title);
            Check(page[1].Id == "elektrik" && page.Count(i => i.Art == "elektrik") == 1, "Kesinti bir kere yazar");
            Check(page[2].Title == "Kupa senin!" && page[2].Tone == DayTone.Good, "İyi haber kötülerden sonra");

            // Sipariş: son günü en başta, daha vakti varsa olayların arkasında
            var o = ShopGame.NewGame(3);
            int fair = Enumerable.Range(8, 200).First(d => { o.State.day = d; return o.FairOpen && !o.PowerCutToday; });
            o.State.day = fair;
            o.State.orders.Add(new CollectorOrder { name = "Nazım Bey", status = (int)OrderStatus.Accepted, offeredDay = fair, days = 5, minTier = (int)WatchTier.Luks, minCondition = 2 });
            Check(o.ActiveOrder != null, "Sipariş bekliyor (test anlamlı)");
            Look(o);
            Check(Ids(o).IndexOf("siparis") > Ids(o).IndexOf("fuar"), "Vakti olan sipariş fuardan sonra");
            o.ActiveOrder.days = 1;
            Check(Ids(o)[0] == "siparis" && DayPages.For(o)[0].Tone == DayTone.Bad, "Son günü gelen sipariş en başta");

            foreach (string id in new[] { "fuar", "bitpazari", "turist", "maas", "durgun", "koleksiyon", "hediye", "mac", "festival", "elektrik", "hava", "haftasonu", "kupa", "yayin", "marka", DayPages.AdviceId })
                Check(seen.Contains(id), "Takvimde görüldü: " + id);
        }
    }
}
