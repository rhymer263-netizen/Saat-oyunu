using System;
using System.Collections.Generic;
using System.Linq;
using SaatOyunu.Core;

namespace SaatOyunu.Tests
{
    /// <summary>Oynanış videosunda görülen pürüzler: çelişen cümleler, tekrar eden isimler, akşam rozet ödülü, sipariş ipucu...</summary>
    public static partial class Program
    {
        private static void TestPolish()
        {
            // --- Kutu ve belgeden söz eden cümle saate uyar
            var branded = Catalog.Models.First(FullSet.Applies);
            var plain = Catalog.Models.First(m => !FullSet.Applies(m));
            WatchItem W(WatchModel m, bool box, bool papers) => new WatchItem { id = 1, modelId = m.Id, condition = 3, box = box, papers = papers };
            Check(!FullSet.LineFits("Kutusu bile yok ama! {0} veririm.", W(branded, true, true)), "Kutulu saate 'kutusu yok' denmez");
            Check(FullSet.LineFits("Kutusu bile yok ama! {0} veririm.", W(branded, false, false)), "Kutusuz saate denir");
            Check(!FullSet.LineFits("Bu saatin kutusu, belgesi var!", W(branded, true, false)), "Belgesiz saate 'belgesi var' denmez");
            Check(FullSet.LineFits("Bu saatin kutusu, belgesi var!", W(branded, true, true)), "Tam takıma denir");
            Check(!FullSet.LineFits("Kutusu bile yok", W(plain, false, false)) && !FullSet.LineFits("Belgesi var", W(plain, false, false)),
                "Kutusu olmayan sınıfta kutudan söz edilmez");
            Check(FullSet.LineFits("Son fiyatım bu.", W(plain, false, false)) && FullSet.LineFits(null, null), "Diğer cümleler hep uyar");
            for (int i = 0; i < 300; i++)
            {
                var w = W(i % 2 == 0 ? branded : plain, i % 3 == 0, i % 5 == 0);
                string line = Dialogue.FalseAccusedLine(new Rng((uint)(i * 7919 + 1)), w);
                Check(FullSet.LineFits(line, w), "Suçlanan satıcı olmayan belgeden söz etmez: " + line);
            }

            // --- Bir gün içinde aynı isim iki kez gelmez, isimle yüz çelişmez
            int days = 0, repeats = 0;
            for (int seed = 1; seed <= 40; seed++)
            {
                var g = ShopGame.NewGame(seed);
                for (int d = 0; d < 6; d++, days++)
                {
                    var seen = new List<string>();
                    g.StartDay();
                    int guard = 0;
                    while (g.Phase == DayPhase.Open && guard++ < 200)
                    {
                        var n = g.Current;
                        if (n != null && n.IsOpen)
                        {
                            if (n.Customer.IsRegular || n.Customer.Celebrity != null || n.Customer.Kind == CustomerKind.Service) { g.Reject(); continue; }
                            if (seen.Contains(n.Customer.Name)) repeats++;
                            seen.Add(n.Customer.Name);
                            if (n.Customer.Watch != null && n.PlayerBuys && n.Line.Contains("Kutusu bile"))
                                Check(FullSet.LineFits(n.Line.Contains("yok") ? "Kutusu bile yok" : "Kutusu bile ayrı değer", n.Customer.Watch),
                                    "Cümle saate uyar: " + n.Line);
                            g.Reject();
                        }
                        else if (!g.NextCustomer().Ok) break;
                    }
                    if (g.Phase == DayPhase.Open) g.CloseDay();
                    if (g.State.bankrupt || !g.AdvanceToNextDay().Ok) break;
                }
            }
            Check(days > 40 && repeats == 0, "Aynı gün aynı isim gelmez: " + repeats + " tekrar, " + days + " gün");

            for (int look = 0; look < 3000; look++)
                foreach (Persona p in Enum.GetValues(typeof(Persona)))
                    foreach (bool female in new[] { false, true })
                    {
                        var s = CustomerStyle.For(look, female, look % 6, p);
                        if (female && (s.HairStyle == "short" || s.HairStyle == "spiky" || s.HairStyle != "none" && !s.Earrings || s.Facial != "none"))
                            Check(false, "Kadın yüzü: " + s.HairStyle + "/" + s.Facial + " " + p + " " + look);
                        if (!female && s.Facial == "none" && (s.HairStyle == "long" || s.HairStyle == "ponytail"))
                            Check(false, "Uzun saçlı erkek sakalsız: " + p + " " + look);
                        if (s.FacialHair == 0xB0302A || s.FacialHair == 0x2E3A7A || s.FacialHair == 0x7A2E6B)
                            Check(false, "Boyalı bıyık: " + p + " " + look);
                    }

            // --- Kurmalı saat: mekanik ama otomatik değil
            foreach (string id in new[] { "t1_timeks_marlin", "t2_hamilten_haki" })
            {
                var m = Catalog.Get(id);
                Check(Fakes.IsHandWound(m) && Fakes.IsAutomatic(m) && Fakes.MovementName(m).StartsWith("Kurmalı") && Fakes.MovementMark(m) == "KURMALI", "Kurmalı: " + id);
            }
            Check(Catalog.Models.Count(Fakes.IsHandWound) == 2 && Fakes.MovementMark(Catalog.Get("t1_kasi_f91")) == "QUARTZ", "Pilli saat kurmalı değil");
            foreach (var m in Catalog.Models.Where(x => x.Name.Contains("Kurmalı"))) Check(Fakes.IsHandWound(m), "Adında kurmalı yazan kurmalıdır: " + m.Id);
            var unbranded = new WatchItem { id = 3, modelId = Catalog.Models.First(m => string.IsNullOrEmpty(m.Brand)).Id, condition = 3 };
            Check(Fakes.RegistryText(unbranded).StartsWith("Markasız"), "Markasız saatin kaydı yok");

            // --- Dükkân adı
            Check(ShopNames.Clean("zaman ustası") == "Zaman Ustası" && ShopNames.Clean("ışık saat") == "Işık Saat" && ShopNames.Clean("ilk dükkân") == "İlk Dükkân",
                "Küçük harfle yazılan dükkân adı");
            Check(ShopNames.Clean("saatçi ALİ") == "saatçi ALİ", "Oyuncunun kendi yazımı korunur");

            // --- Kiraya kalan gün: pazar akşamı 0, pazartesi sabahı 6
            var r = ShopGame.NewGame(4);
            for (int d = 0; d < 15; d++)
            {
                int left = r.DaysToRent;
                Check(left >= 0 && left <= 6 && Property.IsSunday(r.State.day + left), "Kiraya kalan gün pazarı gösterir: " + r.State.day + " +" + left);
                Check(left == 0 == Property.IsSunday(r.State.day), "Kira günü pazar");
                r.State.day++;
            }

            // --- Rozet ödülü akşam da alınır ve günün fişine yansır
            var a = ShopGame.NewGame(8);
            a.State.stats.watchesSold = 1;
            a.StartDay();
            while (a.Phase == DayPhase.Open)
                if (a.Current != null && a.Current.IsOpen) a.Reject();
                else if (!a.NextCustomer().Ok) a.CloseDay();
            Check(a.Phase == DayPhase.Evening && a.UnclaimedAchievements >= 1, "Akşam bekleyen rozet");
            long prize = a.UnclaimedAchievementMoney, before = a.State.money;
            Check(a.ClaimAllAchievements().Ok && a.State.money == before + prize && a.UnclaimedAchievements == 0 && a.UnclaimedAchievementMoney == 0,
                "Akşam bütün rozet ödülleri alınır");
            Check(a.State.today.moneyEnd == a.State.money && a.State.today.reputationEnd == a.State.reputation && a.State.today.other >= prize, "Fişe yansır");
            Check(!a.ClaimAllAchievements().Ok, "Ödüller bir kez");
            a.AdvanceToNextDay();
            Check(a.State.lastReport.moneyEnd == before + prize, "Dünün fişi doğru kasayı gösterir");

            // --- Ustanın tavsiyesi: yalnızca akşam, günün hatasına göre
            var t = ShopGame.NewGame(9);
            Check(DayTips.For(t) == null, "Sabah tavsiye yok");
            t.State.phase = (int)DayPhase.Evening;
            t.State.day = 2;
            t.State.orders.Clear();
            t.State.today.walkouts = 3;
            Check(DayTips.For(t).Contains("sabrı"), "Sabrı tükenen müşteriler: " + DayTips.For(t));
            t.State.today.walkouts = 0;
            var stock = t.State.inventory.ToList();
            t.State.inventory.Clear();
            Check(DayTips.For(t).Contains("Vitrin boş"), "Boş vitrin tavsiyesi");
            foreach (var w in stock) { w.defects = 0; w.listPrice = w.MarketValue; t.State.inventory.Add(w); }
            if (!t.InventoryFull)
            {
                Check(DayTips.For(t) == null, "Her şey yolundaysa tavsiye yok: " + DayTips.For(t));
                stock[0].defects = (int)WatchDefect.Bozuk;
                Check(DayTips.For(t).Contains("bakım"), "Bakım tavsiyesi: " + DayTips.For(t));
                stock[0].defects = 0;
                stock[0].listPrice = stock[0].MarketValue * 3;
                t.State.today.customers = 5;
                Check(DayTips.For(t).Contains("etiketi"), "Pahalı etiket tavsiyesi: " + DayTips.For(t));
            }
            while (!t.InventoryFull) t.State.inventory.Add(new WatchItem { id = 900 + t.State.inventory.Count, modelId = stock[0].modelId, condition = 3, listPrice = 1 });
            Check(DayTips.For(t).Contains("dolu"), "Dolu vitrin tavsiyesi: " + DayTips.For(t));
            while (!Property.IsSunday(t.State.day + 1)) t.State.day++;
            t.State.money = 0;
            Check(DayTips.For(t).Contains("kira"), "Kira uyarısı: " + DayTips.For(t));

            // --- Sipariş ipucu: her siparişte örnek model var, toptancıdaki uygun saat adıyla söylenir
            var o = ShopGame.NewGame(6);
            int offers = 0, onShelf = 0;
            for (int d = 0; d < 120; d++)
            {
                var order = o.OfferedOrder;
                if (order != null)
                {
                    offers++;
                    Check(Orders.Examples(order, o.MaxTradeTier).Count > 0, "Siparişe uyan model var: " + Orders.Summary(order));
                    string hint = o.OrderHint(order);
                    bool here = o.State.supplierOffers.Any(x => !x.sold && Orders.ModelFits(order, x.Model));
                    Check(hint.Length > 10 && here == hint.StartsWith("Toptancıda"), "Sipariş ipucu: " + hint);
                    if (here) onShelf++;
                }
                SkipDay(o);
                if (o.State.bankrupt) break;
            }
            Check(offers > 3, "Sipariş ipucu denendi: " + offers + " sipariş, " + onShelf + " tanesi toptancıda");

            // --- Gücendiren teklif ve bütçeyi aşan saat uyarıları oyunun kendi kuralıyla aynı
            var sellerGame = FindCustomer(n => n.Customer.Kind == CustomerKind.Seller && !Fakes.CanBeFaked(n.Customer.Watch.Model), null);
            Check(sellerGame != null, "Taklidi yapılmayan saat getiren satıcı bulundu");
            if (sellerGame != null)
            {
                var n = sellerGame.Current;
                Check(ShopGame.RisksInsult(n, 1) && !ShopGame.RisksInsult(n, n.Offer), "Çok düşük teklif uyarısı");
                int patience = n.Patience;
                sellerGame.InspectCurrent(FakeCheck.Movement);
                sellerGame.InspectCurrent(FakeCheck.Serial);
                Check(n.Patience == patience, "Taklidi yapılmayan saate bakmak sabır götürmez");
            }
            var browser = FindCustomer(n => n.Browsing, g => g.DebugAddMoney(50_000));
            Check(browser != null, "Kararsız müşteri bulundu");
            if (browser != null)
            {
                var w = browser.State.inventory[0];
                w.listPrice = browser.Current.Customer.Budget * 10;
                Check(browser.OverBudget(browser.Current, w), "Bütçeyi çok aşan etiket");
                w.listPrice = 1;
                Check(!browser.OverBudget(browser.Current, w), "Ucuz etiket bütçeye uyar");
            }
        }
    }
}
