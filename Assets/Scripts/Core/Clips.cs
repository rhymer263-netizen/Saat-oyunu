using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    public enum ClipKind
    {
        Art,    // Resources/Art altındaki çizim
        Icon,   // Art/Icons (renkle boyanabilir)
        Box,    // yuvarlak köşeli dikdörtgen
        Circle,
        Ring,
        Text,
    }

    /// <summary>Bir oyuncunun t anındaki hâli. Konum sahnenin ortasına göre (y yukarı), açı derece (saat yönünün tersi).</summary>
    public struct ClipPose
    {
        public float T, X, Y, Scale, Rot, Alpha;
    }

    /// <summary>Kısa filmdeki bir parça: saat, bez, el, düğme, yazı... Anahtar karelerin arası yumuşak geçer.</summary>
    public sealed class ClipActor
    {
        public ClipKind Kind;
        public string Source;     // Art yolu, ikon adı ya da yazı
        public string Alt;        // ikinci kare (koşan adam); Fps ile dönüşümlü
        public float Fps;
        public int Cell = -1, Cells = 1; // yan yana hücreli çizimde hangi hücre
        public float W, H;
        public float PivotX = 0.5f, PivotY = 0.5f;
        public int Color = 0xFFFFFF;
        public int Size = 40;     // yazı boyu
        public float Radius = 24f;
        public readonly List<ClipPose> Keys = new List<ClipPose>();

        public ClipActor Key(float t, float x, float y, float scale = 1f, float rot = 0f, float alpha = 1f)
        {
            Keys.Add(new ClipPose { T = t, X = x, Y = y, Scale = scale, Rot = rot, Alpha = alpha });
            return this;
        }

        /// <summary>Son hâlinde t'ye kadar bekler, sonra (0,2 sn içinde) alfa değişir.</summary>
        public ClipActor Fade(float t, float alpha, float over = 0.2f)
        {
            var p = Keys[Keys.Count - 1];
            Key(t, p.X, p.Y, p.Scale, p.Rot, p.Alpha);
            return Key(t + over, p.X, p.Y, p.Scale, p.Rot, alpha);
        }

        /// <summary>Son hâlinde t'ye kadar bekler.</summary>
        public ClipActor Hold(float t)
        {
            var p = Keys[Keys.Count - 1];
            return Key(t, p.X, p.Y, p.Scale, p.Rot, p.Alpha);
        }

        /// <summary>Son yerinden yeni yere gider (diğer değerler aynı kalır).</summary>
        public ClipActor Move(float t, float x, float y)
        {
            var p = Keys[Keys.Count - 1];
            return Key(t, x, y, p.Scale, p.Rot, p.Alpha);
        }

        /// <summary>El ya da düğme: t anında basar gibi küçülüp geri gelir.</summary>
        public ClipActor Press(float t, float depth = 0.86f)
        {
            var p = Keys[Keys.Count - 1];
            Key(t, p.X, p.Y, p.Scale, p.Rot, p.Alpha);
            Key(t + 0.1f, p.X, p.Y, p.Scale * depth, p.Rot, p.Alpha);
            return Key(t + 0.28f, p.X, p.Y, p.Scale, p.Rot, p.Alpha);
        }

        /// <summary>(x0,y0) ile (x1,y1) arasında n kez gidip gelir; el ve bez gibi parçaların ovalaması.</summary>
        public ClipActor Scrub(float from, float to, float x0, float y0, float x1, float y1, int n)
        {
            var p = Keys[Keys.Count - 1];
            int steps = n * 2;
            for (int i = 0; i <= steps; i++)
            {
                bool far = i % 2 == 1;
                Key(from + (to - from) * i / steps, far ? x1 : x0, far ? y1 : y0, p.Scale, p.Rot, p.Alpha);
            }
            return this;
        }

        public ClipPose At(float t)
        {
            if (t <= Keys[0].T) return Keys[0];
            for (int i = 1; i < Keys.Count; i++)
            {
                if (t > Keys[i].T) continue;
                var a = Keys[i - 1];
                var b = Keys[i];
                float span = b.T - a.T;
                float u = span <= 0.0001f ? 1f : (t - a.T) / span;
                u = u * u * (3f - 2f * u);
                return new ClipPose
                {
                    T = t, X = a.X + (b.X - a.X) * u, Y = a.Y + (b.Y - a.Y) * u, Scale = a.Scale + (b.Scale - a.Scale) * u,
                    Rot = a.Rot + (b.Rot - a.Rot) * u, Alpha = a.Alpha + (b.Alpha - a.Alpha) * u,
                };
            }
            return Keys[Keys.Count - 1];
        }
    }

    /// <summary>Filmin altındaki kısa yazı (t'den sonra).</summary>
    public struct ClipNote
    {
        public float T;
        public string Text;
    }

    /// <summary>"Nasıl oynanır" filmi: birkaç saniyelik, sessiz, başa saran çizgi film. Oyunun kendi çizimleriyle oynar.</summary>
    public sealed class Clip
    {
        public const float Width = 880f, Height = 560f;

        public string Id;
        public string Title;
        public float Length;
        public int Back = 0x2A1F18;
        public readonly List<ClipActor> Actors = new List<ClipActor>();
        public readonly List<ClipNote> Notes = new List<ClipNote>();

        public string NoteAt(float t)
        {
            string text = "";
            foreach (var n in Notes) if (t >= n.T) text = n.Text;
            return text;
        }

        internal Clip Note(float t, string text)
        {
            Notes.Add(new ClipNote { T = t, Text = text });
            return this;
        }

        internal ClipActor Add(ClipActor a)
        {
            Actors.Add(a);
            return a;
        }

        internal ClipActor Art(string path, float w, float h) => Add(new ClipActor { Kind = ClipKind.Art, Source = path, W = w, H = h });

        internal ClipActor Icon(string name, float size, int color = 0xFFFFFF) =>
            Add(new ClipActor { Kind = ClipKind.Icon, Source = name, W = size, H = size, Color = color });

        internal ClipActor Box(float w, float h, int color, float radius = 24f) =>
            Add(new ClipActor { Kind = ClipKind.Box, W = w, H = h, Color = color, Radius = radius });

        internal ClipActor Circle(float size, int color) => Add(new ClipActor { Kind = ClipKind.Circle, W = size, H = size, Color = color });

        internal ClipActor Text(string text, int size, int color = 0xFFF4DC, float w = 420f) =>
            Add(new ClipActor { Kind = ClipKind.Text, Source = text, Size = size, Color = color, W = w, H = size * 1.5f });

        internal ClipActor Watch(string id, float w) => Art("Watches/" + id, w, w * 1.4f);

        internal ClipActor Hand(float t, float x, float y)
        {
            var h = Art("UI/hand", 170f, 170f);
            h.PivotX = 0.406f;
            h.PivotY = 0.94f;
            return h.Key(t, x + 120f, y - 170f, 1f, 12f, 0f).Key(t + 0.45f, x, y, 1f, 12f);
        }

        /// <summary>Dokunma halkası.</summary>
        internal void Tap(float t, float x, float y)
        {
            var r = Add(new ClipActor { Kind = ClipKind.Ring, W = 130f, H = 130f, Color = 0xFFD98A });
            r.Key(t, x, y, 0.3f, 0f, 0f).Key(t + 0.05f, x, y, 0.4f).Key(t + 0.5f, x, y, 1.5f, 0f, 0f);
        }

        /// <summary>Yazılı düğme; press anlarında basılır.</summary>
        internal void Button(string text, float x, float y, float w, int color, int textColor, float from, float to, params float[] press)
        {
            var b = Box(w, 92f, color, 30f);
            var l = Text(text, 36, textColor, w);
            foreach (var a in new[] { b, l })
            {
                if (from <= 0f) a.Key(0f, x, y);
                else a.Key(from, x, y, 0.8f, 0f, 0f).Key(from + 0.2f, x, y);
                foreach (float p in press) a.Press(p, 0.93f);
                if (to < Length) a.Fade(to, 0f);
            }
        }

        /// <summary>Yalnız [from, to) arasında görünen yazı (sayaç ve fiyat değişimleri).</summary>
        internal ClipActor Span(ClipActor a, float x, float y, float from, float to)
        {
            if (from > 0f) a.Key(from - 0.01f, x, y, 1f, 0f, 0f);
            a.Key(from, x, y, from > 0f ? 1.12f : 1f).Key(from + 0.15f, x, y);
            if (to < Length) a.Key(to - 0.01f, x, y).Key(to, x, y, 1f, 0f, 0f);
            return a;
        }
    }

    /// <summary>Oyundaki "nasıl oynanır" filmleri. Kimlikleri öğreticilerinkiyle aynıdır (Tutorial.Run / Offer).</summary>
    public static class Clips
    {
        private const string Watch0 = "t0_klasik", Watch1 = "t0_ahsap", Watch2 = "t0_altin";
        private const int Gold = 0xE2B04A, OnGold = 0x2B1D10, Green = 0x3FA65E, Red = 0xD2503F, White = 0xFFF4DC, Dark = 0x1C1410;

        private static List<Clip> _all;

        public static IReadOnlyList<Clip> All
        {
            get
            {
                if (_all == null)
                    _all = new List<Clip>
                    {
                        Sell(), Buy(), Cabinet(), Saatgram(), Furniture(), Clean(), RepairClean(), RepairStrap(), RepairPolish(),
                        RepairMovement(), Auction(), Chase(),
                    };
                return _all;
            }
        }

        public static Clip Get(string id)
        {
            foreach (var c in All) if (c.Id == id) return c;
            return null;
        }

        private static Clip New(string id, string title, float length) => new Clip { Id = id, Title = title, Length = length };

        // ------------------------------------------------------------------ pazarlık

        private static void Haggle(Clip c, float x0, float x1, string p0, string p1, string p2)
        {
            c.Art("Shop/background_mahalle", 880f, 1907f).Key(0f, 0f, -330f);
            c.Art("Shop/counter", 1080f, 260f).Key(0f, 0f, -190f);
            c.Art("Shop/pillow", 250f, 80f).Key(0f, -210f, -62f);

            // Kaydırıcı paneli
            c.Box(800f, 210f, Dark, 34f).Key(0f, 0f, -160f);
            c.Box(700f, 26f, 0x4A3A2C, 13f).Key(0f, 0f, -200f).Fade(2.9f, 0f);
            c.Art("UI/knob", 84f, 84f).Key(0f, x0, -200f).Key(1f, x0, -200f).Key(2.2f, x1, -200f).Fade(2.9f, 0f);
            c.Span(c.Text(p0, 58, Gold), 0f, -112f, 0f, 1.35f);
            c.Span(c.Text(p1, 58, Gold), 0f, -112f, 1.35f, 1.85f);
            c.Span(c.Text(p2, 58, Gold), 0f, -112f, 1.85f, 7f);
            c.Button("TEKLİF VER", 0f, -200f, 420f, Gold, OnGold, 3f, 4.3f, 3.75f);
            c.Button("KABUL", 0f, -200f, 420f, Green, White, 4.5f, 7f, 5.2f);
        }

        private static void HaggleHand(Clip c, float x0, float x1)
        {
            c.Hand(0.4f, x0, -205f).Hold(1f).Move(2.2f, x1, -205f).Hold(2.6f).Move(3.4f, 60f, -205f).Press(3.75f).Hold(4.8f).Press(5.2f)
                .Fade(5.7f, 0f);
            c.Tap(3.8f, 60f, -205f);
            c.Tap(5.25f, 60f, -205f);
        }

        /// <summary>Müşterinin yüzü: önce düşünceli, anlaşınca gülen.</summary>
        private static void Faces(Clip c, float x, float y, float happyAt)
        {
            c.Icon("mood2", 190f).Key(0f, x, y).Key(1f, x, y + 8f).Key(2f, x, y).Fade(happyAt, 0f, 0.05f);
            c.Icon("mood3", 190f).Key(0f, x, y, 0.8f, 0f, 0f).Key(happyAt, x, y, 0.8f, 0f, 0f).Key(happyAt + 0.1f, x, y, 1.15f)
                .Key(happyAt + 0.35f, x, y);
        }

        private static Clip Sell()
        {
            var c = New("sell", "Saat sat", 7f).Note(0f, "Fiyatı sağa kaydır").Note(2.7f, "Teklif ver").Note(4.5f, "Anlaş, paranı al");
            Haggle(c, -230f, 170f, "2.100 TL", "2.500 TL", "2.900 TL");
            c.Watch(Watch0, 150f).Key(0f, -210f, 30f).Key(5.4f, -210f, 30f).Key(6.1f, 190f, 120f, 0.6f, -12f, 0f);
            Faces(c, 190f, 110f, 5.3f);
            for (int i = 0; i < 4; i++)
            {
                float t = 5.4f + i * 0.12f;
                c.Icon("coin", 84f).Key(t, 190f, 60f, 0.5f, 0f, 0f).Key(t + 0.12f, 170f, 90f).Key(t + 0.65f, -210f, 90f + i * 10f, 1f, 180f)
                    .Key(t + 0.9f, -210f, 90f, 0.7f, 180f, 0f);
            }
            HaggleHand(c, -230f, 170f);
            return c;
        }

        private static Clip Buy()
        {
            var c = New("buy", "Saat al", 7f).Note(0f, "Sola kaydır, ucuza iste").Note(2.7f, "Teklif ver").Note(4.5f, "Anlaş, saat senin");
            Haggle(c, 230f, -170f, "2.400 TL", "1.900 TL", "1.500 TL");
            Faces(c, 190f, 110f, 5.3f);
            c.Watch(Watch2, 150f).Key(0f, 30f, 40f, 0.75f, 8f).Key(5.4f, 30f, 40f, 0.75f, 8f).Key(6.1f, -210f, 30f);
            HaggleHand(c, 230f, -170f);
            return c;
        }

        private static Clip Cabinet()
        {
            var c = New("cabinet", "Fiyatı sen koy", 6f).Note(0f, "Vitrinden saat seç").Note(2f, "+ ile fiyatı artır").Note(4.2f, "Çok artırma, alıcı kaçar!");
            c.Back = 0x3B1420;
            c.Art("Cabinet/velvet", 880f, 560f).Key(0f, 0f, 0f);
            float[] xs = { -270f, 0f, 270f };
            string[] ids = { Watch1, Watch0, Watch2 };
            for (int i = 0; i < 3; i++)
            {
                var w = c.Watch(ids[i], 170f).Key(0f, xs[i], 110f);
                if (i == 1) w.Key(1.1f, 0f, 110f).Key(1.3f, 0f, 118f, 1.14f);
                else w.Key(1.1f, xs[i], 110f).Key(1.3f, xs[i], 110f, 1f, 0f, 0.45f);
                if (i != 1)
                {
                    c.Box(170f, 54f, White, 12f).Key(0f, xs[i], -40f).Fade(1.1f, 0.45f);
                    c.Text(i == 0 ? "1.800 TL" : "3.200 TL", 32, OnGold, 170f).Key(0f, xs[i], -40f).Fade(1.1f, 0.45f);
                }
            }
            c.Box(210f, 66f, White, 14f).Key(0f, 0f, -42f, 0.8f).Key(1.1f, 0f, -42f, 0.8f).Key(1.3f, 0f, -42f);
            c.Span(c.Text("2.400 TL", 40, OnGold, 220f), 0f, -42f, 0f, 2.7f);
            c.Span(c.Text("2.600 TL", 40, OnGold, 220f), 0f, -42f, 2.7f, 3.3f);
            c.Span(c.Text("2.800 TL", 40, OnGold, 220f), 0f, -42f, 3.3f, 6f);
            c.Box(620f, 130f, Dark, 34f).Key(1.2f, 0f, -300f, 1f, 0f, 0f).Key(1.5f, 0f, -180f);
            foreach (int s in new[] { -1, 1 })
            {
                var b = c.Circle(96f, s < 0 ? 0x6B5644 : Gold).Key(1.2f, s * 200f, -300f, 1f, 0f, 0f).Key(1.5f, s * 200f, -180f);
                var g = c.Icon(s < 0 ? "minus" : "plus", 56f, s < 0 ? White : OnGold).Key(1.2f, s * 200f, -300f, 1f, 0f, 0f).Key(1.5f, s * 200f, -180f);
                if (s < 0) continue;
                b.Press(2.6f).Press(3.2f);
                g.Press(2.6f).Press(3.2f);
            }
            c.Text("ETİKET", 34, White, 260f).Key(1.2f, 0f, -300f, 1f, 0f, 0f).Key(1.5f, 0f, -180f);
            c.Hand(0.3f, 0f, 90f).Press(1f).Hold(1.5f).Move(2.2f, 205f, -185f).Press(2.6f).Press(3.2f).Fade(3.9f, 0f);
            c.Tap(1.05f, 0f, 90f);
            c.Tap(2.65f, 205f, -185f);
            c.Tap(3.25f, 205f, -185f);
            c.Icon("mood0", 150f).Key(4.1f, 0f, 110f, 0.5f, 0f, 0f).Key(4.35f, 280f, 60f);
            return c;
        }

        // ------------------------------------------------------------------ dükkân dışı

        private static Clip Saatgram()
        {
            var c = New("saatgram", "Saatgram'da paylaş", 7f).Note(0f, "Her gün bir saat paylaş").Note(2.3f, "Beğeni topla").Note(4.4f, "Yarın yeni müşteri gelsin");
            c.Back = 0x33204A;
            c.Box(520f, 620f, 0x0B0B0E, 60f).Key(0f, 0f, -20f).Key(4.2f, 0f, -20f).Key(4.7f, -200f, -20f, 0.8f);
            c.Art("Saatgram/bogaz", 480f, 360f).Key(0f, 0f, 50f).Key(4.2f, 0f, 50f).Key(4.7f, -200f, 36f, 0.8f);
            c.Watch(Watch0, 170f).Key(0f, 0f, 40f, 1f, -8f).Key(4.2f, 0f, 40f, 1f, -8f).Key(4.7f, -200f, 28f, 0.8f, -8f);
            c.Box(300f, 84f, 0xC2417C, 28f).Key(0f, 0f, -200f).Press(1.1f, 0.93f).Fade(1.6f, 0f);
            c.Text("PAYLAŞ", 36, White, 300f).Key(0f, 0f, -200f).Press(1.1f, 0.93f).Fade(1.6f, 0f);
            c.Box(480f, 360f, 0xFFFFFF, 0f).Key(1.25f, 0f, 50f, 1f, 0f, 0f).Key(1.32f, 0f, 50f, 1f, 0f, 0.95f).Key(1.75f, 0f, 50f, 1f, 0f, 0f);
            for (int i = 0; i < 6; i++)
            {
                float t = 2f + i * 0.28f, x = -170f + (i * 137) % 340;
                c.Icon("heart", 78f, 0xFF5C7A).Key(t, x, -150f, 0.4f, 0f, 0f).Key(t + 0.2f, x + 10f, -90f, 1f, 8f)
                    .Key(t + 1.2f, x - 14f, 190f, 1f, -8f, 0f);
            }
            c.Text("148 beğeni", 40, White).Key(2.1f, 0f, -200f, 0.8f, 0f, 0f).Key(2.35f, 0f, -200f).Fade(4.2f, 0f);
            for (int i = 0; i < 3; i++)
            {
                float t = 4.7f + i * 0.3f;
                c.Icon("mood3", 140f).Key(t, 540f, 120f - i * 140f, 1f, 0f, 0f).Key(t + 0.45f, 200f + (i % 2) * 90f, 120f - i * 140f);
            }
            c.Hand(0.3f, 40f, -205f).Press(1.1f).Fade(1.6f, 0f);
            c.Tap(1.15f, 40f, -205f);
            return c;
        }

        private static Clip Furniture()
        {
            var c = New("furniture", "Dükkânını döşe", 7f).Note(0f, "Mobilyacıdan eşya al").Note(2.9f, "Dükkânın güzelleşsin").Note(4.6f, "Daha çok müşteri gelsin");
            c.Art("Venues/mobilyaci", 880f, 1059f).Key(0f, 0f, -230f).Fade(2.6f, 0f, 0.4f);
            c.Art("Shop/background_mahalle", 880f, 1907f).Key(2.6f, 0f, -330f, 1f, 0f, 0f).Key(3f, 0f, -330f);
            c.Art("Shop/counter", 1080f, 260f).Key(2.6f, 0f, -190f, 1f, 0f, 0f).Key(3f, 0f, -190f);
            c.Box(440f, 330f, Dark, 34f).Key(0f, 0f, -30f, 1f, 0f, 0.92f).Fade(2f, 0f);
            c.Art("Furniture/bitki", 130f, 203f).Key(0f, 0f, 20f).Key(1.6f, 0f, 20f).Key(2.2f, 0f, 60f, 1.3f).Key(3f, -270f, 45f, 1.25f)
                .Key(3.15f, -270f, 45f, 1.4f).Key(3.35f, -270f, 45f, 1.25f);
            c.Button("SATIN AL", 0f, -140f, 340f, Gold, OnGold, 0f, 2f, 1.2f);
            for (int i = 0; i < 6; i++)
            {
                double a = i * Math.PI / 3;
                float dx = (float)Math.Cos(a), dy = (float)Math.Sin(a);
                c.Icon("sparkle", 60f, 0xFFE7A8).Key(3.1f, -270f, 60f, 0.3f, 0f, 0f).Key(3.25f, -270f + dx * 70f, 60f + dy * 80f)
                    .Key(3.9f, -270f + dx * 150f, 60f + dy * 170f, 0.6f, 60f, 0f);
            }
            for (int i = 0; i < 3; i++)
            {
                float t = 4.4f + i * 0.35f;
                c.Icon("mood3", 170f).Key(t, 560f, 20f, 1f, 0f, 0f).Key(t + 0.6f, -60f + i * 170f, 20f).Key(t + 0.8f, -60f + i * 170f, 38f)
                    .Key(t + 1f, -60f + i * 170f, 20f);
            }
            c.Hand(0.3f, 40f, -145f).Press(1.2f).Fade(1.7f, 0f);
            c.Tap(1.25f, 40f, -145f);
            return c;
        }

        private static Clip Auction()
        {
            var c = New("auction", "Canlı mezat", 7f).Note(0f, "Rakipler fiyatı artırır").Note(1.9f, "Sen de teklif ver").Note(4.4f, "Son teklif kazanır");
            c.Back = 0x1E2A44;
            c.Art("UI/glow", 620f, 620f).Key(0f, 0f, 90f, 1f, 0f, 0.45f);
            c.Watch(Watch2, 190f).Key(0f, 0f, 90f).Key(5.2f, 0f, 90f).Key(5.5f, 0f, 90f, 1.2f).Key(5.8f, 0f, 90f, 1.1f);
            c.Icon("mood2", 120f).Key(0f, -320f, 120f).Press(0.6f, 1.2f).Press(3.1f, 1.2f).Key(5.2f, -320f, 120f).Key(5.5f, -320f, 100f, 0.9f, 0f, 0.4f);
            c.Icon("mood2", 120f).Key(0f, 320f, 120f).Press(1.3f, 1.2f).Key(5.2f, 320f, 120f).Key(5.5f, 320f, 100f, 0.9f, 0f, 0.4f);
            c.Box(440f, 84f, Dark, 28f).Key(0f, 0f, -90f);
            string[] prices = { "1.000 TL", "1.100 TL", "1.200 TL", "1.300 TL", "1.400 TL", "1.500 TL" };
            float[] times = { 0f, 0.7f, 1.4f, 2.5f, 3.2f, 4.4f, 7f };
            for (int i = 0; i < prices.Length; i++)
                c.Span(c.Text(prices[i], 50, i == 3 || i == 5 ? 0x8FE3A4 : White), 0f, -90f, times[i], times[i + 1]);
            c.Button("TEKLİF VER", 0f, -200f, 400f, Gold, OnGold, 0f, 5f, 2.4f, 4.3f);
            c.Button("SATILDI!", 0f, -200f, 400f, Green, White, 5.2f, 7f);
            c.Icon("gavel", 150f, 0xE8C27A).Key(4.8f, 230f, -60f, 1f, 40f, 0f).Key(5f, 230f, -40f, 1f, 40f).Key(5.2f, 230f, -80f, 1f, -10f)
                .Key(5.4f, 230f, -70f, 1f, 5f);
            c.Hand(1.6f, 50f, -205f).Press(2.4f).Hold(3f).Press(4.3f).Fade(4.8f, 0f);
            c.Tap(2.45f, 50f, -205f);
            c.Tap(4.35f, 50f, -205f);
            return c;
        }

        // ------------------------------------------------------------------ mini oyunlar

        private static Clip Clean()
        {
            var c = New("clean", "Dükkânı temizle", 7f).Note(0f, "Bezle lekeyi ovala").Note(3.4f, "Çöpü faraşa süpür");
            c.Art("Minigame/clean_counter", 880f, 634f).Key(0f, 0f, 0f).Fade(3.2f, 0f);
            c.Watch(Watch1, 120f).Key(0f, 190f, 10f).Fade(3.2f, 0f);
            c.Watch(Watch0, 120f).Key(0f, -120f, 10f).Fade(3.2f, 0f);
            c.Art("Minigame/smudge_ring", 160f, 160f).Key(0f, 190f, 40f, 1f, 0f, 0.9f).Fade(3.2f, 0f);
            c.Art("Minigame/smudge_finger", 210f, 238f).Key(0f, -120f, 20f).Key(1f, -120f, 20f).Key(2.6f, -120f, 20f, 1f, 0f, 0f);
            c.Art("Minigame/cloth", 210f, 192f).Key(0.3f, 60f, -160f, 1f, 0f, 0f).Key(0.8f, -210f, 20f).Scrub(1f, 2.7f, -210f, 20f, -30f, 40f, 3)
                .Fade(2.9f, 0f);
            c.Hand(0.35f, -210f, 10f).Scrub(1f, 2.7f, -210f, 10f, -30f, 30f, 3).Fade(2.9f, 0f);

            c.Art("Minigame/clean_floor", 880f, 968f).Key(3.2f, 0f, -120f, 1f, 0f, 0f).Key(3.4f, 0f, -120f);
            c.Art("Minigame/dustpan", 290f, 236f).Key(3.2f, 60f, -160f, 1f, 0f, 0f).Key(3.4f, 60f, -160f);
            c.Art("Minigame/trash_paper", 110f, 100f).Key(3.2f, 60f, 110f, 1f, 0f, 0f).Key(3.4f, 60f, 110f).Key(4.5f, 60f, 110f)
                .Key(5.6f, 60f, -110f, 0.9f, 140f).Key(5.8f, 60f, -130f, 0.6f, 150f, 0f);
            c.Art("Minigame/trash_leaf", 110f, 85f).Key(3.2f, 20f, 60f, 1f, 0f, 0f).Key(3.4f, 0f, 60f).Key(4.7f, 0f, 60f)
                .Key(5.6f, 30f, -110f, 0.9f, -120f).Key(5.8f, 30f, -130f, 0.6f, -130f, 0f);
            var b = c.Art("Minigame/broom", 170f, 363f);
            b.PivotY = 0.06f;
            b.Key(3.4f, 150f, 260f, 1f, 0f, 0f).Key(3.9f, 50f, 180f).Key(4.4f, 50f, 180f).Key(5.6f, 50f, -60f).Hold(6f).Fade(6.1f, 0f);
            c.Hand(3.5f, 55f, 240f).Hold(4.4f).Move(5.6f, 55f, 0f).Fade(6.1f, 0f);
            c.Icon("sparkle", 150f, 0xFFE7A8).Key(5.9f, -220f, 60f, 0.3f, 0f, 0f).Key(6.2f, -220f, 60f).Key(6.9f, -220f, 60f, 0.8f, 40f, 0f);
            return c;
        }

        /// <summary>Bakım tezgâhı: ortada saat, altta alet düğmeleri. picks: hangi alet ne zaman seçilir.</summary>
        private static void Bench(Clip c, string[] tools, float[] picks, int first)
        {
            c.Back = 0x1F3B34;
            c.Art("Minigame/strap_mat", 1000f, 900f).Key(0f, 0f, 0f);
            c.Art("StrapGame/" + Watch0 + "_head", 400f, 400f).Key(0f, 0f, 70f);
            float w = 800f / tools.Length;
            for (int i = 0; i < tools.Length; i++)
            {
                float x = -400f + w * (i + 0.5f);
                c.Box(w - 20f, 86f, Dark, 24f).Key(0f, x, -220f);
                int k = i - first;
                if (k >= 0 && k < picks.Length)
                {
                    float off = k + 1 < picks.Length ? picks[k + 1] : c.Length;
                    var on = c.Box(w - 20f, 86f, Gold, 24f).Key(picks[k] - 0.01f, x, -220f, 1f, 0f, 0f).Key(picks[k], x, -220f);
                    if (off < c.Length) on.Key(off - 0.01f, x, -220f).Key(off, x, -220f, 1f, 0f, 0f);
                }
                c.Text(tools[i], 34, White, w).Key(0f, x, -220f);
            }
        }

        private static float ToolX(int i, int n) => -400f + 800f / n * (i + 0.5f);

        private static Clip RepairClean()
        {
            var c = New("repair_clean", "Saati temizle", 8f).Note(0f, "Fırçayla tozu al").Note(2.8f, "Lekeye sprey sık").Note(5f, "Bezle sil");
            Bench(c, new[] { "FIRÇA", "SPREY", "BEZ" }, new[] { 0.8f, 3f, 5.2f }, 0);
            c.Art("Minigame/dust", 190f, 134f).Key(0f, -50f, 130f).Key(1.4f, -50f, 130f).Key(2.5f, -20f, 170f, 1.2f, 0f, 0f);
            var stain = c.Circle(120f, 0x8A6A2A).Key(0f, 70f, 10f, 1f, 0f, 0.65f).Key(5.6f, 70f, 10f, 1f, 0f, 0.65f).Key(6.9f, 70f, 10f, 0.8f, 0f, 0f);
            stain.Radius = 60f;
            for (int i = 0; i < 5; i++)
            {
                double a = i * 1.257;
                float x = 70f + (float)Math.Cos(a) * 42f, y = 10f + (float)Math.Sin(a) * 42f;
                c.Circle(58f, 0xEAF6FF).Key(3.9f + i * 0.05f, x, y, 0.2f, 0f, 0f).Key(4.2f + i * 0.05f, x, y, 1f, 0f, 0.9f)
                    .Key(5.6f + i * 0.1f, x, y, 1f, 0f, 0.9f).Key(6.4f + i * 0.1f, x, y, 0.8f, 0f, 0f);
            }
            var brush = c.Art("Minigame/broom", 90f, 192f);
            brush.PivotY = 0.06f;
            brush.Key(0.8f, ToolX(0, 3), -180f, 1f, -20f, 0f).Key(1.2f, -110f, 110f, 1f, -20f).Scrub(1.3f, 2.4f, -110f, 110f, 20f, 120f, 3).Fade(2.5f, 0f);
            c.Art("Minigame/cloth", 170f, 156f).Key(5.2f, ToolX(2, 3), -180f, 1f, 0f, 0f).Key(5.5f, 10f, 0f).Scrub(5.6f, 7f, 10f, 0f, 130f, 20f, 3).Fade(7.2f, 0f);
            c.Hand(0.2f, ToolX(0, 3), -220f).Press(0.75f).Move(1.25f, -90f, 160f).Scrub(1.3f, 2.4f, -90f, 160f, 40f, 170f, 3)
                .Move(2.9f, ToolX(1, 3), -220f).Press(2.95f).Move(3.8f, 70f, 10f).Press(3.85f).Hold(4.4f).Move(5.1f, ToolX(2, 3), -220f).Press(5.15f)
                .Move(5.6f, 20f, 0f).Scrub(5.65f, 7f, 20f, 0f, 140f, 20f, 3).Fade(7.2f, 0f);
            c.Tap(0.8f, ToolX(0, 3), -220f);
            c.Tap(3f, ToolX(1, 3), -220f);
            c.Tap(3.9f, 70f, 10f);
            c.Tap(5.2f, ToolX(2, 3), -220f);
            return c;
        }

        private static Clip RepairPolish()
        {
            var c = New("repair_polish", "Çiziği parlat", 8f).Note(0f, "Çiziğe pasta sür").Note(2.6f, "Keçeyle ovala, ısı yeşilde kalsın").Note(6f, "Bezle sil");
            Bench(c, new[] { "KABA", "İNCE", "KEÇE", "BEZ" }, new[] { 0.8f, 2.9f, 6f }, 1);
            c.Box(210f, 12f, 0xF4F4F4, 6f).Key(0f, 0f, 80f, 1f, 25f, 0.95f).Key(3.6f, 0f, 80f, 1f, 25f, 0.95f).Key(5.6f, 0f, 80f, 1f, 25f, 0f);
            c.Box(220f, 44f, 0x6FA8FF, 22f).Key(1.6f, -30f, 70f, 0.2f, 25f, 0f).Key(2.1f, 0f, 80f, 1f, 25f, 0.8f).Key(4f, 0f, 80f, 1f, 25f, 0.8f)
                .Key(5.6f, 0f, 80f, 1f, 25f, 0.25f).Key(6.7f, 0f, 80f, 1f, 25f, 0.25f).Key(7.4f, 0f, 80f, 1f, 25f, 0f);
            // Isı göstergesi
            c.Box(54f, 300f, Dark, 27f).Key(0f, 360f, 70f);
            c.Box(34f, 80f, Red, 14f).Key(0f, 360f, 170f);
            c.Box(34f, 110f, Green, 14f).Key(0f, 360f, 70f);
            c.Box(34f, 70f, 0x5B7FB5, 14f).Key(0f, 360f, -28f);
            c.Box(74f, 14f, White, 7f).Key(0f, 360f, -40f).Key(3.5f, 360f, -40f).Key(4.2f, 360f, 60f).Key(4.7f, 360f, 95f).Key(5.2f, 360f, 65f)
                .Key(5.7f, 360f, 80f).Key(6.6f, 360f, -30f);
            var felt = c.Circle(110f, 0xE9DCC2).Key(2.9f, ToolX(2, 4), -180f, 1f, 0f, 0f).Key(3.5f, -80f, 45f).Scrub(3.6f, 5.6f, -80f, 45f, 80f, 115f, 4)
                .Fade(5.7f, 0f);
            felt.Radius = 55f;
            c.Art("Minigame/cloth", 170f, 156f).Key(6f, ToolX(3, 4), -180f, 1f, 0f, 0f).Key(6.5f, -60f, 55f).Scrub(6.6f, 7.5f, -60f, 55f, 60f, 105f, 2).Fade(7.6f, 0f);
            c.Hand(0.2f, ToolX(1, 4), -220f).Press(0.75f).Move(1.5f, 0f, 80f).Press(1.55f).Hold(2.2f).Move(2.8f, ToolX(2, 4), -220f).Press(2.85f)
                .Move(3.55f, -70f, 40f).Scrub(3.6f, 5.6f, -70f, 40f, 90f, 110f, 4).Move(5.95f, ToolX(3, 4), -220f).Press(5.96f).Move(6.55f, -50f, 50f)
                .Scrub(6.6f, 7.5f, -50f, 50f, 70f, 100f, 2).Fade(7.6f, 0f);
            c.Tap(0.8f, ToolX(1, 4), -220f);
            c.Tap(1.6f, 0f, 80f);
            c.Tap(2.9f, ToolX(2, 4), -220f);
            c.Tap(6f, ToolX(3, 4), -220f);
            return c;
        }

        private static ClipActor StrapPiece(Clip c, int cell)
        {
            var a = c.Art("StrapGame/" + Watch0 + "_strap", 144f, 209f);
            a.Cell = cell;
            a.Cells = 4;
            return a;
        }

        private static Clip RepairStrap()
        {
            var c = New("repair_strap", "Kayış değiştir", 8f).Note(0f, "Pimi içeri it").Note(1.5f, "Eski kayışı at").Note(4f, "Yenisini yerine sürükle");
            c.Back = 0x1F3B34;
            c.Art("Minigame/strap_mat", 1000f, 900f).Key(0f, 0f, 0f);
            const float x = -90f, off = 133f;
            StrapPiece(c, 2).Key(0f, x, off).Key(1.9f, x, off).Key(2.4f, x - 330f, off + 60f, 1f, 70f, 0f);
            StrapPiece(c, 3).Key(0f, x, -off).Key(2.8f, x, -off).Key(3.4f, x - 330f, -off - 60f, 1f, -70f, 0f);
            StrapPiece(c, 0).Key(0f, 300f, 130f).Key(4.4f, 300f, 130f).Key(5.2f, x, off);
            StrapPiece(c, 1).Key(0f, 300f, -130f).Key(5.9f, 300f, -130f).Key(6.7f, x, -off);
            c.Art("StrapGame/" + Watch0 + "_head", 274f, 274f).Key(0f, x, 0f);
            var ring = c.Add(new ClipActor { Kind = ClipKind.Ring, W = 60f, H = 60f, Color = 0xFFD98A });
            ring.Key(0f, x + 62f, 112f).Key(0.5f, x + 62f, 112f, 1.3f).Key(1f, x + 62f, 112f).Key(1.4f, x + 30f, 112f, 1f, 0f, 0f);
            c.Hand(0.3f, x + 66f, 108f).Hold(1f).Move(1.4f, x + 30f, 108f).Move(1.8f, x, off + 30f).Hold(1.9f).Move(2.4f, x - 230f, off + 80f)
                .Move(2.75f, x, -off).Hold(2.8f).Move(3.4f, x - 230f, -off - 20f).Move(4.3f, 300f, 130f).Hold(4.4f).Move(5.2f, x, off)
                .Move(5.8f, 300f, -130f).Hold(5.9f).Move(6.7f, x, -off).Fade(6.9f, 0f);
            c.Icon("check", 110f, 0x8FE3A4).Key(6.8f, x + 210f, 0f, 0.3f, 0f, 0f).Key(7.1f, x + 210f, 0f, 1.1f).Key(7.3f, x + 210f, 0f);
            return c;
        }

        private static Clip RepairMovement()
        {
            var c = New("repair_movement", "Makineyi tamir et", 7.5f).Note(0f, "Parçayı gölgesine sürükle").Note(3.8f, "İğne yeşildeyken dokun");
            c.Back = 0x1F3B34;
            c.Art("Minigame/strap_mat", 1000f, 900f).Key(0f, 0f, 0f);
            c.Circle(430f, 0x8C6B34).Key(0f, -130f, 20f).Key(3.6f, -130f, 20f).Key(4f, -130f, 60f, 0.8f);
            c.Circle(390f, 0xC49A55).Key(0f, -130f, 20f).Key(3.6f, -130f, 20f).Key(4f, -130f, 60f, 0.8f);
            c.Icon("gear", 190f, 0x5E4520).Key(0f, -190f, 70f, 1f, 0f, 0.8f).Key(3.6f, -190f, 70f, 1f, 0f, 0.8f).Fade(3.61f, 0f, 0.05f);
            c.Icon("gear", 130f, 0x5E4520).Key(0f, -50f, -60f, 1f, 0f, 0.8f).Key(3.6f, -50f, -60f, 1f, 0f, 0.8f).Fade(3.61f, 0f, 0.05f);
            c.Icon("gear", 190f, 0xF2D48A).Key(0f, 300f, 110f).Key(0.9f, 300f, 110f).Key(1.7f, -190f, 70f).Key(3.6f, -190f, 70f, 1f, 90f)
                .Key(4f, -178f, 100f, 0.8f, 120f).Key(7.4f, -178f, 100f, 0.8f, 420f);
            c.Icon("gear", 130f, 0xD9DDE3).Key(0f, 300f, -80f).Key(2.3f, 300f, -80f).Key(3.1f, -50f, -60f).Key(3.6f, -50f, -60f, 1f, -40f)
                .Key(4f, -66f, -4f, 0.8f, -60f).Key(7.4f, -66f, -4f, 0.8f, -420f);
            c.Box(760f, 74f, Dark, 30f).Key(3.7f, 0f, -200f, 1f, 0f, 0f).Key(4f, 0f, -200f);
            c.Box(150f, 50f, Green, 18f).Key(3.7f, 90f, -200f, 1f, 0f, 0f).Key(4f, 90f, -200f);
            c.Box(14f, 92f, White, 7f).Key(3.7f, -340f, -200f, 1f, 0f, 0f).Key(4f, -340f, -200f).Key(4.7f, 340f, -200f).Key(5.4f, -340f, -200f)
                .Key(5.95f, 90f, -200f).Hold(7.5f);
            c.Hand(0.3f, 300f, 110f).Hold(0.9f).Move(1.7f, -190f, 70f).Hold(1.8f).Move(2.2f, 300f, -80f).Hold(2.3f).Move(3.1f, -50f, -60f)
                .Move(4.2f, 160f, 40f).Hold(5.8f).Press(5.85f).Fade(6.5f, 0f);
            c.Tap(5.92f, 160f, 40f);
            c.Icon("check", 130f, 0x8FE3A4).Key(6.1f, 280f, 60f, 0.3f, 0f, 0f).Key(6.4f, 280f, 60f, 1.1f).Key(6.6f, 280f, 60f);
            return c;
        }

        private static Clip Chase()
        {
            var c = New("chase", "Hırsızı yakala", 7.2f).Note(0f, "Yana kaydır: şerit değiştir").Note(2.4f, "Yukarı kaydır: zıpla").Note(4.8f, "Aşağı kaydır: kay");
            c.Art("Minigame/chase_street", 880f, 1304f).Key(0f, 0f, 40f);
            var thief = c.Art("Minigame/runner_thief_run1", 110f, 161f).Key(0f, 0f, 90f).Key(2f, 20f, 92f).Key(4f, -20f, 88f).Key(7.2f, 0f, 60f, 1.15f);
            thief.Alt = "Minigame/runner_thief_run2";
            thief.Fps = 7f;
            c.Art("Minigame/ob_cart", 300f, 350f).Key(0.2f, 0f, 60f, 0.2f, 0f, 0f).Key(0.5f, 0f, 40f, 0.3f).Key(2f, 0f, -260f, 1.15f).Key(2.2f, 0f, -420f, 1.3f, 0f, 0f);
            c.Art("Minigame/ob_crate", 260f, 190f).Key(2.5f, -60f, 40f, 0.2f, 0f, 0f).Key(2.8f, -70f, 20f, 0.3f).Key(4.1f, -210f, -230f, 1f).Key(4.4f, -250f, -420f, 1.3f, 0f, 0f);
            // Koşan / kayan oyuncu
            var run = c.Art("Minigame/runner_player_run1", 210f, 308f);
            run.Alt = "Minigame/runner_player_run2";
            run.Fps = 8f;
            run.Key(0f, 0f, -140f).Key(1f, 0f, -140f).Key(1.35f, -210f, -140f).Key(3.5f, -210f, -140f).Key(3.85f, -210f, 20f).Key(4.25f, -210f, -140f)
                .Key(5.8f, -210f, -140f).Key(5.81f, -210f, -140f, 1f, 0f, 0f).Key(6.6f, -210f, -140f, 1f, 0f, 0f).Key(6.61f, -210f, -140f);
            c.Art("Minigame/runner_player_slide", 210f, 308f).Key(5.8f, -210f, -160f, 1f, 0f, 0f).Key(5.81f, -210f, -160f).Key(6.6f, -210f, -160f)
                .Key(6.61f, -210f, -160f, 1f, 0f, 0f);
            c.Art("Minigame/ob_banner", 1000f, 440f).Key(4.8f, 0f, 70f, 0.2f, 0f, 0f).Key(5.1f, 0f, 60f, 0.3f).Key(6.3f, 0f, 60f, 1.1f).Key(6.6f, 0f, 160f, 1.6f, 0f, 0f);
            c.Hand(0.3f, 260f, -80f).Hold(0.95f).Move(1.25f, 60f, -80f).Fade(1.3f, 0f);
            c.Hand(2.8f, 220f, -180f).Hold(3.4f).Move(3.7f, 220f, 20f).Fade(3.8f, 0f);
            c.Hand(5.1f, 220f, 40f).Hold(5.7f).Move(6f, 220f, -160f).Fade(6.1f, 0f);
            return c;
        }
    }
}
