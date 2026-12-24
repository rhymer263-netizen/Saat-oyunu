using System;

namespace SaatOyunu.Core
{
    /// <summary>Kupa, madalya ve turnuva süsleri: ağaçta, törende ve panellerdeki sahnelerde aynı çizim.</summary>
    public static class CupArt
    {
        private static uint C(int rgb, float a = 1f) => MiniDraw.Rgb(rgb, a);

        /// <summary>1., 2. ve 3.lük renkleri: ana, koyu, parlak.</summary>
        public static readonly int[,] Metal = { { 0xF4C04C, 0xC98A1E, 0xFFF0B4 }, { 0xD5DBE1, 0x98A2AE, 0xFFFFFF }, { 0xD08E55, 0x9A5C2E, 0xF6CFA6 } };

        /// <summary>Kupa; (x,y) kaidesinin alt ortası, s 1 iken yüksekliği 210.</summary>
        public static void Cup(MiniDraw d, float x, float y, float s, int place, float shine, float rot = 0f)
        {
            int k = Math.Max(0, Math.Min(2, place - 1));
            uint main = C(Metal[k, 0]), dark = C(Metal[k, 1]), light = C(Metal[k, 2]);
            d.Save();
            d.Translate(x, y);
            if (rot != 0f) d.Rotate(rot);
            d.Scale(s, s);
            // Kulplar
            for (int m = -1; m <= 1; m += 2)
            {
                d.Arc(m * 62f, -146f, 34f, 13f, m > 0 ? -1.5f : MathF.PI - 1.6f, m > 0 ? 1.6f : MathF.PI + 1.5f, dark, true);
                d.Arc(m * 62f, -147f, 34f, 5f, m > 0 ? -1.3f : MathF.PI + 0.1f, m > 0 ? -0.1f : MathF.PI + 1.3f, main, true);
            }
            // Kaide ve ayak
            d.Box(-56f, -26f, 112f, 26f, 5f, C(0x4A2E1C));
            d.Box(-56f, -26f, 112f, 8f, 4f, C(0x7A4E30));
            d.Box(-22f, -20f, 44f, 14f, 3f, main);
            d.Poly(dark, -26f, -26f, 26f, -26f, 9f, -52f, -9f, -52f);
            d.Rect(-9f, -78f, 18f, 30f, main);
            d.Rect(3f, -78f, 6f, 30f, dark);
            d.Box(-17f, -72f, 34f, 12f, 6f, dark);
            // Hazne
            d.Poly(main, Bowl(0f));
            d.Poly(C(Metal[k, 1], 0.55f), 22f, -198f, 66f, -198f, 63f, -160f, 54f, -128f, 38f, -100f, 14f, -80f, 0f, -77f, 14f, -104f, 22f, -140f);
            d.Poly(C(Metal[k, 2], 0.75f), -52f, -190f, -38f, -190f, -36f, -150f, -26f, -116f, -14f, -96f, -32f, -112f, -44f, -138f);
            d.Box(-70f, -208f, 140f, 16f, 8f, dark);
            d.Box(-66f, -206f, 132f, 6f, 3f, light);
            d.Star(0f, -146f, 0f, light);
            Star5(d, 0f, -146f, 25f, C(0xFFF8E2));
            // Üstünden geçen parıltı
            float t = shine % 1f;
            if (t < 0.35f)
            {
                float g = t / 0.35f, gx = -60f + 120f * g;
                d.Poly(C(0xFFFFFF, 0.5f * MathF.Sin(g * MathF.PI)), gx - 9f, -190f, gx + 9f, -190f, gx * 0.55f + 3f, -96f, gx * 0.55f - 8f, -96f);
            }
            d.Restore();
        }

        private static float[] Bowl(float _) => new[] { -66f, -198f, 66f, -198f, 63f, -160f, 54f, -128f, 38f, -100f, 14f, -80f, 0f, -76f, -14f, -80f, -38f, -100f, -54f, -128f, -63f, -160f };

