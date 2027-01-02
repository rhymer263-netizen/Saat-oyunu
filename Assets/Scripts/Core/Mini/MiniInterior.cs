using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Dükkânın içi, canlı: kapının ardında sokak, duvar, zemin, tavan ve dükkâna yerleştirilmiş eşyalar. Dükkân ekranının,
    /// telefonun, vitrin dolabının ve kamera kaydının arkasında bu durur; dükkân döşeme ekranı (<see cref="MiniRoom"/>) da
    /// bunun üstüne kurulur.
    /// </summary>
    public class MiniInterior : MiniVenue
    {
        /// <summary>Oda birimi 1080 genişliktedir, sahne 1020.</summary>
        protected const float Unit = AreaWidth / 1080f;

        protected readonly ShopState Shop;
        protected RoomPlan Plan;
        private readonly List<Trophy> _trophies;
        protected readonly List<RoomItem> Order = new List<RoomItem>();
        private readonly List<Walker> _walkers = new List<Walker>();
        private MiniWatch[] _watches = Array.Empty<MiniWatch>();

        /// <summary>Zeminin duvarla birleştiği çizginin sahnedeki yeri.</summary>
        protected float FloorY;
        protected float Night;
        protected float DoorOpen;
        private float _nextWalker = 1f, _openFor, _sign;

        /// <summary>Boyanan kısım (animasyon): hangi parça, eskiden hangi çizimdi, ne kadar oldu.</summary>
        protected LookPart Changing;
        protected string ChangedFrom;
        protected float ChangeT = 9f;

        /// <summary>Hava kararması: 0 gündüz, 1 gece.</summary>
        public float Dusk;
        /// <summary>Elektrik kesik: lambalar yanmaz.</summary>
        public bool PowerCut;
        /// <summary>Dükkân kapalı: kapıdaki tabela KAPALI yazar.</summary>
        public bool Closed;
        public Weather Weather = Weather.Gunesli;
        /// <summary>Duvardaki saatlerin gösterdiği vakit.</summary>
        public float Hour = 10f, Minute = 9f;
        /// <summary>Tezgâh da çizilsin mi (dükkân ekranında tezgâhı ekran kurar).</summary>
        public bool ShowCounter;
        /// <summary>Tezgâhın alt kenarı ekranın altından ne kadar yukarıda (1080 genişlikteki ekran birimi).</summary>
        public float Base = 530f;

        private sealed class Walker { public float X, V, H, T; public int Coat, Skin, Hair, Legs; public bool Skirt; }

        public MiniInterior(ShopState shop, List<Trophy> trophies, int seed) : base(null, 21, seed)
        {
            Shop = shop;
            _trophies = trophies != null && trophies.Count > 0 ? new List<Trophy>(trophies) : null;
            _trophies?.Sort((a, b) => a.place != b.place ? a.place.CompareTo(b.place) : b.day.CompareTo(a.day)); // en iyi dereceler önde
            Plan = RoomPlan.Load(shop, _trophies != null);
        }

        public RoomPlan Layouts => Plan;

        /// <summary>Bu dükkân bu hâliyle mi çizili (ekran, sahneyi yeniden kursun mu diye bakar)?</summary>
        public static string KeyOf(ShopState shop, int trophies) =>
            shop.districtId + "|" + shop.room + "|" + shop.furniture.Count + "|" + shop.goods.Count + "|" + shop.wall + shop.floor + shop.counter + shop.sign + "|" + shop.name + "|" + trophies;

        /// <summary>Tezgâhın camlı bölmesindeki saatler.</summary>
        protected void SetWatches(IEnumerable<WatchModel> models)
        {
            var list = new List<MiniWatch>();
            foreach (var m in models) if (m != null && list.Count < 8) list.Add(new MiniWatch(m));
            _watches = list.ToArray();
        }

        /// <summary>Kapı açılır (müşteri girdi ya da çıktı).</summary>
        public void Enter(float seconds = 1.3f) => _openFor = seconds;

        /// <summary>Karanlığı ve kapı tabelasını beklemeden uygular (sahne ilk kurulurken).</summary>
        public void Snap()
        {
            Night = Dusk;
            _sign = Closed ? 1f : 0f;
        }

        protected override void Layout()
        {
            // Tezgâhın üstü zemin çizgisinden 330 aşağıda
            FloorY = Height / 2f - (Base + 590f) * Unit;
        }

        protected MiniVec ToRoom(MiniVec p) => new MiniVec(p.X / Unit, (p.Y - FloorY) / Unit);
        protected MiniVec ToScreen(float x, float y) => new MiniVec(x * Unit, FloorY + y * Unit);

        protected virtual string LookArt(LookPart part) => Looks.Current(Shop, part).Art;

        protected override void Tick(float dt)
        {
            base.Tick(dt);
            ChangeT += dt;
            Night = Lerp(Night, Dusk, Rate(3.5f, dt));
            foreach (var p in Plan.Items) p.Pop += dt;
            _sign = MathF.Max(0f, MathF.Min(1f, _sign + (Closed ? dt : -dt) / 0.5f));
            _openFor -= dt;
            DoorOpen = Lerp(DoorOpen, _openFor > 0f || HoldsDoor ? 1f : 0f, Rate(7f, dt));
            // Sokaktan geçenler
            _nextWalker -= dt;
            if (_nextWalker < 0f)
            {
                _nextWalker = Rand(2.5f, 6f);
                float side = Chance(0.5f) ? 1f : -1f;
                _walkers.Add(new Walker
                {
                    X = -side * 260f, V = side * Rand(55f, 90f), H = Rand(330f, 400f), T = Rand(0f, 6f), Coat = Pick(0x93303F, 0x2C5379, 0xD69B35, 0x3E6E5A, 0x5A4A68, 0xB9713A),
                    Skin = Pick(0xF0C49E, 0xE0AC82, 0xC68A5E), Hair = Pick(0x2E1D14, 0x5A3A22, 0x8A8580, 0x1B1512), Legs = Pick(0x2A2F3A, 0x4A3A2C, 0x3A4A5E), Skirt = Chance(0.35f),
                });
            }
            for (int i = _walkers.Count - 1; i >= 0; i--)
            {
                var w = _walkers[i];
                w.X += w.V * dt;
                w.T += dt;
                if (MathF.Abs(w.X) > 270f) _walkers.RemoveAt(i);
            }
        }

        /// <summary>Kapı açık mı tutuluyor?</summary>
        protected virtual bool HoldsDoor => false;

        // ------------------------------------------------------------------
        //  Çizim

        protected int TintColor => Mix(0xFFFFFF, Mix(0x757CA6, 0xC4B49C, Clamp01(Lights / 4f)), Night);

        private float Lights
        {
            get
            {
                float n = 0f;
                if (!PowerCut) foreach (var p in Plan.Items) if (p.Good.Glow >= 0) n += p.Good.Is("isik") ? 1f : 0.5f;
                return n;
            }
        }

        protected void Sort()
        {
            Order.Clear();
            Order.AddRange(Plan.Items);
            int Rank(RoomItem p) => p.Good.Kind == RoomKind.Wall ? 0 : p.Good.Kind == RoomKind.Rug ? 1 : p.Good.Kind == RoomKind.Floor ? 2 : p.Good.Kind == RoomKind.Ceiling ? 3 : 4;
            Order.Sort((a, b) =>
            {
                int r = Rank(a).CompareTo(Rank(b));
                if (r != 0) return r;
                r = a.Y.CompareTo(b.Y);
                return r != 0 ? r : Plan.Items.IndexOf(a).CompareTo(Plan.Items.IndexOf(b));
            });
        }

        protected override void Draw() => Room();

        /// <summary>Bütün oda, arkadan öne.</summary>
        protected void Room()
        {
            D.Rect(-512f, -Height / 2f - 4f, 1024f, Height + 8f, C(0x2A1E16));
            Sort();
            uint tint = C(TintColor);
            D.Save();
            D.Translate(0f, FloorY);
            D.Scale(Unit, Unit);
            Street();
            float fade = Smooth(ChangeT / 0.7f);
            Backdrop(tint, fade);
            // Kapıdan yere düşen ışık
            float day = (1f - Night) * (Calendar.IsBad(Weather) ? 0.35f : 1f);
            if (day > 0.02f)
                for (int i = 0; i < 3; i++)
                {
                    float g = i * 16f, x0 = Plan.DoorLeft + 24f + g, x1 = Plan.DoorLeft + Plan.DoorWidth - 24f - g;
                    D.Poly(C(0xFFF1C8, 0.1f * day), x0, 2f, x1, 2f, x1 * 1.3f + 70f, 250f - g, x0 * 1.3f + 70f, 250f - g);
                }
            foreach (var p in Order) if (p.Good.Kind == RoomKind.Wall) Item(p, tint);
            Guides();
            foreach (var p in Order) if (p.Good.Kind == RoomKind.Rug) Item(p, tint);
            float gy = VisitorY;
            bool visitor = gy < 0f;
            foreach (var p in Order)
            {
                if (p.Good.Kind != RoomKind.Floor) continue;
                if (!visitor && p.Y > gy) { Visitor(); visitor = true; }
                Item(p, tint);
            }
            if (!visitor && gy <= RoomPlan.Depth + 20f) { Visitor(); visitor = true; }
            foreach (var p in Order) if (p.Good.Kind == RoomKind.Ceiling) Item(p, tint);
            if (!visitor) Visitor();
            if (ShowCounter)
            {
                CounterTop(tint, fade);
                foreach (var p in Order) if (p.Good.Kind == RoomKind.Counter) Item(p, tint);
            }
            if (!PowerCut) Lamps();
            Marks();
            D.Restore();
        }

        /// <summary>Odada yürüyen müşterinin yerdeki yeri (eksi: kimse yok) ve çizimi.</summary>
        protected virtual float VisitorY => -1f;

        protected virtual void Visitor()
        {
        }

        /// <summary>Taşırken nereye konabileceği; seçili eşyanın çerçevesi.</summary>
        protected virtual void Guides()
        {
        }

        protected virtual void Marks()
        {
        }

        private void Street()
        {
            D.Part("Oda/" + Plan.District + "_s0", 0f, 0f, 1f, 1f, -240f, -800f, 480f, 800f);
            if (Night > 0.01f) D.Part("Oda/" + Plan.District + "_s1", 0f, 0f, 1f, 1f, -240f, -800f, 480f, 800f, C(0xFFFFFF, Night));
            foreach (var w in _walkers) Passer(w);
            Sky();
        }

        /// <summary>Sokağa yağan yağmur ya da kar.</summary>
        private void Sky()
        {
            if (Weather != Weather.Yagmurlu && Weather != Weather.Karli) return;
            D.Rect(-240f, -800f, 480f, 800f, C(0x51617A, 0.34f * (1f - 0.5f * Night)));
            bool snow = Weather == Weather.Karli;
            for (int i = 0; i < 44; i++)
            {
                float speed = snow ? 90f + i % 5 * 18f : 900f + i % 7 * 60f, y = -800f + (i * 137f + Clock * speed) % 800f, x = -240f + (i * 71f) % 480f;
                if (snow) D.Disc(x + MathF.Sin(Clock * 1.3f + i) * 14f, y, 3f + i % 3 * 1.5f, C(0xFFFFFF, 0.85f));
                else D.Zig(2.5f, C(0xDCE8F5, 0.5f), x, y, x - 7f, y + 34f);
            }
        }

        /// <summary>Kapının önünden yandan geçen biri.</summary>
        private void Passer(Walker w)
        {
            float s = w.H / 400f, st = MathF.Sin(w.T * 7f), bob = MathF.Abs(st) * 5f, dim = 1f - 0.5f * Night;
            D.Save();
            D.Translate(w.X, -6f - (400f - w.H) * 0.4f);
            D.Scale(w.V > 0f ? s : -s, s);
            D.Box(-46f, -8f, 92f, 14f, 7f, C(0x000000, 0.18f));
            for (int i = -1; i <= 1; i += 2)
            {
                float a = st * 34f * i;
                D.Zig(w.Skirt ? 17f : 25f, C(Mul(w.Skirt ? w.Skin : w.Legs, (i < 0 ? 0.8f : 1f) * dim)), 0f, -170f, a * 0.45f, -90f, a, -14f);
                D.Box(a - 13f, -20f, 38f, 18f, 8f, C(Mul(0x2A1D15, dim)));
            }
            D.Translate(0f, -bob);
            if (w.Skirt) D.Poly(C(Mul(w.Coat, 0.9f * dim)), -34f, -220f, 34f, -220f, 54f, -110f, -50f, -110f);
            D.Box(-42f, -308f, 84f, 158f, 32f, C(Mul(w.Coat, dim)));
            D.Zig(23f, C(Mul(w.Coat, 0.82f * dim)), 0f, -278f, -st * 20f, -220f, -st * 40f + 12f, -170f);
            D.Disc(-st * 40f + 14f, -162f, 11f, C(Mul(w.Skin, dim)));
            D.Box(-14f, -330f, 28f, 34f, 8f, C(Mul(w.Skin, 0.88f * dim)));
            D.Disc(4f, -354f, 37f, C(Mul(w.Skin, dim)));
            D.Disc(41f, -350f, 7f, C(Mul(w.Skin, dim)));
            D.Disc(-6f, -366f, 37f, C(Mul(w.Hair, dim)));
            D.Box(-42f, -372f, 32f, w.Skirt ? 78f : 34f, 15f, C(Mul(w.Hair, dim)));
            D.Restore();
        }

        private void Backdrop(uint tint, float fade)
        {
            string wall = LookArt(LookPart.Wall);
            D.Part(LookArt(LookPart.Floor), 0f, 0f, 1f, 1f, -540f, 0f, 1080f, 460f, tint);
            if (Changing == LookPart.Floor && fade < 1f) D.Part(ChangedFrom, 0f, 0f, 1f, 1f, -540f, 0f, 1080f, 460f, MiniDraw.Fade(tint, 1f - fade));
            if (Plan.District != "carsi") Door(tint);
            float x = -540f + 1080f * fade;
            if (Changing == LookPart.Wall && fade < 1f)
            {
                // Yeni duvar soldan boyanır
                D.Part(wall, 0f, 0f, fade, 1f, -540f, -1240f, 1080f * fade, 1302f, tint);
                D.Part(ChangedFrom, fade, 0f, 1f, 1f, x, -1240f, 1080f * (1f - fade), 1302f, tint);
                float ry = -500f + 380f * MathF.Sin(ChangeT * 16f);
                D.Zig(8f, C(0xC9CED6), x + 30f, ry, x + 66f, ry, x + 66f, ry + 70f);
                D.Box(x + 54f, ry + 62f, 24f, 104f, 10f, C(0xC8423A));
                D.Box(x - 28f, ry - 66f, 56f, 132f, 15f, C(0xF4EBD6));
                D.Box(x - 21f, ry - 60f, 14f, 120f, 7f, C(0xFFFFFF, 0.6f));
            }
            else
            {
                // Uzun ekranda tavan yukarı doğru uzar
                const float cut = 340f / 1302f;
                float top = MathF.Min(-1240f, (-Height / 2f - FloorY) / Unit);
                D.Part(wall, 0f, 0f, 1f, cut, -540f, top, 1080f, RoomPlan.Ceil - top, tint);
                D.Part(wall, 0f, cut, 1f, 1f, -540f, RoomPlan.Ceil, 1080f, 1302f - 340f, tint);
            }
            if (Plan.District == "carsi") Door(tint);
        }

        private void Door(uint tint)
        {
            string art = "Oda/" + Plan.District + "_k";
            float x = Plan.DoorLeft, y = Plan.DoorTop, w = Plan.DoorWidth, h = -y, k = 1f - 0.8f * DoorOpen;
            if (Plan.District == "carsi") 
            {
                D.Part(art, 0f, 0f, 1f, 1f, x, y, w, h, tint);
                DoorSign(x + w / 2f, y + 0.3f * h, 150f, 1f, tint); // kapı yok: fenerin altında
                return;
            }
            if (Plan.District == "mahalle" || Plan.District == "kadikoy")
            {
                D.Part(art, 0f, 0f, 1f, 1f, x, y, w * k, h, MiniDraw.Fade(tint, 1f));
                DoorSign(x + w * k / 2f, y + 0.22f * h, 150f, k, tint);
                return;
            }
            // Çift kanat: üstteki sabit cam, yanlara açılan kanatlar
            float v = (Plan.District == "bagdat" ? 64f : 140f) / h;
            D.Part(art, 0f, 0f, 1f, v, x, y, w, h * v, tint);
            D.Part(art, 0f, v, 0.5f, 1f, x, y + h * v, w / 2f * k, h * (1f - v), tint);
            D.Part(art, 0.5f, v, 1f, 1f, x + w - w / 2f * k, y + h * v, w / 2f * k, h * (1f - v), tint);
            bool wide = Plan.District == "bagdat";
            DoorSign(x + w * (wide ? 0.25f : 0.255f) * k, y + (wide ? 0.2f : 0.3f) * h, wide ? 138f : 116f, k, tint);
        }

        /// <summary>Kapıdaki AÇIK / KAPALI tabelası (çizimi 170 x 104). Dükkân açılıp kapanınca kendi çevresinde döner.</summary>
        private void DoorSign(float cx, float y, float width, float k, uint tint)
        {
            float w = width * k * MathF.Abs(MathF.Cos(MathF.PI * _sign));
            D.Part("Oda/tabela" + (_sign > 0.5f ? 1 : 0), 0f, 0f, 1f, 1f, cx - w / 2f, y, w, width * 104f / 170f, tint);
        }

        private void Item(RoomItem p, uint tint)
        {
            var g = p.Good;
            RoomPlan.Bounds(p, out float x0, out float y0, out float x1, out float y1);
            float w = x1 - x0, h = y1 - y0, sx = p.Flip ? -1f : 1f, sy = 1f, lift = 0f, rot = 0f;
            bool held = p == Held;
            if (p.Pop < 0f) return;
            if (p.Pop < 0.45f)
            {
                float t = p.Pop / 0.45f, q = MathF.Sin(t * MathF.PI * 2.4f) * (1f - t) * 0.09f;
                if (g.Kind == RoomKind.Ceiling || g.Kind == RoomKind.Wall) rot = q * 0.8f;
                else { sy = 1f - q; sx *= 1f + q * 0.7f; }
            }
            if (g.Kind == RoomKind.Ceiling && g.Id != "pervane") rot += MathF.Sin(Clock * 0.9f + p.X) * 0.008f;
            float ay = g.Kind == RoomKind.Ceiling ? 0f : g.Kind == RoomKind.Wall || g.Kind == RoomKind.Rug ? 0.5f : 1f;
            float py = ay == 0f ? y0 : ay == 1f ? y1 : (y0 + y1) / 2f;
            if (held) lift = g.Kind == RoomKind.Floor ? 16f : 6f;
            uint c = held && !HeldFits ? C(Mix(TintColor, 0xFF5A4A, 0.62f)) : tint;
            if (g.Fixed)
            {
                D.Save();
                D.Translate(p.X, py - lift);
                D.Rotate(rot);
                D.Scale(w / g.W, h / g.H);
                if (g.Id == RoomGoods.Sign) Sign(held && !HeldFits);
                else Shelf(held && !HeldFits);
                D.Restore();
                return;
            }
            string art = g.ArtOf(p.Color);
            if (held && g.Kind == RoomKind.Floor)
            {
                D.Save();
                D.Translate(p.X, y1 - 4f);
                D.Scale(1f, 0.2f);
                D.Disc(0f, 0f, w * 0.52f, C(HeldFits ? 0x4FC27A : 0xE2574C, 0.45f));
                D.Restore();
            }
            if (g.Kind == RoomKind.Wall && !g.Id.EndsWith("kasa", StringComparison.Ordinal)) D.Shadow(art, p.X, py, w, h, 7f, 11f, 0.26f, rot, 0.5f, ay, sx, sy);
            D.Img(art, p.X, py - lift, w, h, rot, held ? 0.94f : 1f, 0.5f, ay, sx, sy, c);
            float k = w / g.W;
            Moving(D, g, p.Color, p.X, g.Kind == RoomKind.Ceiling ? y0 : g.Kind == RoomKind.Wall ? py - lift : y1 - lift, k, Clock, Hour + Minute / 60f, Night);
        }

        /// <summary>Dükkânın tabelası: adı ve seçilen tabela cinsi.</summary>
        private void Sign(bool bad)
        {
            var look = Looks.Current(Shop, LookPart.Sign);
            string name = Crafting.UpperTr(ShopNames.Title(Shop));
            int plate = look.Color, ink = look.Quality == 0 ? 0xF1E6CF : look.Quality == 1 ? 0x3A2A12 : 0xE8C46A;
            var g = RoomGoods.Get(RoomGoods.Sign);
            float w = g.W, h = g.H;
            D.Box(-w / 2f + 3f, -h / 2f + 8f, w, h, 14f, C(Black, 0.35f));
            D.Box(-w / 2f, -h / 2f, w, h, 14f, C(bad ? Mix(plate, 0xFF5A4A, 0.6f) : Mix(plate, 0x20243A, Night * 0.3f)));
            D.Rect(-w / 2f + 10f, -h / 2f + 5f, w - 20f, 3f, C(White, 0.2f));
            D.BoxLine(-w / 2f + 6f, -h / 2f + 6f, w - 12f, h - 12f, 10f, 2.5f, C(look.Quality == 0 ? 0x5E3A1A : look.Quality == 1 ? 0xF0D592 : 0xC9A24A));
            D.Text(name, 0f, 1f, 38, C(ink), 0, look.Quality != 1, w - 44f, look.Quality == 0 ? MiniFace.Bold : MiniFace.Serif);
        }

        /// <summary>Kazanılan kupalar, küçük bir rafta.</summary>
        private void Shelf(bool bad)
        {
            var g = RoomGoods.Get(RoomGoods.Shelf);
            float w = g.W, y = g.H / 2f;
            D.Box(-w / 2f + 3f, y - 10f, w, 16f, 5f, C(Black, 0.35f));
            D.Box(-w / 2f, y - 16f, w, 16f, 5f, C(bad ? 0xD8503E : 0x6A4528));
            if (_trophies == null) return;
            int n = Math.Min(4, _trophies.Count);
            for (int i = 0; i < n; i++)
            {
                int place = _trophies[i].place;
                float s = place == 1 ? 74f : 58f;
                D.Img("Icons/trophy", (i - (n - 1) / 2f) * 52f, y - 15f, s, s, 0f, 1f, 0.5f, 1f, 1f, 1f, C(Mix(place == 1 ? 0xF2C14E : place == 2 ? 0xC9D1D9 : 0xC07A43, 0x30344A, Night * 0.35f)));
            }
        }

        /// <summary>
        /// Eşyanın kendi çiziminde olmayan, oynayan parçaları: istasyon saatiyle ayaklı saatin akrebi yelkovanı ve sarkacı, pervanenin
        /// kanatları. y: duvardakinin ortası, tavandakinin üstü, yerdekinin altı.
        /// </summary>
        internal static void Moving(MiniDraw d, RoomGood g, int color, float x, float y, float k, float clock, float hour, float night)
        {
            if (g.Id == "istasyon") Hands(d, x, y, 74f * k, 0x22262C, clock, hour, night);
            if (g.Id == "ayakli")
            {
                Hands(d, x, y - 480f * k, 44f * k, 0x2A1D15, clock, hour, night);
                Pendulum(d, x, y, k, clock, night);
            }
            if (g.Id == "pervane") Blades(d, g.Swatches[color], x, y, k, clock, night);
        }

        private static void Hands(MiniDraw d, float x, float y, float r, int color, float clock, float hour, float night)
        {
            float h = hour % 12f / 12f * Tau, m = hour % 1f * Tau, s = MathF.Floor(clock) / 60f * Tau;
            uint c = C(Mix(color, 0x0A0C18, night * 0.4f));
            d.Zig(r * 0.12f, c, x, y, x + MathF.Sin(h) * r * 0.5f, y - MathF.Cos(h) * r * 0.5f);
            d.Zig(r * 0.08f, c, x, y, x + MathF.Sin(m) * r * 0.76f, y - MathF.Cos(m) * r * 0.76f);
            d.Zig(r * 0.035f, C(0xC8372D), x - MathF.Sin(s) * r * 0.2f, y + MathF.Cos(s) * r * 0.2f, x + MathF.Sin(s) * r * 0.8f, y - MathF.Cos(s) * r * 0.8f);
            d.Disc(x, y, r * 0.08f, C(0xC8372D));
        }

        private static void Pendulum(MiniDraw d, float cx, float y1, float k, float clock, float night)
        {
            float a = MathF.Sin(clock * MathF.PI) * 0.09f, y = y1 - 386f * k, l = 178f * k, x = cx + MathF.Sin(a) * l;
            d.Zig(4f * k, C(Mix(0xE3C04E, 0x3A3A50, night * 0.5f)), cx, y, x, y + MathF.Cos(a) * l);
            d.Disc(x, y + MathF.Cos(a) * l, 19f * k, C(Mix(0xD4AF37, 0x3A3A50, night * 0.5f)));
            d.Disc(x - 4f * k, y + MathF.Cos(a) * l - 4f * k, 10f * k, C(0xFFF0B8, 0.7f));
        }

        private static void Blades(MiniDraw d, int color, float x, float y0, float k, float clock, float night)
        {
            int wood = Mix(color, 0x20243A, night * 0.45f);
            d.Save();
            d.Translate(x, y0);
            d.Scale(k, k);
            for (int i = 0; i < 4; i++)
            {
                const float y = 104f;
                float a = clock * 2.6f + i * Tau / 4f, c = MathF.Cos(a), s = MathF.Sin(a);
                float ex = c * 176f, ey = y + s * 24f, nx = 7f * (1f - MathF.Abs(c)) + 1f;
                d.Poly(C(Mul(wood, 0.82f + 0.24f * (s + 1f) / 2f)), c * 26f - nx, y + s * 4f - 7f, ex - nx * 3.4f, ey - 12f, ex + nx * 3.4f, ey + 12f, c * 26f + nx, y + s * 4f + 7f);
            }
            d.Box(-25f, 90f, 50f, 26f, 11f, C(Mix(0xC9A24A, 0x3A3A50, night * 0.4f)));
            d.Restore();
        }

        private void CounterTop(uint tint, float fade)
        {
            D.Part(LookArt(LookPart.Counter), 0f, 0f, 1f, 1f, -540f, 330f, 1080f, 260f, tint);
            if (Changing == LookPart.Counter && fade < 1f) D.Part(ChangedFrom, 0f, 0f, 1f, 1f, -540f, 330f, 1080f, 260f, MiniDraw.Fade(tint, 1f - fade));
            // Vitrin ışığı ve saatler
            D.Rect(-504f, 404f, 1008f, 150f, C(0xFFE2A8, 0.16f + 0.12f * Night), C(0xFFE2A8, 0f));
            for (int i = 0; i < _watches.Length; i++) D.Img("Watches/" + _watches[i].Model.Id, (i - (_watches.Length - 1) / 2f) * 126f, 479f, 98f, 137f, (i % 2 == 0 ? -1f : 1f) * 0.05f, 1f, 0.5f, 0.5f, 1f, 1f, C(Mix(0xFFFFFF, 0xC8C4D8, Night)));
            foreach (float x in new[] { -420f, -70f, 280f }) D.Poly(C(0xFFFFFF, 0.09f), x, 408f, x + 60f, 408f, x - 30f, 550f, x - 90f, 550f);
            D.Img("Shop/pillow", 263f, 372f, 252f, 81f, 0f, 1f, 0.5f, 1f, 1f, 1f, tint);
        }

        private void Lamps()
        {
            foreach (var p in Plan.Items)
            {
                var g = p.Good;
                if (g.Glow < 0 || p.Pop < 0f) continue;
                RoomPlan.Bounds(p, out _, out float y0, out _, out float y1);
                float y = (g.Kind == RoomKind.Ceiling ? y0 : g.Kind == RoomKind.Wall ? (y0 + y1) / 2f : y1) + g.GlowY * RoomPlan.ScaleOf(p);
                float a = Lerp(g.Kind == RoomKind.Ceiling || g.Id == "tabela" ? 0.2f : 0.12f, 0.62f, Night);
                D.Glow(p.X, y, 4f, g.GlowR * 0.38f, C(Mix(g.Glow, 0xFFFFFF, 0.4f), a));
                D.Glow(p.X, y, 4f, g.GlowR, C(g.Glow, a * 0.75f));
            }
        }

        /// <summary>Elde tutulan eşya ve oraya sığıp sığmadığı.</summary>
        protected virtual RoomItem Held => null;
        protected virtual bool HeldFits => true;
    }
}
