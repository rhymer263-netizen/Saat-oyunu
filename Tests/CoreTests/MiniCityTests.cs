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

        // ------------------------------------------------------------------
        //  Testler

        /// <summary>Şehir sahneleri: her tasarım çizilir, oyunlar biter, mezat teklifleri bozulmadan akar, çizimler var.</summary>
        public static void RunCity(Action<bool, string> check)
        {
            LoadPeople();
            check(MiniPerson.Parts.Count > 30, "müşteri katmanları okunamadı");
            var art = new HashSet<string>();
            int most = 0;

            // Kule: her bölümün her seçeneği, bütün sahnelerde ve ekran boylarında
            for (int part = 0; part < ClockTower.PartCount; part++)
                for (int o = 0; o < ClockTower.Options[part].Length; o++)
                    foreach (MiniTower.Scene mode in Enum.GetValues(typeof(MiniTower.Scene)))
                    {
                        var t = new TowerState();
                        for (int i = 0; i < t.choice.Length; i++) t.choice[i] = (o + i) % ClockTower.Options[i].Length;
                        t.choice[part] = o;
                        var g = new MiniTower(t, mode, part * 10 + o) { Build = 0.1f + 0.25f * o, Hour = 3f * o + 0.5f, Minute = 17f * part % 60 };
                        string who = "kule " + ClockTower.PartNames[part] + " " + o + " " + mode;
                        g.Resize(new[] { 860f, 1200f, 1900f }[(part + o) % 3]);
                        for (int f = 0; f < 60; f++) { g.Advance(Dt); g.Step(Dt); }
                        g.Bump();
                        g.Ring(1f);
                        Inspect(g, who, art, check, ref most);
                        check(!g.Done, who + ": kendi kendine bitti");
                        var icon = new MiniTowerIcon(t, 1) { Build = g.Build };
                        icon.Resize(330f);
                        icon.Step(Dt);
                        Inspect(icon, who + " harita", art, check, ref most);
                    }
            {
                var g = new MiniTower(TowerOf("1-1-1-1-1-1-1"), MiniTower.Scene.Opening, 3);
                float end = 0f;
                Drive(g, 1300f, CityBot(g), t => { end = t; if ((int)(t * 60f) % 20 == 0) Inspect(g, "açılış", art, check, ref most); return true; });
                check(g.Done && g.Cut && end < 20f, "açılış: kurdele kesilince tören bitmeli (" + end + " sn)");
                bool tapped = false;
                var done = new MiniTower(TowerOf("1-1-1-1-1-1-1"), MiniTower.Scene.Done, 3) { Tapped = () => tapped = true };
                done.Resize(1300f);
                done.PointerDown(0f, 0f);
                check(tapped, "çalışan kule dokununca çalmalı");
            }

            // Döküm: düzgün döken iyi yıldız alır, hiç dokunmayan bitiremez, taşıran kötü alır
            for (int piece = 0; piece < ClockTower.CastCount; piece++)
            {
                int best = 0;
                for (int seed = 1; seed <= 6; seed++)
                {
                    var g = new MiniCast(piece, seed);
                    Drive(g, seed % 2 == 0 ? 1200f : 1800f, CityBot(g), t => { if ((int)(t * 60f) % 45 == 0) Inspect(g, "döküm " + piece, art, check, ref most); return t < 60f; });
                    check(g.Done && g.Stars >= 1 && g.Stars <= 3, "döküm " + piece + "/" + seed + ": bitmedi ya da yıldız bozuk");
                    best = Math.Max(best, g.Stars);
                }
                check(best >= 2, "döküm " + piece + ": düzgün döken en fazla " + best + " yıldız aldı");
                var idle = new MiniCast(piece, 5);
                Drive(idle, 1400f, Idle(), t => t < 15f);
                check(!idle.Done, "döküm " + piece + ": dokunmadan bitti");
            }

            // Makine: yanlış mile oturmaz, üç çark takılınca kol çevrilir
            for (int shape = 0; shape < ClockTower.Options[0].Length; shape++)
            {
                var g = new MiniGears(TowerOf(shape + "-1-0-1-0-0-0"), 4 + shape);
                Drive(g, 1500f, CityBot(g), t => { if ((int)(t * 60f) % 45 == 0) Inspect(g, "makine", art, check, ref most); return t < 60f; });
                check(g.Done && g.Assembled, "makine " + shape + ": kurulamadı");
                var idle = new MiniGears(TowerOf("0-0-0-0-0-0-0"), 2);
                Drive(idle, 1500f, Idle(), t => t < 10f);
                check(!idle.Done && !idle.Assembled, "makine: dokunmadan kuruldu");
            }

            // Mezat: üç sahne, saat ve kutu; salonun bütün kişileri
            var models = Catalog.Models.ToList();
            foreach (MiniAuction.Stage stage in Enum.GetValues(typeof(MiniAuction.Stage)))
                for (int run = 0; run < 4; run++)
                {
                    var model = models[(run * 37 + 5) % models.Count];
                    var g = new MiniAuction(stage, 11 + run);
                    g.SetLot(run == 3 ? null : model, run == 3, model.FullName, 1 + run, 5, run == 2);
                    string who = "mezat " + stage + " " + run;
                    float last = 0f;
                    Drive(g, stage == MiniAuction.Stage.Stream ? 760f : 1100f + 150f * run, CityBot(g), t =>
                    {
                        last = t;
                        if ((int)(t * 60f) % 30 == 0) Inspect(g, who, art, check, ref most);
                        return t < 14f;
                    });
                    check(!g.Done && last >= 13.9f, who + ": kendi kendine bitti");
                    // Sıradaki parça, geri çekilen teklif, satılmayan saat
                    g.SetLot(models[run], false, models[run].FullName, 2, 5, false);
                    g.SetPrice(1000, "", false);
                    g.Bid(AuctionHall.People[0].Name, 1100, false, 2, true);
                    g.Silence(2);
                    g.Withdraw(AuctionHall.People[0].Name, 1000, "");
                    g.Excite();
                    g.Passed();
                    for (int f = 0; f < 90; f++) { g.Advance(Dt); g.Step(Dt); if (f % 30 == 0) Inspect(g, who + " sonra", art, check, ref most); }
                }
            for (int i = 0; i + 4 <= AuctionHall.People.Length; i++)
            {
                var g = new MiniAuction(MiniAuction.Stage.Own, i, AuctionHall.People.Skip(i).Take(4).ToList());
                g.SetLot(models[i], false, models[i].FullName, 1, 3, false);
                int hits = 0;
                g.GavelTapped = () => hits++;
                g.Resize(1300f);
                for (int f = 0; f < 60; f++) { g.Advance(Dt); g.Step(Dt); }
                g.PointerDown(0f, -400f);
                check(hits == 0, "kürsü: boş yere dokununca tokmak indi");
                Inspect(g, "kürsü " + i, art, check, ref most);
            }
            check(most > 500, "sahneler boş");
            Exists(art, check);
        }

        /// <summary>Sahnelerin istediği bütün çizimler projede var mı?</summary>
        private static void Exists(HashSet<string> art, Action<bool, string> check)
        {
            string root = OnboardingTests.Root();
            if (root != null)
                foreach (string a in art)
                {
                    string file = Path.Combine(root, "Assets", "Resources", "Art", a.Replace('/', Path.DirectorySeparatorChar));
                    check(File.Exists(file + ".png") || File.Exists(file + ".jpg"), "sahne çizimi yok: " + a);
                }
        }
    }
}
