using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SaatOyunu.Core;

namespace SaatOyunu.Tests
{
    public static partial class Program
    {
        /// <summary>Ultra lüks saatin 3D gösterisi: yalnız onlarda var, parçaları ve sesi yerinde, başta ve sonda saat dinlenme duruşunda.</summary>
        private static void TestWatchShows()
        {
            string root = OnboardingTests.Root();
            var titles = new HashSet<string>();
            foreach (var m in Catalog.Models)
            {
                bool ultra = m.Tier == WatchTier.UltraLuks;
                Check(WatchShow.Has(m) == ultra, m.Id + ": gösteri düğmesi yalnız ultra lükste olmalı");
                Check((WatchShow.For(m) != null) == ultra, m.Id + ": gösteri");
                if (!ultra)
                {
                    Check(WatchShape.Build(m, 0, 7, null, "X", null).Pivots.All(p => !p.Light), m.Id + ": ultra lüks olmayan saatte gösteri ışığı olmamalı");
                    continue;
                }
                Check(titles.Add(WatchShow.For(m).Title), m.Id + ": düğme yazısı başka saatte de var");
                CheckShow(m, root);
            }
            Check(WatchShow.For(null) == null && !WatchShow.Has(null), "Saat yoksa gösteri de yok");
            if (root != null) Check(File.Exists(Path.Combine(root, "Assets/Resources", WatchShowArt.GlowTexture + ".png")), "Işık dokusu yok");

            // Rulet: top her oyunda çarktaki kazanan sayının üstünde, en tepede durur; yeni oyun eskisinin kaldığı yerden başlar
            var casino = WatchShow.For(Catalog.Get(WatchShow.Roulette));
            var seen = new HashSet<int>();
            var rest = WatchShape.Build(Catalog.Get(WatchShow.Roulette), 0, 7, null, "X", null).Pivots.First(p => p.Name == "top").Position;
            Check(rest.Z < -0.5f, "Dururken top alttaki 0'da olmalı: " + rest);
            ShowMove wheel = default(ShowMove), ball = default(ShowMove);
            for (int i = 0; i < 60; i++)
            {
                casino.Begin(i * 31 + 5);
                var start = casino.At(0f);
                if (i > 0) Check(Turn(start.Moves["cark"].Yaw - wheel.Yaw) < 0.05f && (start.Moves["top"].Offset - ball.Offset).Length < 0.01f, "Rulet önceki oyunun durduğu yerden başlamalı");
                else Check(Turn(start.Moves["cark"].Yaw) < 0.01f, "Rulet ilk oyunda dinlenme yerinden başlamalı");
                var end = casino.At(casino.Length);
                wheel = end.Moves["cark"];
                ball = end.Moves["top"];
                var spot = rest + ball.Offset;
                Check(Math.Abs(spot.X) < 0.01f && spot.Z > 0.5f && Math.Abs(ball.Offset.Y) < 0.001f, "Top en tepede durmalı: " + spot);
                Check(end.Caption == WatchShow.NumberName(casino.Number), "Kazanan sayı yazmalı: " + end.Caption);
                // Çarktaki gözün resmi: 0 altta (180°), sıra saat yönünde
                int at = (int)Math.Round((((-wheel.Yaw - 180f) % 360f + 360f) % 360f) / (360f / 37f)) % 37;
                Check(Array.IndexOf(Wheel37, casino.Number) == at, "Tepedeki göz kazanan sayı olmalı: " + casino.Number + " / " + Wheel37[at]);
                seen.Add(casino.Number);
            }
            casino.Rest();
            casino.Begin(1);
            CheckRest("Rulet durdurulduktan sonra", casino.At(0f), new Dictionary<string, ShapePivot>(), 0.05f);
            Check(casino.At(casino.Length).Caption == WatchShow.NumberName(casino.Number), "Durdurulan ruletten sonraki oyun da sayıda biter");
            Check(seen.Count > 20, "Rulet hep aynı sayıları vermemeli: " + seen.Count);
            Check(WatchShow.NumberName(0) == "0 YEŞİL" && WatchShow.NumberName(32) == "32 KIRMIZI" && WatchShow.NumberName(26) == "26 SİYAH", "Rulet renkleri");

            // Opera iki parçayı sırayla çalar
            var opera = WatchShow.For(Catalog.Get(WatchShow.Opera));
            var sounds = new List<string>();
            for (int i = 0; i < 3; i++) { opera.Begin(i); sounds.Add(opera.Sound); }
            Check(sounds[0] != sounds[1] && sounds[0] == sounds[2], "Opera sıradaki parçaya geçmeli: " + string.Join(", ", sounds));
        }