        /// <summary>Dolgun beş köşeli yıldız.</summary>
        public static void Star5(MiniDraw d, float x, float y, float r, uint c)
        {
            var xy = new float[20];
            for (int i = 0; i < 10; i++)
            {
                float a = -MathF.PI / 2f + i * MathF.PI / 5f, q = i % 2 == 0 ? r : r * 0.45f;
                xy[i * 2] = x + MathF.Cos(a) * q;
                xy[i * 2 + 1] = y + MathF.Sin(a) * q;
            }
            d.Poly(c, xy);
        }

        /// <summary>Kurdeleli madalya; (x,y) madalyanın ortası.</summary>
        public static void Medal(MiniDraw d, float x, float y, float s, int place)
        {
            int k = Math.Max(0, Math.Min(2, place - 1));
            d.Save();
            d.Translate(x, y);
            d.Scale(s, s);
            d.Poly(C(0xC8372D), -34f, -96f, -10f, -96f, 10f, -24f, -12f, -24f);
            d.Poly(C(0x9C241D), 34f, -96f, 10f, -96f, -10f, -24f, 12f, -24f);
            d.Disc(0f, 0f, 40f, C(Metal[k, 1]));
            d.Disc(0f, 0f, 33f, C(Metal[k, 0]));
            d.Arc(0f, 0f, 27f, 4f, MathF.PI * 1.05f, MathF.PI * 1.55f, C(Metal[k, 2]), true);
            d.Text(place.ToString(), 0f, 1f, 40, C(0xFFFFFF));
            d.Restore();
        }

        /// <summary>Sahne tavanı: makas kiriş ve spotlar.</summary>
        public static void Truss(MiniDraw d, float y, params float[] lamps)
        {
            d.Rect(-560f, y, 1120f, 40f, C(0x17181D));
            for (int i = 0; i < 19; i++) d.Zig(5f, C(0x4A505C), -560f + i * 60f, y + 2f, -530f + i * 60f, y + 38f, -500f + i * 60f, y + 2f);
            foreach (float x in lamps)
            {
                d.Box(x - 24f, y + 34f, 48f, 50f, 9f, C(0x23252B));
                d.Box(x - 22f, y + 76f, 44f, 13f, 6f, C(0xFFE7A6));
                d.Glow(x, y + 84f, 6f, 60f, C(0xFFE7A6, 0.5f));
            }
        }

        /// <summary>Tavandan aşağı inen ışık huzmesi.</summary>
        public static void Beam(MiniDraw d, float x, float y, float tx, float ty, float w, float alpha) =>
            d.Poly(C(0xFFF3C8, alpha), x - 20f, y, x + 20f, y, tx + w, ty, tx - w, ty);

        /// <summary>İki ucundan asılı, sarkan üçgen flamalar.</summary>
        public static void Bunting(MiniDraw d, float x0, float y0, float x1, float y1, float sag, int n, float sway)
        {
            float Px(float t) => x0 + (x1 - x0) * t;
            float Py(float t) => y0 + (y1 - y0) * t + MathF.Sin(t * MathF.PI) * sag;
            for (int i = 0; i < 12; i++) d.Zig(4f, C(0x2B2F38), Px(i / 12f), Py(i / 12f), Px((i + 1) / 12f), Py((i + 1) / 12f));
            for (int i = 0; i < n; i++)
            {
                float t = (i + 0.5f) / n, x = Px(t), y = Py(t), w = MathF.Abs(x1 - x0) / n * 0.38f, q = MathF.Sin(sway + i) * 4f;
                d.Poly(C(Flags[i % Flags.Length]), x - w, y, x + w, y, x + q, y + w * 2.1f);
            }
        }

        private static readonly int[] Flags = { 0xE8475A, 0xF4C04C, 0x5AA7D0, 0x7DB36A, 0xFFF4DC };
    }
}
