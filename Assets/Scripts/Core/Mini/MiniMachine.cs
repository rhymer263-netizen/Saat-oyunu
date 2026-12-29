using System;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Kulenin içi: kadran arkadan görünür, demir çerçevede dört boş mil var. Yerdeki beş çarktan dördü millere takılır (biri
    /// fazladır): büyüğü sığmaz geri düşer, küçüğü değmez boşa döner. Sonra taş ağırlık ipe asılır, kol çevrilip yukarı kurulur,
    /// sarkaç takılıp itilir ve topuzu kaydırılarak saat ayarlanır (yukarısı hızlandırır, aşağısı yavaşlatır; yerdeki ayar saatinin
    /// ibresi yeşilde durmalı). Sonunda makine yürür, kadran aydınlanır, çekiç çana vurur.
    /// </summary>
    public sealed class MiniMachine : MiniPlay
    {
        public enum Stage { Gears, Weight, Wind, Bob, Push, Rate, Run }

        private sealed class Gear
        {
            public string Art;
            public int Teeth;
            public float X, Y, R, HomeX, HomeY;
            public int Axle = -1;      // takıldığı mil
            public float Flash;
        }

        // Odanın ölçüleri (çizimdeki yerler, 1020x1900)
        private const float DialX = 510f, DialY = 480f, DialR = 228f, FloorY = 1604f, HookX = 172f, HookY = 1300f, HookLow = 1486f, PivotX = 510f, PivotY = 1306f, Rod = 262f, RodRange = 58f, Mesh = 11f,
            Pitch = 4.8f, WindTurns = 18f, GreenZone = 9f, BellX = 798f, BellY = 1352f, GaugeX = 842f, GaugeY = 1712f;
        private static readonly float[] AxleX = { 440f, 676f, 621f, 772f }, AxleY = { 1074f, 1116f, 912f, 1282f };
        /// <summary>Sabit çarklar: ipin sarıldığı tambur ve kadran milinin çarkı.</summary>
        private static readonly float[] FixX = { 245f, 510f }, FixY = { 1165f, 835f }, FixR = { 109f, 58f };

        /// <summary>Millerin komşuları (0-3 mil, 4 tambur, 5 kadranın çarkı).</summary>
        private static readonly int[][] Next = { new[] { 4, 1 }, new[] { 0, 2, 3 }, new[] { 1, 5 }, new[] { 1 } };

        private readonly TowerState _t;
        private readonly Gear[] _gears;
        private Gear _held;
        private bool _carry;             // ağırlık ya da topuz elde
        private MiniVec _item;
        private float _angle, _speed, _run, _turn, _beat, _drop, _itemIn;
        private float _crank, _wound, _click, _grip;    // kol
        private float _len = Rod, _rate, _steady, _hammer;  // sarkacın boyu, ayar ibresi, çekiç
        private int _strikes;
        private int _wrong, _ticks;
        private bool _pulling, _cranking, _sliding;

        public Stage Now { get; private set; }
        public int Mistakes => _wrong;

        public MiniMachine(TowerState tower, int seed) : base(seed)
        {
            _t = tower;
            Limit = 1e9f;
            Hint = "Çarklar diş dişe gelsin, biri fazla";
            // Son çark (19 diş) fazladır; yerde karışık dizilirler
            _gears = new[] { New(22), New(28), New(16), New(12), New(19) };
            var order = new[] { 0, 1, 2, 3, 4 };
            Shuffle(order);
            float x = 40f;
            foreach (int i in order)
            {
                var g = _gears[i];
                x += g.R;
                g.X = g.HomeX = x;
                g.Y = g.HomeY = FloorY + (g.R < 80f ? 60f : 2f);
                x += g.R + 1f;
            }
            _len = Rod + (Chance(0.5f) ? 1f : -1f) * Rand(36f, RodRange - 6f);
            Gear New(int teeth) => new Gear { Art = "Mini/g" + teeth, Teeth = teeth, R = teeth * Pitch };
        }

        // Oda ekrana sığacak kadar uzaktan görünür
        private float K => MathF.Min(1f, Height / 1570f);
        private MiniVec Room(MiniVec p) => new MiniVec(p.X / K + 510f, p.Y / K + 960f);
        private MiniVec View(float x, float y) => new MiniVec((x - 510f) * K, (y - 960f) * K);

        public MiniVec GearPos(int i) => View(_gears[i].X, _gears[i].Y);
        public MiniVec AxlePos(int i) => View(AxleX[i], AxleY[i]);
        public MiniVec ItemPos => View(_item.X, _item.Y);
        public MiniVec ItemGoal => Now == Stage.Weight ? View(HookX, HookLow + 90f) : View(PivotX, PivotY + _len);
        public MiniVec BobPos => View(PivotX + MathF.Sin(_angle) * _len, PivotY + MathF.Cos(_angle) * _len);
        public MiniVec CrankPos => View(FixX[0], FixY[0]);
        /// <summary>Topuz doğru yerinden ne kadar uzakta (+: aşağıda), ekran biriminde.</summary>
        public float RateError => (_len - Rod) * K;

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
                case Stage.Wind:
                    if (MiniVec.Dist(p.X, p.Y, FixX[0], FixY[0]) > 290f) return;
                    _cranking = true;
                    _grip = MathF.Atan2(p.Y - FixY[0], p.X - FixX[0]);
                    break;
                case Stage.Push:
                    if (MiniVec.Dist(at, BobPos) < 170f) _pulling = true;
                    break;
                case Stage.Rate:
                    if (MathF.Abs(p.X - PivotX) < 230f && p.Y > PivotY + 40f) _sliding = true;
                    break;
            }
        }

        protected override void Move(MiniVec at, MiniVec d)
        {
            if (_held != null) { _held.X += d.X / K; _held.Y += d.Y / K; }
            else if (_carry) _item = new MiniVec(_item.X + d.X / K, _item.Y + d.Y / K);
            else if (_cranking)
            {
                var p = Room(at);
                float a = MathF.Atan2(p.Y - FixY[0], p.X - FixX[0]), turn = Clamp(Turn(_grip, a), -0.7f, 0.7f);
                _grip = a;
                _crank += turn;
                Wind(MathF.Abs(turn));
            }
            else if (_sliding) _len = Clamp(_len + d.Y / K, Rod - RodRange, Rod + RodRange);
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
                Now = Stage.Rate;
                Hint = "Topuzu kaydır, ibre yeşilde dursun";
                Status = _len > Rod ? "Saat geri kalıyor" : "Saat ileri gidiyor";
                Play(MiniSfx.Whoosh, 0.8f, 0.5f);
            }
            _cranking = _sliding = false;
        }

        /// <summary>Kol döndükçe ip tambura sarılır, taş yükselir; mandal her dişte tıklar.</summary>
        private void Wind(float turn)
        {
            _wound += turn;
            _click += turn;
            if (_click > 0.52f)
            {
                _click = 0f;
                Play(MiniSfx.Tick, 0.6f + 0.35f * Clamp01(_wound / WindTurns), 0.8f);
            }
            if (_wound < WindTurns) return;
            _wound = WindTurns;
            _cranking = false;
            Now = Stage.Bob;
            Hint = "Sarkacın topuzunu tak";
            Status = "Kuruldu!";
            _drop = 0.6f;
            Play(MiniSfx.Thud, 0.8f, 0.8f);
            Play(MiniSfx.Ding, 1f, 0.6f);
            var v = View(FixX[0], FixY[0]);
            Twinkle(v.X, v.Y, 8, 120f);
            Item(780f, FloorY);
        }

        private void DropGear()
        {
            var g = _held;
            _held = null;
            int k = -1;
            float best = 110f;
            for (int i = 0; i < AxleX.Length; i++)
            {
                float d = MiniVec.Dist(g.X, g.Y, AxleX[i], AxleY[i]);
                bool taken = false;
                foreach (var o in _gears) if (o != g && o.Axle == i) taken = true;
                if (taken || d >= best) continue;
                best = d;
                k = i;
            }
            if (k < 0) return;
            // Komşularına bakılır: çarpışırsa geri düşer, değmiyorsa boşa döner
            bool right = g == _gears[k], loose = false;
            foreach (int n in Next[k])
            {
                float x, y, r;
                if (n >= 4) { x = FixX[n - 4]; y = FixY[n - 4]; r = FixR[n - 4]; }
                else
                {
                    var o = On(n);
                    if (o == null) continue;
                    x = AxleX[n];
                    y = AxleY[n];
                    r = o.R;
                }
                float gap = MiniVec.Dist(AxleX[k], AxleY[k], x, y) - g.R - r;
                if (gap < -Mesh)
                {
                    if (!right) _wrong++;
                    Wrong("Sığmadı, dişler çarpışıyor", 10f);
                    return;
                }
                loose |= gap > Mesh;
            }
            g.Axle = k;
            g.Flash = 1f;
            Play(MiniSfx.Thud, 1.2f, 0.7f);
            bool ready = true;
            for (int i = 0; i < AxleX.Length; i++) ready &= On(i) == _gears[i];
            if (ready)
            {
                Now = Stage.Weight;
                Hint = "Taş ağırlığı ipe as";
                Status = "Dişler tuttu!";
                Play(MiniSfx.Ding, 1.1f, 0.7f);
                foreach (var o in _gears)
                {
                    if (o.Axle < 0) continue;
                    o.Flash = 1f;
                    var v = View(AxleX[o.Axle], AxleY[o.Axle]);
                    Twinkle(v.X, v.Y, 5, 70f);
                }
                Item(600f, FloorY - 20f);
                return;
            }
            if (loose && !right) _wrong++;
            Status = loose ? "Dişler değmiyor, boşa döner" : "";
            if (loose) Play(MiniSfx.Boing, 1f, 0.4f);
        }

        private Gear On(int axle)
        {
            foreach (var g in _gears) if (g.Axle == axle) return g;
            return null;
        }

        private void Item(float x, float y)
        {
            _item = new MiniVec(x, y);
            _itemIn = 0f;
        }

        private void DropItem()
        {
            _carry = false;
            float gx = Now == Stage.Weight ? HookX : PivotX, gy = Now == Stage.Weight ? HookLow + 90f : PivotY + _len;
            if (MiniVec.Dist(_item.X, _item.Y, gx, gy) > 170f) return;
            Play(MiniSfx.Thud, 0.9f, 0.9f);
            var v = View(gx, gy);
            Twinkle(v.X, v.Y, 8, 80f);
            if (Now == Stage.Weight)
            {
                Now = Stage.Wind;
                Hint = "Kolu çevir, ağırlığı yukarı kur";
                Status = "";
                _drop = 1f;
                return;
            }
            Now = Stage.Push;
            Hint = "Sarkacı yana çek, bırak";
            Status = "";
        }

        protected override void Tick(float dt)
        {
            Progress = Now == Stage.Gears ? 0f : Now == Stage.Wind ? (1f + _wound / WindTurns) / 6f : (int)Now / 6f;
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
                float hx = Now == Stage.Weight ? 600f : 780f;
                _item = new MiniVec(Lerp(_item.X, hx, Rate(10f, dt)), Lerp(_item.Y, FloorY - (Now == Stage.Weight ? 20f : 0f), Rate(10f, dt)));
            }
            if (Now == Stage.Push && !_pulling) _angle = Lerp(_angle, 0f, Rate(3f, dt));
            if ((int)Now < (int)Stage.Rate) return;
            Swing(dt);
            if (Now == Stage.Rate)
            {
                // Topuz yukarıdaysa sarkaç kısa, saat ileri gider
                _rate = Lerp(_rate, Clamp((Rod - _len) / RodRange, -1f, 1f), Rate(5f, dt));
                bool ok = MathF.Abs(_len - Rod) <= GreenZone;
                Status = ok ? "Tam vaktinde…" : _len > Rod ? "Saat geri kalıyor" : "Saat ileri gidiyor";
                _steady = ok && !_sliding ? _steady + dt : 0f;
                if (_steady < 0.9f) return;
                Now = Stage.Run;
                Hint = "";
                Status = "Saat yürüyor!";
                Play(MiniSfx.Ding, 1.2f, 0.7f);
                var g = View(GaugeX, GaugeY - 60f);
                Twinkle(g.X, g.Y, 10, 110f);
                return;
            }
            _run += dt;
            _len = Lerp(_len, Rod, Rate(3f, dt));
            _hammer = MathF.Max(0f, _hammer - dt * 2.4f);
            if (_run > 1.6f && _run - dt <= 1.6f) { Play(MiniSfx.Fanfare, 1.05f, 0.6f); var v = View(DialX, DialY); Twinkle(v.X, v.Y, 20, 230f); }
            // Çekiç üç kez vurur
            if (_strikes < 3 && _run > 2.2f + _strikes * 0.8f)
            {
                _strikes++;
                _hammer = 1f;
                Play(MiniSfx.Ding, 0.36f, 1f);
                var v = View(BellX, BellY + 70f);
                Twinkle(v.X, v.Y, 6, 80f);
            }
            if (_run > 5.4f) Finish(_wrong <= 1 ? 1.0 : _wrong <= 3 ? 0.78 : 0.45, _wrong == 0 ? "Çarkları ilk seferde dizdin!" : "Makine çalışıyor.");
        }

        /// <summary>Gerçek sarkaç gibi: boyu kısaldıkça hızlanır, genliği yerleşik bir değere oturur.</summary>
        private void Swing(float dt)
        {
            float before = _angle, pull = 26f * MathF.Pow(Rod / _len, 2.2f);
            _speed += -MathF.Sin(_angle) * pull * dt;
            _angle += _speed * dt;
            if (before < 0f != _angle < 0f)
            {
                float want = (_sliding ? 0.2f : 0.28f) * MathF.Sqrt(pull);
                _speed = MathF.Sign(_speed) * Lerp(MathF.Abs(_speed), want, 0.5f);
                _ticks++;
                Play(MiniSfx.Tick, _ticks % 2 == 0 ? 0.7f : 0.85f, 1f);
                _beat = 1f;
            }
            _beat = MathF.Max(0f, _beat - dt * 4.5f);
            _turn += dt * (0.25f + 3f * _beat);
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

            Plate();
            Chimes();
            Drum();
            Wheel("Mini/g12", 12, FixX[1], FixY[1], FixR[1], -Angle(1), 0f, false);
            for (int i = 0; i < AxleX.Length; i++) Axle(AxleX[i], AxleY[i]);
            Pendulum();
            if ((int)Now >= (int)Stage.Push) Gauge();
            foreach (var g in _gears) if (g != _held && (g.Axle >= 0 || Now == Stage.Gears)) Wheel(g.Art, g.Teeth, g.X, g.Y, g.R, g.Axle >= 0 ? GearTurn(g) : 0.2f, g.Flash, g.Axle < 0);
            if ((int)Now >= (int)Stage.Wind) Crank();
            if (Now == Stage.Weight || Now == Stage.Bob) Loose();
            if (_held != null) Wheel(_held.Art, _held.Teeth, _held.X, _held.Y, _held.R * 1.05f, 0.2f, 0f, true);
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

        private void Wheel(string art, int teeth, float x, float y, float r, float rot, float flash, bool loose)
        {
            // Çizimde diş çemberinin yarıçapı 4 x diş sayısı; resim çevresinde 16 pay var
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
            float r = FixR[0], rot = Angle(0) + _crank, size = r * 2f * 304f / 272f;
            float end = Lerp(HookLow, HookY, Clamp01(_wound / WindTurns)) + ((int)Now > (int)Stage.Weight ? 14f * MathF.Sin(_drop * 9f) * _drop : MathF.Sin(Clock * 1.7f) * 3f);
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

        /// <summary>Kurma kolu: tamburun göbeğinden çıkar, ucunda tahta topuz var.</summary>
        private void Crank()
        {
            float x = FixX[0], y = FixY[0];
            if (Now != Stage.Wind) return; // kurulunca kol çıkarılır
            D.Glow(x, y, 60f, 190f + 10f * MathF.Sin(Clock * 5f), C(GoldLight, _wound <= 0f ? 0.3f : 0.05f));
            D.Save();
            D.Translate(x, y);
            D.Rotate(_crank - 0.9f);
            D.Box(-18f, -13f, 176f, 40f, 16f, C(0x000000, 0.35f));
            D.Box(-22f, -20f, 180f, 40f, 18f, C(0x22292E));
            D.Box(-18f, -16f, 172f, 32f, 15f, C(0x8E99A2));
            D.Box(-14f, -14f, 164f, 10f, 5f, C(0xE3E9EE));
            D.Disc(0f, 0f, 26f, C(0x22292E));
            D.Disc(0f, 0f, 21f, C(0xD9A93A));
            D.Disc(144f, 6f, 36f, C(0x000000, 0.35f));
            D.Disc(140f, 0f, 35f, C(0x4C2A14));
            D.Disc(140f, 0f, 30f, C(0xB8683A));
            D.Disc(132f, -9f, 11f, C(0xE8A878));
            D.Restore();
            // Ne kadar kuruldu: tamburun çevresinde dolan yay
            D.Arc(x, y, 192f, 12f, -MathF.PI / 2f, MathF.PI * 1.5f, C(0x1A120C, 0.5f));
            if (_wound > 0f) D.Arc(x, y, 192f, 12f, -MathF.PI / 2f, -MathF.PI / 2f + Tau * _wound / WindTurns, C(GoldLight), true);
        }

        /// <summary>Çerçevedeki pirinç levha: kulenin adı.</summary>
        private void Plate()
        {
            string name = string.IsNullOrEmpty(_t.name) ? ClockTower.DefaultName : _t.name;
            D.Box(206f, 1285f, 252f, 46f, 8f, C(0x000000, 0.35f));
            D.Box(204f, 1282f, 252f, 46f, 8f, C(0x6B4312));
            D.Box(207f, 1285f, 246f, 40f, 6f, C(0xE3B03C));
            D.Box(207f, 1285f, 246f, 14f, 6f, C(0xFFE79A, 0.8f));
            D.Text(name, 330f, 1306f, 25, C(0x4A2E1C), 0, false, 226f);
            D.Disc(214f, 1305f, 4f, C(0x6B4312));
            D.Disc(446f, 1305f, 4f, C(0x6B4312));
        }

        /// <summary>Çan ve çekici: dördüncü çarkın kamı çekici kaldırır.</summary>
        private void Chimes()
        {
            float hit = _hammer > 0.72f ? (1f - _hammer) / 0.28f : Clamp01(1f - (0.72f - _hammer) / 0.72f), a = -0.34f + 0.42f * (_hammer > 0f ? hit : 0f);
            D.Rect(BellX - 5f, 1322f, 10f, 40f, C(0x22292E));
            if (_hammer > 0f) D.Glow(BellX, BellY + 70f, 30f, 150f, C(0xFFE08A, 0.55f * _hammer));
            D.Shadow("Kule/bell", BellX, BellY + 64f, 108f, 129f, 6f, 10f, 0.4f);
            D.Img("Kule/bell", BellX, BellY, 108f, 129f, MathF.Sin(Clock * 22f) * 0.07f * _hammer, 1f, 0.5f, 0.02f);
            D.Save();
            D.Translate(716f, 1338f);
            D.Rotate(-a - 0.34f);
            D.Box(-6f, 0f, 12f, 104f, 5f, C(0x22292E));
            D.Box(-4f, 0f, 5f, 104f, 2f, C(0x9AA5AE));
            D.Box(-22f, 88f, 46f, 34f, 9f, C(0x3A2410));
            D.Box(-20f, 89f, 42f, 28f, 8f, C(0xB9793E));
            D.Restore();
            D.Disc(716f, 1338f, 11f, C(0x22292E));
            D.Disc(716f, 1337f, 7f, C(0xD9A93A));
        }

        /// <summary>Yerdeki ayar saati: ibre solda geri kalıyor, sağda ileri gidiyor, ortası doğru.</summary>
        private void Gauge()
        {
            float x = GaugeX, y = GaugeY, r = 150f, half = GreenZone / RodRange * 1.15f;
            D.Glow(x, y + 14f, 60f, 190f, C(0x000000, 0.35f));
            D.Arc(x, y, r * 0.5f, r + 34f, MathF.PI, Tau, C(0x4C2A14));
            D.Arc(x, y, r * 0.5f, r + 18f, MathF.PI, Tau, C(0xD9A93A));
            D.Arc(x, y, r * 0.5f, r, MathF.PI, Tau, C(0xF7EBCB));
            D.Box(x - r * 0.5f - 92f, y - 6f, r + 184f, 34f, 12f, C(0x4C2A14));
            D.Box(x - r * 0.5f - 86f, y - 4f, r + 172f, 14f, 7f, C(0x8A5530));
            float mid = -MathF.PI / 2f;
            D.Arc(x, y, r - 24f, 26f, mid - 1.25f, mid - half, C(0xE8A24A));
            D.Arc(x, y, r - 24f, 26f, mid + half, mid + 1.25f, C(0xE8A24A));
            D.Arc(x, y, r - 24f, 26f, mid - half, mid + half, C(0x3FA563));
            D.Text("GERİ", x - 74f, y - 34f, 22, C(0x4A2E1C), 0, false, 70f);
            D.Text("İLERİ", x + 74f, y - 34f, 22, C(0x4A2E1C), 0, false, 70f);
            float a = mid + _rate * 1.15f + 0.025f * MathF.Sin(Clock * 9f) * (Now == Stage.Rate ? 1f : 0f);
            float cx = MathF.Cos(a), sy = MathF.Sin(a);
            D.Zig(9f, C(0x000000, 0.25f), x + 4f, y + 5f, x + cx * (r - 20f) + 4f, y + sy * (r - 20f) + 5f);
            D.Zig(8f, C(0xB3282C), x, y, x + cx * (r - 20f), y + sy * (r - 20f));
            D.Disc(x, y, 17f, C(0x4A2E1C));
            D.Disc(x, y - 1f, 11f, C(0xD9A93A));
        }

        private void Pendulum()
        {
            bool bob = (int)Now >= (int)Stage.Push;
            float rod = Rod + RodRange + 60f;
            D.Save();
            D.Translate(PivotX, PivotY);
            D.Rotate(-_angle);
            D.Rect(-3f, 0f, 14f, rod, C(0x000000, 0.25f));
            D.Rect(-7f, 0f, 14f, rod, C(0xB8862A));
            D.Rect(-5f, 0f, 5f, rod, C(0xFFE79A));
            for (int i = -3; i <= 3; i++) D.Rect(-12f, Rod + i * 18f - 1.5f, 24f, 3f, C(0x6B4312)); // ayar çentikleri
            if (bob)
            {
                D.Img("Kule/bob", 0f, _len, 196f, 196f);
                if (Now == Stage.Rate) D.Glow(0f, _len, 60f, 128f + 8f * MathF.Sin(Clock * 5f), C(GoldLight, _sliding ? 0.35f : 0.2f));
            }
            else D.Disc(0f, _len, 12f, C(0x8A5E10));
            D.Restore();
            D.Disc(PivotX, PivotY, 20f, C(0x22292E));
            D.Disc(PivotX, PivotY - 2f, 14f, C(0xD9A93A));
            if (Now == Stage.Bob) D.Glow(PivotX, PivotY + _len, 20f, 100f + 14f * MathF.Sin(Clock * 5f), C(GoldLight, 0.45f));
        }

        private void Loose()
        {
            float x = _item.X, y = _item.Y + 400f * (1f - Ease(_itemIn));
            if (Now == Stage.Weight) Stone(x, y - 100f, _carry ? 1.05f : 1f);
            else D.Img("Kule/bob", x, y, 196f, 196f);
        }

        protected override void Over()
        {
            if (Now == Stage.Wind && !_cranking && _wound < 3f)
            {
                float a = Clock * 2.4f;
                var c = View(FixX[0] + MathF.Cos(a) * 140f, FixY[0] + MathF.Sin(a) * 140f);
                Hand(c.X, c.Y, true);
            }
            if (Now != Stage.Push || _pulling) return;
            float t = Smooth(Clock * 0.7f % 1f);
            var b = View(PivotX + 170f * t, PivotY + _len - 20f * t);
            Hand(b.X, b.Y, true);
        }
    }
}
