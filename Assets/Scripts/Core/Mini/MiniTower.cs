using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Saat kulesinin durduğu meydan. Tasarımda canlı önizleme, inşaatta iskeleli hâli, açılışta kurdele kesme (makasla
    /// kurdeleyi boydan boya kes), sonra çalışan kule: gerçek saati gösterir, dokununca çalar.
    /// </summary>
    public sealed class MiniTower : MiniPlay
    {
        public enum Scene { Design, Build, Opening, Done }

        private readonly TowerState _t;
        private float _sway;       // çanın sallanması
        private float _swayLeft;
        private float _pop;        // seçim değişince küçük zıplama
        private float _cut;        // kurdelenin kesilen kısmı (0-1)
        private bool _cutting;
        private float _opened;     // açılıştan beri geçen süre
        private MiniVec _scissors;
        private float _confetti;
        private float _zoom = -1f;

        private sealed class Walker { public float X, Speed, Size, Phase, Y; public int Cloth, Skin, Hair, Balloons; public bool Balloon; }
        private readonly List<Walker> _people = new List<Walker>();
        private sealed class Bird { public float X, Y, V, Phase; }
        private readonly List<Bird> _birds = new List<Bird>();

        public Scene Mode;
        /// <summary>İnşaatın ne kadarı bitti (0-1).</summary>
        public float Build = 1f;
        /// <summary>Kadrandaki saat (ekran cihazın saatini verir).</summary>
        public float Hour = 10f, Minute = 9f;
        /// <summary>Çalışan kuleye dokunuldu.</summary>
        public Action Tapped;
        /// <summary>Açılışta kurdele kesildi mi?</summary>
        public bool Cut => _cut >= 1f;

        private static readonly int[] Clothes = { 0xC8553D, 0x3E6FA3, 0x4F8F6A, 0xE0A93B, 0x7C5BA6, 0xD37FA0, 0x4A4F5C, 0xE8E2D4 };
        private static readonly int[] Skins = { 0xF2C9A1, 0xDDA77B, 0xB57D53, 0x8A5A38 };
        private static readonly int[] Hairs = { 0x2A1D15, 0x5A3A22, 0x8C6A44, 0xB9B4AC };

        public MiniTower(TowerState tower, Scene mode, int seed) : base(seed)
        {
            _t = tower;
            Mode = mode;
            Limit = 1e9f;
            int n = mode == Scene.Opening ? 26 : 9;
            for (int i = 0; i < n; i++)
                _people.Add(new Walker
                {
                    X = mode == Scene.Opening ? -530f + 1060f * (i + Rand(0.2f, 0.8f)) / n : Rand(-560f, 560f), Speed = mode == Scene.Opening ? 0f : Rand(18f, 46f) * (Chance(0.5f) ? 1f : -1f), Size = Rand(0.82f, 1.1f),
                    Phase = Rand(0f, 6f), Y = Rand(0f, 1f), Cloth = Pick(Clothes), Skin = Pick(Skins), Hair = Pick(Hairs), Balloons = Pick(0xD23A36, 0xE8B830, 0x4E8AC8, 0x3FA563, 0xD37FA0), Balloon = Chance(mode == Scene.Opening ? 0.4f : 0.12f),
                });
            _people.Sort((a, b) => a.Y.CompareTo(b.Y));
            for (int i = 0; i < 5; i++) _birds.Add(new Bird { X = Rand(-560f, 560f), Y = Rand(0.08f, 0.4f), V = Rand(30f, 60f), Phase = Rand(0f, 6f) });
        }

        /// <summary>Bir bölüm değişti: kule hafifçe zıplar.</summary>
        public void Bump()
        {
            _pop = 1f;
            Play(MiniSfx.Pop, Rand(0.9f, 1.1f), 0.5f);
        }

        /// <summary>Çan sallansın (ses ekrandan).</summary>
        public void Ring(float seconds) => _swayLeft = Math.Max(_swayLeft, seconds);

        private float Ground => Height / 2f - Height * 0.17f;

        private float RibbonY => Ground + Height * 0.034f;

        protected override void Down(MiniVec p)
        {
            _scissors = p;
            if (Mode == Scene.Done && MathF.Abs(p.X) < 260f) Tapped?.Invoke();
            if (Mode == Scene.Opening && _cut < 1f && p.X < -260f + 760f * _cut + 120f && MathF.Abs(p.Y - RibbonY) < 150f) _cutting = true;
        }

        protected override void Move(MiniVec p, MiniVec d)
        {
            _scissors = p;
            if (!_cutting || _cut >= 1f) return;
            float to = Clamp01((p.X + 380f) / 760f);
            if (to <= _cut) return;
            if ((int)(to * 14f) != (int)(_cut * 14f)) Play(MiniSfx.Tick, 1.3f, 0.5f);
            _cut = MathF.Min(to, _cut + 0.09f);
            if (_cut >= 0.97f)
            {
                _cut = 1f;
                _confetti = 3.2f;
                Ring(5f);
                Play(MiniSfx.Fanfare, 1f, 0.8f);
                Status = "Kule çalışıyor!";
            }
        }

        protected override void Up(MiniVec p) => _cutting = false;

        protected override bool TicksAfterDone => true;

        protected override void Tick(float dt)
        {
            _pop = Approach(_pop, 0f, dt * 3.5f);
            _swayLeft = MathF.Max(0f, _swayLeft - dt);
            float want = _swayLeft > 0f ? 0.42f : 0f;
            _sway += (want - _sway) * Rate(2.5f, dt);
            foreach (var w in _people)
            {
                w.Phase += dt * (Mode == Scene.Opening ? (_cut >= 1f ? 9f : 2f) : 6f);
                w.X += w.Speed * dt;
                if (w.X > 600f) w.X = -600f;
                if (w.X < -600f) w.X = 600f;
            }
            foreach (var b in _birds)
            {
                b.X += b.V * dt;
                b.Phase += dt * 9f;
                if (b.X > 600f) { b.X = -600f; b.Y = Rand(0.08f, 0.4f); }
            }
            if (_confetti > 0f)
            {
                _confetti -= dt;
                for (int i = 0; i < 3; i++)
                {
                    var p = Part(Rand(-510f, 510f), -Height / 2f - 20f, Rand(-60f, 60f), Rand(160f, 320f), C(Pick(0xE8B830, 0xC8423A, 0x3FA563, 0x4E8AC8, 0xFFFFFF, 0xD37FA0)), Rand(9f, 15f), 3.4f, 90f);
                    p.Square = true;
                    p.Grow = 1f;
                }
            }
            if (Mode == Scene.Opening && _cut >= 1f)
            {
                _opened += dt;
                if (_opened > 4.2f) Finish(1.0, "");
            }
            if (Mode == Scene.Opening && _cut < 1f) Status = "Makası soldan sağa çek, kurdeleyi kes";
        }

        protected override void Draw()
        {
            float h = Height, top = -h / 2f, ground = Ground;
            // Gökyüzü
            float hour = Hour + Minute / 60f;
            bool night = Mode == Scene.Done && (hour < 6.2f || hour > 19.3f), dusk = Mode == Scene.Done && !night && (hour < 8f || hour > 17.6f);
            D.Rect(-512f, top, 1024f, ground - top + 4f, C(night ? 0x16223F : dusk ? 0x6A7FB0 : 0x8CC7EA), C(night ? 0x3D4C78 : dusk ? 0xF4B183 : 0xE4F3F6));
            if (night) for (int i = 0; i < 26; i++) D.Disc(-490f + (i * 197) % 980, top + 20f + (i * 83) % (h * 0.5f), 2f + i % 3, C(0xFFFFFF, 0.5f + 0.3f * MathF.Sin(Clock * 2f + i)));
            else D.Glow(330f, top + h * 0.16f, 44f, 210f, C(dusk ? 0xFFD28A : 0xFFF6CF, 0.9f));
            // Bulutlar
            for (int i = 0; i < 3; i++)
            {
                float x = (i * 420f + Clock * (6f + i * 2f)) % 1300f - 650f, y = top + h * (0.1f + 0.09f * i);
                uint c = C(0xFFFFFF, night ? 0.12f : 0.75f);
                D.Disc(x, y, 38f, c);
                D.Disc(x + 42f, y - 14f, 46f, c);
                D.Disc(x + 92f, y, 36f, c);
                D.Box(x - 30f, y, 150f, 36f, 18f, c);
            }
            Skyline(ground, night);
            foreach (var b in _birds)
            {
                float y = top + h * b.Y, f = MathF.Sin(b.Phase) * 9f;
                D.Zig(4f, C(night ? 0xAEB8D0 : 0xFFFFFF, 0.95f), b.X - 18f, y - f, b.X, y);
                D.Zig(4f, C(night ? 0xAEB8D0 : 0xFFFFFF, 0.95f), b.X, y, b.X + 18f, y - f);
            }

            // Meydan
            D.Rect(-512f, ground, 1024f, h / 2f - ground + 4f, C(night ? 0x5E5A66 : 0xD9CBB2), C(night ? 0x3E3B46 : 0xB9A683));
            for (int r = 0; r < 5; r++)
            {
                float y = ground + (h / 2f - ground) * (r * r + 1f) / 26f;
                D.Rect(-512f, y, 1024f, 3f, C(0x8F7D5E, 0.35f));
            }
            for (int i = -6; i <= 6; i++) D.Zig(3f, C(0x8F7D5E, 0.28f), i * 62f, ground, i * 150f, h / 2f);
            D.Save();
            D.Translate(0f, ground + 18f);
            D.Scale(1f, 0.16f);
            D.Glow(0f, 0f, 200f, 330f, C(0x000000, 0.28f));
            D.Restore();

            // Kule: ekrana sığacak kadar yakın
            float total = TowerArt.Height(_t.choice) + (Build < 1f ? 150f : 40f);
            float fit = MathF.Min(1.35f, (ground - top - 150f * h / 1500f) / total);
            if (_zoom < 0f) _zoom = fit;
            _zoom += (fit - _zoom) * 0.12f;
            float k = _zoom, sq = 1f + 0.035f * MathF.Sin(_pop * MathF.PI);
            D.Save();
            D.Translate(0f, ground + 22f);
            D.Scale(k * (2f - sq), k * sq);
            TowerArt.Draw(D, _t.choice, Hour, Minute, Build, MathF.Sin(Clock * 4.4f) * _sway, true, Clock);
            D.Restore();
            if (_sway > 0.05f)
            {
                float by = ground + 22f - TowerArt.Height(_t.choice) * k + 110f * k;
                for (int i = 0; i < 3; i++)
                {
                    float q = (Clock * 0.8f + i / 3f) % 1f;
                    D.Arc(0f, by, 150f * k + q * 190f, 6f * (1f - q) + 1f, -0.6f, 0.6f, C(GoldLight, (1f - q) * _sway * 2f));
                    D.Arc(0f, by, 150f * k + q * 190f, 6f * (1f - q) + 1f, MathF.PI - 0.6f, MathF.PI + 0.6f, C(GoldLight, (1f - q) * _sway * 2f));
                }
            }

            // Açılışta kalabalık kurdelenin önünde, arkası bize dönük; makas ve kurdele hep üstte görünür
            foreach (var w in _people) Person(w, ground, Mode == Scene.Opening ? 0.94f + w.Y * 0.34f : 0.15f + w.Y * 0.85f);
            if (Mode == Scene.Opening) Ribbon(ground);
        }

        private void Skyline(float ground, bool night)
        {
            int far = night ? 0x2B3760 : 0xA9C6D3, near = night ? 0x222C4C : 0xC9B79A;
            float[] hs = { 120f, 170f, 96f, 200f, 140f, 176f, 110f, 150f, 210f, 130f, 160f };
            for (int i = 0; i < hs.Length; i++) D.Rect(-520f + i * 96f, ground - hs[i] - 60f, 90f, hs[i] + 64f, C(far));
            // Uzakta kubbe ve minareler
            D.Disc(-330f, ground - 210f, 70f, C(far));
            D.Rect(-430f, ground - 330f, 12f, 330f, C(far));
            D.Rect(-240f, ground - 330f, 12f, 330f, C(far));
            D.Poly(C(far), -432f, ground - 328f, -416f, ground - 328f, -424f, ground - 372f);
            D.Poly(C(far), -242f, ground - 328f, -226f, ground - 328f, -234f, ground - 372f);
            for (int i = 0; i < 7; i++)
            {
                float x = -540f + i * 160f, hh = 120f + (i * 53) % 70, w = 148f;
                int wall = night ? near : new[] { 0xE3C9A3, 0xD7A98A, 0xEAD9BE, 0xC7CDB6 }[i % 4];
                if (MathF.Abs(x + w / 2f) < 190f) continue;
                D.Rect(x, ground - hh, w, hh, C(wall), C(night ? near : 0xC4A987));
                D.Poly(C(night ? 0x1A2240 : 0xB0573E), x - 8f, ground - hh, x + w + 8f, ground - hh, x + w - 18f, ground - hh - 34f, x + 18f, ground - hh - 34f);
                for (int c = 0; c < 3; c++)
                {
                    D.Box(x + 16f + c * 42f, ground - hh + 20f, 26f, 34f, 4f, C(night ? 0xFFD98A : 0x6E8796, night ? 0.9f : 0.9f));
                }
                D.Box(x + w / 2f - 15f, ground - 52f, 30f, 52f, 6f, C(night ? 0x151B33 : 0x6B4A30));
            }
        }

        private void Person(Walker w, float ground, float depth)
        {
            float s = w.Size * Lerp(0.62f, 1.05f, depth) * 1.12f, y = ground + 34f + depth * (Height / 2f - ground - 60f);
            float bob = MathF.Abs(MathF.Sin(w.Phase)) * (Mode == Scene.Opening && _cut >= 1f ? 26f : w.Speed != 0f ? 5f : 1.5f) * s;
            D.Save();
            D.Translate(w.X, y - bob);
            D.Scale(s, s);
            D.Disc(0f, bob / s + 2f, 20f, C(0x000000, 0.14f));
            float leg = w.Speed != 0f ? MathF.Sin(w.Phase) * 9f : 0f;
            D.Zig(9f, C(0x3A3530), -6f, -34f, -6f - leg, 0f);
            D.Zig(9f, C(0x3A3530), 6f, -34f, 6f + leg, 0f);
            D.Box(-17f, -84f, 34f, 54f, 13f, C(w.Cloth));
            bool cheer = Mode == Scene.Opening && _cut >= 1f;
            D.Zig(8f, C(w.Cloth), -15f, -74f, cheer ? -27f : -20f, cheer ? -108f : -46f);
            D.Zig(8f, C(w.Cloth), 15f, -74f, cheer || w.Balloon ? 27f : 20f, cheer || w.Balloon ? -104f : -46f);
            D.Disc(0f, -100f, 15f, C(w.Skin));
            D.Disc(0f, -106f, 15.5f, C(w.Hair));
            if (Mode != Scene.Opening) D.Disc(w.Speed > 0f ? 4f : -4f, -98f, 11f, C(w.Skin));
            if (w.Balloon)
            {
                float bx = 34f + MathF.Sin(Clock + w.Phase * 0.1f) * 5f;
                D.Zig(2f, C(0x6A6258), 27f, -104f, bx, -160f);
                D.Disc(bx, -182f, 24f, C(w.Balloons));
                D.Disc(bx - 8f, -190f, 6f, C(0xFFFFFF, 0.5f));
            }
            D.Restore();
        }

        private void Ribbon(float ground)
        {
            float y = RibbonY, x0 = -380f, x1 = 380f, fall = _cut >= 1f ? Clamp01(_opened * 1.6f) : 0f;
            foreach (float x in new[] { x0, x1 })
            {
                D.Rect(x - 8f, y - 30f, 16f, 120f, C(0xE6BE55), C(0xA97C1E));
                D.Disc(x, y - 38f, 16f, C(0xFFE79A));
            }
            float cx = x0 + (x1 - x0) * _cut;
            uint red = C(0xD23A36), dark = C(0x9A2422);
            if (_cut <= 0f)
            {
                D.Rect(x0, y - 14f, x1 - x0, 30f, red);
                D.Rect(x0, y + 10f, x1 - x0, 6f, dark);
                D.Disc(0f, y, 34f, dark);
                D.Poly(red, 0f, y, -64f, y - 36f, -58f, y + 34f);
                D.Poly(red, 0f, y, 64f, y - 36f, 58f, y + 34f);
                D.Disc(0f, y, 17f, C(0xF0655E));
            }
            else
            {
                float sag = 26f + fall * 60f, a = 1f - Smooth((_opened - 2.4f) / 1f);
                D.Alpha = a;
                float end = MathF.Max(x0 + 26f, cx - 14f - fall * 180f);
                D.Poly(red, x0, y - 14f, end, y - 14f + sag, end - 10f, y + 18f + sag, x0, y + 16f);
                if (_cut < 1f) D.Poly(red, cx + 14f, y - 14f + 8f, x1, y - 14f, x1, y + 16f, cx + 24f, y + 26f);
                else D.Poly(red, x1 - 30f, y - 14f, x1, y - 14f, x1, y + 80f * fall + 16f, x1 - 24f, y + 90f * fall + 16f);
                D.Alpha = 1f;
            }
            if (_cut >= 1f) return;
            float sx = _cutting ? cx : x0 - 30f + MathF.Sin(Clock * 3f) * 10f + 40f, open = _cutting ? 0.16f + 0.2f * MathF.Abs(MathF.Sin(Clock * 14f)) : 0.3f;
            Scissors(sx, y, open);
            if (!Used)
            {
                float t = (Clock * 0.5f) % 1f;
                Hand(Lerp(x0 + 20f, x1 - 20f, Smooth(t)), y + 26f, true);
            }
        }

        private void Scissors(float x, float y, float open)
        {
            for (int i = -1; i <= 1; i += 2)
            {
                D.Save();
                D.Translate(x, y);
                D.Rotate(i * open);
                D.Poly(C(i < 0 ? 0xDDE3E8 : 0xB9C2CA), -6f, -8f, 96f, -2f, 96f, 2f, -6f, 9f);
                D.Zig(12f, C(0xE6BE55), -4f, 0f, -52f, i * -12f);
                D.Ring(-80f, i * -18f, 30f, 24f, 12f, C(0xE6BE55));
                D.Restore();
            }
            D.Disc(x, y, 8f, C(0x7C8790));
        }
    }

    /// <summary>Haritadaki küçük kule: inşaatta iskeleli, bitince cihazın saatini gösterir.</summary>
    public sealed class MiniTowerIcon : MiniPlay
    {
        private readonly TowerState _t;
        public float Hour = 10f, Minute = 9f, Build = 1f;

        public MiniTowerIcon(TowerState tower, int seed) : base(seed)
        {
            _t = tower;
            Limit = 1e9f;
            Used = true;
        }

        protected override void Tick(float dt) { }

        protected override void Draw()
        {
            float k = (Height - 24f) / (TowerArt.Height(_t.choice) + (Build < 1f ? 130f : 20f));
            D.Box(-150f * k * 1.4f, Height / 2f - 20f, 300f * k * 1.4f, 18f, 9f, C(0x000000, 0.3f));
            D.Save();
            D.Translate(0f, Height / 2f - 10f);
            D.Scale(k, k);
            TowerArt.Draw(D, _t.choice, Hour, Minute, Build, 0f, false, Clock);
            D.Restore();
        }
    }
}
