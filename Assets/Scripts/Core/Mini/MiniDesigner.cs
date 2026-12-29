using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Kendi saatinin tasarım stüdyosu. Saat tokasından ucuna bütün kayışıyla spot ışığında durur; istersen bileğine takar,
    /// istersen parçalarına ayırıp bakarsın. Altta beş parçanın sekmesi, renk süzgeci ve parçaların dizildiği tepsi. Parça
    /// seçince eskisi fırlar, yenisi yerine oturur; parçalar yakıştıkça yıldızlar artar. Zar bütün parçaları karıştırır.
    /// Seçilenler Parts dizisine yazılır, her değişiklikte Changed çağrılır.
    /// </summary>
    public sealed class MiniDesigner : MiniPlay
    {
        public sealed class Option
        {
            public string Id, Name, Note;
            public int Tier;
            public bool InStock, Missing; // Missing: ne kutuda var ne sipariş edilir
        }

        /// <summary>Saatin duruşu: boydan boya, bilekte, parçaları ayrılmış.</summary>
        public enum View { Tam, Bilek, Parca }

        private const int K = Crafting.PartCount;
        private const float CardW = 218f, Pitch = 232f, CardH = 268f, DotPitch = 66f;
        private static readonly string[] Tabs = { "KASA", "BEZEL", "KADRAN", "İBRE", "KAYIŞ" };
        private static readonly int[] TierColors = { 0x9AA4B2, 0x4CAF7A, 0x4A90E2, 0x9C6ADE, 0xE8B830, 0xF0466E };
        // Sınıf yükseldikçe arkadaki ışık değişir
        private static readonly int[] Lights = { 0xC9B490, 0x7FB8A6, 0x79A6DC, 0xA98BE0, 0xF0C465, 0xF08A9A };

        public readonly string[] Parts;
        public readonly List<Option>[] Options;
        /// <summary>Seçili sekme.</summary>
        public int Kind { get; private set; }
        public View Mode { get; private set; }
        /// <summary>Renk süzgeci (Tint); -1: hepsi.</summary>
        public int Filter { get; private set; } = -1;
        /// <summary>Raftaki parçalar (süzgeçten geçenler).</summary>
        public readonly List<Option> Shelf = new List<Option>();
        public HarmonyNote Match { get; private set; }

        public Action Changed, Rename;
        // Yazılanlar; ekran doldurur
        public string Title = "", Brand = "", WorthLabel = "DEĞERİ";
        public int Tier;
        /// <summary>Saatin değeri, kasadan çıkacak para, kâr (hepsi TL).</summary>
        public long Worth, Cost, Gain;
        /// <summary>Bu saat burada yapılamıyor: masraf ve kazanç yazılmaz.</summary>
        public bool NoQuote;
        /// <summary>Zar yalnız burada yapılabilen saatleri versin.</summary>
        public Func<WatchModel, bool> Fits;

        /// <summary>Çentik payı (sahne biriminde): duvar altından geçer, yazılar aşağıda başlar.</summary>
        public float TopInset;

        private readonly Func<string[], WatchModel> _build;
        private readonly List<int> _tints = new List<int>();
        private readonly string[] _mix = new string[K];

        // Yerleşim
        private float _top, _floor, _tabY, _dotY, _trayY, _mid, _armK, _u0, _u1, _u2;

        // Raf
        private float _scroll, _speed, _downX, _downY, _moved, _swipe;
        private bool _drag, _press, _stage;

        // Saat
        private MiniWatch _now, _old;
        private int _swapK = -1, _swapDir = 1;
        private float _swap = 1f, _thump, _open = 1f, _wrist, _tabT = 9f, _dice, _roll = -1f, _rollTick, _gleam = -1f, _shine = 4f;
        private int _settled;
        private string[] _final;
        private float _score, _tier;
        private readonly double[] _money = new double[3]; // etiketlerdeki sayılar akarak değişir
        private string _say = "";
        private float _sayT = 99f;

        public MiniDesigner(string[] parts, List<Option>[] options, Func<string[], WatchModel> build, int seed) : base(seed)
        {
            Limit = 1e9f; // süresiz: tasarım istediğin kadar sürer
            Parts = parts;
            Options = options;
            _build = build;
            Array.Copy(parts, _mix, K);
            _now = MiniWatch.Parted(build(parts));
            Match = Harmony.Rate(parts);
            _score = Match?.Stars ?? 0;
            _tier = _now != null ? (int)_now.Model.Tier : 0;
            Kind = (int)PartKind.Kadran;
            Refill();
            _scroll = Clamp(IndexOf(Kind), MinScroll, MaxScroll);
        }

        // ------------------------------------------------------------------
        //  Yerler

        private const float ArmHalf = 192f, WristReach = 236f; // kolun yarı kalınlığı (çizimin pikseli), bilekte görünen kayış

        protected override void Layout()
        {
            _top = -Height / 2f + TopInset;
            float low = Height / 2f;
            _trayY = low - 14f - CardH / 2f;
            _dotY = _trayY - CardH / 2f - 44f;
            _tabY = _dotY - 36f - 54f;
            _floor = _tabY - 54f - 124f; // tezgâhın üst kenarı
            float high = _top + 186f, room = _floor - 22f - high;
            _mid = high + room / 2f;
            _u0 = MathF.Min(1.85f, room / (MiniWatch.StrapEnd * 2f));
            _armK = MathF.Min(1.36f, room / 520f);
            _u1 = ArmHalf * _armK / WristReach;
            _u2 = MathF.Min(1.36f, room / 760f);
        }

        public MiniVec TabPos(int kind) => new MiniVec((kind - 2) * 200f, _tabY);
        public MiniVec DicePos => new MiniVec(434f, _top + 74f);
        public MiniVec ViewPos(View v) => new MiniVec(440f, _mid + 6f + ((int)v - 1) * 124f);
        public MiniVec TitlePos => new MiniVec(0f, _top + 86f);
        public MiniVec CardPos(int i) => new MiniVec((i - _scroll) * Pitch, _trayY);
        /// <summary>Süzgeç noktası: 0 hepsi, sonra bu parçada bulunan renkler.</summary>
        public MiniVec DotPos(int i) => new MiniVec((i - _tints.Count / 2f) * DotPitch, _dotY);
        public int DotCount => _tints.Count;

        private int IndexOf(int kind)
        {
            for (int i = 0; i < Options[kind].Count; i++)
                if (Options[kind][i].Id == Parts[kind]) return i;
            return 0;
        }

        private int ShelfIndex()
        {
            for (int i = 0; i < Shelf.Count; i++)
                if (Shelf[i].Id == Parts[Kind]) return i;
            return -1;
        }

        private static Tint TintOf(Option o, int kind) => Harmony.Of(Catalog.Get(o.Id), (PartKind)kind);

        /// <summary>Rafı ve renk noktalarını seçili parçaya göre doldurur.</summary>
        private void Refill()
        {
            _tints.Clear();
            Shelf.Clear();
            var seen = new bool[Harmony.TintCount];
            foreach (var o in Options[Kind])
            {
                var t = TintOf(o, Kind);
                seen[(int)t] = true;
                if (Filter < 0 || (int)t == Filter) Shelf.Add(o);
            }
            for (int i = 0; i < seen.Length; i++) if (seen[i]) _tints.Add(i);
            if (_tints.Count < 2) _tints.Clear();
        }

        // ------------------------------------------------------------------
        //  Seçimler

        public void Open(int kind)
        {
            Kind = kind;
            Filter = -1;
            Refill();
            _scroll = Clamp(IndexOf(kind), MinScroll, MaxScroll);
            _speed = 0f;
            _tabT = 0f;
            Play(MiniSfx.Tick, 1.1f);
        }

        public void SetFilter(int tint)
        {
            Filter = tint;
            Refill();
            int at = ShelfIndex();
            _scroll = Clamp(at < 0 ? 0f : at, MinScroll, MaxScroll);
            _speed = 0f;
            Play(MiniSfx.Tick, 1.3f);
        }

        public void Show(View v)
        {
            if (Mode == v) return;
            Mode = v;
            Play(MiniSfx.Whoosh, v == View.Tam ? 1f : 1.2f, 0.5f);
        }

        // Raf uçlarında ilk ve son kart kenara yaslanır; az kart varsa ortada toplanır.
        private const float EdgeCards = (510f - 16f - CardW / 2f) / Pitch;
        private float MinScroll => MathF.Min(EdgeCards, (Shelf.Count - 1) / 2f);
        private float MaxScroll => MathF.Max(Shelf.Count - 1 - EdgeCards, (Shelf.Count - 1) / 2f);

        public void Choose(int kind, int index) => Pick(kind, Options[kind][index]);

        private void Pick(int kind, Option o)
        {
            if (_roll >= 0f || o.Id == Parts[kind]) return;
            if (o.Missing)
            {
                Play(MiniSfx.Buzz, 1f, 0.5f);
                Say("O parça şu an bulunmuyor.");
                return;
            }
            _swapDir = IndexOf(kind) <= Options[kind].IndexOf(o) ? 1 : -1;
            Parts[kind] = o.Id;
            _old = _now;
            _now = MiniWatch.Parted(_build(Parts));
            _swapK = kind;
            _swap = 0f;
            Play(MiniSfx.Whoosh, 1.25f, 0.45f);
            Match = Harmony.Rate(Parts);
            Changed?.Invoke();
        }

        /// <summary>Zar: bütün parçalar değişir (bulunmayanlar hariç); birkaç deneme arasından yakışanı bulur.</summary>
        public void Shuffle()
        {
            if (_roll >= 0f) return;
            var pool = new List<Option>[K];
            for (int k = 0; k < K; k++) pool[k] = Options[k].FindAll(o => !o.Missing);
            foreach (var p in pool) if (p.Count == 0) return;
            string[] best = null;
            int score = 0;
            for (int n = 0, good = 0; n < 60 && good < 9; n++)
            {
                var a = new string[K];
                for (int k = 0; k < K; k++) a[k] = pool[k][Rng.Next(pool[k].Count)].Id;
                int s = Harmony.Rate(a)?.Score ?? 0;
                var m = Fits != null ? _build(a) : null;
                if (m != null && !Fits(m)) s -= 200; // burada yapılamaz: ancak başka çare yoksa
                else good++;
                if (best != null && s <= score) continue;
                score = s;
                best = a;
            }
            _final = best;
            Array.Copy(Parts, _mix, K);
            Array.Copy(best, Parts, K);
            _roll = 0f;
            _rollTick = 0f;
            _settled = 0;
            _swapK = -1;
            _swap = 1f;
            _dice = 1f;
            _sayT = 99f;
            _score = 0f;
            Play(MiniSfx.Whoosh, 0.9f);
            Match = Harmony.Rate(Parts);
            Changed?.Invoke();
            if (Filter >= 0) SetFilter(-1);
        }

        private void Say(string text)
        {
            _say = text;
            _sayT = 0f;
        }

        // ------------------------------------------------------------------
        //  Dokunma

        private static bool Near(MiniVec p, MiniVec q, float r) => MiniVec.Dist(p, q) < r;

        protected override void Down(MiniVec p)
        {
            _press = true;
            _downX = p.X;
            _downY = p.Y;
            _moved = 0f;
            _swipe = 0f;
            _drag = p.Y > _trayY - CardH / 2f - 6f;
            _stage = p.Y < _floor && MathF.Abs(p.X) < 380f;
            if (_drag) _speed = 0f;
        }

        protected override void Move(MiniVec p, MiniVec d)
        {
            _moved = MathF.Max(_moved, MathF.Max(MathF.Abs(p.X - _downX), MathF.Abs(p.Y - _downY)));
            if (_drag && _moved > 10f)
            {
                _scroll = Clamp(_scroll - d.X / Pitch, MinScroll - 0.6f, MaxScroll + 0.6f);
                _speed = Lerp(_speed, -d.X / Pitch * 60f, 0.4f);
            }
            else if (_stage) _swipe = p.X - _downX;
        }

        protected override void Up(MiniVec p)
        {
            _press = false;
            bool drag = _drag;
            _drag = false;
            if (_moved > 24f)
            {
                // Saati yana kaydır: sıradaki parça
                if (!drag && _stage && MathF.Abs(_swipe) > 80f && MathF.Abs(p.Y - _downY) < 190f) Step(_swipe < 0f ? 1 : -1);
                _swipe = 0f;
                return;
            }
            _swipe = 0f;
            if (drag)
            {
                int i = (int)MathF.Round(p.X / Pitch + _scroll);
                if (i >= 0 && i < Shelf.Count && MathF.Abs(CardPos(i).X - p.X) < CardW / 2f) Pick(Kind, Shelf[i]);
                return;
            }
            if (Near(p, DicePos, 74f)) { Shuffle(); return; }
            for (int v = 0; v < 3; v++) if (Near(p, ViewPos((View)v), 60f)) { Show((View)v); return; }
            for (int k = 0; k < K; k++)
            {
                var t = TabPos(k);
                if (MathF.Abs(p.X - t.X) < 98f && MathF.Abs(p.Y - t.Y) < 56f) { Open(k); return; }
            }
            if (_tints.Count > 0 && MathF.Abs(p.Y - _dotY) < 38f)
                for (int i = 0; i <= _tints.Count; i++)
                    if (MathF.Abs(p.X - DotPos(i).X) < DotPitch / 2f) { SetFilter(i == 0 ? -1 : _tints[i - 1]); return; }
            if (p.Y < _top + 118f && MathF.Abs(p.X) < 320f) { Rename?.Invoke(); return; }
            // Yıldızlara dokununca neyin yakışıp yakışmadığı yazar
            if (p.Y < _top + 182f && MathF.Abs(p.X) < 320f) { if (Match != null) Say(Match.Comment); return; }
            if (_stage) Touch(p);
        }

        /// <summary>Rafta sıradaki / önceki parça.</summary>
        private void Step(int dir)
        {
            if (Shelf.Count == 0) return;
            int at = ShelfIndex();
            for (int n = 1; n <= Shelf.Count; n++)
            {
                var o = Shelf[((at + dir * n) % Shelf.Count + Shelf.Count) % Shelf.Count];
                if (o.Missing) continue;
                Pick(Kind, o);
                break;
            }
            int now = ShelfIndex();
            if (now >= 0) _aim = Clamp(now, MinScroll, MaxScroll);
        }

        private float _aim = -1f;

        /// <summary>Saatin üstündeki parçaya dokununca onun sekmesi açılır.</summary>
        private void Touch(MiniVec p)
        {
            if (_now == null) return;
            if (Mode == View.Parca)
            {
                int best = -1;
                float near = 180f;
                for (int k = 0; k < K; k++)
                {
                    float d = MathF.Abs(p.Y - LayerY(Order(k)));
                    if (d >= near) continue;
                    near = d;
                    best = k;
                }
                if (best >= 0) Open(best);
                return;
            }
            float u = Mode == View.Bilek ? _u1 : _u0, x = p.X / u, y = (p.Y - _mid) / u, r = MathF.Sqrt(x * x + y * y);
            int kind = r < _now.DialRadius * 0.4f ? (int)PartKind.Ibre : r < _now.DialRadius ? (int)PartKind.Kadran : r < _now.DialRadius + 24f ? (int)PartKind.Bezel
                : r < _now.Reach(x, y) + 14f ? (int)PartKind.Kasa : MathF.Abs(x) < 75f ? (int)PartKind.Kayis : -1;
            if (kind >= 0) Open(kind);
        }

        // ------------------------------------------------------------------

        protected override void Tick(float dt)
        {
            _tabT += dt;
            _sayT += dt;
            _dice = MathF.Max(0f, _dice - dt * 1.1f);
            _thump = MathF.Max(0f, _thump - dt * 4f);
            float want = Mode == View.Parca || _roll >= 0f ? 1f : 0f;
            _open = MathF.Abs(want - _open) < 0.002f ? want : Lerp(_open, want, Rate(want > 0f ? 9f : 7f, dt));
            _wrist = Lerp(_wrist, Mode == View.Bilek && _roll < 0f ? 1f : 0f, Rate(9f, dt));
            _score = Approach(_score, _roll >= 0f ? 0f : Match?.Stars ?? 0, dt * 6f);
            Count(0, Worth, dt);
            Count(1, Cost, dt);
            Count(2, Gain, dt);
            if (_now != null) _tier = Lerp(_tier, (int)_now.Model.Tier, Rate(4f, dt));

            if (_swap < 1f)
            {
                float before = _swap;
                _swap = MathF.Min(1f, _swap + dt * 3.4f);
                if (before < 0.72f && _swap >= 0.72f) Land();
            }
            if (_roll >= 0f) Roll(dt);

            // Işık arada bir camın üstünden geçer
            _shine -= dt;
            if (_shine < 0f)
            {
                _shine = Rand(4f, 7f);
                _gleam = 0f;
            }
            if (_gleam >= 0f) _gleam = _gleam > 1f ? -1f : _gleam + dt * 0.9f;
            if (_tier > 3.6f && Chance(dt * 1.6f)) Twinkle(Rand(-300f, 300f), _mid + Rand(-300f, 260f), 1, 10f);

            if (_drag && _press) return;
            if (_aim >= 0f)
            {
                _scroll = Lerp(_scroll, _aim, Rate(10f, dt));
                if (MathF.Abs(_scroll - _aim) < 0.01f) _aim = -1f;
                return;
            }
            _scroll += _speed * dt;
            _speed *= MathF.Exp(-3.6f * dt);
            float edge = Clamp(_scroll, MinScroll, MaxScroll);
            _scroll = Lerp(_scroll, edge, Rate(_scroll != edge ? 12f : 0f, dt));
        }

        private void Count(int i, long to, float dt)
        {
            _money[i] += (to - _money[i]) * Rate(9f, dt);
            if (Math.Abs(to - _money[i]) < Math.Abs(to) * 0.004 + 1.0) _money[i] = to;
        }

        /// <summary>Yeni parça yerine oturdu.</summary>
        private void Land()
        {
            _thump = 1f;
            Play(MiniSfx.Thud, 1.35f, 0.7f);
            Play(MiniSfx.Ding, 1.25f, 0.35f);
            if (Mode == View.Parca) return;
            float u = Mode == View.Bilek ? _u1 : _u0;
            for (int i = 0; i < 12; i++)
            {
                float a = i * Tau / 12f + Rand(-0.2f, 0.2f), r = 150f * u;
                var q = Part(MathF.Cos(a) * r, _mid + MathF.Sin(a) * r, MathF.Cos(a) * 240f, MathF.Sin(a) * 240f, C(Pick(0xFFF6D8, GoldLight)), Rand(4f, 8f), Rand(0.3f, 0.5f));
                q.Grow = 0f;
            }
            if (Match != null && Match.Stars == 5) Twinkle(0f, _mid, 16, 260f);
        }

        /// <summary>Zar atıldı: parçalar döner, alttan üste birer birer yerine oturur.</summary>
        private void Roll(float dt)
        {
            _roll += dt;
            _rollTick -= dt;
            if (_rollTick <= 0f)
            {
                _rollTick = 0.07f;
                for (int k = 0; k < K; k++)
                    _mix[k] = Order(k) - (Order(k) > 1 ? 1 : 0) < _settled ? _final[k] : Options[k][Rng.Next(Options[k].Count)].Id;
                _now = MiniWatch.Parted(_build(_mix)) ?? _now;
                Play(MiniSfx.Tick, 1f + _settled * 0.12f, 0.45f);
            }
            int settled = Math.Min(K, (int)((_roll - 0.35f) / 0.16f));
            if (settled > _settled)
            {
                _settled = settled;
                _rollTick = 0f;
                Play(MiniSfx.Pop, 0.9f + 0.12f * settled, 0.6f);
            }
            if (_roll < 0.35f + 0.16f * K + 0.12f) return;
            _roll = -1f;
            _now = MiniWatch.Parted(_build(Parts)) ?? _now;
            _thump = 1f;
            _gleam = 0f;
            _scroll = Clamp(ShelfIndex(), MinScroll, MaxScroll);
            Play(MiniSfx.Thud, 1.1f);
            Play(MiniSfx.Fanfare, 1.15f, 0.45f);
            Burst(0f, _mid, 26, 620f, 10f, GoldLight, White, 0x79A6DC, 0xF08A9A);
        }

        // ------------------------------------------------------------------
        //  Çizim

        private static int Mix(int a, int b, float t)
        {
            int r = (int)Lerp(a >> 16 & 255, b >> 16 & 255, t), g = (int)Lerp(a >> 8 & 255, b >> 8 & 255, t), l = (int)Lerp(a & 255, b & 255, t);
            return r << 16 | g << 8 | l;
        }

        protected override void Draw()
        {
            int light = Mix(Lights[(int)_tier], Lights[Math.Min(5, (int)_tier + 1)], _tier - (int)_tier);
            DrawRoom(light);
            DrawArm();
            DrawCounter();
            if (_now != null) DrawWatch();
            DrawTitle();
            DrawNote();
            DrawButtons();
            DrawPanel();
        }

        private void DrawRoom(int light)
        {
            float h = _floor + Height / 2f + 60f;
            D.Img("Mini/ds_wall", 0f, _floor + 40f, 1020f, MathF.Max(1500f, h), 0f, 1f, 0.5f, 1f);
            D.Rect(-510f, -Height / 2f, 1020f, 360f + TopInset, C(0x070C16, 0.75f), C(0x070C16, 0f));
            // Arkadaki ışıklı çember: parçalar pahalandıkça rengi değişir
            float y = _mid - 4f, r = MathF.Min(400f, y - _top - 190f);
            D.Glow(0f, y, r * 0.6f, r * 1.75f, C(light, 0.34f));
            D.Disc(0f, y + 8f, r + 14f, C(0x070C16, 0.5f));
            D.Disc(0f, y, r + 10f, C(0x7A5410));
            D.Disc(0f, y - 2f, r + 8f, C(0xF0CE7A));
            D.Disc(0f, y, r, C(Mix(light, 0x1C2A40, 0.52f)));
            D.Glow(0f, y - r * 0.1f, r * 0.12f, r * 0.98f, C(Mix(light, 0xFFFFFF, 0.55f), 0.85f));
            // Spot
            D.Poly(C(0xFFF3D0, 0.06f), -70f, -Height / 2f, 70f, -Height / 2f, 420f, _floor, -420f, _floor);
            D.Poly(C(0xFFF3D0, 0.06f), -40f, -Height / 2f, 40f, -Height / 2f, 280f, _floor, -280f, _floor);
        }

        /// <summary>Parçaların üst üste diziliş sırası: kayış 0, kasa 1, (makine 2), kadran 3, ibre 4, bezel 5.</summary>
        private static int Order(int kind) => kind == (int)PartKind.Kayis ? 0 : kind == (int)PartKind.Kasa ? 1 : kind == (int)PartKind.Kadran ? 3 : kind == (int)PartKind.Ibre ? 4 : 5;

        private float LayerY(int order)
        {
            // Kayış yatarken uzundur: tokası kasanın altında kalmasın diye arada geniş bir boşluk kalır
            float gap = 200f * _u2, low = _floor - 34f - MiniWatch.StrapEnd * Flat * _u2, high = _top + 200f + 142f * Flat * _u2, step = MathF.Min((low - high - gap) / 4f, 108f * _u2);
            return low - (low - high - gap - step * 4f) * 0.5f - (order == 0 ? 0f : gap + (order - 1) * step);
        }

        private const float Flat = 0.38f; // havada yatan katların basıklığı

        private void DrawWatch()
        {
            float o = Smooth(_open);
            float closed = Lerp(_u0, _u1, _wrist);
            float bump = 1f + 0.035f * MathF.Sin(_thump * MathF.PI);
            if (o < 0.02f) Closed(closed * bump);
            else Exploded(o, closed);
        }

        /// <summary>Kayışın görünen boyu: bilekte kolun altına döner.</summary>
        private float Reach => _wrist < 0.01f ? MiniWatch.StrapEnd : Lerp(MiniWatch.StrapEnd + 60f, WristReach, _wrist);

        /// <summary>Toplu saat: boydan boya ya da bilekte.</summary>
        private void Closed(float u)
        {
            float t = _swap, reach = Reach, x = _swipe * 0.16f;
            bool swap = t < 1f && _swapK >= 0;
            float land = Ease(Clamp01(t / 0.72f));
            if (swap && _swapK == (int)PartKind.Kayis)
            {
                if (t < 0.5f) _old?.Band(D, x - _swapDir * 700f * Ease(t * 2f), _mid, u, reach, 1f - t * 2f);
                _now.Band(D, x + _swapDir * 620f * (1f - land), _mid, u, reach, Clamp01(t * 3f));
            }
            else
            {
                if (_wrist < 0.5f)
                    for (int i = 1; i <= 2; i++) _now.Piece(D, PartKind.Kayis, x + 5f * i, _mid + 11f * i, u, 0, C(Black, 0.2f * (1f - _wrist * 2f)));
                _now.Band(D, x, _mid, u, reach);
            }

            D.Img("UI/shadow", x, _mid + 26f * u, 400f * u, 390f * u, 0f, 0.75f);
            for (int k = 0; k < K - 1; k++)
            {
                var kind = (PartKind)k;
                if (!swap || k != _swapK)
                {
                    // Üstteki parçalar, alttaki değişirken saydamlaşır
                    float ghost = swap && _swapK < k ? Lerp(0.25f, 1f, Clamp01((t - 0.45f) * 3f)) : 1f;
                    D.Save();
                    D.Alpha *= ghost;
                    _now.Piece(D, kind, x, _mid, u);
                    D.Restore();
                    continue;
                }
                if (t < 0.6f && _old != null)
                {
                    float q = t / 0.6f;
                    D.Save();
                    D.Translate(x - _swapDir * 520f * q, _mid - 260f * q + 620f * q * q);
                    D.Rotate(-_swapDir * 1.5f * q);
                    D.Alpha *= 1f - q * q;
                    _old.Piece(D, kind, 0f, 0f, u);
                    D.Restore();
                }
                float s = 1f + 0.75f * (1f - land);
                D.Save();
                D.Alpha *= Clamp01(t * 3f);
                if (land < 0.98f) D.Img("UI/shadow", x, _mid + 30f * u + 90f * (1f - land), 330f * u * s, 330f * u * s, 0f, 0.5f);
                _now.Piece(D, kind, x, _mid - 130f * (1f - land), u * s);
                D.Restore();
            }
            if (_gleam > 0f) Gleam(x, _mid, Round, _now.DialRadius * 1.02f * u, _gleam, 0.55f);
            // Seçilen sekmenin yeri bir kez parlar
            if (_tabT >= 0.7f) return;
            float a = 1f - _tabT / 0.7f, g = 1f + 0.1f * _tabT;
            if (Kind == (int)PartKind.Kayis) D.BoxLine(x - 72f * u, _mid - MathF.Min(reach, MiniWatch.StrapEnd) * u, 144f * u, MathF.Min(reach, MiniWatch.StrapEnd) * 2f * u, 30f, 9f, C(GoldLight, a));
            else
            {
                float rr = (Kind == (int)PartKind.Kasa ? 152f : Kind == (int)PartKind.Bezel ? _now.DialRadius + 14f : Kind == (int)PartKind.Kadran ? _now.DialRadius * 0.96f : 46f) * u * g;
                D.Ring(x, _mid, rr, rr, 10f, C(GoldLight, a));
            }
        }

        /// <summary>Parçaları ayrılmış saat: katlar yatık durur, üst üste havada süzülür. o: 0 kapalı, 1 açık.</summary>
        private void Exploded(float o, float closed)
        {
            float u = Lerp(closed, _u2, o), flat = Lerp(1f, Flat, o), idle = o * 5f;
            bool swap = _swap < 1f && _swapK >= 0;
            for (int n = 0; n < 6; n++)
            {
                float y = Lerp(_mid, LayerY(n) + MathF.Sin(Clock * 1.7f + n * 0.8f) * idle, o);
                int kind = n == 0 ? (int)PartKind.Kayis : n == 1 ? (int)PartKind.Kasa : n == 3 ? (int)PartKind.Kadran : n == 4 ? (int)PartKind.Ibre : n == 5 ? (int)PartKind.Bezel : -1;
                bool pick = kind == Kind && Mode == View.Parca && _roll < 0f;
                float x = 0f, fade = 1f;
                if (swap && kind == _swapK)
                {
                    float q = Ease(_swap);
                    if (_old != null && _swap < 0.6f) _old.Sheet(D, (PartKind)kind, -_swapDir * 640f * _swap, y, u, flat, o, 1f - _swap / 0.6f);
                    x = _swapDir * 640f * (1f - q);
                    fade = Clamp01(_swap * 3f);
                }
                if (pick) D.Glow(0f, y, 60f * u, 210f * u, C(GoldLight, 0.22f + 0.08f * MathF.Sin(Clock * 4f)));
                if (kind < 0)
                {
                    if (o > 0.25f) MiniWatch.Movement(D, 0f, y, u, flat, (o - 0.25f) / 0.75f, Clock);
                }
                else _now.Sheet(D, (PartKind)kind, x, y, u, flat, o, fade, Reach);
            }
            float a = Clamp01((o - 0.7f) / 0.3f);
            if (Mode != View.Parca || _roll >= 0f || a <= 0f) return;
            for (int k = 0; k < K; k++)
            {
                float y = LayerY(Order(k));
                bool on = k == Kind;
                D.Zig(3f, C(on ? GoldLight : 0xC8D4E6, 0.6f * a), -252f, y, -170f * u / 1.3f, y);
                D.Disc(-170f * u / 1.3f, y, 7f, C(on ? GoldLight : 0xC8D4E6, a));
                var opt = Options[k][IndexOf(k)];
                D.Text(Tabs[k], -494f, y - 19f, 24, C(on ? GoldLight : 0x9FB2CC, a), -1, true, 225f);
                D.Text(opt.Name, -494f, y + 12f, 30, C(White, a), -1, true, 198f);
            }
        }

        private void DrawCounter()
        {
            D.Img("Mini/ds_counter", 0f, _floor, 1020f, 240f, 0f, 1f, 0.5f, 0f);
            bool loss = Gain < 0;
            Plate(-332f, WorthLabel, "~" + Money.Format(Tidy(_money[0])), 0x2E7D46);
            Plate(0f, "MASRAFI", NoQuote ? "—" : Money.Format(Tidy(_money[1])), 0x8A5A12);
            if (NoQuote) loss = false;
            Plate(332f, loss ? "ZARARI" : "KAZANCI", NoQuote ? "—" : (loss ? "" : "+") + Money.Format(Tidy(_money[2])), loss ? 0xB03A2E : 0x24609C);
        }

        /// <summary>Akarken kuruş kuruş titremesin.</summary>
        private static long Tidy(double v)
        {
            long n = (long)Math.Round(v), a = Math.Abs(n), step = a >= 1_000_000 ? 10_000 : a >= 10_000 ? 100 : 1;
            return n / step * step;
        }

        /// <summary>Tezgâhın önündeki pirinç etiket.</summary>
        private void Plate(float x, string label, string value, int ink)
        {
            float y = _floor + 82f;
            D.Box(x - 156f, y - 35f, 312f, 78f, 14f, C(Black, 0.4f));
            D.Box(x - 156f, y - 39f, 312f, 78f, 14f, C(0x8E6A22));
            D.Box(x - 153f, y - 37f, 306f, 73f, 12f, C(0xF7EBCB));
            D.Disc(x - 143f, y, 4f, C(0x8E6A22));
            D.Disc(x + 143f, y, 4f, C(0x8E6A22));
            D.Text(label, x, y - 21f, 22, C(0x8A6A4A), 0, false, 270f);
            D.Text(value, x, y + 11f, 38, C(ink), 0, false, 270f);
        }

        private void DrawArm()
        {
            if (_wrist <= 0.01f) return;
            float k = _armK, e = Ease(_wrist) * (1f - Smooth(_open));
            D.Img("Mini/ds_arm", -1150f * (1f - e), _mid, 1240f * k, 640f * k);
        }

        /// <summary>Yıldızların altında kısa bir söz; birkaç saniyede söner.</summary>
        private void DrawNote()
        {
            float a = MathF.Min(Clamp01(_sayT / 0.16f), Clamp01((3.6f - _sayT) / 0.4f));
            if (a <= 0f || _roll >= 0f) return;
            float w = MathF.Min(900f, Wide(_say) * 16.5f + 70f), y = _top + 212f;
            D.Box(-w / 2f, y - 30f, w, 60f, 30f, C(0x070C16, 0.82f * a));
            D.Text(_say, 0f, y, 31, C(Warm, a), 0, false, w - 40f);
        }

        private void DrawTitle()
        {
            float y = _top;
            D.Text(Brand, 0f, y + 36f, 28, C(0xF0CE7A), 0, true, 560f);
            D.Text(Title, 0f, y + 88f, 56, C(White), 0, true, 560f);
            if (Rename != null)
            {
                // Kalem: adını değiştir
                float px = MathF.Min(280f, Wide(Title) * 16.9f) + 48f, py = y + 86f;
                D.Disc(px, py, 25f, C(White, 0.12f));
                D.Save();
                D.Translate(px, py);
                D.Rotate(0.78f);
                D.Box(-5f, -17f, 10f, 24f, 2f, C(GoldLight));
                D.Poly(C(0xFFF6D8), -5f, 7f, 5f, 7f, 0f, 16f);
                D.Restore();
            }
            // Sınıf ve uyum yıldızları
            float sy = y + 146f;
            string tier = Catalog.TierName((WatchTier)Math.Max(0, Math.Min(5, Tier)));
            int bonus = _roll >= 0f ? 0 : Match?.Bonus ?? 0;
            float tw = tier.Length * 16f + 46f, bw = bonus > 0 ? 92f : 0f, all = tw + 16f + 5 * 42f + (bonus > 0 ? bw + 14f : 0f), x0 = -all / 2f;
            D.Box(x0, sy - 23f, tw, 46f, 23f, C(TierColors[Math.Max(0, Math.Min(5, Tier))]));
            D.Text(tier, x0 + tw / 2f, sy, 28, C(Tier == 4 ? 0x33241A : White), 0, false, tw - 20f);
            for (int i = 0; i < 5; i++)
            {
                float x = x0 + tw + 37f + i * 42f, on = Clamp01(_score - i);
                FiveStar(x, sy + 1f, 21f, C(0x0B1422, 0.75f));
                if (on > 0f) FiveStar(x, sy + 1f, 19f * (on + 0.35f * MathF.Sin(on * MathF.PI)), C(GoldLight));
            }
            if (bonus <= 0) return;
            // Yakışan tasarım daha değerli
            float bx = x0 + all - bw;
            D.Box(bx, sy - 23f, bw, 46f, 23f, C(0x2E8F55));
            D.Text("+%" + bonus, bx + bw / 2f, sy, 28, C(White), 0, false);
        }

        /// <summary>Yazının kabaca kaç harflik yer tuttuğu (dar harfler yarım sayılır).</summary>
        private static float Wide(string s)
        {
            float n = 0f;
            foreach (char c in s) n += "iıl.,jtfr I1".IndexOf(c) >= 0 ? 0.55f : "mMwWGOÖ".IndexOf(c) >= 0 ? 1.4f : 1.05f;
            return n;
        }

        private void FiveStar(float x, float y, float r, uint c)
        {
            for (int i = 0; i < 5; i++)
            {
                float a = i * Tau / 5f - Tau / 4f, b = Tau / 10f, q = r * 0.42f;
                D.Poly(c, x, y, x + MathF.Cos(a - b) * q, y + MathF.Sin(a - b) * q, x + MathF.Cos(a) * r, y + MathF.Sin(a) * r, x + MathF.Cos(a + b) * q, y + MathF.Sin(a + b) * q);
            }
        }

        private void DrawButtons()
        {
            DrawDice();
            for (int v = 0; v < 3; v++)
            {
                var p = ViewPos((View)v);
                bool on = (int)Mode == v;
                D.Disc(p.X, p.Y + 5f, 50f, C(Black, 0.4f));
                D.Disc(p.X, p.Y, 50f, C(on ? GoldLight : 0x2A3B56));
                D.Ring(p.X, p.Y, 47f, 47f, 4f, C(on ? 0xFFF1C2 : 0x54709A));
                uint c = C(on ? OnGold : 0xE6EEF9);
                if (v == 0)
                {
                    D.Box(p.X - 17f, p.Y - 29f, 34f, 58f, 14f, C(on ? OnGold : 0xE6EEF9, 0.45f));
                    D.Disc(p.X, p.Y, 18f, c);
                    D.Disc(p.X, p.Y, 11f, C(on ? GoldLight : 0x2A3B56));
                }
                else if (v == 1)
                {
                    D.Box(p.X - 32f, p.Y - 13f, 64f, 26f, 11f, C(on ? OnGold : 0xE6EEF9, 0.45f));
                    D.Box(p.X - 9f, p.Y - 19f, 18f, 38f, 4f, c);
                    D.Disc(p.X, p.Y, 16f, c);
                    D.Disc(p.X, p.Y, 9f, C(on ? GoldLight : 0x2A3B56));
                }
                else
                    for (int i = 0; i < 3; i++)
                    {
                        float y = p.Y + 19f - i * 19f;
                        D.Poly(c, p.X - 27f, y, p.X, y - 9f, p.X + 27f, y, p.X, y + 9f);
                    }
            }
        }

        private void DrawDice()
        {
            var p = DicePos;
            float s = 39f, j = _dice > 0f ? MathF.Abs(MathF.Sin(_dice * 9f)) * 34f * _dice : 0f;
            D.Disc(p.X, p.Y + 6f, 60f, C(Black, 0.35f));
            D.Disc(p.X, p.Y, 60f, C(0x2A3B56));
            D.Ring(p.X, p.Y, 57f, 57f, 4f, C(0x54709A));
            D.Save();
            D.Translate(p.X, p.Y - j);
            D.Rotate(-0.2f + _dice * 9f);
            D.Box(-s, -s + 6f, s * 2f, s * 2f, 17f, C(0x8E241C));
            D.Box(-s, -s, s * 2f, s * 2f, 17f, C(0xE2574B));
            D.Box(-s + 6f, -s + 4f, s * 2f - 12f, 18f, 9f, C(White, 0.25f));
            for (int i = 0; i < 5; i++) D.Disc(i == 4 ? 0f : (i % 2 * 2 - 1) * 19f, i == 4 ? 0f : (i / 2 * 2 - 1) * 19f, 8f, C(White));
            D.Restore();
        }

        // ---- Alt taraf: sekmeler, renkler, tepsi

        private void DrawPanel()
        {
            float top = _tabY - 62f, low = Height / 2f;
            D.Rect(-510f, top - 14f, 1020f, 14f, C(Black, 0f), C(Black, 0.4f));
            D.Rect(-510f, top, 1020f, low - top, C(0x1A2436), C(0x0E1522));
            D.Rect(-510f, top, 1020f, 4f, C(0xC9A24A));
            for (int k = 0; k < K; k++)
            {
                var p = TabPos(k);
                bool on = k == Kind;
                float lift = on ? 4f : 0f;
                D.Box(p.X - 94f, p.Y - 48f - lift, 188f, 102f, 22f, C(Black, 0.35f));
                D.Box(p.X - 94f, p.Y - 52f - lift, 188f, 102f, 22f, C(on ? GoldLight : 0x2A3B56));
                D.Box(p.X - 91f, p.Y - 49f - lift, 182f, 96f, 20f, C(on ? 0xF8DC82 : 0x22314A));
                string id = _roll >= 0f ? _mix[k] : Parts[k];
                MiniWatch.Thumb(D, id, (PartKind)k, p.X, p.Y - 17f - lift, k == (int)PartKind.Kayis ? 78f : 60f, 60f);
                D.Text(Tabs[k], p.X, p.Y + 31f - lift, 26, C(on ? OnGold : 0xB9C8DE), 0, false, 168f);
            }
            if (_tints.Count > 0)
                for (int i = 0; i <= _tints.Count; i++)
                {
                    var p = DotPos(i);
                    bool on = i == 0 ? Filter < 0 : Filter == _tints[i - 1];
                    if (on) D.Ring(p.X, p.Y, 29f, 29f, 5f, C(GoldLight));
                    if (i > 0)
                    {
                        D.Disc(p.X, p.Y, 21f, C(Harmony.ColorOf((Tint)_tints[i - 1])));
                        D.Ring(p.X, p.Y, 20f, 20f, 3f, C(White, 0.28f));
                        D.Disc(p.X - 6f, p.Y - 7f, 5f, C(White, 0.35f));
                        continue;
                    }
                    // Hepsi: renk çarkı
                    for (int q = 0; q < 6; q++)
                    {
                        float a = q * Tau / 6f, b = a + Tau / 6f + 0.02f;
                        D.Poly(C(Harmony.ColorOf((Tint)new[] { 6, 3, 7, 8, 9, 4 }[q])), p.X, p.Y, p.X + MathF.Cos(a) * 21f, p.Y + MathF.Sin(a) * 21f,
                            p.X + MathF.Cos((a + b) / 2f) * 22f, p.Y + MathF.Sin((a + b) / 2f) * 22f, p.X + MathF.Cos(b) * 21f, p.Y + MathF.Sin(b) * 21f);
                    }
                    D.Disc(p.X, p.Y, 8f, C(0x1A2436));
                }
            for (int i = 0; i < Shelf.Count; i++)
            {
                float x = CardPos(i).X;
                if (x > -510f - CardW && x < 510f + CardW) DrawCard(Shelf[i], x);
            }
            // Rafın kenarları karanlığa karışır
            D.Poly(C(0x0E1522, 0.55f), -510f, _trayY - CardH / 2f, -494f, _trayY - CardH / 2f, -494f, _trayY + CardH / 2f, -510f, _trayY + CardH / 2f);
            D.Poly(C(0x0E1522, 0.55f), 494f, _trayY - CardH / 2f, 510f, _trayY - CardH / 2f, 510f, _trayY + CardH / 2f, 494f, _trayY + CardH / 2f);
        }

        private void DrawCard(Option o, float x)
        {
            bool on = o.Id == Parts[Kind];
            float y = _trayY, w = CardW, h = CardH, l = x - w / 2f, t = y - h / 2f;
            if (on) D.Glow(x, y, 90f, 190f, C(GoldLight, 0.3f));
            D.Box(l, t + 6f, w, h, 26f, C(Black, 0.45f));
            D.Box(l, t, w, h, 26f, C(on ? GoldLight : 0x3A4F72));
            D.Box(l + 4f, t + 4f, w - 8f, h - 8f, 23f, C(on ? 0xFFF7E0 : 0x202D44));
            // Kadife göz
            D.Box(l + 13f, t + 13f, w - 26f, 164f, 17f, C(on ? 0xE9D6A4 : 0x141D2E));
            D.Glow(x, t + 92f, 14f, 92f, C(on ? 0xFFFFFF : 0x4A6796, on ? 0.75f : 0.55f));
            uint tint = o.Missing ? C(0x808080, 0.45f) : MiniDraw.White;
            float bob = on ? MathF.Sin(Clock * 2.4f) * 3f : 0f;
            if (!o.Missing && Kind != (int)PartKind.Ibre) MiniWatch.Thumb(D, o.Id, (PartKind)Kind, x + 3f, t + 103f + bob, 144f, 144f, C(Black, 0.35f));
            MiniWatch.Thumb(D, o.Id, (PartKind)Kind, x, t + 95f + bob, 144f, 144f, Kind == (int)PartKind.Ibre && on ? C(0x3A3F46) : tint);
            D.Disc(l + 30f, t + 30f, 9f, C(TierColors[Math.Max(0, Math.Min(5, o.Tier))]));
            D.Text(o.Name, x, t + 199f, 26, C(on ? OnGold : 0xF0F4FB), 0, false, w - 22f);
            int back = o.Missing ? 0x4A2A2A : o.InStock ? 0x2E8F55 : on ? 0xE6CD8E : 0x2E4264;
            D.Box(l + 22f, t + 217f, w - 44f, 37f, 18f, C(back));
            D.Text(o.Note, x, t + 236f, 25, C(o.Missing ? 0xE0A8A0 : o.InStock ? White : on ? OnGold : 0xF5CD4E), 0, false, w - 60f);
        }
    }
}
