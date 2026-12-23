using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using SaatOyunu.Core;

namespace SaatOyunu.Tests
{
    /// <summary>
    /// Mini oyunlar: otomatik oyuncu her oyunu baştan sona parmakla oynar; bittiği, puanı, süresi ve çizimleri denetlenir.
    /// "mini" komutu aynı oyuncunun oynadığı karelerin çizim listesini verir (Tests/MiniPreview/render.js bunları çizer):
    ///   dotnet run --project Tests/CoreTests -- mini repair 1771 --at 1,4,8 --seed 3 --model t4_roler_gunluk
    /// </summary>
    internal static partial class MiniTests
    {
        private const float Dt = 1f / 60f;

        /// <summary>Oyunu oynayan parmak: her "yield" bir karedir.</summary>
        private sealed class Finger
        {
            public readonly MiniPlay Game;
            public float X, Y;
            public float Speed = 1500f; // ekran birimi/sn

            public Finger(MiniPlay game)
            {
                Game = game;
            }

            public void Down(float x, float y)
            {
                X = x;
                Y = y;
                Game.PointerDown(x, y);
            }

            public void Up() => Game.PointerUp(X, Y);

            public IEnumerable<int> Tap(float x, float y)
            {
                Down(x, y);
                yield return 0;
                yield return 0;
                Up();
                yield return 0;
            }

            public IEnumerable<int> To(float x, float y)
            {
                for (int guard = 0; guard < 2000; guard++)
                {
                    float d = MiniVec.Dist(X, Y, x, y), s = Speed * Dt;
                    if (d < 0.5f) yield break;
                    X = d <= s ? x : X + (x - X) / d * s;
                    Y = d <= s ? y : Y + (y - Y) / d * s;
                    Game.PointerMove(X, Y);
                    yield return 0;
                }
            }

            public static IEnumerable<int> Wait(float sec)
            {
                for (float t = 0f; t < sec; t += Dt) yield return 0;
            }
        }

        // ------------------------------------------------------------------
        //  Otomatik oyuncular

        private static IEnumerable<int> Play(MiniClean g)
        {
            var f = new Finger(g);
            foreach (int _ in Finger.Wait(0.5f)) yield return 0;
            for (int guard = 0; guard < 400 && !g.Done; guard++)
            {
                int need = g.Need;
                if (g.Tool != need)
                {
                    var t = g.ToolPos(need);
                    foreach (int _ in f.Tap(t.X, t.Y)) yield return 0;
                    foreach (int _ in Finger.Wait(0.15f)) yield return 0;
                    continue;
                }
                if (need == MiniClean.Brush)
                {
                    var c = g.Clusters.Find(q => !q.Done);
                    if (c == null) { yield return 0; continue; }
                    var p = g.ToScreen(c.X - 40f, c.Y);
                    f.Down(p.X, p.Y);
                    for (int i = 0; i < 40 && !c.Done; i++)
                    {
                        var s = g.Specks.Find(q => q.Gone <= 0f && g.Clusters[q.Cluster] == c);
                        if (s == null) break;
                        p = g.ToScreen(s.X + (i % 2 == 0 ? 50f : -50f), s.Y);
                        foreach (int _ in f.To(p.X, p.Y)) yield return 0;
                    }
                    f.Up();
                    yield return 0;
                }
                else if (need == MiniClean.Spray)
                {
                    var w = g.Prints.Find(q => !q.Done && !q.Wet);
                    var p = g.ToScreen(w.X, w.Y);
                    foreach (int _ in f.Tap(p.X, p.Y)) yield return 0;
                    foreach (int _ in Finger.Wait(0.15f)) yield return 0;
                }
                else
                {
                    var w = g.Prints.Find(q => !q.Done);
                    var d = g.Drops.Find(q => !q.Gone);
                    if (w == null && d == null) { yield return 0; continue; }
                    float x = w != null ? w.X : d.X, y = w != null ? w.Y : d.Y;
                    var p = g.ToScreen(x, y - (w != null ? 80f : 0f));
                    f.Down(p.X, p.Y);
                    for (int i = 0; i < 12 && (w != null ? !w.Done : !d.Gone); i++)
                    {
                        p = g.ToScreen(x + (i % 2 == 0 ? 70f : -70f), y + (w != null ? -80f + i * 24f : 0f));
                        foreach (int _ in f.To(p.X, p.Y)) yield return 0;
                    }
                    f.Up();
                    yield return 0;
                }
            }
        }