        private static readonly int[] Wheel37 = { 0, 32, 15, 19, 4, 21, 2, 25, 17, 34, 6, 27, 13, 36, 11, 30, 8, 23, 10, 5, 24, 16, 33, 1, 20, 14, 31, 9, 22, 18, 29, 7, 28, 12, 35, 3, 26 };

        /// <summary>Açının tam turdan sapması (0..180).</summary>
        private static float Turn(float deg) => Math.Abs(deg - 360f * (float)Math.Round(deg / 360f));

        private static void CheckShow(WatchModel m, string root)
        {
            var shape = WatchShape.Build(m, 0, 7, null, "X", null);
            var pivots = shape.Pivots.ToDictionary(p => p.Name);
            foreach (var p in shape.Pivots) Check(string.IsNullOrEmpty(p.Parent) || pivots.ContainsKey(p.Parent), m.Id + ": " + p.Name + " milinin bağlı olduğu mil yok: " + p.Parent);
            if (root != null && shape.ShowTexture != null) Check(File.Exists(Path.Combine(root, "Assets/Resources", shape.ShowTexture + ".png")), m.Id + ": gösteri dokusu yok: " + shape.ShowTexture);

            var show = WatchShow.For(m);
            if (root != null) Check(File.Exists(Path.Combine(root, "Assets/Resources/Art/Icons", show.Icon + ".png")), m.Id + ": düğme simgesi yok: " + show.Icon);
            var lit = new HashSet<string>();
            for (int piece = 0; piece < show.Pieces; piece++)
            {
                show.Begin(3 + piece);
                string id = m.Id + "/" + piece;
                if (root != null)
                {
                    string ogg = Path.Combine(root, "Assets/Resources", show.Sound + ".ogg");
                    Check(File.Exists(ogg), id + ": ses yok: " + show.Sound);
                    float sec = File.Exists(ogg) ? OggSeconds(ogg) : 0f;
                    Check(Math.Abs(sec - show.Length) < 0.15f, id + ": ses " + sec + " sn, gösteri " + show.Length + " sn");
                }
                Check(show.Applause <= 0f || show.Applause < show.Length, id + ": alkış gösteri içinde başlamalı");

                // Bütün süre boyunca: bilinen miller, sınırlı değerler, sıçramasız yerler
                var last = new Dictionary<string, Vec3>();
                string bad = null;
                bool caption = false;
                int frames = (int)(show.Length * 60f);
                for (int f = 0; f <= frames && bad == null; f++)
                {
                    var pose = show.At(f / 60f);
                    caption |= pose.Caption != null;
                    if (!(pose.Light > 0.1f && pose.Light < 3f) || !(pose.HaloPower >= 0f && pose.HaloPower < 2.5f) || !(pose.Pulse > 0.9f && pose.Pulse < 1.15f)) bad = f + ": ışık/hâle/boy " + pose.Light + " " + pose.HaloPower + " " + pose.Pulse;
                    if (float.IsNaN(pose.HourTurn + pose.MinuteTurn + pose.ShakeX + pose.ShakeZ) || Math.Abs(pose.ShakeX) > 0.1f || Math.Abs(pose.ShakeZ) > 0.1f) bad = f + ": titreme";
                    foreach (var kv in pose.Moves)
                    {
                        var v = kv.Value;
                        if (!pivots.TryGetValue(kv.Key, out var pivot)) { bad = f + ": mil yok: " + kv.Key; break; }
                        if (float.IsNaN(v.Offset.Length + v.Yaw + v.Pitch + v.Roll + v.Scale.Length) || v.Offset.Length > 4f || v.Scale.Length > 12f) { bad = f + ": " + kv.Key + " duruşu"; break; }
                        if (pivot.Light)
                        {
                            lit.Add(kv.Key);
                            if (!(v.Glow > 0f && v.Glow <= 1f)) { bad = f + ": " + kv.Key + " parlaklığı " + v.Glow; break; }
                            continue;
                        }
                        if (last.TryGetValue(kv.Key, out var before) && (v.Offset - before).Length > 0.26f) { bad = f + ": " + kv.Key + " sıçradı " + (v.Offset - before).Length; break; }
                        last[kv.Key] = v.Offset;
                    }
                }
                Check(bad == null, id + ": kare " + bad);
                Check(caption, id + ": gösteride hiç yazı yok");
                CheckRest(id + " başı", show.At(0f), pivots, 0.05f);
                if (!show.Holds) CheckRest(id + " sonu", show.At(show.Length), pivots, 0.12f);

                // Yarıda durdurulunca da dinlenmeye döner
                var half = show.At(show.Length * 0.5f);
                half.Fade(0f);
                CheckRest(id + " durdurulunca", half, pivots, 0.001f);
            }
            var dark = shape.Pivots.Where(p => p.Light && !lit.Contains(p.Name)).Select(p => p.Name).ToList();
            Check(dark.Count == 0, m.Id + ": hiç yanmayan ışıklar: " + string.Join(", ", dark));
        }

