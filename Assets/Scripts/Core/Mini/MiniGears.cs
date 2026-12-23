using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Kulenin makinesini kurma: üç çark doğru mile takılır (dişler birbirini tutsun), sonra kol çevrilir; makine döner,
    /// kadranın ibreleri yürür ve çan çalar.
    /// </summary>
    public sealed class MiniGears : MiniPlay
    {
        private static readonly int[] Teeth = { 20, 14, 9 };

        private sealed class Gear
        {
            public int Index;
            public float X, Y, HomeX, HomeY;
            public int Axle = -1;
            public bool Held;
        }

        private readonly TowerState _t;
        private readonly List<Gear> _gears = new List<Gear>();
        private Gear _held;
        private float _crank;       // kolun açısı
        private float _energy;      // çevirdikçe dolar (0-1)
        private float _spin;        // makinenin dönüşü
        private bool _cranking;
        private float _lastAngle;
        private float _won;
        private float _bell;

        public MiniGears(TowerState tower, int seed) : base(seed)
        {
            _t = tower;
            Limit = 1e9f;
            for (int i = 0; i < 3; i++) _gears.Add(new Gear { Index = i });
            Hint = "Çarkları millere tak: her çark tek bir mile uyar.";
            Status = "Çarkı tut, mile sürükle";
        }

        private float BoardY => -Height * 0.1f;
        private const float K = 1.08f;
        private float AxleX(int i) => ((float)TowerMovement.AxleX[i] - 84f) * K;
        private float AxleY(int i) => BoardY - ((float)TowerMovement.AxleY[i] - 28f) * K;
        private float R(int i) => (float)TowerMovement.Radii[i] * K;
        private float CrankX => 360f;
        private float CrankY => BoardY + 300f;
        private bool AllSet => _gears.TrueForAll(g => g.Axle >= 0);

        public MiniVec GearPos(int i) => new MiniVec(_gears[i].X, _gears[i].Y);
        public MiniVec AxlePos(int i) => new MiniVec(AxleX(i), AxleY(i));
        public MiniVec CrankPos => new MiniVec(CrankX, CrankY);
        public bool Assembled => AllSet;

        protected override void Layout()
        {
            float y = Height / 2f - 170f;
            float[] xs = { -300f, 70f, 330f };
            int[] order = { 1, 0, 2 }; // rafta karışık durur
            for (int i = 0; i < 3; i++)
            {
                var g = _gears[order[i]];
                g.HomeX = xs[i];
                g.HomeY = y;
                if (g.Axle < 0 && !g.Held) { g.X = g.HomeX; g.Y = g.HomeY; }
            }
        }

        /// <summary>Rafta duran çark küçük görünür.</summary>
        private float ScaleOf(Gear g)
        {
            if (g.Axle >= 0 || g.Held) return 1f;
            return 118f / R(g.Index) * (g.Index == 0 ? 1.15f : g.Index == 1 ? 0.95f : 0.7f);
        }

        protected override void Down(MiniVec p)
        {
            if (AllSet)
            {
                if (MiniVec.Dist(p.X, p.Y, CrankX, CrankY) < 230f)
                {
                    _cranking = true;
                    _lastAngle = MathF.Atan2(p.Y - CrankY, p.X - CrankX);
                }
                return;
            }
            Gear best = null;
            float bd = 1e9f;
            foreach (var g in _gears)
            {
                if (g.Axle >= 0) continue;
                float dist = MiniVec.Dist(p.X, p.Y, g.X, g.Y);
                if (dist < 160f && dist < bd) { best = g; bd = dist; }
            }
            if (best == null) return;
            _held = best;
            best.Held = true;
            Play(MiniSfx.Pop, 0.9f, 0.5f);
        }

        protected override void Move(MiniVec p, MiniVec d)
        {
            if (_held != null)
            {
                _held.X = p.X;
                _held.Y = p.Y;
                return;
            }
            if (!_cranking || _won > 0f) return;
            float a = MathF.Atan2(p.Y - CrankY, p.X - CrankX), turn = Turn(_lastAngle, a);
            _lastAngle = a;
            if (turn <= 0f) return; // saat yönünde
            int before = (int)(_crank / 0.5f);
            _crank += turn;
            _spin += turn * 0.4f;
            _energy = MathF.Min(1f, _energy + turn / (Tau * 2.6f));
            if ((int)(_crank / 0.5f) != before) Play(MiniSfx.Tick, 0.8f + _energy * 0.5f, 0.6f);
        }

        protected override void Up(MiniVec p)
        {
            _cranking = false;
            var g = _held;
            if (g == null) return;
            _held = null;
            g.Held = false;
            int axle = -1;
            for (int i = 0; i < 3; i++)
                if (MiniVec.Dist(g.X, g.Y, AxleX(i), AxleY(i)) < 120f && !_gears.Exists(q => q.Axle == i)) axle = i;
            if (axle < 0) return;
            if (TowerMovement.Fits[axle] != g.Index)
            {
                Wrong(R(g.Index) > R(axle) ? "Bu mile büyük geldi, dişler sıkışıyor." : "Bu mile küçük geldi, dişler değmiyor.", 12f);
                return;
            }
            g.Axle = axle;
            g.X = AxleX(axle);
            g.Y = AxleY(axle);
            Play(MiniSfx.Ding, 0.9f + axle * 0.15f);
            Burst(g.X, g.Y, 12, 300f, 9f, 0xFFE48A, 0xFFFFFF);
            Status = AllSet ? "Şimdi kolu saat yönünde çevir" : "Oturdu! Sıradaki";
            if (AllSet) Hint = "Kolu saat yönünde çevir: makine çalışsın.";
        }

        protected override void Tick(float dt)
        {
            foreach (var g in _gears)
                if (g.Axle < 0 && !g.Held)
                {
                    g.X += (g.HomeX - g.X) * Rate(12f, dt);
                    g.Y += (g.HomeY - g.Y) * Rate(12f, dt);
                }
            int set = 0;
            foreach (var g in _gears) if (g.Axle >= 0) set++;
            Progress = set * 0.2f + _energy * 0.4f;
            if (_won <= 0f && _energy >= 1f)
            {
                _won = 0.001f;
                Play(MiniSfx.Fanfare);
                Twinkle(0f, BoardY, 16, 380f);
                Status = "Makine çalışıyor!";
            }
            if (_won > 0f)
            {
                _won += dt;
                _spin += dt * 1.3f;
                _bell = MathF.Sin(_won * 5f) * 0.35f;
                if ((int)(_won * 1.6f) != (int)((_won - dt) * 1.6f)) Play(MiniSfx.Ding, 0.6f, 0.8f);
                if (_won > 3f) Finish(1.0, "Üç çark da tıkır tıkır dönüyor.");
            }
        }

        protected override void Draw()
        {
            float h = Height, top = -h / 2f;
            // Kulenin içi: taş duvar ve ahşap kiriş
            D.Rect(-512f, top, 1024f, h, C(0x5A4A3E), C(0x3A2E27));
            for (int r = 0; r * 74f < h; r++)
                for (int i = -1; i < 7; i++)
                    D.Box(-512f + i * 170f + (r % 2) * 85f, top + r * 74f, 164f, 68f, 8f, C((r * 3 + i) % 4 == 0 ? 0x6E5B4C : 0x64533F, 0.55f));
            // Yuvarlak pencereden şehir
            D.Disc(-330f, top + 170f, 110f, C(0x2E241D));
            D.Disc(-330f, top + 170f, 96f, C(0x9AD0EC));
            D.Disc(-360f, top + 200f, 26f, C(0xFFFFFF, 0.7f));
            D.Disc(-326f, top + 196f, 32f, C(0xFFFFFF, 0.7f));
            D.Rect(-334f, top + 74f, 8f, 192f, C(0x2E241D));
            D.Rect(-426f, top + 166f, 192f, 8f, C(0x2E241D));
            // Çan
            D.Rect(120f, top + 40f, 330f, 22f, C(0x7A5232), C(0x54361F));
            D.Save();
            D.Translate(285f, top + 58f);
            D.Rotate(_bell);
            TowerArt.Bell(D, 0f, 0f, 1.35f);
            D.Restore();

            // Makine çerçevesi
            float by = BoardY;
            D.Box(-452f, by - 330f, 904f, 740f, 30f, C(0x2C231D));
            D.Box(-438f, by - 316f, 876f, 712f, 22f, C(0x4B5A5E));
            D.Box(-438f, by - 316f, 876f, 712f, 22f, C(0x000000, 0.12f));
            for (int i = 0; i < 4; i++) D.Disc(i % 2 == 0 ? -408f : 408f, by + (i < 2 ? -286f : 366f), 14f, C(0xB9C0C2));
            // Kadran (arkadan görünen küçük saat)
            float dx = -290f, dy = by - 170f;
            float minute = _spin * 6f % 60f, hour = 9f + _spin * 0.1f;
            TowerArt.Dial(D, dx, dy, 104f, _t.Choice(TowerPart.Kadran), _t.Choice(TowerPart.Ibre), _t.Choice(TowerPart.Susleme), hour, minute, true);

            for (int i = 0; i < 3; i++)
            {
                float x = AxleX(i), y = AxleY(i);
                bool set = _gears.Exists(g => g.Axle == i);
                if (!set)
                {
                    // Yerin izi: çarkın büyüklüğünü sezdirir
                    D.Ring(x, y, R(i) * 0.98f, R(i) * 0.98f, 5f, C(0xE9DFC8, 0.32f + 0.12f * MathF.Sin(Clock * 3f + i)));
                    D.Disc(x, y, 24f, C(0x2A3336));
                    D.Disc(x, y, 17f, C(0xC9D0D2));
                }
            }
            foreach (var g in _gears) if (g.Axle >= 0) DrawGear(g);
            for (int i = 0; i < 3; i++) if (_gears.Exists(g => g.Axle == i)) { D.Disc(AxleX(i), AxleY(i), 17f, C(0xE9EDEE)); D.Disc(AxleX(i), AxleY(i), 8f, C(0x59666A)); }

            // Kol
            float a = AllSet ? 1f : 0.35f;
            D.Alpha = a;
            D.Disc(CrankX, CrankY, 40f, C(0x2A3336));
            D.Save();
            D.Translate(CrankX, CrankY);
            D.Rotate(_crank - 1.2f);
            D.Box(-14f, -14f, 128f, 28f, 14f, C(0x8E979A));
            D.Box(-10f, -10f, 118f, 9f, 4f, C(0xDDE3E5, 0.7f));
            D.Disc(106f, 0f, 34f, C(0x6A2A22));
            D.Disc(98f, -8f, 18f, C(0xD2655A));
            D.Restore();
            D.Disc(CrankX, CrankY, 22f, C(0xB9C0C2));
            if (AllSet && _won <= 0f)
            {
                D.Arc(CrankX, CrankY, 156f, 14f, -MathF.PI / 2f, -MathF.PI / 2f + Tau * _energy, C(Gold), true);
                if (_energy <= 0f)
                {
                    float q = Clock * 2f % Tau;
                    Hand(CrankX + MathF.Cos(q) * 120f, CrankY + MathF.Sin(q) * 120f, true);
                }
            }
            D.Alpha = 1f;

            // Raf
            float sy = h / 2f - 60f;
            D.Rect(-512f, sy, 1024f, 26f, C(0x9A6A3E), C(0x6E4724));
            D.Rect(-512f, sy + 26f, 1024f, 60f, C(0x000000, 0.25f));
            foreach (var g in _gears) if (g.Axle < 0 && !g.Held) DrawGear(g);
        }

        protected override void Over()
        {
            if (_held != null) DrawGear(_held);
            if (!Used)
            {
                var g = _gears[0];
                float t = Smooth((Clock * 0.45f) % 1f);
                Hand(Lerp(g.HomeX, AxleX(0), t), Lerp(g.HomeY, AxleY(0), t), true);
            }
        }

        private void DrawGear(Gear g)
        {
            float k = ScaleOf(g), r = R(g.Index) * k;
            float rot = g.Axle >= 0 ? _spin * (float)TowerMovement.Ratio(g.Index) + (g.Index == 1 ? 0.08f : 0f) : 0f;
            D.Disc(g.X + 8f, g.Y + 12f, r * 0.96f, C(0x000000, g.Held ? 0.18f : 0.28f));
            MiniCast.Gear(D, g.X, g.Y, r, Teeth[g.Index], rot, _t.cast != null && g.Index < _t.cast.Length ? Math.Max(1, _t.cast[g.Index]) : 3);
        }
    }
}