        private static IEnumerable<int> Play(MiniPolish g)
        {
            foreach (int _ in Finger.Wait(0.6f)) yield return 0;
            while (!g.Done)
            {
                if (!g.Ready) { yield return 0; continue; }
                g.PointerDown(0f, 100f);
                int before = g.Index;
                while (g.Index == before && g.Value < g.ZoneCenter && !g.Done) yield return 0;
                g.PointerUp(0f, 100f);
                yield return 0;
            }
        }

        private static IEnumerable<int> Play(MiniRepair g)
        {
            var f = new Finger(g);
            foreach (int _ in Finger.Wait(0.7f)) yield return 0;
            var b = g.PegPos(g.Broken);
            foreach (int _ in f.Tap(b.X, b.Y)) yield return 0;
            foreach (int _ in Finger.Wait(0.4f)) yield return 0;
            foreach (var q in g.Gears)
            {
                var from = g.TrayPos(q);
                var to = g.PegPos(g.Pegs.Find(p => p.Teeth == q.Teeth));
                f.Down(from.X, from.Y);
                foreach (int _ in f.To(to.X, to.Y + 54f)) yield return 0;
                f.Up();
                foreach (int _ in Finger.Wait(0.25f)) yield return 0;
            }
            while (!g.Ready) yield return 0;
            f.Down(g.CrownPos.X, g.CrownPos.Y);
            for (int i = 0; g.Stage == 2 && i < 40; i++)
                foreach (int _ in f.To(g.CrownPos.X + (i % 2 == 0 ? 220f : -220f), g.CrownPos.Y)) yield return 0;
            f.Up();
            f.Speed = 500f;
            while (g.Stage == 3)
            {
                if (!g.Ready) { yield return 0; continue; }
                var at = g.LeverPos(g.Lever);
                f.Down(at.X, at.Y);
                foreach (int _ in f.To(g.LeverPos(g.Target).X, at.Y)) yield return 0;
                int round = g.Rounds;
                while (g.Rounds == round && g.Stage == 3) yield return 0;
                f.Up();
                yield return 0;
            }
            while (!g.Done) yield return 0;
        }

        private static IEnumerable<int> Play(MiniShop g)
        {
            var f = new Finger(g) { Speed = 1700f };
            foreach (int _ in Finger.Wait(1.2f)) yield return 0;
            for (int i = 0; g.Stage == 0 && i < 12; i++)
            {
                float u = 0.18f + i % 3 * 0.32f;
                var a = g.GlassFinger(u, -0.05f);
                var b = g.GlassFinger(u, 1.06f);
                f.Down(a.X, a.Y);
                foreach (int _ in f.To(b.X, b.Y)) yield return 0;
                foreach (int _ in Finger.Wait(0.12f)) yield return 0;
                f.Up();
                yield return 0;
            }
            while (g.Stage == 1) yield return 0;
            float half = g.Height / 2f;
            f.Down(0f, half - 200f);
            bool right = true;
            for (float y = half - 30f; y > -half + 60f && g.Stage == 2; y -= 78f, right = !right)
            {
                var p = MiniShop.VacuumFinger(right ? 440f : -440f, y);
                foreach (int _ in f.To(f.X, p.Y)) yield return 0;
                foreach (int _ in f.To(p.X, p.Y)) yield return 0;
            }
            for (int guard = 0; guard < 300 && g.Stage == 2; guard++)
            {
                if (!g.NextSpot(out float x, out float y)) { yield return 0; continue; }
                var p = MiniShop.VacuumFinger(x, y);
                foreach (int _ in f.To(p.X, p.Y)) yield return 0;
                foreach (int _ in Finger.Wait(0.2f)) yield return 0;
            }
            f.Up();
            while (!g.Done) yield return 0;
        }

        private static IEnumerable<int> Play(MiniChase g)
        {
            while (!g.Done)
            {
                int a = g.Advice();
                if (a == 0) { yield return 0; continue; }
                g.PointerDown(0f, 300f);
                yield return 0;
                if (a == 2)
                {
                    g.PointerMove(0f, 340f);
                    yield return 0;
                    g.PointerMove(0f, 380f);
                }
                g.PointerUp(0f, 300f);
                foreach (int _ in Finger.Wait(0.05f)) yield return 0;
            }
        }

