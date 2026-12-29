using System;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Saat kulesinin çizimi: Art/Kule'deki parçalar (kaide, katlar, saat katı, kadran, çatı) üst üste dizilir, süslemeler
    /// seçilen tonla boyanır. Gece pencereler, fenerler ve kadran yanar; saat başı figürler balkonda bir kapıdan çıkıp
    /// ötekine girer. Başlangıç noktası kulenin dibinin ortası, y aşağı; ölçüler çizimin birimi (tower-art.js).
    /// </summary>
    public static class TowerArt
    {
        /// <summary>Kulenin o andaki hâli.</summary>
        public struct Look
        {
            public float Hour, Minute;
            /// <summary>Konmuş parça sayısı (Steps: hepsi). Sırası: kaide, katlar, saat katı, kadran, çatı.</summary>
            public int Built;
            /// <summary>Günün ışığı: çizimler bu renkle çarpılır.</summary>
            public int Tint;
            /// <summary>Kaç parçanın ışığı yandı (alttan üste, kesirli olabilir).</summary>
            public float Lights;
            /// <summary>Çanın sallanma açısı.</summary>
            public float Bell;
            /// <summary>Figürlerin yolu 0-1; eksiyse kapalı.</summary>
            public float Show;
            public float Clock;
            /// <summary>LiftFrom'dan sonraki parçalar bu kadar havada (tasarımda parça değişince yerine iner).</summary>
            public float Lift;
            public int LiftFrom;

            public static Look Day(int[] choice, float hour, float minute) => new Look { Hour = hour, Minute = minute, Built = Steps(choice), Tint = 0xFFFFFF, Show = -1f };
        }

        public const float BaseUp = 264f, FloorUp = 180f, HouseUp = 418f, RoofUp = 356f, DialUp = 260f, DialRadius = 98f, BalconyUp = 48f;

        /// <summary>Süslemelerin tonları: bronz, altın yaldız, bakır yeşili.</summary>
        public static readonly int[] Tones = { 0xE0A46C, 0xFFD65C, 0x8FE0C0 };

        private static readonly string[][] FigureNames =
        {
            new[] { "kedi", "balik" }, new[] { "simitci", "marti" }, new[] { "cayci", "balikci" }, new[] { "davulcu", "trompetci", "zilci" },
        };

        private static readonly int[] HandColors = { 0x2B2620, 0xF2CF72, 0x17355E, 0x4A2E10 };

        private static int Of(int[] choice, TowerPart part) => choice[(int)part];

        public static int Floors(int[] choice) => Of(choice, TowerPart.Boy) + 1;
        public static int Steps(int[] choice) => Floors(choice) + 4;
        public static int HouseStep(int[] choice) => Floors(choice) + 1;
        public static float Height(int[] choice) => BaseUp + FloorUp * Floors(choice) + HouseUp + RoofUp;

        /// <summary>k. parçanın tabanı (yukarısı eksi). Kadranınki ortasıdır.</summary>
        public static float StepY(int[] choice, int k)
        {
            int n = Floors(choice);
            if (k == 0) return 0f;
            if (k <= n) return -BaseUp - FloorUp * (k - 1);
            float house = -BaseUp - FloorUp * n;
            return k == n + 1 ? house : k == n + 2 ? house - DialUp : house - HouseUp;
        }

        /// <summary>Bölümün kulede başladığı parça.</summary>
        public static int StepOf(int[] choice, TowerPart part)
        {
            int n = Floors(choice);
            return part == TowerPart.Boy ? 1 : part == TowerPart.Cati ? n + 3 : part == TowerPart.Kadran ? n + 2 : part == TowerPart.Govde ? 0 : n + 1;
        }

        // ------------------------------------------------------------------

        private static uint Tint(int a, int b = 0xFFFFFF)
        {
            int r = (a >> 16 & 255) * (b >> 16 & 255) / 255, g = (a >> 8 & 255) * (b >> 8 & 255) / 255, l = (a & 255) * (b & 255) / 255;
            return MiniDraw.Rgb(r << 16 | g << 8 | l);
        }

        public static int Mix(int a, int b, float t)
        {
            t = t < 0f ? 0f : t > 1f ? 1f : t;
            int r = (int)((a >> 16 & 255) + ((b >> 16 & 255) - (a >> 16 & 255)) * t), g = (int)((a >> 8 & 255) + ((b >> 8 & 255) - (a >> 8 & 255)) * t);
            int l = (int)((a & 255) + ((b & 255) - (a & 255)) * t);
            return r << 16 | g << 8 | l;
        }

        private static float Unit(float v) => v < 0f ? 0f : v > 1f ? 1f : v;

        /// <summary>Alt ortası (0, y) olan resim.</summary>
        private static void Put(MiniDraw d, string art, float y, float w, float h, uint tint) => d.Part("Kule/" + art, 0f, 0f, 1f, 1f, -w / 2f, y - h, w, h, tint);

        public static void Draw(MiniDraw d, int[] choice, in Look look)
        {
            int n = Floors(choice);
            for (int k = 0; k < look.Built; k++)
            {
                if (k == n + 2) continue; // kadran saat katıyla çizilir
                Step(d, choice, k, StepY(choice, k) - (k >= look.LiftFrom ? look.Lift : 0f), look);
            }
        }

        /// <summary>Tek parça; y tabanı (kadranda ortası).</summary>
        public static void Step(MiniDraw d, int[] choice, int k, float y, in Look look)
        {
            int m = Of(choice, TowerPart.Govde), n = Floors(choice);
            uint tint = Tint(look.Tint), tone = Tint(Tones[Of(choice, TowerPart.Susleme)], look.Tint);
            float lit = Unit(look.Lights - k);
            if (k == 0)
            {
                Put(d, "b" + m + "_base", y, 460f, 280f, tint);
                Put(d, "t_base", y, 460f, 280f, tone);
                if (lit <= 0f) return;
                if (m == 1) for (int s = -1; s <= 1; s += 2) Window(d, s * 130f, y - 86f, 30f, 70f, lit);
                if (m == 3) d.Box(-50f, y - 164f, 100f, 116f, 2f, MiniDraw.Rgb(0xFFE6A8, 0.7f * lit));
                for (int s = -1; s <= 1; s += 2)
                {
                    d.Box(s * 82f - 7f, y - 142f, 14f, 24f, 2f, MiniDraw.Rgb(0xFFF0BE, lit));
                    d.Glow(s * 82f, y - 130f, 6f, 74f, MiniDraw.Rgb(0xFFC45A, 0.5f * lit));
                }
            }
            else if (k <= n)
            {
                Put(d, "b" + m + "_floor", y, 300f, 180f, tint);
                Put(d, "t_floor", y, 300f, 180f, tone);
                if (lit <= 0f) return;
                if (m == 1) for (int s = -1; s <= 1; s += 2) Window(d, s * 24f, y - 32f, 30f, 88f, lit);
                else if (m == 3) d.Glow(0f, y - 88f, 20f, 128f, MiniDraw.Rgb(0xFFD98A, 0.62f * lit));
                else Window(d, 0f, y - 32f, m == 0 ? 52f : 50f, m == 0 ? 92f : 80f, lit);
            }
            else if (k == n + 1) House(d, choice, y, look, tint, tone, lit);
            else if (k == n + 2) Dial(d, choice, 0f, y, DialRadius, look.Hour, look.Minute, look.Tint);
            else Roof(d, choice, y, look, tint, tone, lit);
        }

        /// <summary>Yanan pencere: tepesi yuvarlak, çevresine ışığı vurur.</summary>
        private static void Window(MiniDraw d, float x, float y, float w, float h, float lit)
        {
            d.Box(x - w / 2f, y - h, w, h, w / 2f, MiniDraw.Rgb(0xFFDB8C, 0.92f * lit));
            d.Rect(x - w / 2f, y - h * 0.5f, w, h * 0.5f, MiniDraw.Rgb(0xFFDB8C, 0.92f * lit));
            d.Rect(x - 1.5f, y - h * 0.94f, 3f, h * 0.94f, MiniDraw.Rgb(0x6B4A22, 0.7f * lit));
            d.Glow(x, y - h / 2f, w * 0.3f, h * 0.95f, MiniDraw.Rgb(0xFFB84A, 0.3f * lit));
        }

        private static void House(MiniDraw d, int[] choice, float y, in Look look, uint tint, uint tone, float lit)
        {
            Put(d, "b" + Of(choice, TowerPart.Govde) + "_house", y, 420f, 430f, tint);
            if (look.Built > HouseStep(choice) + 1)
            {
                float lift = HouseStep(choice) + 1 == look.LiftFrom ? look.Lift : 0f, on = Unit(look.Lights - HouseStep(choice) - 1);
                float dy = y - DialUp - lift;
                Dial(d, choice, 0f, dy, DialRadius, look.Hour, look.Minute, Mix(look.Tint, 0xFFFFFF, on * 0.92f));
                if (on > 0f)
                {
                    int warm = Of(choice, TowerPart.Kadran) == 3 ? 0xFFD67A : 0xFFE9BE;
                    d.Glow(0f, dy, DialRadius * 0.2f, DialRadius * 0.98f, MiniDraw.Rgb(warm, (Of(choice, TowerPart.Kadran) == 3 ? 0.42f : 0.16f) * on));
                    d.Glow(0f, dy, DialRadius, DialRadius * 2.1f, MiniDraw.Rgb(warm, 0.34f * on));
                }
            }
            if (lit > 0f) for (int s = -1; s <= 1; s += 2) d.Glow(s * 96f, y - 78f, 8f, 60f, MiniDraw.Rgb(0xFFB84A, 0.75f * lit));
            Put(d, "t_house", y, 420f, 430f, tone);
            if (look.Show >= 0f) Figures(d, choice, y, look, lit);
        }

        /// <summary>Figürler: sol kapıdan çıkar, korkuluğun üstündeki raydan geçer, sağ kapıya girer.</summary>
        private static void Figures(MiniDraw d, int[] choice, float y, in Look look, float lit)
        {
            var names = FigureNames[Of(choice, TowerPart.Figur)];
            float gap = names.Length > 2 ? 0.36f : 0.42f, span = 1f + gap * (names.Length - 1);
            uint tint = Tint(Mix(look.Tint, 0xFFFFFF, lit * 0.85f));
            for (int i = 0; i < names.Length; i++)
            {
                float s = look.Show * span - gap * i;
                if (s <= 0f || s >= 1f) continue;
                float edge = Unit(MathF.Min(s, 1f - s) / 0.12f), size = 0.56f * (0.55f + 0.45f * edge), hop = MathF.Abs(MathF.Sin(look.Clock * 6f + i)) * 4f;
                d.Img("Kule/f_" + names[i], -96f + 192f * s, y - BalconyUp - 40f * edge - hop, 170f * size, 190f * size, MathF.Sin(look.Clock * 6f + i) * 0.06f, edge, 0.5f, 0.98f, 1f, 1f, tint);
            }
        }

        /// <summary>Seçilen figürler yan yana (tasarım kartı).</summary>
        public static void FigureRow(MiniDraw d, int option, float x, float y, float width)
        {
            var names = FigureNames[option];
            float step = width / names.Length, size = names.Length > 2 ? 0.62f : 0.72f;
            for (int i = 0; i < names.Length; i++) d.Img("Kule/f_" + names[i], x - width / 2f + step * (i + 0.5f), y, 170f * size, 190f * size, 0f, 1f, 0.5f, 1f);
        }

        /// <summary>Kadran ve ibreler; r çizimdeki rakamlı yüzün yarıçapı.</summary>
        public static void Dial(MiniDraw d, int[] choice, float x, float y, float r, float hour, float minute, int tint = 0xFFFFFF)
        {
            int k = Of(choice, TowerPart.Kadran);
            float s = r * 760f / 372f;
            d.Part("Kule/dial" + k, 0f, 0f, 1f, 1f, x - s / 2f, y - s / 2f, s, s, Tint(tint));
            Hands(d, k, x, y, r, hour, minute, tint);
        }

        public static void Hands(MiniDraw d, int dial, float x, float y, float r, float hour, float minute, int tint = 0xFFFFFF)
        {
            uint c = Tint(HandColors[dial], tint), hub = Tint(Tones[1], tint);
            float q = r / 100f;
            for (int i = 0; i < 2; i++)
            {
                float a = i == 0 ? (hour % 12f) / 12f * MiniDraw.Tau : minute / 60f * MiniDraw.Tau;
                d.Save();
                d.Translate(x, y);
                d.Rotate(a);
                d.Scale(q, q);
                if (i == 0)
                {
                    // Akrep: yaprak uçlu
                    d.Poly(c, -4.5f, 14f, 4.5f, 14f, 3.6f, -40f, -3.6f, -40f);
                    d.Poly(c, -3.6f, -34f, 3.6f, -34f, 11f, -44f, 0f, -62f, -11f, -44f);
                }
                else d.Poly(c, -3.6f, 20f, 3.6f, 20f, 4.4f, -50f, 0f, -90f, -4.4f, -50f);
                d.Restore();
            }
            d.Disc(x, y, 9f * q, c);
            d.Disc(x, y, 5.4f * q, hub);
        }

        private static void Roof(MiniDraw d, int[] choice, float y, in Look look, uint tint, uint tone, float lit)
        {
            int k = Of(choice, TowerPart.Cati);
            if (k == 4 && lit > 0f)
            {
                // Fenerin dönen huzmesi
                float a = MathF.Sin(look.Clock * 0.9f);
                for (int s = -1; s <= 1; s += 2)
                {
                    float len = 620f * a * s, w = 90f * MathF.Abs(a) + 20f;
                    d.Poly(MiniDraw.Rgb(0xFFF1B8, 0.2f * lit), 0f, y - 112f, len, y - 112f - w, len, y - 84f + w, 0f, y - 84f);
                }
            }
            if (k == 3)
            {
                if (lit > 0f) d.Glow(0f, y - 100f, 30f, 128f, MiniDraw.Rgb(0xFFC45A, 0.6f * lit));
                d.Img("Kule/bell", 0f, y - 180f, 118f, 141f, look.Bell, 1f, 0.5f, 0.08f, 1f, 1f, Tint(Mix(look.Tint, 0xFFFFFF, lit * 0.8f)));
            }
            Put(d, "roof" + k, y, 420f, 390f, tint);
            Put(d, "t_roof" + k, y, 420f, 390f, tone);
            if (lit <= 0f) return;
            if (k == 0) for (int i = 0; i < 6; i++) Window(d, -122f + 244f * (i + 0.5f) / 6f, y - 6f, 20f, 46f, lit);
            else if (k == 1) Window(d, 0f, y - 60f, 22f, 30f, lit);
            else if (k == 2) for (int i = 0; i < 5; i++) Window(d, -116f + 232f * (i + 0.5f) / 5f, y - 6f, 20f, 38f, lit);
            else if (k == 4)
            {
                d.Glow(0f, y - 98f, 34f, 70f, MiniDraw.Rgb(0xFFF6D0, 0.95f * lit));
                d.Glow(0f, y - 98f, 20f, 210f, MiniDraw.Rgb(0xFFDE8E, 0.55f * lit));
            }
        }
    }
}
