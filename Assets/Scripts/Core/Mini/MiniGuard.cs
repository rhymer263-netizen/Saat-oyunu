using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Güvenlik şirketinin kontrol odası: dev ekranda dükkânının gece hâli. Alınan cihazlar yerinde durur, sıradaki paket
    /// mavi plan çizgisiyle görünür. "Hırsız denemesi" o seviyede ne olacağını canlandırır.
    /// </summary>
    public sealed class MiniGuard : MiniVenue
    {
        private const float DemoTime = 6.4f;

        private readonly string _name;
        private readonly List<MiniWatch> _watches = new List<MiniWatch>();
        private readonly MiniPerson _guard = new MiniPerson(5150, false, 1);
        private int _level;
        private float _fit = -1f, _demo = -1f;
        private float _x, _y, _w, _h, _u, _ground, _desk;
        private bool _alarm;

        /// <summary>Deneme bitti (o anki seviye).</summary>
        public Action<int> Tested;

        public MiniGuard(Customer seller, int level, string shopName, IEnumerable<WatchModel> watches, int seed) : base(seller, 24, seed)
        {
            _level = level;
            _name = shopName;
            foreach (var m in watches) if (m != null && _watches.Count < 3) _watches.Add(new MiniWatch(m));
            foreach (string id in new[] { "t0_klasik", "t1_kasi_retro", "t1_kasi_dalgic" }) if (_watches.Count < 3) _watches.Add(new MiniWatch(Catalog.Get(id)));
        }

        public bool Testing => _demo >= 0f;

        /// <summary>Yeni paket takılıyor.</summary>
        public void Upgrade()
        {
            _demo = -1f;
            _fit = 0f;
        }

        /// <summary>Hırsız denemesini başlatır.</summary>
        public void Test()
        {
            if (_fit >= 0f) return;
            _demo = 0f;
            Say("İzle bakalım, bir hırsız gelirse ne olur...", "neutral");
            Play(MiniSfx.Whoosh, 0.7f, 0.6f);
        }

        protected override void Layout()
        {
            float desk = Clamp(Height * 0.25f, 262f, 350f);
            _desk = Height / 2f - desk;
            _x = -488f;
            _w = 976f;
            _y = -Height / 2f + Top + 14f;
            _h = _desk - 18f - _y;
            _u = Clamp(_h / 780f, 0.72f, 1.18f);
            _ground = _y + _h - 74f * _u;
        }

        private float S(float x) => x * _u;

        protected override void Tick(float dt)
        {
            base.Tick(dt);
            if (_fit >= 0f)
            {
                float was = _fit;
                _fit += dt;
                if ((int)(_fit * 14f) != (int)(was * 14f) && _fit < 1.3f)
                {
                    var p = DevicePoint((int)(_fit * 14f));
                    for (int i = 0; i < 3; i++) Part(p.X, p.Y, Rand(-220f, 220f), Rand(-320f, -40f), C(Pick(0xFFE9A8, 0xF4C04C, 0xFFFFFF)), Rand(4f, 8f), Rand(0.3f, 0.6f), 700f);
                    if ((int)(_fit * 14f) % 4 == 0) Play(MiniSfx.Tick, 0.7f, 0.8f);
                }
                if (_fit < 1.4f) return;
                _fit = -1f;
                _level++;
                Play(MiniSfx.Fanfare, 1f, 0.6f);
                var q = DevicePoint(0);
                Twinkle(q.X, q.Y, 10, 160f);
                return;
            }
            if (_demo < 0f) return;
            float d0 = _demo;
            _demo += dt;
            bool At(float t) => d0 < t && _demo >= t;
            _alarm = _level > 0 && _demo > AlarmAt && _demo < 5.4f;
            if (_level > 0 && At(AlarmAt)) Shake = 9f;
            if (_alarm && (int)(_demo * 3.2f) != (int)(d0 * 3.2f)) Play(MiniSfx.Buzz, (int)(_demo * 3.2f) % 2 == 0 ? 1.7f : 1.35f, 0.5f);
            if (_level == 0 && (At(1.9f) || At(2.25f))) Play(MiniSfx.Thud, 1.2f, 0.6f);
            if (_level == 0 && At(2.6f)) Play(MiniSfx.Squeak, 0.7f, 0.6f);
            if (_level == 2 && At(1.05f)) Play(MiniSfx.Ding, 1.4f, 0.6f);
            if (_level >= 3 && At(2.15f))
            {
                Play(MiniSfx.Thud, 0.8f, 1f);
                Shake = 14f;
            }
            if (At(VerdictAt))
            {
                Play(_level == 0 ? MiniSfx.Boing : MiniSfx.Star, _level == 0 ? 0.7f : 1.1f, 0.8f);
                Say(_level == 0 ? "Gördün mü? Tek kilitle kapıyı açık bıraksan aynı şey!"
                    : _level == 1 ? "Alarmı duyunca tabana kuvvet! Ama yüzünü göremedik."
                    : _level == 2 ? "Kamera onu kapıya varmadan gördü. Merkez hemen arıyor."
                    : "Bizim Hasan yakaladı! Bu dükkân artık kale.", _level == 0 ? "annoyed" : "happy");
            }
            if (_demo < DemoTime) return;
            _demo = -1f;
            _alarm = false;
            Tested?.Invoke(_level);
        }

        private float AlarmAt => _level == 1 ? 2.3f : _level == 2 ? 1.9f : 1.55f;
        private float VerdictAt => _level == 0 ? 4.1f : _level >= 3 ? 2.6f : 3.6f;

        private MiniVec DevicePoint(int i)
        {
            switch (_level)
            {
                case 0: return new MiniVec(S(i % 2 == 0 ? 84f : -200f), _ground - S(i % 2 == 0 ? 330f : 180f));
                case 1: return new MiniVec(S(i % 2 == 0 ? -378f : 178f), _ground - S(400f));
                default: return new MiniVec(S(i % 2 == 0 ? 84f : 320f), _ground - S(i % 2 == 0 ? 110f : 170f));
            }
        }

        // ------------------------------------------------------------------
        //  Çizim

        protected override void Draw()
        {
            float top = -Height / 2f;
            D.Rect(-512f, top, 1024f, Height, C(0x141C28), C(0x1D2836));
            for (int i = 0; i < 8; i++) D.Rect(-512f + i * 146f, top, 3f, Height, C(0x7FA8D8, 0.07f));
            Street();
            // Ekranın çerçevesi
            D.BoxLine(_x - 4f, _y - 4f, _w + 8f, _h + 8f, 18f, 16f, C(0x2B3645));
            D.BoxLine(_x + 5f, _y + 5f, _w - 10f, _h - 10f, 12f, 3f, C(0x5A6E86));
            D.Rect(_x + 4f, _y - 12f, _w - 8f, 8f, C(0x2B3645));
            Overlay();
            Console();
        }

        private void Street()
        {
            float y = _y, h = _h, g = _ground;
            D.Rect(_x, y, _w, h, C(0x101A3A), C(0x34457A));
            D.Disc(_x + _w - 110f, y + 84f, 40f, C(0xF6EFD0));
            D.Disc(_x + _w - 126f, y + 74f, 34f, C(0x141F44));
            for (int i = 0; i < 26; i++) D.Disc(_x + 20f + (i * 137f) % (_w - 40f), y + 20f + (i * 71f) % (h * 0.42f), 1.6f + i % 3 * 0.7f, C(White, 0.35f + 0.35f * MathF.Abs(MathF.Sin(Clock + i))));
            for (int i = 0; i < 9; i++)
            {
                float bw = 118f, bh = h * (0.3f + 0.12f * MathF.Abs(MathF.Sin(i * 2.1f))), bx = _x + i * 110f;
                if (bx + bw > _x + _w) bw = _x + _w - bx;
                D.Rect(bx, g - bh, bw, bh, C(0x1B2649));
                for (int r = 0; r < 4; r++)
                    for (int c = 0; c < 2; c++)
                        if ((i * 3 + r * 5 + c) % 4 == 0) D.Rect(bx + 24f + c * 40f, g - bh + 22f + r * 46f, 16f, 22f, C(0xF5CD4E, 0.55f));
            }
            // Kaldırım
            D.Rect(_x, g, _w, y + h - g, C(0x4C566E), C(0x38415A));
            D.Rect(_x, g, _w, 6f, C(0x74809C));
            for (int i = -5; i <= 5; i++) D.Zig(3f, C(Black, 0.2f), i * 96f, g + 6f, i * 112f, y + h);

            Shop();
            if (_alarm)
            {
                float f = 0.5f + 0.5f * MathF.Sin(Clock * 14f);
                D.Rect(_x, y, _w, h, C(0xFF2A1A, 0.1f + 0.14f * f));
                D.Glow(S(84f), g - S(338f), 20f, S(330f), C(0xFF3A2A, 0.35f + 0.3f * f));
            }
            Burglar();
            if (_demo >= 0f && _level >= 3 && _demo > 2.6f)
            {
                bool blue = (int)(Clock * 5f) % 2 == 0;
                D.Glow(_x + 60f, g - S(60f), 20f, S(420f), C(blue ? 0x3A7BFF : 0xFF3A3A, 0.4f));
                D.Glow(_x + _w - 60f, g - S(60f), 20f, S(420f), C(blue ? 0xFF3A3A : 0x3A7BFF, 0.4f));
            }
        }

        private void Shop()
        {
            float g = _ground;
            // Bina
            float x0 = S(-400f), x1 = S(190f), roof = g - S(520f);
            D.Rect(x0, roof, x1 - x0, g - roof, C(0x6E4B4B), C(0x7F5852));
            for (float yy = roof + S(20f); yy < g; yy += S(26f)) D.Rect(x0, yy, x1 - x0, 2.5f, C(Black, 0.14f));
            D.Rect(x0 - S(12f), roof - S(12f), x1 - x0 + S(24f), S(20f), C(0x4A3236));
            for (int i = 0; i < 3; i++)
            {
                float wx = x0 + S(70f + i * 180f);
                D.Box(wx, roof + S(34f), S(90f), S(74f), 6f, C(0x3A2A30));
                D.Rect(wx + S(7f), roof + S(41f), S(76f), S(60f), C(i == 1 ? 0xF5CD4E : 0x2A3558, i == 1 ? 0.75f : 1f));
                D.Rect(wx + S(42f), roof + S(41f), S(6f), S(60f), C(0x3A2A30));
            }
            // Tabela
            D.Box(x0 + S(28f), g - S(392f), S(534f), S(66f), 10f, C(0x1E1A17));
            D.BoxLine(x0 + S(32f), g - S(388f), S(526f), S(58f), 8f, 3f, C(0xC9A24A));
            D.Text(_name, x0 + S(295f), g - S(359f), (int)(S(38f)), C(0xF0D07A), 0, true, S(490f));
            // Vitrin
            float vx = S(-372f), vy = g - S(300f), vw = S(366f), vh = S(236f);
            D.Rect(vx - S(12f), vy - S(12f), vw + S(24f), vh + S(24f), C(0x3A2414));
            bool dark = _demo >= 0f;
            D.Rect(vx, vy, vw, vh, C(dark ? 0x5A3A24 : 0xF2B765), C(dark ? 0x3A2418 : 0xB0722E));
            D.Rect(vx, vy + vh * 0.78f, vw, vh * 0.22f, C(0x7A2A3A));
            bool stolen = _level == 0 && _demo > 3.2f;
            for (int i = 0; i < 3; i++)
            {
                float wx = vx + vw * (i + 0.5f) / 3f;
                D.Glow(wx, vy + vh * 0.5f, 6f, vh * 0.4f, C(0xFFE9A8, dark ? 0.12f : 0.4f));
                D.Box(wx - S(34f), vy + vh * 0.74f, S(68f), S(20f), 8f, C(0xA83A50));
                if (!(stolen && i != 1)) _watches[i].Full(D, wx, vy + vh * 0.42f, S(92f), 0f);
            }
            if (_level == 0 && _demo > 2.9f && _demo < 3.7f)
            {
                // İçeride el feneri dolaşıyor
                float fx = vx + vw * (0.5f + 0.45f * MathF.Sin(_demo * 7f));
                D.Glow(fx, vy + vh * 0.45f, 14f, S(120f), C(0xFFF6D0, 0.75f));
            }
            // Güçlendirilmiş cam
            if (_level >= 2) Glass(vx, vy, vw, vh, false);
            else if (_level == 1) Glass(vx, vy, vw, vh, true);
            // Kepenk: gündüz yarım, gece kapalı
            if (_level >= 1)
            {
                float close = _demo >= 0f ? 0.3f + 0.7f * Smooth(_demo / 0.7f) : 0.3f;
                Shutter(vx, vy, vw, vh * close, false);
            }
            else Shutter(vx, vy, vw, vh * 0.42f, true);
            // Kapı
            float dx = S(28f), dw = S(116f), dh = S(250f), dy = g - dh;
            bool open = _level == 0 && _demo > 2.6f && _demo < 4.4f;
            D.Rect(dx - S(12f), dy - S(12f), dw + S(24f), dh + S(12f), C(0x3A2414));
            if (open) D.Rect(dx, dy, dw, dh, C(0x120C08));
            else
            {
                float shake = _level == 0 && _demo > 1.8f && _demo < 2.6f ? MathF.Sin(_demo * 60f) * 3f : 0f;
                D.Rect(dx + shake, dy, dw, dh, C(0x7A4A2C));
                D.Rect(dx + shake + S(16f), dy + S(18f), dw - S(32f), dh * 0.46f, C(dark ? 0x2A3558 : 0xF2B765));
                D.Rect(dx + shake + S(16f), dy + dh * 0.62f, dw - S(32f), dh * 0.28f, C(0x68391F));
                D.Disc(dx + shake + dw - S(12f), dy + dh * 0.57f, S(6f), C(0xF4C04C));
                Lock(dx + shake + dw - S(16f), dy + dh * 0.68f, _u * 0.62f);
            }
            D.Rect(dx - S(20f), g - S(8f), dw + S(40f), S(8f), C(0x8D94A6));

            // Alarm
            if (_level >= 1) Alarm(S(84f), g - S(282f), false);
            else Alarm(S(84f), g - S(282f), true);
            // Kameralar
            if (_level >= 1)
            {
                Camera(S(-392f), g - S(424f), 1f, _level == 1);
                Camera(S(184f), g - S(424f), -1f, _level == 1);
            }
            // Lazer ve bekçi kulübesi
            if (_level >= 2)
            {
                Laser(S(14f), S(158f), g, _level == 2);
                Cabin(S(318f), g, _level == 2);
            }
        }

        private uint Plan(float a = 1f) => C(0x8FD8FF, a * (0.78f + 0.22f * MathF.Sin(Clock * 3.2f)));

        private void Glass(float x, float y, float w, float h, bool plan)
        {
            if (plan)
            {
                D.BoxLine(x + 5f, y + 5f, w - 10f, h - 10f, 6f, 3f, Plan());
                D.Zig(3f, Plan(0.7f), x + w * 0.72f, y + 8f, x + w * 0.5f, y + h - 8f);
                return;
            }
            D.Rect(x, y, w, h, C(0x9FD4FF, 0.16f));
            D.Poly(C(White, 0.2f), x + w * 0.7f, y, x + w * 0.84f, y, x + w * 0.6f, y + h, x + w * 0.46f, y + h);
            D.BoxLine(x + 3f, y + 3f, w - 6f, h - 6f, 5f, 5f, C(0xA9C6DE));
        }

        private void Shutter(float x, float y, float w, float h, bool plan)
        {
            int n = Math.Max(2, (int)(h / S(17f)));
            if (plan)
            {
                D.BoxLine(x, y, w, h, 4f, 3f, Plan());
                for (int i = 1; i < n; i++) D.Rect(x + 6f, y + h * i / n, w - 12f, 2f, Plan(0.6f));
                return;
            }
            for (int i = 0; i < n; i++)
            {
                D.Rect(x, y + h * i / n, w, h / n, C(0x9AA4B2), C(0x747E8C));
                D.Rect(x, y + h * i / n, w, 2.5f, C(0xC9D1DB));
            }
            D.Rect(x - S(4f), y + h - S(8f), w + S(8f), S(10f), C(0x5A6470));
            D.Box(x - S(12f), y - S(22f), w + S(24f), S(24f), 5f, C(0x5A6470));
        }

        private void Alarm(float x, float y, bool plan)
        {
            float s = _u;
            if (plan)
            {
                D.BoxLine(x - 34f * s, y - 26f * s, 68f * s, 38f * s, 7f, 3f, Plan());
                D.Arc(x, y - 27f * s, 17f * s, 3f, -MathF.PI, 0f, Plan());
                return;
            }
            bool on = _alarm && (int)(Clock * 8f) % 2 == 0;
            D.Box(x - 34f * s, y - 26f * s, 68f * s, 38f * s, 7f, C(0xF2EFE8));
            D.Text("ALARM", x, y - 7f * s, (int)(15f * s), C(0xB5271F), 0, false, 60f * s);
            D.Disc(x, y - 28f * s, 16f * s, C(on ? 0xFF5A46 : 0xC8372D));
            D.Rect(x - 17f * s, y - 28f * s, 34f * s, 5f * s, C(0x5A6470));
            D.Disc(x - 5f * s, y - 35f * s, 4f * s, C(White, 0.6f));
            if (on) D.Glow(x, y - 30f * s, 10f, 120f * s, C(0xFF5A46, 0.8f));
        }

        private void Camera(float x, float y, float dir, bool plan)
        {
            float s = _u, aim = 0.62f + 0.2f * MathF.Sin(Clock * 1.1f + dir);
            bool seen = _level == 2 && _demo > 1f && _demo < 4f || _level > 2 && _demo > 1f;
            if (seen)
            {
                var b = BurglarAt();
                if (b.X > x && dir < 0f && b.X < 600f) dir = 1f;
                aim = Clamp(MathF.Atan2(b.Y - S(180f) - y, (b.X - x) * dir), 0.12f, 1.5f);
            }
            if (!plan)
            {
                float len = 330f * s, a0 = aim - 0.17f, a1 = aim + 0.17f;
                uint c = C(seen ? 0xFF6A4A : 0xBFE6FF, seen ? 0.26f : 0.13f);
                D.Poly(c, x + dir * 26f * s, y + 6f * s, x + dir * (MathF.Cos(a0) * len), y + MathF.Sin(a0) * len, x + dir * (MathF.Cos(a1) * len), y + MathF.Sin(a1) * len);
            }
            D.Save();
            D.Translate(x, y);
            D.Scale(dir * s, s);
            uint Q(int c) => plan ? Plan() : C(c);
            if (plan)
            {
                D.Rotate(0.5f);
                D.BoxLine(-8f, -13f, 58f, 28f, 7f, 3f, Q(0));
                D.Ring(50f, 1f, 9f, 9f, 3f, Q(0));
            }
            else
            {
                D.Box(-14f, -20f, 12f, 40f, 4f, C(0x5A6470));
                D.Rotate(aim);
                D.Box(-8f, -14f, 58f, 28f, 7f, C(0xF2EFE8));
                D.Box(-8f, 4f, 58f, 10f, 5f, C(0xC5CAD0));
                D.Disc(50f, 0f, 11f, C(0x23282F));
                D.Disc(52f, 0f, 6f, C(0x4E8AC8));
                D.Disc(4f, -6f, 3.6f, C((int)(Clock * 2f) % 2 == 0 ? 0xFF3A2A : 0x7A1A14));
            }
            D.Restore();
        }

        private void Laser(float x0, float x1, float g, bool plan)
        {
            for (int i = 0; i < 5; i++)
            {
                float y = g - S(36f + i * 46f);
                if (plan) D.Rect(x0, y, x1 - x0, 2.5f, Plan(0.8f));
                else
                {
                    D.Rect(x0, y - 4f, x1 - x0, 11f, C(0xFF3A2A, 0.16f + 0.08f * MathF.Sin(Clock * 6f + i)));
                    D.Rect(x0, y, x1 - x0, 3f, C(0xFF6A5A, 0.95f));
                }
            }
            foreach (float x in new[] { x0, x1 })
            {
                if (plan) D.BoxLine(x - S(6f), g - S(236f), S(12f), S(236f), 4f, 2.5f, Plan(0.8f));
                else D.Box(x - S(6f), g - S(236f), S(12f), S(236f), 4f, C(0x2E3742));
            }
        }

        private void Cabin(float x, float g, bool plan)
        {
            float s = _u, w = 140f * s, h = 226f * s;
            if (plan)
            {
                D.BoxLine(x - w / 2f, g - h, w, h, 8f, 3f, Plan());
                D.BoxLine(x - w * 0.36f, g - h * 0.86f, w * 0.72f, h * 0.42f, 5f, 3f, Plan());
                D.Zig(3f, Plan(), x - w * 0.6f, g - h, x, g - h * 1.2f, x + w * 0.6f, g - h);
                D.Text("BEKÇİ", x, g - h * 0.24f, (int)(22f * s), Plan(), 0, false, w * 0.8f);
                return;
            }
            D.Poly(C(Black, 0.25f), x - w * 0.55f, g, x + w * 0.6f, g, x + w * 0.7f, g + 14f * s, x - w * 0.45f, g + 14f * s);
            D.Box(x - w / 2f, g - h, w, h, 8f, C(0x2F62A8));
            D.Box(x - w * 0.38f, g - h * 0.88f, w * 0.76f, h * 0.46f, 6f, C(0xFFE3A0));
            bool out_ = _demo > 1.9f;
            if (!out_) _guard.Bust(D, x, g - h * 0.42f, w * 0.72f, "happy", Blink < 0f);
            if (!out_) Cap(x, g - h * 0.42f - w * 0.72f * 1.03f, w * 0.0046f);
            D.Rect(x - w / 2f, g - h * 0.43f, w, h * 0.43f, C(0x26528F));
            D.Rect(x - w / 2f, g - h * 0.43f, w, 6f * s, C(0x6D9BD8));
            D.Text("BEKÇİ", x, g - h * 0.24f, (int)(23f * s), C(White), 0, true, w * 0.8f);
            D.Poly(C(0xF4C04C), x - w * 0.62f, g - h, x + w * 0.62f, g - h, x + w * 0.3f, g - h * 1.17f, x - w * 0.3f, g - h * 1.17f);
        }

        /// <summary>Bekçinin şapkası; (x,y) alnın üstü.</summary>
        private void Cap(float x, float y, float s)
        {
            D.Save();
            D.Translate(x, y);
            D.Scale(s * 1.35f, s * 1.35f);
            D.Poly(C(0x1F3F73), -40f, 14f, 40f, 14f, 50f, -18f, 26f, -30f, -26f, -30f, -50f, -18f);
            D.Rect(-41f, 6f, 82f, 12f, C(0x14284A));
            D.Box(-36f, 15f, 72f, 9f, 5f, C(0x0E1A30));
            D.Disc(0f, -8f, 9f, C(0xF4C04C));
            D.Restore();
        }

        // ------------------------------------------------------------------
        //  Hırsız

        private MiniVec BurglarAt()
        {
            float t = _demo, right = 620f, y = _ground + S(18f);
            float door = S(86f);
            if (t < 0f) return new MiniVec(right, y);
            switch (_level)
            {
                case 0:
                    if (t < 1.7f) return new MiniVec(Lerp(right, door, t / 1.7f), y);
                    if (t < 4f) return new MiniVec(door, y);
                    return new MiniVec(Lerp(door, right, Clamp01((t - 4f) / 1.7f)), y);
                case 1:
                    if (t < 1.8f) return new MiniVec(Lerp(right, S(40f), t / 1.8f), y);
                    if (t < 2.7f) return new MiniVec(S(40f), y);
                    return new MiniVec(Lerp(S(40f), right, Clamp01((t - 2.7f) / 1f)), y);
                case 2:
                    if (t < 1.1f) return new MiniVec(Lerp(right, S(300f), t / 1.1f), y);
                    if (t < 2.4f) return new MiniVec(S(300f), y);
                    return new MiniVec(Lerp(S(300f), right, Clamp01((t - 2.4f) / 0.9f)), y);
                default:
                    if (t < 1.55f) return new MiniVec(Lerp(right, door, t / 1.55f), y);
                    return new MiniVec(door, y);
            }
        }

        private void Burglar()
        {
            if (_demo < 0f) return;
            var p = BurglarAt();
            float t = _demo, h = S(330f), w = h * 300f / 440f;
            if (p.X > 610f) return;
            bool still = _level == 0 ? t >= 1.7f && t < 4f : _level == 1 ? t >= 1.8f && t < 2.7f : _level == 2 ? t >= 1.1f && t < 2.4f : t >= 1.55f;
            float alpha = _level == 0 ? t > 2.7f && t < 3.7f ? 0f : 1f : 1f;
            string art = still ? _level == 0 || _level == 1 && t < 2.35f ? "burglar_grab" : "burglar_look" : (int)(t * 7f) % 2 == 0 ? "burglar_walk1" : "burglar_walk2";
            bool running = !still && t > 2f && _level > 0;
            float hop = still ? 0f : MathF.Abs(MathF.Sin(t * (running ? 22f : 11f))) * S(9f), jolt = _alarm && still ? MathF.Sin(t * 50f) * 3f : 0f;
            D.Img("Minigame/" + art, p.X + jolt, p.Y - hop, w, h, running ? 0.12f : 0f, alpha, 0.5f, 1f, 1f, 1f);
            if (_level == 0 && t > 3.7f)
            {
                // Çuvaldan sarkan saatler
                _watches[0].Full(D, p.X + S(52f), p.Y - S(214f) - hop, S(46f), 0.5f);
                _watches[2].Full(D, p.X + S(74f), p.Y - S(178f) - hop, S(46f), -0.3f);
            }
            if (still && _alarm && (_level < 3 || t < 1.8f)) D.Text("!", p.X, p.Y - h - S(26f), (int)S(70f), C(0xFFE08A), 0, true);
            if (_level == 2 && t > 1.05f && t < 3f) Target(p.X, p.Y - h * 0.5f, w * 0.62f, h * 0.56f);
            if (_level < 3) return;
            // Kafes iner, bekçi gelir
            float fall = Smooth((t - 1.8f) / 0.35f);
            if (t > 1.8f)
            {
                float cw = w * 1.02f, ch = h * 1.1f, by = p.Y + S(10f) - (1f - fall) * 700f;
                D.Box(p.X - cw / 2f - 6f, by - ch - S(16f), cw + 12f, S(22f), 6f, C(0x2E3742));
                for (int i = 0; i <= 6; i++) D.Rect(p.X - cw / 2f + cw * i / 6f - S(4f), by - ch, S(8f), ch, C(0x8E99A8));
                D.Rect(p.X - cw / 2f - 6f, by - ch * 0.5f, cw + 12f, S(8f), C(0x5A6470));
                D.Box(p.X - cw / 2f - 8f, by - S(10f), cw + 16f, S(16f), 6f, C(0x2E3742));
            }
            if (t < 1.9f) return;
            float gw = S(330f), gx = S(330f), gy = _y + _h + 12f + (1f - Ease((t - 1.9f) * 2.4f)) * gw * 1.4f; // kameraya yakın
            _guard.Bust(D, gx, gy, gw, "bigsmile");
            Cap(gx, gy - gw * 1.03f, gw * 0.0046f);
        }

        /// <summary>Kameranın hedef çerçevesi.</summary>
        private void Target(float x, float y, float w, float h)
        {
            float q = 1f + 0.03f * MathF.Sin(Clock * 12f), l = S(30f);
            w *= q;
            h *= q;
            uint c = C(0xFF5A46);
            foreach (float sx in new[] { -1f, 1f })
                foreach (float sy in new[] { -1f, 1f })
                    D.Zig(6f, c, x + sx * w, y + sy * (h - l), x + sx * w, y + sy * h, x + sx * (w - l), y + sy * h);
        }

        // ------------------------------------------------------------------
        //  Ekranın yazıları ve masa

        private void Overlay()
        {
            float x = _x + 28f, y = _y + 40f;
            bool rec = (int)(Clock * 1.6f) % 2 == 0;
            if (rec) D.Disc(x + 8f, y, 8f, C(0xFF4A3A));
            D.Text(_demo >= 0f ? "HIRSIZ DENEMESİ" : "CANLI", x + 26f, y, 25, C(White), -1, true);
            if (_demo < 0f || _demo < VerdictAt) return;
            float t = Ease((_demo - VerdictAt) * 4f), a = _demo > DemoTime - 0.3f ? (DemoTime - _demo) / 0.3f : 1f;
            string text = _level == 0 ? "SAATLER GİTTİ!" : _level == 1 ? "ALARM KAÇIRDI!" : _level == 2 ? "KAMERADA GÖRÜNDÜ, KAÇTI!" : "YAKALANDI!";
            int c = _level == 0 ? 0xC8372D : _level < 3 ? 0xE8B830 : 0x2E9B55;
            D.Save();
            D.Translate(0f, _y + S(118f) + 20f);
            D.Rotate(-0.04f);
            D.Scale(t, t);
            D.Alpha = Clamp01(a);
            float w = MathF.Min(820f, text.Length * 36f + 90f);
            D.Box(-w / 2f + 5f, -46f, w, 100f, 20f, C(Black, 0.35f));
            D.Box(-w / 2f, -52f, w, 100f, 20f, C(c));
            D.BoxLine(-w / 2f + 7f, -45f, w - 14f, 86f, 15f, 4f, C(White, 0.6f));
            D.Text(text, 0f, -3f, 50, C(_level > 0 && _level < 3 ? 0x3A2508 : White), 0, _level == 0 || _level > 2, w - 50f);
            D.Restore();
        }

        private void Console()
        {
            float y = _desk, b = Height / 2f, deskY = b - (b - y) * 0.36f;
            float sw = (deskY - y + 44f) / 1.14f;
            D.Rect(-512f, _y + _h + 10f, 1024f, b, C(0x1D2836));
            SellerBust(-366f, deskY + 26f, sw);
            // Yan ekranlar
            float mh = deskY - y - 26f, mw = MathF.Min(148f, mh * 1.2f);
            for (int i = 0; i < 2; i++)
            {
                float mx = 490f - (2 - i) * (mw + 26f) + 18f, my = deskY - mh - 4f;
                D.Box(mx - 9f, my - 9f, mw + 18f, mh + 6f, 12f, C(0x2B3645));
                D.Rect(mx, my, mw, mh - 18f, C(i == 0 ? 0x123A2A : 0x1A2C4A));
                if (i == 0)
                {
                    // Güvenlik kalkanı
                    D.Img("Icons/shield", mx + mw / 2f, my + mh * 0.38f, mh * 0.5f, mh * 0.5f, 0f, 1f, 0.5f, 0.5f, 1f, 1f, C(_level == 0 ? 0xE0584A : _level < 3 ? 0xF5CD4E : 0x7CE09D));
                    D.Text("SEVİYE " + _level, mx + mw / 2f, my + mh * 0.72f, 19, C(White), 0, false, mw - 10f);
                }
                else
                {
                    for (int k = 0; k < 7; k++)
                    {
                        float v = _alarm ? 0.5f + 0.5f * MathF.Abs(MathF.Sin(Clock * 13f + k)) : 0.16f + 0.14f * MathF.Abs(MathF.Sin(Clock * 2f + k * 1.7f));
                        D.Rect(mx + 12f + k * (mw - 24f) / 7f, my + mh - 30f - v * (mh - 60f), (mw - 24f) / 7f - 5f, v * (mh - 60f), C(_alarm ? 0xFF5A46 : 0x5AC8E8));
                    }
                }
                D.Rect(mx + mw / 2f - 9f, my + mh - 6f, 18f, 12f, C(0x2B3645));
            }
            D.Rect(-512f, deskY, 1024f, b - deskY, C(0x2F3C4E), C(0x1C2632));
            D.Rect(-512f, deskY, 1024f, 9f, C(0x5A6E86));
            for (int i = 0; i < 15; i++)
            {
                bool on = (i * 7 + (int)(Clock * (1.3f + i % 3))) % 3 == 0;
                D.Box(-470f + i * 64f, deskY + 34f, 34f, 18f, 6f, C(on ? i % 4 == 0 ? 0xFF6A4A : i % 4 == 1 ? 0xF5CD4E : 0x7CE09D : 0x4A5A6E));
            }
            SideBubble(-366f + sw * 0.4f, deskY - sw * 0.6f, 27, 430f);
        }
    }
}
