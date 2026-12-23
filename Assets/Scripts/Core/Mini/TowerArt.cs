using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Saat kulesinin çizimi: seçilen gövde, boy, çatı, kadran, ibre ve süslemeye göre katmanlardan kurulur. Dibinin ortası
    /// (0,0), y aşağı doğru (kule yukarı, eksiye uzar). Tasarım ekranı, inşaat, açılış ve haritadaki kule bunu kullanır.
    /// </summary>
    public static class TowerArt
    {
        private const float StepH = 26f, BaseH = 176f, SegH = 150f, BalconyH = 44f, HouseH = 236f, TopH = 30f;
        private const float BaseW = 296f, ShaftW = 212f, HouseW = 252f;
        public const float DialR = 88f;

        private struct Stone
        {
            public int Main, Light, Dark, Line, Frame;
        }

        private static readonly Stone[] Bodies =
        {
            new Stone { Main = 0xD3BE97, Light = 0xE8D8B6, Dark = 0xA98F66, Line = 0xB59C72, Frame = 0xE3D2AE },
            new Stone { Main = 0xB2593F, Light = 0xCB7558, Dark = 0x843A28, Line = 0x91452F, Frame = 0xE6D8BE },
            new Stone { Main = 0xF1EEE7, Light = 0xFFFFFF, Dark = 0xC3BEB2, Line = 0xDCD7CB, Frame = 0xFFFFFF },
            new Stone { Main = 0x4A6272, Light = 0x7E99A8, Dark = 0x2E414E, Line = 0x37505F, Frame = 0x37505F },
        };

        private static readonly int[] Trim = { 0xA87443, 0xE8BE4E, 0x5FA58C };
        private static readonly int[] TrimDark = { 0x71491F, 0xA97C1E, 0x33705C };
        private static readonly int[] TrimLight = { 0xD9A871, 0xFFE79A, 0x9BD4BF };
        private static readonly int[] Hands = { 0x20201F, 0xE0AE35, 0xC4362B };
        private static readonly string[] Roman = { "XII", "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X", "XI" };

        private static int Pick(int[] choice, TowerPart part)
        {
            int i = (int)part, v = choice != null && i < choice.Length ? choice[i] : 0;
            return Math.Max(0, Math.Min(ClockTower.Options[i].Length - 1, v));
        }

        private static int Segments(int[] choice) => 1 + Pick(choice, TowerPart.Boy);

        private static float RoofHeight(int roof) => roof == 0 ? 190f : roof == 1 ? 300f : roof == 2 ? 230f : 262f;

        /// <summary>Kulenin tepesine kadar yükseklik.</summary>
        public static float Height(int[] choice) =>
            StepH * 2f + BaseH + SegH * Segments(choice) + BalconyH + HouseH + TopH + RoofHeight(Pick(choice, TowerPart.Cati));

        /// <summary>Kadranın ortasının yerden yüksekliği.</summary>
        public static float DialHeight(int[] choice) => StepH * 2f + BaseH + SegH * Segments(choice) + BalconyH + HouseH / 2f;

        private static uint C(int rgb, float a = 1f) => MiniDraw.Rgb(rgb, a);

        /// <summary>
        /// build: 0-1 inşaatın ne kadarı bitti (1: bitti). bell: çanın sallanma açısı. detail: yakından bakılıyorsa taş
        /// dokusu ve rakamlar; haritada küçük çizilirken kapalı.
        /// </summary>
        public static void Draw(MiniDraw d, int[] choice, float hour, float minute, float build = 1f, float bell = 0f, bool detail = true, float clock = 0f)
        {
            int body = Pick(choice, TowerPart.Govde), roof = Pick(choice, TowerPart.Cati), trim = Pick(choice, TowerPart.Susleme);
            int segs = Segments(choice);
            var s = Bodies[body];
            float total = Height(choice), top = build >= 1f ? total + 10f : total * Math.Max(0f, build);
            float y = 0f; // yerden yükseklik

            // Basamaklar
            if (y < top) Block(d, -190f, y, 380f, StepH, s.Dark, s.Line);
            y += StepH;
            if (y < top) Block(d, -168f, y, 336f, StepH, s.Main, s.Dark);
            y += StepH;

            // Kaide ve kapı
            if (y < top)
            {
                Wall(d, body, y, BaseW, BaseH, s, detail, clock, 0);
                Door(d, y, trim, s);
                Cornice(d, y + BaseH - 16f, BaseW + 26f, 22f, s, trim);
            }
            y += BaseH;

            // Gövde
            for (int i = 0; i < segs; i++)
            {
                if (y < top)
                {
                    Wall(d, body, y, ShaftW, SegH, s, detail, clock, i + 1);
                    if (body != 3) Window(d, y + SegH * 0.5f, s, trim);
                    if (i < segs - 1) Block(d, -ShaftW / 2f - 7f, y + SegH - 9f, ShaftW + 14f, 14f, s.Frame, s.Dark);
                }
                y += SegH;
            }

            // Balkon
            if (y < top) Balcony(d, y, s, trim);
            y += BalconyH;

            // Saat evi
            if (y < top)
            {
                Wall(d, body, y, HouseW, HouseH, s, detail, clock, 9);
                Pilaster(d, -HouseW / 2f - 4f, y, s, trim);
                Pilaster(d, HouseW / 2f - 22f, y, s, trim);
                if (y + HouseH * 0.6f < top)
                    Dial(d, 0f, -(y + HouseH / 2f), DialR, Pick(choice, TowerPart.Kadran), Pick(choice, TowerPart.Ibre), trim, hour, minute, detail);
            }
            y += HouseH;
            if (y < top) Cornice(d, y, HouseW + 44f, TopH, s, trim);
            y += TopH;
            if (y < top) Roof(d, y, roof, trim, s, bell, detail);

            if (build < 1f) Scaffold(d, total, top, clock);
        }

        // ------------------------------------------------------------------
        //  Parçalar

        private static void Block(MiniDraw d, float x, float y, float w, float h, int main, int dark)
        {
            d.Rect(x, -y - h, w, h, C(main), C(MixRgb(main, dark, 0.35f)));
            d.Rect(x, -y - h, w, 4f, C(0xFFFFFF, 0.28f));
            d.Rect(x + w * 0.72f, -y - h, w * 0.28f, h, C(dark, 0.35f));
        }

        private static int MixRgb(int a, int b, float t)
        {
            int r = 0;
            for (int k = 16; k >= 0; k -= 8)
            {
                int x = (a >> k) & 255, y = (b >> k) & 255;
                r |= (int)(x + (y - x) * t + 0.5f) << k;
            }
            return r;
        }

        private static void Wall(MiniDraw d, int body, float y, float w, float h, Stone s, bool detail, float clock, int index)
        {
            float x = -w / 2f, top = -y - h;
            if (body == 3)
            {
                // Çelik çerçeve içinde cam: içeride dönen çarklar görünür
                d.Rect(x, top, w, h, C(0xA9D3E6), C(0x6FA3BD));
                if (index > 0 && index < 9)
                {
                    Gear(d, -22f, top + h * 0.52f, 46f, 12, clock * 0.5f * (index % 2 == 0 ? 1 : -1), 0xD6A648, 0x8F6A22);
                    Gear(d, 42f, top + h * 0.34f, 28f, 9, -clock * 0.82f * (index % 2 == 0 ? 1 : -1), 0xC98A4B, 0x7E4F22);
                }
                d.Poly(C(0xFFFFFF, 0.22f), x + w * 0.12f, top, x + w * 0.34f, top, x + w * 0.2f, top + h, x - 0f, top + h, x, top + h * 0.6f);
                int cols = w > 230f ? 4 : 3;
                for (int i = 0; i <= cols; i++) d.Rect(x + (w - 10f) * i / cols, top, 10f, h, C(s.Main), C(s.Dark));
                d.Rect(x, top + h * 0.5f - 4f, w, 8f, C(s.Dark));
                d.Rect(x, top, w, 8f, C(s.Light));
                d.Zig(5f, C(s.Dark, 0.8f), x + 6f, top + h - 6f, x + w - 6f, top + 6f);
                d.Rect(x + w * 0.78f, top, w * 0.22f, h, C(s.Dark, 0.22f));
                return;
            }

            d.Rect(x, top, w, h, C(s.Main));
            if (detail)
            {
                float rowH = body == 1 ? 14f : 30f, brick = body == 1 ? 34f : 62f;
                int rows = (int)MathF.Ceiling(h / rowH);
                for (int r = 0; r < rows; r++)
                {
                    float ry = top + r * rowH;
                    if (body != 2 || r % 2 == 0) d.Rect(x, ry, w, body == 1 ? 2f : 2.5f, C(s.Line, body == 2 ? 0.7f : 0.9f));
                    if (body == 2) continue;
                    float off = r % 2 == 0 ? 0f : brick / 2f;
                    for (float bx = x + brick - off; bx < x + w - 4f; bx += brick)
                        d.Rect(bx, ry, body == 1 ? 2f : 2.5f, MathF.Min(rowH, top + h - ry), C(s.Line, 0.9f));
                    // Birkaç taş farklı tonda
                    int pick = (r * 7 + index * 5) % 5;
                    float px = x + brick * (pick % Math.Max(1, (int)(w / brick))) + (r % 2 == 0 ? 0f : brick / 2f);
                    if (px + brick < x + w && r % 2 == index % 2)
                        d.Rect(px + 2f, ry + 2f, brick - 3f, MathF.Min(rowH, top + h - ry) - 3f, C(pick % 2 == 0 ? s.Light : s.Dark, 0.35f));
                }
            }
            if (body == 2)
                for (int i = 1; i < 6; i++) d.Rect(x + w * i / 6f - 3f, top, 6f, h, C(s.Dark, 0.16f)); // yivler
            if (body == 1)
            {
                // Köşe taşları
                for (int r = 0; r * 28f < h; r++)
                {
                    float cw = r % 2 == 0 ? 26f : 18f, ch = MathF.Min(26f, h - r * 28f);
                    d.Rect(x, top + r * 28f, cw, ch, C(s.Frame));
                    d.Rect(x + w - cw, top + r * 28f, cw, ch, C(MixRgb(s.Frame, s.Dark, 0.2f)));
                }
            }
            // Işık solda, gölge sağda
            d.Rect(x, top, w * 0.12f, h, C(0xFFFFFF, 0.2f));
            d.Rect(x + w * 0.76f, top, w * 0.24f, h, C(s.Dark, 0.4f));
        }

        private static void Cornice(MiniDraw d, float y, float w, float h, Stone s, int trim)
        {
            Block(d, -w / 2f, y, w, h, s.Frame, s.Dark);
            d.Rect(-w / 2f, -y - h * 0.45f, w, 5f, C(Trim[trim]));
            d.Rect(-w / 2f, -y, w, 7f, C(0x000000, 0.18f));
        }

        private static void Door(MiniDraw d, float y, int trim, Stone s)
        {
            float w = 88f, h = 118f, r = w / 2f;
            Arch(d, 0f, -y, w + 26f, h + 14f, C(s.Frame));
            Arch(d, 0f, -y, w + 8f, h + 4f, C(TrimDark[trim]));
            Arch(d, 0f, -y, w, h, C(0x5A3A22));
            d.Rect(-2f, -y - h + 6f, 4f, h - 6f, C(0x3A2412));
            for (int i = -1; i <= 1; i += 2)
            {
                d.BoxLine(i * 22f - 13f, -y - h * 0.62f, 26f, 26f, 4f, 3f, C(0x7A5232));
                d.BoxLine(i * 22f - 13f, -y - h * 0.32f, 26f, 26f, 4f, 3f, C(0x7A5232));
                d.Disc(i * 7f, -y - h * 0.36f, 4f, C(TrimLight[trim]));
            }
            // Kapının iki yanında fener
            for (int i = -1; i <= 1; i += 2)
            {
                float lx = i * (r + 44f), ly = -y - 96f;
                d.Glow(lx, ly, 6f, 40f, C(0xFFD98A, 0.4f));
                d.Box(lx - 9f, ly - 14f, 18f, 28f, 5f, C(TrimDark[trim]));
                d.Box(lx - 5f, ly - 9f, 10f, 18f, 3f, C(0xFFE9A8));
            }
        }

        /// <summary>Kemerli dikdörtgen (dibi x,y).</summary>
        private static void Arch(MiniDraw d, float x, float y, float w, float h, uint c)
        {
            var pts = new float[4 + 2 * 13];
            float r = w / 2f;
            pts[0] = x + r; pts[1] = y;
            pts[2] = x - r; pts[3] = y;
            for (int i = 0; i <= 12; i++)
            {
                float a = MathF.PI + MathF.PI * i / 12f;
                pts[4 + i * 2] = x + MathF.Cos(a) * r;
                pts[5 + i * 2] = y - h + r + MathF.Sin(a) * r;
            }
            d.Poly(c, pts);
        }

        private static void Window(MiniDraw d, float y, Stone s, int trim)
        {
            Arch(d, 0f, -y + 40f, 62f, 92f, C(s.Frame));
            Arch(d, 0f, -y + 34f, 44f, 78f, C(0x2B3440));
            Arch(d, -5f, -y + 34f, 26f, 66f, C(0x5F86A0, 0.75f));
            d.Rect(-2f, -y - 42f, 4f, 76f, C(TrimDark[trim]));
            d.Rect(-22f, -y - 6f, 44f, 4f, C(TrimDark[trim]));
            d.Box(-38f, -y + 38f, 76f, 11f, 3f, C(s.Frame));
        }

        private static void Balcony(MiniDraw d, float y, Stone s, int trim)
        {
            float w = HouseW + 52f;
            for (int i = 0; i < 5; i++)
            {
                float x = -w / 2f + 22f + i * (w - 44f) / 4f;
                d.Poly(C(s.Dark), x - 12f, -y - 14f, x + 12f, -y - 14f, x + 5f, -y + 12f, x - 5f, -y + 12f); // konsollar
            }
            Block(d, -w / 2f, y, w, 16f, s.Frame, s.Dark);
            for (int i = 0; i <= 12; i++) d.Rect(-w / 2f + 6f + i * (w - 16f) / 12f, -y - 40f, 4f, 26f, C(Trim[trim]));
            d.Rect(-w / 2f, -y - BalconyH, w, 6f, C(TrimLight[trim]));
        }

        private static void Pilaster(MiniDraw d, float x, float y, Stone s, int trim)
        {
            Block(d, x, y, 26f, HouseH, s.Frame, s.Dark);
            d.Box(x - 4f, -y - HouseH, 34f, 14f, 3f, C(Trim[trim]));
            d.Box(x - 4f, -y - 14f, 34f, 14f, 3f, C(Trim[trim]));
        }

        private static void Gear(MiniDraw d, float x, float y, float r, int teeth, float rot, int main, int dark)
        {
            d.Save();
            d.Translate(x, y);
            d.Rotate(rot);
            for (int i = 0; i < teeth; i++)
            {
                d.Save();
                d.Rotate(i * MiniDraw.Tau / teeth);
                d.Rect(-r * 0.12f, -r * 1.14f, r * 0.24f, r * 0.3f, C(main));
                d.Restore();
            }
            d.Disc(0f, 0f, r, C(main));
            d.Ring(0f, 0f, r * 0.8f, r * 0.8f, r * 0.08f, C(dark, 0.6f));
            for (int i = 0; i < 4; i++)
            {
                float a = i * MiniDraw.Tau / 4f;
                d.Disc(MathF.Cos(a) * r * 0.45f, MathF.Sin(a) * r * 0.45f, r * 0.2f, C(dark, 0.75f));
            }
            d.Disc(0f, 0f, r * 0.16f, C(dark));
            d.Restore();
        }

        // ------------------------------------------------------------------
        //  Kadran

        public static void Dial(MiniDraw d, float x, float y, float r, int kind, int hands, int trim, float hour, float minute, bool detail)
        {
            d.Save();
            d.Translate(x, y);
            if (kind == 3) d.Glow(0f, 0f, r, r * 1.7f, C(0xFFDB8A, 0.55f));
            d.Disc(0f, 0f, r * 1.17f, C(TrimDark[trim]));
            d.Disc(0f, 0f, r * 1.12f, C(Trim[trim]));
            d.Arc(0f, 0f, r * 1.1f, r * 0.05f, MathF.PI * 1.05f, MathF.PI * 1.6f, C(TrimLight[trim]), true);
            int face = kind == 0 ? 0xF7F2E4 : kind == 1 ? 0x24242B : kind == 2 ? 0x2A66A6 : 0xFFF0C2;
            int ink = kind == 0 ? 0x2B2620 : kind == 1 ? 0xEBC766 : kind == 2 ? 0xF4F7FA : 0x5A3E14;
            d.Disc(0f, 0f, r, C(face));
            if (kind == 2)
            {
                // Çini: lale yaprakları ve turkuaz halka
                for (int i = 0; i < 12; i++)
                {
                    d.Save();
                    d.Rotate(i * MiniDraw.Tau / 12f);
                    d.Poly(C(i % 2 == 0 ? 0x4FB6C6 : 0xF4F7FA, 0.85f), 0f, -r * 0.56f, r * 0.1f, -r * 0.38f, 0f, -r * 0.2f, -r * 0.1f, -r * 0.38f);
                    d.Restore();
                }
                d.Disc(0f, 0f, r * 0.16f, C(0xC4362B));
                d.Ring(0f, 0f, r * 0.64f, r * 0.64f, r * 0.03f, C(0x4FB6C6));
            }
            if (kind == 3) for (int i = 0; i < 12; i++) { float a = i * MiniDraw.Tau / 12f; d.Zig(r * 0.02f, C(0xC89A4A, 0.6f), 0f, 0f, MathF.Cos(a) * r, MathF.Sin(a) * r); }
            d.Ring(0f, 0f, r * 0.95f, r * 0.95f, r * 0.03f, C(ink));
            for (int i = 0; i < 12; i++)
            {
                float a = i * MiniDraw.Tau / 12f;
                float sx = MathF.Sin(a), cy = -MathF.Cos(a);
                if (detail && (kind == 0 || kind == 3))
                {
                    d.Save();
                    d.Translate(sx * r * 0.76f, cy * r * 0.76f);
                    d.Rotate(a);
                    d.Text(Roman[i], 0f, 0f, Math.Max(8, (int)(r * 0.27f)), C(ink), 0, false);
                    d.Restore();
                }
                else
                {
                    bool big = i % 3 == 0;
                    d.Zig(r * (big ? 0.075f : 0.04f), C(ink), sx * r * (big ? 0.7f : 0.76f), cy * r * (big ? 0.7f : 0.76f), sx * r * 0.87f, cy * r * 0.87f);
                }
            }
            float ma = minute / 60f * MiniDraw.Tau, ha = (hour % 12f + minute / 60f) / 12f * MiniDraw.Tau;
            int hc = Hands[hands];
            Hand(d, ha, r * 0.52f, r * 0.1f, hc);
            Hand(d, ma, r * 0.82f, r * 0.07f, hc);
            d.Disc(0f, 0f, r * 0.09f, C(hc));
            d.Disc(0f, 0f, r * 0.04f, C(TrimLight[trim]));
            d.Arc(0f, 0f, r * 0.9f, r * 0.06f, MathF.PI * 1.1f, MathF.PI * 1.45f, C(0xFFFFFF, 0.35f), true);
            d.Restore();
        }

        private static void Hand(MiniDraw d, float a, float len, float w, int color)
        {
            d.Save();
            d.Rotate(a);
            d.Poly(C(0x000000, 0.22f), -w * 0.5f + 3f, len * 0.2f + 4f, w * 0.5f + 3f, len * 0.2f + 4f, w * 0.9f + 3f, -len * 0.55f + 4f, 3f, -len + 4f, -w * 0.9f + 3f, -len * 0.55f + 4f);
            d.Poly(C(color), -w * 0.5f, len * 0.2f, w * 0.5f, len * 0.2f, w * 0.9f, -len * 0.55f, 0f, -len, -w * 0.9f, -len * 0.55f);
            d.Restore();
        }

        // ------------------------------------------------------------------
        //  Çatılar

        private static void Roof(MiniDraw d, float y, int roof, int trim, Stone s, float bell, bool detail)
        {
            float w = HouseW + 20f;
            switch (roof)
            {
                case 1: // sivri külah
                {
                    Block(d, -w * 0.42f, y, w * 0.84f, 26f, s.Frame, s.Dark);
                    float b = -y - 26f, h = 236f;
                    d.Poly(C(0x4C7566), -w * 0.47f, b, w * 0.47f, b, 0f, b - h);
                    d.Poly(C(0x355446), w * 0.12f, b, w * 0.47f, b, 0f, b - h);
                    d.Poly(C(0x7BA892, 0.7f), -w * 0.38f, b, -w * 0.27f, b, 0f, b - h);
                    if (detail)
                        for (int i = 1; i < 6; i++)
                        {
                            float t = i / 6f, hw = w * 0.47f * (1f - t);
                            d.Rect(-hw, b - h * t, hw * 2f, 3f, C(0x2B4438, 0.55f));
                        }
                    for (int i = -1; i <= 1; i += 2) // küçük köşe kuleleri
                    {
                        float x = i * w * 0.4f;
                        d.Rect(x - 13f, b - 26f, 26f, 40f, C(s.Frame));
                        d.Poly(C(Trim[trim]), x - 17f, b - 24f, x + 17f, b - 24f, x, b - 74f);
                    }
                    Finial(d, 0f, b - h + 8f, trim, 42f);
                    break;
                }
                case 3: // açık çan köşkü
                {
                    Block(d, -w * 0.4f, y, w * 0.8f, 22f, s.Frame, s.Dark);
                    float b = -y - 22f, h = 132f;
                    d.Rect(-w * 0.34f, b - h, w * 0.68f, h, C(0x1E2630, 0.35f), C(0x1E2630, 0.12f));
                    // Çan
                    d.Save();
                    d.Translate(0f, b - h + 10f);
                    d.Rotate(bell);
                    d.Rect(-3f, 0f, 6f, 18f, C(0x5A3A1A));
                    Bell(d, 0f, 16f, 0.62f);
                    d.Restore();
                    for (int i = 0; i < 4; i++)
                    {
                        float x = -w * 0.37f + i * w * 0.74f / 3f;
                        d.Rect(x - 9f, b - h, 18f, h, C(s.Frame), C(MixRgb(s.Frame, s.Dark, 0.3f)));
                        d.Rect(x + 3f, b - h, 6f, h, C(s.Dark, 0.4f));
                        d.Box(x - 13f, b - 12f, 26f, 12f, 3f, C(Trim[trim]));
                        d.Box(x - 13f, b - h, 26f, 12f, 3f, C(Trim[trim]));
                    }
                    Block(d, -w * 0.45f, -(b - h), w * 0.9f, 18f, s.Frame, s.Dark);
                    Dome(d, b - h - 18f, w * 0.38f, 58f, 0x8A5A3A, 0x5E3A22, 0xC48C60, detail);
                    Finial(d, 0f, b - h - 74f, trim, 30f);
                    break;
                }
                default: // kurşun kubbe / altın kubbe
                {
                    bool gold = roof == 2;
                    Block(d, -w * 0.4f, y, w * 0.8f, 34f, s.Frame, s.Dark);
                    for (int i = 0; i < 5; i++) Arch(d, -w * 0.3f + i * w * 0.15f, -y - 5f, 18f, 25f, C(0x2B3440, 0.85f));
                    float b = -y - 34f, rw = gold ? w * 0.47f : w * 0.45f, rh = gold ? 136f : 106f;
                    if (gold) Dome(d, b, rw, rh, 0xE5B53A, 0xA9781A, 0xFFEFA8, detail);
                    else Dome(d, b, rw, rh, 0x7C8E96, 0x53646C, 0xB4C4CA, detail);
                    d.Box(-rw - 6f, b - 8f, rw * 2f + 12f, 12f, 5f, C(Trim[trim]));
                    Finial(d, 0f, b - rh + 6f, trim, 44f);
                    break;
                }
            }
        }

        private static void Dome(MiniDraw d, float b, float rw, float rh, int main, int dark, int light, bool detail)
        {
            var pts = new float[2 * 25];
            void Shape(float k, float dx, uint c)
            {
                for (int i = 0; i <= 24; i++)
                {
                    float a = MathF.PI + MathF.PI * i / 24f;
                    // hafif sivri kubbe
                    float px = MathF.Cos(a), py = MathF.Sin(a);
                    pts[i * 2] = dx + px * rw * k;
                    pts[i * 2 + 1] = b + py * rh * (1f + 0.06f * (1f - MathF.Abs(px)));
                }
                d.Poly(c, pts);
            }
            Shape(1f, 0f, C(dark));
            Shape(0.86f, -rw * 0.13f, C(main));
            Shape(0.34f, -rw * 0.38f, C(light, 0.45f));
            if (!detail) return;
            for (int k = -2; k <= 2; k++)
            {
                float t = k / 2.6f;
                for (int i = 0; i < 8; i++)
                {
                    float a0 = MathF.PI / 2f * i / 8f, a1 = MathF.PI / 2f * (i + 1) / 8f;
                    d.Zig(2.5f, C(dark, 0.7f), t * rw * MathF.Cos(a0), b - rh * MathF.Sin(a0) * 1.04f, t * rw * MathF.Cos(a1), b - rh * MathF.Sin(a1) * 1.04f);
                }
            }
        }

        private static void Finial(MiniDraw d, float x, float y, int trim, float h)
        {
            d.Rect(x - 3f, y - h, 6f, h, C(TrimDark[trim]));
            d.Disc(x, y - h * 0.3f, h * 0.2f, C(Trim[trim]));
            d.Disc(x, y - h * 0.66f, h * 0.14f, C(Trim[trim]));
            d.Disc(x - h * 0.06f, y - h * 0.34f, h * 0.07f, C(TrimLight[trim]));
            d.Poly(C(TrimLight[trim]), x - 4f, y - h, x + 4f, y - h, x, y - h - h * 0.5f);
        }

        /// <summary>Tunç çan: tepesi (x,y).</summary>
        public static void Bell(MiniDraw d, float x, float y, float k)
        {
            d.Disc(x, y + 6f * k, 10f * k, C(0x8A5A22));
            d.Disc(x, y + 128f * k, 13f * k, C(0x6B4316));
            var pts = new List<float>();
            void Side(int sign)
            {
                float[] w = { 20f, 40f, 46f, 50f, 58f, 74f }, h = { 8f, 24f, 52f, 78f, 102f, 122f };
                for (int i = 0; i < w.Length; i++)
                {
                    int q = sign > 0 ? i : w.Length - 1 - i;
                    pts.Add(x + sign * w[q] * k);
                    pts.Add(y + h[q] * k);
                }
            }
            Side(1);
            Side(-1);
            d.Poly(C(0xC8923A), pts.ToArray());
            d.Poly(C(0xF0C672, 0.75f), x - 30f * k, y + 22f * k, x - 16f * k, y + 18f * k, x - 26f * k, y + 112f * k, x - 54f * k, y + 116f * k, x - 38f * k, y + 70f * k);
            d.Poly(C(0x7E5216, 0.55f), x + 22f * k, y + 14f * k, x + 40f * k, y + 24f * k, x + 50f * k, y + 78f * k, x + 74f * k, y + 122f * k, x + 40f * k, y + 122f * k);
            d.Box(x - 78f * k, y + 114f * k, 156f * k, 14f * k, 6f * k, C(0xA87224));
            d.Rect(x - 50f * k, y + 76f * k, 100f * k, 5f * k, C(0x8A5A1C));
        }

        // ------------------------------------------------------------------

        /// <summary>İskele ve vinç.</summary>
        private static void Scaffold(MiniDraw d, float total, float top, float clock)
        {
            float w = 420f, lift = 118f, h = MathF.Min(total + 40f, top + 130f);
            for (int i = 0; i < 4; i++)
            {
                float x = -w / 2f + i * w / 3f;
                d.Rect(x - 4f, -h, 8f, h, C(0xC9A25A), C(0x9A7838));
            }
            for (float y = lift; y < h; y += lift)
            {
                d.Rect(-w / 2f - 12f, -y, w + 24f, 9f, C(0xA9743A));
                d.Rect(-w / 2f - 12f, -y, w + 24f, 3f, C(0xD9A869));
                d.Zig(4f, C(0xB08A4A, 0.85f), -w / 2f, -y, -w / 6f, -y + lift - 8f);
                d.Zig(4f, C(0xB08A4A, 0.85f), w / 2f, -y, w / 6f, -y + lift - 8f);
            }
            // Vinç: taş indirip kaldırır
            float mast = -w / 2f - 70f, crane = MathF.Min(total + 170f, h + 150f);
            d.Rect(mast - 9f, -crane, 18f, crane, C(0xE0A526), C(0xB07A14));
            for (float y = 20f; y < crane - 30f; y += 36f) d.Zig(3f, C(0x8A5E0E), mast - 8f, -y, mast + 8f, -y - 34f);
            d.Rect(mast - 70f, -crane - 12f, 420f, 14f, C(0xE0A526));
            d.Box(mast - 84f, -crane - 8f, 44f, 34f, 5f, C(0x5B5A58));
            d.Zig(4f, C(0x8A5E0E), mast, -crane - 60f, mast + 330f, -crane - 8f);
            d.Zig(4f, C(0x8A5E0E), mast, -crane - 60f, mast - 60f, -crane - 8f);
            float swing = MathF.Sin(clock * 0.7f), hx = mast + 235f + swing * 60f, hy = -crane + 60f + (1f + MathF.Sin(clock * 0.45f)) * 40f;
            d.Zig(3f, C(0x3A3A3A), hx, -crane, hx, hy);
            d.Box(hx - 30f, hy, 60f, 34f, 4f, C(0xCDB892));
            d.Rect(hx - 30f, hy + 24f, 60f, 10f, C(0xA98F66));
        }
    }
}
