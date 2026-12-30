using System;
using System.Collections.Generic;
using System.Linq;
using SaatOyunu.Core;

namespace SaatOyunu.Tests
{
    internal static partial class MiniTests
    {
        /// <summary>Haritadaki dükkânların canlı sahneleri: her durum her ekran boyunda çizilir, dokunulan ürün bildirilir.</summary>
        public static void RunVenues(Action<bool, string> check)
        {
            LoadPeople();
            var art = new HashSet<string>();
            int most = 0;
            float[] heights = { 940f, 1300f, 1700f };
            var seller = new Customer { Female = true, Look = 717, Tier = WatchTier.Ekonomik };
            var models = Catalog.Models.ToList();

            void Run(MiniVenue g, float seconds, string who, float height)
            {
                g.Top = height < 1000f ? 180f : 250f;
                g.Resize(height);
                for (int f = 0; f < seconds * 60f; f++)
                {
                    g.Advance(Dt);
                    g.Step(Dt);
                    if (f % 20 == 0) Inspect(g, who, art, check, ref most);
                }
                check(!g.Done, who + ": kendi kendine bitti");
            }

            // Ekranın her yerine dokunur; sahne hangi ürünleri bildirdiyse onlar döner
            void TapAll(MiniPlay g, Action each)
            {
                for (float y = -g.Height / 2f + 20f; y < g.Height / 2f; y += 38f)
                    for (float x = -500f; x < 510f; x += 38f)
                    {
                        g.PointerDown(x, y);
                        g.PointerUp(x, y);
                        each?.Invoke();
                    }
            }

            // Mobilyacı: her semtin yedi eşyası da mağazada durur ve seçilir
            foreach (var d in Districts.All)
            {
                int h = Districts.IndexOf(d.Id) % 3;
                var own = Furniture.All.Where(f => f.DistrictId == d.Id).Select(f => f.Id).ToList();
                var shop = new ShopState { districtId = d.Id, furniture = own.Take(2).ToList(), goods = new List<string> { "berjer", "vazo", "vazo", "vazo" } };
                var g = new MiniShowroom(shop, seller, false, 5);
                g.Say("Hoş geldin! Beğendiğin eşyaya dokun, dükkânında nasıl durur bak.");
                check(own.All(id => g.Order.Contains(id)) && g.Order.Count() == own.Count, d.Id + ": mağazada bütün eşyalar yok");
                foreach (string id in own)
                {
                    g.Select(id, true);
                    check(g.Selected == id, id + ": seçilmedi");
                    Run(g, 0.9f, "mobilya " + id, heights[h]);
                }
                var m = new MiniShowroom(shop, seller, true, 5);
                var goods = RoomGoods.All.Where(x => x.Price > 0).ToList();
                check(goods.All(x => m.Order.Contains(x.Id)) && m.Order.Count() == goods.Count, d.Id + ": mobilya reyonunda bütün mobilyalar yok");
                foreach (var good in goods)
                {
                    m.Select(good.Id, true);
                    m.Dye(good.Id, 1 + h);
                    Run(m, 0.5f, "reyon " + good.Id, heights[h]);
                }
                var touched = new HashSet<string>();
                m.Picked = id => touched.Add(id);
                foreach (var good in goods)
                {
                    m.Select(good.Id, true);
                    Run(m, 1.4f, "reyon " + good.Id, heights[h]);
                    for (float y = -heights[h] / 2f + 260f; y < heights[h] / 2f - 40f; y += 40f)
                        for (float x = -380f; x < 390f; x += 70f)
                        {
                            m.PointerDown(x, y);
                            m.PointerUp(x, y);
                        }
                }
                check(touched.Count == goods.Count, d.Id + ": dokunulamayan mobilya var: " + string.Join(", ", goods.Where(x => !touched.Contains(x.Id)).Select(x => x.Id)));
                m.Pack("dolap");
                Run(m, 3f, "reyon paket " + d.Id, heights[h]);
                check(!m.Packing, d.Id + ": mobilya paketi bitmedi");
                g.Pack(own[3]);
                Run(g, 4f, "mobilya paket " + d.Id, heights[h]);
                check(!g.Packing, d.Id + ": paket bitmedi");
            }
            for (int level = 0; level <= Upgrades.Get(UpgradeType.Vitrin).MaxLevel; level += 2)
            {
                var g = new MiniCabinet(seller, models.Skip(level * 3).Take(level + 4), level, 3);
                Run(g, 0.6f, "dolap " + level, heights[level % 3]);
                g.Grow();
                Run(g, 2f, "dolap büyür " + level, heights[level % 3]);
            }
            foreach (var part in new[] { LookPart.Glass, LookPart.Sign })
            {
                int n = Looks.Options(part, null).Count;
                var g = new MiniBooth(seller, part, 0, i => i * 1500L, "ZAMAN USTASI", models.Skip(8).Take(4), 3);
                for (int i = 0; i < n; i++)
                {
                    g.Show(i);
                    g.Bought(i);
                    check(g.Shown == i, part + ": seçenek gösterilmedi");
                    Run(g, 0.8f, "görünüş " + part + i, heights[i % 3]);
                }
            }

            // Toptancının deposu: dört kutu da dokunulur, alınan arabaya gider
            for (int k = 0; k < 4; k++)
            {
                var offers = new List<SupplierOffer>();
                for (int i = 0; i < 4; i++) offers.Add(new SupplierOffer { modelId = models[(k * 23 + i * 9) % models.Count].Id, price = 1500 * (i + 1), sold = k == 3 && i == 0 });
                var g = new MiniDepot(seller, offers, k);
                var picked = new HashSet<int>();
                g.Picked = i => picked.Add(i);
                g.Say("Hoş geldin! Beğendiğin kutuya dokun, raftan indireyim.");
                Run(g, 0.5f, "depo " + k, heights[k % 3]);
                TapAll(g, null);
                check(picked.Count == 4, "depo " + k + ": raftaki bütün kutulara dokunulamıyor (" + picked.Count + ")");
                for (int i = k == 3 ? 1 : 0; i < 4; i++)
                {
                    g.Select(i);
                    g.Take(i);
                    Run(g, i == 2 ? 0.3f : 1.5f, "depo alış " + k + "/" + i, heights[k % 3]);
                }
                Run(g, 1.5f, "depo sonu " + k, heights[k % 3]);
            }

            Magazines(seller, heights, Run, TapAll, check);

            // Toptancının atölye rafı: yirmi malzeme, dört levha, hediye kutusu
            foreach (float h in heights)
            {
                var basket = new int[Repairs.SupplySlots];
                var g = new MiniSupply(seller, basket, 1);
                g.Update(ShopGame.NewGame(7));
                Run(g, 0.5f, "atölye rafı", h);
                var slots = new HashSet<int>();
                var tools = new HashSet<string>();
                int gifts = 0;
                g.Picked = i => slots.Add(i);
                g.ToolPicked = t => tools.Add(t.Id);
                g.GiftPicked = () => gifts++;
                TapAll(g, null);
                check(slots.Count == Repairs.SupplySlots, "atölye rafı: her malzemeye dokunulamıyor (" + slots.Count + ")");
                check(tools.Count == Repairs.Tools.Count && gifts > 0, "atölye rafı: alet ya da hediye kutusu açılmıyor");
                for (int i = 0; i < Repairs.SupplySlots; i += 3)
                {
                    basket[i] += 2;
                    g.Selected = i;
                    g.Drop(i);
                    Run(g, 0.25f, "sepet", h);
                }
                Array.Clear(basket, 0, basket.Length);
                g.Pay();
                g.GiftBought();
                Run(g, 2f, "kasa", h);
            }

            // Reklam ajansı: bütün reklamlar, yayın ve kalıcı reklamın beş parçası (uzun ve kısa adla)
            for (int k = 0; k < 3; k++)
            {
                var g = new MiniAgency(seller, k == 0 ? "Zaman Ustası" : k == 1 ? "Kapalıçarşı Saatevi" : "Su", 0, null, models.Skip(k * 7).Take(k), k);
                for (int mode = 0; mode <= MiniAgency.Permanent; mode++)
                {
                    g.Show(mode);
                    check(g.Mode == mode, "reklam: sekme değişmedi");
                    Run(g, 1.4f, "reklam " + mode, heights[k]);
                    if (mode == k + 1) g.Launch(Campaigns.All[mode].Id);
                    Run(g, 1.4f, "reklam yayın " + mode, heights[k]);
                }
                for (int i = 0; i < Upgrades.Get(UpgradeType.Reklam).MaxLevel; i++)
                {
                    g.Hang();
                    Run(g, 1.6f, "kalıcı reklam " + i, heights[k]);
                }
            }
            check(MiniAgency.Steps.Length == Upgrades.Get(UpgradeType.Reklam).MaxLevel, "kalıcı reklamın her seviyesinin bir parçası olmalı");

            // Güvenlik: her seviyede hırsız denemesi baştan sona oynar, paket takılınca seviye artar
            for (int level = 0; level <= Upgrades.Get(UpgradeType.Guvenlik).MaxLevel; level++)
                for (int k = 0; k < 3; k++)
                {
                    var g = new MiniGuard(seller, level, "Kapalıçarşı Saatevi", models.Skip(level * 9).Take(k), k);
                    int tested = -1;
                    g.Tested = l => tested = l;
                    Run(g, 0.5f, "güvenlik " + level, heights[k]);
                    g.Test();
                    check(g.Testing, "güvenlik: deneme başlamadı");
                    Run(g, 7f, "hırsız denemesi " + level, heights[k]);
                    check(tested == level && !g.Testing, "güvenlik: deneme bitmedi (" + level + ")");
                    if (level >= Upgrades.Get(UpgradeType.Guvenlik).MaxLevel) continue;
                    g.Upgrade();
                    Run(g, 1.8f, "güvenlik takılıyor " + level, heights[k]);
                    g.Test();
                    Run(g, 7f, "yeni güvenlik denemesi " + level, heights[k]);
                    check(tested == level + 1, "güvenlik: paket takılınca seviye artmadı");
                }

            Exists(art, check);
            check(most < 60000, "mekân sahnesi çok ağır (" + most + " köşe)");
        }

