using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using SaatOyunu.Core;

namespace SaatOyunu.Tests
{
    /// <summary>İlk günler rehberi ve "nasıl oynanır" filmleri.</summary>
    internal static class OnboardingTests
    {
        public static string ClipsJson()
        {
            string F(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);
            string S(string v) => v == null ? "null" : "\"" + v.Replace("\"", "\\\"") + "\"";
            var sb = new StringBuilder("[");
            foreach (var c in Clips.All)
            {
                if (sb.Length > 1) sb.Append(",\n");
                sb.Append("{\"id\":" + S(c.Id) + ",\"title\":" + S(c.Title) + ",\"length\":" + F(c.Length) + ",\"back\":" + c.Back + ",\"notes\":[" +
                          string.Join(",", c.Notes.Select(n => "[" + F(n.T) + "," + S(n.Text) + "]")) + "],\"actors\":[" +
                          string.Join(",", c.Actors.Select(a => "{\"kind\":" + (int)a.Kind + ",\"src\":" + S(a.Source) + ",\"alt\":" + S(a.Alt) +
                              ",\"fps\":" + F(a.Fps) + ",\"cell\":" + a.Cell + ",\"cells\":" + a.Cells + ",\"w\":" + F(a.W) + ",\"h\":" + F(a.H) +
                              ",\"px\":" + F(a.PivotX) + ",\"py\":" + F(a.PivotY) + ",\"color\":" + a.Color + ",\"size\":" + a.Size + ",\"r\":" + F(a.Radius) + ",\"lin\":" + (a.Linear ? "true" : "false") +
                              ",\"keys\":[" + string.Join(",", a.Keys.Select(k => "[" + F(k.T) + "," + F(k.X) + "," + F(k.Y) + "," + F(k.Scale) + "," +
                                                                                     F(k.Rot) + "," + F(k.Alpha) + "]")) + "]}")) + "]}");
            }
            return sb.Append("]").ToString();
        }

        public static string Root()
        {
            var d = new DirectoryInfo(AppContext.BaseDirectory);
            while (d != null && !Directory.Exists(Path.Combine(d.FullName, "Assets", "Resources"))) d = d.Parent;
            return d?.FullName;
        }

        public static void Run(Action<bool, string> check)
        {
            Quests(check);
            Films(check);
        }

        private static void Claim(ShopGame g, string id, Action<bool, string> check)
        {
            check(g.CurrentGuide != null && g.CurrentGuide.Id == id && g.GuideReady, "Görev hazır: " + id + " (şu an " + g.CurrentGuide?.Id + ")");
            long before = g.State.money;
            check(g.ClaimGuide().Ok && g.State.money == before + Onboarding.Get(id).Reward, "Harçlık: " + id);
        }

