using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Tamir, dört kısa adım. Sök: KIRIK yazan çarka dokun. Tak: üç renkli çarkı aynı boy ve renkteki yuvaya sürükle.
    /// Kur: kurma kolunu sağa sola çevir, makine çalışsın. Ayar: kolu kaydırıp ayar cihazındaki çizgiyi düzelt (iki tur).
    /// Çarklar gerçekten birbirine geçer: her dizilişte dişler hesapla oturtulur.
    /// </summary>
    public sealed class MiniRepair : MiniPlay
    {
        /// <summary>Çark dizilişleri (plaka biriminde): büyütme, sonra zemberek, üç çark ve balans: x, y, diş sayısı.</summary>
        private static readonly float[][] Trains =
        {
            new[] { 1.489f, -166.2f, 87f, 34f, -202.9f, -208.5f, 16f, 18.1f, -257.2f, 22f, 219.2f, -37.6f, 28f, 187.3f, 186.4f, 10f },
            new[] { 1.484f, -166.9f, 84.4f, 34f, 45.6f, 291.6f, 16f, 207.8f, 134.9f, 22f, 154.8f, -157.1f, 28f, -45f, -261.7f, 10f },
            new[] { 1.467f, -184.1f, 44.6f, 34f, -42.8f, -252.1f, 22f, 179.6f, -235.7f, 16f, 224.3f, 18.6f, 28f, 142.3f, 226f, 10f },
            new[] { 1.463f, -138.8f, 131f, 34f, 184.7f, 183.7f, 22f, 278.1f, -18.1f, 16f, 96.8f, -201f, 28f, -122.6f, -237.6f, 10f },
            new[] { 1.461f, -188.2f, 34.2f, 34f, 52.1f, 256.5f, 22f, 219.4f, 16.9f, 28f, 171.6f, -235.8f, 16f, 22.8f, -266.4f, 10f },
            new[] { 1.457f, -126.2f, 143.9f, 34f, -192.8f, -175.7f, 22f, 97.8f, -198.5f, 28f, 295.1f, -34.6f, 16f, 233.4f, 103.8f, 10f },
            new[] { 1.442f, -177.4f, 76.1f, 34f, -155.9f, -211.6f, 16f, 97.9f, -206.8f, 28f, 252.7f, 36.6f, 22f, 175.5f, 204.3f, 10f },
            new[] { 1.441f, -175.5f, 82.6f, 34f, 176.6f, 144.3f, 28f, 284f, -85.4f, 16f, 113.8f, -223.3f, 22f, -66.8f, -261f, 10f },
            new[] { 1.441f, -176.3f, 82.3f, 34f, 63.4f, 242.3f, 16f, 223.6f, 45.7f, 28f, 112.1f, -219.9f, 22f, -67.9f, -260.1f, 10f },
            new[] { 1.44f, -131.2f, 142.7f, 34f, -86.6f, -211.7f, 28f, 165.6f, -237.1f, 16f, 247.7f, -34.2f, 22f, 224.7f, 148.8f, 10f },
            new[] { 1.435f, -188.3f, -48.6f, 34f, 37.4f, 226.7f, 28f, 258.7f, 43.8f, 22f, 242.9f, -173.8f, 16f, 111.3f, -244.3f, 10f },
            new[] { 1.433f, -162.2f, 100f, 34f, -26.8f, -228.5f, 28f, 235.7f, -113.6f, 22f, 277.9f, 100f, 16f, 173.9f, 206.8f, 10f },
        };

        private static readonly string[] StepNames = { "Sök", "Tak", "Kur", "Ayar" };
        private const float Travel = 372f; // ayar kolunun iki yana gidişi
        private const int MaxDots = 74;

        public sealed class Peg
        {
            public float X, Y; // plaka birimi
            public int Teeth;
            public Gear Gear;
            internal float Angle;
        }

        public sealed class Gear
        {
            public int Teeth, Slot;
            public Peg Peg;
            public float X, Y;
            internal float Angle, Scale = 1f, Pop, HomeX, HomeY, HomeScale;
        }

        private readonly List<Peg> _train = new List<Peg>(); // zemberek, üç yuva, balans
        public readonly List<Peg> Pegs = new List<Peg>();
        public readonly List<Gear> Gears = new List<Gear>();
        public Peg Broken { get; private set; }
        /// <summary>0 sök, 1 tak, 2 kur, 3 ayar, 4 bitti.</summary>
        public int Stage { get; private set; }
        public int Errors { get; private set; }
        public float Power { get; private set; }
        /// <summary>Ayar kolu ve olması gereken yer (-1..1).</summary>
        public float Lever { get; private set; }
        public float Target { get; private set; }
        public int Rounds { get; private set; }
        /// <summary>Alt panel yerine oturdu, sıradaki hamle yapılabilir.</summary>
        public bool Ready => Stage == 0 || Stage == 1 || (Stage == 2 && _slide >= 1f) || (Stage == 3 && _dev >= 1f && _pause <= 0f);
        public override bool Clean => Errors == 0;

        private readonly float _x; // çark büyütmesi
        private float _ps = 0.9f, _py, _ty, _top, _traySize = 0.6f;
        private bool _press, _fly;
        private float _bx, _by, _ba, _bvx, _bvy; // kırık çark uçarken
        private Gear _drag;
        private float _offX, _offY;
        private float _turn, _slide, _crown, _crownV, _click, _idle = 9f, _bal, _end, _gleam = -1f, _badT;
        private Peg _bad;
        private readonly List<float> _dots = new List<float>();
        private float _emit, _trace, _lock, _pause, _dev, _roundTime, _grab;
        private bool _hold;

        public MiniRepair(int seed) : base(seed)
        {
            Limit = 60f;
            Fast = 20f;
            Slow = 48f;
            Hint = "Kırığı sök, çarkları tak, saati kur, ayarını yap.";
            Status = "Kırık çarka dokun, çıksın.";
            var t = Trains[Rng.Next(Trains.Length)];
            float mirror = Chance(0.5f) ? -1f : 1f;
            _x = t[0];
            for (int i = 0; i < 5; i++)
                _train.Add(new Peg { X = t[1 + i * 3] * mirror, Y = t[2 + i * 3], Teeth = (int)t[3 + i * 3] });
            for (int i = 1; i < 4; i++) Pegs.Add(_train[i]);
            Broken = Pegs[Rng.Next(3)];
            var teeth = new List<int> { 16, 22, 28 };
            Shuffle(teeth);
            for (int i = 0; i < 3; i++) Gears.Add(new Gear { Teeth = teeth[i], Slot = i, Angle = Rand(0f, 6f) });
            Mesh();
        }

        // ------------------------------------------------------------------
        //  Yerleşim

        private Peg Barrel => _train[0];
        private Peg Pinion => _train[4];
        private float Radius(int teeth) => 4f * teeth * _x;
        private float Sx(Peg p) => p.X * _ps;
        private float Sy(Peg p) => _py + p.Y * _ps;
        private static float SlotX(int i) => (i - 1) * 324f;

        public MiniVec PegPos(Peg p) => new MiniVec(Sx(p), Sy(p));
        public MiniVec TrayPos(Gear g) => new MiniVec(SlotX(g.Slot), _ty - 14f);
        public MiniVec CrownPos => new MiniVec(146f, _ty + 34f);
        public MiniVec LeverPos(float v) => new MiniVec(v * Travel, _ty + 76f);

        protected override void Layout()
        {
            _ty = Height / 2f - 146f;
            _top = Height - 306f - 96f;
            Fit();
            _traySize = 98f / (Radius(28) + 12f) / MathF.Min(1.03f, _top / 972f);
            foreach (var q in Gears)
            {
                if (q == _drag) continue;
                Home(q);
                q.X = q.HomeX;
                q.Y = q.HomeY;
                q.Scale = q.HomeScale;
            }
        }

        /// <summary>Ayar cihazı gelince plaka küçülüp yukarı kayar, çarklar görünür kalır.</summary>
        private void Fit()
        {
            float top = _top - 150f * Ease(_dev);
            _ps = MathF.Min(1.03f, top / 972f);
            _py = -Height / 2f + 96f + top / 2f;
        }

        private void Home(Gear q)
        {
            if (q.Peg != null)
            {
                q.HomeX = Sx(q.Peg);
                q.HomeY = Sy(q.Peg);
                q.HomeScale = 1f;
                return;
            }
            q.HomeX = SlotX(q.Slot);
            q.HomeY = _ty - 14f;
            q.HomeScale = _traySize;
        }

        /// <summary>Zemberekten başlayarak her çarkı bir öncekinin dişine oturtur.</summary>
        private void Mesh()
        {
            var q = Barrel;
            q.Angle = _turn;
            for (int i = 1; i < 5; i++)
            {
                var n = _train[i];
                float phi = MathF.Atan2(n.Y - q.Y, n.X - q.X);
                n.Angle = phi + MathF.PI - Tau / n.Teeth * (0.5f - (phi - q.Angle) * q.Teeth / Tau);
                q = n;
            }
        }

        private static string ColorName(int teeth) => teeth == 16 ? "gümüş" : teeth == 22 ? "bakır" : "altın";
        private static int ColorOf(int teeth) => teeth == 16 ? 0xE3ECF3 : teeth == 22 ? 0xFF9A68 : GoldLight;

        // ------------------------------------------------------------------
        //  Dokunma

        protected override void Down(MiniVec p)
        {
            _press = true;
            _idle = 0f;
            if (Stage == 0)
            {
                if (MiniVec.Dist(p.X, p.Y, Sx(Broken), Sy(Broken)) >= Radius(Broken.Teeth) * _ps + 46f)
                {
                    Play(MiniSfx.Tick, 0.6f);
                    Status = "Önce KIRIK yazan çarka dokun.";
                    return;
                }
                _fly = true;
                _bvx = Broken.X >= 0f ? 620f : -620f;
                _bvy = -900f;
                _bx = Sx(Broken);
                _by = Sy(Broken);
                Stage = 1;
                Play(MiniSfx.Thud);
                Play(MiniSfx.Whoosh);
                Shake = 9f;
                Burst(_bx, _by, 20, 520f, 9f, 0xC0602A, 0x8C4A22, 0xD9DEE6);
                Status = "Çıktı! Çarkı kendi renginin yuvasına sürükle.";
            }
            else if (Stage == 1)
            {
                if (p.Y <= _ty - 140f) return;
                foreach (var q in Gears)
                {
                    if (q.Peg != null || MathF.Abs(p.X - SlotX(q.Slot)) >= 160f) continue;
                    _drag = q;
                    _offX = q.X - p.X;
                    _offY = q.Y - p.Y;
                    Play(MiniSfx.Tick, 1.1f);
                    Status = "Boyu ve rengi uyan yuvaya bırak.";
                    return;
                }
            }
            else if (Stage == 3 && _dev > 0.8f && p.Y > _ty - 281f)
            {
                _hold = true;
                _grab = Lever * Travel - p.X;
                if (MathF.Abs(_grab) > 130f) _grab = 0f;
                SetLever(p.X + _grab);
            }
        }

        protected override void Move(MiniVec p, MiniVec d)
        {
            _idle = 0f;
            if (Stage == 3)
            {
                if (_hold) SetLever(p.X + _grab);
                return;
            }
            if (_drag != null)
            {
                // Çark parmağın biraz üstüne kayar, altında kalmaz
                float e = MathF.Min(1f, MathF.Sqrt(d.X * d.X + d.Y * d.Y) / 160f);
                _offX = Lerp(_offX, 0f, e);
                _offY = Lerp(_offY, -54f, e);
                _drag.X = p.X + _offX;
                _drag.Y = p.Y + _offY;
                return;
            }
            if (Stage != 2 || _slide <= 0.6f) return;
            _crown += d.X;
            _crownV = d.X * 30f;
            Wind(MathF.Abs(d.X));
        }

        protected override void Up(MiniVec p)
        {
            _press = false;
            _hold = false;
            var q = _drag;
            _drag = null;
            if (q == null) return;
            Home(q);
            var own = Pegs.Find(w => w.Teeth == q.Teeth);
            if (MiniVec.Dist(q.X, q.Y, Sx(own), Sy(own)) < Radius(q.Teeth) * _ps * 0.95f + 30f)
            {
                q.Peg = own;
                own.Gear = q;
                Home(q);
                q.Pop = 1f;
                int n = Placed;
                Play(MiniSfx.Thud);
                Play(MiniSfx.Ding, 0.9f + n * 0.15f);
                Burst(q.HomeX, q.HomeY, 16, 460f, 9f, ColorOf(q.Teeth), White);
                if (n < 3)
                {
                    Status = "Oturdu! Sıradaki çarkı tak.";
                    return;
                }
                Stage = 2;
                Hint = "Saati kur, makine çalışsın.";
                Status = "Kurma kolunu sağa sola çevir.";
                return;
            }
            Peg near = null;
            float best = float.MaxValue;
            foreach (var w in Pegs)
            {
                if (w.Gear != null) continue;
                float d = MiniVec.Dist(q.X, q.Y, Sx(w), Sy(w));
                if (d >= best) continue;
                best = d;
                near = w;
            }
            if (near != null && best < Radius(near.Teeth) * _ps + 20f)
            {
                Errors++;
                _bad = near;
                _badT = 0.6f;
                Wrong("O yuva " + ColorName(near.Teeth) + " çarkın. Bu " + ColorName(q.Teeth) + ", rengine bak.");
            }
            else Status = "Çarkı aynı renkteki yuvaya sürükle.";
        }

        private int Placed
        {
            get
            {
                int n = 0;
                foreach (var g in Gears) n += g.Peg != null ? 1 : 0;
                return n;
            }
        }

        private void Wind(float length)
        {
            Power = MathF.Min(1f, Power + length / 2300f);
            _turn += length * 0.0019f;
            _click += length;
            if (_click > 62f)
            {
                _click %= 62f;
                Play(MiniSfx.Tick, 0.8f + Power * 0.7f);
            }
            if (Power < 1f) return;
            Stage = 3;
            _press = false;
            Play(MiniSfx.Ding, 1.2f);
            NewRound();
            Hint = "Kolu kaydır: ekrandaki çizgi dümdüz olsun.";
            Status = "Çalıştı ama dakik değil! Şimdi ayarı.";
            Burst(Sx(Pinion), Sy(Pinion), 22, 520f, 10f, GoldLight, White);
        }

        private void SetLever(float x)
        {
            float v = Clamp(x / Travel, -1f, 1f);
            if (MathF.Abs(v - Lever) > 0.05f) Play(MiniSfx.Tick, 1.5f, 0.4f);
            Lever = v;
        }

        private void NewRound()
        {
            float from = Lever;
            do Target = Rand(-0.78f, 0.78f);
            while (MathF.Abs(Target - from) < 0.5f);
            _lock = 0f;
        }

        // ------------------------------------------------------------------

        protected override void Tick(float dt)
        {
            if (!_press) _idle += dt;
            _badT -= dt;
            Mesh();
            if (_fly)
            {
                _bvy += 2900f * dt;
                _bx += _bvx * dt;
                _by += _bvy * dt;
                _ba += dt * 8f;
                if (_by > Height) _fly = false;
            }
            if (Stage >= 3 && _dev < 1f)
            {
                _dev = MathF.Min(1f, _dev + dt * 2.6f);
                Fit();
                foreach (var q in Gears)
                {
                    Home(q);
                    q.X = q.HomeX;
                    q.Y = q.HomeY;
                }
            }
            float e = Rate(17f, dt);
            foreach (var q in Gears)
            {
                q.Pop = MathF.Max(0f, q.Pop - dt * 3.6f);
                if (q == _drag)
                {
                    // Dişler yuvaya oturacak açıya döner
                    q.Scale = Lerp(q.Scale, 1f, e);
                    float to = Pegs.Find(w => w.Teeth == q.Teeth).Angle, tooth = Tau / q.Teeth;
                    q.Angle = Lerp(q.Angle, to + MathF.Round((q.Angle - to) / tooth) * tooth, e);
                    continue;
                }
                q.X = Lerp(q.X, q.HomeX, e);
                q.Y = Lerp(q.Y, q.HomeY, e);
                q.Scale = Lerp(q.Scale, q.HomeScale, e);
                if (q.Peg != null) q.Angle = q.Peg.Angle;
            }
            if (Stage >= 2) _slide = MathF.Min(1f, _slide + dt * 3f);
            if (Stage == 2 && !_press && MathF.Abs(_crownV) > 4f)
            {
                _crown += _crownV * dt;
                _crownV *= MathF.Exp(-5f * dt);
            }
            _bal += dt * (Stage == 4 ? 15f : Stage == 3 ? 15f + (Lever - Target) * 9f : 4f + Power * 9f);
            if (Stage >= 3) _turn += dt * 0.55f;
            if (Stage == 3 && _dev >= 1f) Adjust(dt);
            if (Stage == 4)
            {
                _end += dt;
                _gleam += dt * 1.2f;
                if (Chance(dt * 7f)) Play(MiniSfx.Tick, 1.2f);
                if (_end > 1.15f)
                    Finish(TimeScore(Fast, Slow) - Errors * 0.08f,
                        Errors > 0 ? "Çarkın boyuna ve rengine bakarsan yıldız artar." : "Makine tıkır tıkır, hem de dakik.");
            }
            Progress = Stage == 0 ? 0f : Stage == 1 ? 0.1f + 0.15f * Placed : Stage == 2 ? 0.55f + 0.15f * Power
                : Stage == 3 ? 0.7f + 0.15f * (Rounds + (_pause > 0f ? 0f : _lock)) : 1f;
        }

        private void Adjust(float dt)
        {
            float err = Lever - Target;
            _emit += dt;
            while (_emit > 0.045f)
            {
                _emit -= 0.045f;
                _trace += err * 15f;
                _dots.Add(_trace + Rand(-1.4f, 1.4f));
                if (_dots.Count > MaxDots) _dots.RemoveAt(0);
            }
            if (Chance(dt * 6f)) Play(MiniSfx.Tick, 1.1f + err * 0.3f, 0.5f);
            if (_pause > 0f)
            {
                _pause -= dt;
                if (_pause > 0f) return;
                if (Rounds < 2)
                {
                    NewRound();
                    Status = "Saati ters çevirdik: bir daha düzelt.";
                    return;
                }
                Stage = 4;
                _gleam = 0f;
                Play(MiniSfx.Ding, 1.4f);
                Play(MiniSfx.Fanfare, 1f, 0.6f);
                Burst(Sx(Pinion), Sy(Pinion), 34, 640f, 11f, GoldLight, White);
                Twinkle(0f, _py, 18, 330f);
                Status = "Tik tak… saat dakik çalışıyor!";
                return;
            }
            bool ok = MathF.Abs(err) < 0.055f;
            _lock = ok ? _lock + dt / 0.6f : MathF.Max(0f, _lock - dt * 3f);
            if (ok) Status = "Tamam, öyle tut…";
            else if (_roundTime > 0.8f) Status = MathF.Abs(err) < 0.2f ? "Az kaldı, azıcık daha." : "Çizgi eğik: kolu yavaşça kaydır.";
            _roundTime += dt;
            if (_lock < 1f) return;
            Rounds++;
            _lock = 1f;
            _roundTime = 0f;
            _pause = Rounds >= 2 ? 0.35f : 0.8f;
            Play(MiniSfx.Star, 1f + 0.19f * Rounds);
            Burst(0f, _ty - 110f, 24, 520f, 9f, 0x7CFFB0, White);
            Status = Rounds >= 2 ? "Günde sıfır saniye sapma!" : "Tamam, bu yönde dakik!";
        }

        // ------------------------------------------------------------------
        //  Çizim

        // Çark çizimlerinin plaka birimindeki eni (dosyalar 1,3 kat büyük)
        private static float GearWidth(int teeth) => (teeth == 16 ? 208f : teeth == 22 ? 270f : 333f) / 1.3f;

        /// <summary>kind: g yeni, gs boş yuva (gölge), gb kırık.</summary>
        private void DrawGear(string kind, int teeth, float x, float y, float s, float rot, float alpha = 1f)
        {
            float w = GearWidth(teeth) * _x * _ps * s;
            D.Img(GearArt(kind, teeth), x, y, w, w, rot, alpha);
        }

        private static string GearArt(string kind, int teeth) =>
            kind == "g" ? teeth == 16 ? "Mini/g16" : teeth == 22 ? "Mini/g22" : "Mini/g28"
            : kind == "gs" ? teeth == 16 ? "Mini/gs16" : teeth == 22 ? "Mini/gs22" : "Mini/gs28"
            : teeth == 16 ? "Mini/gb16" : teeth == 22 ? "Mini/gb22" : "Mini/gb28";

        protected override void Draw()
        {
            float topH = Height - 306f, pulse = 0.5f + 0.5f * MathF.Sin(Clock * 7f);
            D.Img("Minigame/strap_mat", 0f, -Height / 2f + topH / 2f + 4f, 1000f, topH);
            D.Img("UI/shadow", 0f, _py + 26f, 1010f * _ps, 1010f * _ps, 0f, 0.75f);
            D.Img("Mini/mv_dark", 0f, _py + 5f * _ps, 960f * _ps, 970f * _ps);

            // Zemberek kuruldukça parlar
            if (Power > 0f) D.Glow(Sx(Barrel), Sy(Barrel), Radius(34) * _ps * 0.62f, Radius(34) * _ps * 1.25f, C(0x5AA0FF, 0.5f * Power));
            float bw = 304f * _x * _ps;
            D.Img("Mini/mv_barrel", Sx(Barrel), Sy(Barrel), bw, bw, Barrel.Angle);
            foreach (var p in Pegs)
            {
                if (p.Gear != null && p.Gear.Pop <= 0.6f) continue;
                float r = Radius(p.Teeth) * _ps;
                if (Stage == 1) D.Glow(Sx(p), Sy(p), r * 0.72f, r * 1.45f, C(ColorOf(p.Teeth), 0.12f + 0.2f * pulse));
                DrawGear("gs", p.Teeth, Sx(p), Sy(p), 1f, p.Angle);
                if (_badT > 0f && _bad == p) D.Ring(Sx(p), Sy(p), r + 18f, r + 18f, 12f, C(Red));
            }
            foreach (var q in Gears)
                if (q.Peg != null) DrawGear("g", q.Teeth, q.X, q.Y, q.Scale * (1f + 0.12f * MathF.Sin(q.Pop * MathF.PI)), q.Angle);
            float px = Sx(Pinion), py = Sy(Pinion), w = 146f / 1.3f * _x * _ps, b = 184f * _x * _ps;
            D.Img("Mini/gear_pinion", px, py, w, w, Pinion.Angle);
            D.Img("Watch3D/cal_altin_balance", px, py, b, b,
                Stage >= 2 && Power > 0.02f ? MathF.Sin(_bal) * 1.9f * MathF.Min(1f, 0.25f + Power) : 0.3f);
            if (Stage < 2)
            {
                float x = px + 62f * _ps * _x, y = py - 78f * _ps * _x, up = MathF.Sin(Clock * 2f) * 5f;
                D.Text("z", x, y + up, 42, C(White));
                D.Text("z", x + 30f, y - 34f + up, 32, C(White));
            }
            if (_gleam > 0f) Gleam(0f, _py, Round, 476f * _ps, _gleam, 0.55f);

            // Alt: parça tepsisi, sonra kurma paneli, sonra ayar cihazı
            if (_slide < 1f)
            {
                float dy = Ease(_slide) * 330f;
                D.Save();
                D.Alpha *= Stage == 0 ? 0.55f : 1f;
                D.Img("Mini/tray3", 0f, _ty + dy, 1000f, 280f);
                foreach (var q in Gears)
                {
                    if (q.Peg != null || q == _drag) continue;
                    if (Stage == 1) D.Glow(q.X, q.Y, 65f, 130f, C(ColorOf(q.Teeth), 0.16f + 0.14f * pulse));
                    DrawGear("g", q.Teeth, q.X, q.Y + dy, q.Scale, q.Angle);
                }
                D.Restore();
            }
            if (_slide > 0f && _dev < 1f) DrawCrown(_ty + (1f - Ease(_slide)) * 330f + Ease(_dev) * 330f);
            if (_dev > 0f) DrawMeter(_ty - 66f + (1f - Ease(_dev)) * 470f);
            if (Stage == 0) DrawBroken(pulse);
            DrawSteps();
            if (_fly) DrawGear("gb", Broken.Teeth, _bx, _by, 1f, _ba);
            if (_drag == null) return;
            float dw = GearWidth(_drag.Teeth) * _x * _ps * _drag.Scale * 1.04f;
            D.Shadow(GearArt("g", _drag.Teeth), _drag.X, _drag.Y, dw, dw, 6f, 24f, 0.5f, _drag.Angle);
            D.Img(GearArt("g", _drag.Teeth), _drag.X, _drag.Y, dw, dw, _drag.Angle);
        }

        /// <summary>İlk adım: her şey kararır, yalnız kırık çark parlar.</summary>
        private void DrawBroken(float pulse)
        {
            D.Rect(-AreaWidth / 2f, -Height / 2f, AreaWidth, Height, C(0x0A0604, 0.6f));
            float x = Sx(Broken), y = Sy(Broken), r = Radius(Broken.Teeth) * _ps;
            D.Glow(x, y, r * 0.85f, r * 1.7f, C(0xFF4A3A, 0.45f + 0.4f * pulse));
            DrawGear("gs", Broken.Teeth, x, y, 1f, Broken.Angle);
            DrawGear("gb", Broken.Teeth, x + MathF.Sin(Clock * 47f) * 2.4f, y, 1f + 0.03f * pulse, Broken.Angle + MathF.Sin(Clock * 38f) * 0.02f);
            bool up = y - r - 96f > -Height / 2f + 110f;
            float ly = up ? y - r - 74f : y + r + 74f, s = up ? 1f : -1f;
            D.Box(x - 104f, ly - 34f, 208f, 72f, 20f, C(Black, 0.45f));
            D.Poly(C(0xD8483E), x - 20f, ly + s * 32f, x + 20f, ly + s * 32f, x, ly + s * 56f);
            D.Box(x - 104f, ly - 38f, 208f, 72f, 20f, C(0xD8483E));
            D.Text("KIRIK", x, ly - 1f, 42, C(White));
        }

        private void DrawSteps()
        {
            for (int i = 0; i < 4; i++)
            {
                float x = (i - 1.5f) * 246f, y = -Height / 2f + 48f;
                bool on = Stage == i, ok = Stage > i;
                D.Box(x - 115f, y - 33f, 230f, 70f, 35f, C(Black, 0.4f));
                D.Box(x - 115f, y - 36f, 230f, 70f, 35f, C(on ? GoldLight : ok ? Green : 0x3B332C));
                D.Disc(x - 78f, y - 1f, 25f, on ? C(OnGold) : C(Black, 0.3f));
                if (ok) Check(x - 78f, y - 1f, 1f, 7f);
                else D.Text((i + 1).ToString(), x - 78f, y, 34, C(on ? GoldLight : Muted), 0, false);
                D.Text(StepNames[i], x + 24f, y, 36, C(on ? OnGold : ok ? White : Muted), 0, false);
            }
        }

        private void DrawCrown(float y)
        {
            D.Img("Mini/wind_box", 0f, y, 1000f, 292f);
            // Güç göstergesinin ibresi
            D.Save();
            D.Translate(162f - 500f, y - 146f + 150f);
            D.Save();
            D.Rotate(Lerp(-3.5f, 0.36f, Power));
            D.Poly(C(0x2A1408), -14f, -7f, 80f, 0f, -14f, 7f);
            D.Restore();
            D.Disc(0f, 0f, 13f, C(0xD9A93A));
            D.Disc(-3f, -3f, 4f, C(0xFFF6D8));
            D.Restore();

            const float cx = 146f;
            float top = y - 60f;
            D.Img("Mini/crown_body", cx, top + 85f, 560f, 170f);
            for (int i = 0; i < 44; i++)
            {
                float a = i / 44f * Tau + _crown / 268f, c = MathF.Cos(a);
                if (c <= 0.05f) continue;
                float x = cx + MathF.Sin(a) * 272f, w = 20f * c;
                D.Rect(x - w / 2f, top + 22f, w, 108f, C(0x6A4710));
                D.Rect(x + w / 2f, top + 22f, w * 0.34f, 108f, C(0xFFE9A6));
            }
            D.Img("Mini/crown_shade", cx, top + 85f, 560f, 170f);
            if (Stage != 2) return;
            // İki yanda akan oklar: sağa sola çevir
            float t = Clock * 1.6f % 1f;
            for (int s = -1; s <= 1; s += 2)
            for (int i = 0; i < 2; i++)
            {
                float a = 0.35f + 0.65f * Clamp01(1f - MathF.Abs(t * 3f - i - 0.6f)), x = cx + s * (192f + i * 40f);
                D.Zig(22f, C(0x1A120D, 0.75f * a), x, top + 54f, x + s * 22f, top + 77f, x, top + 100f);
                D.Zig(11f, C(White, a), x, top + 54f, x + s * 22f, top + 77f, x, top + 100f);
            }
        }

        /// <summary>Ayar cihazı: çizgi eğikse saat ileri ya da geri gidiyor demek. Kırmızıdan sarıya, sonra yeşile döner.</summary>
        private void DrawMeter(float y0)
        {
            D.Save();
            D.Translate(0f, y0);
            D.Img("Mini/tg_box", 0f, 0f, 1000f, 430f);
            float err = Lever - Target, ae = MathF.Abs(err);
            bool good = Stage == 4 || _pause > 0f || ae < 0.055f;
            int col = good ? 0x7CFFB0 : ae < 0.2f ? 0xF5E27A : 0xFF8E7A;
            D.Rect(-444f, -53f, 888f, 4f, C(0x7CFFB0, good ? 0.3f : 0.12f));
            int n = _dots.Count;
            float last = n > 0 ? _dots[n - 1] : 0f;
            for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < n; i++)
            {
                float y = ((_dots[i] - last + side * 24f + 109f) % 218f + 218f) % 218f - 109f;
                D.Disc(424f - (n - 1 - i) * 11.6f, -52f + y, 5.4f, C(col, Clamp01((109f - MathF.Abs(y)) / 9f)));
            }
            int sec = Stage == 4 || _pause > 0f ? 0 : (int)MathF.Round(err * 60f);
            D.Rect(-436f, -154f, 290f, 60f, C(0x08140F, 0.82f));
            D.Text((sec > 0 ? "+" : sec < 0 ? "−" : "") + Math.Abs(sec) + " sn/gün", -424f, -123f, 42, C(col), -1, false, 270f);
            for (int i = 0; i < 2; i++)
            {
                D.Disc(382f + i * 40f, -124f, 15f, C(0x1C4A35));
                if (i < Rounds) D.Disc(382f + i * 40f, -124f, 11f, C(0x7CFFB0));
            }
            if (_lock > 0f && _pause <= 0f && Stage == 3) D.Rect(-444f, 45f, 888f * MathF.Min(1f, _lock), 12f, C(0x7CFFB0, 0.6f));
            D.Img("Mini/tg_knob", Lever * Travel, 142f, 124f, 128f);
            D.Restore();
        }

        protected override void Over()
        {
            if (Stage == 0) Hand(Sx(Broken) + 10f, Sy(Broken) + 14f, Clock % 0.9f < 0.45f);
            else if (Stage == 1 && !_press && _idle > 4f)
            {
                // Uzun süre durursa el bir çarkı yuvasına götürür
                var q = Gears.Find(g => g.Peg == null);
                if (q == null) return;
                var p = Pegs.Find(w => w.Teeth == q.Teeth);
                float t = Clock % 1.9f, m = Smooth((t - 0.35f) / 0.95f);
                float x = Lerp(SlotX(q.Slot), Sx(p), m), y = Lerp(_ty - 14f, Sy(p), m);
                if (t > 0.35f) DrawGear("g", q.Teeth, x, y, Lerp(_traySize, 1f, m), p.Angle, 0.55f);
                Hand(x, y, t > 0.25f && t < 1.5f);
            }
            else if (Stage == 2 && _slide >= 1f && !_press && (Power < 0.05f || _idle > 2f))
                Hand(146f + MathF.Sin(Clock * 4.5f) * 170f, _ty + 34f, true);
            else if (Stage == 3 && _dev >= 1f && !_press && Rounds == 0 && Lever == 0f) Hand(MathF.Sin(Clock * 2.4f) * 200f, _ty + 80f, true);
        }
    }
}
