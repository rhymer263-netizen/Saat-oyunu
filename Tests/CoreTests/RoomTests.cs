using System;
using System.Collections.Generic;
using System.Linq;
using SaatOyunu.Core;

namespace SaatOyunu.Tests
{
    public static partial class Program
    {
        /// <summary>Bu dükkânın sahip olabileceği her şey.</summary>
        private static ShopState FullShop(string district, int copies = 1)
        {
            var shop = new ShopState { districtId = district };
            foreach (var f in Furniture.ForDistrict(district)) shop.furniture.Add(f.Id);
            foreach (var g in RoomGoods.All) if (g.Price > 0) for (int i = 0; i < copies; i++) shop.goods.Add(g.Id);
            shop.Normalize();
            return shop;
        }

        private static void TestRoomPlan()
        {
            Check(RoomGoods.All.Select(g => g.Id).Distinct().Count() == RoomGoods.All.Count, "Oda eşyalarının kimlikleri benzersiz");
            Check(Furniture.All.All(f => RoomGoods.Get(f.Id)?.District == f.DistrictId), "Mobilyacının her eşyası odaya konabilir");
            Check(Districts.All.Select(d => d.Id).SequenceEqual(RoomPlan.Districts), "Oda semtleri oyunun semtleriyle aynı sırada");
            foreach (string d in RoomPlan.Districts)
            {
                // Kendiliğinden dizme: semtin yedi eşyası da yerini bulur, hiçbiri kapıya ya da öbürüne binmez
                var shop = new ShopState { districtId = d, furniture = Furniture.ForDistrict(d).Select(f => f.Id).ToList() };
                var plan = RoomPlan.Load(shop, true);
                Check(plan.Items.Count == 9 && plan.Misfits() == "", d + ": yedi eşya, tabela ve kupa rafı yerleşmeli (" + plan.Items.Count + ", sığmayan: " + plan.Misfits() + ")");
                Check(!plan.Blocked, d + ": kendiliğinden dizilince kapının önü kapanmamalı");
                Check(plan.Items.All(i => i.Size == 0 || i.Good.Id == RoomGoods.Shelf), d + ": semtin eşyaları tam boy durmalı");

                // Her şeyden birer tane, sonra üçer tane: sığmayan depoda kalır ama binme olmaz
                for (int copies = 1; copies <= 3; copies += 2)
                {
                    var full = RoomPlan.Load(FullShop(d, copies), true);
                    Check(full.Misfits() == "" && full.Items.Count >= (copies == 1 ? 30 : 34), d + ": dolu dükkân (" + full.Items.Count + ", sığmayan: " + full.Misfits() + ")");
                    var again = new RoomPlan(d);
                    again.Read(full.Write());
                    Check(again.Write() == full.Write() && again.Items.Count == full.Items.Count, d + ": yerleşim kayda gidip aynen dönmeli");
                }

                // Boş odada her eşya konabilir; duvardakiler kapının iki yanına da sığar
                foreach (var g in RoomGoods.All)
                {
                    if (g.District != null && g.District != d) continue;
                    foreach (float side in new[] { -1f, 1f })
                    {
                        var item = new RoomItem { Good = g };
                        var empty = new RoomPlan(d);
                        bool ok = g.Kind == RoomKind.Rug || empty.Settle(item, side * 330f, g.Kind == RoomKind.Wall ? -400f : 60f, g.Kind == RoomKind.Counter ? 700f : 330f);
                        Check(ok && empty.Fits(item), d + ": " + g.Id + (side < 0f ? " solda" : " sağda") + " yer bulamadı");
                    }
                }
                foreach (var n in RoomGoods.Nooks)
                {
                    if (!n.Available(d)) continue;
                    // Köşenin eşyalarını yan yana koyunca köşe kurulur
                    var q = new RoomPlan(d);
                    foreach (string tag in n.Needs)
                    {
                        var g = RoomGoods.All.First(x => x.Is(tag) && (x.District == null || x.District == d) && q.Count(x.Id) < x.Max);
                        var item = new RoomItem { Good = g };
                        if (g.Kind == RoomKind.Rug) { item.X = -300f; item.Y = 200f; }
                        else Check(q.Settle(item, -330f, g.Kind == RoomKind.Wall ? -600f : 60f, 1e9f), d + ": " + n.Name + " için " + g.Id + " sığmadı");
                        q.Items.Add(item);
                    }
                    q.Recount();
                    Check(q.Nooks.Contains(Array.IndexOf(RoomGoods.Nooks, n)) && q.Bonus(n.Effect) >= n.Value - 1e-9, d + ": " + n.Name + " kurulamadı");
                }
            }
            // Bozuk kayıt oyunu düşürmez
            var bad = new RoomPlan("mahalle");
            bad.Read("yok 1 2 3 0;halim;kedi x y z 5 9;;halim NaN 99999 Infinity 1;kedi 0 0 100 0;sandalye 7 -5000 40 1 3");
            Check(bad.Items.Count == 3 && bad.Items.All(i => !float.IsNaN(i.X + i.Y) && Math.Abs(i.X) < 600f && i.Color == 0), "Bozuk yerleşim temizlenir (" + bad.Items.Count + ")");
            Check(RoomPlan.Load(new ShopState { districtId = "yok" }).District == "mahalle", "Bilinmeyen semt mahalle sayılır");
        }

