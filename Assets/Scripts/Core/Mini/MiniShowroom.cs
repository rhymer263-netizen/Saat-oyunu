using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Mobilyacının eşya reyonları: yana kaydırarak gezilen mağaza. Birinde semtin yedi özel eşyası, öbüründe her semtte
    /// satılan renk renk mobilyalar gerçek yerinde durur (yerdekiler platformda, tablolar duvarda, avizeler tavanda), her
    /// birinin fiyat etiketi vardır. Dokunulan eşya öne çıkar, alınan eşya kutulanıp gider.
    /// </summary>
    public sealed class MiniShowroom : MiniVenue
    {
        /// <summary>Mağazadaki bir eşyanın yeri: x mağazanın solundan, Lift alt kenarının yerden (yerdekilerde platformdan) yüksekliği.</summary>
        private readonly struct Spot
        {
            public readonly string Id;
            public readonly float X, Lift, W, H;
            public readonly int Kind; // 0 yerde (platformda), 1 duvarda, 2 tavanda asılı

            public Spot(string id, int kind, float x, float lift, float w, float h)
            {
                Id = id;
                Kind = kind;
                X = x;
                Lift = lift;
                W = w;
                H = h;
            }
        }

        /// <summary>Mağazanın havası: her semtin mobilyacısı başka döşenmiştir.</summary>
        private readonly struct Style
        {
            public readonly int Wall, Line, Base, BaseDark, Floor, FloorLine, Accent;
            public readonly int Pattern; // 0 çizgili kâğıt, 1 kemerli taş, 2 tuğla, 3 beyaz pano, 4 lacivert pano

            public Style(int pattern, int wall, int line, int skirt, int skirtDark, int floor, int floorLine, int accent)
            {
                Pattern = pattern;
                Wall = wall;
                Line = line;
                Base = skirt;
                BaseDark = skirtDark;
                Floor = floor;
                FloorLine = floorLine;
                Accent = accent;
            }
        }

        private static readonly Dictionary<string, Spot[]> Plans = new Dictionary<string, Spot[]>
        {
            { "mahalle", new[]
            {
                new Spot("semaver", 0, 545f, 0f, 150f, 300f), new Spot("bitki", 0, 735f, 0f, 160f, 250f), new Spot("guguklu", 1, 640f, 395f, 190f, 420f),
                new Spot("kedi", 0, 965f, 0f, 210f, 160f), new Spot("kanarya", 2, 960f, 400f, 180f, 340f), new Spot("tavla", 0, 1270f, 0f, 300f, 260f),
                new Spot("kasa", 0, 1555f, 0f, 150f, 160f),
            } },
            { "carsi", new[]
            {
                new Spot("sedef_sehpa", 0, 590f, 0f, 300f, 230f), new Spot("cini", 1, 590f, 380f, 250f, 300f), new Spot("ekspertiz", 0, 915f, 0f, 240f, 280f),
                new Spot("fener", 2, 920f, 460f, 260f, 340f), new Spot("sandik", 0, 1225f, 0f, 230f, 180f), new Spot("hali", 1, 1225f, 380f, 320f, 230f),
                new Spot("bakir_tabela", 1, 1500f, 360f, 170f, 320f),
            } },
            { "kadikoy", new[]
            {
                new Spot("gramofon", 0, 540f, 0f, 190f, 340f), new Spot("espresso", 0, 780f, 0f, 200f, 290f), new Spot("tuval", 1, 665f, 460f, 320f, 240f),
                new Spot("vapur", 1, 1035f, 470f, 300f, 190f), new Spot("boga", 0, 1035f, 0f, 195f, 300f), new Spot("sifreli_kasa", 1, 1300f, 110f, 180f, 220f),
                new Spot("tabela", 2, 1300f, 470f, 170f, 330f),
            } },
            { "bagdat", new[]
            {
                new Spot("koltuk", 0, 590f, 0f, 310f, 280f), new Spot("manzara", 1, 590f, 430f, 300f, 210f), new Spot("makaron", 0, 885f, 0f, 180f, 250f),
                new Spot("sertifika", 1, 890f, 440f, 220f, 150f), new Spot("dis_vitrin", 0, 1140f, 0f, 230f, 520f), new Spot("akvaryum", 0, 1425f, 0f, 240f, 660f),
                new Spot("parmak_kasa", 0, 1670f, 0f, 150f, 168f),
            } },
            { "nisantasi", new[]
            {
                new Spot("kordon", 0, 540f, 0f, 200f, 190f), new Spot("portre", 1, 540f, 380f, 210f, 260f), new Spot("piyano", 0, 905f, 0f, 430f, 340f),
                new Spot("kurma_dolabi", 1, 860f, 480f, 320f, 250f), new Spot("bust", 0, 1260f, 0f, 190f, 660f), new Spot("buyuk_kasa", 1, 1530f, 110f, 180f, 230f),
                new Spot("avize", 2, 1530f, 510f, 220f, 300f),
            } },
        };

        /// <summary>Her semtte satılan mobilyaların reyonu; tezgâh eşyaları yüksek kaidelerde.</summary>
        private static readonly Spot[] Common =
        {
            new Spot("berjer", 0, 560f, 0f, 260f, 330f), new Spot("afis", 1, 560f, 520f, 180f, 250f), new Spot("kanepe", 0, 970f, 0f, 430f, 250f),
            new Spot("raf", 1, 880f, 480f, 300f, 180f), new Spot("istasyon", 1, 1160f, 500f, 200f, 200f), new Spot("sehpa", 0, 1360f, 0f, 210f, 170f),
            new Spot("sarkit", 2, 1380f, 480f, 150f, 350f), new Spot("sandalye", 0, 1600f, 0f, 150f, 270f), new Spot("aplik", 1, 1600f, 500f, 110f, 170f),
            new Spot("halim", 0, 2030f, 0f, 560f, 150f), new Spot("ayna", 1, 1850f, 440f, 190f, 260f), new Spot("sarmasik", 2, 2140f, 480f, 190f, 330f),
            new Spot("dolap", 0, 2520f, 0f, 250f, 540f), new Spot("ayakli", 0, 2800f, 0f, 170f, 600f), new Spot("cekmece", 0, 3120f, 0f, 330f, 270f),
            new Spot("pervane", 2, 3120f, 610f, 150f, 190f), new Spot("lambader", 0, 3440f, 0f, 170f, 480f), new Spot("portmanto", 0, 3680f, 0f, 170f, 480f),
            new Spot("zeytin", 0, 3950f, 0f, 230f, 430f), new Spot("yazarkasa", 0, 4250f, 150f, 210f, 200f), new Spot("banker", 0, 4520f, 190f, 180f, 190f),
            new Spot("terazi", 0, 4790f, 150f, 210f, 180f), new Spot("fanus", 0, 5040f, 190f, 140f, 210f), new Spot("vazo", 0, 5260f, 150f, 130f, 220f),
        };

        private static readonly Dictionary<string, Style> Styles = new Dictionary<string, Style>
        {
            { "mahalle", new Style(0, 0xE8D7B4, 0xDCC79C, 0x8A5A36, 0x6B4226, 0xB27C4C, 0x96633A, 0x3F7F62) },
            { "carsi", new Style(1, 0xDDBE8C, 0xC9A56F, 0x2F6E8C, 0x235670, 0xB8744A, 0x9C5E3A, 0xC98A3A) },
            { "kadikoy", new Style(2, 0xA8573F, 0x8E4632, 0x3C4A4C, 0x2C3738, 0x8D8478, 0x777065, 0x29A08B) },
            { "bagdat", new Style(3, 0xF1EADD, 0xDDD2BE, 0xD5C8B2, 0xBFB095, 0xCBA777, 0xB48F60, 0xC9A24A) },
            { "nisantasi", new Style(4, 0x26345A, 0x3C4C78, 0x1C1D24, 0x101116, 0xDFDCD6, 0xC4C0B8, 0xD8B45A) },
        };

        private const float DeskEnd = 400f; // mağazanın girişindeki masa
        private const float Plinth = 46f;

        private readonly Spot[] _spots;
        private readonly Style _style;
        private readonly float _world;
        private readonly Dictionary<string, long> _prices = new Dictionary<string, long>();
        private readonly Dictionary<string, int> _owned = new Dictionary<string, int>(), _colors = new Dictionary<string, int>();
        private float _cam, _vel, _goal = -1f, _drag;
        private float _k = 1f, _floor;
        private bool _dragging;
        private string _pack;    // kutulanan eşya
        private float _packT;

        public string Selected { get; private set; }
        /// <summary>Eşyaya dokununca (kimliği).</summary>
        public Action<string> Picked;

        /// <summary>common: semte özel eşyalar değil, her semtte satılan mobilyalar.</summary>
        public MiniShowroom(ShopState shop, Customer seller, bool common, int seed) : base(seller, 21, seed)
        {
            string districtId = shop.districtId;
            if (common) _spots = Common;
            else if (!Plans.TryGetValue(districtId, out _spots)) _spots = Plans[Districts.StartId];
            if (!Styles.TryGetValue(districtId, out _style)) _style = Styles[Districts.StartId];
            foreach (var s in _spots)
            {
                var good = RoomGoods.Get(s.Id);
                _prices[s.Id] = RoomGoods.Cost(good, shop.District);
                _owned[s.Id] = shop.Owns(good);
                _colors[s.Id] = 0;
                _world = MathF.Max(_world, s.X + s.W / 2f + (common ? 260f : 90f)); // en sondaki de ortaya gelebilsin
            }
        }

        /// <summary>Eşyaların mağazadaki sırası (girişten içeri).</summary>
        public IEnumerable<string> Order
        {
            get
            {
                foreach (var s in _spots) yield return s.Id;
            }
        }

        private string Art(string id) => RoomGoods.Get(id).ArtOf(_colors[id]);

        /// <summary>Sergideki eşyanın rengi.</summary>
        public void Dye(string id, int color)
        {
            if (_colors[id] == color) return;
            _colors[id] = color;
            Play(MiniSfx.Pop, 1.2f, 0.5f);
        }

        /// <summary>Eşyayı seçer; glide: kamera oraya kaysın.</summary>
        public void Select(string id, bool glide)
        {
            Selected = id;
            if (glide) GoTo(id);
        }

        private void GoTo(string id)
        {
            int i = Find(id);
            if (i < 0) return;
            _goal = Clamp(_spots[i].X * _k - 512f, 0f, Range);
            _vel = 0f;
        }

        /// <summary>Alındı: eşya kutulanır, dükkâna yollanır.</summary>
        public void Pack(string id)
        {
            _pack = id;
            _packT = 0f;
            GoTo(id);
        }

        public bool Packing => _pack != null;

        private int Find(string id)
        {
            for (int i = 0; i < _spots.Length; i++) if (_spots[i].Id == id) return i;
            return -1;
        }

        private float Range => MathF.Max(0f, _world * _k - 1024f);

        protected override void Layout()
        {
            _floor = Height / 2f - 132f;
            float room = _floor + Height / 2f - Top;
            _k = Clamp(room / 880f, 0.72f, 1.26f);
            _cam = Clamp(_cam, 0f, Range);
            if (_goal >= 0f && Selected != null) GoTo(Selected);
        }

        // ------------------------------------------------------------------

        protected override void Down(MiniVec p)
        {
            _dragging = true;
            _drag = 0f;
            _vel = 0f;
            _goal = -1f;
        }

        protected override void Move(MiniVec p, MiniVec d)
        {
            _drag += MathF.Abs(d.X) + MathF.Abs(d.Y) * 0.4f;
            _cam = Clamp(_cam - d.X, 0f, Range);
            _vel = Lerp(_vel, -d.X * 60f, 0.4f);
        }

        protected override void Up(MiniVec p)
        {
            _dragging = false;
            if (_drag > 16f) return;
            _vel = 0f;
            // Kenardaki oklar
            float ay = ArrowY;
            if (_cam > 12f && Hit(p, -512f, ay - 70f, 110f, 140f))
            {
                _goal = Clamp(_cam - 620f, 0f, Range);
                Play(MiniSfx.Whoosh, 1f, 0.3f);
                return;
            }
            if (_cam < Range - 12f && Hit(p, 402f, ay - 70f, 110f, 140f))
            {
                _goal = Clamp(_cam + 620f, 0f, Range);
                Play(MiniSfx.Whoosh, 1.1f, 0.3f);
                return;
            }
            // En üstte çizilenden başlayarak: yerdekiler duvardakilerin önünde
            for (int pass = 0; pass < 2; pass++)
                foreach (var s in _spots)
                {
                    if (s.Kind == 0 != (pass == 0)) continue;
                    float x = SX(s), b = Bottom(s), pad = 16f;
                    if (!Hit(p, x - s.W * _k / 2f - pad, b - s.H * _k - pad, s.W * _k + pad * 2f, s.H * _k + pad * 2f + (s.Kind == 0 ? (Plinth + s.Lift) * _k : 56f))) continue;
                    Play(MiniSfx.Pop, 1.1f, 0.5f);
                    Selected = s.Id;
                    GoTo(s.Id);
                    Picked?.Invoke(s.Id);
                    return;
                }
        }

        protected override void Tick(float dt)
        {
            base.Tick(dt);
            if (_goal >= 0f)
            {
                _cam += (_goal - _cam) * Rate(5.5f, dt);
                if (MathF.Abs(_goal - _cam) < 0.6f)
                {
                    _cam = _goal;
                    _goal = -1f;
                }
            }
            else if (!_dragging && MathF.Abs(_vel) > 4f)
            {
                _cam = Clamp(_cam + _vel * dt, 0f, Range);
                _vel *= MathF.Exp(-3.4f * dt);
            }
            if (_pack == null) return;
            float was = _packT;
            _packT += dt;
            int i = Find(_pack);
            if (i < 0)
            {
                _pack = null;
                return;
            }
            var s = _spots[i];
            float x = SX(s), y = Bottom(s);
            if (was < 0.42f && _packT >= 0.42f)
            {
                Play(MiniSfx.Thud, 1f, 0.9f);
                Shake = 8f;
                Burst(x, y, 14, 300f, 9f, 0xE7C895, 0xC99562, 0xFFF3C0);
            }
            if (was < 0.95f && _packT >= 0.95f) Play(MiniSfx.Brush, 1.2f, 0.7f);
            if (was < 1.45f && _packT >= 1.45f) Play(MiniSfx.Whoosh, 0.9f, 0.7f);
            if (_packT < 2.1f) return;
            _owned[_pack]++;
            _pack = null;
            Play(MiniSfx.Ding, 1.1f, 0.6f);
            Twinkle(x, y - s.H * _k * 0.5f, 8, 90f);
        }

        // ------------------------------------------------------------------
        //  Çizim

        private float SX(in Spot s) => s.X * _k - _cam - 512f;

        private float Bottom(in Spot s) => _floor - (s.Kind == 0 ? s.Lift + Plinth : s.Lift) * _k;

        private float ArrowY => _floor - 330f * _k;

        protected override void Draw()
        {
            float top = -Height / 2f, off = -_cam - 512f;
            Walls(top, off);

            // Tavan rayı ve ışıklar
            float rail = top + Top - 26f;
            D.Rect(-512f, rail - 8f, 1024f, 12f, C(0x2A221C));
            D.Rect(-512f, rail - 8f, 1024f, 4f, C(White, 0.14f));

            foreach (var s in _spots) Light(s, rail);
            Desk(off);
            for (int pass = 0; pass < 2; pass++)
                foreach (var s in _spots)
                    if (s.Kind == 0 == (pass == 1)) Item(s, rail);
            Arrows();
        }

        private void Walls(float top, float off)
        {
            var st = _style;
            float wall = _floor - 172f * _k, w = MathF.Max(1024f, _world * _k);
            D.Rect(-512f, top, 1024f, wall - top + 4f, C(Mul(st.Wall, 0.82f)), C(st.Wall));
            switch (st.Pattern)
            {
                case 0:
                    for (float x = 0f; x < w; x += 64f) D.Rect(off + x, top, 20f, wall - top, C(st.Line, 0.65f));
                    break;
                case 1:
                    for (float x = 210f * _k; x < w; x += 640f * _k)
                    {
                        float cx = off + x + 400f * _k, r = 250f * _k, cy = wall - 440f * _k;
                        D.Disc(cx, cy, r + 14f, C(0x2F8FA0));
                        D.Rect(cx - r - 14f, cy, r * 2f + 28f, wall - cy, C(0x2F8FA0));
                        D.Disc(cx, cy, r, C(0xC9A06A));
                        D.Rect(cx - r, cy, r * 2f, wall - cy, C(0xC9A06A), C(0xB88C56));
                    }
                    break;
                case 2:
                    int row = 0;
                    for (float y = top; y < wall; y += 34f, row++)
                    {
                        D.Rect(-512f, y, 1024f, 4f, C(st.Line, 0.8f));
                        float shift = off % 88f + (row % 2 == 0 ? 0f : 44f) - 88f;
                        for (float x = shift - (shift + 512f > 0f ? 88f * MathF.Ceiling((shift + 512f) / 88f) : 0f); x < 512f; x += 88f)
                            if (x > -516f) D.Rect(x, y + 4f, 4f, 30f, C(st.Line, 0.8f));
                    }
                    break;
                default:
                    for (float x = 24f; x < w; x += 216f)
                        for (float y = wall - 236f; y > top - 200f; y -= 232f)
                            D.BoxLine(off + x, y, 192f, 208f, 10f, 4f, C(st.Pattern == 4 ? st.Accent : st.Line, st.Pattern == 4 ? 0.38f : 0.9f));
                    break;
            }
            // Lambri, süpürgelik, yer
            D.Rect(-512f, wall, 1024f, _floor - wall, C(st.Base), C(Mul(st.Base, 0.9f)));
            for (float x = 20f; x < w; x += 168f) D.Box(off + x, wall + 26f * _k, 140f, 112f * _k, 8f, C(st.BaseDark, 0.55f));
            D.Rect(-512f, wall - 10f, 1024f, 16f, C(Mul(st.Base, 1.18f)));
            D.Rect(-512f, wall + 6f, 1024f, 5f, C(Black, 0.18f));
            D.Rect(-512f, _floor, 1024f, Height, C(st.Floor), C(Mul(st.Floor, 0.78f)));
            D.Rect(-512f, _floor, 1024f, 8f, C(Black, 0.22f));
            for (float x = -800f; x < w + 800f; x += 118f)
            {
                float a = off + x;
                D.Zig(3f, C(st.FloorLine, 0.8f), a, _floor + 6f, a + a * 0.32f, _floor + 180f);
            }
        }

        /// <summary>Girişteki masa: mağazanın sahibi ve tabela.</summary>
        private void Desk(float off)
        {
            float x = off + 205f * _k, y = _floor;
            if (x < -512f - 300f) return;
            float dh = 176f * _k, dw = 330f * _k;
            SellerBust(x - 14f * _k, y - dh + 30f * _k, 330f * _k);
            D.Box(x - dw / 2f + 4f, y - dh + 6f, dw, dh, 10f, C(Black, 0.25f));
            D.Box(x - dw / 2f, y - dh, dw, dh, 10f, C(0x7A4A2C));
            D.Box(x - dw / 2f - 12f, y - dh - 8f, dw + 24f, 26f * _k, 8f, C(0x9A6440));
            D.Box(x - dw / 2f + 18f, y - dh + 34f * _k, dw - 36f, dh - 54f * _k, 8f, C(0x68391F));
            D.Text("MOBİLYA", x, y - dh * 0.4f, (int)(34f * _k), C(0xF4C04C), 0, true, dw - 50f);
            // Kumaş örnekleri
            int[] cloth = { 0xC8423A, 0xE8B830, 0x3E86C4, 0x3FA563 };
            for (int i = 0; i < 4; i++) D.Box(x + 40f * _k + i * 25f * _k, y - dh - 34f * _k + i * 3f, 30f * _k, 30f * _k, 4f, C(cloth[i]));
            Bubble(x + 40f * _k, MathF.Max(-Height / 2f + Top + 20f + Lines.Length * 37f + 34f, y - dh - 330f * _k * 1.13f + 34f * _k), x + 4f, 29, 460f);
        }

        /// <summary>Eşyanın spotu; bütün ışıklar eşyalardan önce çizilir ki komşunun etiketini soldurmasın.</summary>
        private void Light(in Spot s, float rail)
        {
            float x = SX(s), w = s.W * _k, h = s.H * _k, b = Bottom(s);
            if (x + w / 2f + 90f < -512f || x - w / 2f - 90f > 512f) return;
            bool sel = s.Id == Selected;
            float light = sel ? 0.3f + 0.05f * MathF.Sin(Clock * 3f) : 0.09f;
            D.Box(x - 15f, rail, 30f, 30f, 8f, C(0x1E1814));
            if (s.Kind != 2) Beam(x, rail + 28f, b, 14f, w * 0.62f + 30f, C(0xFFF1C2, light * 0.55f));
            if (sel) D.Glow(x, b - h / 2f, w * 0.2f, MathF.Max(w, h) * 0.72f + 40f, C(0xFFE9A8, 0.4f));
        }

        private void Item(in Spot s, float rail)
        {
            float x = SX(s), w = s.W * _k, h = s.H * _k, b = Bottom(s);
            if (x + w / 2f + 90f < -512f || x - w / 2f - 90f > 512f) return;
            bool sel = s.Id == Selected, own = _owned[s.Id] >= RoomGoods.Get(s.Id).Max, packing = s.Id == _pack;
            float swing = 0f, lift = 0f, scale = 1f;
            if (sel && !packing) lift = 7f + 5f * MathF.Sin(Clock * 3.2f);
            if (packing) scale = 1f - 0.45f * Smooth((_packT - 0.1f) / 0.3f);
            bool hidden = packing && _packT > 0.4f;

            if (s.Kind == 0)
            {
                float pw = w + 56f * _k, ph = (Plinth + s.Lift) * _k;
                D.Box(x - pw / 2f - 6f, _floor - 8f, pw + 12f, 24f, 12f, C(Black, 0.22f));
                D.Box(x - pw / 2f, b, pw, ph + 6f, 9f, C(sel ? 0xE8B830 : 0xF2EBDD));
                D.Box(x - pw / 2f, b, pw, 12f * _k, 6f, C(sel ? 0xFFE9A8 : 0xFFFDF6));
                D.Rect(x - pw / 2f + 4f, b + ph, pw - 8f, 6f, C(Black, 0.16f));
                if (!hidden) D.Img(Art(s.Id), x, b + 3f - lift, w, h, 0f, own ? 0.62f : 1f, 0.5f, 1f, scale, scale);
            }
            else if (s.Kind == 1)
            {
                if (!hidden)
                {
                    if (_spots == Common) D.Shadow(Art(s.Id), x, b - h / 2f - lift, w, h, 7f, 12f, 0.24f);
                    else if (s.Id != "bakir_tabela" && s.Id != "guguklu") D.Box(x - w * 0.46f + 8f, b - h + 14f, w * 0.92f, h * 0.94f, 10f, C(Black, 0.14f));
                    D.Img(Art(s.Id), x, b - h / 2f - lift, w, h, 0f, own ? 0.62f : 1f, 0.5f, 0.5f, scale, scale);
                }
            }
            else
            {
                float ty = b - h;
                swing = MathF.Sin(Clock * 0.9f + s.X) * 0.022f;
                D.Rect(x - 2.5f, rail, 5f, MathF.Max(0f, ty - rail + 10f), C(s.Id == "tabela" ? 0x2A221C : 0xC9A24A));
                if (!hidden) D.Img(Art(s.Id), x, ty, w, h, swing, own ? 0.62f : 1f, 0.5f, 0f, scale, scale);
            }

            // Çizimde olmayan parçalar: saatlerin akrebi yelkovanı, pervanenin kanatları
            if (!hidden && !packing)
                MiniInterior.Moving(D, RoomGoods.Get(s.Id), _colors[s.Id], x, s.Kind == 0 ? b + 3f - lift : s.Kind == 1 ? b - h / 2f - lift : b - h, w / RoomGoods.Get(s.Id).W, Clock, 10f + 9f / 60f, 0f);
            if (packing) Box(x, b, w, h);

            string label = own ? "DÜKKÂNINDA" : Money.Format(_prices[s.Id]);
            float tagY = s.Kind == 0 ? b + Plinth * _k * 0.62f : b + 34f * _k;
            int size = (int)(27f * MathF.Max(0.86f, _k));
            if (s.Kind != 0 && !packing)
            {
                D.Zig(2.5f, C(0x5A4630, 0.8f), x - 20f, b - 4f, x, tagY - 14f, x + 20f, b - 4f);
            }
            if (!packing) Tag(x, tagY, label, own ? 2 : sel ? 1 : 0, size, s.Kind == 0 ? w + 50f * _k : 0f);
            // Aynısından birkaç tane alınabilen mobilyada kaç tane alındığı
            int have = _owned[s.Id];
            if (own || packing || have == 0) return;
            float bx = MathF.Min(x + w / 2f, x + 110f * _k), by = b - h * (s.Kind == 0 ? 0.92f : 1f) + 6f;
            D.Disc(bx + 2f, by + 4f, 25f, C(Black, 0.25f));
            D.Disc(bx, by, 25f, C(0x3E9E5C));
            D.Text(have.ToString(), bx, by + 1f, 30, C(White), 0, true, 40f);
        }

        /// <summary>Eşyanın üstüne inen karton kutu; bantlanır, yukarı uçup gider.</summary>
        private void Box(float x, float b, float w, float h)
        {
            float bw = MathF.Min(w * 0.9f, 250f * _k) + 20f, bh = MathF.Min(h * 0.62f, 230f * _k) + 10f;
            float fall = 1f - Smooth(_packT / 0.42f), up = Smooth((_packT - 1.45f) / 0.6f);
            float y = b - fall * 460f - up * up * 900f, sq = _packT > 0.42f && _packT < 0.62f ? 1f - 0.12f * MathF.Sin((_packT - 0.42f) / 0.2f * MathF.PI) : 1f;
            D.Save();
            D.Translate(x + up * 180f, y);
            D.Rotate(up * 0.35f);
            D.Scale(2f - sq, sq);
            Carton(0f, 0f, bw, bh, null);
            float tape = Clamp01((_packT - 0.75f) / 0.45f);
            D.Rect(-bw / 2f, -bh * 0.56f, bw * tape, 20f * _k, C(0xE8B830));
            if (tape >= 1f) D.Text("KIRILIR", 0f, -bh * 0.24f, (int)(26f * _k), C(0xA8402A), 0, false, bw - 16f);
            D.Restore();
        }

        private void Arrows()
        {
            float y = ArrowY, q = MathF.Sin(Clock * 3f) * 5f;
            if (_cam > 12f) Arrow(-462f - q, y, -1f, MathF.Min(1f, _cam / 60f));
            if (_cam < Range - 12f) Arrow(462f + q, y, 1f, MathF.Min(1f, (Range - _cam) / 60f));
        }

        private void Arrow(float x, float y, float dir, float a)
        {
            D.Disc(x + 2f, y + 4f, 36f, C(Black, 0.3f * a));
            D.Disc(x, y, 36f, C(0x2A1C12, 0.86f * a));
            D.Ring(x, y, 36f, 36f, 3f, C(0xE8B830, a));
            D.Zig(8f, C(0xF5CD4E, a), x - 7f * dir, y - 15f, x + 9f * dir, y, x - 7f * dir, y + 15f);
        }
    }
}
