using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Kulenin çarklarını ve çanını dökme: basılı tutunca pota eğilir, erimiş metal kalıba akar. Altın çizgiye gelince
    /// bırakmak gerekir (akış biraz daha sürer). Sonra kum kırılır, parça parlayarak çıkar. Kurallar: <see cref="CastingPour"/>.
    /// </summary>
    public sealed class MiniCast : MiniPlay
    {
        public const int BellPiece = 3;

        private readonly int _piece;
        private readonly CastingPour _pour;
        private bool _hold;
        private float _reveal;      // döküm bitince: soğuma, kumun kırılması, parçanın dönüşü
        private bool _broken;
        private float _stream;      // akışın kalıba ulaşan kısmı (0-1)
        private float _spark;
        private float _level;       // yumuşatılmış yüzey

        public MiniCast(int piece, int seed) : base(seed)
        {
            _piece = Math.Max(0, Math.Min(ClockTower.CastCount - 1, piece));
            _pour = new CastingPour(_piece);
            Limit = 1e9f;
            Hint = "Basılı tut: metal akar. Altın çizgiye gelmeden biraz önce bırak.";
            Status = "Potayı eğmek için basılı tut";
        }

        public int Stars => _pour.Stars;
        public string Verdict => _pour.Verdict;

        // Kalıbın yeri: boşluğun ortası ve yarıçapı
        private float MoldY => Height * 0.2f;
        private float MoldR => _piece == 0 ? 270f : _piece == 1 ? 222f : _piece == 2 ? 176f : 236f;
        private float CavityTop => MoldY - MoldR;
        private float CavityBottom => MoldY + MoldR;
        private float LevelY(float fill) => Lerp(CavityBottom, CavityTop, Clamp01(fill));

        protected override void Down(MiniVec p) => _hold = true;

        protected override void Up(MiniVec p) => _hold = false;

        protected override void Tick(float dt)
        {
            _pour.Step(dt, _hold && _reveal <= 0f);
            float s = (float)_pour.Stream;
            _stream = s > 0f ? MathF.Min(1f, _stream + dt * 5f) : MathF.Max(0f, _stream - dt * 6f);
            _level += ((float)_pour.Fill - _level) * Rate(18f, dt);
            Progress = Clamp01((float)_pour.Fill / (float)CastingPour.Target);
            SetLoop(s > 0f ? MiniLoop.Squeegee : MiniLoop.None, s * 0.35f, 0.5f);
            if (s > 0f)
            {
                _spark -= dt;
                if (_spark <= 0f)
                {
                    _spark = 0.03f;
                    var q = Part(Rand(-24f, 24f), LevelY(_level) - 6f, Rand(-190f, 190f), Rand(-420f, -120f), C(Pick(0xFFE48A, 0xFFB03A, 0xFF7A2A)), Rand(4f, 9f), Rand(0.3f, 0.6f), 1100f);
                    q.Grow = 0.1f;
                }
            }
            if (!_pour.Finished)
            {
                if (_pour.Started) Status = _pour.Fill > CastingPour.Target - 0.12 ? "Bırak!" : _hold ? "Akıyor..." : _pour.Fill < 0.45 ? "Metal soğumadan devam et" : "Damlıyor...";
                return;
            }

            if (_reveal <= 0f)
            {
                Play(_pour.Fill >= CastingPour.Overflow ? MiniSfx.Buzz : MiniSfx.Ding, 0.8f);
                if (_pour.Fill >= CastingPour.Overflow)
                {
                    Shake = 14f;
                    for (int i = 0; i < 26; i++) Part(Rand(-90f, 90f), CavityTop - 40f, Rand(-380f, 380f), Rand(-520f, -120f), C(Pick(0xFFE48A, 0xFF9A2A)), Rand(8f, 16f), 0.8f, 1300f);
                }
            }
            _reveal += dt;
            Status = _reveal < 1.2f ? "Metal soğuyor..." : Verdict;
            if (_reveal > 1.2f && !_broken)
            {
                _broken = true;
                Play(MiniSfx.Thud);
                Shake = 10f;
                for (int i = 0; i < 46; i++)
                {
                    float a = Rand(0f, Tau);
                    var q = Part(MathF.Cos(a) * MoldR * Rand(0.6f, 1.3f), MoldY + MathF.Sin(a) * MoldR * Rand(0.6f, 1.2f), MathF.Cos(a) * Rand(80f, 420f), MathF.Sin(a) * 260f - 200f,
                        C(Pick(0xC9A06A, 0xA9804C, 0xE0BF8C)), Rand(12f, 30f), Rand(0.6f, 1.1f), 1300f);
                    q.Square = i % 2 == 0;
                    q.Grow = 0.6f;
                }
            }
            if (_reveal > 1.35f && _reveal - dt <= 1.35f)
            {
                Play(MiniSfx.Star);
                Twinkle(0f, MoldY, 5 + Stars * 5, MoldR);
            }
            if (_reveal > 3f) Finish(Stars / 3.0, Verdict);
        }

        // ------------------------------------------------------------------

        protected override void Draw()
        {
            float h = Height, top = -h / 2f;
            // Dökümhane
            D.Rect(-512f, top, 1024f, h, C(0x3A2A26), C(0x1F1614));
            for (int i = 0; i < 9; i++) D.Rect(-512f + i * 128f, top, 6f, h, C(0x000000, 0.18f));
            for (int i = 0; i < 3; i++)
            {
                float x = -340f + i * 340f;
                D.Box(x - 90f, top + 40f, 180f, 130f, 10f, C(0x161B24));
                D.Rect(x - 80f, top + 50f, 160f, 110f, C(0x2E4258), C(0x4A6A88));
                D.Rect(x - 4f, top + 50f, 8f, 110f, C(0x161B24));
                D.Rect(x - 80f, top + 100f, 160f, 7f, C(0x161B24));
            }
            float heat = (float)_pour.Heat, glow = 0.5f + 0.5f * _stream;
            D.Glow(0f, MoldY - MoldR, 60f, 560f, C(0xFF8A2A, 0.2f * glow));
            D.Rect(-512f, CavityBottom + 110f, 1024f, h, C(0x4A3A34), C(0x2A201C));
            D.Rect(-512f, CavityBottom + 110f, 1024f, 8f, C(0x6A564C));

            if (!_broken) Mold(heat);
            else Piece();
            if (_reveal <= 1.2f) Crucible(heat);
            if (!Used && _reveal <= 0f)
            {
                bool press = Clock % 1.6f > 0.5f;
                Hand(250f, top + h * 0.34f, press);
            }
        }

        private static int Metal(float heat, float bright)
        {
            // sıcak: sarı-beyaz, soğudukça turuncu ve kızıl
            int r = 255, g = (int)(Lerp(90f, 205f, heat) + 40f * bright), b = (int)(Lerp(30f, 110f, heat * heat) + 60f * bright);
            return (r << 16) | (Math.Min(255, g) << 8) | Math.Min(255, b);
        }

        private void Mold(float heat)
        {
            float r = MoldR, w = r + 96f, y = MoldY;
            float cool = Clamp01(_reveal / 1.2f);
            // Kum kasası
            D.Box(-w - 14f, y - r - 86f, w * 2f + 28f, r * 2f + 190f, 18f, C(0x5B4030));
            D.Box(-w, y - r - 72f, w * 2f, r * 2f + 162f, 10f, C(0xC09762));
            for (int i = 0; i < 70; i++)
                D.Disc(-w + 20f + (i * 137.5f) % (w * 2f - 40f), y - r - 60f + (i * 89.3f) % (r * 2f + 140f), 3f + i % 4, C(i % 3 == 0 ? 0xE4C390 : 0x9A7444, 0.5f));
            for (int i = -1; i <= 1; i += 2)
                for (int k = 0; k < 3; k++) D.Disc(i * (w + 1f), y - r - 40f + k * r, 9f, C(0x8E8A84));

            // Döküm ağzı
            D.Poly(C(0x4A3322), -74f, y - r - 74f, 74f, y - r - 74f, 26f, y - r + 12f, -26f, y - r + 12f);
            // Boşluk
            uint hole = C(0x3B281B);
            if (_piece == BellPiece) BellShape(1f, hole, 0f);
            else
            {
                Teeth(hole, 0f, 1f);
                D.Disc(0f, y, r * 0.9f, hole);
            }

            // Metal
            if (_level > 0.004f)
            {
                float ly = LevelY(_level);
                int hot = Metal(heat * (1f - cool * 0.8f), 0f), top = Metal(heat * (1f - cool * 0.8f), 1f);
                if (_piece == BellPiece) BellShape(Clamp01(_level), C(hot), 0f);
                else
                {
                    Teeth(C(hot), ly, 1f);
                    CirclePart(r * 0.9f, ly, C(hot));
                }
                float half = HalfWidth(ly);
                if (_level < 1f && half > 6f)
                {
                    float wave = MathF.Sin(Clock * 9f) * 3f * _stream;
                    D.Box(-half + 3f, ly - 5f + wave, half * 2f - 6f, 11f, 5f, C(top));
                }
                D.Glow(0f, (ly + CavityBottom) / 2f, 30f, r * 1.1f, C(0xFFB84A, 0.22f * (1f - cool)));
            }
            // Göbek ve kollar (kalıbın adaları)
            if (_piece != BellPiece)
            {
                for (int i = 0; i < 5; i++)
                {
                    float a = i * Tau / 5f + 0.3f;
                    D.Disc(MathF.Cos(a) * r * 0.52f, y + MathF.Sin(a) * r * 0.52f, r * 0.19f, C(0xB08650));
                    D.Disc(MathF.Cos(a) * r * 0.52f - 4f, y + MathF.Sin(a) * r * 0.52f - 4f, r * 0.155f, C(0xCDA672));
                }
                D.Disc(0f, y, r * 0.13f, C(0xB08650));
            }

            // Hedef çizgisi
            float ty = LevelY((float)CastingPour.Target);
            float pulse = 0.75f + 0.25f * MathF.Sin(Clock * 6f);
            for (float x = -w + 14f; x < w - 14f; x += 34f) D.Box(x, ty - 4f, 20f, 8f, 4f, C(GoldLight, pulse));
            D.Poly(C(GoldLight), -w - 40f, ty - 22f, -w - 6f, ty, -w - 40f, ty + 22f);
            D.Poly(C(GoldLight), w + 40f, ty - 22f, w + 6f, ty, w + 40f, ty + 22f);
        }

        private float HalfWidth(float ly)
        {
            if (_piece == BellPiece) return BellHalf((CavityBottom - ly) / (CavityBottom - CavityTop));
            float dy = ly - MoldY, r = MoldR * 0.9f;
            return MathF.Sqrt(MathF.Max(0f, r * r - dy * dy));
        }

        /// <summary>Dairenin ly çizgisinin altında kalan kısmı.</summary>
        private void CirclePart(float r, float ly, uint c)
        {
            float dy = Clamp((ly - MoldY) / r, -1f, 1f);
            float a0 = MathF.Asin(dy), a1 = MathF.PI - a0;
            var pts = new float[2 * 37];
            for (int i = 0; i <= 36; i++)
            {
                float a = a0 + (a1 - a0) * i / 36f;
                pts[i * 2] = MathF.Cos(a) * r;
                pts[i * 2 + 1] = MoldY + MathF.Sin(a) * r;
            }
            D.Poly(c, pts);
        }

        /// <summary>Dişler; ly verilirse yalnız metalin altında kalanlar.</summary>
        private void Teeth(uint c, float ly, float k)
        {
            float r = MoldR * k;
            int n = _piece == 0 ? 20 : _piece == 1 ? 16 : 12;
            for (int i = 0; i < n; i++)
            {
                float a = i * Tau / n, y = MoldY + MathF.Sin(a) * r * 0.95f;
                if (ly != 0f && y < ly) continue;
                Tooth(a, r, n, c, MoldY);
            }
        }

        private void Tooth(float a, float r, int n, uint c, float cy)
        {
            D.Save();
            D.Translate(0f, cy);
            D.Rotate(a);
            float t = r * MathF.PI / n * 0.62f;
            D.Poly(c, r * 0.86f, -t, r * 1.0f, -t * 0.66f, r * 1.0f, t * 0.66f, r * 0.86f, t);
            D.Restore();
        }

        /// <summary>Çanın yarı genişliği (t: 0 ağız, 1 tepe).</summary>
        private float BellHalf(float t)
        {
            float[] w = { 0.98f, 0.8f, 0.69f, 0.63f, 0.6f, 0.57f, 0.52f, 0.42f, 0.24f };
            float q = Clamp01(t) * (w.Length - 1);
            int i = Math.Min(w.Length - 2, (int)q);
            return MoldR * Lerp(w[i], w[i + 1], q - i);
        }

        private void BellShape(float fill, uint c, float dy)
        {
            const int n = 16;
            var pts = new float[4 * (n + 1)];
            for (int i = 0; i <= n; i++)
            {
                float t = fill * i / n, y = CavityBottom - t * (CavityBottom - CavityTop) + dy, w = BellHalf(t);
                pts[i * 2] = w;
                pts[i * 2 + 1] = y;
                pts[pts.Length - 2 - i * 2] = -w;
                pts[pts.Length - 1 - i * 2] = y;
            }
            D.Poly(c, pts);
        }

        /// <summary>Kum kırıldıktan sonra çıkan parça.</summary>
        private void Piece()
        {
            float t = _reveal - 1.2f, k = 1f + 0.1f * MathF.Exp(-t * 5f) * MathF.Cos(t * 18f);
            D.Glow(0f, MoldY, MoldR * 0.6f, MoldR * 1.9f, C(0xFFD27A, 0.3f));
            D.Save();
            D.Translate(0f, MoldY);
            D.Scale(k, k);
            if (_piece == BellPiece)
            {
                D.Rotate(MathF.Sin(t * 5f) * 0.1f);
                float s = MoldR * 2f / 136f;
                TowerArt.Bell(D, 0f, -MoldR, s);
            }
            else Gear(D, 0f, 0f, MoldR, _piece == 0 ? 20 : _piece == 1 ? 16 : 12, t * 0.6f, Stars);
            D.Restore();
            for (int i = 0; i < 3; i++)
            {
                bool on = i < Stars && t > 0.3f + i * 0.25f;
                float x = (i - 1) * 120f, y = CavityTop - 120f - (i == 1 ? 26f : 0f);
                D.Img("Icons/star", x, y, 104f, 104f, 0f, 1f, 0.5f, 0.5f, 1f, 1f, C(on ? Gold : 0x5A4A40));
            }
        }

        /// <summary>Pirinç çark (makine kurma oyunu da bunu çizer).</summary>
        public static void Gear(MiniDraw d, float x, float y, float r, int teeth, float rot, int quality, float alpha = 1f)
        {
            uint C2(int rgb, float a = 1f) => MiniDraw.Rgb(rgb, a * alpha);
            int main = quality >= 3 ? 0xE3B04A : quality == 2 ? 0xD29C42 : 0xBF8A3C;
            d.Save();
            d.Translate(x, y);
            d.Rotate(rot);
            for (int i = 0; i < teeth; i++)
            {
                d.Save();
                d.Rotate(i * MiniDraw.Tau / teeth);
                float t = r * MathF.PI / teeth * 0.62f;
                d.Poly(C2(0x8A5E1E), r * 0.84f, -t - 3f, r * 1.015f, -t * 0.66f - 3f, r * 1.015f, t * 0.66f + 3f, r * 0.84f, t + 3f);
                d.Poly(C2(main), r * 0.84f, -t, r, -t * 0.66f, r, t * 0.66f, r * 0.84f, t);
                d.Restore();
            }
            d.Disc(0f, 0f, r * 0.91f, C2(0x8A5E1E));
            d.Disc(0f, 0f, r * 0.89f, C2(main));
            d.Ring(0f, 0f, r * 0.78f, r * 0.78f, r * 0.035f, C2(0x9A6C24, 0.8f));
            for (int i = 0; i < 5; i++)
            {
                float a = i * MiniDraw.Tau / 5f + 0.3f;
                float px = MathF.Cos(a) * r * 0.52f, py = MathF.Sin(a) * r * 0.52f;
                d.Disc(px, py, r * 0.19f, C2(0x8A5E1E));
                d.Disc(px, py, r * 0.165f, C2(0x3A2A20));
            }
            d.Disc(0f, 0f, r * 0.24f, C2(0xF0C870));
            d.Ring(0f, 0f, r * 0.24f, r * 0.24f, r * 0.03f, C2(0x9A6C24));
            d.Restore();
            // Işık dönmez
            d.Arc(x, y, r * 0.84f, r * 0.05f, MathF.PI * 1.08f, MathF.PI * 1.5f, C2(0xFFF1BE, 0.75f), true);
            d.Arc(x, y, r * 0.33f, r * 0.03f, MathF.PI * 1.05f, MathF.PI * 1.6f, C2(0xFFF1BE, 0.5f), true);
        }

        private void Crucible(float heat)
        {
            float top = -Height / 2f, tilt = (float)_pour.Tilt, up = Smooth(_reveal * 1.4f) * 500f;
            // Pota soldan eğilir; ağzı kalıbın ağzına bakar
            float px = -210f, py = Lerp(top + 250f, CavityTop - 330f, 0.75f) - up;
            // Zincir ve askı
            D.Zig(8f, C(0x6F6A66), px, top - 40f, px, py - 120f);
            D.Box(px - 26f, py - 134f, 52f, 30f, 8f, C(0x8A8580));
            D.Arc(px, py, 128f, 14f, MathF.PI * 1.02f, MathF.PI * 1.98f, C(0x77716C));

            float lipX = px + 150f, lipY = py + 26f;
            if (_stream > 0.01f)
            {
                float w = 12f + 22f * (float)_pour.Stream, end = LevelY(_level) + 6f, y0 = lipY + 26f, x1 = 0f;
                float reach = Lerp(y0, end, Ease(_stream));
                int hot = Metal(heat, 0.6f);
                var pts = new List<MiniVec>();
                for (int i = 0; i <= 12; i++)
                {
                    float t = i / 12f, y = Lerp(y0 - 20f, reach, t);
                    float x = Lerp(lipX - 36f, x1, Ease(MathF.Min(1f, t * 1.9f)));
                    pts.Add(new MiniVec(x + MathF.Sin(Clock * 20f + i) * 1.2f, y));
                }
                D.Stroke(pts, false, w + 12f, C(0xFF7A22, 0.5f), true);
                D.Stroke(pts, false, w, C(hot), true);
                D.Stroke(pts, false, w * 0.4f, C(0xFFF6C8), true);
                D.Glow(x1, end, 12f, 90f, C(0xFFE08A, 0.6f));
            }

            D.Save();
            D.Translate(px, py);
            D.Rotate(tilt * 1.0f);
            float full = 1f - Clamp01((float)_pour.Fill) * 0.75f;
            // Gövde
            D.Poly(C(0x2E2A2A), -128f, -70f, 128f, -70f, 96f, 120f, 60f, 146f, -60f, 146f, -96f, 120f);
            D.Poly(C(0x4C4644), -116f, -62f, 20f, -62f, 0f, 134f, -56f, 134f, -86f, 114f);
            D.Poly(C(0x2E2A2A), 100f, -74f, 166f, -92f, 132f, -34f, 112f, -20f); // ağız
            D.Box(-134f, -84f, 268f, 26f, 12f, C(0x6E6663));
            D.Box(-112f, -80f, 224f, 14f + 6f * full, 8f, C(Metal(heat, 0.5f)));
            D.Rect(-104f, 20f, 200f, 10f, C(0x8E8A84, 0.8f));
            D.Disc(0f, 0f, 20f, C(0x8E8A84));
            D.Disc(0f, 0f, 9f, C(0x3A3635));
            D.Glow(0f, -80f, 40f, 190f, C(0xFFA23A, 0.3f * heat));
            D.Restore();
        }
    }
}