        /// <summary>Bayi dergisi: her model tam bir sayfada, her sayfadaki her saate dokunulur, sayfa parmakla iki yöne çevrilir.</summary>
        private static void Magazines(Customer seller, float[] heights, Action<MiniVenue, float, string, float> run, Action<MiniPlay, Action> tapAll,
            Action<bool, string> check)
        {
            var sold = Catalog.Models.Where(Dealer.Sells).ToList();
            var pages = Magazine.Build();
            var printed = pages.SelectMany(p => p.Models).ToList();
            check(printed.Count == sold.Count && printed.Distinct().Count() == sold.Count, "dergi: her bayi modeli bir kez basılmalı");
            check(pages.All(p => p.Models.Count <= Magazine.PerPage) && pages[0].Kind == MagazinePageKind.Cover, "dergi: sayfa düzeni bozuk");
            check(pages.Where(p => p.Kind == MagazinePageKind.More).All(p => p.Models.Count > 1), "dergi: devam sayfasında tek saat kalmış");
            var plain = Magazine.Style(null);
            foreach (string brand in sold.Select(m => m.Brand).Distinct()) check(Magazine.Style(brand) != plain, "dergi: " + brand + " için söz yok");
            for (int day = 1; day < 800; day += 28) check(Dealer.Sells(Magazine.Star(day)), "dergi: ayın saati bayide yok");

            foreach (float h in heights)
            {
                var game = ShopGame.NewGame(31);
                game.State.money = 90_000_000;
                foreach (var m in sold.Where((m, i) => i % 2 == 0)) game.State.soldModels.Add(m.Id);
                var g = new MiniMagazine(seller, 30, 0, 4);
                g.Update(game);
                run(g, 0.8f, "dergi kapağı", h);

                // Parmakla ileri, geri; yarım bırakılan sayfa yerine döner
                void Swipe(float dx, string who)
                {
                    g.PointerDown(0f, 60f);
                    for (int i = 1; i <= 10; i++)
                    {
                        g.PointerMove(dx * i / 10f, 60f);
                        run(g, 0.02f, who, h);
                    }
                    g.PointerUp(dx, 60f);
                    run(g, 1.2f, who, h);
                }
                Swipe(300f, "dergi kapakta geri");
                check(g.Page == 0, "dergi: kapaktan geri gidilmez");
                Swipe(-300f, "dergi ileri");
                check(g.Page == 1, "dergi: sayfa çevrilmedi");
                Swipe(-60f, "dergi yarım");
                check(g.Page == 1, "dergi: azıcık kaydırınca sayfa çevrilmemeli");
                Swipe(300f, "dergi geri");
                check(g.Page == 0, "dergi: sayfa geri çevrilmedi");

                for (int i = 0; i < g.Pages.Count; i++)
                {
                    g.TurnTo(i);
                    run(g, 1.1f, "dergi sayfa " + (i + 1), h);
                    if (g.Current.Models.Count == 0) continue;
                    // Kenara denk gelen dokunuş sayfayı çevirir: geri dönülür
                    var seen = new HashSet<string>();
                    int page = i;
                    tapAll(g, () =>
                    {
                        if (g.Page != page)
                        {
                            g.TurnTo(page);
                            g.Step(2f);
                            g.Paint();
                        }
                        else if (g.Selected != null) seen.Add(g.Selected.Id);
                    });
                    check(g.Current.Models.All(m => seen.Contains(m.Id)), "dergi sayfa " + (i + 1) + ": her saate dokunulamıyor");
                }

                foreach (var m in new[] { sold[0], sold[2], sold[4] })
                {
                    check(game.OrderFromDealer(m.Id).Ok, "dergi: sipariş verilmedi");
                    g.Show(m);
                    check(g.Selected == m && g.Current.Models.Contains(m), "dergi: saatin sayfası açılmadı");
                    g.Update(game);
                    g.Stamp(m);
                    run(g, 1.3f, "dergi damga", h);
                }
                g.TurnTo(g.PageOf(MagazinePageKind.Slip));
                run(g, 1.1f, "dergi fişi", h);
                var orders = new HashSet<int>();
                tapAll(g, () =>
                {
                    if (g.Current.Kind != MagazinePageKind.Slip)
                    {
                        g.TurnTo(g.PageOf(MagazinePageKind.Slip));
                        g.Step(2f);
                        g.Paint();
                    }
                    orders.Add(g.SelectedOrder);
                });
                check(orders.Count == 3 && !orders.Contains(0), "dergi: fişteki siparişlere dokunulamıyor");
                foreach (var o in game.OpenDealerOrders) game.CancelDealerOrder(o.id);
                g.Update(game);
                check(g.SelectedOrder == 0, "dergi: iptal edilen sipariş seçili kaldı");
            }
        }
    }
}
