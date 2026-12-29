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
                    LoadPeople();
                    var mode = (MiniTower.Scene)Enum.Parse(typeof(MiniTower.Scene), opt("scene", "Done"));
                    var state = TowerOf(opt("choice", "0-1-0-0-0-0"));
                    if (opt("built", "0") == "1") state.cast[(int)TowerJob.Insaat] = 3;
                    return new MiniTower(state, mode, seed) { Hour = float.Parse(opt("hour", "10"), inv) };
                case "towerdesign": return Studio(TowerOf(opt("choice", "0-1-0-0-1-0")), seed, opt("tab", "-1"));
                case "cast": return new MiniCast(seed);
                case "dial": return new MiniDial(TowerOf(opt("choice", "0-1-2-2-1-0")), seed);
                case "crane": return new MiniCrane(TowerOf(opt("choice", "1-1-2-2-1-0")), seed);
                case "gears": return new MiniMachine(TowerOf(opt("choice", "0-1-2-2-1-0")), seed);
                case "tune": return new MiniTune(opt("tune", ""), seed);
                case "towerredo": return Studio(TowerOf(opt("choice", "0-1-0-0-1-0-0-0-0-0")), seed, opt("tab", "-1"), true);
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
            if (g is MiniTowerDesigner d) return Play(d);
            if (g is MiniCast c) return Play(c);
            if (g is MiniDial l) return Play(l);
            if (g is MiniCrane v) return Play(v);
            if (g is MiniMachine m) return Play(m);
            if (g is MiniTune u) return Play(u);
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
            f.Down(100f, 100f);
            while (g.Level < 0.925 && !g.Done) yield return 0;
            f.Up();
            while (g.Now == MiniCast.Stage.Pour)
            {
                // Son damlalar kısa dokunuşlarla
                f.Down(100f, 100f);
                foreach (int _ in Finger.Wait(0.18f)) yield return 0;
                f.Up();
                foreach (int _ in Finger.Wait(0.7f)) yield return 0;
            }
            while (g.Now != MiniCast.Stage.Ring)
            {
                if (g.Now == MiniCast.Stage.Break) { f.Down(g.MoldPos.X + 40f, g.MoldPos.Y - 60f); f.Up(); }
                foreach (int _ in Finger.Wait(0.55f)) yield return 0;
            }
            while (!g.Done)
            {
                if (!g.Rung) { f.Down(g.BellPos.X, g.BellPos.Y); f.Up(); }
                foreach (int _ in Finger.Wait(0.4f)) yield return 0;
            }
        }

        private static IEnumerable<int> Play(MiniDial g)
        {
            var f = new Finger(g) { Speed = 1500f };
            foreach (int _ in Finger.Wait(0.8f)) yield return 0;
            for (int n = 0; n < MiniDial.Slices; n++)
            {
                int i = (n * 5 + 2) % MiniDial.Slices;
                // İlkinde önce yanlış göz denenir
                foreach (int slot in n == 0 ? new[] { (i + 2) % MiniDial.Slices, i } : new[] { i })
                {
                    var p = g.SlicePos(i);
                    f.Down(p.X, p.Y);
                    var a = g.SlotPos(slot);
                    foreach (int _ in f.To(a.X + 12f, a.Y - 8f)) yield return 0;
                    foreach (int _ in Finger.Wait(0.2f)) yield return 0;
                    f.Up();
                    foreach (int _ in Finger.Wait(0.5f)) yield return 0;
                }
            }
            var h = g.HandsPos;
            f.Down(h.X, h.Y);
            foreach (int _ in f.To(g.Center.X + 20f, g.Center.Y + 10f)) yield return 0;
            f.Up();
            while (!g.Done) yield return 0;
        }

        /// <summary>Parça ortadan geçerken dokunur; slack: ne kadar kaçıkken (kule biriminde).</summary>
        private static IEnumerable<int> Play(MiniCrane g, float slack = 0f)
        {
            var f = new Finger(g);
            float last = 0f;
            while (!g.Done)
            {
                float x = g.Offset - slack;
                if (g.Swinging && last != 0f && last < 0f != x < 0f) { f.Down(0f, 0f); f.Up(); last = 0f; }
                else last = g.Swinging ? x : 0f;
                yield return 0;
            }
        }

        private static IEnumerable<int> Play(MiniMachine g)
        {
            var f = new Finger(g) { Speed = 1500f };
            foreach (int _ in Finger.Wait(0.8f)) yield return 0;
            // Önce büyük çark yanlış mile denenir, sonra doğruları
            foreach (var (i, axles) in new[] { (1, new[] { 0, 1 }), (0, new[] { 0 }), (2, new[] { 2 }), (3, new[] { 3 }) })
                foreach (int axle in axles)
                {
                    var p = g.GearPos(i);
                    f.Down(p.X, p.Y);
                    var a = g.AxlePos(axle);
                    foreach (int _ in f.To(a.X + 20f, a.Y - 10f)) yield return 0;
                    f.Up();
                    foreach (int _ in Finger.Wait(0.7f)) yield return 0;
                }
            while (g.Now == MiniMachine.Stage.Weight || g.Now == MiniMachine.Stage.Wind || g.Now == MiniMachine.Stage.Bob)
            {
                if (g.Now == MiniMachine.Stage.Wind)
                {
                    // Kolu parmakla daire çizerek çevirir
                    foreach (int _ in Finger.Wait(0.5f)) yield return 0;
                    var c = g.CrankPos;
                    f.Down(c.X + 110f, c.Y);
                    for (float q = 0f; g.Now == MiniMachine.Stage.Wind; q += 0.42f)
                        foreach (int _ in f.To(c.X + MathF.Cos(q) * 110f, c.Y + MathF.Sin(q) * 110f)) yield return 0;
                    f.Up();
                    continue;
                }
                foreach (int _ in Finger.Wait(0.8f)) yield return 0;
                var p = g.ItemPos;
                f.Down(p.X, p.Y);
                var a = g.ItemGoal;
                foreach (int _ in f.To(a.X + 14f, a.Y + 10f)) yield return 0;
                f.Up();
            }
            if (g.Now == MiniMachine.Stage.Push)
            {
                var b = g.BobPos;
                f.Down(b.X, b.Y);
                foreach (int _ in f.To(b.X + 130f, b.Y - 20f)) yield return 0;
                f.Up();
            }
            while (g.Now == MiniMachine.Stage.Rate)
            {
                foreach (int _ in Finger.Wait(1.2f)) yield return 0;
                if (g.Now != MiniMachine.Stage.Rate) break;
                var b = g.BobPos;
                float off = g.RateError;
                f.Down(b.X, b.Y);
                foreach (int _ in f.To(b.X, b.Y - off * 0.9f)) yield return 0;
                f.Up();
            }
            while (!g.Done) yield return 0;
        }

        /// <summary>Beste: üç pim çakılır, biri sökülür, zar atılır, dinlenir, takılır.</summary>
        private static IEnumerable<int> Play(MiniTune g)
        {
            var f = new Finger(g);
            foreach (int _ in Finger.Wait(0.4f)) yield return 0;
            foreach (var (row, bell) in new[] { (0, 4), (3, 6), (3, 6), (5, 1) })
            {
                var p = g.HolePos(row, bell);
                foreach (int _ in f.Tap(p.X, p.Y)) yield return 0;
                foreach (int _ in Finger.Wait(0.4f)) yield return 0;
            }
            foreach (int _ in f.Tap(g.PlayPos.X, g.PlayPos.Y)) yield return 0;
            while (g.Playing) yield return 0;
            foreach (int _ in f.Tap(g.DonePos.X, g.DonePos.Y)) yield return 0;
            while (!g.Done) yield return 0;
        }

        private static MiniTowerDesigner Studio(TowerState t, int seed, string tab, bool redo = false)
        {
            var d = new MiniTowerDesigner(t, seed, redo) { Title = "Koca Saat", Budget = 40_000_000, TopInset = 0f };
            d.Picked = (part, option) => t.choice[(int)part] = option;
            int k = int.Parse(tab, CultureInfo.InvariantCulture);
            if (k >= 0) d.Open((TowerPart)k);
            return d;
        }

        /// <summary>Tasarım: bütün sekmeler ve kartlar sırayla, zar, gece hâli, kuleye dokunma.</summary>
        private static IEnumerable<int> Play(MiniTowerDesigner g)
        {
            var f = new Finger(g);
            void Tap(MiniVec p) { f.Down(p.X, p.Y); f.Up(); }
            foreach (int _ in Finger.Wait(0.5f)) yield return 0;
            for (int part = 0; part < ClockTower.PartCount; part++)
            {
                if (!g.Has((TowerPart)part)) continue;
                Tap(g.TabPos((TowerPart)part));
                foreach (int _ in Finger.Wait(0.5f)) yield return 0;
                for (int o = 0; o < ClockTower.Options[part].Length; o++)
                {
                    Tap(g.CardPos(o));
                    foreach (int _ in Finger.Wait(0.6f)) yield return 0;
                }
            }
            Tap(g.NightPos);
            foreach (int _ in Finger.Wait(1f)) yield return 0;
            Tap(g.DicePos);
            foreach (int _ in Finger.Wait(1.5f)) yield return 0;
            while (true) yield return 0;
        }

        private static IEnumerable<int> Play(MiniTower g)
        {
            var f = new Finger(g) { Speed = 700f };
            foreach (int _ in Finger.Wait(1f)) yield return 0;
            if (g.Mode == MiniTower.Scene.Done) { g.Ring(6f); while (true) yield return 0; }
            if (g.Mode != MiniTower.Scene.Opening) { while (true) yield return 0; }
            var r = g.RopePos;
            f.Down(r.X, r.Y);
            foreach (int _ in f.To(r.X, r.Y + 420f)) yield return 0;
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

            // Kule: her bölümün her seçeneği, bütün sahnelerde, günün farklı saatlerinde ve ekran boylarında
            for (int part = 0; part < ClockTower.PartCount; part++)
                for (int o = 0; o < ClockTower.Options[part].Length; o++)
                {
                    var t = new TowerState();
                    for (int i = 0; i < t.choice.Length; i++) t.choice[i] = (o + i) % ClockTower.Options[i].Length;
                    t.choice[part] = o;
                    string who = "kule " + ClockTower.PartNames[part] + " " + o + " ";
                    float height = new[] { 860f, 1200f, 1900f }[(part + o) % 3];
                    foreach (MiniTower.Scene mode in Enum.GetValues(typeof(MiniTower.Scene)))
                    {
                        t.cast[(int)TowerJob.Insaat] = o % 2;
                        var g = new MiniTower(t, mode, part * 10 + o) { Hour = 5f * part + 2.3f * o, Minute = 17f * part % 60 };
                        g.Resize(height);
                        g.Ring(1f);
                        for (int f = 0; f < 60; f++) { g.Advance(Dt); g.Step(Dt); if (f % 30 == 0) Inspect(g, who + mode, art, check, ref most); }
                        check(!g.Done, who + mode + ": kendi kendine bitti");
                    }
                    var icon = new MiniTowerIcon(t, 1) { Built = o - 1, Covered = part == 1, Hour = 7f * o };
                    icon.Resize(330f);
                    icon.Step(Dt);
                    Inspect(icon, who + "harita", art, check, ref most);
                }
            {
                var g = new MiniTower(TowerOf("1-1-1-1-1-1"), MiniTower.Scene.Opening, 3);
                float end = 0f;
                Drive(g, 1300f, CityBot(g), t => { end = t; if ((int)(t * 60f) % 20 == 0) Inspect(g, "açılış", art, check, ref most); return true; });
                check(g.Done && g.Lit && end < 20f, "açılış: ip çekilince tören bitmeli (" + end + " sn)");
                int tapped = 0;
                var done = new MiniTower(TowerOf("1-1-1-1-1-1"), MiniTower.Scene.Done, 3);
                done.Tapped = () => { tapped++; done.Ring(3f); };
                done.Resize(1300f);
                done.PointerDown(0f, 0f);
                done.PointerUp(0f, 0f);
                done.PointerDown(0f, 0f);
                check(tapped == 1 && done.Ringing, "çalışan kule dokununca bir kez çalmalı");
            }

            // Her gövdenin beş rengi: hepsinin çizimi var, gövde değişince yeni gövde kendi rengiyle gelir
            for (int body = 0; body < ClockTower.Colors.Length; body++)
            {
                var t = TowerOf(body + "-1-0-0-0-0-0-0-0-0");
                var seen = new HashSet<string>();
                for (int o = 0; o < ClockTower.Colors[body].Length; o++)
                {
                    t.choice[(int)TowerPart.Renk] = o;
                    var tower = new MiniTower(t, MiniTower.Scene.Done, o) { Hour = 6f * o };
                    tower.Resize(1500f);
                    tower.Step(Dt);
                    tower.Paint();
                    Inspect(tower, "gövde rengi", art, check, ref most);
                    seen.UnionWith(tower.D.Items.Where(i => i.Art == "Kule/" + TowerArt.Body(body, o) + "_house").Select(i => i.Art));
                }
                check(seen.Count == 5, "gövde " + body + " renk çizimleri: " + seen.Count);
                var g = Studio(t, 3, "0");
                g.Picked = (part, o) => t.choice[(int)part] = o;
                g.Resize(1750f);
                g.Choose((body + 1) % 4);
                check(t.Choice(TowerPart.Govde) == (body + 1) % 4 && t.Choice(TowerPart.Renk) == 0, "yeni gövde kendi rengiyle gelmeli");
            }

            // Tasarım: her kart seçilir, zar kasaya sığan kule bulur, kuledeki parçaya dokununca sekmesi açılır
            foreach (float height in new[] { 1300f, 1750f, 2050f })
            {
                var t = TowerOf("0-0-0-0-0-0");
                var g = Studio(t, 5, "-1");
                g.TopInset = 90f;
                var picked = new HashSet<string>();
                for (int i = 0; i < t.choice.Length; i++) picked.Add((TowerPart)i + "-0"); // baştan seçili
                g.Picked = (part, o) => { t.choice[(int)part] = o; picked.Add(part + "-" + o); };
                Drive(g, height, CityBot(g), s => { if ((int)(s * 60f) % 24 == 0) Inspect(g, "kule tasarımı", art, check, ref most); return s < 42f; });
                check(picked.Count == ClockTower.Options.Sum(x => x.Length), "kule tasarımı: bütün kartlar seçilebilmeli: " + picked.Count);
                check(g.NightView && !g.Done, "kule tasarımı: gece düğmesi");
                g.Budget = 14_000_000;
                for (int i = 0; i < 6; i++)
                {
                    g.Shuffle();
                    check(ClockTower.Cost(t.choice) <= g.Budget, "zar kasaya sığmalı: " + ClockTower.Cost(t.choice));
                    for (int f = 0; f < 70; f++) { g.Advance(Dt); g.Step(Dt); }
                }
                g.Open(TowerPart.Govde);
                for (int f = 0; f < 90; f++) g.Step(Dt);
                g.PointerDown(0f, g.TabPos(TowerPart.Govde).Y - 170f);
                g.PointerUp(0f, g.TabPos(TowerPart.Govde).Y - 170f);
                check(g.Tab == TowerPart.Govde, "kaideye dokununca gövde: " + g.Tab);
            }
            check(MiniTowerDesigner.Short(18_500_000) == "18,5 milyon" && MiniTowerDesigner.Short(800_000) == "800 bin" && MiniTowerDesigner.Short(0) == "ücretsiz", "tutar yazısı");

            // Çan: düzgün döken üç yıldız alır, hiç dokunmayan bitiremez, bırakmayan taşırır
            {
                int best = 0;
                for (int seed = 1; seed <= 4; seed++)
                {
                    var g = new MiniCast(seed);
                    float end = 0f;
                    Drive(g, seed % 2 == 0 ? 1200f : 1800f, CityBot(g), t => { end = t; if ((int)(t * 60f) % 30 == 0) Inspect(g, "çan", art, check, ref most); return t < 60f; });
                    check(g.Done && g.Stars >= 2 && end < 25f, "çan " + seed + ": " + g.Stars + " yıldız, " + end + " sn");
                    best = Math.Max(best, g.Stars);
                }
                check(best == 3, "çan: düzgün döken en fazla " + best + " yıldız aldı");
                var idle = new MiniCast(5);
                Drive(idle, 1400f, Idle(), t => t < 15f);
                check(!idle.Done && idle.Now == MiniCast.Stage.Pour, "çan: dokunmadan döküldü");
                var over = new MiniCast(6);
                over.Resize(1400f);
                over.PointerDown(0f, 0f);
                for (int f = 0; f < 900 && over.Now == MiniCast.Stage.Pour; f++) over.Step(Dt);
                check(over.Now != MiniCast.Stage.Pour && over.Stars == 1, "çan: bırakmayan taşırmalı");
            }

            // Kadran: yanlış göze oturmaz, altı dilim ve ibreler takılınca biter
            for (int face = 0; face < ClockTower.Options[(int)TowerPart.Kadran].Length; face++)
            {
                var g = new MiniDial(TowerOf("0-0-0-" + face + "-1-0"), 3 + face);
                float end = 0f;
                Drive(g, new[] { 1200f, 1500f, 1900f, 1350f }[face], CityBot(g), t => { end = t; if ((int)(t * 60f) % 30 == 0) Inspect(g, "kadran", art, check, ref most); return t < 60f; });
                check(g.Done && g.Mistakes == 1 && end < 40f, "kadran " + face + ": hata " + g.Mistakes + ", " + end + " sn");
                var idle = new MiniDial(TowerOf("0-0-0-0-0-0"), 2);
                Drive(idle, 1500f, Idle(), t => t < 10f);
                check(!idle.Done && !idle.Complete, "kadran: dokunmadan bitti");
            }

            // Vinç: ortalayan üç yıldız alır, kaçıran da bitirebilir
            for (int height = 0; height < 3; height++)
            {
                var g = new MiniCrane(TowerOf(height + "-" + height + "-" + height + "-0-0-1-0"), 4 + height);
                float end = 0f;
                Drive(g, 1300f + 300f * height, CityBot(g), t => { end = t; if ((int)(t * 60f) % 30 == 0) Inspect(g, "vinç", art, check, ref most); return t < 90f; });
                check(g.Done && g.Missed == 0 && g.Score > 0.9 && end < 45f, "vinç " + height + ": puan " + g.Score.ToString("0.00") + ", kaçan " + g.Missed + ", " + end + " sn");
                var bad = new MiniCrane(TowerOf("0-0-0-0-0-0"), 9);
                Drive(bad, 1500f, Play(bad, 90f), t => t < 90f);
                check(bad.Done && bad.Score < 0.9 && bad.Score > 0.4, "vinç: özensiz puan " + bad.Score.ToString("0.00"));
            }
            {
                var miss = new MiniCrane(TowerOf("0-0-0-0-0-0"), 9);
                Drive(miss, 1500f, Play(miss, 200f), t => t < 6f);
                check(miss.Missed > 0 && miss.Built == 0, "vinç: uzağa düşen parça oturmamalı");
            }

            // Makine: büyük çark dar yere sığmaz; çarklar, ağırlık, kol, sarkaç, ayar
            for (int face = 0; face < ClockTower.Options[(int)TowerPart.Kadran].Length; face++)
            {
                var g = new MiniMachine(TowerOf("0-1-0-" + face + "-1-0"), 4 + face);
                float end = 0f;
                Drive(g, new[] { 1200f, 1500f, 1900f, 1350f }[face], CityBot(g), t => { end = t; if ((int)(t * 60f) % 30 == 0) Inspect(g, "makine", art, check, ref most); return t < 60f; });
                check(g.Done && g.Mistakes == 1 && g.Score > 0.9 && end < 45f, "makine " + face + ": hata " + g.Mistakes + ", aşama " + g.Now + ", " + end + " sn");
                var idle = new MiniMachine(TowerOf("0-0-0-0-0-0"), 2);
                Drive(idle, 1500f, Idle(), t => t < 10f);
                check(!idle.Done && idle.Now == MiniMachine.Stage.Gears, "makine: dokunmadan kuruldu");
            }
            {
                // Fazla çark (19 diş) hiçbir mile uymaz: tambur yanında boşa döner, kadranın yanına sığmaz
                var g = new MiniMachine(TowerOf("0-1-0-0-1-0"), 5);
                g.Resize(1500f);
                void Put(int gear, int axle)
                {
                    var a = g.GearPos(gear);
                    var b = g.AxlePos(axle);
                    g.PointerDown(a.X, a.Y);
                    g.PointerMove(b.X, b.Y);
                    g.PointerUp(b.X, b.Y);
                    for (int i = 0; i < 60; i++) g.Step(Dt);
                }
                Put(4, 0);
                check(g.Mistakes == 1 && MiniVec.Dist(g.GearPos(4), g.AxlePos(0)) < 4f, "fazla çark boşa döner: " + g.Mistakes);
                Put(4, 2);
                check(g.Mistakes == 2 && MiniVec.Dist(g.GearPos(4), g.AxlePos(2)) > 100f, "fazla çark sığmaz: " + g.Mistakes);
                foreach (int i in new[] { 3, 2, 1, 0 }) Put(i, i);
                check(g.Now == MiniMachine.Stage.Weight && g.Mistakes == 2, "çarklar her sırayla takılabilir: " + g.Now + ", " + g.Mistakes);
            }

            // Beste: pim çakılır, sökülür, boş silindir takılmaz
            {
                var g = new MiniTune(null, 4);
                Drive(g, 1300f, CityBot(g), t => { if ((int)(t * 60f) % 20 == 0) Inspect(g, "beste", art, check, ref most); return t < 40f; });
                check(g.Done && g.Tune == "534052302310", "beste: " + g.Tune);
                var empty = new MiniTune("100000000000", 4);
                empty.Resize(1900f);
                var p = empty.HolePos(0, 0);
                empty.PointerDown(p.X, p.Y);
                empty.PointerUp(p.X, p.Y);
                empty.PointerDown(empty.DonePos.X, empty.DonePos.Y);
                empty.PointerUp(empty.DonePos.X, empty.DonePos.Y);
                for (int i = 0; i < 600; i++) empty.Step(Dt);
                check(!empty.Done && empty.Tune == "000000000000", "boş beste takılmaz");
                empty.PointerDown(empty.DicePos.X, empty.DicePos.Y);
                check(empty.Tune == ClockTower.CleanTune(empty.Tune) && empty.Playing, "zar beste yapar: " + empty.Tune);
            }
            {
                // Biten kulenin süslemesi: yapı sekmeleri yok, para yalnız değişenlerden
                var t = TowerOf("1-2-2-1-1-0-1-1-1-1");
                var was = (int[])t.choice.Clone();
                var g = Studio(t, 6, "-1", true);
                Drive(g, 1700f, CityBot(g), s => { if ((int)(s * 60f) % 24 == 0) Inspect(g, "kule süslemesi", art, check, ref most); return s < 30f; });
                check(!g.Has(TowerPart.Govde) && !g.Has(TowerPart.Kadran) && t.choice.Take(4).SequenceEqual(was.Take(4)), "süslemede yapı değişmez");
                g.Budget = 0;
                for (int i = 0; i < 4; i++)
                {
                    g.Shuffle();
                    check(g.Price(t.choice) == 0, "parasız zar bedava süs bulur: " + g.Price(t.choice));
                    for (int f = 0; f < 70; f++) { g.Advance(Dt); g.Step(Dt); }
                }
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
