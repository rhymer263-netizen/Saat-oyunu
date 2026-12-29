using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Kulenin çanı dökülüyor: basılı tutunca pota eğilir, bronz kalıba akar; çan dolunca bırakılır (tepeye doğru daralır,
    /// metal hızlanır). Soğuyunca kalıp çekiçle kırılır, çan zincirle kalkar; ilk vuruş da oyuncunundur.
    /// </summary>
    public sealed class MiniCast : MiniPlay
    {
        public enum Stage { Pour, Cool, Break, Ring }

        private const float Art = 0.95f, R = 260f * Art; // kalıbın ölçeği, çanın yarıçapı
        private const int Blows = 3;

        private readonly CastingPour _pour = new CastingPour();
        private bool _hold;
        private float _t, _hammer = 9f, _rise, _swing, _rung = -1f, _splash;
        private int _blows;
        private MiniVec _hit;
        private float _moldTop;

        public Stage Now { get; private set; }
        public int Stars => _pour.Stars;
        public double Level => _pour.Level;
        public bool Rung => _rung >= 0f;

        public MiniCast(int seed) : base(seed)
        {
            Limit = 1e9f;
            Hint = "Çan tam dolunca bırak";
        }

        protected override void Layout()
        {
            float margin = MathF.Max(0f, (Height - 1130f) / 2f);
            _moldTop = -Height / 2f + margin + 330f;
        }

        // Kalıp çizimindeki bir nokta (800x840)
        private float X(float x) => (x - 400f) * Art;
        private float Y(float y) => _moldTop + y * Art;
        private float LevelY(double level) => Y(700f) - (float)level * 2f * R;

        public MiniVec MoldPos => new MiniVec(0f, Y(440f));
        public MiniVec BellPos => new MiniVec(0f, Lerp(Y(440f), -20f, Smooth(_rise)));

        protected override void Down(MiniVec p)
        {
            if (Now == Stage.Pour) _hold = true;
            else if (Now == Stage.Break && _hammer > 0.3f)
            {
                _hammer = 0f;
                _hit = new MiniVec(Clamp(p.X, -300f, 300f), Clamp(p.Y, Y(120f), Y(760f)));
            }
            else if (Now == Stage.Ring && _rise >= 1f && _rung < 0f && MathF.Abs(p.X) < 330f) Strike();
        }

        protected override void Up(MiniVec p) => _hold = false;

        private void Strike()
        {
            _rung = 0f;
            _swing = 1f;
            float pitch = Stars == 3 ? 0.62f : Stars == 2 ? 0.68f : 0.56f;
            Play(MiniSfx.Ding, pitch, 1f);
            Play(MiniSfx.Ding, pitch * 1.5f, 0.4f);
            Shake = 8f;
            Twinkle(0f, BellPos.Y, 20, 300f);
        }

        protected override void Tick(float dt)
        {
            _hammer += dt;
            _splash = MathF.Max(0f, _splash - dt * 2f);
            switch (Now)
            {
                case Stage.Pour:
                    _pour.Step(dt, _hold);
                    Status = _pour.Level > 0.75f ? "Az kaldı…" : "Basılı tut, bronzu dök";
                    Progress = Clamp01((float)_pour.Level) * 0.6f;
                    SetLoop(_pour.Stream > 0 ? MiniLoop.Squeegee : MiniLoop.None, (float)_pour.Stream * 0.4f, 0.6f + (float)_pour.Level * 0.6f);
                    if (_pour.Stream > 0.1)
                    {
                        float y = LevelY(_pour.Level);
                        if (Chance(dt * 26f)) Part(Rand(-14f, 14f), y, Rand(-190f, 190f), Rand(-420f, -160f), C(Pick(0xFFE27A, 0xFFB03A, 0xFFF3C0)), Rand(3f, 7f), Rand(0.3f, 0.6f), 1100f);
                    }
                    if (!_pour.Finished) break;
                    Loop = MiniLoop.None;
                    Now = Stage.Cool;
                    _t = 0f;
                    Status = _pour.Verdict;
                    Play(_pour.Stars == 3 ? MiniSfx.Star : MiniSfx.Pop, 1f, 0.8f);
                    if (_pour.Level >= CastingPour.Top)
                    {
                        Shake = 14f;
                        Burst(0f, Y(60f), 26, 520f, 9f, 0xFFE27A, 0xFFB03A, 0xE86A1A);
                    }
                    break;
                case Stage.Cool:
                    _t += dt / 1.7f;
                    if (Chance(dt * 22f))
                    {
                        var p = Part(Rand(-90f, 90f), Y(Rand(80f, 200f)), Rand(-20f, 20f), Rand(-190f, -110f), C(0xE8EDF2, 0.35f), Rand(20f, 40f), Rand(0.7f, 1.2f));
                        p.Grow = 2f;
                    }
                    if (_t < 1f) break;
                    Now = Stage.Break;
                    Hint = "Kalıbı kır, çanı çıkar";
                    Status = "Soğudu! Çekiçle vur";
                    break;
                case Stage.Break:
                    if (_hammer >= 0.13f && _hammer - dt < 0.13f) Blow();
                    break;
                default:
                    _t += dt;
                    if (_t > 0.5f) _rise = MathF.Min(1f, _rise + dt / 1.1f);
                    if (_rise >= 1f && _rung < 0f) Status = "Çana vur, sesini duyalım";
                    if (_rung >= 0f)
                    {
                        _rung += dt;
                        _swing *= MathF.Exp(-0.55f * dt);
                        Status = "";
                        Progress = 1f;
                        if (_rung > 2.4f) Finish(Stars == 3 ? 1.0 : Stars == 2 ? 0.78 : 0.45, _pour.Verdict);
                    }
                    break;
            }
        }

        private void Blow()
        {
            _blows++;
            Shake = 12f + _blows * 5f;
            Play(MiniSfx.Thud, 0.8f + 0.1f * _blows, 1f);
            Progress = 0.6f + 0.1f * _blows;
            for (int i = 0; i < 14 + _blows * 8; i++)
            {
                float a = Rand(0f, Tau), v = Rand(120f, 520f);
                Part(_hit.X, _hit.Y, MathF.Cos(a) * v, MathF.Sin(a) * v - 120f, C(Pick(0xDDB87E, 0xB98C52, 0x9A7444, 0xF0D3A0)), Rand(6f, 17f), Rand(0.4f, 0.9f), 1300f).Square = true;
            }
            if (_blows < Blows) return;
            Now = Stage.Ring;
            Hint = "İlk vuruş senin";
            _t = 0f;
            Play(MiniSfx.Whoosh, 0.7f);
            for (int i = 0; i < 40; i++)
                Part(Rand(-330f, 330f), Y(Rand(80f, 760f)), Rand(-300f, 300f), Rand(-380f, 60f), C(Pick(0xDDB87E, 0xB98C52, 0x9A7444, 0x8A5530)), Rand(8f, 24f), Rand(0.6f, 1.2f), 1500f).Square = true;
        }

        // ------------------------------------------------------------------

        protected override void Draw()
        {
            float s = MathF.Max(1f, Height / 1700f);
            D.Part("Kule/foundry", 0f, 0f, 1f, 1f, -510f * s, Height / 2f - 1700f * s, 1020f * s, 1700f * s);
            D.Glow(398f, Height / 2f - 520f * s, 60f, 380f, C(0xFF8A2A, 0.16f + 0.05f * MathF.Sin(Clock * 9f) + 0.03f * MathF.Sin(Clock * 23f)));

            if (Now == Stage.Ring)
            {
                DrawHalves();
                DrawBell();
                return;
            }
            D.Rect(X(130f), Y(50f), 540f * Art, 670f * Art, C(0x120A06));
            DrawMetal();
            float x = X(0f), y = Y(0f);
            D.Part("Kule/mold", 0f, 0f, 1f, 1f, x, y, 800f * Art, 840f * Art);
            if (Now == Stage.Pour)
            {
                DrawLine();
                DrawPot();
            }
            else DrawCracks();
        }

        /// <summary>Huninin altındaki "dolu" çizgisi.</summary>
        private void DrawLine()
        {
            float y = LevelY(1.0), pulse = 0.75f + 0.25f * MathF.Sin(Clock * 5f), near = Clamp01(((float)_pour.Level - 0.7f) * 5f);
            for (int s = -1; s <= 1; s += 2)
            {
                D.Box(s > 0 ? 84f : -84f - 176f, y - 22f, 176f, 44f, 12f, C(TowerArt.Mix(0x2E8F55, 0x57D27F, near * pulse), 0.92f));
                D.Poly(C(TowerArt.Mix(0x2E8F55, 0x57D27F, near * pulse)), s * 86f, y - 16f, s * 62f, y, s * 86f, y + 16f);
                D.Text("TAM DOLU", s * 174f, y, 28, C(White), 0, false, 160f);
            }
            D.Rect(-60f, y - 2f, 120f, 4f, C(0x57D27F, 0.8f));
        }

        private void DrawMetal()
        {
            double level = _pour.Level;
            if (level <= 0.002) return;
            float cool = Now == Stage.Pour ? 0f : Now == Stage.Cool ? Clamp01(_t) : 1f;
            uint deep = C(TowerArt.Mix(0xF07A1A, 0x8A5A20, cool)), hot = C(TowerArt.Mix(0xFFD45A, 0xD29A3E, cool));
            const int n = 26;
            float top = LevelY(level);
            for (int i = 0; i < n; i++)
            {
                double a = level * i / n, b = level * (i + 1) / n;
                float w0 = Half(a), w1 = Half(b), y0 = LevelY(a) + 1f, y1 = LevelY(b);
                D.Poly(TowerColor(deep, hot, (float)i / n), -w0, y0, w0, y0, w1, y1, -w1, y1);
            }
            float w = Half(level);
            if (cool < 1f)
            {
                D.Glow(0f, top + 30f, 20f, w + 90f, C(0xFFE08A, 0.4f * (1f - cool)));
                for (int i = 0; i < 5; i++)
                {
                    float bx = w * 0.8f * MathF.Sin(Clock * 1.3f + i * 2.4f), by = top + 26f + i * 34f % MathF.Max(40f, Y(700f) - top);
                    if (by < Y(690f)) D.Disc(bx * 0.8f, by, 7f + i * 2f, C(0xFFF0B0, 0.35f * (1f - cool)));
                }
                D.Rect(-w, top - 3f, w * 2f, 9f, C(0xFFF6C8, 1f - cool));
            }
        }

        private static uint TowerColor(uint a, uint b, float t)
        {
            uint L(int s) { uint p = a >> s & 255, q = b >> s & 255; return (uint)(p + (q - (float)p) * t) << s; }
            return L(24) | L(16) | L(8) | 255u;
        }

        /// <summary>Boşluğun yarı genişliği; çanın üstünde huni başlar.</summary>
        private static float Half(double level) => level <= 1.0 ? (float)CastingPour.HalfAt(level) * R
            : Lerp(42f, 80f, (float)((level - 1.0) / (CastingPour.Top - 1.0))) * Art;

        private void DrawPot()
        {
            const float s = 0.88f;
            float px = -226f * s, py = _moldTop - 150f, a = (float)_pour.Tilt * 0.9f;
            // Zincir ve kanca
            for (float y = -Height / 2f; y < py - 40f; y += 26f) D.Ring(px, y, 7f, 14f, 6f, C(0x8E99A2));
            D.Disc(px, py - 24f, 17f, C(0x3A4248));
            var spout = new MiniVec(px + (212f * MathF.Cos(a) + 106f * MathF.Sin(a)) * s, py + (212f * MathF.Sin(a) - 106f * MathF.Cos(a)) * s);
            float flow = (float)_pour.Stream;
            if (flow > 0f)
            {
                float end = LevelY(_pour.Level), w = 10f + 22f * flow, x1 = spout.X * 0.25f;
                var pts = _curve;
                pts.Clear();
                for (int i = 0; i <= 12; i++)
                {
                    float t = i / 12f;
                    pts.Add(new MiniVec(Lerp(spout.X - 6f, x1, Ease(t)) + MathF.Sin(Clock * 30f + i) * 1.5f, Lerp(spout.Y, end, t)));
                }
                D.Stroke(pts, false, w + 16f, C(0xFF8A1E, 0.35f));
                D.Stroke(pts, false, w, C(0xFFB43A));
                D.Stroke(pts, false, w * 0.45f, C(0xFFF3B8));
                D.Glow(x1, end, 10f, 90f, C(0xFFE08A, 0.7f));
            }
            D.Img("Kule/pot", px, py, 480f * s, 420f * s, a, 1f, 0.5f, 190f / 420f);
            D.Glow(px, py - 100f, 60f, 260f, C(0xFFA03A, 0.16f));
        }

        private readonly List<MiniVec> _curve = new List<MiniVec>();

        private static readonly float[][] Cracks =
        {
            new[] { -20f, -330f, 40f, -210f, -30f, -120f, 30f, 10f }, new[] { 30f, 10f, -60f, 90f, 10f, 190f, -40f, 330f }, new[] { 40f, -210f, 170f, -250f, 260f, -180f, 340f, -220f },
            new[] { -30f, -120f, -170f, -80f, -240f, -150f, -340f, -110f }, new[] { 30f, 10f, 160f, 60f, 230f, 20f, 345f, 80f }, new[] { -60f, 90f, -180f, 130f, -250f, 80f, -345f, 150f },
        };

        private void DrawCracks()
        {
            var c = MoldPos;
            for (int i = 0; i < Cracks.Length && i < _blows * 2 + 1 && _blows > 0; i++)
            {
                var q = (float[])Cracks[i].Clone();
                for (int k = 0; k < q.Length; k += 2) { q[k] += c.X; q[k + 1] += c.Y; }
                D.Zig(13f, C(0x3A2412), q);
                D.Zig(6f, C(0x120A06), q);
            }
            if (Now != Stage.Break) return;
            // Çekiç: vurunca iner, beklerken sallanır
            float t = _hammer, a = t < 0.13f ? Lerp(-0.9f, 0.15f, t / 0.13f) : t < 0.4f ? Lerp(0.15f, -0.7f, (t - 0.13f) / 0.27f) : -0.7f + 0.08f * MathF.Sin(Clock * 3f);
            float hx = _blows == 0 && t > 1f ? 60f : _hit.X, hy = _blows == 0 && t > 1f ? c.Y - 40f : _hit.Y;
            D.Save();
            D.Translate(hx + 250f, hy + 150f);
            D.Rotate(a);
            D.Box(-262f, -84f, 260f, 26f, 11f, C(0x3A1E0C));
            D.Box(-262f, -86f, 260f, 21f, 10f, C(0xB9793E));
            D.Box(-306f, -146f, 74f, 146f, 13f, C(0x22292E));
            D.Box(-302f, -144f, 66f, 138f, 11f, C(0x8E99A2));
            D.Box(-298f, -140f, 20f, 130f, 8f, C(0xDCE3E8));
            D.Restore();
        }

        /// <summary>Kırılan kalıbın iki yarısı yana devrilir.</summary>
        private void DrawHalves()
        {
            if (_t > 1f) return;
            float t = Smooth(_t), w = 400f * Art, h = 840f * Art;
            for (int s = -1; s <= 1; s += 2)
            {
                D.Save();
                D.Translate(s * (60f + 520f * t), Y(820f) + 200f * t * t);
                D.Rotate(s * 0.9f * t);
                D.Alpha *= 1f - t * t;
                D.Part("Kule/mold", s < 0 ? 0f : 0.5f, 0f, s < 0 ? 0.5f : 1f, 1f, s < 0 ? -w + 60f : -60f, -h * 0.976f, w, h);
                D.Restore();
            }
        }

        private void DrawBell()
        {
            const float s = R / 260f;
            float y = BellPos.Y, up = y - 300f * s, a = MathF.Sin(MathF.Max(0f, _rung) * 5.2f) * 0.2f * _swing * (_rung >= 0f ? 1f : 0f), lit = _rise;
            D.Glow(0f, y, 120f, 460f, C(0xFFD98A, 0.3f * lit));
            if (_rise > 0f)
                for (float cy = -Height / 2f; cy < up + 10f; cy += 30f) D.Ring(0f, cy, 9f, 17f, 7f, C(0x8E99A2));
            if (_rung >= 0f)
                for (int i = 0; i < 4; i++)
                {
                    float q = _rung * 0.9f - i * 0.22f;
                    if (q > 0f && q < 1f) D.Ring(0f, y + 60f, 260f + q * 420f, 260f + q * 420f, 10f * (1f - q) + 2f, C(0xFFE9A8, 0.8f * (1f - q)));
                }
            // Çizimde tepesi 56, gövdenin ortası 380
            D.Img("Kule/bell", 0f, up, 600f * s, 720f * s, a, 1f, 0.5f, 70f / 720f);
        }

        protected override void Over()
        {
            if (Used || Now != Stage.Pour) return;
            Hand(150f, Y(420f), Clock % 1.4f > 0.5f);
        }
    }
}
