using System;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Kulenin kadranı altı dilim hâlinde atölyeye geldi: dilimler sandıkta yan yatmış durur, çemberdeki yerine sürüklenir.
    /// Çembere yaklaşınca dilim oraya göre döner; rakamları düz duruyorsa yeri orasıdır. Sonra ibreler göbeğe takılır.
    /// </summary>
    public sealed class MiniDial : MiniPlay
    {
        public const int Slices = 6;
        private const float R = 300f, Loose = 0.62f, Span = Tau / Slices, Half = 372f / 760f;

        private sealed class Slice
        {
            public int Index, Spot;       // kadrandaki yeri; sandıktaki gözü
            public float X, Y, Rot, Size = Loose;
            public bool Set;
            public float Flash;
        }

        private readonly TowerState _t;
        private readonly Slice[] _slices = new Slice[Slices];
        private Slice _held;
        private bool _hands, _heldHands;    // ibreler takıldı / elde
        private MiniVec _handPos;
        private float _cy, _boxY, _t2, _spin;
        private int _wrong;

        public MiniDial(TowerState tower, int seed) : base(seed)
        {
            _t = tower;
            Limit = 1e9f;
            Hint = "Dilimleri yerine koy";
            var order = new[] { 0, 1, 2, 3, 4, 5 };
            Shuffle(order);
            for (int i = 0; i < Slices; i++) _slices[i] = new Slice { Index = i, Spot = order[i], Rot = -Mid(i) };
        }

        /// <summary>Dilimin ortasının tepeye göre açısı: i. dilimde 2i ve 2i+1 saatleri var.</summary>
        private static float Mid(int i) => i * Span + Span / 4f;

        public int Mistakes => _wrong;
        public bool Complete { get { foreach (var s in _slices) if (!s.Set) return false; return true; } }
        public bool IsSet(int i) => _slices[i].Set;
        public MiniVec SlicePos(int i) => new MiniVec(_slices[i].X, _slices[i].Y);
        /// <summary>k. gözün ortası.</summary>
        public MiniVec SlotPos(int k) => new MiniVec(MathF.Sin(Mid(k)) * R * 0.62f, _cy - MathF.Cos(Mid(k)) * R * 0.62f);
        public MiniVec HandsPos => _handPos;
        public MiniVec Center => new MiniVec(0f, _cy);

        protected override void Layout()
        {
            float margin = Clamp((Height - 1190f) / 2f, 0f, 200f), low = Clamp((Height - 1500f) / 2f, 0f, 110f);
            _cy = -Height / 2f + margin + 350f;
            _boxY = MathF.Min(_cy + 610f + low, Height / 2f - 236f);
            foreach (var s in _slices) if (!s.Set && s != _held) { var h = Home(s); s.X = h.X; s.Y = h.Y; }
            if (!_heldHands && !_hands) _handPos = new MiniVec(0f, _boxY + 20f);
        }

        private MiniVec Home(Slice s) => new MiniVec((s.Spot % 3 - 1) * 262f, _boxY + (s.Spot / 3 == 0 ? -106f : 106f));

        protected override void Down(MiniVec p)
        {
            if (Complete)
            {
                if (!_hands && MathF.Abs(p.X - _handPos.X) < 260f && MathF.Abs(p.Y - _handPos.Y) < 120f) { _heldHands = true; Play(MiniSfx.Pop, 1.2f, 0.5f); }
                return;
            }
            float best = 140f;
            foreach (var s in _slices)
            {
                float d = MiniVec.Dist(p.X, p.Y, s.X, s.Y);
                if (s.Set || d >= best) continue;
                best = d;
                _held = s;
            }
            if (_held != null) Play(MiniSfx.Pop, 1.1f, 0.5f);
        }

        protected override void Move(MiniVec p, MiniVec d)
        {
            if (_heldHands) { _handPos = new MiniVec(_handPos.X + d.X, _handPos.Y + d.Y); return; }
            if (_held == null) return;
            _held.X += d.X;
            _held.Y += d.Y;
        }

        /// <summary>Dilimin üstünde durduğu göz (-1: çemberin dışında).</summary>
        private int SlotAt(Slice s)
        {
            float dx = s.X, dy = s.Y - _cy, d = MathF.Sqrt(dx * dx + dy * dy);
            if (d > R * 1.12f || d < 24f) return -1;
            float a = MathF.Atan2(dx, -dy) - Span / 4f + Span / 2f;
            a = (a % Tau + Tau) % Tau;
            return (int)(a / Span) % Slices;
        }

        protected override void Up(MiniVec p)
        {
            if (_heldHands)
            {
                _heldHands = false;
                if (MiniVec.Dist(_handPos, Center) < 150f)
                {
                    _hands = true;
                    _handPos = Center;
                    Status = "";
                    Play(MiniSfx.Thud, 1.3f);
                    Play(MiniSfx.Ding, 1f, 0.6f);
                    Twinkle(0f, _cy, 16, 240f);
                }
                return;
            }
            var s = _held;
            _held = null;
            if (s == null) return;
            int k = SlotAt(s);
            if (k < 0) return;
            if (k != s.Index)
            {
                bool taken = false;
                foreach (var o in _slices) if (o.Set && o.Index == k) taken = true;
                if (!taken) _wrong++;
                Wrong(taken ? "Orası dolu" : "Rakamları düz durmadı", 9f);
                return;
            }
            s.Set = true;
            s.Flash = 1f;
            Play(MiniSfx.Thud, 1.2f, 0.8f);
            Play(MiniSfx.Ding, 0.9f + 0.1f * Count(), 0.4f);
            var q = SlotPos(k);
            Twinkle(q.X, q.Y, 7, 80f);
            Status = "";
            if (!Complete) return;
            Hint = "İbreleri göbeğe tak";
            Status = "Kadran bütün oldu!";
        }

        private int Count()
        {
            int n = 0;
            foreach (var s in _slices) if (s.Set) n++;
            return n;
        }

        protected override void Tick(float dt)
        {
            Progress = Count() / 7f + (_hands ? 1f / 7f : 0f);
            foreach (var s in _slices)
            {
                s.Flash = MathF.Max(0f, s.Flash - dt * 2.2f);
                float x = s.X, y = s.Y, rot = -Mid(s.Index), size = Loose;
                if (s.Set)
                {
                    var q = SlotPos(s.Index);
                    x = q.X;
                    y = q.Y;
                    rot = 0f;
                    size = 1f;
                }
                else if (s == _held)
                {
                    int k = SlotAt(s);
                    size = k >= 0 ? 0.94f : 0.74f;
                    if (k >= 0) rot = Mid(k) - Mid(s.Index);
                }
                else
                {
                    var h = Home(s);
                    x = h.X;
                    y = h.Y;
                }
                s.X = Lerp(s.X, x, Rate(s == _held ? 0f : 13f, dt));
                s.Y = Lerp(s.Y, y, Rate(s == _held ? 0f : 13f, dt));
                s.Size = Lerp(s.Size, size, Rate(14f, dt));
                s.Rot += Turn(s.Rot, rot) * Rate(14f, dt);
            }
            if (!Complete) return;
            if (!_hands)
            {
                if (_heldHands) return;
                _handPos = new MiniVec(Lerp(_handPos.X, 0f, Rate(10f, dt)), Lerp(_handPos.Y, _boxY + 20f, Rate(10f, dt)));
                return;
            }
            _t2 += dt;
            _spin = Ease(_t2 / 1.6f);
            if (_t2 < 1.6f && (int)(_t2 * 12f) != (int)((_t2 - dt) * 12f)) Play(MiniSfx.Tick, 1.2f, 0.4f);
            if (_t2 >= 1.6f && _t2 - dt < 1.6f)
            {
                Play(MiniSfx.Fanfare, 1.1f, 0.6f);
                Burst(0f, _cy, 30, 700f, 11f, GoldLight, White, 0x79A6DC, 0xF08A9A);
            }
            if (_t2 > 2.8f) Finish(_wrong <= 1 ? 1.0 : _wrong <= 3 ? 0.78 : 0.45, _wrong == 0 ? "Tek hata yapmadan birleştirdin!" : "Kadran bütün oldu.");
        }

        // ------------------------------------------------------------------

        protected override void Draw()
        {
            float top = _cy - 730f;
            D.Rect(-512f, top + 1690f, 1024f, MathF.Max(0f, Height / 2f - top - 1690f) + 4f, C(0x7E5E3A), C(0x5E4428));
            D.Part("Kule/hall", 0f, 0f, 1f, 1f, -510f, top, 1020f, 1700f);

            int tone = TowerArt.Tones[_t.Choice(TowerPart.Susleme)], dark = TowerArt.Mix(tone, 0x2A1408, 0.55f);
            // Çember: dilimlerin yatağı
            D.Disc(8f, _cy + 16f, R + 42f, C(0x000000, 0.3f));
            D.Disc(0f, _cy, R + 38f, C(dark));
            D.Disc(0f, _cy - 3f, R + 34f, C(tone));
            D.Disc(0f, _cy, R + 10f, C(dark));
            D.Disc(0f, _cy, R + 4f, C(0x5E4A38));
            for (int i = 0; i < Slices; i++)
            {
                float a = Mid(i) - Span / 2f;
                D.Zig(4f, C(0x8A7258), 0f, _cy, MathF.Sin(a) * R, _cy - MathF.Cos(a) * R);
            }
            for (int i = 0; i < 60; i++)
            {
                float a = i * Tau / 60f, r1 = R + 22f, r0 = i % 5 == 0 ? R + 13f : R + 17f;
                D.Zig(i % 5 == 0 ? 5f : 3f, C(dark), MathF.Sin(a) * r0, _cy - MathF.Cos(a) * r0, MathF.Sin(a) * r1, _cy - MathF.Cos(a) * r1);
            }
            // Sandık
            if (!_hands)
            {
                float a = Complete ? 0.94f : 1f;
                D.Box(-410f, _boxY - 216f, 820f, 446f, 26f, C(0x000000, 0.3f * a));
                D.Box(-410f, _boxY - 226f, 820f, 446f, 26f, C(0x6B4022, a));
                D.Box(-398f, _boxY - 216f, 796f, 424f, 20f, C(0xA8703C, a));
                D.Box(-384f, _boxY - 202f, 768f, 396f, 14f, C(0x3E2817, a));
                for (int i = 0; i < 26; i++)
                {
                    float x = -372f + i * 137 % 744, y = _boxY - 190f + i * 83 % 372;
                    D.Zig(4f, C(i % 2 == 0 ? 0xE2C27A : 0xC79A4E, 0.5f), x, y, x + 34f - i % 3 * 30f, y + 16f);
                }
            }
            foreach (var s in _slices) if (s.Set) Piece(s);
            foreach (var s in _slices) if (!s.Set && s != _held) Piece(s);
            if (Complete)
            {
                D.Disc(0f, _cy, 10f, C(0x59626A));
                if (_hands)
                {
                    float f = 1f - _spin;
                    TowerArt.Hands(D, _t.Choice(TowerPart.Kadran), 0f, _cy, R, 10.15f + 12f * f, 9f + 180f * f);
                    if (_t2 > 1.5f) Gleam(0f, _cy, Round, R, Clamp01((_t2 - 1.5f) / 0.9f), 0.6f);
                }
                else
                {
                    D.Save();
                    D.Translate(_handPos.X, _handPos.Y);
                    D.Rotate(_heldHands ? 0f : -0.9f);
                    TowerArt.Hands(D, _t.Choice(TowerPart.Kadran), 7f, 12f, R * 0.95f, 10.15f, 9f, 0x20140C);
                    TowerArt.Hands(D, _t.Choice(TowerPart.Kadran), 0f, 0f, R * 0.95f, 10.15f, 9f);
                    D.Restore();
                }
            }
            if (_held != null) Piece(_held);
        }

        private void Piece(Slice s)
        {
            string art = "Kule/dial" + _t.Choice(TowerPart.Kadran);
            float a0 = Mid(s.Index) - Span / 2f - Tau / 4f, a1 = a0 + Span, mx = MathF.Sin(Mid(s.Index)) * R * 0.62f, my = -MathF.Cos(Mid(s.Index)) * R * 0.62f;
            D.Save();
            D.Translate(s.X, s.Y);
            D.Rotate(s.Rot);
            D.Scale(s.Size, s.Size);
            if (!s.Set) D.Slice(art, -mx + 9f, -my + 14f, R, Half, a0, a1, 0x00000055u);
            D.Slice(art, -mx, -my, R, Half, a0, a1);
            uint edge = C(s.Set ? 0xFFFFFF : 0x3A2A1C, s.Set ? s.Flash : 0.85f);
            if (!s.Set || s.Flash > 0f)
            {
                D.Zig(5f, edge, -mx + MathF.Cos(a0) * R, -my + MathF.Sin(a0) * R, -mx, -my, -mx + MathF.Cos(a1) * R, -my + MathF.Sin(a1) * R);
                D.Arc(-mx, -my, R, 6f, a0, a1, edge);
            }
            D.Restore();
        }

        protected override void Over()
        {
            if (Complete && !_hands) D.Glow(0f, _cy, 20f, 66f + 14f * MathF.Sin(Clock * 5f), C(GoldLight, 0.5f));
        }
    }
}
