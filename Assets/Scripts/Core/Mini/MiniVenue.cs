using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Haritadaki dükkânların (mobilyacı, toptancı, güvenlik, reklam ajansı) canlı sahnelerinin ortak yanı: satıcı ve
    /// konuşma balonu, fiyat etiketi, ışık, onay rozeti. Sahneler alışverişi yapmaz; dokunulanı ekrana bildirir, ekran
    /// satın alınca hangi animasyonun oynayacağını söyler.
    /// </summary>
    public abstract class MiniVenue : MiniPlay
    {
        /// <summary>Üstteki çipler için bırakılan boşluk.</summary>
        public float Top = 250f;

        protected readonly MiniPerson Seller;
        protected string[] Lines = Array.Empty<string>();
        protected float SayT = 9f;
        protected string Mood = "happy";
        protected float Blink = 2f;
        private readonly int _wrap;

        protected MiniVenue(Customer seller, int wrap, int seed) : base(seed)
        {
            Limit = 1e9f;
            Used = true;
            _wrap = wrap;
            Seller = seller == null ? null : new MiniPerson(seller.Look, seller.Female, (int)seller.Tier, seller.Persona);
        }

        /// <summary>Satıcı konuşur.</summary>
        public void Say(string text, string mood = "happy")
        {
            Lines = Wrap(text, _wrap);
            SayT = 0f;
            Mood = mood;
        }

        protected static string[] Wrap(string text, int width)
        {
            var lines = new List<string>();
            string line = "";
            foreach (string word in (text ?? "").Split(' '))
            {
                if (line.Length > 0 && line.Length + word.Length + 1 > width)
                {
                    lines.Add(line);
                    line = "";
                }
                line = line.Length == 0 ? word : line + " " + word;
            }
            if (line.Length > 0) lines.Add(line);
            return lines.ToArray();
        }

        protected override void Tick(float dt)
        {
            SayT += dt;
            Blink -= dt;
            if (Blink < -0.13f) Blink = Rand(2f, 5.5f);
        }

        /// <summary>Satıcının büstü; konuşurken hafifçe sallanır. (x,y) alt ortası.</summary>
        protected void SellerBust(float x, float y, float w)
        {
            if (Seller == null) return;
            float bob = SayT < 1.2f && Lines.Length > 0 ? MathF.Sin(Clock * 14f) * 2.5f : MathF.Sin(Clock * 1.4f) * 2f;
            Seller.Bust(D, x, y + bob, w, SayT < 1.4f && Mood == "happy" ? "bigsmile" : Mood, Blink < 0f);
        }

        /// <summary>
        /// Konuşma balonu: alt kenarı y'de, kuyruğu (tx) yönünde aşağı bakar. Balon yazıya göre genişler; ortası x'tir.
        /// </summary>
        protected void Bubble(float x, float y, float tx, int size = 29, float max = 620f)
        {
            if (Lines.Length == 0) return;
            float t = Ease(SayT * 5f), lh = size * 1.26f, w = 0f;
            foreach (string l in Lines) w = MathF.Max(w, l.Length * size * 0.535f);
            w = MathF.Min(max, w + size * 1.9f);
            float h = Lines.Length * lh + size * 1.15f;
            x = Clamp(x, -498f + w / 2f, 498f - w / 2f);
            tx = Clamp(tx, x - w / 2f + 40f, x + w / 2f - 40f);
            D.Save();
            D.Translate(tx, y);
            D.Scale(t, t);
            D.Translate(x - tx, 0f);
            float q = tx - x;
            D.Box(-w / 2f + 3f, -h + 7f, w, h, 26f, C(Black, 0.22f));
            D.Poly(C(0xFFFBEF), q - 20f, -6f, q + 22f, -6f, q, 32f);
            D.Box(-w / 2f, -h, w, h, 26f, C(0xFFFBEF));
            for (int i = 0; i < Lines.Length; i++) D.Text(Lines[i], 0f, -h + size * 0.575f + lh * (i + 0.5f), size, C(0x3A2410), 0, false, w - 26f);
            D.Restore();
        }

        /// <summary>Yandan konuşma balonu: sol kenarı x'te, ortası y'de, kuyruğu sola (konuşana) bakar. stay: kaç saniye dursun.</summary>
        protected void SideBubble(float x, float y, int size = 28, float max = 460f, float stay = 1e9f)
        {
            if (Lines.Length == 0 || SayT > stay + 0.3f) return;
            float t = SayT > stay ? 1f - Smooth((SayT - stay) / 0.3f) : Ease(SayT * 5f), lh = size * 1.26f, w = 0f;
            foreach (string l in Lines) w = MathF.Max(w, l.Length * size * 0.535f);
            w = MathF.Min(max, w + size * 1.9f);
            float h = Lines.Length * lh + size * 1.15f;
            D.Save();
            D.Translate(x, y);
            D.Scale(t, t);
            D.Box(3f, -h / 2f + 7f, w, h, 26f, C(Black, 0.22f));
            D.Poly(C(0xFFFBEF), 6f, -18f, 6f, 20f, -26f, 14f);
            D.Box(0f, -h / 2f, w, h, 26f, C(0xFFFBEF));
            for (int i = 0; i < Lines.Length; i++) D.Text(Lines[i], w / 2f, -h / 2f + size * 0.575f + lh * (i + 0.5f), size, C(0x3A2410), 0, false, w - 26f);
            D.Restore();
        }

        /// <summary>Kâğıt fiyat etiketi (ortası x,y). kind: 0 fiyat, 1 seçili, 2 alındı, 3 kilitli.</summary>
        protected float Tag(float x, float y, string text, int kind = 0, int size = 26, float max = 0f)
        {
            float w = text.Length * size * 0.56f + size * (kind == 2 ? 2.4f : 1.4f), h = size * 1.62f;
            if (max > 0f) w = MathF.Min(w, max);
            int fill = kind == 1 ? 0xF4C04C : kind == 2 ? 0x2E8B4E : kind == 3 ? 0x6E6258 : 0xFFF7E2;
            int ink = kind == 2 || kind == 3 ? 0xFFFFFF : 0x3A2410;
            D.Box(x - w / 2f + 2f, y - h / 2f + 5f, w, h, h * 0.28f, C(Black, 0.3f));
            D.Box(x - w / 2f, y - h / 2f, w, h, h * 0.28f, C(fill));
            if (kind == 1) D.BoxLine(x - w / 2f + 1.5f, y - h / 2f + 1.5f, w - 3f, h - 3f, h * 0.26f, 3f, C(0xFFF3C0));
            float tx = x;
            if (kind == 2)
            {
                float s = size / 26f;
                D.Zig(4.5f * s, C(White), x - w / 2f + 15f * s, y, x - w / 2f + 22f * s, y + 8f * s, x - w / 2f + 36f * s, y - 9f * s);
                tx += 13f * s;
            }
            D.Text(text, tx, y, size, C(ink), 0, false, w - size * (kind == 2 ? 1.9f : 0.6f));
            return w;
        }

        /// <summary>Tavandan inen ışık huzmesi.</summary>
        protected void Beam(float x, float y0, float y1, float w0, float w1, uint c) =>
            D.Poly(c, x - w0, y0, x + w0, y0, x + w1, y1, x - w1, y1);

        /// <summary>Yeşil "alındı" rozeti.</summary>
        protected void Badge(float x, float y, float r)
        {
            D.Disc(x + 2f, y + 4f, r, C(Black, 0.3f));
            D.Disc(x, y, r, C(White));
            D.Disc(x, y, r * 0.86f, C(0x2E9B55));
            Check(x, y, r / 24f, r * 0.2f);
        }

        /// <summary>Asma kilit (ortası x,y).</summary>
        protected void Lock(float x, float y, float s, int body = 0xD8B45A)
        {
            D.Arc(x, y - 6f * s, 11f * s, 6f * s, -MathF.PI, 0f, C(0xC9CED6));
            D.Rect(x - 14f * s, y - 7f * s, 6f * s, 8f * s, C(0xC9CED6));
            D.Rect(x + 8f * s, y - 7f * s, 6f * s, 8f * s, C(0xC9CED6));
            D.Box(x - 19f * s, y - 2f * s, 38f * s, 29f * s, 6f * s, C(body));
            D.Disc(x, y + 9f * s, 4.5f * s, C(0x3A2410));
            D.Rect(x - 2f * s, y + 9f * s, 4f * s, 9f * s, C(0x3A2410));
        }

        /// <summary>Karton kutu: (x,y) alt ortası; w x h. text ön yüzüne yazılır.</summary>
        protected void Carton(float x, float y, float w, float h, string text = null, int tone = 0xC99562, float shade = 1f)
        {
            D.Box(x - w / 2f + 3f, y - h + 5f, w, h, 6f, C(Black, 0.22f));
            D.Box(x - w / 2f, y - h, w, h, 6f, C(Mul(tone, shade)));
            D.Rect(x - w / 2f, y - h, w, h * 0.16f, C(Mul(tone, 1.1f * shade)));
            D.Rect(x - w * 0.09f, y - h, w * 0.18f, h, C(Mul(0xE7C895, shade), 0.75f));
            D.Rect(x - w / 2f, y - h * 0.08f, w, h * 0.08f, C(Black, 0.1f));
            if (!string.IsNullOrEmpty(text)) D.Text(text, x, y - h * 0.42f, (int)MathF.Max(10f, MathF.Min(h * 0.24f, w * 0.15f)), C(0x5A3A1E, 0.85f), 0, false, w - 10f);
        }

        /// <summary>Rengi koyultur (k küçükse) ya da açar.</summary>
        protected static int Mul(int rgb, float k)
        {
            int r = (int)MathF.Min(255f, (rgb >> 16 & 255) * k), g = (int)MathF.Min(255f, (rgb >> 8 & 255) * k), b = (int)MathF.Min(255f, (rgb & 255) * k);
            return r << 16 | g << 8 | b;
        }

        protected static int Mix(int a, int b, float t)
        {
            int M(int s) => (int)((a >> s & 255) + ((b >> s & 255) - (a >> s & 255)) * t + 0.5f);
            return M(16) << 16 | M(8) << 8 | M(0);
        }

        protected static bool Hit(MiniVec p, float x, float y, float w, float h) => p.X >= x && p.X <= x + w && p.Y >= y && p.Y <= y + h;
    }
}