        // ------------------------------------------------------------------

        private static readonly string[] Names = { "clean", "polish", "repair", "shop", "chase" };

        private static MiniPlay Make(string name, WatchModel model, int seed, int dirt = 80, bool guard = false, float bonus = 0f, bool oldStrap = false)
        {
            switch (name)
            {
                case "clean": return new MiniClean(new MiniWatch(model), oldStrap, seed);
                case "polish": return new MiniPolish(new MiniWatch(model), seed);
                case "repair": return new MiniRepair(seed);
                case "shop":
                    int at = Math.Max(0, Catalog.Models.ToList().IndexOf(model));
                    return new MiniShop(Enumerable.Range(0, 6).Select(i => new MiniWatch(Catalog.Models[(at + i * 13) % Catalog.Models.Count])), dirt, seed);
                default: return new MiniChase(new MiniWatch(model), guard, bonus, seed);
            }
        }

        private static IEnumerable<int> Bot(MiniPlay g) =>
            g is MiniClean c ? Play(c) : g is MiniPolish p ? Play(p) : g is MiniRepair r ? Play(r) : g is MiniShop s ? Play(s) : Play((MiniChase)g);

        /// <summary>Oyunu botla oynatır; frame her karede (süre) çağrılır, false dönerse durur.</summary>
        private static void Drive(MiniPlay g, float height, IEnumerable<int> bot, Func<float, bool> frame)
        {
            g.Resize(height);
            var e = bot.GetEnumerator();
            for (float t = 0f; t < 140f; t += Dt)
            {
                if (!frame(t) || g.Done) return;
                e.MoveNext();
                g.Advance(Dt);
                g.Step(Dt);
                g.Sounds.Clear();
            }
        }

        private static void Inspect(MiniPlay g, string who, HashSet<string> art, Action<bool, string> check, ref int most)
        {
            g.Paint();
            int verts = 0;
            for (int i = 0; i < g.D.Count; i++)
            {
                var it = g.D.Items[i];
                if (it.Text != null)
                {
                    if (it.Text.Contains("NaN") || float.IsNaN(it.X + it.Y + it.Rot + it.Scale)) check(false, who + ": bozuk yazı " + it.Text);
                    continue;
                }
                if (it.Art != null) art.Add(it.Art);
                verts += it.Verts.Count;
                foreach (int k in it.Tris)
                    if (k < 0 || k >= it.Verts.Count) { check(false, who + ": bozuk üçgen"); return; }
                foreach (var v in it.Verts)
                    if (float.IsNaN(v.X) || float.IsNaN(v.Y) || float.IsInfinity(v.X) || float.IsInfinity(v.Y)) { check(false, who + ": bozuk köşe"); return; }
                if (it.Verts.Count > 60000) check(false, who + ": parça çok büyük");
            }
            most = Math.Max(most, verts);
        }

        public static void Run(Action<bool, string> check) => Run(check, null);

