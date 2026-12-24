using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Saat temizliği: FIRÇA ile tozu al, yağlı parmak izine SPREY sık, BEZ ile köpüğü sil ve kalan damlaları kurula.
    /// Bezi toza sürtersen cam çizilir (hata). Tepside sıradaki alet yeşil yanar, kalan iş sayısı üstünde yazar.
    /// </summary>
    public sealed class MiniClean : MiniPlay
    {
        public const int Brush = 0, Spray = 1, Cloth = 2;
        private static readonly float[] ToolX = { -324f, 0f, 324f };
        private static readonly string[] ToolName = { "FIRÇA", "SPREY", "BEZ" };

        public sealed class Speck
        {
            public int Cluster;
            public float X, Y, Vx, Vy, Rot, Size, Hp, Gone;
            public string Lint;   // tüy; boşsa toz tanesi
            public uint Color;
        }

        public sealed class Cluster
        {
            public float X, Y;
            public bool Done;
        }

        internal struct Cell
        {
            public float X, Y;
            public bool On;
        }

        public sealed class Print
        {
            internal const int Nx = 13, Ny = 14;
            internal const float W = 260f, H = 280f; // silinen alanın boyu
            public float X, Y, Rot;
            public bool Wet, Done;
            internal string Art;
            internal float Grow, Fade = 1f;
            internal readonly float[] Mask = new float[(Nx + 1) * (Ny + 1)];
            internal readonly List<Cell> Cells = new List<Cell>();
            internal int Left;
            internal readonly float[] Suds = new float[7 * 4]; // x, y, açı, boy

            internal float At(float x, float y)
            {
                float u = Math.Max(0f, Math.Min(Nx - 0.001f, (x / W + 0.5f) * Nx)), v = Math.Max(0f, Math.Min(Ny - 0.001f, (y / H + 0.5f) * Ny));
                int i = (int)u, j = (int)v, row = Nx + 1;
                float fu = u - i, fv = v - j;
                float a = Mask[j * row + i] + (Mask[j * row + i + 1] - Mask[j * row + i]) * fu;
                float b = Mask[(j + 1) * row + i] + (Mask[(j + 1) * row + i + 1] - Mask[(j + 1) * row + i]) * fu;
                return a + (b - a) * fv;
            }
        }

        public sealed class Droplet
        {
            public float X, Y, Size, Pop;
            public bool Gone;
        }

        private struct Mark
        {
            public float X, Y, Rot;
        }

        public readonly List<Speck> Specks = new List<Speck>();
        public readonly List<Cluster> Clusters = new List<Cluster>();
        public readonly List<Print> Prints = new List<Print>();
        public readonly List<Droplet> Drops = new List<Droplet>();
        public int Tool { get; private set; }
        public int Errors { get; private set; }
        public float K { get; private set; } = 1.15f;  // saat birimi -> ekran
        public float CenterY { get; private set; }
        public float TrayY { get; private set; }
        public override bool Clean => Errors == 0;

        private readonly MiniWatch _watch;
        private readonly bool _oldStrap;
        private readonly List<Mark> _marks = new List<Mark>();
        private readonly MiniNoise _noise;
        private float _u = 1.5f, _vx, _cool, _hold, _idle, _sprayD, _kick, _gleam = -1f, _shine, _squeak;
        private bool _press;
        private MiniVec _finger;
        private float _px, _py, _ps, _pr; // eldeki aletin yeri, büyüklüğü (0 tepside, 1 elde), açısı

        public MiniClean(MiniWatch watch, bool oldStrap, int seed) : base(seed)
        {
            _watch = watch;
            _oldStrap = oldStrap;
            _noise = new MiniNoise(7, Rng);
            Limit = 40f;
            Fast = 15f;
            Slow = 36f;
            Hint = "Tozu fırçala, yağlı ize sprey sık, bezle silip kurula.";
            Status = "Tozların üstünde fırçayı gezdir.";
            Dirty();
        }

        // Kirler saatin 1,3 katı ölçekte yerleşir
        private float Reach(float x, float y) => _watch.Reach(x, y) * 1.3f;

        private void Dirty()
        {
            var spots = new List<MiniVec>
            {
                new MiniVec(-150f, -205f), new MiniVec(150f, -205f), new MiniVec(-150f, 205f), new MiniVec(150f, 205f),
                new MiniVec(226f, 10f), new MiniVec(-196f, -30f),
            };
            Shuffle(spots);
            for (int c = 0; c < 3; c++)
            {
                float x = spots[c].X, y = spots[c].Y;
                Clusters.Add(new Cluster { X = x, Y = y });
                for (int i = 0; i < 2; i++)
                    Specks.Add(new Speck
                    {
                        Cluster = c, X = x + Rand(-26f, 26f), Y = y + Rand(-22f, 22f), Lint = "Mini/lint" + (1 + (c + i) % 3),
                        Size = Rand(0.62f, 0.8f), Rot = Rand(0f, 6f), Hp = 1f,
                    });
                for (int i = 0; i < 12; i++)
                {
                    float a = Rand(0f, Tau), r = MathF.Sqrt((float)Rng.NextDouble()) * 62f;
                    Specks.Add(new Speck
                    {
                        Cluster = c, X = x + MathF.Cos(a) * r, Y = y + MathF.Sin(a) * r, Size = Rand(3.5f, 7.5f),
                        Color = C(Pick(0xB8AC9C, 0x8F8272, 0xD8CDBC, 0x6F6253)),
                    });
                }
            }

            // Parmak izleri: camın üstünde, birbirinden ve tozdan uzakta. Küçük kasada aralık daralır.
            float gap = 142f, away = 118f;
            int tries = 0;
            while (Prints.Count < 3)
            {
                float a = Rand(0f, Tau), dx = MathF.Cos(a), dy = MathF.Sin(a), far = MathF.Min(128f, Reach(dx, dy) * 0.68f);
                float d = Rand(MathF.Min(20f, far), far), x = dx * d, y = dy * d;
                bool bad = Prints.Exists(p => MiniVec.Dist(p.X, p.Y, x, y) < gap);
                for (int c = 0; c < 3 && !bad; c++) bad = MiniVec.Dist(spots[c].X, spots[c].Y, x, y) < away;
                if (bad)
                {
                    if (++tries % 60 == 0)
                    {
                        gap *= 0.93f;
                        away *= 0.95f;
                    }
                    if (tries % 400 == 0) Prints.Clear();
                    continue;
                }
                var print = new Print { X = x, Y = y, Rot = Rand(-0.5f, 0.5f), Art = "Mini/print" + (Prints.Count + 1) };
                for (int i = 0; i < print.Mask.Length; i++) print.Mask[i] = 1f;
                for (int gy = 0; gy < 9; gy++)
                for (int gx = 0; gx < 8; gx++)
                {
                    float cx = (gx + 0.5f) / 8f * 150f - 75f, cy = (gy + 0.5f) / 9f * 184f - 92f;
                    if (cx * cx / 4900f + cy * cy / 7396f < 1f) print.Cells.Add(new Cell { X = cx, Y = cy, On = true });
                }
                print.Left = print.Cells.Count;
                for (int i = 0; i < 7; i++)
                {
                    float b = i / 7f * Tau, r = i == 6 ? 0f : 46f;
                    print.Suds[i * 4] = MathF.Cos(b) * r;
                    print.Suds[i * 4 + 1] = MathF.Sin(b) * r * 1.2f;
                    print.Suds[i * 4 + 2] = Rand(0f, 6f);
                    print.Suds[i * 4 + 3] = Rand(92f, 118f);
                }
                Prints.Add(print);
            }
        }

        // ------------------------------------------------------------------
        //  Durum

        /// <summary>Şu an gereken alet.</summary>
        public int Need => Specks.Exists(s => s.Gone <= 0f) ? Brush : Prints.Exists(p => !p.Done && !p.Wet) ? Spray : Cloth;

        private int Left(int tool)
        {
            int n = 0;
            if (tool == Brush) foreach (var c in Clusters) n += c.Done ? 0 : 1;
            else if (tool == Spray) foreach (var p in Prints) n += p.Done || p.Wet ? 0 : 1;
            else
            {
                foreach (var p in Prints) n += p.Done ? 0 : 1;
                foreach (var d in Drops) n += d.Gone ? 0 : 1;
            }
            return n;
        }

        private bool AllClean => !Specks.Exists(s => s.Gone <= 0f) && Prints.TrueForAll(p => p.Done) && Drops.TrueForAll(d => d.Gone);

        private void Say(string text)
        {
            Status = text;
            _hold = 1.5f;
        }

        /// <summary>Saat birimindeki yerin ekrandaki karşılığı.</summary>
        public MiniVec ToScreen(float x, float y) => new MiniVec(x * K, CenterY + y * K);

        public MiniVec ToolPos(int tool) => new MiniVec(ToolX[tool], TrayY);

        // ------------------------------------------------------------------
        //  Dokunma

        protected override void Layout()
        {
            TrayY = Height / 2f - 146f;
            _u = Clamp((Height - 330f) / 680f, 1.2f, 1.75f);
            K = _u / 1.3f;
            CenterY = -146f;
            if (_press) return;
            _px = ToolX[Tool];
            _py = TrayY - 16f;
        }

        protected override void Down(MiniVec p)
        {
            _idle = 0f;
            if (_gleam >= 0f) return;
            if (p.Y > TrayY - 130f)
                for (int t = 0; t < 3; t++)
                {
                    if (MathF.Abs(p.X - ToolX[t]) >= 158f) continue;
                    if (t != Tool)
                    {
                        Tool = t;
                        _px = ToolX[t];
                        _py = TrayY - 16f;
                        _hold = 0f;
                        Play(MiniSfx.Pop, 1f + t * 0.12f, 0.5f);
                    }
                    return;
                }
            _press = true;
            _finger = p;
            _sprayD = 0f;
            if (Tool == Spray) SprayAt(p.X / K, (p.Y - CenterY) / K);
        }

        protected override void Move(MiniVec p, MiniVec d)
        {
            if (!_press) return;
            _idle = 0f;
            float len = MathF.Sqrt(d.X * d.X + d.Y * d.Y);
            int n = Math.Max(1, (int)MathF.Ceiling(len / 26f));
            float ax = p.X - d.X, ay = p.Y - d.Y;
            _finger = p;
            _vx = Lerp(_vx, d.X, 0.3f);
            for (int i = 1; i <= n && Tool != Spray; i++)
            {
                float x = Lerp(ax, p.X, (float)i / n) / K, y = (Lerp(ay, p.Y, (float)i / n) - CenterY) / K;
                if (Tool == Brush) BrushAt(x, y, d.X / n / K, d.Y / n / K);
                else WipeAt(x, y, d.X / n / K, d.Y / n / K);
            }
            if (Tool != Spray) return;
            _sprayD += len;
            if (_sprayD <= 90f) return;
            _sprayD = 0f;
            SprayAt(p.X / K, (p.Y - CenterY) / K);
        }

        protected override void Up(MiniVec p) => _press = false;

        private void Fly(Speck s, float vx, float vy)
        {
            s.Gone = 0.001f;
            s.Vx = vx;
            s.Vy = vy;
        }

        private void BrushAt(float x, float y, float dx, float dy)
        {
            float st = MathF.Sqrt(dx * dx + dy * dy);
            if (st < 0.8f) return;
            bool any = false;
            foreach (var s in Specks)
            {
                if (s.Gone > 0f || MiniVec.Dist(x, y, s.X, s.Y) > (s.Lint != null ? 70f : 62f)) continue;
                any = true;
                if (s.Lint != null)
                {
                    // Tüy bir iki fırçada kopar
                    s.Hp -= st / 95f;
                    s.Rot += dx * 0.012f;
                    s.X += dx * 0.1f;
                    s.Y += dy * 0.1f;
                    if (s.Hp > 0f) continue;
                }
                float v = Rand(420f, 760f);
                Fly(s, dx / st * v + Rand(-160f, 160f), dy / st * v + Rand(-160f, 160f));
                Settle(s);
            }
            if (any)
            {
                if (!Chance(0.35f)) return;
                Play(MiniSfx.Brush, Rand(0.9f, 1.25f), 0.35f);
                var q = Part(x * K, CenterY + y * K, Rand(-60f, 60f), Rand(-120f, -30f), C(0xC4B8A6, 0.5f), Rand(12f, 24f), 0.6f, -40f);
                q.Grow = 1.6f;
            }
            else if (Need != Brush && Prints.Exists(p => !p.Done && MiniVec.Dist(p.X, p.Y, x, y) < 90f)) Say("Fırça yağı almaz: SPREY'i seç.");
        }

        /// <summary>Kümede bir iki tane toz kaldıysa onlar da uçar; küme bitince parlar.</summary>
        private void Settle(Speck s)
        {
            var c = Clusters[s.Cluster];
            int rest = 0;
            bool lint = false;
            foreach (var w in Specks)
            {
                if (w.Cluster != s.Cluster || w.Gone > 0f) continue;
                rest++;
                lint |= w.Lint != null;
            }
            if (rest > 0 && rest <= 3 && !lint)
            {
                foreach (var w in Specks)
                    if (w.Cluster == s.Cluster && w.Gone <= 0f) Fly(w, s.Vx * 0.8f, s.Vy * 0.8f);
                rest = 0;
            }
            if (c.Done || rest > 0) return;
            c.Done = true;
            Play(MiniSfx.Pop, 1.2f);
            Twinkle(c.X * K, CenterY + c.Y * K, 8, 60f);
        }

        private void SprayAt(float x, float y)
        {
            _kick = 1f;
            Play(MiniSfx.Spray, 1f, 0.6f);
            float sx = x * K, sy = CenterY + y * K;
            for (int i = 0; i < 16; i++)
                Part(sx + 66f, sy - 22f, Rand(-560f, -160f), Rand(-170f, 210f), C(0xE2F4FF, 0.75f), Rand(5f, 13f), Rand(0.2f, 0.4f)).Grow = 2f;
            bool hit = false;
            foreach (var p in Prints)
            {
                if (p.Done || MiniVec.Dist(p.X, p.Y, x, y) > 118f) continue;
                hit = true;
                if (p.Wet) continue;
                p.Wet = true;
                p.Grow = 0f;
                Play(MiniSfx.Pop, 0.8f, 0.5f);
            }
            if (!hit) Say(Prints.TrueForAll(p => p.Done || p.Wet) ? "Yağlı iz kalmadı, BEZ'i seç." : "Boşa gitti: spreyi yağlı ize sık.");
        }

        private void WipeAt(float x, float y, float dx, float dy)
        {
            float st = MathF.Sqrt(dx * dx + dy * dy);
            if (st < 0.5f) return;
            if (_cool <= 0f && Specks.Exists(s => s.Gone <= 0f && MiniVec.Dist(x, y, s.X, s.Y) < 42f))
            {
                Errors++;
                _cool = 1.2f;
                _marks.Add(new Mark { X = x, Y = y, Rot = MathF.Atan2(dy, dx) });
                Wrong(null, 14f);
                Say("Toz camı çizdi! Önce FIRÇA ile tozu al.");
            }
            bool rub = false;
            foreach (var p in Prints)
            {
                float far = MiniVec.Dist(p.X, p.Y, x, y);
                if (p.Done || far > 128f) continue;
                if (!p.Wet)
                {
                    if (far >= 80f) continue;
                    Say("Kuru bez yağı yayıyor: önce SPREY sık.");
                    rub = true;
                    continue;
                }
                rub = true;
                WipePrint(p, x, y);
                if (p.Done) Droplets(p);
            }
            foreach (var w in Drops)
            {
                if (w.Gone || w.Pop <= 0.3f || MiniVec.Dist(w.X, w.Y, x, y) >= 58f) continue;
                w.Gone = true;
                Play(MiniSfx.Pop, 1.7f, 0.5f);
                Burst(w.X * K, CenterY + w.Y * K, 7, 240f, 7f, 0xBFE9FF, White);
            }
            _squeak -= st;
            if (!rub || _squeak >= 0f) return;
            _squeak = 130f;
            Play(MiniSfx.Squeak, Rand(0.85f, 1.2f), 0.3f);
        }

        private void WipePrint(Print p, float x, float y)
        {
            float dx = x - p.X, dy = y - p.Y, c = MathF.Cos(-p.Rot), s = MathF.Sin(-p.Rot);
            float lx = dx * c - dy * s, ly = dx * s + dy * c;
            const float r = 58f;
            for (int j = 0; j <= Print.Ny; j++)
            for (int i = 0; i <= Print.Nx; i++)
            {
                float d = MiniVec.Dist((float)i / Print.Nx * Print.W - Print.W / 2f, (float)j / Print.Ny * Print.H - Print.H / 2f, lx, ly);
                if (d < r) p.Mask[j * (Print.Nx + 1) + i] *= 1f - 0.75f * Clamp01((r - d) / (r * 0.45f));
            }
            for (int i = 0; i < p.Cells.Count; i++)
            {
                var w = p.Cells[i];
                if (!w.On || MiniVec.Dist(w.X, w.Y, lx, ly) >= 44f) continue;
                w.On = false;
                p.Cells[i] = w;
                p.Left--;
            }
            if (Chance(0.3f))
                Part(x * K + Rand(-40f, 40f), CenterY + y * K + Rand(-30f, 30f), Rand(-90f, 90f), Rand(-160f, -40f), C(White, 0.85f),
                    Rand(6f, 14f), Rand(0.4f, 0.8f), 120f).Grow = 0.7f;
            if (p.Left <= p.Cells.Count * 0.1f) p.Done = true;
        }

        /// <summary>Silinen köpükten geriye üç damla kalır.</summary>
        private void Droplets(Print p)
        {
            int done = 0;
            foreach (var w in Prints) done += w.Done ? 1 : 0;
            Play(MiniSfx.Ding, 0.9f + done * 0.12f, 0.6f);
            Twinkle(p.X * K, CenterY + p.Y * K, 10, 70f);
            for (int i = 0; i < 3; i++)
            {
                float a = Rand(0f, Tau), x = p.X, y = p.Y;
                for (int t = 0; t < 80; t++)
                {
                    float r = Rand(40f, 92f), gap = t < 50 ? 52f : 30f;
                    a += 1.3f;
                    x = p.X + MathF.Cos(a) * r;
                    y = p.Y + MathF.Sin(a) * r;
                    if (MiniVec.Dist(0f, 0f, x, y) < Reach(x, y) && !Drops.Exists(z => MiniVec.Dist(z.X, z.Y, x, y) < gap)) break;
                }
                Drops.Add(new Droplet { X = x, Y = y, Size = Rand(46f, 62f), Pop = -i * 0.12f });
            }
        }

        // ------------------------------------------------------------------

        protected override void Tick(float dt)
        {
            _cool -= dt;
            if (!_press) _idle += dt;
            _kick = MathF.Max(0f, _kick - dt * 6f);
            _vx *= MathF.Exp(-8f * dt);
            foreach (var s in Specks)
            {
                if (s.Gone <= 0f || s.Gone >= 1f) continue;
                s.Gone = MathF.Min(1f, s.Gone + dt * 2f);
                float k = MathF.Exp(-2.6f * dt);
                s.Vx *= k;
                s.Vy = s.Vy * k + 300f * dt;
                s.X += s.Vx * dt;
                s.Y += s.Vy * dt;
                s.Rot += dt * 5f;
            }
            foreach (var p in Prints)
            {
                if (p.Wet) p.Grow = MathF.Min(1f, p.Grow + dt * 5f);
                if (p.Done) p.Fade = MathF.Max(0f, p.Fade - dt * 5f);
            }
            foreach (var d in Drops) d.Pop = MathF.Min(1f, d.Pop + dt * 5f);

            // 3 toz kümesi, 3 sprey, 3 silme, 9 damla
            int done = 6 - Left(Brush) - Left(Spray);
            foreach (var p in Prints) done += p.Done ? 1 : 0;
            foreach (var d in Drops) done += d.Gone ? 1 : 0;
            Progress = done / 18f;
            _shine = Lerp(_shine, Progress, Rate(5f, dt));

            float tx = ToolX[Tool], ty = TrayY - 16f, ts = 0f, tr = 0f;
            if (_press)
            {
                ts = 1f;
                tx = _finger.X;
                ty = _finger.Y;
                if (Tool == Brush) tr = 0.5f + Clamp(_vx * 0.014f, -0.35f, 0.35f);
                else if (Tool == Cloth) tr = Clamp(_vx * 0.012f, -0.3f, 0.3f);
                else
                {
                    tx += 66f + _kick * 14f;
                    ty -= 22f;
                    tr = 0.12f + _kick * 0.16f;
                }
            }
            float e = Rate(_press ? 34f : 16f, dt);
            _px = Lerp(_px, tx, e);
            _py = Lerp(_py, ty, e);
            _ps = Lerp(_ps, ts, e);
            _pr = Lerp(_pr, tr, Rate(18f, dt));

            if (_hold > 0f) _hold -= dt;
            else if (_gleam < 0f)
            {
                int n = Need;
                if (n != Tool) Status = n == Brush ? "Önce FIRÇA'yı seç, tozları al." : n == Spray ? "Toz bitti! Şimdi SPREY'i seç." : "Köpürdü! Şimdi BEZ'i seç.";
                else
                    Status = n == Brush ? "Tozların üstünde fırçayı gezdir." : n == Spray ? "Yağlı izlere dokun, köpürt."
                        : Prints.Exists(p => !p.Done) ? "Bezle köpüğü sil." : "Kalan damlaları kurula.";
            }
            if (_gleam < 0f && AllClean)
            {
                _gleam = 0f;
                _press = false;
                Play(MiniSfx.Fanfare, 1f, 0.6f);
                Status = "Pırıl pırıl!";
                Burst(0f, CenterY, 26, 620f, 11f, GoldLight, White);
                Twinkle(0f, CenterY, 22, 260f);
            }
            if (_gleam < 0f) return;
            _gleam += dt;
            if (_gleam > 1.15f)
                Finish(MathF.Max(0.25f, TimeScore(Fast, Slow) - Errors * 0.1f),
                    Errors > 0 ? "Bezden önce tozu fırçalarsan cam çizilmez." : "Saat vitrinden yeni çıkmış gibi.");
        }

        // ------------------------------------------------------------------
        //  Çizim

        private void Pad()
        {
            // Kapitone ped: üst ve alt kenarı aynı kalır, ortadaki baklavalar tam sayıda sığdırılır
            const float s0 = 1004f / 1000f, edge = 130f;
            float mh = Height - 292f, want = mh / s0 - edge;
            float cut = Clamp(MathF.Round((want - 28f) / 122f), 3f, 11f) * 122f + 28f;
            D.Part("Mini/clean_mat", 0f, 0f, 1f, cut / 1500f, -502f, -Height / 2f, 1004f, want * s0 + 1f);
            D.Part("Mini/clean_mat", 0f, 1f - edge / 1500f, 1f, 1f, -502f, -Height / 2f + want * s0, 1004f, edge * s0);
            // Ortası aydınlık, kenarları loş
            const int nx = 12, ny = 14;
            var c = D.Colors((nx + 1) * (ny + 1));
            for (int j = 0; j <= ny; j++)
            for (int i = 0; i <= nx; i++)
            {
                float x = (float)i / nx * 1004f - 502f, y = -Height / 2f + (float)j / ny * mh;
                float k = Clamp01((MiniVec.Dist(x, y, 0f, CenterY - 30f) - 200f) / 700f);
                c[j * (nx + 1) + i] = k < 0.3f ? C(0xFFD6BE, 0.16f * (1f - k / 0.3f)) : C(0x160308, (k - 0.3f) / 0.7f * 0.74f);
            }
            D.Grid(null, -502f, -Height / 2f, 1004f, mh, nx, ny, c);
        }

        private static readonly float[] VeilRings = { 0f, 0.2f, 0.4f, 0.6f, 0.8f, 0.96f, 1.01f };

        /// <summary>Donukluk: kasanın üstündeki kir perdesi, temizledikçe kalkar.</summary>
        private void Veil()
        {
            float a = 0.72f * (1f - _shine);
            if (a < 0.01f) return;
            int n = _watch.Outline.Length;
            var c = D.Colors(n * VeilRings.Length);
            for (int k = 0; k < VeilRings.Length; k++)
            for (int i = 0; i < n; i++)
            {
                float t = i * Tau / n, r = VeilRings[k] * 0.5f;
                float b = _noise.At(0.5f + MathF.Cos(t) * r, 0.5f + MathF.Sin(t) * r) * 0.5f, o = 1f - 0.45f * (1f - b), m = b / o;
                int rgb = ((int)Lerp(96f, 190f, m) << 16) | ((int)Lerp(78f, 170f, m) << 8) | (int)Lerp(52f, 136f, m);
                c[k * n + i] = C(rgb, k == VeilRings.Length - 1 ? 0f : o * a);
            }
            D.Radial(0f, CenterY, _u, _watch.Outline, VeilRings, c);
        }

        private void DrawPrint(Print p)
        {
            if (p.Fade <= 0f) return;
            D.Save();
            D.Translate(p.X, p.Y);
            D.Rotate(p.Rot);
            const int nx = 8, ny = 10;
            var c = D.Colors((nx + 1) * (ny + 1));
            for (int j = 0; j <= ny; j++)
            for (int i = 0; i <= nx; i++)
                c[j * (nx + 1) + i] = C(White, p.Fade * p.At(((float)i / nx - 0.5f) * 150f, ((float)j / ny - 0.5f) * 184f));
            D.Grid(p.Art, -75f, -92f, 150f, 184f, nx, ny, c);
            if (p.Wet)
            {
                float grow = 0.6f + 0.4f * Ease(p.Grow);
                D.Scale(grow, grow);
                const int m = 5;
                for (int q = 0; q < 2; q++)
                for (int b = q; b < 7; b += 2)
                {
                    float bx = p.Suds[b * 4], by = p.Suds[b * 4 + 1], rot = p.Suds[b * 4 + 2], s = p.Suds[b * 4 + 3], co = MathF.Cos(rot), si = MathF.Sin(rot);
                    for (int j = 0; j <= m; j++)
                    for (int i = 0; i <= m; i++)
                    {
                        float x = ((float)i / m - 0.5f) * s, y = ((float)j / m - 0.5f) * s;
                        c[j * (m + 1) + i] = C(White, p.Fade * p.At(bx + x * co - y * si, by + x * si + y * co));
                    }
                    D.Save();
                    D.Translate(bx, by);
                    D.Rotate(rot);
                    D.Grid(q == 0 ? "Mini/suds1" : "Mini/suds2", -s / 2f, -s / 2f, s, s, m, m, c);
                    D.Restore();
                }
            }
            D.Restore();
        }

        protected override void Draw()
        {
            Pad();
            _watch.Strap(D, 0f, CenterY, _u, true, _oldStrap);
            _watch.Strap(D, 0f, CenterY, _u, false, _oldStrap);
            D.Img("UI/shadow", 14f, CenterY + 26f, 388f * _u, 388f * _u, 0f, 0.75f);
            _watch.Head(D, 0f, CenterY, _u);
            Veil();

            D.Save();
            D.Translate(0f, CenterY);
            D.Scale(K, K);
            foreach (var m in _marks) D.Img("Mini/scratch_fine", m.X, m.Y, 74f, 30f, m.Rot);
            foreach (var p in Prints) DrawPrint(p);
            foreach (var d in Drops)
            {
                if (d.Gone || d.Pop <= 0f) continue;
                float s = d.Size * (d.Pop < 1f ? 1.25f * MathF.Sin(d.Pop * MathF.PI / 2f) : 1f + 0.03f * MathF.Sin(Clock * 5f + d.X));
                D.Img("Mini/drop", d.X, d.Y, s, s);
            }
            foreach (var s in Specks)
                if (s.Lint != null && s.Gone < 1f) D.Img(s.Lint, s.X, s.Y, 200f * s.Size, 170f * s.Size, s.Rot, 1f - s.Gone);
            foreach (var s in Specks)
            {
                if (s.Lint != null || s.Gone >= 1f) continue;
                float a = 1f - s.Gone;
                D.Disc(s.X + 1.5f, s.Y + 2.5f, s.Size, C(Black, 0.4f * a));
                D.Disc(s.X, s.Y, s.Size, MiniDraw.Fade(s.Color, a));
            }
            D.Restore();
            if (_gleam > 0f) Gleam(0f, CenterY, _watch.Outline, _u, _gleam / 0.8f);

            Tray();
            if (_ps < 0.35f && (_gleam < 0f || _ps > 0.05f)) DrawTool(Tool, _px, _py - 6f, _ps, _pr);
        }

        private void Tray()
        {
            D.Img("Mini/tray3", 0f, TrayY, 1000f, 280f);
            int need = Need;
            bool prints = Prints.Exists(p => !p.Done);
            for (int i = 0; i < 3; i++)
            {
                float x = ToolX[i], pulse = 0.5f + 0.5f * MathF.Sin(Clock * 8f);
                bool on = i == Tool, call = i == need && !on && _gleam < 0f;
                if (on || call)
                {
                    int rgb = on ? GoldLight : GreenLight;
                    D.Box(x - 148f, TrayY - 110f, 296f, 208f, 20f, C(rgb, on ? 0.2f : 0.12f + 0.2f * pulse));
                    D.BoxLine(x - 148f, TrayY - 110f, 296f, 208f, 20f, on ? 7f : 8f, C(rgb, on ? 1f : 0.5f + 0.5f * pulse));
                }
                if (!on)
                {
                    float s = call ? 1f + 0.06f * pulse : 1f;
                    D.Save();
                    D.Translate(x, TrayY - 22f);
                    D.Scale(s, s);
                    DrawTool(i, 0f, 0f, 0f, 0f);
                    D.Restore();
                }
                D.Text(ToolName[i], x, TrayY + 76f, 30, C(on ? GoldLight : Soft));
                int left = Left(i);
                bool later = i == Cloth && (left > 0 ? need < Cloth : prints);
                D.Disc(x + 122f, TrayY - 84f, 27f, C(Black, 0.45f));
                D.Disc(x + 122f, TrayY - 87f, 26f, C(0xFFF6E0));
                D.Disc(x + 122f, TrayY - 87f, 22f, C(later ? 0x7A6A58 : left > 0 ? 0xD8483E : Green));
                if (left > 0) D.Text(left.ToString(), x + 122f, TrayY - 86f, 30, C(White), 0, false);
                else Check(x + 122f, TrayY - 87f, 0.9f, 6f);
            }
        }

        private struct ToolArt
        {
            public string Art;
            public float W, H, Ax, Ay, Big, Small, Tx, Ty, Rot; // elde tutma noktası ve boyu, tepside duruşu

            public ToolArt(string art, float w, float h, float ax, float ay, float big, float small, float tx, float ty, float rot)
            {
                Art = art;
                W = w;
                H = h;
                Ax = ax;
                Ay = ay;
                Big = big;
                Small = small;
                Tx = tx;
                Ty = ty;
                Rot = rot;
            }
        }

        private static readonly ToolArt[] ToolArts =
        {
            new ToolArt("Mini/t_brush", 240f, 410f, 0.5f, 0.96f, 0.92f, 0.42f, 0.5f, 0.52f, 0.62f),
            new ToolArt("Mini/t_spray", 260f, 400f, 14f / 260f, 66f / 400f, 0.86f, 0.43f, 0.5f, 0.5f, 0f),
            new ToolArt("Mini/t_cloth", 340f, 280f, 0.5f, 0.5f, 0.86f, 0.5f, 0.5f, 0.5f, 0f),
        };

        /// <summary>s: 0 tepside küçük, 1 elde büyük.</summary>
        private void DrawTool(int i, float x, float y, float s, float r)
        {
            var t = ToolArts[i];
            float q = Lerp(t.Small, t.Big, s), ax = Lerp(t.Tx, t.Ax, s), ay = Lerp(t.Ty, t.Ay, s), rot = Lerp(t.Rot, r, s);
            if (s > 0.3f) D.Shadow(t.Art, x, y, t.W * q, t.H * q, 12f, 20f, 0.45f, rot, ax, ay);
            D.Img(t.Art, x, y, t.W * q, t.H * q, rot, 1f, ax, ay);
        }

        protected override void Over()
        {
            if (_ps >= 0.35f) DrawTool(Tool, _px, _py, _ps, _pr);
            if (_gleam >= 0f || _press || (Used && _idle < 1.1f)) return;
            // Oyuncu durunca el sıradaki hamleyi gösterir
            int n = Need;
            bool blink = Clock % 0.9f < 0.45f;
            if (n != Tool)
            {
                Hand(ToolX[n], TrayY + 10f, blink);
                return;
            }
            float t = MathF.Sin(Clock * 6f) * 70f;
            if (n == Brush)
            {
                var c = Clusters.Find(q => !q.Done);
                if (c != null) Hand(c.X * K + t, CenterY + c.Y * K - t * 0.2f, true);
            }
            else if (n == Spray)
            {
                var p = Prints.Find(q => !q.Done && !q.Wet);
                if (p != null) Hand(p.X * K, CenterY + p.Y * K, blink);
            }
            else
            {
                var p = Prints.Find(q => !q.Done);
                var d = Drops.Find(q => !q.Gone);
                if (p != null) Hand(p.X * K + t, CenterY + p.Y * K, true);
                else if (d != null) Hand(d.X * K + t, CenterY + d.Y * K, true);
            }
        }
    }
}
