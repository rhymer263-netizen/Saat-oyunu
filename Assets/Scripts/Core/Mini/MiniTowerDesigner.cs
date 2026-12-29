using System;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Kulenin tasarımı: kule meydanda boydan boya durur, altta yedi bölümün sekmesi ve seçeneklerin resimli kartları var.
    /// Seçilen parça yukarıdan inip yerine oturur; ince işlerde (kadran, figürler) kamera yaklaşır. Kuledeki parçaya dokununca
    /// sekmesi açılır, zar hepsini karıştırır, ay düğmesi gece hâlini gösterir. Seçim ekrana Picked ile bildirilir.
    /// </summary>
    public sealed class MiniTowerDesigner : MiniPlay
    {
        private const float CardH = 292f, TabH = 88f;
        private static readonly string[] Tabs = { "GÖVDE", "BOY", "ÇATI", "KADRAN", "FİGÜR", "SÜS", "MELODİ" };
        private static readonly int[] MelodyColors = { 0xC9A45C, 0x3E8FB0, 0xE58A4E };

        private readonly TowerState _t;
        private readonly TowerSquare _square;
        private float _panel, _foot, _view;       // panelin üstü, kulenin dibi, sahnenin ortası
        private float _zoom = 1f, _focus, _fit;   // kamera
        private float _lift, _night, _dice, _ring, _swing, _tabT = 9f, _cardT = 9f, _show = -1f;
        private int _liftFrom, _picked = -1;
        private double _money;
        private bool _landed = true;

        public TowerPart Tab { get; private set; }
        public bool NightView { get; private set; }
        /// <summary>Oyuncunun kasası: zar buna sığan bir kule arar.</summary>
        public long Budget;
        public string Title = "";
        /// <summary>Üstteki düğmelerin (geri, ad) altında başlasın.</summary>
        public float TopInset;
        public Action<TowerPart, int> Picked;
        public Action Rename;
        public float Hour = 10f, Minute = 9f;

        public MiniTowerDesigner(TowerState tower, int seed) : base(seed)
        {
            _t = tower;
            Limit = 1e9f; // süresiz
            _square = new TowerSquare(Rng, 7);
            _money = ClockTower.Cost(tower.choice);
        }

        // ------------------------------------------------------------------
        //  Yerler

        protected override void Layout()
        {
            _panel = Height / 2f - 16f - CardH - 18f - TabH - 16f;
            _foot = _panel - 92f;
            float top = -Height / 2f + TopInset;
            _view = (top + _panel) / 2f + 30f;
            _fit = MiniTower.FitTower(_t.choice, _foot - top - 150f);
        }

        private static TowerOption[] OptionsOf(TowerPart part) => ClockTower.Options[(int)part];
        private float CardW(int n) => MathF.Min(300f, (1000f - (n - 1) * 12f) / n);

        public MiniVec TabPos(int i) => new MiniVec((i - 3) * 143f, _panel + 16f + TabH / 2f);
        public MiniVec CardPos(int i)
        {
            int n = OptionsOf(Tab).Length;
            return new MiniVec((i - (n - 1) / 2f) * (CardW(n) + 12f), Height / 2f - 16f - CardH / 2f);
        }
        public MiniVec DicePos => new MiniVec(436f, _panel - 190f);
        public MiniVec NightPos => new MiniVec(436f, _panel - 70f);
        public MiniVec NamePos => new MiniVec(0f, -Height / 2f + TopInset + 44f);

        // ------------------------------------------------------------------

        public void Open(TowerPart part)
        {
            Tab = part;
            _tabT = 0f;
            if (part == TowerPart.Figur) _show = 0f;
            Play(MiniSfx.Tick, 1.1f);
        }

        public void Choose(int option)
        {
            if (_dice > 0f || option < 0 || option >= OptionsOf(Tab).Length) return;
            bool same = _t.Choice(Tab) == option;
            _cardT = 0f;
            _picked = option;
            if (same && Tab != TowerPart.Melodi && Tab != TowerPart.Figur) { Play(MiniSfx.Tick); return; }
            Picked?.Invoke(Tab, option);
            if (Tab == TowerPart.Melodi) return; // sesi ekran çalar
            if (Tab == TowerPart.Figur) { _show = 0f; Play(MiniSfx.Pop, 1.2f); return; }
            if (Tab == TowerPart.Susleme)
            {
                Play(MiniSfx.Ding, 1.2f, 0.5f);
                Twinkle(0f, _view, 18, 230f);
                return;
            }
            Drop(TowerArt.StepOf(_t.choice, Tab));
        }

        private void Drop(int from)
        {
            _liftFrom = from;
            _lift = 1f;
            _landed = false;
            Play(MiniSfx.Whoosh, 1.2f, 0.45f);
        }

        /// <summary>Zar: kasaya sığan rastgele bir kule (sığmıyorsa en ucuzu).</summary>
        public void Shuffle()
        {
            if (_dice > 0f) return;
            int[] best = null;
            for (int n = 0; n < 40; n++)
            {
                var c = new int[ClockTower.PartCount];
                for (int i = 0; i < c.Length; i++) c[i] = Rng.Next(ClockTower.Options[i].Length);
                long cost = ClockTower.Cost(c);
                if (best == null || (cost <= Budget ? ClockTower.Cost(best) > Budget || Chance(0.3f) : cost < ClockTower.Cost(best))) best = c;
            }
            _dice = 1f;
            for (int i = 0; i < best.Length; i++) Picked?.Invoke((TowerPart)i, best[i]);
            Drop(0);
            _show = -1f;
        }

        public void Ring(float seconds) => _ring = seconds;

        protected override void Down(MiniVec p)
        {
            if (MiniVec.Dist(p, DicePos) < 64f) { Shuffle(); return; }
            if (MiniVec.Dist(p, NightPos) < 64f)
            {
                NightView = !NightView;
                Play(MiniSfx.Tick, NightView ? 0.8f : 1.3f);
                return;
            }
            for (int i = 0; i < Tabs.Length; i++)
                if (MathF.Abs(p.X - TabPos(i).X) < 71f && MathF.Abs(p.Y - TabPos(i).Y) < TabH / 2f + 6f) { Open((TowerPart)i); return; }
            int n = OptionsOf(Tab).Length;
            for (int i = 0; i < n; i++)
                if (MathF.Abs(p.X - CardPos(i).X) < CardW(n) / 2f && MathF.Abs(p.Y - CardPos(i).Y) < CardH / 2f) { Choose(i); return; }
            if (p.Y < NamePos.Y + 50f && MathF.Abs(p.X) < 320f) { Rename?.Invoke(); return; }
            if (p.Y > _panel || MathF.Abs(p.X) > 280f) return;
            // Kuledeki parça: sekmesi açılır
            float y = ((p.Y - _view) / _zoom + _focus - _foot) / _fit;
            int k = -1;
            for (int i = TowerArt.Steps(_t.choice) - 1; i >= 0 && k < 0; i--)
                if (i != TowerArt.HouseStep(_t.choice) + 1 && y < TowerArt.StepY(_t.choice, i)) k = i;
            if (k < 0 || y < -TowerArt.Height(_t.choice)) return;
            int house = TowerArt.HouseStep(_t.choice);
            if (k == house) Open(y < TowerArt.StepY(_t.choice, house) - 130f ? TowerPart.Kadran : TowerPart.Figur);
            else Open(k > house ? TowerPart.Cati : k == 0 ? TowerPart.Govde : TowerPart.Boy);
        }

        // ------------------------------------------------------------------

        protected override void Tick(float dt)
        {
            _square.Tick(dt);
            _tabT += dt;
            _cardT += dt;
            _dice = MathF.Max(0f, _dice - dt * 1.4f);
            _night = Lerp(_night, NightView ? 1f : 0f, Rate(4f, dt));
            _ring = MathF.Max(0f, _ring - dt);
            _swing = Lerp(_swing, _ring > 0f ? 0.34f : 0f, Rate(2.5f, dt));
            _money += (ClockTower.Cost(_t.choice) - _money) * Rate(9f, dt);
            if (Tab == TowerPart.Figur) _show = _show < 0f || _show >= 1f ? 0f : _show + dt / 6f;
            else if (_show >= 0f) { _show += dt / 6f; if (_show >= 1f) _show = -1f; }

            _lift = MathF.Max(0f, _lift - dt * 2.9f);
            if (!_landed && _lift <= 0f)
            {
                _landed = true;
                Play(MiniSfx.Thud, 1f, 0.8f);
                float y = Screen(TowerArt.StepY(_t.choice, _liftFrom) - (_liftFrom == TowerArt.HouseStep(_t.choice) + 1 ? 0f : 4f));
                for (int i = 0; i < 16; i++)
                {
                    var p = Part(Rand(-150f, 150f), y, Rand(-190f, 190f), Rand(-90f, 10f), C(0xF4EBD6, 0.8f), Rand(10f, 24f), Rand(0.35f, 0.7f));
                    p.Grow = 1.5f;
                }
                if (Tab == TowerPart.Kadran) Twinkle(0f, y, 10, 120f);
            }

            // Kamera
            float top = -Height / 2f + TopInset;
            _fit = Lerp(_fit, MiniTower.FitTower(_t.choice, _foot - top - 150f), Rate(7f, dt));
            int house = TowerArt.HouseStep(_t.choice);
            float zoom = 1f, focus = _view;
            if (_dice <= 0f)
            {
                if (Tab == TowerPart.Cati) { zoom = 1.55f; focus = At(TowerArt.StepY(_t.choice, house + 2) - 150f); }
                if (Tab == TowerPart.Kadran) { zoom = 2f; focus = At(TowerArt.StepY(_t.choice, house + 1)); }
                if (Tab == TowerPart.Figur) { zoom = 2.2f; focus = At(TowerArt.StepY(_t.choice, house) - 110f); }
                if (Tab == TowerPart.Susleme) { zoom = 1.5f; focus = At(TowerArt.StepY(_t.choice, house) - 170f); }
            }
            _zoom = Lerp(_zoom, zoom, Rate(5f, dt));
            if (_focus == 0f) _focus = focus;
            _focus = Lerp(_focus, focus, Rate(5f, dt));
        }

        private float At(float towerY) => _foot + towerY * _fit;
        private float Screen(float towerY) => _view + (At(towerY) - _focus) * _zoom;

        // ------------------------------------------------------------------

        protected override void Draw()
        {
            float hour = Lerp(13f, 21.5f, Smooth(_night));
            _square.SetTime(hour);
            D.Rect(-512f, -Height / 2f - 4f, 1024f, Height + 8f, C(_square.SkyTop)); // kamera yükselince göğün devamı
            D.Save();
            D.Translate(0f, _view);
            D.Scale(_zoom, _zoom);
            D.Translate(0f, -_focus);
            _square.Draw(D, _foot, -Height / 2f, Height / 2f, Clock);
            var look = TowerArt.Look.Day(_t.choice, Hour, Minute);
            look.Tint = TowerArt.Mix(_square.Tint, 0xFFE6BC, 0.42f * _square.Night);
            look.Lights = _square.Night * look.Built;
            look.Clock = Clock;
            look.Show = _show;
            look.Bell = MathF.Sin(Clock * 4.4f) * _swing;
            look.Lift = 150f * _lift * _lift;
            look.LiftFrom = _liftFrom;
            D.Save();
            D.Translate(0f, _foot);
            D.Scale(_fit, _fit);
            TowerArt.Draw(D, _t.choice, look);
            D.Restore();
            if (_zoom < 1.2f) _square.People(D, _foot);
            D.Restore();
            if (_swing > 0.04f)
                for (int i = 0; i < 3; i++)
                {
                    float q = (Clock * 0.8f + i / 3f) % 1f, a = (1f - q) * _swing * 2f, y = Screen(-TowerArt.Height(_t.choice) + 210f);
                    D.Arc(0f, y, 130f + q * 190f, 6f * (1f - q) + 1f, -0.6f, 0.6f, C(0xFFF2C0, a));
                    D.Arc(0f, y, 130f + q * 190f, 6f * (1f - q) + 1f, MathF.PI - 0.6f, MathF.PI + 0.6f, C(0xFFF2C0, a));
                }
            DrawTitle();
            DrawPanel();
            DrawButtons();
        }

        private void DrawTitle()
        {
            var p = NamePos;
            float w = MathF.Min(620f, 150f + Title.Length * 21f);
            D.Box(-w / 2f, p.Y - 36f, w, 78f, 20f, C(0x000000, 0.35f));
            D.Box(-w / 2f, p.Y - 41f, w, 78f, 20f, C(0x8E6A22));
            D.Box(-w / 2f + 4f, p.Y - 37f, w - 8f, 70f, 17f, C(0xF7EBCB));
            D.Text(Title, -18f, p.Y - 2f, 42, C(0x4A2E1C), 0, false, w - 110f);
            D.Save();
            D.Translate(w / 2f - 38f, p.Y - 2f);
            D.Rotate(0.78f);
            D.Box(-5f, -17f, 10f, 24f, 2f, C(0xB8862A));
            D.Poly(C(0x4A2E1C), -5f, 7f, 5f, 7f, 0f, 16f);
            D.Restore();
            string cost = "Payın " + Short((long)_money);
            float cw = 90f + cost.Length * 15f;
            bool enough = ClockTower.Cost(_t.choice) <= Budget;
            D.Box(-cw / 2f, p.Y + 50f, cw, 50f, 25f, C(0x1A120C, 0.78f));
            D.Disc(-cw / 2f + 30f, p.Y + 75f, 14f, C(0xB8862A));
            D.Disc(-cw / 2f + 30f, p.Y + 74f, 11f, C(GoldLight));
            D.Text(cost, 14f, p.Y + 75f, 29, C(enough ? White : 0xFF9A8A), 0, false, cw - 60f);
        }

        /// <summary>18,5 milyon, 800 bin, ücretsiz.</summary>
        public static string Short(long v)
        {
            if (v <= 0) return "ücretsiz";
            if (v < 1_000_000) return v / 1_000 + " bin";
            long tenth = (v + 50_000) / 100_000;
            return tenth / 10 + (tenth % 10 == 0 ? "" : "," + tenth % 10) + " milyon";
        }

        private void DrawButtons()
        {
            var p = DicePos;
            D.Disc(p.X, p.Y + 5f, 54f, C(0x000000, 0.35f));
            D.Disc(p.X, p.Y, 54f, C(0xB03A2E));
            D.Ring(p.X, p.Y, 51f, 51f, 4f, C(0xF08A7A));
            D.Save();
            D.Translate(p.X, p.Y);
            D.Rotate(_dice * _dice * 9f + 0.2f);
            D.Box(-25f, -25f, 50f, 50f, 11f, C(0xFFFBF0));
            for (int i = 0; i < 5; i++) D.Disc(i == 4 ? 0f : i % 2 == 0 ? -12f : 12f, i == 4 ? 0f : i < 2 ? -12f : 12f, 5f, C(0x4A2E1C));
            D.Restore();
            p = NightPos;
            D.Disc(p.X, p.Y + 5f, 54f, C(0x000000, 0.35f));
            D.Disc(p.X, p.Y, 54f, C(TowerArt.Mix(0x3E8FCB, 0x22305A, _night)));
            D.Ring(p.X, p.Y, 51f, 51f, 4f, C(TowerArt.Mix(0x9AD0F2, 0x6A7CB4, _night)));
            if (_night < 0.5f)
            {
                D.Disc(p.X, p.Y, 19f, C(0xFFE08A));
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Tau / 8f + Clock * 0.3f;
                    D.Zig(5f, C(0xFFE08A), p.X + MathF.Cos(a) * 27f, p.Y + MathF.Sin(a) * 27f, p.X + MathF.Cos(a) * 35f, p.Y + MathF.Sin(a) * 35f);
                }
            }
            else
            {
                D.Disc(p.X, p.Y, 27f, C(0xFFF3C4));
                D.Disc(p.X + 12f, p.Y - 8f, 23f, C(0x22305A));
            }
        }

        private void DrawPanel()
        {
            float low = Height / 2f + 30f;
            D.Box(-516f, _panel - 6f, 1032f, low - _panel, 34f, C(0x000000, 0.35f));
            D.Box(-516f, _panel, 1032f, low - _panel, 34f, C(0x3A271A));
            D.Box(-516f, _panel, 1032f, 60f, 34f, C(0x553A26));
            D.Rect(-516f, _panel + 26f, 1032f, 40f, C(0x553A26), C(0x3A271A));
            for (int i = 0; i < Tabs.Length; i++)
            {
                var p = TabPos(i);
                bool on = (int)Tab == i;
                float grow = on ? 4f * MathF.Max(0f, 1f - _tabT * 5f) : 0f;
                D.Box(p.X - 67f - grow, p.Y - TabH / 2f - grow, 134f + grow * 2f, TabH + grow * 2f, 20f, C(on ? GoldLight : 0x24170F));
                TabIcon(i, p.X, p.Y - 14f, C(on ? 0x4A2E1C : 0xD9B77A));
                D.Text(Tabs[i], p.X, p.Y + 27f, 21, C(on ? 0x4A2E1C : 0xE9DFC8), 0, false, 120f);
            }
            int n = OptionsOf(Tab).Length;
            for (int i = 0; i < n; i++) Card(i, n);
        }

        private void TabIcon(int i, float x, float y, uint c)
        {
            switch (i)
            {
                case 0:
                    for (int r = 0; r < 3; r++) for (int k = 0; k < 2; k++) D.Box(x - 20f + k * 21f + (r % 2) * 6f - 3f, y - 16f + r * 11f, 19f, 9f, 2f, c);
                    break;
                case 1:
                    D.Rect(x - 3f, y - 11f, 6f, 24f, c);
                    D.Poly(c, x - 12f, y - 7f, x, y - 21f, x + 12f, y - 7f);
                    D.Poly(c, x - 12f, y + 9f, x + 12f, y + 9f, x, y + 21f);
                    break;
                case 2:
                    D.Poly(c, x - 22f, y + 10f, x - 18f, y - 4f, x, y - 14f, x + 18f, y - 4f, x + 22f, y + 10f);
                    D.Box(x - 24f, y + 11f, 48f, 6f, 2f, c);
                    D.Rect(x - 1.5f, y - 22f, 3f, 10f, c);
                    break;
                case 3:
                    D.Ring(x, y, 17f, 17f, 5f, c);
                    D.Zig(4f, c, x, y - 10f, x, y, x + 8f, y + 4f);
                    break;
                case 4:
                    D.Disc(x, y - 9f, 9f, c);
                    D.Poly(c, x - 14f, y + 17f, x - 9f, y + 2f, x + 9f, y + 2f, x + 14f, y + 17f);
                    break;
                case 5:
                    D.Star(x, y, 22f, c);
                    D.Star(x + 17f, y - 13f, 9f, c);
                    break;
                default:
                    D.Disc(x - 9f, y + 12f, 7f, c);
                    D.Disc(x + 12f, y + 8f, 7f, c);
                    D.Zig(4f, c, x - 4f, y + 12f, x - 4f, y - 14f, x + 17f, y - 18f, x + 17f, y + 8f);
                    break;
            }
        }

        private void Card(int i, int n)
        {
            var p = CardPos(i);
            float w = CardW(n), pop = i == _picked && _cardT < 0.25f ? MathF.Sin(_cardT / 0.25f * MathF.PI) * 0.04f : 0f, slide = 60f * (1f - Ease(_tabT * 3f - i * 0.12f));
            var o = OptionsOf(Tab)[i];
            bool on = _t.Choice(Tab) == i;
            D.Save();
            D.Translate(p.X, p.Y + slide);
            D.Scale(1f + pop, 1f + pop);
            float x = -w / 2f, y = -CardH / 2f;
            D.Box(x, y + 6f, w, CardH, 24f, C(0x000000, 0.35f));
            D.Box(x, y, w, CardH, 24f, C(on ? GoldLight : 0x7A5636));
            D.Box(x + 5f, y + 5f, w - 10f, CardH - 10f, 20f, C(0xF6EAD0));
            D.Rect(x + 5f, y + 24f, w - 10f, 160f, C(TowerArt.Mix(0xBFE3F2, 0x31406E, _night)), C(TowerArt.Mix(0xEAF5F6, 0x6A78A6, _night)));
            D.Box(x + 5f, y + 5f, w - 10f, 40f, 20f, C(TowerArt.Mix(0xBFE3F2, 0x31406E, _night)));
            Picture(i, y + 98f, w - 22f);
            D.Text(o.Name, 0f, y + 216f, 29, C(0x4A2E1C), 0, false, w - 22f);
            D.Text(Short(o.Cost), 0f, y + 256f, 26, C(o.Cost > 0 ? 0x8A6A4A : 0x2E7D46), 0, false, w - 30f);
            if (on)
            {
                D.Disc(w / 2f - 22f, y + 22f, 23f, C(0x2E8F55));
                Check(w / 2f - 22f, y + 21f, 0.85f, 6f);
            }
            D.Restore();
        }

        /// <summary>Kartın resmi: parçanın kendisi; ortası (0, y), en fazla w x 176.</summary>
        private void Picture(int i, float y, float w)
        {
            uint tone = C(TowerArt.Tones[_t.Choice(TowerPart.Susleme)]);
            switch (Tab)
            {
                case TowerPart.Govde:
                {
                    float s = MathF.Min(w / 250f, 170f / 180f);
                    D.Img("Kule/b" + i + "_floor", 0f, y, 300f * s, 180f * s);
                    D.Img("Kule/t_floor", 0f, y, 300f * s, 180f * s, 0f, 1f, 0.5f, 0.5f, 1f, 1f, tone);
                    break;
                }
                case TowerPart.Boy:
                {
                    var c = (int[])_t.choice.Clone();
                    c[(int)TowerPart.Boy] = i;
                    var look = TowerArt.Look.Day(c, Hour, Minute);
                    D.Save();
                    D.Translate(0f, y + 84f);
                    float s = 168f / 1600f;
                    D.Scale(s, s);
                    TowerArt.Draw(D, c, look);
                    D.Restore();
                    break;
                }
                case TowerPart.Cati:
                {
                    float s = MathF.Min(w / 300f, 172f / 390f);
                    if (i == 3) D.Img("Kule/bell", 0f, y + 86f - 180f * s, 118f * s, 141f * s, 0f, 1f, 0.5f, 0.08f);
                    D.Img("Kule/roof" + i, 0f, y + 86f, 420f * s, 390f * s, 0f, 1f, 0.5f, 1f);
                    D.Img("Kule/t_roof" + i, 0f, y + 86f, 420f * s, 390f * s, 0f, 1f, 0.5f, 1f, 1f, 1f, tone);
                    break;
                }
                case TowerPart.Kadran:
                {
                    var c = (int[])_t.choice.Clone();
                    c[(int)TowerPart.Kadran] = i;
                    D.Disc(0f, y + 4f, 85f, C(0x000000, 0.25f));
                    D.Disc(0f, y, 84f, tone);
                    TowerArt.Dial(D, c, 0f, y, 78f, 10f, 9f);
                    break;
                }
                case TowerPart.Figur:
                    TowerArt.FigureRow(D, i, 0f, y + 82f, w);
                    break;
                case TowerPart.Susleme:
                {
                    // Balkonun korkuluğu ve kadran çemberi, bu tonda
                    float s = 0.42f;
                    int m = _t.Choice(TowerPart.Govde);
                    D.Img("Kule/b" + m + "_house", 0f, y, 420f * s, 430f * s);
                    TowerArt.Dial(D, _t.choice, 0f, y + (170f - 215f) * s, TowerArt.DialRadius * s, 10f, 9f);
                    D.Img("Kule/t_house", 0f, y, 420f * s, 430f * s, 0f, 1f, 0.5f, 0.5f, 1f, 1f, C(TowerArt.Tones[i]));
                    break;
                }
                default:
                {
                    bool on = _t.Choice(TowerPart.Melodi) == i;
                    D.Img("Kule/bell", 0f, y - 68f, 118f, 141f, on ? MathF.Sin(Clock * 4.4f) * _swing : 0f, 1f, 0.5f, 0.06f);
                    for (int k = 0; k < 3; k++)
                    {
                        float t = on && _ring > 0f ? Clock * 0.7f + k / 3f : k / 3f, q = t % 1f, x = (k - 1) * 84f + (k == 1 ? 60f : 0f), ny = y + 20f - q * 70f;
                        uint c = C(MelodyColors[i], on && _ring > 0f ? 1f - q : 0.9f);
                        D.Disc(x - 8f, ny + 14f, 9f, c);
                        D.Zig(5f, c, x, ny + 14f, x, ny - 16f, x + 14f, ny - 10f);
                    }
                    break;
                }
            }
        }
    }
}