        public static void Run(Action<bool, string> check, Action<string> log)
        {
            var art = new HashSet<string>();
            float[] heights = { 1288f, 1500f, 1771f };
            var models = Catalog.Models.ToList();
            foreach (string name in Names)
            {
                int runs = name == "chase" ? 24 : name == "shop" ? 9 : 18, three = 0, most = 0;
                float slow = 0f, sum = 0f;
                for (int i = 0; i < runs; i++)
                {
                    var g = Make(name, models[(i * 17 + 5) % models.Count], 1000 + i * 77, 20 + i * 9, i % 3 == 1, i % 3 * 0.25f, i % 2 == 1);
                    float h = name == "chase" ? new[] { 1836f, 2160f, 2592f }[i % 3] : heights[i % 3];
                    int frame = 0;
                    string who = name + " #" + i;
                    Drive(g, h, Bot(g), t =>
                    {
                        if (frame++ % 7 == 0) Inspect(g, who, art, check, ref most);
                        return true;
                    });
                    check(g.Done, who + ": otomatik oyuncu bitiremedi (ilerleme " + g.Progress.ToString("0.00", CultureInfo.InvariantCulture) + ", durum: " + g.Status + ")");
                    if (g.Score >= 0.9) three++;
                    slow = Math.Max(slow, g.Time);
                    sum += g.Time;
                    if (name == "chase") check(((MiniChase)g).Caught || g.Score < 0.4, who + ": yakalanmadan puan verdi");
                    if (g is MiniShop s) check(s.Cleaned > 0.9, who + ": dükkân temizlenmiş sayılmadı");
                    check(g.Note.Length > 0, who + ": bitiş sözü yok");
                }
                log?.Invoke($"{name,-7} {three}/{runs} üç yıldız, ortalama {sum / runs:0.0} sn, en uzun {slow:0.0} sn, en çok {most} köşe");
                check(three >= runs * (name == "chase" ? 0.7 : 0.95), name + ": hatasız oyuncu üç yıldız alamıyor (" + three + "/" + runs + ")");
            }

            // Hiç dokunulmazsa süre işlemez, oyun da bitmez
            foreach (string name in Names)
            {
                if (name == "chase") continue;
                var g = Make(name, models[3], 5);
                int most = 0, n = 0;
                Drive(g, 1500f, Idle(), t =>
                {
                    if (n++ % 30 == 0) Inspect(g, name + " boş", art, check, ref most);
                    return t < 8f;
                });
                check(!g.Done && g.Time == 0f, name + ": dokunmadan süre işledi");
                // Bir kez dokunup bırakınca süre dolar, puan düşük kalır
                g.PointerDown(0f, 0f);
                g.PointerUp(0f, 0f);
                for (int i = 0; i < 7000 && !g.Done; i++)
                {
                    g.Advance(Dt);
                    g.Step(Dt);
                }
                check(g.Done && g.Score <= 0.36, name + ": süre dolunca puan düşük olmalı");
            }
            // Kovalamacada hiç dokunmayan yakalayamaz
            {
                var g = Make("chase", models[3], 5);
                Drive(g, 2160f, Idle(), t => true);
                check(g.Done && g.Score < 0.4, "chase: dokunmadan yakaladı");
            }

            // Yanlış hamleler
            {
                var g = new MiniClean(new MiniWatch(models[5]), false, 3);
                g.Resize(1500f);
                var t = g.ToolPos(MiniClean.Cloth);
                g.PointerDown(t.X, t.Y);
                g.PointerUp(t.X, t.Y);
                var c = g.ToScreen(g.Clusters[0].X, g.Clusters[0].Y);
                g.PointerDown(c.X - 30f, c.Y);
                g.PointerMove(c.X + 30f, c.Y);
                check(g.Errors == 1 && g.Status.Contains("FIRÇA"), "temizlik: bez toza değince camı çizmeli");
            }
            {
                var g = new MiniRepair(3);
                g.Resize(1500f);
                var f = new Finger(g);
                var b = g.PegPos(g.Broken);
                g.PointerDown(b.X, b.Y);
                g.PointerUp(b.X, b.Y);
                check(g.Stage == 1, "tamir: kırık çark sökülmeli");
                var q = g.Gears[0];
                var from = g.TrayPos(q);
                var to = g.PegPos(g.Pegs.Find(p => p.Teeth != q.Teeth));
                f.Down(from.X, from.Y);
                foreach (int _ in f.To(to.X, to.Y + 54f)) { }
                f.Up();
                check(g.Errors == 1 && g.Stage == 1 && q.Peg == null, "tamir: yanlış yuvaya çark oturmamalı (" + g.Status + ")");
            }
            {
                var g = new MiniPolish(new MiniWatch(models[5]), 3);
                g.Resize(1500f);
                g.PointerDown(0f, 0f);
                for (int i = 0; i < 400 && g.Index == 0; i++) g.Step(Dt);
                check(g.Index == 1 && g.Errors >= 1f && g.Marks[0].Burnt, "polisaj: fazla tutunca metal yanmalı");
            }

            // Her sahne boyunda gösterge yayı ve noktalar sahnenin içinde kalmalı (tablet ve geniş pencerede tepesi kesiliyordu)
            foreach (float height in new[] { 1100f, 1288f, 1500f, 1900f })
            {
                var g = new MiniPolish(new MiniWatch(models[5]), 3);
                g.Resize(height);
                g.Paint();
                float top = 0f;
                foreach (var it in g.D.Items.Take(g.D.Count).Where(i => string.IsNullOrEmpty(i.Art) && i.Text == null))
                    foreach (var v in it.Verts) top = MathF.Min(top, v.Y);
                check(top > -height / 2f, "polisaj: " + height + " boyunda gösterge taşıyor: " + top);
            }

            // Her kataloğun saati ve atölye saati çizilebilmeli
            foreach (var m in models)
            {
                int most = 0;
                var w = new MiniWatch(m);
                check(w.Outline.All(r => r > 35f && r < 260f), m.Id + ": kasa ölçüsü bozuk");
                foreach (var g in new MiniPlay[] { new MiniClean(w, false, 9), new MiniClean(w, true, 9), new MiniPolish(w, 9), new MiniShop(new[] { w }, 50, 9) })
                {
                    g.Resize(1500f);
                    Inspect(g, m.Id, art, check, ref most);
                }
            }
            string root = OnboardingTests.Root();
            if (root != null)
                foreach (string a in art)
                    check(File.Exists(Path.Combine(root, "Assets", "Resources", "Art", a.Replace('/', Path.DirectorySeparatorChar) + ".png")), "mini oyun çizimi yok: " + a);
        }

