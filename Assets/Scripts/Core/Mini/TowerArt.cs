using System;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Saat kulesinin çizimi: Art/Kule'deki parçalar (kaide, katlar, saat katı, kadran, çatı) üst üste dizilir, süslemeler
    /// seçilen tonla, gövde seçilen renkle boyanır; cephe katmanı (begonvil, flama, ışık, çiçek) en üste gelir. Gece pencereler,
    /// fenerler, projektörler ve kadran yanar. Başlangıç noktası kulenin dibinin ortası, y aşağı; ölçüler çizimin birimi (tower-art.js).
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
            /// <summary>Projektörlerin gücü (0-1): kule seçilen gece ışığının rengine boyanır.</summary>
            public float Flood;
            /// <summary>Yalnız boyansın, hüzme ve lamba çizilmesin (haritadaki küçük kule).</summary>
            public bool NoBeams;
            /// <summary>Çanın sallanma açısı.</summary>
            public float Bell;
            public float Clock;
            /// <summary>LiftFrom'dan sonraki parçalar bu kadar havada (tasarımda parça değişince yerine iner).</summary>
            public float Lift;
            public int LiftFrom;

            public static Look Day(int[] choice, float hour, float minute) => new Look { Hour = hour, Minute = minute, Built = Steps(choice), Tint = 0xFFFFFF };
        }

        public const float BaseUp = 264f, FloorUp = 180f, HouseUp = 418f, RoofUp = 356f, DialUp = 260f, DialRadius = 98f, BalconyUp = 48f;

        /// <summary>Süslemelerin tonları: bronz, altın yaldız, bakır yeşili.</summary>
        public static readonly int[] Tones = { 0xE0A46C, 0xFFD65C, 0x8FE0C0 };

        /// <summary>Gövdenin boyası; 0 malzemenin kendi rengi.</summary>
        public static readonly int[] Paints = { 0xFFFFFF, 0xF4B9AC, 0xA9CDE6, 0xF6D489, 0xCDBDEB };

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
            return part == TowerPart.Boy ? 1 : part == TowerPart.Cati ? n + 3 : part == TowerPart.Kadran ? n + 2 : part == TowerPart.Govde || part == TowerPart.Renk || part == TowerPart.Cephe ? 0 : n + 1;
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

        /// <summary>Projektörün rengi; at: kulenin neresi (0 dip, 1 tepe).</summary>
        public static int FloodColor(int option, float at, float clock)
        {
            if (option == 1) return 0x7CC4FF;
            if (option == 2) return at < 0.5f ? Mix(0xFFB04A, 0xFF6A7A, at * 2f) : Mix(0xFF6A7A, 0x9A6CFF, at * 2f - 1f);
            if (option != 3) return 0xFFE6BC;
            float h = ((clock * 0.09f + at * 0.55f) % 1f + 1f) % 1f * 6f;
            int i = (int)h;
            var wheel = new[] { 0xFF6A6A, 0xFFD25A, 0x7CF08A, 0x6AE0FF, 0x8C8CFF, 0xFF7AE0 };
            return Mix(wheel[i % 6], wheel[(i + 1) % 6], h - i);
        }

        /// <summary>Yerden vuran projektörler: kulenin arkasında iki ışık hüzmesi, dibinde iki lamba.</summary>
        private static void Beams(MiniDraw d, int[] choice, in Look look)
        {
            int o = Of(choice, TowerPart.Isik);
            float h = Height(choice) + 260f;
            for (int s = -1; s <= 1; s += 2)
            {
                float a = s * (0.13f + (o == 3 ? 0.07f * MathF.Sin(look.Clock * 0.8f + s) : 0f));
                int low = FloodColor(o, 0f, look.Clock + s), high = FloodColor(o, 1f, look.Clock + s);
                for (int k = 0; k < 2; k++)
                {
                    float w = k == 0 ? 190f : 96f;
                    d.Save();
                    d.Translate(s * 236f, -6f);
                    d.Rotate(a);
                    d.Rect(-w / 2f, -h, w, h, MiniDraw.Rgb(high, 0f), MiniDraw.Rgb(low, (o == 0 ? 0.10f : 0.2f) * look.Flood));
                    d.Restore();
                }
                d.Glow(s * 236f, -14f, 10f, 90f, MiniDraw.Rgb(low, 0.7f * look.Flood));
            }
        }

        public static void Draw(MiniDraw d, int[] choice, in Look look)
        {
            int n = Floors(choice);
            if (look.Flood > 0f && look.Built > 0 && !look.NoBeams) Beams(d, choice, look);
            for (int k = 0; k < look.Built; k++)
            {
                if (k == n + 2) continue; // kadran saat katıyla çizilir
                Step(d, choice, k, StepY(choice, k) - (k >= look.LiftFrom ? look.Lift : 0f), look);
            }
            if (look.Flood > 0f && look.Built > 0 && !look.NoBeams)
                for (int s = -1; s <= 1; s += 2)
                {
                    d.Box(s * 236f - 22f, -20f, 44f, 22f, 6f, MiniDraw.Rgb(0x1E2428));
                    d.Box(s * 236f - 17f, -25f, 34f, 12f, 5f, MiniDraw.Rgb(Mix(0x3A4248, FloodColor(Of(choice, TowerPart.Isik), 0f, look.Clock + s), look.Flood)));
                }
        }

        /// <summary>Tek parça; y tabanı (kadranda ortası).</summary>
        public static void Step(MiniDraw d, int[] choice, int k, float y, in Look at)
        {
            var look = at;
            int m = Of(choice, TowerPart.Govde), n = Floors(choice), light = Of(choice, TowerPart.Isik), front = Of(choice, TowerPart.Cephe);
            if (look.Flood > 0f) look.Tint = Mix(look.Tint, FloodColor(light, (float)k / (n + 3), look.Clock), (light == 0 ? 0.42f : 0.82f) * look.Flood);
            string b = Body(choice);
            uint tint = Tint(Paints[Of(choice, TowerPart.Renk)], look.Tint), day = Tint(look.Tint), tone = Tint(Tones[Of(choice, TowerPart.Susleme)], look.Tint);
            float lit = Unit(look.Lights - k);
            if (k == 0)
            {
                Put(d, b + "_base", y, 460f, 280f, tint);
                Put(d, "t_base", y, 460f, 280f, tone);
                Front(d, front, 0, 0, y, look, day);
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
                Put(d, b + "_floor", y, 300f, 180f, tint);
                Put(d, "t_floor", y, 300f, 180f, tone);
                Front(d, front, 1, k, y, look, day);
                if (lit <= 0f) return;
                if (m == 1) for (int s = -1; s <= 1; s += 2) Window(d, s * 24f, y - 32f, 30f, 88f, lit);
                else if (m == 3) d.Glow(0f, y - 88f, 20f, 128f, MiniDraw.Rgb(0xFFD98A, 0.62f * lit));
                else Window(d, 0f, y - 32f, m == 0 ? 52f : 50f, m == 0 ? 92f : 80f, lit);
            }
            else if (k == n + 1) House(d, choice, y, look, tint, tone, lit);
            else if (k == n + 2) Dial(d, choice, 0f, y, DialRadius, look.Hour, look.Minute, look.Tint);
            else Roof(d, choice, y, look, day, tone, lit);
        }

        /// <summary>Gövde çizimi: boyanınca tuğlanın kireçli hâli kullanılır (kırmızı üstüne renk tutmaz).</summary>
        public static string Body(int[] choice)
        {
            int m = Of(choice, TowerPart.Govde);
            return m == 1 && Of(choice, TowerPart.Renk) > 0 ? "b4" : "b" + m;
        }

        /// <summary>Cephe katmanı. piece: 0 kaide, 1 kat, 2 saat katı; k: kaçıncı kat (sarmaşık bir sağdan bir soldan tırmanır).</summary>
        public static void Front(MiniDraw d, int option, int piece, int k, float y, in Look look, uint tint)
        {
            if (option == 0) return;
            float w = piece == 0 ? 460f : piece == 1 ? 300f : 420f, h = piece == 0 ? 280f : piece == 1 ? 180f : 430f;
            if (option != 3)
            {
                bool flip = option == 1 && piece == 1 && k % 2 == 0;
                d.Part("Kule/c" + option + (piece == 0 ? "_base" : piece == 1 ? "_floor" : "_house"), flip ? 1f : 0f, 0f, flip ? 0f : 1f, 1f, -w / 2f, y - h, w, h, tint);
                return;
            }
            // Işık zinciri: sarkan kablo ve renkli ampuller
            float half = piece == 0 ? 186f : piece == 1 ? 122f : 172f, top = y - (piece == 0 ? 236f : piece == 1 ? 164f : 34f), on = Unit(look.Lights - k);
            int swags = piece == 1 ? 2 : 3;
            for (int s = 0; s < swags; s++)
            {
                float x0 = -half + 2f * half * s / swags, x1 = x0 + 2f * half / swags, sag = piece == 1 ? 26f : 22f, px = x0, py = top;
                for (int i = 1; i <= 8; i++)
                {
                    float t = i / 8f, x = x0 + (x1 - x0) * t, q = top + sag * 4f * t * (1f - t);
                    d.Zig(2.5f, MiniDraw.Rgb(0x2A2018, 0.85f), px, py, x, q);
                    px = x;
                    py = q;
                }
                for (int i = 0; i < 5; i++)
                {
                    float t = (i + 0.5f) / 5f, x = x0 + (x1 - x0) * t, q = top + sag * 4f * t * (1f - t) + 7f;
                    int c = Bulbs[(i + s * 2 + k) % Bulbs.Length];
                    float blink = on * (0.65f + 0.35f * MathF.Sin(look.Clock * 3f + i * 1.7f + s + k));
                    if (on > 0f) d.Glow(x, q, 3f, 26f, MiniDraw.Rgb(c, 0.75f * blink));
                    d.Disc(x, q, 5.5f, MiniDraw.Rgb(Mix(Mix(0x5A5248, c, 0.72f), Mix(c, 0xFFFFFF, 0.55f), blink)));
                }
            }
        }

        private static readonly int[] Bulbs = { 0xFF5A4A, 0xFFD24A, 0x5AC8FF, 0x7CE07A, 0xFF8AC8 };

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
            int front = Of(choice, TowerPart.Cephe);
            uint day = Tint(look.Tint);
            Put(d, Body(choice) + "_house", y, 420f, 430f, tint);
            if (front == 2) Front(d, front, 2, HouseStep(choice), y, look, day); // flamalar kadranın arkasında kalır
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
            if (lit > 0f) for (int s = -1; s <= 1; s += 2) Window(d, s * 96f, y - BalconyUp, 42f, 78f, lit);
            Put(d, "t_house", y, 420f, 430f, tone);
            if (front != 2) Front(d, front, 2, HouseStep(choice), y, look, day);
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
