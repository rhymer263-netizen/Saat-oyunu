using System;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Kulenin tasarımı: kule meydanda boydan boya durur, altta bölümlerin sekmeleri ve seçeneklerin resimli kartları var.
    /// Seçilen parça yukarıdan inip yerine oturur; ince işlerde (kadran, süsleme) kamera yaklaşır. Kuledeki parçaya dokununca
    /// sekmesi açılır, zar hepsini karıştırır, ay düğmesi gece hâlini gösterir. Seçim ekrana Picked ile bildirilir. redo: biten
    /// kulenin süslemesi; yalnız ClockTower.Decor bölümleri açıktır, ödenecek olan değişenlerin farkıdır.
    /// </summary>
    public sealed class MiniTowerDesigner : MiniPlay
    {
        private const float CardH = 292f, TabH = 74f, TabGap = 10f;
        private static readonly string[] Names = { "GÖVDE", "BOY", "ÇATI", "KADRAN", "SÜSLEME", "MELODİ", "RENK", "CEPHE", "IŞIK", "MEYDAN" };
        private static readonly TowerPart[] All =
        {
            TowerPart.Govde, TowerPart.Renk, TowerPart.Boy, TowerPart.Cati, TowerPart.Kadran,
            TowerPart.Susleme, TowerPart.Cephe, TowerPart.Isik, TowerPart.Meydan, TowerPart.Melodi,
        };
        private static readonly int[] MelodyColors = { 0xC9A45C, 0x3E8FB0, 0xE58A4E, 0x8E5BB0 };

        private readonly TowerState _t;
        private readonly TowerPart[] _tabs;
        private readonly int[] _was;              // yeniden süslemede eski hâli
        private readonly TowerSquare _square;
        private float _panel, _foot, _view;       // panelin üstü, kulenin dibi, sahnenin ortası
        private float _zoom = 1f, _focus, _fit;   // kamera
        private float _lift, _night, _dice, _ring, _swing, _tabT = 9f, _cardT = 9f;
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
        /// <summary>"Kendi besten" kartına dokunuldu.</summary>
        public Action Compose;
        public float Hour = 10f, Minute = 9f;

        public MiniTowerDesigner(TowerState tower, int seed, bool redo = false) : base(seed)
        {
            _t = tower;
            _tabs = redo ? ClockTower.Decor : All;
            _was = redo ? (int[])tower.choice.Clone() : null;
            Tab = _tabs[0];
            Limit = 1e9f; // süresiz
            _square = new TowerSquare(Rng, 7);
            _square.Garden = tower.Choice(TowerPart.Meydan);
            _money = Price(tower.choice);
        }

        /// <summary>Bu tasarım için kasadan çıkacak para.</summary>
        public long Price(int[] choice) => _was != null ? ClockTower.RedoCost(_was, choice) : ClockTower.Cost(choice);

        // ------------------------------------------------------------------
        //  Yerler

        protected override void Layout()
        {
            _panel = Height / 2f - 16f - CardH - 18f - TabH * 2f - TabGap - 14f;
            _foot = _panel - 92f;
            float top = -Height / 2f + TopInset;
            _view = (top + _panel) / 2f + 30f;
            _fit = MiniTower.FitTower(_t.choice, _foot - top - 150f);
        }

        private static TowerOption[] OptionsOf(TowerPart part) => ClockTower.Options[(int)part];
        private float CardW(int n) => MathF.Min(300f, (1000f - (n - 1) * 12f) / n);

        // Sekmeler iki sıradır
        private int PerRow => (_tabs.Length + 1) / 2;
        private float TabW => (1000f - (PerRow - 1) * TabGap) / PerRow;
        private MiniVec TabAt(int i) => new MiniVec((i % PerRow - (PerRow - 1) / 2f) * (TabW + TabGap), _panel + 14f + TabH / 2f + i / PerRow * (TabH + TabGap));
        public MiniVec TabPos(TowerPart part) => TabAt(Math.Max(0, Array.IndexOf(_tabs, part)));
        public bool Has(TowerPart part) => Array.IndexOf(_tabs, part) >= 0;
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
            if (!Has(part)) return;
            Tab = part;
            _tabT = 0f;
            if (part == TowerPart.Meydan) _square.CallTram();
            Play(MiniSfx.Tick, 1.1f);
        }

        public void Choose(int option)
        {
            if (_dice > 0f || option < 0 || option >= OptionsOf(Tab).Length) return;
            bool same = _t.Choice(Tab) == option;
            _cardT = 0f;
            _picked = option;
            if (same && Tab != TowerPart.Melodi) { Play(MiniSfx.Tick); return; }
            Picked?.Invoke(Tab, option);
            if (Tab == TowerPart.Melodi) // sesi ekran çalar
            {
                if (option == ClockTower.OwnTune) Compose?.Invoke();
                return;
            }
            if (Tab == TowerPart.Meydan)
            {
                _square.Garden = option;
                _square.CallTram();
                Play(MiniSfx.Pop, 0.9f);
                float y = Screen(40f);
                for (int s = -1; s <= 1; s += 2) Twinkle(s * 380f, y, 9, 110f);
                return;
            }
            if (Tab == TowerPart.Susleme || Tab == TowerPart.Renk || Tab == TowerPart.Cephe || Tab == TowerPart.Isik)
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
                for (int i = 0; i < c.Length; i++) c[i] = Has((TowerPart)i) ? Rng.Next(ClockTower.Options[i].Length) : _t.choice[i];
                if (n == 39 && best != null && Price(best) > Budget) foreach (var part in _tabs) c[(int)part] = _was != null ? _was[(int)part] : Cheapest(part);
                long cost = Price(c);
                if (best == null || (cost <= Budget ? Price(best) > Budget || Chance(0.3f) : cost < Price(best))) best = c;
            }
            _dice = 1f;
            foreach (var part in _tabs) Picked?.Invoke(part, best[(int)part]);
            _square.Garden = best[(int)TowerPart.Meydan];
            _square.CallTram();
            Drop(0);
        }

        private static int Cheapest(TowerPart part)
        {
            var o = OptionsOf(part);
            int k = 0;
            for (int i = 1; i < o.Length; i++) if (o[i].Cost < o[k].Cost) k = i;
            return k;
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
            for (int i = 0; i < _tabs.Length; i++)
                if (MathF.Abs(p.X - TabAt(i).X) < TabW / 2f + 4f && MathF.Abs(p.Y - TabAt(i).Y) < TabH / 2f + 4f) { Open(_tabs[i]); return; }
            int n = OptionsOf(Tab).Length;
            for (int i = 0; i < n; i++)
                if (MathF.Abs(p.X - CardPos(i).X) < CardW(n) / 2f && MathF.Abs(p.Y - CardPos(i).Y) < CardH / 2f) { Choose(i); return; }
            if (p.Y < NamePos.Y + 50f && MathF.Abs(p.X) < 320f) { Rename?.Invoke(); return; }
            if (p.Y > _panel) return;
            if (MathF.Abs(p.X) > 280f)
            {
                if (p.Y > Screen(-260f)) Open(TowerPart.Meydan);
                return;
            }
            // Kuledeki parça: sekmesi açılır
            float y = ((p.Y - _view) / _zoom + _focus - _foot) / _fit;
            int k = -1;
            for (int i = TowerArt.Steps(_t.choice) - 1; i >= 0 && k < 0; i--)
                if (i != TowerArt.HouseStep(_t.choice) + 1 && y < TowerArt.StepY(_t.choice, i)) k = i;
            if (k < 0 || y < -TowerArt.Height(_t.choice)) return;
            int house = TowerArt.HouseStep(_t.choice);
            if (k == house) Open(y < TowerArt.StepY(_t.choice, house) - 130f ? TowerPart.Kadran : TowerPart.Susleme);
            else Open(k > house ? TowerPart.Cati : _was != null ? k == 0 ? TowerPart.Cephe : TowerPart.Renk : k == 0 ? TowerPart.Govde : TowerPart.Boy);
        }

        // ------------------------------------------------------------------

        protected override void Tick(float dt)
        {
            _square.Tick(dt);
            _tabT += dt;
            _cardT += dt;
            _dice = MathF.Max(0f, _dice - dt * 1.4f);
            _night = Lerp(_night, NightView || Tab == TowerPart.Isik ? 1f : 0f, Rate(4f, dt));
            _ring = MathF.Max(0f, _ring - dt);
            _swing = Lerp(_swing, _ring > 0f ? 0.34f : 0f, Rate(2.5f, dt));
            _money += (Price(_t.choice) - _money) * Rate(9f, dt);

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
                if (Tab == TowerPart.Meydan) { zoom = 1.22f; focus = _foot + 128f - (_panel - _view) / zoom; }
                if (Tab == TowerPart.Cephe) { zoom = 1.28f; focus = At(TowerArt.StepY(_t.choice, 1) - 150f); }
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
            look.Tint = _square.Tint;
            look.Flood = _square.Night;
            look.Lights = _square.Night * look.Built;
            look.Clock = Clock;
            look.Bell = MathF.Sin(Clock * 4.4f) * _swing;
            look.Lift = 150f * _lift * _lift;
            look.LiftFrom = _liftFrom;
            D.Save();
            D.Translate(0f, _foot);
            D.Scale(_fit, _fit);
            TowerArt.Draw(D, _t.choice, look);
            D.Restore();
            _square.Front(D, _foot, Clock);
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
            string cost = (_was != null ? "Değişenler " : "Payın ") + Short((long)_money);
            float cw = 90f + cost.Length * 15f;
            bool enough = Price(_t.choice) <= Budget;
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
            float wide = TabW;
            for (int i = 0; i < _tabs.Length; i++)
            {
                var p = TabAt(i);
                bool on = Tab == _tabs[i];
                float grow = on ? 4f * MathF.Max(0f, 1f - _tabT * 5f) : 0f;
                D.Box(p.X - wide / 2f - grow, p.Y - TabH / 2f - grow, wide + grow * 2f, TabH + grow * 2f, 20f, C(on ? GoldLight : 0x24170F));
                string name = Names[(int)_tabs[i]];
                float text = MathF.Min(wide - 70f, name.Length * 15f), left = p.X - (text + 52f) / 2f;
                TabIcon(_tabs[i], left + 22f, p.Y, C(on ? 0x4A2E1C : 0xD9B77A));
                D.Text(name, left + 52f, p.Y, 23, C(on ? 0x4A2E1C : 0xE9DFC8), -1, false, wide - 70f);
            }
            int n = OptionsOf(Tab).Length;
            for (int i = 0; i < n; i++) Card(i, n);
        }

        private void TabIcon(TowerPart part, float x, float y, uint c)
        {
            switch (part)
            {
                case TowerPart.Govde:
                    for (int r = 0; r < 3; r++) for (int k = 0; k < 2; k++) D.Box(x - 20f + k * 21f + (r % 2) * 6f - 3f, y - 16f + r * 11f, 19f, 9f, 2f, c);
                    break;
                case TowerPart.Boy:
                    D.Rect(x - 3f, y - 11f, 6f, 24f, c);
                    D.Poly(c, x - 12f, y - 7f, x, y - 21f, x + 12f, y - 7f);
                    D.Poly(c, x - 12f, y + 9f, x + 12f, y + 9f, x, y + 21f);
                    break;
                case TowerPart.Cati:
                    D.Poly(c, x - 22f, y + 10f, x - 18f, y - 4f, x, y - 14f, x + 18f, y - 4f, x + 22f, y + 10f);
                    D.Box(x - 24f, y + 11f, 48f, 6f, 2f, c);
                    D.Rect(x - 1.5f, y - 22f, 3f, 10f, c);
                    break;
                case TowerPart.Kadran:
                    D.Ring(x, y, 17f, 17f, 5f, c);
                    D.Zig(4f, c, x, y - 10f, x, y, x + 8f, y + 4f);
                    break;
                case TowerPart.Susleme:
                    D.Star(x, y, 22f, c);
                    D.Star(x + 17f, y - 13f, 9f, c);
                    break;
                case TowerPart.Renk:
                    D.Box(x - 18f, y - 18f, 32f, 14f, 4f, c);
                    D.Zig(4f, c, x + 14f, y - 11f, x + 20f, y - 11f, x + 20f, y, x, y, x, y + 6f);
                    D.Box(x - 4f, y + 5f, 8f, 15f, 3f, c);
                    break;
                case TowerPart.Cephe:
                    for (int k = 0; k < 5; k++) D.Disc(x + MathF.Cos(k * Tau / 5f - 1.57f) * 11f, y + MathF.Sin(k * Tau / 5f - 1.57f) * 11f, 8f, c);
                    break;
                case TowerPart.Isik:
                    D.Poly(c, x - 15f, y + 18f, x - 4f, y + 18f, x + 17f, y - 6f, x + 4f, y - 18f);
                    for (int k = 0; k < 3; k++) D.Zig(3.5f, c, x + 6f + k * 7f, y - 21f + k * 2f, x + 9f + k * 9f, y - 27f + k * 6f);
                    break;
                case TowerPart.Meydan:
                    D.Disc(x - 9f, y - 8f, 12f, c);
                    D.Rect(x - 11f, y, 4f, 18f, c);
                    D.Box(x + 2f, y + 2f, 20f, 5f, 2f, c);
                    D.Rect(x + 5f, y + 6f, 3f, 12f, c);
                    D.Rect(x + 16f, y + 6f, 3f, 12f, c);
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
                    int paint = _t.Choice(TowerPart.Renk);
                    D.Img("Kule/" + (i == 1 && paint > 0 ? "b4" : "b" + i) + "_floor", 0f, y, 300f * s, 180f * s, 0f, 1f, 0.5f, 0.5f, 1f, 1f, C(TowerArt.Paints[paint]));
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
                case TowerPart.Susleme:
                {
                    // Balkonun korkuluğu ve kadran çemberi, bu tonda
                    float s = 0.42f;
                    D.Img("Kule/" + TowerArt.Body(_t.choice) + "_house", 0f, y, 420f * s, 430f * s, 0f, 1f, 0.5f, 0.5f, 1f, 1f, C(TowerArt.Paints[_t.Choice(TowerPart.Renk)]));
                    TowerArt.Dial(D, _t.choice, 0f, y + (170f - 215f) * s, TowerArt.DialRadius * s, 10f, 9f);
                    D.Img("Kule/t_house", 0f, y, 420f * s, 430f * s, 0f, 1f, 0.5f, 0.5f, 1f, 1f, C(TowerArt.Tones[i]));
                    break;
                }
                case TowerPart.Renk:
                {
                    // Bu renkte bir kat, altında boya fırçası izi
                    float s = MathF.Min(w / 250f, 0.86f);
                    int m = _t.Choice(TowerPart.Govde);
                    D.Img("Kule/" + (m == 1 && i > 0 ? "b4" : "b" + m) + "_floor", 0f, y - 6f, 300f * s, 180f * s, 0f, 1f, 0.5f, 0.5f, 1f, 1f, C(TowerArt.Paints[i]));
                    D.Img("Kule/t_floor", 0f, y - 6f, 300f * s, 180f * s, 0f, 1f, 0.5f, 0.5f, 1f, 1f, tone);
                    break;
                }
                case TowerPart.Cephe:
                {
                    float s = MathF.Min(w / 250f, 0.9f);
                    var look = TowerArt.Look.Day(_t.choice, Hour, Minute);
                    look.Clock = Clock;
                    look.Lights = i == 3 ? 9f : 0f;
                    D.Save();
                    D.Translate(0f, y + 82f);
                    D.Scale(s, s);
                    D.Img("Kule/" + TowerArt.Body(_t.choice) + "_floor", 0f, 0f, 300f, 180f, 0f, 1f, 0.5f, 1f, 1f, 1f, C(TowerArt.Paints[_t.Choice(TowerPart.Renk)]));
                    D.Img("Kule/t_floor", 0f, 0f, 300f, 180f, 0f, 1f, 0.5f, 1f, 1f, 1f, tone);
                    TowerArt.Front(D, i, 1, 1, 0f, look, MiniDraw.White);
                    D.Restore();
                    break;
                }
                case TowerPart.Isik:
                {
                    // Gece küçük kule, bu ışıkta
                    var c = (int[])_t.choice.Clone();
                    c[(int)TowerPart.Isik] = i;
                    var look = TowerArt.Look.Day(c, Hour, Minute);
                    look.Tint = 0x5E6A9C;
                    look.Flood = 1f;
                    look.Lights = 99f;
                    look.Clock = Clock;
                    float s = 158f / TowerArt.Height(c);
                    D.Save();
                    D.Translate(0f, y + 84f);
                    D.Scale(s, s);
                    TowerArt.Draw(D, c, look);
                    D.Restore();
                    break;
                }
                case TowerPart.Meydan:
                {
                    if (i == 0)
                    {
                        D.Img("Kule/" + TowerArt.Body(_t.choice) + "_base", 0f, y + 80f, 230f * 0.72f, 140f * 0.72f, 0f, 1f, 0.5f, 1f, 1f, 1f, C(TowerArt.Paints[_t.Choice(TowerPart.Renk)]));
                        break;
                    }
                    string art = i == 1 ? "fountain" : i == 2 ? "tulips" : i == 3 ? "tram" : "plane";
                    float aw = i == 1 ? 340f : i == 2 ? 380f : i == 3 ? 460f : 380f, ah = i == 1 ? 230f : i == 2 ? 130f : i == 3 ? 230f : 460f, s = MathF.Min(w / aw, 166f / ah);
                    D.Img("Kule/" + art, 0f, y + (i == 4 ? 82f : 70f), aw * s, ah * s, 0f, 1f, 0.5f, 1f);
                    break;
                }
                default:
                {
                    bool on = _t.Choice(TowerPart.Melodi) == i;
                    if (i == ClockTower.OwnTune)
                    {
                        // Pimli melodi silindiri
                        D.Box(-92f, y - 58f, 184f, 116f, 16f, C(0x6B4312));
                        for (int k = 0; k < 5; k++) D.Rect(-88f, y - 54f + k * 21.6f, 176f, 22f, C(TowerArt.Mix(0xFFE79A, 0xA9781E, MathF.Abs(k - 1.4f) / 2.8f)));
                        string tune = ClockTower.CleanTune(_t.tune);
                        for (int k = 0; k < ClockTower.TuneSteps; k++)
                            if (tune[k] != '0') D.Disc(-77f + k * 14f, y + 42f - (tune[k] - '1') * 14f, 5.5f, C(0x5A3416));
                        D.Box(-110f, y - 16f, 20f, 32f, 5f, C(0x3A4248));
                        D.Box(90f, y - 16f, 20f, 32f, 5f, C(0x3A4248));
                        break;
                    }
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