        private static void TestRoomShopping()
        {
            var g = ShopGame.NewGame(33);
            var shop = g.ActiveShop;
            Check(shop.goods.SequenceEqual(RoomGoods.Starter) && RoomPlan.Load(shop).Items.Count == RoomGoods.Starter.Length + 1, "İlk dükkânda dededen kalma sandalye ve afiş durur");
            g.State.money = 10;
            Check(!g.BuyGood("berjer").Ok && g.State.money == 10, "Parasız eşya alınmaz");
            g.DebugAddMoney(5_000_000);

            long money = g.State.money, cost = g.GoodCost(RoomGoods.Get("berjer"));
            Check(g.BuyGood("berjer", 2).Ok && g.State.money == money - cost && shop.Owns(RoomGoods.Get("berjer")) == 1, "Berjer alınır");
            var plan = RoomPlan.Load(shop);
            Check(plan.Items.Exists(i => i.Good.Id == "berjer" && i.Color == 2), "Alınan eşya seçilen renkte kendiliğinden yerleşir");
            for (int i = 1; i < RoomGoods.MaxCopies; i++) Check(g.BuyGood("berjer").Ok, "Aynı eşyadan üç tane alınır");
            Check(!g.BuyGood("berjer").Ok && !g.BuyGood("piyano").Ok && !g.BuyGood(RoomGoods.Sign).Ok && !g.BuyGood("yok").Ok, "Dördüncüsü, başka semtin eşyası ve tabela satılmaz");
            Check(RoomGoods.Cost(RoomGoods.Get("berjer"), Districts.Get("nisantasi")) > cost, "Lüks semtte mobilya pahalı");

            // Yerleşim bonusu: çay köşesi sabrı artırır; eşyalar depoya kalkınca bonus gider, eşyanın kendi etkisi kalır
            Check(g.BuyGood("semaver").Ok, "Semaver alınır");
            plan = RoomPlan.Load(shop);
            var tea = plan.Items.Find(i => i.Good.Id == "semaver");
            var seat = plan.Items.Find(i => i.Good.Id == "berjer");
            Check(plan.Settle(seat, tea.X - 150f, 200f, 400f), "Koltuk semaverin yanına çekilir");
            plan.Recount();
            g.SetRoom(plan);
            Check(plan.Nooks.Contains(0) && Furniture.Total(shop, FurnitureEffect.Patience) >= 1, "Çay köşesi pazarlıkta sabır verir");
            double stars = plan.Stars;
            Check(Math.Abs(shop.RoomBonus(FurnitureEffect.RichCustomers) - plan.Bonus(FurnitureEffect.RichCustomers)) < 1e-9 && plan.Bonus(FurnitureEffect.RichCustomers) >= stars * RoomPlan.RichPerStar - 1e-9,
                "Şıklık yıldızları zengin müşteri çeker");
            plan.Items.RemoveAll(i => !i.Good.Fixed);
            plan.Recount();
            g.SetRoom(plan);
            Check(Furniture.Total(shop, FurnitureEffect.Patience) == 0 && Furniture.Total(shop, FurnitureEffect.BuyDiscount) == Furniture.Get("semaver").Value,
                "Depodaki eşya köşe kurmaz ama kendi etkisini korur");
            Check(RoomPlan.Load(shop).Items.Count == 1 && shop.Owns(RoomGoods.Get("semaver")) == 1, "Boş bırakılan oda boş kalır, eşyalar depodadır");

            // Kapanan dükkânın mobilyası da iade edilir
            long refund = g.CloseRefund(shop);
            shop.goods.Add("dolap");
            Check(g.CloseRefund(shop) > refund, "Mobilyanın bir kısmı iade edilir");

            // En üst düzende bile yerleşimin payı küçük kalır
            foreach (string d in RoomPlan.Districts)
            {
                var full = RoomPlan.Load(FullShop(d));
                Check(full.Bonus(FurnitureEffect.RichCustomers) <= 0.1 && full.Bonus(FurnitureEffect.SellPrice) <= 0.04 && full.Bonus(FurnitureEffect.Patience) <= 2, d + ": yerleşim bonusu ölçülü");
            }
        }