        private static void Quests(Action<bool, string> check)
        {
            var g = ShopGame.NewGame(77);
            check(g.GuideOn && g.CurrentGuide.Id == "open" && !g.GuideReady, "Yeni oyun rehberle başlar");
            check(!g.ClaimGuide().Ok, "Yapılmamış görev harçlık vermez");
            g.StartDay();
            Claim(g, "open", check);
            check(g.CurrentGuide.Id == "serve", "Sonra müşteriler");
            g.State.stats.customersServed = 2;
            Claim(g, "serve", check);
            check(g.CurrentGuide.Id == "price" && !g.GuideReady, "Sonra etiket");
            g.AdjustListPrice(g.State.inventory[0].id, 1);
            Claim(g, "price", check);
            check(g.CurrentGuide.Id == "share", "Sonra Saatgram");
            check(g.PostWatch(g.State.inventory[0].id).Ok, "Paylaşım");
            Claim(g, "share", check);
            check(g.CurrentGuide == null && g.GuideOn, "İlk günün görevleri bitti, rehber sürüyor");
            check(g.State.money >= Furniture.ForDistrict("mahalle").Min(f => Furniture.Cost(f)), "Mobilyacıya para yeter");

            g.State.day = 2;
            check(g.CurrentGuide.Id == "furniture", "İkinci gün mobilyacı");
            var plant = Furniture.ForDistrict("mahalle").OrderBy(f => Furniture.Cost(f)).First();
            check(g.BuyFurniture(plant.Id).Ok, "En ucuz eşya alınır");
            Claim(g, "furniture", check);
            g.GuideVisit(Onboarding.Supplier);
            Claim(g, "supplier", check);

            // 3. gün: kirli saat yoksa o görev atlanır, gelince döner
            g.State.day = 3;
            foreach (var w in g.State.inventory) w.defects = 0;
            check(g.CurrentGuide.Id == "bank", "Kirli saat yokken temizlik görevi beklemez");
            g.State.inventory[0].defects = (int)WatchDefect.Kirli;
            check(g.CurrentGuide.Id == "repair", "Kirli saat gelince görev çıkar");
            g.State.inventory[0].defects = 0;

            foreach (var q in Onboarding.All.Where(x => x.Day >= 3 && x.Id != "repair"))
            {
                g.State.day = Math.Max(g.State.day, q.Day);
                check(g.CurrentGuide != null && g.CurrentGuide.Id == q.Id, "Sıra: " + q.Id);
                g.GuideVisit(q.Id);
                Claim(g, q.Id, check);
            }
            check(!g.GuideOn && g.CurrentGuide == null, "Son görevle rehber biter");
            int marks = g.State.guideMarks.Count;
            g.GuideVisit("bos");
            check(g.State.guideMarks.Count == marks, "Rehber bitince uğramalar yazılmaz");

            // Eski kayıtta rehber açılmaz; kapatılabilir
            check(!new GameState().guideOn, "Eski kayıtta rehber yok");
            var h = ShopGame.NewGame(78);
            h.StopGuide();
            check(!h.GuideOn && h.CurrentGuide == null, "Rehber kapatılır");
            long total = Onboarding.All.Sum(q => q.Reward);
            check(total <= 2_500, "Harçlıklar küçük: " + total);
            check(Onboarding.All.Max(q => q.Day) == Onboarding.Days, "Rehber " + Onboarding.Days + " gün sürer");
            for (int d = 1; d <= Onboarding.Days; d++) check(Onboarding.CountOfDay(d) >= 2, "Her gün en az iki görev: " + d);
            check(Onboarding.All.All(q => q.Title.Length <= 26 && q.Why.Length <= 36), "Görev yazıları kısa");
        }

        private static void Films(Action<bool, string> check)
        {
            string root = Root();
            string art = root == null ? null : Path.Combine(root, "Assets", "Resources", "Art");
            check(art != null, "Proje kökü bulundu");
            foreach (var c in Clips.All)
            {
                check(c.Length >= 5f && c.Length <= 8f, c.Id + ": kısa film");
                check(c.Notes.Count >= 2 && c.Notes[0].T == 0f && c.Notes.All(n => n.Text.Length <= 34 && n.T < c.Length), c.Id + ": yazılar kısa");
                foreach (var a in c.Actors)
                {
                    check(a.Keys.Count > 0, c.Id + ": anahtar kare var (" + a.Source + ")");
                    bool ordered = true;
                    for (int i = 1; i < a.Keys.Count; i++) if (a.Keys[i].T < a.Keys[i - 1].T - 0.0001f) ordered = false;
                    check(ordered, c.Id + ": anahtar kareler sıralı (" + a.Kind + " " + a.Source + ")");
                    foreach (var src in new[] { a.Source, a.Alt })
                    {
                        if (src == null || (a.Kind != ClipKind.Art && a.Kind != ClipKind.Icon)) continue;
                        string file = Path.Combine(art, (a.Kind == ClipKind.Icon ? "Icons/" : "") + src);
                        check(File.Exists(file + ".png") || File.Exists(file + ".jpg"), c.Id + ": çizim var: " + src);
                    }
                }
            }
            check(Clips.All.Select(c => c.Id).Distinct().Count() == Clips.All.Count, "Film kimlikleri tekil");

            // Elin göstereceği her işaret arayüzde gerçekten konuyor mu
            var views = string.Concat(Directory.GetFiles(Path.Combine(root, "Assets", "Scripts", "Views"), "*.cs", SearchOption.AllDirectories)
                .Select(File.ReadAllText));
            foreach (var tag in Onboarding.All.SelectMany(q => q.Path).Distinct())
                check(views.Contains("\"" + tag + "\"") || tag.StartsWith("tab.") || tag.StartsWith("phone.") || tag.StartsWith("map."), "İşaret arayüzde var: " + tag);
            foreach (var id in new[] { "sell", "buy", "cabinet", "saatgram", "furniture", "clean", "chase", "auction" })
                check(views.Contains("\"" + id + "\""), "Film gösteriliyor: " + id);
        }
    }
}