        private static void CheckRest(string id, ShowPose pose, Dictionary<string, ShapePivot> pivots, float slack)
        {
            string bad = null;
            foreach (var kv in pose.Moves)
            {
                var v = kv.Value;
                if (pivots.TryGetValue(kv.Key, out var pivot) && pivot.Light) { if (v.Glow > slack) bad = kv.Key + " yanıyor " + v.Glow; continue; }
                if (v.Offset.Length > slack * 0.3f || Turn(v.Yaw) > 2f || Turn(v.Pitch) > 2f || Turn(v.Roll) > 2f || (v.Scale - new Vec3(1f, 1f, 1f)).Length > slack)
                    bad = kv.Key + " yerinde değil: " + v.Offset + " " + v.Yaw + " " + v.Pitch + " " + v.Roll;
            }
            if (Math.Abs(pose.Light - 1f) > slack || pose.HaloPower > slack || Math.Abs(pose.Pulse - 1f) > slack) bad = "ışık/hâle " + pose.Light + " " + pose.HaloPower;
            if (Turn(pose.HourTurn) > 1f || Turn(pose.MinuteTurn) > 1f || Math.Abs(pose.ShakeX) + Math.Abs(pose.ShakeZ) > 0.01f) bad = "ibre/titreme";
            Check(bad == null, id + ": " + bad);
        }

        /// <summary>OGG dosyasının süresi: son sayfanın örnek sayısı / örnekleme hızı.</summary>
        private static float OggSeconds(string file)
        {
            var b = File.ReadAllBytes(file);
            int head = Find(b, new byte[] { 1, (byte)'v', (byte)'o', (byte)'r', (byte)'b', (byte)'i', (byte)'s' }, 0, 1);
            int page = Find(b, new byte[] { (byte)'O', (byte)'g', (byte)'g', (byte)'S' }, b.Length - 4, -1);
            return head < 0 || page < 0 ? 0f : BitConverter.ToInt64(b, page + 6) / (float)BitConverter.ToInt32(b, head + 12);
        }

        private static int Find(byte[] b, byte[] what, int from, int step)
        {
            for (int i = from; i >= 0 && i + what.Length <= b.Length; i += step)
            {
                int k = 0;
                while (k < what.Length && b[i + k] == what[k]) k++;
                if (k == what.Length) return i;
            }
            return -1;
        }
    }
}
