using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Reklam ajansının stüdyosu: seçilen reklamın dükkânının adıyla basılmış hâli (el ilanı, gazete, radyo, fenomen
    /// gönderisi ya da mahalledeki kalıcı reklamlar). Masadaki makette o reklamın getireceği müşteriler dükkâna yürür.
    /// </summary>
    public sealed class MiniAgency : MiniVenue
    {
        /// <summary>Son sekme: kalıcı reklam (öncekiler Campaigns.All sırasında).</summary>
        public const int Permanent = 4;

        private readonly string _name;
        private readonly MiniWatch _watch, _second;
        private readonly MiniPerson _star = new MiniPerson(728, true, 1);
        private readonly List<MiniPerson> _crowd = new List<MiniPerson>();
        private string _live; // bu dükkânın yayındaki kampanyası (yoksa null)
        private int _level;
        private float _y0, _y1, _u, _my, _desk, _swap, _party = 99f, _fit = 99f;

        /// <summary>Açık sekme (0-3 kampanya, 4 kalıcı reklam).</summary>
        public int Mode { get; private set; }

        public MiniAgency(Customer seller, string shopName, int level, string onAir, IEnumerable<WatchModel> watches, int seed) : base(seller, 24, seed)
        {
            _name = Crafting.UpperTr(shopName);
            _level = level;
            _live = onAir;
            foreach (var m in watches)
            {
                if (m == null) continue;
                if (_watch == null) _watch = new MiniWatch(m);
                else if (_second == null) _second = new MiniWatch(m);
            }
            _watch = _watch ?? new MiniWatch(Catalog.Get("t1_kasi_dalgic"));
            _second = _second ?? new MiniWatch(Catalog.Get("t1_kasi_retro"));
            for (int i = 0; i < 11; i++) _crowd.Add(new MiniPerson(310 + i * 97, i % 2 == 0, i % 4));
        }

        public void Show(int mode)
        {
            if (mode == Mode) return;
            Mode = mode;
            _swap = 0f;
            Play(MiniSfx.Whoosh, 1.1f, 0.4f);
        }

        /// <summary>Kampanya yayında: konfeti, maketteki müşteriler yola çıkar.</summary>
        public void Launch(string id)
        {
            _live = id;
            Party();
        }

        /// <summary>Kalıcı reklamın yeni parçası asılır.</summary>
        public void Hang()
        {
            _level++;
            _fit = 0f;
            Party();
        }

        private void Party()
        {
            _party = 0f;
            Play(MiniSfx.Fanfare, 1f, 0.7f);
            for (int i = 0; i < 3; i++) Burst((i - 1) * 300f, _my + (i == 1 ? -60f : 40f), 26, 620f, 12f, 0xF4C04C, 0xE2524A, 0x5AC8E8, 0xFFFFFF, 0xC77DF0);
        }

        private bool Live => Mode < Permanent && _live != null && Campaigns.All[Mode].Id == _live;

        protected override void Layout()
        {
            float desk = Clamp(Height * 0.33f, 300f, 420f);
            _desk = Height / 2f - desk;
            _y0 = -Height / 2f + Top + 8f;
            _y1 = _desk - 14f;
            _my = (_y0 + _y1) / 2f;
            _u = Clamp((_y1 - _y0) / 640f, 0.5f, 1.12f);
        }

        protected override void Tick(float dt)
        {
            base.Tick(dt);
            _swap += dt;
            _party += dt;
            _fit += dt;
        }

        // ------------------------------------------------------------------

        protected override void Draw()
        {
            float top = -Height / 2f;
            D.Rect(-512f, top, 1024f, Height, C(0x4A2F55), C(0x7A4A5E));
            for (int i = 0; i < 9; i++) D.Rect(-512f + i * 128f, top, 2.5f, Height, C(Black, 0.09f));
            if (Mode == Permanent) Neighbourhood();
            else
            {
                Studio();
                float t = Ease(_swap * 4f);
                D.Save();
                D.Translate(0f, _my + (1f - Clamp01(_swap * 4f)) * 40f);
                D.Scale(_u * (0.86f + 0.14f * t), _u * (0.86f + 0.14f * t));
                switch (Mode)
                {
                    case 0: Flyers(); break;
                    case 1: Paper(); break;
                    case 2: Radio(); break;
                    default: Post(); break;
                }
                D.Restore();
                if (Live) Stamp("YAYINDA", 330f * MathF.Min(1f, _u), _y0 + 74f, 0x2E9B55);
            }
            Desk();
        }

        private void Studio()
        {
            // Duvardaki taslaklar ve sahne ışıkları
            int[] notes = { 0xF4C04C, 0x5AC8E8, 0xF08A6A, 0xC7E08A };
            for (int i = 0; i < 6; i++)
            {
                float x = i < 3 ? -462f + (i % 2) * 34f : 440f - (i % 2) * 34f, y = Lerp(_y0 + 60f, _y1 - 90f, i % 3 / 2f);
                D.Save();
                D.Translate(x, y);
                D.Rotate((i * 5 % 7 - 3) * 0.045f);
                D.Box(-44f, -44f, 92f, 92f, 4f, C(Black, 0.2f));
                D.Box(-47f, -48f, 92f, 92f, 4f, C(notes[i % 4], 0.9f));
                for (int l = 0; l < 3; l++) D.Rect(-34f, -22f + l * 20f, 66f - l * 14f, 5f, C(0x3A2410, 0.35f));
                D.Disc(0f, -42f, 7f, C(0xC8372D));
                D.Restore();
            }
            foreach (float s in new[] { -1f, 1f }) Beam(s * 330f, -Height / 2f + 20f, _y1, 20f, 330f, C(0xFFF0C8, 0.06f));
            D.Glow(0f, _my, 60f, 470f, C(0xFFE9A8, 0.42f));
        }

        private void Stamp(string text, float x, float y, int c)
        {
            float t = Ease(MathF.Min(_party, _swap) * 4f);
            D.Save();
            D.Translate(x, y);
            D.Rotate(0.14f);
            D.Scale(t, t);
            float w = text.Length * 25f + 56f;
            D.Box(-w / 2f + 3f, -28f, w, 66f, 16f, C(Black, 0.3f));
            D.Box(-w / 2f, -34f, w, 66f, 16f, C(c));
            D.BoxLine(-w / 2f + 5f, -29f, w - 10f, 56f, 12f, 3f, C(White, 0.7f));
            D.Text(text, 0f, -1f, 35, C(White), 0, true, w - 30f);
            D.Restore();
        }

        /// <summary>Dükkânın adı: kutuya sığacak boyda.</summary>
        private void Name(float x, float y, float max, int size, int c, bool shadow = false) =>
            D.Text(_name, x, y, (int)MathF.Min(size, max / MathF.Max(1f, _name.Length * 0.62f)), C(c), 0, shadow, max);

        // ------------------------------------------------------------------
        //  El ilanı

        private void Flyers()
        {
            // Havada savrulan ilanlar
            for (int i = 0; i < 6; i++)
            {
                float p = (Clock * 0.16f + i * 0.37f) % 1f, x = (i % 2 == 0 ? -1f : 1f) * (270f + i * 26f) + MathF.Sin(Clock * 1.6f + i * 2f) * 34f;
                D.Save();
                D.Translate(x, -330f + p * 640f);
                D.Rotate(MathF.Sin(Clock * 1.9f + i) * 0.5f);
                D.Scale(0.21f, 0.21f * (0.55f + 0.45f * MathF.Abs(MathF.Cos(Clock * 1.7f + i))));
                D.Alpha *= MathF.Min(1f, MathF.Min(p, 1f - p) * 6f);
                Flyer(false);
                D.Restore();
            }
            foreach (float r in new[] { -0.2f, 0.2f, -0.02f })
            {
                D.Save();
                D.Translate(r * 480f, MathF.Abs(r) * 60f);
                D.Rotate(r);
                Flyer(true);
                D.Restore();
            }
        }

        private void Flyer(bool full)
        {
            const float w = 390f, h = 560f;
            D.Box(-w / 2f + 6f, -h / 2f + 9f, w, h, 8f, C(Black, 0.24f));
            D.Box(-w / 2f, -h / 2f, w, h, 8f, C(0xFFF7E2));
            D.Rect(-w / 2f, -h / 2f, w, 138f, C(0xC8372D));
            D.Rect(-w / 2f, h / 2f - 104f, w, 104f, C(0x2B2320));
            D.Glow(0f, 20f, 20f, 150f, C(0xF4C04C, 0.5f));
            if (!full) return;
            D.Text("SAATİNİ", 0f, -h / 2f + 44f, 44, C(0xFFF0B4), 0, true, w - 40f);
            D.Text("BURADA BUL!", 0f, -h / 2f + 96f, 46, C(White), 0, true, w - 40f);
            for (int i = 0; i < 12; i++)
            {
                float a = i * Tau / 12f + 0.1f;
                D.Poly(C(0xF4C04C, 0.35f), MathF.Cos(a - 0.09f) * 70f, 18f + MathF.Sin(a - 0.09f) * 70f, MathF.Cos(a) * 168f, 18f + MathF.Sin(a) * 158f, MathF.Cos(a + 0.09f) * 70f, 18f + MathF.Sin(a + 0.09f) * 70f);
            }
            _watch.Full(D, 0f, 16f, 172f, -0.12f);
            Name(0f, h / 2f - 70f, w - 40f, 46, 0xF4C04C);
            D.Text("ALIM · SATIM · BAKIM", 0f, h / 2f - 28f, 23, C(0xE8D8C0), 0, false, w - 40f);
        }

        // ------------------------------------------------------------------
        //  Gazete

        private void Paper()
        {
            const float w = 800f, h = 610f;
            D.Save();
            D.Rotate(-0.025f);
            D.Box(-w / 2f + 14f, -h / 2f + 18f, w, h, 6f, C(Black, 0.28f));
            D.Box(-w / 2f + 8f, -h / 2f + 8f, w, h, 6f, C(0xD8CDB4));
            D.Box(-w / 2f, -h / 2f, w, h, 6f, C(0xF3EAD3));
            D.Img("Calendar/gazete", 0f, -h / 2f + 62f, 600f, 108f, 0f, 1f);
            D.Rect(-w / 2f + 24f, -h / 2f + 124f, w - 48f, 3f, C(0x2B2320));
            // Haberler: başlık ve satırlar
            for (int c = 0; c < 2; c++)
            {
                float x = -w / 2f + 26f + c * 176f, y = -h / 2f + 146f;
                D.Rect(x, y, 158f, 15f, C(0x2B2320));
                D.Rect(x, y + 23f, c == 0 ? 120f : 140f, 15f, C(0x2B2320));
                if (c == 1)
                {
                    D.Rect(x, y + 52f, 158f, 92f, C(0xBDB297));
                    D.Poly(C(0x8E856E), x, y + 144f, x + 54f, y + 84f, x + 92f, y + 120f, x + 116f, y + 100f, x + 158f, y + 144f);
                    D.Disc(x + 122f, y + 76f, 12f, C(0xE4DAC0));
                }
                for (int i = c == 0 ? 0 : 7; i < 27; i++)
                    if (i != 14) D.Rect(x, y + 54f + i * 14.6f, i % 6 == 5 ? 96f : 158f, 5f, C(0x6E6552, 0.6f));
            }
            // Yarım sayfa ilan
            float ax = 6f, aw = 370f, ay = -h / 2f + 144f, ah = h - 170f;
            D.Rect(ax, ay, aw, ah, C(0x2B2320));
            D.Rect(ax + 7f, ay + 7f, aw - 14f, ah - 14f, C(0xFFFBEF));
            D.BoxLine(ax + 14f, ay + 14f, aw - 28f, ah - 28f, 3f, 2.5f, C(0xA8792A));
            Name(ax + aw / 2f, ay + 56f, aw - 60f, 50, 0x2B2320);
            D.Rect(ax + 60f, ay + 88f, aw - 120f, 3f, C(0xA8792A));
            D.Text("ZAMANIN DEĞERİNİ BİLENLERE", ax + aw / 2f, ay + 112f, 20, C(0x6E4F1E), 0, false, aw - 50f);
            D.Glow(ax + aw / 2f, ay + ah * 0.58f, 20f, 160f, C(0xF4C04C, 0.35f));
            _watch.Full(D, ax + aw * 0.36f, ay + ah * 0.57f, 136f, -0.16f);
            _second.Full(D, ax + aw * 0.68f, ay + ah * 0.6f, 116f, 0.18f);
            D.Rect(ax + 14f, ay + ah - 58f, aw - 28f, 44f, C(0xC8372D));
            D.Text("KIYMETİNE ALIR, GÜVENLE SATAR", ax + aw / 2f, ay + ah - 36f, 20, C(White), 0, false, aw - 44f);
            D.Restore();
        }

        // ------------------------------------------------------------------
        //  Radyo

        private void Radio()
        {
            const float w = 700f, h = 360f;
            float beat = 0.5f + 0.5f * MathF.Sin(Clock * 7f);
            for (int i = 0; i < 4; i++)
            {
                float p = (Clock * 0.55f + i * 0.25f) % 1f;
                foreach (float s in new[] { -1f, 1f }) D.Arc(s * 330f, 40f, 60f + p * 170f, 9f, s > 0 ? -0.75f : MathF.PI - 0.75f, s > 0 ? 0.75f : MathF.PI + 0.75f, C(0xF4C04C, (1f - p) * 0.85f), true);
            }
            D.Save();
            D.Translate(0f, 60f);
            D.Box(-w / 2f + 8f, -h / 2f + 14f, w, h, 54f, C(Black, 0.3f));
            // Kulp ve anten
            D.Arc(0f, -h / 2f + 16f, 190f, 20f, -MathF.PI * 0.9f, -MathF.PI * 0.1f, C(0x5A3420), true);
            D.Zig(8f, C(0xC9CED6), w / 2f - 90f, -h / 2f + 6f, w / 2f + 20f, -h / 2f - 200f);
            D.Disc(w / 2f + 20f, -h / 2f - 200f, 11f, C(0xE2524A));
            D.Box(-w / 2f, -h / 2f, w, h, 54f, C(0x8A4E2C));
            D.Box(-w / 2f + 16f, -h / 2f + 16f, w - 32f, h - 32f, 42f, C(0xB56A3C));
            D.Box(-w / 2f + 16f, -h / 2f + 16f, w - 32f, 40f, 30f, C(0xD08A58));
            // Hoparlör
            float sx = -176f, sr = 124f + beat * 4f;
            D.Disc(sx, 14f, 138f, C(0x3A2418));
            D.Disc(sx, 14f, sr, C(0xE3C79A));
            for (int i = -5; i <= 5; i++)
            {
                float dx = i * 22f, dh = MathF.Sqrt(MathF.Max(0f, sr * sr - dx * dx));
                D.Rect(sx + dx - 4f, 14f - dh, 8f, dh * 2f, C(0xB08A55));
            }
            D.Disc(sx, 14f, 40f, C(0x8A4E2C));
            _watch.Full(D, sx, 14f, 58f, 0f);
            // Kadran ve ibre
            D.Box(-6f, -112f, 316f, 116f, 16f, C(0x2B1C12));
            D.Box(4f, -102f, 296f, 96f, 12f, C(0xFFEFC0));
            D.Glow(152f, -54f, 10f, 150f, C(0xFFD070, 0.6f));
            for (int i = 0; i <= 14; i++) D.Rect(24f + i * 18.2f, -92f, 3f, i % 2 == 0 ? 24f : 14f, C(0x6E4F1E));
            for (int i = 0; i < 4; i++) D.Text((88 + i * 6).ToString(), 32f + i * 78f, -52f, 23, C(0x6E4F1E), 0, false);
            D.Rect(150f + MathF.Sin(Clock * 0.8f) * 5f, -98f, 6f, 88f, C(0xE2382A));
            D.Text("ÇARŞI FM", 152f, -24f, 23, C(0xC8372D), 0, false, 200f);
            // Düğmeler
            for (int i = 0; i < 2; i++)
            {
                float kx = 60f + i * 184f;
                D.Disc(kx + 2f, 82f, 50f, C(Black, 0.25f));
                D.Disc(kx, 76f, 48f, C(0x3A2418));
                D.Disc(kx, 76f, 38f, C(0xE3C79A));
                float a = -1.2f + MathF.Sin(Clock * 0.7f + i) * 0.3f;
                D.Zig(7f, C(0x3A2418), kx, 76f, kx + MathF.Cos(a) * 32f, 76f + MathF.Sin(a) * 32f);
            }
            for (int i = 0; i < 5; i++)
            {
                float v = 0.25f + 0.75f * MathF.Abs(MathF.Sin(Clock * (5f + i) + i * 1.3f));
                D.Rect(126f + i * 11f, 108f - v * 60f, 7f, v * 60f, C(0xF4C04C));
            }
            D.Restore();
            // Spikerin sözü
            string line = "\"" + _name + "'DE", tail = "SAATİN EN İYİSİ!\"";
            D.Save();
            D.Translate(-40f, -218f);
            D.Rotate(-0.03f);
            D.Box(-290f, -52f, 580f, 118f, 28f, C(Black, 0.22f));
            D.Box(-294f, -58f, 580f, 118f, 28f, C(0xFFFBEF));
            D.Poly(C(0xFFFBEF), -130f, 54f, -76f, 54f, -120f, 92f);
            D.Text(line, -4f, -22f, (int)MathF.Min(38f, 540f / (line.Length * 0.6f)), C(0xC8372D), 0, false, 540f);
            D.Text(tail, -4f, 26f, 34, C(0x3A2410), 0, false, 540f);
            D.Restore();
            for (int i = 0; i < 4; i++)
            {
                float p = (Clock * 0.3f + i * 0.25f) % 1f, x = (i % 2 == 0 ? -1f : 1f) * (370f + MathF.Sin(p * 9f + i) * 26f), y = 120f - p * 400f;
                Tune(x, y, 1f + i % 2 * 0.3f, C(i % 2 == 0 ? 0xFFF0B4 : 0xF08A6A, MathF.Min(1f, (1f - p) * 3f)));
            }
        }

        private void Tune(float x, float y, float s, uint c)
        {
            D.Disc(x, y, 13f * s, c);
            D.Rect(x + 8f * s, y - 52f * s, 5f * s, 52f * s, c);
            D.Poly(c, x + 8f * s, y - 52f * s, x + 34f * s, y - 34f * s, x + 32f * s, y - 20f * s, x + 8f * s, y - 34f * s);
        }

        // ------------------------------------------------------------------
        //  Fenomen

        private void Post()
        {
            const float w = 430f, h = 650f;
            D.Save();
            D.Rotate(0.03f);
            D.Box(-w / 2f + 10f, -h / 2f + 16f, w, h, 50f, C(Black, 0.32f));
            D.Box(-w / 2f, -h / 2f, w, h, 50f, C(0x17191E));
            D.BoxLine(-w / 2f + 2f, -h / 2f + 2f, w - 4f, h - 4f, 48f, 4f, C(0x5A6068));
            float x = -w / 2f + 16f, y = -h / 2f + 16f, iw = w - 32f;
            D.Box(x, y, iw, h - 32f, 36f, C(0xFDFBF7));
            D.Box(-50f, y + 9f, 100f, 20f, 10f, C(0x17191E));
            // Hesap satırı
            D.Disc(x + 46f, y + 74f, 33f, C(0xE0569A));
            D.Disc(x + 46f, y + 74f, 28f, C(0xF7E2C8));
            D.Img("Icons/star", x + 46f, y + 74f, 34f, 34f, 0f, 1f, 0.5f, 0.5f, 1f, 1f, C(0xE0569A));
            D.Text("parlayan.selin", x + 90f, y + 62f, 25, C(0x1E1A17), -1, false, 200f);
            D.Text("1,2 Mn takipçi", x + 90f, y + 90f, 20, C(0x8A8078), -1, false, 200f);
            D.Box(x + iw - 104f, y + 56f, 88f, 36f, 10f, C(0x3A7BFF));
            D.Text("Takip", x + iw - 60f, y + 74f, 20, C(White), 0, false);
            // Fotoğraf
            float py = y + 118f, ph = 356f;
            D.Rect(x, py, iw, ph, C(0xF7B7C9), C(0xF9D9A8));
            for (int i = 0; i < 7; i++) D.Disc(x + 34f + (i * 151f) % (iw - 60f), py + 34f + (i * 67f) % 180f, 9f + i % 3 * 7f, C(White, 0.35f));
            _star.Bust(D, -36f, py + ph, 340f, "bigsmile");
            D.Save();
            D.Translate(118f, py + ph - 116f);
            D.Rotate(0.16f);
            D.Glow(0f, 0f, 20f, 128f, C(White, 0.85f));
            _watch.Full(D, 0f, 0f, 138f, 0f);
            D.Restore();
            D.Star(170f, py + ph - 192f, 18f + 5f * MathF.Sin(Clock * 5f), C(White));
            D.Star(70f, py + ph - 60f, 12f + 4f * MathF.Sin(Clock * 6f + 1f), C(White));
            // Alt satırlar
            int likes = 48_200 + (int)(Clock * 137f) % 60_000;
            Heart(x + 38f, py + ph + 36f, 1.15f + 0.12f * MathF.Sin(Clock * 6f), C(0xE2384A));
            D.Text(Thousands(likes) + " beğeni", x + 72f, py + ph + 36f, 25, C(0x1E1A17), -1, false);
            D.Text("Saatimi buradan aldım:", x + 22f, py + ph + 74f, 23, C(0x4A4038), -1, false, iw - 40f);
            string tag = "@" + _name.ToLowerInvariant().Replace("i̇", "i").Replace(" ", "");
            D.Text(tag, x + 22f, py + ph + 106f, 26, C(0x3A62C8), -1, false, iw - 40f);
            D.Restore();
            // Uçuşan kalpler
            for (int i = 0; i < 9; i++)
            {
                float p = (Clock * 0.32f + i * 0.113f * 1.7f) % 1f, side = i % 2 == 0 ? 1f : -1f;
                float hx = side * (268f + i * 9f + MathF.Sin(p * 8f + i) * 26f), hy = 250f - p * 560f;
                Heart(hx, hy, 0.9f + i % 3 * 0.4f, C(i % 3 == 0 ? 0xFF8AB0 : i % 3 == 1 ? 0xE2384A : 0xF9C0D0, MathF.Min(1f, (1f - p) * 2.4f) * MathF.Min(1f, p * 8f)));
            }
            Bubbled(-338f, -170f, "+" + (3 + (int)(Clock * 0.7f) % 40) + " MESAJ", 0x3A7BFF);
            Bubbled(338f, 20f, "ADRES?", 0xE0569A);
        }

        private void Bubbled(float x, float y, string text, int c)
        {
            float w = text.Length * 17f + 48f, bob = MathF.Sin(Clock * 2f + x) * 6f;
            D.Box(x - w / 2f + 2f, y - 24f + bob, w, 58f, 24f, C(Black, 0.22f));
            D.Box(x - w / 2f, y - 30f + bob, w, 58f, 24f, C(c));
            D.Text(text, x, y - 1f + bob, 25, C(White), 0, false, w - 24f);
        }

        private static string Thousands(int n) => n / 1000 + "." + (n % 1000).ToString("000");

        private void Heart(float x, float y, float s, uint c)
        {
            D.Disc(x - 7.4f * s, y - 5f * s, 8.6f * s, c);
            D.Disc(x + 7.4f * s, y - 5f * s, 8.6f * s, c);
            D.Poly(c, x - 14.6f * s, y - 0.4f * s, x, y - 6f * s, x + 14.6f * s, y - 0.4f * s, x, y + 16f * s);
        }

        // ------------------------------------------------------------------
        //  Kalıcı reklam: mahalle

        /// <summary>Seviyelerin sırası: afiş, sosyal medya, yol tabelası, otobüs, ışıklı pano.</summary>
        public static readonly string[] Steps = { "duvar afişi", "sosyal medya hesabı", "yol tabelası", "otobüs reklamı", "ışıklı dev pano" };

        private void Neighbourhood()
        {
            float y = -Height / 2f, u = _u, road = _y1 - 96f * u, walk = road - 30f * u;
            D.Rect(-512f, y, 1024f, _y1 - y, C(0x6FA8DC), C(0xF9D9B0));
            for (int i = 0; i < 4; i++)
            {
                float cx = -560f + (i * 330f + Clock * 9f) % 1120f, cy = _y0 + 34f + i % 2 * 60f;
                D.Disc(cx, cy, 34f * u, C(White, 0.75f));
                D.Disc(cx + 36f * u, cy + 6f, 26f * u, C(White, 0.75f));
                D.Disc(cx - 36f * u, cy + 8f, 24f * u, C(White, 0.75f));
                D.Box(cx - 60f * u, cy + 8f, 122f * u, 26f * u, 13f, C(White, 0.75f));
            }
            // Binalar
            int[] walls = { 0xD98C6A, 0xE8C27A, 0xB9797F, 0x8FA6B8 };
            float[] xs = { -512f, -262f, 14f, 270f, 512f };
            float[] hs = { 430f, 350f, 470f, 380f };
            for (int i = 0; i < 4; i++)
            {
                float w = xs[i + 1] - xs[i], h = MathF.Min(hs[i] * u, walk - _y0 - 20f), t = walk - h;
                D.Rect(xs[i], t, w, h, C(walls[i]), C(Mul(walls[i], 0.86f)));
                D.Rect(xs[i] - 5f, t - 10f, w + 10f, 14f, C(Mul(walls[i], 0.62f)));
                for (int r = 0; r < 3; r++)
                    for (int c = 0; c < 2; c++)
                    {
                        float wy = t + 30f * u + r * 92f * u, wx = xs[i] + w * (0.28f + c * 0.44f) - 24f * u;
                        if (wy + 60f * u > walk - 120f * u) continue;
                        D.Box(wx - 4f, wy - 4f, 48f * u + 8f, 58f * u + 8f, 4f, C(Mul(walls[i], 0.7f)));
                        D.Rect(wx, wy, 48f * u, 58f * u, C(0xBFE0F0), C(0x86B4CC));
                        D.Rect(wx + 22f * u, wy, 4f * u, 58f * u, C(Mul(walls[i], 0.7f)));
                    }
            }
            D.Rect(-512f, walk, 1024f, 30f * u, C(0xC9C0B0));
            D.Rect(-512f, walk, 1024f, 5f, C(0xE8E0D0));
            D.Rect(-512f, road, 1024f, _y1 - road + 30f, C(0x4A4E58));
            for (int i = 0; i < 9; i++) D.Rect(-500f + i * 122f, road + 44f * u, 62f, 7f * u, C(0xF2E6C8, 0.85f));

            // Kendi dükkânın
            float sx = -114f * u - 60f;
            Storefront(sx, walk, 1.05f * u);

            Board(5, 142f, walk, u);
            Poster(1, -414f, walk, u);
            RoadSign(3, 420f, walk + 16f * u, u);
            Social(2, u);
            Bus(4, road + 80f * u, u);
            if (_fit < 1.2f)
            {
                var q = StepPoint(_level, walk, road, u);
                D.Ring(q.X, q.Y, 60f + _fit * 220f, 60f + _fit * 220f, 12f * (1f - _fit / 1.2f), C(0xFFF0B4, 1f - _fit / 1.2f));
            }
        }

        private MiniVec StepPoint(int step, float walk, float road, float u)
        {
            switch (step)
            {
                case 1: return new MiniVec(-414f, walk - 160f * u);
                case 2: return new MiniVec(-130f * u - 40f, walk - 360f * u);
                case 3: return new MiniVec(420f, walk - 190f * u);
                case 4: return new MiniVec(0f, road);
                default: return new MiniVec(142f, walk - 330f * u);
            }
        }

        /// <summary>Alınan parça canlı, sıradaki soluk ve kesik çizgili, sonrakiler görünmez.</summary>
        private float Visible(int step) => step <= _level ? 1f : step == _level + 1 ? 0.34f + 0.1f * MathF.Sin(Clock * 3.4f) : 0f;

        private bool Begin(int step, float x, float y, float u)
        {
            float a = Visible(step);
            if (a <= 0f) return false;
            D.Save();
            D.Alpha = a;
            D.Translate(x, y);
            float pop = step == _level && _fit < 1f ? Ease(_fit * 3f) : 1f;
            D.Scale(u * pop, u * pop);
            return true;
        }

        private void End(int step, float x, float y)
        {
            D.Restore();
            if (step == _level + 1) Tag(x, y, "SIRADAKİ", 1, 21);
        }

        private void Storefront(float x, float y, float u)
        {
            D.Save();
            D.Translate(x, y);
            D.Scale(u, u);
            D.Rect(-112f, -176f, 224f, 176f, C(0x4A2E1C));
            D.Rect(-98f, -118f, 124f, 104f, C(0xFFE3A0), C(0xE8A850));
            _watch.Full(D, -66f, -66f, 40f, 0f);
            _second.Full(D, -10f, -66f, 40f, 0f);
            D.Rect(40f, -124f, 58f, 124f, C(0x7A4A2C));
            D.Rect(48f, -112f, 42f, 58f, C(0xFFE3A0));
            D.Disc(90f, -46f, 4f, C(0xF4C04C));
            D.Box(-118f, -182f, 236f, 46f, 6f, C(0x1E1A17));
            Name(0f, -159f, 214f, 28, 0xF4C04C);
            for (int i = 0; i < 8; i++) D.Poly(C(i % 2 == 0 ? 0xC8372D : 0xFFF7E2), -118f + i * 29.5f, -136f, -118f + (i + 1) * 29.5f, -136f, -118f + (i + 1) * 29.5f, -116f, -118f + i * 29.5f, -116f);
            D.Restore();
        }

        private void Poster(int step, float x, float y, float u)
        {
            if (!Begin(step, x, y - 166f * u, u)) return;
            D.Box(-66f, -88f, 138f, 186f, 4f, C(Black, 0.28f));
            D.Box(-70f, -94f, 138f, 186f, 4f, C(0xFFF7E2));
            D.Rect(-62f, -86f, 122f, 118f, C(0xC8372D));
            _watch.Full(D, 0f, -28f, 66f, -0.14f);
            Name(-1f, 52f, 118f, 25, 0x2B2320);
            D.Text("KÖŞEDE!", -1f, 76f, 19, C(0xC8372D), 0, false);
            foreach (float s in new[] { -1f, 1f }) D.Disc(s * 60f, -84f, 5f, C(0x8A8078));
            End(step, x, y - 60f * u);
        }

        private void Social(int step, float u)
        {
            float x = -130f * u - 40f, y = (_y1 - 126f * u) - 356f * u;
            y = MathF.Max(y, _y0 + 60f);
            if (!Begin(step, x, y, u)) return;
            float bob = MathF.Sin(Clock * 1.8f) * 5f;
            D.Translate(0f, bob);
            D.Box(-128f, -46f, 262f, 104f, 26f, C(Black, 0.22f));
            D.Box(-132f, -52f, 262f, 104f, 26f, C(White));
            D.Poly(C(White), -20f, 48f, 24f, 48f, 6f, 80f);
            D.Img("Phone/app_social", -84f, 0f, 78f, 78f, 0f, 1f);
            D.Text(Thousands(1_240 + _level * 1_900 + (int)(Clock * 3f)), -32f, -16f, 34, C(0x1E1A17), -1, false);
            D.Text("takipçi", -32f, 18f, 23, C(0x8A8078), -1, false);
            Heart(104f, -46f, 1.3f + 0.15f * MathF.Sin(Clock * 6f), C(0xE2384A));
            End(step, x, y + 66f * u);
        }

        private void RoadSign(int step, float x, float y, float u)
        {
            if (!Begin(step, x, y, u)) return;
            D.Rect(-7f, -250f, 14f, 250f, C(0x8E99A8));
            D.Rect(-7f, -250f, 5f, 250f, C(0xC9D1DB));
            D.Poly(C(0x1E4A8A), -88f, -262f, 56f, -262f, 56f, -168f, -88f, -168f, -124f, -215f);
            D.Poly(C(0x2F6AB8), -82f, -255f, 49f, -255f, 49f, -175f, -84f, -175f, -114f, -215f);
            Name(-20f, -232f, 122f, 25, 0xFFFFFF);
            D.Text("120 m", -20f, -198f, 27, C(0xFFF0B4), 0, false);
            End(step, x - 20f, y - 130f * u);
        }

        private void Bus(int step, float y, float u)
        {
            float a = Visible(step);
            if (a <= 0f) return;
            bool own = step <= _level;
            float x = own ? 760f - (Clock * 120f + 380f) % 1520f : 60f;
            if (!Begin(step, x, y, u)) return;
            D.Box(-236f, -8f, 480f, 20f, 10f, C(Black, 0.3f));
            D.Box(-240f, -176f, 480f, 164f, 24f, C(0xE2524A));
            D.Box(-240f, -176f, 480f, 26f, 16f, C(0xF7EFE0));
            for (int i = 0; i < 6; i++) D.Box(-196f + i * 70f, -142f, 60f, 48f, 7f, C(0xBFE0F0));
            D.Box(-232f, -142f, 26f, 66f, 7f, C(0xBFE0F0));
            D.Box(-184f, -84f, 330f, 60f, 8f, C(0x2B2320));
            _watch.Full(D, -152f, -54f, 32f, 0.3f);
            Name(-14f, -54f, 210f, 30, 0xF4C04C);
            _second.Full(D, 124f, -54f, 32f, -0.3f);
            D.Disc(-236f, -34f, 8f, C(0xFFF0B4));
            foreach (float wx in new[] { -150f, 160f })
            {
                D.Disc(wx, -8f, 30f, C(0x23262A));
                D.Disc(wx, -8f, 14f, C(0xC9CED6));
            }
            End(step, x, y - 196f * u);
        }

        private void Board(int step, float x, float y, float u)
        {
            float a = Visible(step);
            if (a <= 0f) return;
            float by = MathF.Max(y - 336f * u, _y0 + 100f * u);
            if (!Begin(step, x, by, u)) return;
            float leg = (y - by) / u;
            D.Rect(-96f, 60f, 14f, leg - 60f, C(0x5A6470));
            D.Rect(82f, 60f, 14f, leg - 60f, C(0x5A6470));
            D.Glow(0f, 0f, 60f, 240f, C(0xFFE08A, 0.5f));
            D.Box(-166f, -92f, 332f, 184f, 14f, C(0x1E1A17));
            D.Rect(-150f, -76f, 300f, 152f, C(0x3A1E4E), C(0x7A2E5A));
            _watch.Full(D, -88f, 0f, 78f, -0.12f);
            Name(52f, -22f, 180f, 38, 0xFFF0B4, true);
            D.Text("HER SAATE BİR SAAT", 52f, 20f, 17, C(White), 0, false, 180f);
            for (int i = 0; i < 26; i++)
            {
                float t = i / 26f * 2f * (316f + 168f), bx, bw = 316f, bh = 168f;
                float byy;
                if (t < bw) { bx = -158f + t; byy = -84f; }
                else if (t < bw + bh) { bx = 158f; byy = -84f + t - bw; }
                else if (t < 2f * bw + bh) { bx = 158f - (t - bw - bh); byy = 84f; }
                else { bx = -158f; byy = 84f - (t - 2f * bw - bh); }
                D.Disc(bx, byy, 5.5f, C((i + (int)(Clock * 5f)) % 3 == 0 ? 0xFFFFFF : 0xF4C04C));
            }
            End(step, x, by + 108f * u);
        }

        // ------------------------------------------------------------------
        //  Masa: Deniz ve maket

        private void Desk()
        {
            float y = _desk, b = Height / 2f, table = y + 34f;
            D.Rect(-512f, y - 14f, 1024f, b - y + 14f, C(0x3A2540), C(0x2A1A30));
            float sw = Clamp((b - y) * 0.86f, 250f, 330f);
            SellerBust(-358f, b - (b - table) * 0.2f, sw);
            D.Rect(-512f, b - (b - table) * 0.22f, 1024f, b, C(0xD9A066), C(0xA8703E));
            D.Rect(-512f, b - (b - table) * 0.22f, 1024f, 7f, C(0xF2C58C));
            SideBubble(-358f + sw * 0.42f, y + (b - y) * 0.24f, 27, 470f);
            Model(b - 26f, MathF.Min(1.12f, (b - y) / 340f));
        }

        /// <summary>Masadaki maket: reklamın getirdiği müşteriler minik dükkâna yürür.</summary>
        private void Model(float y, float s)
        {
            const float x0 = -206f, x1 = 494f;
            bool permanent = Mode == Permanent;
            int now = permanent ? Upgrades.ExtraCustomers(_level) : Live ? Campaigns.All[Mode].Customers : 0;
            int next = permanent ? Upgrades.ExtraCustomers(Math.Min(_level + 1, Steps.Length)) : Campaigns.All[Mode].Customers;
            D.Box(x0 + 4f, y - 26f, x1 - x0, 40f, 14f, C(Black, 0.3f));
            D.Box(x0, y - 32f, x1 - x0, 40f, 14f, C(0xE8D8BC));
            D.Box(x0, y - 32f, x1 - x0, 16f, 8f, C(0xC4B596));
            for (int i = 0; i < 9; i++) D.Rect(x0 + 24f + i * 62f, y - 26f, 32f, 4f, C(White, 0.75f));
            Storefront(x1 - 88f, y - 22f, 0.66f * s);
            float door = x1 - 158f * s, left = x0 + 34f, w = MathF.Min(66f, (door - left) / MathF.Max(4f, next) * 1.25f) * s;
            for (int i = 0; i < next && i < _crowd.Count; i++)
            {
                bool on = i < now;
                float gap = (door - left) / MathF.Max(5f, next), x;
                float t = on ? Clock * 0.5f : 0f;
                // Yayındaysa kapıya doğru sürekli yürürler
                x = left + ((i + 0.5f) * gap + t * 46f) % (door - left);
                float edge = on ? Clamp01(MathF.Min(x - left, door - x) / 26f) : 1f;
                float hop = on ? MathF.Abs(MathF.Sin(Clock * 6f + i)) * 7f : 0f;
                D.Box(x - w * 0.46f, y - 20f, w * 0.92f, 8f, 4f, C(Black, 0.22f * edge));
                _crowd[i].Bust(D, x, y - 16f - hop, w, on ? "bigsmile" : "happy", false, on ? edge : 0.42f);
            }
            string text = permanent ? now > 0 ? "HER GÜN +" + now + " MÜŞTERİ" : "HER GÜN +1 MÜŞTERİ" : "BUGÜN +" + next + " MÜŞTERİ";
            Tag((left + door) / 2f, y - 32f - w * 1.2f - 30f, text, now > 0 ? 2 : 1, 25);
        }
    }
}
