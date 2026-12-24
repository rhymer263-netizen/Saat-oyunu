using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Dükkân temizliği, iki bölüm: önce vitrin camındaki köpüğü çekçekle yukarıdan aşağı al, sonra elektrikli süpürgeyle
    /// yerdeki tozu ve çöpü çek. Yerde kedi uyur; dibine kadar girersen uyanır ve patisini basa basa başka yere gider.
    /// Kir arttıkça yerdeki çöp çoğalır, toz koyulaşır.
    /// </summary>
    public sealed class MiniShop : MiniPlay
    {
        // Köpük ızgarası (cam 860 x 1060 birim)
        private const int FoamX = 48, FoamY = 59;
        private const float GlassW = 860f, GlassH = 1060f;
        private const int DustX = 40;
        private const float FloorW = 1000f;
        private const int RopeCount = 12;

        public sealed class Trash
        {
            public float X, Y;
            internal string Art;
            internal float W, H, Rot, Size = 1f, Vx, Vy;
        }

        private struct Paw
        {
            public float X, Y, Rot, T;
        }

        private struct Knot
        {
            public float X, Y, Px, Py;
        }

        private static readonly string[] TrashArt = { "trash_paper", "trash_receipt", "trash_leaf", "trash_wrapper", "trash_crumbs", "dust" };
        private static readonly float[] TrashRatio = { 100f / 110f, 124f / 104f, 96f / 124f, 84f / 128f, 80f / 124f, 120f / 170f };

        /// <summary>0 cam, 1 geçiş, 2 yer, 3 bitti.</summary>
        public int Stage { get; private set; }
        /// <summary>Kirin ne kadarı gitti (0-1): ShopGame.Clean'e verilir. Yarım bırakılınca da işe yarar.</summary>
        public double Cleaned => Done && Stage == 3 ? 0.94 + 0.06 * Score : Math.Min(0.9, Progress * 0.9);
        public readonly List<Trash> Items = new List<Trash>();

        private readonly List<MiniWatch> _watches;
        private readonly float _dirt; // 0-1
        private bool _press;
        private MiniVec _finger;
        private float _end, _gleam = -1f;

        // Cam
        private readonly float[] _foam = new float[(FoamX + 1) * (FoamY + 1)];
        private float _foamLeft, _fade = 1f, _load, _s = 1f, _sqX, _sqY = 260f, _sqA;

        // Yer
        private int _dustY;
        private float[] _dust, _dustBase;
        private float _dustLeft, _dustTotal, _trans, _dustFade = 1f;
        private int _itemTotal, _eaten;
        private float _headX, _headY, _headA, _bodyA, _suck;
        private readonly Knot[] _rope = new Knot[RopeCount];
        private readonly List<Paw> _paws = new List<Paw>();
        private readonly List<MiniVec> _hose = new List<MiniVec>();

        // Kedi
        private enum CatState { Sleep, Walk, Gone }
        private CatState _cat;
        private float _catX, _catY, _catA, _catToX, _catToY, _catStep;
        private int _catMoves;
        private bool _catLeg;

        /// <summary>watches: camın arkasında duracak saatler (en fazla 6); dirt: dükkânın kiri (0-100).</summary>
        public MiniShop(IEnumerable<MiniWatch> watches, int dirt, int seed) : base(seed)
        {
            _watches = new List<MiniWatch>();
            if (watches != null)
                foreach (var w in watches)
                    if (w != null && _watches.Count < 6) _watches.Add(w);
            _dirt = Clamp01(dirt / 100f);
            Limit = 85f;
            Fast = 30f;
            Slow = 62f;
            Hint = "Çekçeği yukarıdan aşağı çek, köpüğü al.";
            Status = "Vitrin camını sil: yukarıdan aşağı çek.";
            for (int i = 0; i < _foam.Length; i++) _foam[i] = 1f;
            _foamLeft = _foam.Length;
        }

        protected override void Layout()
        {
            _s = MathF.Min(1.02f, Height / 1500f);
            if (Stage == 0 && !_press) _sqY = 420f * _s;
        }

        // ------------------------------------------------------------------
        //  Testler için yer bilgisi

        /// <summary>Camın (u,v: 0-1) noktası için parmağın gideceği yer.</summary>
        public MiniVec GlassFinger(float u, float v) => new MiniVec((u - 0.5f) * GlassW * _s, (v * GlassH - 500f) * _s + 120f);

        /// <summary>Süpürgenin ağzını (x,y)'ye getiren parmak yeri.</summary>
        public static MiniVec VacuumFinger(float x, float y) => new MiniVec(x, y + 160f);

        /// <summary>Yerde kalan ilk iş: çöp, pati izi ya da toz; iş kalmadıysa false.</summary>
        public bool NextSpot(out float x, out float y)
        {
            x = y = 0f;
            if (_dust == null) return false;
            if (Items.Count > 0)
            {
                x = Items[0].X;
                y = Items[0].Y;
                return true;
            }
            if (_paws.Count > 0)
            {
                x = _paws[0].X;
                y = _paws[0].Y;
                return true;
            }
            for (int j = 0; j <= _dustY; j++)
            for (int i = 0; i <= DustX; i++)
            {
                if (!Counted(i, j) || _dust[j * (DustX + 1) + i] < 0.5f) continue;
                x = (float)i / DustX * FloorW - FloorW / 2f;
                y = (float)j / _dustY * Height - Height / 2f;
                return true;
            }
            return false;
        }

        // ------------------------------------------------------------------
        //  Dokunma

        protected override void Down(MiniVec p)
        {
            _finger = p;
            _press = true;
            if (Stage != 0) return;
            _sqX = p.X;
            _sqY = p.Y - 120f;
        }

        protected override void Move(MiniVec p, MiniVec d) => _finger = p;

        protected override void Up(MiniVec p)
        {
            _press = false;
            if (Stage != 0 || _load <= 0.3f) return;
            float gx = _sqX / _s, gy = _sqY / _s + 500f;
            if (gy > 0f && gy < 1000f)
            {
                Residue(gx, gy, _sqA);
                Status = "Ortada bırakma, iz kalıyor. Sonuna kadar çek.";
            }
            _load = 0f;
        }

        // ------------------------------------------------------------------
        //  Cam

        /// <summary>Çekçeğin izlediği yoldaki köpüğü alır (cam biriminde); alınan miktarı döndürür.</summary>
        private float Wipe(float x0, float y0, float x1, float y1, float angle)
        {
            const float half = 172f, thick = 20f, soft = 9f;
            float c = MathF.Cos(angle), s = MathF.Sin(angle), took = 0f;
            int n = Math.Max(1, (int)MathF.Ceiling(MiniVec.Dist(x0, y0, x1, y1) / 12f));
            float top = MathF.Min(y0, y1) - 200f, bottom = MathF.Max(y0, y1) + 200f;
            for (int j = 0; j <= FoamY; j++)
            {
                float y = (float)j / FoamY * GlassH;
                if (y < top || y > bottom) continue;
                for (int i = 0; i <= FoamX; i++)
                {
                    int k = j * (FoamX + 1) + i;
                    if (_foam[k] <= 0f) continue;
                    float x = (float)i / FoamX * GlassW - GlassW / 2f, best = 1f;
                    for (int q = 0; q <= n && best > 0f; q++)
                    {
                        float dx = x - Lerp(x0, x1, (float)q / n), dy = y - Lerp(y0, y1, (float)q / n);
                        float d = MathF.Max(MathF.Abs(dx * c + dy * s) - half, MathF.Abs(dy * c - dx * s) - thick);
                        best = MathF.Min(best, Clamp01((d + soft) / (soft * 2f)));
                    }
                    if (best >= _foam[k]) continue;
                    took += _foam[k] - best;
                    _foam[k] = best;
                }
            }
            _foamLeft -= took;
            return took;
        }

        /// <summary>Çekçek ortada kalkınca biriken köpük camda iz bırakır.</summary>
        private void Residue(float gx, float gy, float angle)
        {
            float c = MathF.Cos(angle), s = MathF.Sin(angle);
            for (int j = 0; j <= FoamY; j++)
            for (int i = 0; i <= FoamX; i++)
            {
                float dx = (float)i / FoamX * GlassW - GlassW / 2f - gx, dy = (float)j / FoamY * GlassH - gy;
                if (MathF.Abs(dx * c + dy * s) > 150f || MathF.Abs(dy * c - dx * s) > 16f) continue;
                int k = j * (FoamX + 1) + i;
                float v = Rand(0.7f, 1f);
                if (v <= _foam[k]) continue;
                _foamLeft += v - _foam[k];
                _foam[k] = v;
            }
        }

        private void TickWindow(float dt)
        {
            float squeak = 0f, pitch = 1f;
            if (_press)
            {
                float e = Rate(26f, dt), nx = Lerp(_sqX, _finger.X, e), ny = Lerp(_sqY, _finger.Y - 120f, e), dx = nx - _sqX, dy = ny - _sqY;
                float v = MathF.Sqrt(dx * dx + dy * dy) / dt;
                if (v > 90f)
                {
                    // Bıçak gidişe dik durur
                    float a = MathF.Atan2(dy, dx) - MathF.PI / 2f;
                    while (a > MathF.PI / 2f) a -= MathF.PI;
                    while (a < -MathF.PI / 2f) a += MathF.PI;
                    if (MathF.Abs(a) < 0.45f) a = 0f;
                    if (MathF.Abs(MathF.Abs(a) - MathF.PI / 2f) < 0.25f && a * (_sqA == 0f ? a : _sqA) < 0f) a = -a;
                    _sqA = Lerp(_sqA, a, Rate(12f, dt));
                }
                float took = Wipe(_sqX / _s, _sqY / _s + 500f, nx / _s, ny / _s + 500f, _sqA);
                _load = took > 0.05f ? MathF.Min(1f, _load + took * 0.011f) : MathF.Max(0f, _load - dt * 0.6f);
                if (took > 0.5f && Chance(0.8f))
                    Part(nx + Rand(-150f, 150f) * MathF.Cos(_sqA), ny + 10f, Rand(-40f, 40f), Rand(60f, 260f), C(0xF6FCFE), Rand(6f, 13f),
                        Rand(0.4f, 0.8f), 900f);
                if (v > 160f)
                {
                    squeak = took > 0.5f ? 1f : 0.5f;
                    pitch = Clamp(0.8f + v / 3000f, 0.8f, 1.7f);
                }
                _sqX = nx;
                _sqY = ny;
            }
            SetLoop(MiniLoop.Squeegee, squeak, pitch);
            float left = _foamLeft / _foam.Length;
            Progress = 0.45f * (1f - left);
            if (left < 0.035f || _fade < 1f)
            {
                _fade -= dt * 3f;
                if (_fade > 0f) return;
                Stage = 1;
                _end = 0f;
                _gleam = 0f;
                _press = false;
                SetLoop(MiniLoop.None, 0f);
                Play(MiniSfx.Ding, 1.2f);
                Twinkle(0f, 0f, 16, 330f);
                Status = "Cam gıcır gıcır!";
            }
            else if (_press && _load > 0.05f) Status = "Sonuna kadar indir, kenarları unutma.";
        }

        // ------------------------------------------------------------------
        //  Yer

        private bool Counted(int i, int j) => i > 1 && i < DustX - 1 && (float)j / _dustY * Height > 130f && j < _dustY - 1;

        private void StartFloor()
        {
            _dustY = Math.Max(30, (int)MathF.Round(Height / 25f));
            int n = (DustX + 1) * (_dustY + 1);
            _dust = new float[n];
            _dustBase = new float[n];
            var noise = new MiniNoise(7, Rng);
            for (int j = 0; j <= _dustY; j++)
            for (int i = 0; i <= DustX; i++)
            {
                int k = j * (DustX + 1) + i;
                bool wall = (float)j / _dustY * Height < 92f;
                _dust[k] = wall ? 0f : 1f;
                _dustBase[k] = Clamp01(Lerp(0.24f, 0.42f, _dirt) + (noise.At((float)i / DustX, (float)j / _dustY) - 0.45f) * 1.5f);
                if (Counted(i, j)) _dustTotal += 1f;
            }
            _dustLeft = _dustTotal;

            _catX = Pick(-1f, 1f) * 300f;
            _catY = Height * 0.12f;
            _itemTotal = 7 + (int)MathF.Round(_dirt * 6f);
            for (int k = 0; Items.Count < _itemTotal && k < 900; k++)
            {
                float x = Rand(-430f, 430f), y = Rand(-Height / 2f + 190f, Height / 2f - 120f);
                if (MiniVec.Dist(x, y, _catX, _catY) <= 190f || Items.Exists(q => MiniVec.Dist(q.X, q.Y, x, y) < 150f)) continue;
                int a = Items.Count % TrashArt.Length;
                Items.Add(new Trash { X = x, Y = y, Art = "Minigame/" + TrashArt[a], W = 112f, H = 112f * TrashRatio[a], Rot = Rand(0f, 6f) });
            }
            _itemTotal = Items.Count;
            _headX = 60f;
            _headY = Height / 2f - 330f;
            for (int i = 0; i < RopeCount; i++)
            {
                float x = 60f + i * 20f, y = Height / 2f - 180f + i * 14f;
                _rope[i] = new Knot { X = x, Y = y, Px = x, Py = y };
            }
        }

        private void TickFloor(float dt)
        {
            SetLoop(MiniLoop.Vacuum, _press ? 1f : 0.25f, _press ? 1f : 0.7f);
            float px = _headX, py = _headY;
            if (_press)
            {
                _headX = Lerp(_headX, Clamp(_finger.X, -430f, 430f), Rate(15f, dt));
                _headY = Lerp(_headY, Clamp(_finger.Y - 110f, -Height / 2f + 150f, Height / 2f - 60f), Rate(15f, dt));
            }
            _headA = Lerp(_headA, Clamp((_headX - px) / dt * 0.0006f, -0.5f, 0.5f), Rate(8f, dt));
            float mx = _headX + MathF.Sin(_headA) * 66f, my = _headY - MathF.Cos(_headA) * 66f;
            if (_press)
            {
                Vacuum(px, py, mx, my);
                for (int i = Items.Count - 1; i >= 0; i--)
                {
                    var p = Items[i];
                    float d = MathF.Max(1f, MiniVec.Dist(p.X, p.Y, mx, my));
                    if (d < 185f)
                    {
                        float k = (1f - d / 185f) * 5200f + 900f;
                        p.Vx += (mx - p.X) / d * k * dt;
                        p.Vy += (my - p.Y) / d * k * dt;
                        p.Rot += dt * 12f;
                        p.Size = Clamp(d / 110f, 0.25f, 1f);
                    }
                    if (d >= 46f) continue;
                    Items.RemoveAt(i);
                    _eaten++;
                    _suck = 1f;
                    Play(MiniSfx.Pop, 0.9f + _eaten * 0.05f);
                    for (int b = 0; b < 7; b++)
                    {
                        float a = Rand(0f, Tau), v = Rand(80f, 260f);
                        Part(mx, my, MathF.Cos(a) * v, MathF.Sin(a) * v, C(0xE9DFC8), Rand(4f, 8f), Rand(0.4f, 0.7f));
                    }
                }
                for (int i = _paws.Count - 1; i >= 0; i--)
                    if (_paws[i].T > 0.3f && MathF.Abs(_paws[i].X - mx) < 120f && MathF.Abs(_paws[i].Y - my) < 62f) _paws.RemoveAt(i);
            }
            foreach (var p in Items)
            {
                float k = MathF.Exp(-5f * dt);
                p.Vx *= k;
                p.Vy *= k;
                p.X += p.Vx * dt;
                p.Y += p.Vy * dt;
                if (MiniVec.Dist(p.X, p.Y, mx, my) > 190f) p.Size = Approach(p.Size, 1f, dt * 3f);
            }
            for (int i = 0; i < _paws.Count; i++)
            {
                var p = _paws[i];
                p.T += dt;
                _paws[i] = p;
            }
            _suck = MathF.Max(0f, _suck - dt * 5f);
            TickHose(dt);
            TickCat(dt, mx, my);

            float dust = _dustLeft / _dustTotal;
            Progress = 0.45f + 0.55f * (0.6f * (1f - dust) + 0.4f * (1f - Items.Count / (float)Math.Max(1, _itemTotal)));
            if (_cat != CatState.Walk && _eaten + (_dustTotal - _dustLeft) > 1f)
                Status = Items.Count > 0 ? "Kalan çöp: " + Items.Count : _paws.Count > 0 ? "Kedi patilerini de al." : "Son tozları da al.";
            if (dust >= 0.06f || Items.Count > 0 || _paws.Count > 0 || _cat == CatState.Walk) return;
            Stage = 3;
            _end = 0f;
            _gleam = 0f;
            _press = false;
            SetLoop(MiniLoop.None, 0f);
            Play(MiniSfx.Ding, 1.4f);
            Twinkle(0f, 0f, 24, 380f);
            Status = "Yerler pırıl pırıl!";
        }

        private void Vacuum(float px, float py, float mx, float my)
        {
            float sx = MathF.Sin(_headA) * 50f;
            int n = Math.Max(1, (int)MathF.Ceiling(MiniVec.Dist(_headX, _headY, px, py) / 14f));
            float top = MathF.Min(py, _headY) - 120f, bottom = MathF.Max(py, _headY) + 20f;
            for (int j = 0; j <= _dustY; j++)
            {
                float y = (float)j / _dustY * Height - Height / 2f;
                if (y < top || y > bottom) continue;
                for (int i = 0; i <= DustX; i++)
                {
                    int k = j * (DustX + 1) + i;
                    if (_dust[k] <= 0f) continue;
                    float x = (float)i / DustX * FloorW - FloorW / 2f, best = 1f;
                    for (int q = 0; q <= n && best > 0f; q++)
                    {
                        float dx = x - Lerp(px, _headX, (float)q / n) - sx, dy = y - Lerp(py, _headY, (float)q / n) + 50f;
                        best = MathF.Min(best, Clamp01((MathF.Max(MathF.Abs(dx) - 108f, MathF.Abs(dy) - 38f) + 6f) / 18f));
                    }
                    if (best >= _dust[k]) continue;
                    if (Counted(i, j)) _dustLeft -= _dust[k] - best;
                    if (best < 0.3f && _dust[k] > 0.5f && Chance(0.2f))
                        Part(x, y, (mx - x) * 3f, (my - y) * 3f, C(0x8C7A62), Rand(5f, 10f), 0.3f).Alpha = 0.6f;
                    _dust[k] = best;
                }
            }
        }

        /// <summary>Hortum: ucu başlıkta, gövde arkadan sürüklenir.</summary>
        private void TickHose(float dt)
        {
            const float seg = 40f;
            const int last = RopeCount - 1;
            float tx = _headX - MathF.Sin(_headA) * 60f, ty = _headY + 118f, keep = MathF.Pow(0.86f, dt * 60f);
            for (int i = 1; i < RopeCount; i++)
            {
                var r = _rope[i];
                float vx = (r.X - r.Px) * keep, vy = (r.Y - r.Py) * keep;
                r.Px = r.X;
                r.Py = r.Y;
                r.X += vx;
                r.Y += vy;
                _rope[i] = r;
            }
            for (int k = 0; k < 8; k++)
            {
                _rope[0].X = tx;
                _rope[0].Y = ty;
                for (int i = 1; i < RopeCount; i++)
                {
                    float dx = _rope[i].X - _rope[i - 1].X, dy = _rope[i].Y - _rope[i - 1].Y, d = MathF.Max(1f, MathF.Sqrt(dx * dx + dy * dy));
                    if (d < seg && i != 1) continue;
                    float e = (d - seg) / d, w = i == last ? 0.12f : i == 1 ? 1f : 0.5f;
                    _rope[i].X -= dx * e * w;
                    _rope[i].Y -= dy * e * w;
                    if (i == 1) continue;
                    _rope[i - 1].X += dx * (1f - e * w) * e * (1f - w);
                    _rope[i - 1].Y += dy * (1f - e * w) * e * (1f - w);
                }
            }
            _rope[last].X = Clamp(_rope[last].X, -400f, 400f);
            _rope[last].Y = Clamp(_rope[last].Y, -Height / 2f + 240f, Height / 2f + 60f);
            float want = MathF.Atan2(_rope[last - 2].X - _rope[last].X, -(_rope[last - 2].Y - _rope[last].Y));
            _bodyA += Turn(_bodyA, want) * Rate(5f, dt);
        }

        private void TickCat(float dt, float mx, float my)
        {
            if (_cat == CatState.Gone) return;
            if (_cat == CatState.Sleep)
            {
                if (!_press || MiniVec.Dist(_catX, _catY, mx, my) >= 215f) return;
                Play(MiniSfx.Meow);
                _cat = CatState.Walk;
                _catMoves++;
                _catStep = 0f;
                float y = Clamp(-_catY * 0.6f + Rand(-120f, 120f), -Height / 2f + 260f, Height / 2f - 260f);
                _catToX = _catX > 0f ? -310f : 310f;
                _catToY = MathF.Abs(y - _catY) < 260f ? _catY > 0f ? _catY - 360f : _catY + 360f : y;
                if (_catMoves >= 3)
                {
                    _catToX = 0f;
                    _catToY = Height / 2f + 260f;
                }
                Status = _catMoves < 3 ? "Kedi uyandı, patisini basa basa gidiyor!" : "Kedi küstü, dışarı çıkıyor.";
                return;
            }
            float d = MiniVec.Dist(_catX, _catY, _catToX, _catToY);
            _catA += Turn(_catA, MathF.Atan2(_catToX - _catX, -(_catToY - _catY))) * Rate(7f, dt);
            float v = MathF.Min(430f, d * 4f + 80f);
            _catX += MathF.Sin(_catA) * v * dt;
            _catY -= MathF.Cos(_catA) * v * dt;
            _catStep += v * dt;
            if (_catStep > 74f)
            {
                _catStep = 0f;
                _catLeg = !_catLeg;
                Play(MiniSfx.Tick, 0.35f, 0.4f);
                float s = _catLeg ? 26f : -26f;
                if (MathF.Abs(_catY) < Height / 2f - 90f)
                    _paws.Add(new Paw { X = _catX + MathF.Cos(_catA) * s, Y = _catY + MathF.Sin(_catA) * s, Rot = _catA });
            }
            if (d >= 26f) return;
            _cat = _catMoves >= 3 ? CatState.Gone : CatState.Sleep;
            _catA = 0f;
        }

        // ------------------------------------------------------------------

        protected override void Tick(float dt)
        {
            if (dt <= 0f) return;
            if (Stage == 0) TickWindow(dt);
            else if (Stage == 1)
            {
                _end += dt;
                _gleam = _end / 0.8f;
                if (_end < 0.75f) return;
                if (_dust == null)
                {
                    StartFloor();
                    Play(MiniSfx.Whoosh);
                }
                _trans = MathF.Min(1f, _trans + dt * 2.4f);
                if (_trans < 1f) return;
                Stage = 2;
                _press = false;
                Hint = "Süpürgeyi gezdir: tozu da çöpü de yutsun.";
                Status = "Süpürgeyi tozun üstünde gezdir.";
            }
            else if (Stage == 2) TickFloor(dt);
            else
            {
                _end += dt;
                _gleam = _end / 0.9f;
                _dustFade = MathF.Max(0f, _dustFade - dt * 3f);
                Progress = 1f;
                if (_end > 1.2f) Finish(TimeScore(Fast, Slow), "Dükkân bal dök yala oldu.");
            }
        }

        // ------------------------------------------------------------------
        //  Çizim

        protected override void Draw()
        {
            if (Stage < 2)
            {
                D.Save();
                D.Translate(-_trans * _trans * 1040f, 0f);
                DrawWindow();
                D.Restore();
            }
            if (_dust == null) return;
            D.Save();
            D.Translate((1f - Ease(_trans)) * 1040f, 0f);
            DrawFloor();
            D.Restore();
        }

        /// <summary>Verilen kutunun üstünden geçen eğik ışık şeridi.</summary>
        private void Band(float x, float y, float w, float h, float t, float alpha)
        {
            if (t <= 0f || t >= 1f) return;
            const int nx = 20, ny = 6;
            var c = D.Colors((nx + 1) * (ny + 1));
            float p = Lerp(-900f, 900f, t);
            for (int j = 0; j <= ny; j++)
            for (int i = 0; i <= nx; i++)
            {
                float s = ((x + w * i / nx - p + 160f) * 320f + (y + h * j / ny) * 160f) / 128000f;
                c[j * (nx + 1) + i] = C(White, alpha * Clamp01(1f - MathF.Abs(2f * s - 1f)));
            }
            D.Grid(null, x, y, w, h, nx, ny, c);
        }

        private void DrawWindow()
        {
            float w = FloorW, half = Height / 2f, imgW = 500f * _s, imgH = 750f * _s;
            D.Rect(-w / 2f - 10f, -half, w + 20f, Height, C(0x1E2B33));
            for (int j = 0; j * 46f < Height; j++)
            for (int i = -1; i < 11; i++)
            {
                float x = -500f + i * 100f + j % 2 * 50f + 3f, y = -half + j * 46f + 3f;
                if (y > -imgH + 4f && y + 40f < imgH - 4f && x > -imgW + 4f && x + 94f < imgW - 4f) continue; // vitrinin arkasında
                D.Rect(x, y, 94f, 40f, C((i * 7 + j * 3) % 5 != 0 ? 0x2A3A44 : 0x314450));
            }
            D.Save();
            D.Scale(_s, _s);
            D.Img("Mini/win_back", 0f, 0f, 1000f, 1500f);
            for (int i = 0; i < _watches.Count; i++)
            {
                float x = 214f + i % 3 * 286f - 500f, y = (i < 3 ? 640f : 985f) - 750f;
                D.Img("UI/shadow", x, y - 24f, 170f, 60f);
                _watches[i].Full(D, x, y - 141f, 176f);
            }
            D.Img("Mini/win_glass", 0f, 30f, GlassW, GlassH);
            if (_fade > 0f)
            {
                var c = D.Colors(_foam.Length);
                for (int k = 0; k < _foam.Length; k++) c[k] = C(White, _foam[k] * _fade * 0.96f);
                D.Grid("Mini/foam", -GlassW / 2f, -500f, GlassW, GlassH, FoamX, FoamY, c);
            }
            Band(-GlassW / 2f, -500f, GlassW, GlassH, _gleam, 0.75f);
            D.Restore();
            if (Stage != 0) return;
            D.Save();
            D.Translate(_sqX, _sqY);
            D.Rotate(_sqA);
            if (_load > 0.02f) // çekçeğin önünde biriken köpük
                for (int i = -9; i <= 9; i++)
                {
                    float r = (10f + 22f * _load) * (0.8f + 0.3f * MathF.Sin(i * 2.1f + Clock * 3f));
                    D.Disc(i * 16f, 10f + r * 0.4f, r, C(i % 2 != 0 ? 0xF6FCFE : 0xDDF0F6));
                }
            D.Img("Mini/squeegee", 0f, 0f, 350f * _s, 394f * _s, 0f, 1f, 0.5f, 0.05f);
            D.Restore();
        }

        private void DrawFloor()
        {
            // Zemin: üst duvar ve alt kenar aynı kalır, ortadaki karo sıraları ekrana göre artar ya da azalır
            const float tile = 125f, head = 685f, full = 1500f;
            float half = Height / 2f, gap = (Height - full) / tile;
            int more = Math.Max(0, (int)MathF.Round(gap)), less = Math.Max(0, (int)MathF.Round(-gap));
            float k = Height / (full + (more - less) * tile), y = -half;
            D.Part("Mini/floor", 0f, 0f, 1f, head / full, -500f, y, 1000f, head * k + 0.5f);
            y += head * k;
            for (int i = 0; i < more; i++, y += tile * k) D.Part("Mini/floor", 0f, head / full, 1f, (head + tile) / full, -500f, y, 1000f, tile * k + 0.5f);
            float from = head + less * tile;
            D.Part("Mini/floor", 0f, from / full, 1f, 1f, -500f, y, 1000f, (full - from) * k);
            if (_dustFade > 0f)
            {
                var c = D.Colors(_dust.Length);
                for (int i = 0; i < _dust.Length; i++) c[i] = C(0x605242, _dust[i] * _dustBase[i] * _dustFade);
                D.Grid(null, -500f, -half, 1000f, Height, DustX, _dustY, c);
            }
            foreach (var p in _paws) D.Img("Mini/paw", p.X, p.Y, 46f, 46f, p.Rot, 0.85f);
            foreach (var p in Items) D.Img(p.Art, p.X, p.Y, p.W * p.Size, p.H * p.Size, p.Rot);
            DrawCat();
            if (Stage < 3) DrawVacuum();
            else Band(-500f, -half, 1000f, Height, _gleam, 0.6f);
        }

        private void DrawCat()
        {
            if (_cat == CatState.Gone) return;
            if (_cat == CatState.Walk)
            {
                D.Img((int)(Clock * 8f) % 2 != 0 ? "Mini/cat_walk1" : "Mini/cat_walk2", _catX, _catY, 170f, 280f, _catA);
                return;
            }
            float b = 1f + MathF.Sin(Clock * 2.2f) * 0.015f;
            D.Img("Mini/cat_sleep", _catX, _catY, 230f * b, 211f * b);
            for (int i = 0; i < 2; i++)
            {
                float t = (Clock * 0.5f + i * 0.5f) % 1f;
                D.Save();
                D.Alpha *= MathF.Sin(t * MathF.PI);
                D.Translate(_catX + 70f + t * 40f, _catY - 80f - t * 70f);
                D.Scale(1f + t * 0.75f, 1f + t * 0.75f);
                D.Text("z", 0f, 0f, 24, C(White));
                D.Restore();
            }
        }

        private void DrawVacuum()
        {
            // Hortumun yumuşak yolu
            _hose.Clear();
            _hose.Add(new MiniVec(_rope[0].X, _rope[0].Y));
            float ax = _rope[0].X, ay = _rope[0].Y;
            for (int i = 1; i < RopeCount - 1; i++)
            {
                float cx = _rope[i].X, cy = _rope[i].Y, bx = (cx + _rope[i + 1].X) / 2f, by = (cy + _rope[i + 1].Y) / 2f;
                for (int q = 1; q <= 4; q++)
                {
                    float t = q / 4f, u = 1f - t;
                    _hose.Add(new MiniVec(u * u * ax + 2f * u * t * cx + t * t * bx, u * u * ay + 2f * u * t * cy + t * t * by));
                }
                ax = bx;
                ay = by;
            }
            var e = _rope[RopeCount - 1];
            _hose.Add(new MiniVec(e.X, e.Y));
            D.Save();
            D.Translate(0f, 10f);
            D.Stroke(_hose, false, 34f, C(Black, 0.25f));
            D.Restore();
            D.Stroke(_hose, false, 34f, C(0x1D2126), true);
            float next = 6f, len = 0f;
            for (int i = 1; i < _hose.Count; i++)
            {
                var a = _hose[i - 1];
                var b = _hose[i];
                float d = MiniVec.Dist(a, b);
                if (d < 0.01f) continue;
                for (; next < len + d; next += 14f)
                {
                    float t = (next - len) / d;
                    D.Save();
                    D.Translate(Lerp(a.X, b.X, t), Lerp(a.Y, b.Y, t));
                    D.Rotate(MathF.Atan2(b.Y - a.Y, b.X - a.X));
                    D.Rect(-2.5f, -15f, 5f, 30f, C(0x4A525B));
                    D.Restore();
                }
                len += d;
            }
            D.Img("Mini/vac_body", e.X, e.Y, 220f, 293f, _bodyA, 1f, 0.5f, 0.12f);
            D.Save();
            D.Translate(_headX, _headY);
            D.Rotate(_headA);
            D.Box(-15f, 36f, 30f, 92f, 12f, C(0x8A949D));
            D.Box(-10f, 40f, 8f, 84f, 4f, C(0xDDE3E8));
            D.Img("Mini/vac_head", 0f, -14f, 260f, 156f, 0f, 1f, 0.5f, 0.5f, 1f + _suck * 0.05f, 1f - _suck * 0.06f);
            D.Restore();
        }

        protected override void Over()
        {
            if (Used) return;
            // El çekçeği yukarıdan aşağı çeker
            float t = Clock % 2f;
            _sqX = -270f * _s;
            _sqY = Lerp(-440f, 380f, Smooth((t - 0.3f) / 1.2f)) * _s;
            Hand(_sqX, _sqY + 190f, true);
        }
    }
}
