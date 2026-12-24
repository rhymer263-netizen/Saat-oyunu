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
                var g = new MiniShowroom(d.Id, seller, own.Take(2), 5);
                g.Say("Hoş geldin! Beğendiğin eşyaya dokun, dükkânında nasıl durur bak.");
                check(own.All(id => g.Order.Contains(id)) && g.Order.Count() == own.Count, d.Id + ": mağazada bütün eşyalar yok");
                foreach (string id in own)
                {
                    g.Select(id, true);
                    check(g.Selected == id, id + ": seçilmedi");
                    Run(g, 0.9f, "mobilya " + id, heights[h]);
                }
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
            foreach (LookPart part in Enum.GetValues(typeof(LookPart)))
            {
                int n = Looks.Options(part).Count;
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
    }
}
