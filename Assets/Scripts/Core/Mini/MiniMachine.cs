using System;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Kulenin içi: kadran arkadan görünür, demir çerçevede üç boş mil var. Yerdeki üç çark millere takılır; büyüğü sığmazsa
    /// geri düşer, küçüğü değmezse çevirmez (yanlışı geri alınır). Hepsi diş dişe gelince taş ağırlık ipe asılır, sarkaç
    /// takılıp itilir: makine tıklar, ibreler yürür, kadran aydınlanır.
    /// </summary>
    public sealed class MiniMachine : MiniPlay
    {
        public enum Stage { Gears, Weight, Bob, Push, Run }

        private sealed class Gear
        {
            public string Art;
            public float X, Y, R, HomeX, HomeY;
            public int Axle = -1;      // takıldığı mil
            public float Flash;
        }

        // Odanın ölçüleri (çizimdeki yerler, 1020x1900)
        private const float DialX = 510f, DialY = 480f, DialR = 228f, FloorY = 1604f, HookX = 172f, HookY = 1300f, PivotX = 510f, PivotY = 1306f, Rod = 270f, Mesh = 11f;
        private static readonly float[] AxleX = { 440f, 676f, 621f }, AxleY = { 1074f, 1116f, 912f };
        /// <summary>Sabit çarklar: ipin sarıldığı tambur ve kadran milinin çarkı.</summary>
        private static readonly float[] FixX = { 245f, 510f }, FixY = { 1165f, 835f }, FixR = { 109f, 58f };

        private readonly TowerState _t;
        private readonly Gear[] _gears;
        private Gear _held;
        private bool _carry;             // ağırlık ya da topuz elde
        private MiniVec _item;
        private float _angle, _speed, _run, _turn, _beat, _drop, _itemIn;
        private int _wrong, _ticks;
        private bool _pulling;

        public Stage Now { get; private set; }
        public int Mistakes => _wrong;

        public MiniMachine(TowerState tower, int seed) : base(seed)
        {
            _t = tower;
            Limit = 1e9f;
            Hint = "Çarklar diş dişe gelsin";
            var home = new[] { 210f, 520f, 800f };
            Shuffle(home);
            _gears = new[] { New("g22", 106f, home[0]), New("g28", 134f, home[1]), New("g16", 77f, home[2]) };
            Gear New(string art, float r, float x) => new Gear { Art = "Mini/" + art, R = r, X = x, Y = FloorY, HomeX = x, HomeY = FloorY };
        }

        // Oda ekrana sığacak kadar uzaktan görünür
        private float K => MathF.Min(1f, Height / 1570f);
        private MiniVec Room(MiniVec p) => new MiniVec(p.X / K + 510f, p.Y / K + 960f);
        private MiniVec View(float x, float y) => new MiniVec((x - 510f) * K, (y - 960f) * K);

        public MiniVec GearPos(int i) => View(_gears[i].X, _gears[i].Y);
        public MiniVec AxlePos(int i) => View(AxleX[i], AxleY[i]);
        public MiniVec ItemPos => View(_item.X, _item.Y);
        public MiniVec ItemGoal => Now == Stage.Weight ? View(HookX, HookY + 90f) : View(PivotX, PivotY + Rod);
        public MiniVec BobPos => View(PivotX + MathF.Sin(_angle) * Rod, PivotY + MathF.Cos(_angle) * Rod);

        protected override void Down(MiniVec at)
        {
            var p = Room(at);
            switch (Now)
            {
                case Stage.Gears:
                    float best = 1e9f;
                    foreach (var g in _gears)
                    {
                        float d = MiniVec.Dist(p.X, p.Y, g.X, g.Y) - g.R;
                        if (d > 26f || d >= best) continue;
                        best = d;
                        _held = g;
                    }
                    if (_held == null) return;
                    _held.Axle = -1;
                    Play(MiniSfx.Pop, 1.1f, 0.5f);
                    break;
                case Stage.Weight:
                case Stage.Bob:
                    if (_itemIn >= 1f && MathF.Abs(p.X - _item.X) < 130f && MathF.Abs(p.Y - _item.Y) < 170f) { _carry = true; Play(MiniSfx.Pop, 0.9f, 0.5f); }
                    break;
                case Stage.Push:
                    if (MiniVec.Dist(at, BobPos) < 170f) _pulling = true;
                    break;
            }
        }

        protected override void Move(MiniVec at, MiniVec d)
        {
            if (_held != null) { _held.X += d.X / K; _held.Y += d.Y / K; }
            else if (_carry) _item = new MiniVec(_item.X + d.X / K, _item.Y + d.Y / K);
            else if (_pulling)
            {
                var p = Room(at);
                _angle = Clamp(MathF.Atan2(p.X - PivotX, MathF.Max(80f, p.Y - PivotY)), -0.62f, 0.62f);
            }
        }

        protected override void Up(MiniVec at)
        {
            if (_held != null) DropGear();
            else if (_carry) DropItem();
            else if (_pulling)
            {
                _pulling = false;
                if (MathF.Abs(_angle) < 0.14f) { Status = "Biraz daha yana çek, bırak"; return; }
                _speed = 0f;
                Now = Stage.Run;
                Hint = "";
                Status = "Saat yürüyor!";
                Play(MiniSfx.Whoosh, 0.8f, 0.5f);
            }
        }

        private void DropGear()
        {
            var g = _held;
            _held = null;
            int k = -1;
            float best = 110f;
            for (int i = 0; i < 3; i++)
            {
                float d = MiniVec.Dist(g.X, g.Y, AxleX[i], AxleY[i]);
                bool taken = false;
                foreach (var o in _gears) if (o != g && o.Axle == i) taken = true;
                if (taken || d >= best) continue;
                best = d;
                k = i;
            }
            if (k < 0) return;
            // Komşularına çarpıyor mu?
            for (int i = 0; i < 2 + _gears.Length; i++)
            {
                float x, y, r;
                if (i < 2) { x = FixX[i]; y = FixY[i]; r = FixR[i]; }
                else
                {
                    var o = _gears[i - 2];
                    if (o == g || o.Axle < 0) continue;
                    x = AxleX[o.Axle];
                    y = AxleY[o.Axle];
                    r = o.R;
                }
                if (MiniVec.Dist(AxleX[k], AxleY[k], x, y) >= g.R + r - Mesh) continue;
                _wrong++;
                Wrong("Sığmadı, dişler çarpışıyor", 10f);
                return;
            }
            g.Axle = k;
            g.Flash = 1f;
            Play(MiniSfx.Thud, 1.2f, 0.7f);
            bool tight = Tight(g);
            int on = 0;
            foreach (var o in _gears) if (o.Axle >= 0) on++;
            if (Ready())
            {
                Now = Stage.Weight;
                Hint = "Taş ağırlığı ipe as";
                Status = "Dişler tuttu!";
                Play(MiniSfx.Ding, 1.1f, 0.7f);
                foreach (var o in _gears) { o.Flash = 1f; var v = View(AxleX[o.Axle], AxleY[o.Axle]); Twinkle(v.X, v.Y, 5, 70f); }
                Item(700f, FloorY - 20f);
                return;
            }
            if (!tight) { _wrong++; Status = "Dişler değmiyor, boşa döner"; Play(MiniSfx.Boing, 1f, 0.4f); }
            else Status = "";
        }

        private static readonly int[] Fits = { 0, 1, 2 }; // i. mile hangi çark uyar

        /// <summary>Bu çark komşu millerdekilere (doğru boydaysa) değer mi?</summary>
        private bool Tight(Gear g) => _gears[Fits[g.Axle]] == g;

        private bool Ready()
        {
            for (int i = 0; i < 3; i++) if (_gears[Fits[i]].Axle != i) return false;
            return true;
        }

        private void Item(float x, float y)
        {
            _item = new MiniVec(x, y);
            _itemIn = 0f;
        }

        private void DropItem()
        {
            _carry = false;
            float gx = Now == Stage.Weight ? HookX : PivotX, gy = Now == Stage.Weight ? HookY + 90f : PivotY + Rod;
            if (MiniVec.Dist(_item.X, _item.Y, gx, gy) > 170f) return;
            Play(MiniSfx.Thud, 0.9f, 0.9f);
            var v = View(gx, gy);
            Twinkle(v.X, v.Y, 8, 80f);
            if (Now == Stage.Weight)
            {
                Now = Stage.Bob;
                Hint = "Sarkacın topuzunu tak";
                Status = "";
                _drop = 1f;
                Item(780f, FloorY);
                return;
            }
            Now = Stage.Push;
            Hint = "Sarkacı yana çek, bırak";
            Status = "";
        }

        protected override void Tick(float dt)
        {
            Progress = Now == Stage.Gears ? 0f : ((int)Now) / 4f;
            _drop = MathF.Max(0f, _drop - dt * 2f);
            _itemIn = MathF.Min(1f, _itemIn + dt * 2.2f);
            foreach (var g in _gears)
            {
                g.Flash = MathF.Max(0f, g.Flash - dt * 2f);
                if (g == _held) continue;
                float x = g.Axle >= 0 ? AxleX[g.Axle] : g.HomeX, y = g.Axle >= 0 ? AxleY[g.Axle] : g.HomeY;
                g.X = Lerp(g.X, x, Rate(15f, dt));
                g.Y = Lerp(g.Y, y, Rate(15f, dt));
            }
            if (Now == Stage.Weight || Now == Stage.Bob)
            {
                if (_carry) return;
                float hx = Now == Stage.Weight ? 700f : 780f;
                _item = new MiniVec(Lerp(_item.X, hx, Rate(10f, dt)), Lerp(_item.Y, FloorY - (Now == Stage.Weight ? 20f : 0f), Rate(10f, dt)));
            }
            if (Now == Stage.Push && !_pulling) _angle = Lerp(_angle, 0f, Rate(3f, dt));
            if (Now != Stage.Run) { _turn += dt * 0.05f * (Now == Stage.Gears ? 0f : 1f); return; }
            _run += dt;
            // Gerçek sarkaç gibi; genliği yerleşik bir değere oturur
            float before = _angle;
            _speed += -MathF.Sin(_angle) * 26f * dt;
            _angle += _speed * dt;
            if (before < 0f != _angle < 0f)
            {
                float want = 0.3f * MathF.Sqrt(26f);
                _speed = MathF.Sign(_speed) * Lerp(MathF.Abs(_speed), want, 0.5f);
                _ticks++;
                Play(MiniSfx.Tick, _ticks % 2 == 0 ? 0.7f : 0.85f, 1f);
                _beat = 1f;
            }
            _beat = MathF.Max(0f, _beat - dt * 4.5f);
            _turn += dt * (0.25f + 3f * _beat);
            if (_run > 1.6f && _run - dt <= 1.6f) { Play(MiniSfx.Fanfare, 1.05f, 0.7f); var v = View(DialX, DialY); Twinkle(v.X, v.Y, 20, 230f); }
            if (_run > 4.2f) Finish(_wrong <= 1 ? 1.0 : _wrong <= 3 ? 0.78 : 0.45, _wrong == 0 ? "Çarkları ilk seferde dizdin!" : "Makine çalışıyor.");
        }

        // ------------------------------------------------------------------

        protected override void Draw()
        {
            float k = K, on = Smooth(Clamp01(_run / 1.6f));
            D.Save();
            D.Scale(k, k);
            D.Translate(-510f, -960f);
            float side = (512f / k) - 510f;
            if (side > 1f)
            {
                // Duvar iki yanda sürer
                float u = side / 1020f;
                D.Part("Kule/room", u, 0f, 0f, 1f, -side, 0f, side + 1f, 1900f);
                D.Part("Kule/room", 1f, 0f, 1f - u, 1f, 1019f, 0f, side + 1f, 1900f);
            }
            D.Part("Kule/room", 0f, 0f, 1f, 1f, 0f, 0f, 1020f, 1900f);
            D.Rect(-side, 1896f, 1020f + side * 2f, 60f, C(0x4E2E16));

            // Kadran arkadan: aynadaki gibi
            float minute = 180f * (1f - Ease(_run / 3f));
            D.Save();
            D.Translate(DialX, DialY);
            D.Scale(-1f, 1f);
            TowerArt.Dial(D, _t.choice, 0f, 0f, DialR, 10.15f - minute / 60f, 9f - minute, TowerArt.Mix(0x7C7264, 0xFFF6DC, on));
            D.Restore();
            D.Glow(DialX, DialY, 60f, DialR, C(0xFFE9B0, 0.12f + 0.25f * on));
            D.Glow(DialX, DialY, DialR, DialR * 1.8f, C(0xFFD98A, 0.10f + 0.25f * on));
            if (on > 0f)
                for (int i = 0; i < 3; i++)
                {
                    float x = DialX - 150f + i * 150f;
                    D.Poly(C(0xFFE9B0, 0.10f * on), x - 40f, DialY, x + 40f, DialY, x + 150f + (i - 1) * 190f, 1760f, x - 150f + (i - 1) * 190f, 1760f);
                }

            // Kadrana giden mil
            Bar(DialX - 9f, DialY, 18f, FixY[1] - DialY);
            D.Disc(DialX, DialY, 26f, C(0x22292E));
            D.Disc(DialX, DialY - 2f, 20f, C(0xD9A93A));

            Drum();
            Wheel("Mini/g16", FixX[1], FixY[1], FixR[1], -Angle(1), 0f, false);
            for (int i = 0; i < 3; i++) Axle(AxleX[i], AxleY[i]);
            Pendulum();
            foreach (var g in _gears) if (g != _held) Wheel(g.Art, g.X, g.Y, g.R, g.Axle >= 0 ? GearTurn(g) : 0.2f, g.Flash, g.Axle < 0);
            if (Now == Stage.Weight || Now == Stage.Bob) Loose();
            if (_held != null) Wheel(_held.Art, _held.X, _held.Y, _held.R * 1.05f, 0.2f, 0f, true);
            D.Restore();
        }

        private float Angle(int fix) => _turn * (fix == 0 ? 1f : FixR[0] / FixR[1]);

        /// <summary>Takılı çarkın açısı: tamburdan başlayarak yönler sırayla değişir.</summary>
        private float GearTurn(Gear g)
        {
            float dir = g.Axle == 1 ? 1f : -1f;
            return Now == Stage.Gears ? 0f : dir * _turn * FixR[0] / g.R;
        }

        private void Bar(float x, float y, float w, float h)
        {
            D.Rect(x + 5f, y, w, h, C(0x000000, 0.3f));
            D.Rect(x, y, w, h, C(0x3A4248));
            D.Rect(x + 3f, y, w * 0.35f, h, C(0xA9B6BF));
        }

        private void Wheel(string art, float x, float y, float r, float rot, float flash, bool loose)
        {
            // Çizimde diş çemberinin yarıçapı 4 x diş sayısı; resim çevresinde 16 pay var
            int teeth = art == "Mini/g28" ? 28 : art == "Mini/g22" ? 22 : 16;
            float size = r * 2f * ((teeth * 8f + 32f) / (teeth * 8f));
            D.Shadow(art, x, y, size, size, loose ? 10f : 6f, loose ? 20f : 12f, loose ? 0.5f : 0.4f, rot);
            D.Img(art, x, y, size, size, rot);
            if (flash > 0f) D.Ring(x, y, r + 10f, r + 10f, 9f * flash + 1f, C(GoldLight, flash));
        }

        private void Axle(float x, float y)
        {
            D.Disc(x + 3f, y + 6f, 25f, C(0x000000, 0.35f));
            D.Disc(x, y, 24f, C(0x22292E));
            D.Disc(x, y - 1f, 20f, C(0x7E8F98));
            D.Disc(x, y - 2f, 10f, C(0xE3E9EE));
        }

        private void Drum()
        {
            float r = FixR[0], rot = Angle(0), size = r * 2f * 304f / 272f, end = (int)Now > (int)Stage.Weight ? HookY + 18f * MathF.Sin(_drop * 9f) * _drop : HookY + MathF.Sin(Clock * 1.7f) * 3f;
            D.Rect(HookX - 5f, FixY[0], 12f, end - FixY[0], C(0x000000, 0.25f));
            D.Rect(HookX - 5f, FixY[0], 10f, end - FixY[0], C(0x8A6A3A));
            for (float y = FixY[0] + 6f; y < end; y += 14f) D.Zig(3f, C(0xD9BC84), HookX - 4f, y + 5f, HookX + 4f, y);
            D.Shadow("Mini/mv_barrel", FixX[0], FixY[0], size, size, 6f, 12f, 0.4f);
            D.Img("Mini/mv_barrel", FixX[0], FixY[0], size, size, rot);
            if ((int)Now > (int)Stage.Weight) Stone(HookX, end - 6f, 1f);
            else
            {
                D.Arc(HookX, end + 14f, 15f, 8f, -1.4f, 3.2f, C(0x3A4248), true);
                if (Now == Stage.Weight) D.Glow(HookX, end + 60f, 20f, 100f + 14f * MathF.Sin(Clock * 5f), C(GoldLight, 0.4f));
            }
        }

        private void Stone(float x, float top, float s) => D.Img("Kule/weight", x, top, 128f * s, 196f * s, 0f, 1f, 0.5f, 0.03f);

        private void Pendulum()
        {
            bool bob = (int)Now >= (int)Stage.Push;
            D.Save();
            D.Translate(PivotX, PivotY);
            D.Rotate(-_angle);
            D.Rect(-3f, 0f, 14f, Rod, C(0x000000, 0.25f));
            D.Rect(-7f, 0f, 14f, Rod, C(0xB8862A));
            D.Rect(-5f, 0f, 5f, Rod, C(0xFFE79A));
            if (bob) D.Img("Kule/bob", 0f, Rod, 210f, 210f);
            else D.Disc(0f, Rod, 12f, C(0x8A5E10));
            D.Restore();
            D.Disc(PivotX, PivotY, 20f, C(0x22292E));
            D.Disc(PivotX, PivotY - 2f, 14f, C(0xD9A93A));
            if (Now == Stage.Bob) D.Glow(PivotX, PivotY + Rod, 20f, 100f + 14f * MathF.Sin(Clock * 5f), C(GoldLight, 0.45f));
        }

        private void Loose()
        {
            float x = _item.X, y = _item.Y + 400f * (1f - Ease(_itemIn));
            if (Now == Stage.Weight) Stone(x, y - 100f, _carry ? 1.05f : 1f);
            else D.Img("Kule/bob", x, y, 210f, 210f);
        }

        protected override void Over()
        {
            if (Now != Stage.Push || _pulling) return;
            float t = Smooth(Clock * 0.7f % 1f);
            var b = View(PivotX + 170f * t, PivotY + Rod - 20f * t);
            Hand(b.X, b.Y, true);
        }
    }
}