        private static IEnumerable<int> Idle()
        {
            while (true) yield return 0;
        }

        // ------------------------------------------------------------------
        //  Önizleme

        /// <summary>mini oyun yükseklik [--at 1,3,5] [--seed n] [--model id] [--dirt n] [--guard] [--old] [--idle]</summary>
        public static string Dump(string[] args)
        {
            string Opt(string name, string def)
            {
                int i = Array.IndexOf(args, "--" + name);
                return i > 0 && i + 1 < args.Length ? args[i + 1] : def;
            }
            var inv = CultureInfo.InvariantCulture;
            float height = float.Parse(args[2], inv);
            var model = Catalog.Get(Opt("model", "t2_mango_dalgic65"));
            var city = MakeCity(args[1], model, int.Parse(Opt("seed", "7"), inv), Opt);
            var g = city ?? Make(args[1], model, int.Parse(Opt("seed", "7"), inv), int.Parse(Opt("dirt", "80"), inv), args.Contains("--guard"), 0f, args.Contains("--old"));
            var at = Opt("at", "1").Split(',').Select(s => float.Parse(s, inv)).ToList();
            var sb = new StringBuilder("{\"height\":" + height.ToString(inv) + ",\"frames\":[");
            int n = 0;
            Drive(g, height, args.Contains("--idle") ? Idle() : city != null ? CityBot(g) : Bot(g), t =>
            {
                if (n >= at.Count) return false;
                if (t < at[n]) return true;
                g.Paint();
                if (n++ > 0) sb.Append(',');
                Json(sb, g, t);
                return true;
            });
            return sb.Append("]}").ToString();
        }

        private static void Json(StringBuilder sb, MiniPlay g, float t)
        {
            var inv = CultureInfo.InvariantCulture;
            string S(string v) => "\"" + v.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
            string F(float v) => v.ToString("0.###", inv);
            sb.Append("{\"t\":" + F(t) + ",\"time\":" + F(g.Time) + ",\"hint\":" + S(g.Hint) + ",\"status\":" + S(g.Status) + ",\"progress\":" + F(g.Progress) +
                      ",\"limit\":" + F(g.Limit) + ",\"fast\":" + F(g.Fast) + ",\"items\":[");
            for (int i = 0; i < g.D.Count; i++)
            {
                var it = g.D.Items[i];
                if (i > 0) sb.Append(',');
                if (it.Text != null)
                {
                    sb.Append("{\"text\":" + S(it.Text) + ",\"x\":" + F(it.X) + ",\"y\":" + F(it.Y) + ",\"rot\":" + F(it.Rot) + ",\"scale\":" + F(it.Scale) + ",\"size\":" + it.Size +
                              ",\"c\":" + it.Color + ",\"align\":" + it.Align + ",\"max\":" + F(it.Max) + ",\"shadow\":" + (it.Shadow ? 1 : 0) + "}");
                    continue;
                }
                sb.Append("{\"art\":" + (it.Art == null ? "null" : S(it.Art)) + ",\"v\":[");
                for (int k = 0; k < it.Verts.Count; k++)
                {
                    var v = it.Verts[k];
                    if (k > 0) sb.Append(',');
                    sb.Append(F(v.X)).Append(',').Append(F(v.Y)).Append(',').Append(v.U.ToString("0.#####", inv)).Append(',').Append(v.V.ToString("0.#####", inv)).Append(',').Append(v.C);
                }
                sb.Append("],\"i\":[").Append(string.Join(",", it.Tris)).Append("]}");
            }
            sb.Append("]}");
        }
    }
}
