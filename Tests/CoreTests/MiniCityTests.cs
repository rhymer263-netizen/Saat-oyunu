using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using SaatOyunu.Core;

namespace SaatOyunu.Tests
{
    /// <summary>Saat kulesi ve mezat salonu sahneleri: önizleme ve otomatik oyuncu.</summary>
    internal static partial class MiniTests
    {
        private static TowerState TowerOf(string choice)
        {
            var t = new TowerState();
            var c = choice.Split('-').Select(int.Parse).ToArray();
            for (int i = 0; i < c.Length && i < t.choice.Length; i++) t.choice[i] = c[i];
            t.Normalize();
            return t;
        }

        private static MiniPlay MakeCity(string name, WatchModel model, int seed, Func<string, string, string> opt)
        {
            var inv = CultureInfo.InvariantCulture;
            switch (name)
            {
                case "tower":
                    var mode = (MiniTower.Scene)Enum.Parse(typeof(MiniTower.Scene), opt("scene", "Design"));
                    return new MiniTower(TowerOf(opt("choice", "0-1-0-0-0-0-0")), mode, seed)
                    {
                        Build = float.Parse(opt("build", "1"), inv), Hour = float.Parse(opt("hour", "10"), inv),
                    };
                case "cast": return new MiniCast(int.Parse(opt("piece", "0"), inv), seed);
                case "gears": return new MiniGears(TowerOf(opt("choice", "2-1-2-2-1-1-0")), seed);
                case "auction":
                    LoadPeople();
                    var stage = (MiniAuction.Stage)Enum.Parse(typeof(MiniAuction.Stage), opt("stage", "Hall"));
                    var au = new MiniAuction(stage, seed);
                    au.SetLot(model, opt("box", "0") == "1", model.FullName, 3, 5, opt("star", "0") == "1");
                    return au;
                default: return null;
            }
        }

        private static IEnumerable<int> CityBot(MiniPlay g)
        {
            if (g is MiniTower t) return Play(t);
            if (g is MiniCast c) return Play(c);
            if (g is MiniGears m) return Play(m);
            if (g is MiniAuction a) return Play(a);
            return Idle();
        }

        /// <summary>Müşteri katmanlarının yerlerini arayüzün çizelgesinden (ArtManifest.cs) okur.</summary>
        private static void LoadPeople()
        {
            if (MiniPerson.Parts.Count > 0) return;
            string dir = AppContext.BaseDirectory;
            while (dir != null && !File.Exists(Path.Combine(dir, "Assets/Scripts/Views/ArtManifest.cs"))) dir = Path.GetDirectoryName(dir);
            var channels = new Dictionary<string, int> { ["None"] = 0, ["Skin"] = 1, ["Hair"] = 2, ["Cloth"] = 3, ["Shirt"] = 4, ["Tie"] = 5, ["Cap"] = 6 };
            foreach (Match m in Regex.Matches(File.ReadAllText(Path.Combine(dir, "Assets/Scripts/Views/ArtManifest.cs")),
                "CustomerPartInfo\\(\"(\\w+)\", TintChannel\\.(\\w+), (-?\\d+), (-?\\d+), (\\d+), (\\d+)\\)"))
                MiniPerson.Parts[m.Groups[1].Value] = new MiniPerson.Part
                {
                    Tint = channels[m.Groups[2].Value], X = int.Parse(m.Groups[3].Value), Y = int.Parse(m.Groups[4].Value),
                    W = int.Parse(m.Groups[5].Value), H = int.Parse(m.Groups[6].Value),
                };
        }

        /// <summary>Kısa bir mezat: teklifler, senin teklifin, satıyorum, satıldı.</summary>
        private static IEnumerable<int> Play(MiniAuction g)
        {
            foreach (int _ in Finger.Wait(0.8f)) yield return 0;
            var names = g.StreamMode ? new[] { "antika_halil", "vintage_selin", "mezat_kurdu" } : new[] { "Nermin Hanım", "Feridun Bey", "Ressam Lale" };
            long price = 40000;
            g.Chat("eski_toprak", "Bu saat ucuza gitmez");
            for (int i = 0; i < 3; i++)
            {
                price += 2500;
                g.Bid(names[i], price, false, i == 2 ? 3 : 1);
                g.Chat(names[(i + 1) % 3], i == 0 ? "Kadranı çok temiz" : "Ben varım!");
                foreach (int _ in Finger.Wait(1.3f)) yield return 0;
            }
            if (!g.OwnMode)
            {
                g.Bid("Sen", price += 2500, true);
                foreach (int _ in Finger.Wait(1.3f)) yield return 0;
            }
            g.Call(1);
            foreach (int _ in Finger.Wait(1.2f)) yield return 0;
            g.Call(2);
            foreach (int _ in Finger.Wait(1.2f)) yield return 0;
            g.Sold(g.OwnMode ? names[2] : "Sen", price, !g.OwnMode);
            while (true) yield return 0;
        }

        private static IEnumerable<int> Play(MiniCast g)
        {
            var f = new Finger(g);
            foreach (int _ in Finger.Wait(0.8f)) yield return 0;
            f.Down(200f, -200f);
            while (g.Progress < 0.93f && !g.Done) yield return 0;
            f.Up();
            while (!g.Done) yield return 0;
        }

        private static IEnumerable<int> Play(MiniGears g)
        {
            var f = new Finger(g) { Speed = 1200f };
            foreach (int _ in Finger.Wait(0.8f)) yield return 0;
            // Önce yanlış mil denenir, sonra doğrusu
            foreach (int i in new[] { 2, 0, 1 })
            {
                foreach (int target in i == 2 ? new[] { 1, 2 } : new[] { i })
                {
                    var p = g.GearPos(i);
                    f.Down(p.X, p.Y);
                    var a = g.AxlePos(target);
                    foreach (int _ in f.To(a.X + 20f, a.Y - 10f)) yield return 0;
                    f.Up();
                    foreach (int _ in Finger.Wait(0.6f)) yield return 0;
                }
            }
            var c = g.CrankPos;
            f.Down(c.X + 110f, c.Y);
            for (float a = 0f; !g.Done; a += 0.12f)
            {
                g.PointerMove(c.X + MathF.Cos(a) * 110f, c.Y + MathF.Sin(a) * 110f);
                yield return 0;
            }
        }

        private static IEnumerable<int> Play(MiniTower g)
        {
            var f = new Finger(g) { Speed = 700f };
            foreach (int _ in Finger.Wait(1f)) yield return 0;
            if (g.Mode != MiniTower.Scene.Opening) { while (true) yield return 0; }
            float y = g.Height / 2f - g.Height * 0.17f + g.Height * 0.055f;
            f.Down(-370f, y);
            foreach (int _ in f.To(400f, y)) yield return 0;
            f.Up();
            while (!g.Done) yield return 0;
        }
    }
}
