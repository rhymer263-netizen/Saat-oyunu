using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Kulenin meydanı: saate göre değişen gökyüzü, Boğaz ve köprü, evler, fenerler ve gezinen insanlar. Garden seçilen meydan
    /// düzenidir (TowerPart.Meydan): süs havuzu, lale bahçesi, eski tramvay, çınar altı.
    /// </summary>
    public sealed class TowerSquare
    {
        private const float Foot = 500f; // çizimde kulenin oturduğu yer

        private sealed class Walker { public float X, Speed, Size, Phase, Y; public int Cloth, Skin, Hair, Color; public bool Balloon; }
        private readonly List<Walker> _people = new List<Walker>();
        private readonly float[] _birds;

        private static readonly int[] Clothes = { 0xC8553D, 0x3E6FA3, 0x4F8F6A, 0xE0A93B, 0x7C5BA6, 0xD37FA0, 0x4A4F5C, 0xE8E2D4 };
        private static readonly int[] Skins = { 0xF2C9A1, 0xDDA77B, 0xB57D53, 0x8A5A38 };
        private static readonly int[] Hairs = { 0x2A1D15, 0x5A3A22, 0x8C6A44, 0xB9B4AC };
        private static readonly int[] Balloons = { 0xD23A36, 0xE8B830, 0x4E8AC8, 0x3FA563, 0xD37FA0 };

        // Günün renkleri: saat, göğün üstü, ufuk, çizimlerin tonu, ışıklar
        private static readonly float[] Times = { 0f, 5.2f, 6.6f, 8.4f, 16.8f, 18.9f, 20.4f, 24f };
        private static readonly int[] Tops = { 0x0D1734, 0x0D1734, 0x6A8BC0, 0x5FAEE2, 0x5FAEE2, 0x4A5C98, 0x0F1A3A, 0x0D1734 };
        private static readonly int[] Lows = { 0x2F4274, 0x2F4274, 0xF7C8A0, 0xDFF2F9, 0xDFF2F9, 0xF79A6A, 0x3A4C80, 0x2F4274 };
        private static readonly int[] Tints = { 0x5E6A9C, 0x5E6A9C, 0xEBD0C4, 0xFFFFFF, 0xFFFFFF, 0xDDAFA2, 0x646FA2, 0x5E6A9C };
        private static readonly float[] Nights = { 1f, 1f, 0.3f, 0f, 0f, 0.75f, 1f, 1f };

        private int _skyTop, _skyLow;
        /// <summary>Çizimlerin tonu ve ışıkların gücü (0 gündüz, 1 gece).</summary>
        public int Tint { get; private set; } = 0xFFFFFF;
        public float Night { get; private set; }
        public int SkyTop => _skyTop;
        /// <summary>TowerPart.Meydan seçeneği.</summary>
        public int Garden;
        private float _tram = 3.6f;
        private const float TramEvery = 15f, TramCross = 8f, TramY = 108f;

        public TowerSquare(Random rng, int people)
        {
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            for (int i = 0; i < people; i++)
                _people.Add(new Walker
                {
                    X = R(-560f, 560f), Speed = R(18f, 46f) * (rng.Next(2) == 0 ? 1f : -1f), Size = R(0.82f, 1.08f), Phase = R(0f, 6f), Y = (i + 0.5f) / people,
                    Cloth = Clothes[rng.Next(Clothes.Length)], Skin = Skins[rng.Next(Skins.Length)], Hair = Hairs[rng.Next(Hairs.Length)],
                    Color = Balloons[rng.Next(Balloons.Length)], Balloon = rng.Next(6) == 0,
                });
            _birds = new float[20];
            for (int i = 0; i < _birds.Length; i++) _birds[i] = R(0f, 1f);
        }

        public void SetTime(float hour)
        {
            hour = (hour % 24f + 24f) % 24f;
            int i = 0;
            while (i < Times.Length - 2 && hour >= Times[i + 1]) i++;
            float t = (hour - Times[i]) / (Times[i + 1] - Times[i]);
            _skyTop = TowerArt.Mix(Tops[i], Tops[i + 1], t);
            _skyLow = TowerArt.Mix(Lows[i], Lows[i + 1], t);
            Tint = TowerArt.Mix(Tints[i], Tints[i + 1], t);
            Night = Nights[i] + (Nights[i + 1] - Nights[i]) * t;
            _hour = hour;
        }

        private float _hour;

        /// <summary>Tramvay hemen gelsin (seçilince beklemeden görünsün).</summary>
        public void CallTram() => _tram = 0f;

        public void Tick(float dt)
        {
            _tram = (_tram + dt) % TramEvery;
            foreach (var w in _people)
            {
                w.X += w.Speed * dt;
                w.Phase += dt * 7f;
                if (w.X > 570f) w.X = -570f;
                if (w.X < -570f) w.X = 570f;
            }
        }

        /// <summary>Kulenin arkasında kalan her şey. foot: kulenin dibinin yeri, top ve bottom sahnenin uçları.</summary>
        public void Draw(MiniDraw d, float foot, float top, float bottom, float clock, float lights = -1f)
        {
            if (lights < 0f) lights = Night;
            float y0 = foot - Foot, horizon = y0 + 430f;
            d.Rect(-512f, top, 1024f, horizon - top + 4f, MiniDraw.Rgb(_skyTop), MiniDraw.Rgb(_skyLow));
            if (Night > 0.4f)
                for (int i = 0; i < 34; i++)
                    d.Disc(-490f + i * 197 % 980, top + 16f + i * 83 % MathF.Max(60f, (horizon - top) * 0.62f), 1.6f + i % 3 * 0.8f, MiniDraw.Rgb(0xFFFFFF, (Night - 0.4f) * (0.9f + 0.5f * MathF.Sin(clock * 2f + i))));
            // Güneş doğudan batıya; gece yerine ay
            if (_hour > 5.6f && _hour < 19.6f)
            {
                float t = (_hour - 5.6f) / 14f, x = -430f + 860f * t, y = horizon - 90f - MathF.Sin(t * MathF.PI) * (horizon - top) * 0.62f;
                d.Glow(x, y, 40f, 190f, MiniDraw.Rgb(0xFFF1C0, 0.75f));
                d.Disc(x, y, 40f, MiniDraw.Rgb(0xFFF8DC));
            }
            else
            {
                float x = 300f, y = top + (horizon - top) * 0.24f;
                d.Glow(x, y, 36f, 150f, MiniDraw.Rgb(0xDCE6FF, 0.3f));
                d.Disc(x, y, 38f, MiniDraw.Rgb(0xF6F2DC));
                d.Disc(x + 16f, y - 9f, 32f, MiniDraw.Rgb(TowerArt.Mix(_skyTop, _skyLow, 0.24f)));
            }
            uint tint = MiniDraw.Rgb(Tint);
            for (int i = 0; i < 4; i++)
            {
                float x = (i * 370f + clock * (7f + i * 2f)) % 1360f - 680f, y = top + (horizon - top) * (0.1f + 0.13f * (i * 2 % 4)), s = 0.8f + 0.14f * i;
                float w = (i % 2 == 0 ? 210f : 280f) * s;
                d.Img("Kule/cloud" + i % 2, x, y, w, 116f * s, 0f, 0.92f - 0.6f * Night, 0.5f, 0.5f, 1f, 1f, MiniDraw.Rgb(TowerArt.Mix(Tint, _skyLow, 0.25f)));
            }
            for (int i = 0; i < 5; i++)
            {
                float x = (_birds[i * 4] * 1200f + clock * (26f + 30f * _birds[i * 4 + 1])) % 1200f - 600f, y = top + (horizon - top) * (0.1f + 0.5f * _birds[i * 4 + 2]);
                float f = MathF.Sin(clock * 7f + i * 2f) * 8f;
                uint c = MiniDraw.Rgb(TowerArt.Mix(0xFFFFFF, Tint, 0.5f), 0.95f);
                d.Zig(4f, c, x - 17f, y - f, x, y);
                d.Zig(4f, c, x, y, x + 17f, y - f);
            }
            d.Part("Kule/far", 0f, 0f, 1f, 1f, -510f, y0 + 100f, 1020f, 420f, MiniDraw.Rgb(TowerArt.Mix(Tint, _skyLow, 0.3f)));
            d.Part("Kule/square", 0f, 0f, 1f, 1f, -510f, y0, 1020f, 900f, tint);
            if (bottom > y0 + 896f) d.Rect(-512f, y0 + 896f, 1024f, bottom - y0 - 896f, Shade(0xB8A67F));
            if (lights > 0f) d.Img("Kule/lights", -510f, y0, 1020f, 900f, 0f, lights, 0f, 0f);
            // Kulenin gölgesi
            d.Save();
            d.Translate(0f, foot - 6f);
            d.Scale(1f, 0.16f);
            d.Glow(0f, 0f, 170f, 290f, MiniDraw.Rgb(0x1A1208, 0.4f));
            d.Restore();
            if (Garden == 4) for (int s = -1; s <= 1; s += 2) Item(d, "plane", s * 392f, foot + 30f, 380f, 460f, 446f, 0.96f, s);
            if (Garden == 3)
                for (int i = 0; i < 2; i++)
                {
                    d.Rect(-512f, foot + TramY - 12f + i * 13f, 1024f, 5f, Shade(0x5A5348));
                    d.Rect(-512f, foot + TramY - 13f + i * 13f, 1024f, 2f, Shade(0xD8DEE2));
                }
        }

        /// <summary>Meydanın süsü: (x, y) dibinin ortası; w x h çizimin boyu, bottom çizimde dibi, side -1 aynalar.</summary>
        private void Item(MiniDraw d, string art, float x, float y, float w, float h, float bottom, float s, int side)
        {
            uint tint = MiniDraw.Rgb(TowerArt.Mix(Tint, 0xFFE6BC, 0.3f * Night));
            d.Part("Kule/" + art, side < 0 ? 0f : 1f, 0f, side < 0 ? 1f : 0f, 1f, x - w * s / 2f, y - bottom * s, w * s, h * s, tint);
        }

        /// <summary>Kulenin önü: gezinenler ve meydanın süsleri (uzaktakiler önce).</summary>
        public void Front(MiniDraw d, float foot, float clock)
        {
            float line = Garden == 3 ? TramY : 78f;
            Walk(d, foot, -1f, line);
            if (Garden == 1) for (int s = -1; s <= 1; s += 2) Fountain(d, s * 344f, foot + 72f, 0.9f, clock + s);
            if (Garden == 2)
                for (int s = -1; s <= 1; s += 2)
                {
                    Item(d, "tulips", s * 344f, foot + 60f, 380f, 130f, 122f, 0.86f, s);
                    Item(d, "tulips", s * 300f, foot + 196f, 380f, 130f, 122f, 1.05f, -s);
                }
            if (Garden == 3) Tram(d, foot);
            if (Garden == 4) for (int s = -1; s <= 1; s += 2) Item(d, "tea", s * 344f, foot + 92f, 260f, 150f, 142f, 0.94f, s);
            Walk(d, foot, line, 1e9f);
        }

        private void Tram(MiniDraw d, float foot)
        {
            float t = _tram / TramCross;
            if (t >= 1f) return;
            float x = -780f + 1560f * t, y = foot + TramY + MathF.Sin(_tram * 13f) * 0.8f;
            Item(d, "tram", x, y, 460f, 230f, 222f, 1f, -1);
            if (Night < 0.2f) return;
            for (int i = 0; i < 6; i++) d.Box(x - 230f + 95f + i * 47f, y - 149f, 32f, 26f, 4f, MiniDraw.Rgb(0xFFDB8C, 0.55f * Night));
            d.Glow(x, y - 120f, 60f, 230f, MiniDraw.Rgb(0xFFC45A, 0.28f * Night));
            d.Glow(x + 212f, y - 62f, 6f, 90f, MiniDraw.Rgb(0xFFF0BE, 0.8f * Night));
        }

        /// <summary>Fıskiye: su ağızdan yükselir, üst çanağa ve havuza dökülür.</summary>
        private void Fountain(MiniDraw d, float x, float y, float s, float clock)
        {
            Item(d, "fountain", x, y, 340f, 230f, 222f, s, -1);
            float mouth = y - 166f * s, pool = y - 68f * s;
            int water = TowerArt.Mix(0xDDF4FF, 0x9CC4FF, Night * 0.6f);
            if (Night > 0.2f) d.Glow(x, mouth, 14f, 120f, MiniDraw.Rgb(0x7CC4FF, 0.45f * Night));
            for (int i = 0; i < 26; i++)
            {
                float t = (clock * 0.85f + i * 0.0385f * 7f) % 1f, side = (i % 2 == 0 ? 1f : -1f) * (0.35f + i * 5 % 13 / 13f * 0.65f);
                float px = x + side * 108f * s * t, py = mouth - 96f * s * 4f * t * (1f - t) * (1f - 0.35f * MathF.Abs(side)) + (pool - mouth) * t * t;
                d.Disc(px, py, (4.6f - 1.6f * t) * s, MiniDraw.Rgb(water, 0.85f * (1f - t * t * 0.6f)));
            }
            for (int i = 0; i < 4; i++)
            {
                float t = (clock * 0.7f + i * 0.25f) % 1f;
                d.Save();
                d.Translate(x + (i % 2 == 0 ? 1f : -1f) * (58f + i * 12f) * s, pool + 2f);
                d.Scale(1f, 0.26f);
                d.Ring(0f, 0f, 8f + 26f * t, 8f + 26f * t, 4f, MiniDraw.Rgb(0xFFFFFF, 0.6f * (1f - t)));
                d.Restore();
            }
        }

        private void Walk(MiniDraw d, float foot, float from, float to)
        {
            foreach (var w in _people)
            {
                float deep = 34f + w.Y * 210f;
                if (deep < from || deep >= to) continue;
                float y = foot + deep, s = w.Size * (0.9f + w.Y * 0.62f), leg = MathF.Sin(w.Phase) * 9f;
                Person(d, w.X, y - MathF.Abs(MathF.Sin(w.Phase)) * 4f, s, w.Cloth, w.Skin, w.Hair, w.Speed > 0f ? 1f : -1f, leg, false, false);
                if (!w.Balloon) continue;
                float bx = w.X + s * (30f + MathF.Sin(w.Phase * 0.15f) * 4f);
                d.Zig(2f, MiniDraw.Rgb(0x6A6258), w.X + s * 22f, y - s * 60f, bx, y - s * 150f);
                d.Disc(bx, y - s * 172f, 23f * s, Shade(w.Color));
                d.Disc(bx - 7f * s, y - s * 180f, 6f * s, MiniDraw.Rgb(0xFFFFFF, 0.5f));
            }
        }

        private uint Shade(int c) => MiniDraw.Rgb(Multiply(c, Tint));

        private static int Multiply(int a, int b) =>
            (a >> 16 & 255) * (b >> 16 & 255) / 255 << 16 | (a >> 8 & 255) * (b >> 8 & 255) / 255 << 8 | (a & 255) * (b & 255) / 255;

        /// <summary>Küçük insan: (x,y) ayaklarının altı. helmet: sarı baretli işçi; cheer: kolları havada.</summary>
        public void Person(MiniDraw d, float x, float y, float s, int cloth, int skin, int hair, float face, float leg, bool cheer, bool helmet)
        {
            d.Save();
            d.Translate(x, y);
            d.Scale(s, s);
            d.Disc(0f, 2f, 19f, MiniDraw.Rgb(0x000000, 0.14f));
            uint pants = Shade(0x3A3530), top = Shade(cloth), sk = Shade(skin);
            d.Zig(10f, pants, -6f, -34f, -6f - leg, 0f);
            d.Zig(10f, pants, 6f, -34f, 6f + leg, 0f);
            d.Zig(8f, top, -15f, -72f, cheer ? -26f : -20f - leg * 0.5f, cheer ? -108f : -46f);
            d.Zig(8f, top, 15f, -72f, cheer ? 26f : 20f + leg * 0.5f, cheer ? -108f : -46f);
            d.Box(-17f, -84f, 34f, 54f, 13f, top);
            d.Disc(0f, -100f, 15f, sk);
            d.Disc(-face * 2f, -105f, 15.5f, Shade(hair));
            d.Disc(face * 4f, -97f, 11f, sk);
            if (helmet)
            {
                d.Box(-17f, -120f, 34f, 17f, 8f, Shade(0xF2C443));
                d.Rect(-20f, -107f, 40f, 5f, Shade(0xD69B22));
            }
            d.Restore();
        }
    }
}