        /// <summary>17. sürümden kalan kayıt: eşyalar yerleşir, duvar rengi en yakınına döner, etkiler kaybolmaz.</summary>
        private static void TestRoomMigration()
        {
            for (int wall = 0; wall <= 5; wall++)
            {
                var state = ShopGame.NewGame(5).State;
                state.saveVersion = 17;
                state.day = 12;
                var shop = state.shops[0];
                shop.wall = wall;
                shop.goods = null;
                shop.looks = null;
                shop.room = null;
                shop.furniture = new List<string> { "kedi", "guguklu", "semaver", "piyano", "avize" };
                var g = new ShopGame(state);
                shop = g.ActiveShop;
                Check(shop.furniture.Count == 5 && shop.goods.Count == 0 && g.State.saveVersion == GameState.CurrentVersion, "Eski eşyalar durur");
                Check(shop.wall == Looks.OldWall(wall) && Looks.Quality(shop) >= new[] { 0, 0, 1, 1, 1, 2 }[wall], "Eski duvar rengi değer kaybetmez (" + wall + " > " + shop.wall + ")");
                Check(Furniture.Total(shop, FurnitureEffect.RichCustomers) >= Furniture.Get("avize").Value && Furniture.Total(shop, FurnitureEffect.SellPrice) >= Furniture.Get("guguklu").Value, "Eski etkiler durur");
                var plan = RoomPlan.Load(shop);
                Check(plan.Misfits() == "" && plan.Items.Count >= 5, "Eski dükkân kendiliğinden döşenir");
                Check(g.LookCost(LookPart.Wall, shop.wall) == 0 && g.State.news.Exists(n => n.title.Contains("DÜKKÂN")), "Seçili duvar ödenmiş sayılır, yenilik haberi düşer");
            }
        }

        private static void TestMiniRoom() => MiniTests.RunRoom(Check);
    }

