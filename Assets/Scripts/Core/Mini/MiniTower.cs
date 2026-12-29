using System;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Kulenin durduğu meydan. Şantiyede konmuş parçaları gösterir; açılışta kule kırmızı örtünün altındadır: ip çekilir,
    /// örtü iner, ışıklar alttan üste yanar, figürler çıkar, çan çalar, havai fişekler atılır. Çalışan kule cihazın saatini
    /// ve gündüz-geceyi gösterir; dokununca çalar, kamera figürlere yaklaşır.
    /// </summary>
    public sealed class MiniTower : MiniPlay
    {
        public enum Scene { Site, Opening, Done }

        private const float PullLength = 360f, EveningHour = 20.1f;

        private readonly TowerState _t;
        private readonly TowerSquare _square;
        private readonly MiniPerson _mayor;
        private float _ring, _swing;         // çanın çalma süresi, sallanma gücü
        private float _show = -1f, _zoom;
        private float _pull, _shown;         // çekilen ip (0-1), örtü indi
        private bool _holding, _dropped;
        private float _since;                // örtü ineli
        private int _lit;
        private float _rocket = 1f;

        public readonly Scene Mode;
        /// <summary>Kadrandaki saat (ekran cihazın saatini verir).</summary>
        public float Hour = 10f, Minute = 9f;
        /// <summary>Ekranın üst çubuğu: kulenin tepesi bunun altında durur.</summary>
        public float TopInset = 60f;
        /// <summary>Çalışan kuleye dokunuldu (melodiyi ekran çalar, süresini Ring ile söyler).</summary>
        public Action Tapped;
        /// <summary>Açılışta örtü indi, ışıklar yandı: melodi zamanı.</summary>
        public bool Lit => _dropped && _lit >= TowerArt.Steps(_t.choice);
        /// <summary>Melodi çalıyor mu?</summary>
        public bool Ringing => _ring > 0f;

        public MiniTower(TowerState tower, Scene mode, int seed) : base(seed)
        {
            _t = tower;
            Mode = mode;
            Limit = 1e9f;
            _square = new TowerSquare(Rng, mode == Scene.Opening ? 0 : 9);
            if (mode == Scene.Opening) _mayor = new MiniPerson(ClockTower.MayorLook, false, (int)WatchTier.Luks, Persona.Emekli);
        }

        // ------------------------------------------------------------------

        private float Foot => Height / 2f - (Mode == Scene.Opening ? 400f : MathF.Min(330f, Height * 0.24f));

        /// <summary>Bütün kule göğe sığacak kadar; alçak kule de küçük kalmasın.</summary>
        private float Fit(float foot) => FitTower(_t.choice, foot + Height / 2f - TopInset - 24f);

        internal static float FitTower(int[] choice, float room) => MathF.Min(1.05f, room / Lerp(TowerArt.Height(choice), 1600f, 0.45f));

        public MiniVec RopePos => new MiniVec(306f, Foot - 420f + _pull * PullLength);

        /// <summary>Çan çalsın, figürler çıksın (ses ekrandan).</summary>
        public void Ring(float seconds)
        {
            _ring = MathF.Max(_ring, seconds);
            if (_show < 0f) _show = 0f;
        }

        protected override void Down(MiniVec p)
        {
            if (Mode == Scene.Done)
            {
                if (MathF.Abs(p.X) < 280f && !Ringing) Tapped?.Invoke();
                return;
            }
            if (Mode != Scene.Opening) return;
            if (_dropped) { Rocket(p.X, MathF.Min(p.Y, Foot - 300f)); return; }
            _holding = true; // ipi nereden tutarsa tutsun
        }

        protected override void Move(MiniVec p, MiniVec d)
        {
            if (!_holding || _dropped || d.Y <= 0f) return;
            float to = MathF.Min(1f, _pull + d.Y / PullLength);
            if ((int)(to * 9f) != (int)(_pull * 9f)) Play(MiniSfx.Squeak, 0.8f + to * 0.5f, 0.4f);
            _pull = to;
            if (_pull < 1f) return;
            _dropped = true;
            _holding = false;
            Play(MiniSfx.Whoosh, 0.6f, 1f);
        }

        protected override void Up(MiniVec p) => _holding = false;

        protected override bool TicksAfterDone => true;

        protected override void Tick(float dt)
        {
            _square.Tick(dt);
            _ring = MathF.Max(0f, _ring - dt);
            _swing = Lerp(_swing, _ring > 0f ? 0.34f : 0f, Rate(2.5f, dt));
            if (_show >= 0f)
            {
                _show += dt / 7f;
                if (_show >= 1f) _show = _ring > 0.8f ? 0f : -1f;
            }
            bool close = _show >= 0f && _show < 0.94f && (Mode == Scene.Done || _since > 4.6f);
            _zoom = Lerp(_zoom, close ? 1f : 0f, Rate(2.2f, dt));
            if (Mode != Scene.Opening) return;

            if (!_dropped)
            {
                Status = "İpi aşağı çek!";
                if (!_holding && _pull > 0f) _pull = Approach(_pull, 0f, dt * 0.12f);
                Progress = _pull * 0.5f;
                return;
            }
            Status = "";
            _since += dt;
            Progress = 0.5f + Clamp01(_since / 9f) * 0.5f;
            float before = _shown;
            _shown = Clamp01(_since / 1.15f);
            if (before < 1f && _shown >= 1f)
            {
                Play(MiniSfx.Thud, 0.7f, 0.9f);
                Shake = 10f;
                for (int i = 0; i < 26; i++) Part(Rand(-240f, 240f), Foot - Rand(0f, 30f), Rand(-160f, 160f), Rand(-120f, -10f), C(0xE8DCC0, 0.7f), Rand(14f, 34f), Rand(0.5f, 1f)).Grow = 1.6f;
            }
            // Işıklar alttan üste
            int steps = TowerArt.Steps(_t.choice), lit = _since < 1.5f ? 0 : Math.Min(steps, 1 + (int)((_since - 1.5f) / 0.34f));
            if (lit > _lit)
            {
                _lit = lit;
                Play(MiniSfx.Ding, 0.7f + 0.11f * lit, 0.55f);
                if (lit == steps)
                {
                    Play(MiniSfx.Fanfare, 1f, 0.8f);
                    Confetti();
                    if (_show < 0f) _show = 0f;
                }
            }
            if (_lit < steps) return;
            _rocket -= dt;
            if (_rocket <= 0f)
            {
                _rocket = Rand(0.3f, 0.65f);
                Rocket(Rand(-430f, 430f), Rand(-Height / 2f + 110f, Foot - 620f));
            }
            if (_since > 11.5f) Finish(1.0, "");
        }

        private void Confetti()
        {
            for (int i = 0; i < 46; i++)
            {
                var p = Part(Rand(-500f, 500f), -Height / 2f - Rand(10f, 260f), Rand(-60f, 60f), Rand(120f, 260f), C(Pick(0xD23A36, GoldLight, 0x4E8AC8, 0x3FA563, 0xD37FA0, 0xFFFFFF)), Rand(8f, 15f), Rand(2.6f, 4.6f), 40f);
                p.Square = true;
                p.Grow = 0.9f;
            }
        }

        /// <summary>Havai fişek: halka halka açılır, kıvılcımları süzülür.</summary>
        private void Rocket(float x, float y)
        {
            int c = Pick(0xFF6A5A, GoldLight, 0x7AC8FF, 0x8CE48A, 0xFF9ACB, 0xFFFFFF), c2 = Pick(0xFFFFFF, GoldLight, 0xFFD0A0);
            Play(MiniSfx.Pop, Rand(0.5f, 0.75f), 0.5f);
            for (int ring = 0; ring < 2; ring++)
                for (int i = 0; i < 16; i++)
                {
                    float a = i * Tau / 16f + ring * 0.2f, v = ring == 0 ? 360f : 200f;
                    var p = Part(x, y, MathF.Cos(a) * v, MathF.Sin(a) * v, C(ring == 0 ? c : c2), ring == 0 ? 9f : 7f, Rand(0.8f, 1.15f), 170f);
                    p.Grow = 0.1f;
                }
            var flash = Part(x, y, 0f, 0f, C(0xFFFFFF, 0.8f), 60f, 0.16f);
            flash.Grow = 0.3f;
        }

        // ------------------------------------------------------------------

        protected override void Draw()
        {
            float foot = Foot, top = -Height / 2f, k = Fit(foot);
            float hour = Mode == Scene.Opening ? EveningHour : Mode == Scene.Site ? 11f : Hour;
            _square.SetTime(hour);
            float night = _square.Night;

            // Saat başı gösterisinde kamera balkona yaklaşır
            float z = Lerp(1f, 1.95f, Smooth(_zoom)), focus = foot + (TowerArt.StepY(_t.choice, TowerArt.HouseStep(_t.choice)) - 150f) * k, mid = -40f;
            D.Save();
            D.Translate(0f, Lerp(0f, mid, Smooth(_zoom)));
            D.Scale(z, z);
            D.Translate(0f, -Lerp(0f, focus, Smooth(_zoom)));

            _square.Draw(D, foot, top, Height / 2f, Clock);
            var look = TowerArt.Look.Day(_t.choice, Mode == Scene.Opening ? EveningHour : Hour, Mode == Scene.Opening ? 6f : Minute);
            look.Tint = _square.Tint;
            float flood = Mode == Scene.Done ? night : Mode == Scene.Opening ? (float)_lit / TowerArt.Steps(_t.choice) : 0f;
            if (flood > 0f) look.Tint = TowerArt.Mix(look.Tint, 0xFFE6BC, 0.42f * flood); // projektörler
            look.Clock = Clock;
            look.Show = _show;
            look.Bell = MathF.Sin(Clock * 4.4f) * _swing;
            if (Mode == Scene.Site) look.Built = _t.StarsOf(TowerJob.Insaat) > 0 ? look.Built : 0;
            look.Lights = Mode == Scene.Done ? (night > 0.2f ? 99f * night : 0f) : Mode == Scene.Opening ? _lit : 0f;
            if (Mode == Scene.Done && night > 0.2f && night < 0.99f) look.Lights = night * look.Built;

            D.Save();
            D.Translate(0f, foot);
            D.Scale(k, k);
            if (Mode == Scene.Site && look.Built == 0) Pit();
            bool covered = Mode == Scene.Opening ? !_dropped : Mode == Scene.Site && _t.StarsOf(TowerJob.Makine) > 0;
            if (!covered) TowerArt.Draw(D, _t.choice, look);
            if (covered || Mode == Scene.Opening && _shown < 1f) Cover(TowerArt.Height(_t.choice) - 10f);
            D.Restore();

            if (_swing > 0.04f) Waves(foot, k);
            if (Mode == Scene.Opening)
            {
                if (_dropped) DrawParticles(true);
                if (!_dropped) Rope();
                Mayor();
            }
            else _square.People(D, foot);
            if (Mode == Scene.Site && look.Built == 0) Workers(foot);
            D.Restore();
            if (Mode == Scene.Opening) Crowd();
        }

        private void Waves(float foot, float k)
        {
            float y = foot - (TowerArt.Height(_t.choice) - TowerArt.RoofUp * 0.6f) * k;
            for (int i = 0; i < 3; i++)
            {
                float q = (Clock * 0.8f + i / 3f) % 1f, a = (1f - q) * _swing * 2f;
                D.Arc(0f, y, 170f * k + q * 190f, 6f * (1f - q) + 1f, -0.6f, 0.6f, C(0xFFF2C0, a));
                D.Arc(0f, y, 170f * k + q * 190f, 6f * (1f - q) + 1f, MathF.PI - 0.6f, MathF.PI + 0.6f, C(0xFFF2C0, a));
            }
        }

        /// <summary>Şantiye: temel çukuru, taş yığınları, çit.</summary>
        private void Pit()
        {
            D.Box(-250f, -26f, 500f, 40f, 8f, C(0x8C8474));
            D.Box(-246f, -30f, 492f, 34f, 8f, C(0xBDB5A3));
            for (int i = 0; i < 9; i++) D.Rect(-232f + i * 56f, -70f, 7f, 44f, C(0x9A6A4A));
            for (int j = 0; j < 3; j++)
                for (int i = 0; i < 4 - j; i++)
                {
                    float x = -470f + j * 26f + i * 52f, y = -4f - j * 32f;
                    D.Box(x, y - 32f, 50f, 31f, 4f, C(0xA98E60));
                    D.Box(x + 1f, y - 32f, 48f, 26f, 4f, C(0xE2CDA4));
                }
            for (int i = 0; i < 10; i++) D.Box(-300f + i * 62f, 30f, 56f, 22f, 3f, C(i % 2 == 0 ? 0xF2C443 : 0x2E3A3E));
            D.Rect(-302f, 26f, 620f, 5f, C(0x59626A));
        }

        private void Workers(float foot)
        {
            float t = Clock * 5f;
            _square.Person(D, -250f, foot - 16f, 1.05f, 0xE0803B, 0xDDA77B, 0x2A1D15, 1f, 0f, MathF.Sin(t * 0.4f) > 0.3f, true);
            _square.Person(D, 236f, foot - 12f, 1.05f, 0x3E6FA3, 0xF2C9A1, 0x5A3A22, -1f, MathF.Sin(t) * 5f, false, true);
        }

        private static readonly float[] CoverHalf = { 240f, 216f, 178f, 170f, 208f, 216f, 208f, 176f, 112f, 24f }, CoverAt = { 0f, 0.12f, 0.24f, 0.4f, 0.5f, 0.66f, 0.77f, 0.87f, 0.95f, 1f };

        /// <summary>Kırmızı örtü: çekildikçe buruşur, sonra yere iner.</summary>
        private void Cover(float h)
        {
            float fall = _dropped ? Smooth(_shown) * _shown : 0f, tall = h * (1f - fall) + 60f * fall, spread = 1f + 0.42f * fall, wob = (_holding ? 7f : 2.5f) + 16f * fall;
            const int folds = 12;
            uint Shade(int i, float dark) => C(TowerArt.Mix(TowerArt.Mix(0x8E1A22, 0xD93A3C, 0.5f + 0.5f * MathF.Cos(i * 2.1f)), 0x3A0A14, dark));
            for (int n = 0; n + 1 < CoverAt.Length; n++)
            {
                float y0 = -tall * CoverAt[n], y1 = -tall * CoverAt[n + 1] - 1f;
                for (int i = 0; i < folds; i++)
                {
                    float u0 = i * 2f / folds - 1f, u1 = (i + 1) * 2f / folds - 1f;
                    float x0 = Wave(u0, n), x1 = Wave(u1, n), x2 = Wave(u1, n + 1), x3 = Wave(u0, n + 1);
                    D.Poly(Shade(i, 0.12f + 0.26f * MathF.Abs(u0 + 0.35f)), x0, y0, x1, y0, x2, y1, x3, y1);
                }
            }
            float Wave(float u, int n) => u * CoverHalf[n] * spread * (1f + 0.02f * MathF.Sin(n * 2f)) + MathF.Sin(Clock * 3.4f + n * 1.3f + u * 3f) * wob * (n == 0 ? 0.3f : 1f);
            // Altın saçak ve kurdele
            for (int i = 0; i < 24; i++) D.Disc(Wave(i / 11.5f - 1f, 0), 2f, 10f, C(GoldLight));
            if (fall > 0.05f) return;
            float by = -tall * 0.5f;
            D.Poly(C(0xD69B22), -Wave(1f, 4) - 6f, by - 18f, Wave(1f, 4) + 6f, by - 18f, Wave(1f, 4) + 6f, by + 18f, -Wave(1f, 4) - 6f, by + 18f);
            D.Rect(-Wave(1f, 4) - 4f, by - 16f, Wave(1f, 4) * 2f + 8f, 9f, C(0xFFE79A));
            for (int s = -1; s <= 1; s += 2)
            {
                D.Poly(C(0xB07C14), 0f, by, s * 118f, by - 66f, s * 104f, by + 52f);
                D.Poly(C(GoldLight), 0f, by - 6f, s * 104f, by - 58f, s * 92f, by + 34f);
                D.Poly(C(0xD69B22), s * 8f, by + 10f, s * 64f, by + 150f, s * 26f, by + 158f);
            }
            D.Disc(0f, by, 30f, C(0xB07C14));
            D.Disc(0f, by - 3f, 26f, C(0xFFE79A));
        }

        /// <summary>Çekilecek ip: tepeden iner, ucunda püskül.</summary>
        private void Rope()
        {
            var p = RopePos;
            float top = Foot - (TowerArt.Height(_t.choice) - 60f) * Fit(Foot), sway = _holding ? 0f : MathF.Sin(Clock * 1.8f) * 8f;
            D.Zig(11f, C(0x6E4A14), 60f, top, p.X + sway, p.Y);
            D.Zig(6f, C(0xE8C060), 60f, top, p.X + sway, p.Y);
            float x = p.X + sway, glow = 0.35f + 0.2f * MathF.Sin(Clock * 4f);
            D.Glow(x, p.Y + 40f, 30f, 120f, C(GoldLight, glow));
            D.Disc(x, p.Y, 24f, C(0x8A5E10));
            D.Disc(x, p.Y - 2f, 20f, C(GoldLight));
            D.Poly(C(0x9A2422), x - 20f, p.Y + 16f, x + 20f, p.Y + 16f, x + 36f, p.Y + 96f, x - 36f, p.Y + 96f);
            for (int i = 0; i < 6; i++) D.Zig(5f, C(0xD93A3C), x - 15f + i * 6f, p.Y + 20f, x - 28f + i * 11.2f, p.Y + 98f);
            D.Box(x - 24f, p.Y + 12f, 48f, 16f, 7f, C(GoldLight));
        }

        private void Mayor()
        {
            float y = Foot + 190f, x = -330f;
            D.Box(x - 118f, y - 6f, 236f, 150f, 10f, C(0x4A2A16));
            D.Box(x - 112f, y, 224f, 140f, 8f, C(0x7A4A24));
            _mayor.Bust(D, x, y + 2f, 300f, _dropped ? "bigsmile" : "happy", Clock % 3.4f < 0.12f, 1f, MathF.Sin(Clock * (_dropped ? 6f : 1.6f)) * 0.03f);
            D.Box(x - 126f, y - 4f, 252f, 24f, 8f, C(0xB9793E));
            if (_since > 0.4f || !_dropped) Bubble(x + 40f, y - 330f, _dropped ? "Yaşa usta!" : "Çek ustam, çek!");
        }

        private void Bubble(float x, float y, string text)
        {
            D.Box(x - 130f, y - 38f, 260f, 76f, 30f, C(0x000000, 0.25f));
            D.Box(x - 130f, y - 44f, 260f, 76f, 30f, C(0xFFFBF0));
            D.Poly(C(0xFFFBF0), x - 60f, y + 26f, x - 14f, y + 26f, x - 52f, y + 58f);
            D.Text(text, x, y - 7f, 33, C(0x4A2E1C), 0, false, 232f);
        }

        private void Crowd()
        {
            float low = Height / 2f + 14f, joy = _dropped ? 1f : 0.25f;
            for (int i = 0; i < 2; i++)
            {
                float hop = MathF.Abs(MathF.Sin(Clock * (4.4f + i) + i)) * 20f * joy;
                D.Img("Kule/crowd" + (1 - i), i == 0 ? 24f : -10f, low - (i == 0 ? 74f : 0f) - hop, 1080f, 265f, 0f, 1f, 0.5f, 1f, 1f, 1f, C(TowerArt.Mix(_square.Tint, 0xFFFFFF, 0.12f + 0.4f * Clamp01(_lit / 5f))));
            }
        }

        protected override void Over()
        {
            if (Mode != Scene.Opening || _dropped || Used) return;
            var p = RopePos;
            float t = Clock * 0.6f % 1f;
            Hand(p.X, p.Y + 40f + Smooth(t) * 230f, true);
        }
    }

    /// <summary>Haritadaki kule: aynı çizim, küçücük. Şantiyede temel ve iskele, bitince gerçek saat ve gece ışıkları.</summary>
    public sealed class MiniTowerIcon : MiniPlay
    {
        private readonly TowerState _t;
        public float Hour = 10f, Minute = 9f;
        /// <summary>Konmuş parça sayısı (-1: hepsi). Örtülü kule için Covered.</summary>
        public int Built = -1;
        public bool Covered;

        public MiniTowerIcon(TowerState tower, int seed) : base(seed)
        {
            _t = tower;
            Limit = 1e9f;
            Used = true;
        }

        protected override void Tick(float dt) { }

        protected override void Draw()
        {
            float h = TowerArt.Height(_t.choice), k = (Height - 24f) / Lerp(h, 1600f, 0.45f);
            D.Box(-230f * k, Height / 2f - 20f, 460f * k, 18f, 9f, C(0x000000, 0.3f));
            D.Save();
            D.Translate(0f, Height / 2f - 10f);
            D.Scale(k, k);
            var look = TowerArt.Look.Day(_t.choice, Hour, Minute);
            if (Built >= 0) look.Built = Math.Min(Built, look.Built);
            bool night = Hour < 6f || Hour > 19f;
            if (night && !Covered && Built < 0) look.Lights = 99f;
            if (!Covered) TowerArt.Draw(D, _t.choice, look);
            if (look.Built == 0) Yard();
            if (Covered)
            {
                D.Poly(C(0x5A1218), -246f, 0f, 246f, 0f, 216f, -h * 0.74f, 130f, -h * 0.94f, 0f, -h - 16f, -130f, -h * 0.94f, -216f, -h * 0.74f);
                D.Poly(C(0xB32A30), -232f, -6f, 232f, -6f, 202f, -h * 0.74f, 120f, -h * 0.93f, 0f, -h, -120f, -h * 0.93f, -202f, -h * 0.74f);
                D.Poly(C(0xD93A3C), -150f, -6f, -40f, -6f, -10f, -h * 0.98f, -80f, -h * 0.94f, -130f, -h * 0.74f);
                D.Poly(C(0xD93A3C), 60f, -6f, 130f, -6f, 110f, -h * 0.74f, 60f, -h * 0.94f, 24f, -h * 0.97f);
                D.Rect(-214f, -h * 0.46f, 428f, 46f, C(GoldLight));
            }
            D.Restore();
        }

        /// <summary>Haritadaki şantiye: kule vinci, kancasında taş, yanında temel.</summary>
        private void Yard()
        {
            uint edge = C(0x4A3410), yellow = C(0xF2C443), deep = C(0xD69B22);
            D.Box(-300f, -90f, 420f, 90f, 14f, edge);
            D.Box(-288f, -80f, 396f, 74f, 10f, C(0xE2CDA4));
            for (int i = 0; i < 3; i++) D.Rect(-190f + i * 100f, -80f, 10f, 74f, C(0xB59A6C));
            D.Rect(158f, -980f, 104f, 980f, edge);
            D.Rect(170f, -980f, 80f, 972f, yellow);
            for (int i = 0; i < 8; i++) D.Zig(16f, deep, 176f, -40f - i * 120f, 244f, -140f - i * 120f);
            D.Rect(-412f, -1072f, 844f, 104f, edge);
            D.Rect(-400f, -1060f, 820f, 80f, yellow);
            for (int i = 0; i < 6; i++) D.Zig(16f, deep, -390f + i * 96f, -986f, -342f + i * 96f, -1054f, -294f + i * 96f, -986f);
            D.Box(330f, -1000f, 116f, 150f, 10f, edge);
            D.Box(342f, -990f, 92f, 128f, 8f, C(0x8E99A2));
            D.Poly(edge, 150f, -1060f, 270f, -1060f, 210f, -1220f);
            D.Poly(yellow, 172f, -1064f, 248f, -1064f, 210f, -1180f);
            D.Rect(-250f, -980f, 18f, 330f, C(0x2E363B));
            D.Box(-352f, -664f, 222f, 172f, 12f, edge);
            D.Box(-340f, -652f, 198f, 148f, 8f, C(0xC76A4C));
            D.Rect(-340f, -584f, 198f, 12f, C(0xF0DCC0));
        }
    }
}