    internal static partial class MiniTests
    {
        /// <summary>Dükkânın içi ve döşeme ekranı: her semtte, her boyda çizilir; dokunulur, sürüklenir, alınır.</summary>
        public static void RunRoom(Action<bool, string> check)
        {
            LoadPeople();
            var art = new HashSet<string>();
            int most = 0;
            float[] heights = { 1500f, 1980f, 2110f };
            var models = Catalog.Models.Take(8).ToList();
            var trophies = new List<Trophy> { new Trophy { day = 13, place = 1 }, new Trophy { day = 41, place = 3 } };

            void Run(MiniPlay g, float seconds, string who)
            {
                for (int f = 0; f < seconds * 30f; f++)
                {
                    g.Advance(1f / 30f);
                    g.Step(1f / 30f);
                    if (f % 12 == 0) Inspect(g, who, art, check, ref most);
                }
            }

            foreach (string d in RoomPlan.Districts)
            {
                int k = Array.IndexOf(RoomPlan.Districts, d);
                var game = ShopGame.NewGame(40 + k);
                game.DebugAddMoney(90_000_000);
                var shop = game.ActiveShop;
                shop.districtId = d;
                shop.name = "Zaman Ustası";
                foreach (string id in Furniture.ForDistrict(d).Select(f => f.Id).Take(4)) shop.furniture.Add(id);

                // Arkadaki dükkân: gündüz, yağmur, gece, elektrik kesik
                foreach (float h in new[] { 1500f, 2110f })
                    foreach (var w in new[] { Weather.Gunesli, Weather.Yagmurlu, Weather.Karli })
                    {
                        var s = new MiniInterior(shop, trophies, 3) { Weather = w, Dusk = w == Weather.Karli ? 1f : 0f, PowerCut = w == Weather.Yagmurlu };
                        s.Resize(h);
                        s.Enter();
                        Run(s, 1.2f, "dükkân " + d + " " + w);
                    }

                MiniRoom Make(float h)
                {
                    var r = new MiniRoom(shop, trophies, models, 7)
                    {
                        Top = 230f, Price = game.GoodCost, LookPrice = game.LookCost, Money = () => game.State.money, Changed = game.SetRoom,
                        Buy = (good, color) => game.BuyGood(good.Id, color, false).Ok, TakeLook = (part, i) => game.BuyLook(part, i).Ok,
                    };
                    r.Resize(h);
                    return r;
                }
                void Tap(MiniRoom r, float x, float y)
                {
                    r.PointerDown(x, y);
                    r.PointerUp(x, y);
                }
                foreach (float h in heights)
                {
                    var r = Make(h);
                    float strip = h / 2f - 372f + 92f;
                    for (int tab = 0; tab < 6; tab++)
                    {
                        r.Open(tab);
                        Run(r, 0.4f, "döşe " + d + " " + tab);
                        // Rafı gez: her karta dokun, konan/denenen eşyayı bırak
                        for (int page = 0; page < 7; page++)
                        {
                            for (float x = -480f; x < 500f; x += 190f)
                            {
                                Tap(r, x, strip + 100f);
                                Run(r, 0.1f, "döşe kart " + d + " " + tab);
                                if (r.Selected != null) Tap(r, 392f, strip + (r.Selected.Trial ? 130f : 216f)); // VAZGEÇ / TAMAM
                                Tap(r, 430f, h / 2f - 372f - 66f); // denenen görünüşten vazgeç
                            }
                            r.PointerDown(400f, strip + 100f);
                            for (int i = 1; i <= 8; i++) r.PointerMove(400f - i * 100f, strip + 100f);
                            r.PointerUp(-400f, strip + 100f);
                            Run(r, 0.3f, "döşe kaydır " + d);
                        }
                        check(r.Layouts.Misfits() == "", d + ": raftan konanlar üst üste bindi: " + r.Layouts.Misfits());
                        check(!r.Layouts.Items.Exists(i => i.Trial), d + ": vazgeçilen eşya odada kaldı");
                    }
                    for (int i = 0; i < 3; i++)
                    {
                        r.Shuffle();
                        Run(r, 0.7f, "döşe zar " + d);
                        check(r.Layouts.Misfits() == "" && !r.Layouts.Blocked, d + ": zar kapıyı kapattı ya da eşya bindirdi: " + r.Layouts.Misfits());
                    }
                    r.CallGuest();
                    Run(r, 10.5f, "döşe müşteri " + d);
                    string before = r.Layouts.Write();
                    r.Clear();
                    check(r.Layouts.Items.All(i => i.Good.Fixed) && RoomPlan.Load(shop, true).Items.All(i => i.Good.Fixed), d + ": toplanan oda boş kaydedilmeli");
                    r.Clear();
                    check(r.Layouts.Write() == before && shop.room == before, d + ": geri al aynı düzeni kurmalı");
                }

                // Denenen eşya: almadan kayda girmez, alınca girer
                var room = Make(1980f);
                var want = RoomGoods.Get("dolap");
                room.Show(want.Id, 1);
                check(room.Selected != null && room.Selected.Trial && !RoomPlan.Load(shop, true).Items.Exists(i => i.Good == want), d + ": denenen eşya kaydedildi");
                Run(room, 0.5f, "döşe dene " + d);
                long money = game.State.money;
                Tap(room, 392f, 1980f / 2f - 372f + 92f + 216f);
                check(shop.Owns(want) == 1 && game.State.money == money - game.GoodCost(want) && RoomPlan.Load(shop, true).Items.Exists(i => i.Good == want && i.Color == 1), d + ": denenen eşya satın alınmadı");

                // Denenen duvar: ödenmeden değişmez
                room.Open(MiniRoom.Oda);
                Run(room, 0.4f, "döşe duvar " + d);
                money = game.State.money;
                Tap(room, -496f + 196f * 3f + 90f, 1980f / 2f - 372f + 192f);
                check(shop.wall == 0 && game.State.money == money, d + ": denenen duvar hemen satın alındı");
                Run(room, 0.9f, "döşe boya " + d);
                Tap(room, 269f, 1980f / 2f - 372f - 66f);
                check(shop.wall == 3 && game.State.money < money, d + ": duvar boyanmadı");

                // Raftan odaya sürükleme, odadan rafa geri
                room.Open(MiniRoom.Tezgah);
                Run(room, 0.4f, "döşe sürükle " + d);
                room.PointerDown(-400f, 1980f / 2f - 180f);
                for (int i = 1; i <= 20; i++) room.PointerMove(-400f + i * 6f, 1980f / 2f - 180f - i * 22f);
                Run(room, 0.2f, "döşe elde " + d);
                room.PointerUp(-280f, 1980f / 2f - 620f);
                check(room.Selected != null && room.Selected.Good.Kind == RoomKind.Counter, d + ": raftan sürüklenen eşya tezgâha konmadı");
            }
            // Parasız: denenir ama alınmaz
            var poor = ShopGame.NewGame(9);
            poor.State.money = 10;
            var p = new MiniRoom(poor.ActiveShop, null, models, 7) { Price = poor.GoodCost, Money = () => poor.State.money, Buy = (good, color) => poor.BuyGood(good.Id, color, false).Ok };
            p.Resize(1980f);
            p.Show("kanepe", 0);
            Run(p, 0.4f, "döşe parasız");
            p.PointerDown(392f, 1980f / 2f - 372f + 92f + 216f);
            p.PointerUp(392f, 1980f / 2f - 372f + 92f + 216f);
            check(poor.State.money == 10 && poor.ActiveShop.Owns(RoomGoods.Get("kanepe")) == 0 && p.Selected.Trial, "Parasız eşya alınmaz");
            Exists(art, check);
            check(most < 60000, "dükkân sahnesi çok ağır (" + most + " köşe)");
        }
    }
}
