using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Pasta-polisaj: basılı tutunca saat dönen keçe çarka değer, gösterge dolar; yeşildeyken bırakınca çizik silinir.
    /// Erken bırakırsan çizik kalır, fazla tutarsan metal yanar. İki derin, üç ince çizik.
    /// </summary>
    public sealed class MiniPolish : MiniPlay
    {
        public sealed class Mark
        {
            public bool Deep, Burnt;
            public float Angle, Radius; // saatin üstündeki yeri (çizim birimi)
            public float Alpha = 1f, Shine;
        }

        private static readonly float[] Speeds = { 0.5f, 0.58f, 0.7f, 0.82f, 0.95f };
        private static readonly float[] Widths = { 0.22f, 0.2f, 0.17f, 0.155f, 0.14f };

        private readonly MiniWatch _watch;
        public readonly List<Mark> Marks = new List<Mark>();
        public int Index { get; private set; }
        /// <summary>Gösterge (0-1) ve yeşil bölgesi.</summary>
        public float Value { get; private set; }
        public float ZoneCenter { get; private set; }
        public float ZoneWidth { get; private set; }
        public float Errors { get; private set; }
        /// <summary>Şu an basılabilir mi (iki çizik arasında kısa ara var)?</summary>
        public bool Ready => _done < 0f && _gap <= 0f;
        public override bool Clean => Errors <= 0f;

        private bool _press;
        private float _dip, _rot, _wheel, _acc, _gap, _done = -1f, _heat;
        private float _s = 1f, _wheelY, _homeY, _r = 270f, _u = 470f / 380f;

        public MiniPolish(MiniWatch watch, int seed) : base(seed)
        {
            _watch = watch;
            Limit = 50f;
            Fast = 17f;
            Slow = 38f;
            Hint = "Basılı tut: çizik çarkta silinir. Gösterge yeşildeyken bırak!";
            Status = "Basılı tut, saat çarka değsin.";
            float start = Rand(0f, Tau);
            for (int i = 0; i < 5; i++)
            {
                float a = start + (i * 2 % 5) / 5f * Tau + Rand(-0.2f, 0.2f);
                float reach = _watch.Reach(MathF.Cos(a), MathF.Sin(a));
                Marks.Add(new Mark { Deep = i < 2, Angle = a, Radius = MathF.Min(i % 2 == 1 ? 114f : 133f, reach * 0.84f) });
            }
            NewZone();
            _rot = Target - 1.4f;
        }

        private Mark Now => Marks[Math.Min(Index, Marks.Count - 1)];

        /// <summary>Sıradaki çiziği çarkın üstüne getiren açı.</summary>
        private float Target => MathF.PI / 2f - Now.Angle;

        private float ContactY => _wheelY - _r + 14f;

        private void NewZone()
        {
            ZoneCenter = Rand(0.6f, 0.8f);
            ZoneWidth = Widths[Index];
        }

        protected override void Layout()
        {
            _s = Clamp(Height / 1288f, 0.8f, 1.2f); // kısa sahnede her şey küçülür, göstergenin tepesi kesilmez
            _r = 270f * _s;
            _u = 470f * _s / 380f;
            _wheelY = Height / 2f - 365f * _s;
            _homeY = _wheelY - _r - 235f * _s - 34f * _s;
        }

        protected override void Down(MiniVec p)
        {
            if (Ready) _press = true;
        }

        protected override void Up(MiniVec p)
        {
            if (_press) Release();
            _press = false;
        }

        private void Next()
        {
            Index++;
            _gap = 0.55f;
            Progress = Index / (float)Marks.Count;
            if (Index < Marks.Count)
            {
                NewZone();
                return;
            }
            _done = 0f;
            Play(MiniSfx.Ding, 1.3f);
            Status = "Ayna gibi!";
            Twinkle(0f, _homeY, 18, 220f);
        }

        private void Release()
        {
            if (_done >= 0f || Value < 0.03f) return;
            var m = Now;
            float q = MathF.Abs(Value - ZoneCenter) / (ZoneWidth / 2f);
            if (q <= 1f)
            {
                bool best = q < 0.42f;
                _acc += best ? 1f : 0.84f;
                m.Alpha = 0f;
                m.Shine = 1f;
                Status = best ? "Tam kıvamında, iz kalmadı!" : "Güzel, çizik silindi.";
                Play(MiniSfx.Star, best ? 1.25f : 1f);
                Burst(0f, ContactY, best ? 26 : 14, 480f, 9f, GoldLight, White);
                if (best) Twinkle(0f, ContactY - 60f, 7, 110f);
                Next();
                Value = 0f;
            }
            else if (Value < ZoneCenter)
            {
                Errors += 0.5f;
                m.Alpha = MathF.Min(m.Alpha, 1f - Value * 0.7f);
                Play(MiniSfx.Tick, 0.6f);
                Status = "Erken bıraktın, çizik duruyor. Yeniden bas.";
                _gap = 0.12f;
            }
            else Burnt(m);
        }

        private void Burnt(Mark m)
        {
            Errors += 1f;
            _acc += 0.25f;
            m.Alpha = 0f;
            m.Burnt = true;
            _press = false;
            Wrong("Fazla tuttun, metal ısındı! Daha erken bırak.");
            for (int i = 0; i < 14; i++)
            {
                var p = Part(Rand(-60f, 60f), ContactY, Rand(-40f, 40f), Rand(-260f, -90f), C(0x8A7B70), Rand(14f, 28f), Rand(0.6f, 1.1f));
                p.Alpha = 0.5f;
                p.Grow = 1.6f;
            }
            string said = Status;
            Next();
            if (_done < 0f) Status = said;
            Value = 0f;
        }

        protected override void Tick(float dt)
        {
            _gap -= dt;
            bool on = _press && _done < 0f;
            _dip = Approach(_dip, on ? 1f : 0f, dt * (on ? 7f : 5f));
            _wheel += dt * (on ? 15f : 9f) * (1f - _dip * 0.12f);
            SetLoop(MiniLoop.Wheel, on ? 0.35f + 0.65f * _dip : 0.22f, on ? 1f + Value * 0.5f : 0.7f);
            if (_done < 0f) _rot += Turn(_rot, Target) * Rate(9f, dt);

            if (on && _dip > 0.85f)
            {
                var m = Now;
                Value += dt * Speeds[Index] * (0.8f + Value * 0.45f);
                m.Alpha = MathF.Max(0.12f, 1f - Value / ZoneCenter * 0.85f);
                for (int i = 0; i < 2; i++)
                    Part(Rand(-24f, 24f), ContactY, Rand(420f, 980f), Rand(-330f, 40f), C(Pick(0xFFE28A, 0xFFB43C, 0xFFF6D0)), Rand(3f, 7f),
                        Rand(0.2f, 0.42f), 1500f).Square = true;
                if (Value >= 1f) Burnt(m);
                else Status = Value > ZoneCenter - ZoneWidth / 2f ? "Şimdi bırak!" : m.Deep ? "Derin çizik: biraz sabır…" : "Tut… tut…";
            }
            else if (!on) Value = Approach(Value, 0f, dt * 2.4f);

            _heat = Lerp(_heat, on ? Clamp01((Value - 0.45f) * 1.6f) : 0f, Rate(8f, dt));
            foreach (var m in Marks) m.Shine = MathF.Max(0f, m.Shine - dt * 0.9f);
            if (_done < 0f) return;
            _done += dt;
            _rot += dt * 7f * MathF.Max(0f, 1f - _done);
            Progress = 1f;
            if (_done > 1.35f)
                Finish(0.7f * _acc / Marks.Count + 0.3f * TimeScore(Fast, Slow) - Errors * 0.04f,
                    Errors > 0f ? "Yeşilde bırakırsan üç yıldız senin." : "Çizikten eser kalmadı.");
        }

        // ------------------------------------------------------------------

        protected override void Draw()
        {
            D.Img("Mini/pol_bench", 0f, 0f, 1000f, Height);
            // Çizik kenara yakınsa az, ortaya yakınsa çok iner
            float y = _homeY + _dip * (120f * _s + (133f - Now.Radius) * _u) + (_done >= 0f ? Ease(_done * 2f) * -14f : 0f);
            D.Img("Mini/pol_motor", 0f, _wheelY + 148f * _s, 900f * _s, 414f * _s);
            D.Img("Mini/pol_arm", 0f, y - 188f * _s, 200f * _s, 700f * _s, 0f, 1f, 0.5f, 1f);

            D.Save();
            D.Translate(0f, y);
            D.Save();
            D.Rotate(_rot);
            D.Img("UI/shadow", 0f, 10f, 388f * _u, 388f * _u, 0f, 0.5f);
            _watch.Head(D, 0f, 0f, _u);
            foreach (var m in Marks)
            {
                D.Save();
                D.Rotate(m.Angle);
                D.Translate(m.Radius * _u, 0f);
                D.Rotate(MathF.PI / 2f);
                if (m.Burnt) D.Img("Mini/burn", 0f, 0f, 170f * _s, 85f * _s, 0f, 0.85f);
                if (m.Alpha > 0f) D.Img(m.Deep ? "Mini/scratch_deep" : "Mini/scratch_fine", 0f, 0f, 190f * _s, 80f * _s, 0f, m.Alpha);
                if (m.Shine > 0f) D.Glow(0f, 0f, 0f, 80f * _s, C(White, m.Shine * 0.9f));
                D.Restore();
            }
            D.Restore();
            if (_done >= 0f) Gleam(0f, 0f, Round, 150f * _u, (_done - 0.35f) / 0.8f);
            D.Restore();

            if (_heat > 0.02f) D.Glow(0f, ContactY - 20f, 0f, 190f * _s, C(0xFF6A1C, 0.75f * _heat));
            // Sıradaki çiziğin yeri
            if (Ready && !_press)
                D.Ring(0f, y + Now.Radius * _u, 112f * _s, 48f * _s, 6f, C(GoldLight, 0.55f + 0.35f * MathF.Sin(Clock * 7f)));
            D.Img("Mini/pol_wheel", 0f, _wheelY, _r * 2f, _r * 2f, _wheel);
            D.Disc(0f, _wheelY, 9f, C(0xDDE3E8));
        }

        private const float Gauge0 = MathF.PI * 0.93f, Gauge1 = MathF.PI * 2.07f;

        private void GaugeArc(float r, float y, float from, float to, int rgb, float width, float alpha = 1f, bool round = false) =>
            D.Arc(0f, y, r, width, Lerp(Gauge0, Gauge1, Clamp01(from)), Lerp(Gauge0, Gauge1, Clamp01(to)), C(rgb, alpha), round);

        protected override void Over()
        {
            if (_done >= 0f) return;
            float r = 291f * _s, y = _homeY + 10f, w = 44f * _s, half = ZoneWidth / 2f;
            GaugeArc(r, y, 0f, 1f, Black, w + 20f, 0.45f, true);
            GaugeArc(r, y, 0f, 1f, 0x120C08, w + 8f, 1f, true);
            GaugeArc(r, y, 0f, 1f, 0x6B5543, w - 6f, 1f, true);
            GaugeArc(r, y, ZoneCenter + half, 0.985f, Red, w - 6f);
            GaugeArc(r, y, ZoneCenter - half, ZoneCenter + half, Green, w - 6f);
            GaugeArc(r, y, ZoneCenter - half * 0.42f, ZoneCenter + half * 0.42f, 0x8CF0AE, w - 6f);
            if (Value > 0f) GaugeArc(r, y, 0f, Value, White, 12f, 0.35f);
            float a = Lerp(Gauge0, Gauge1, Value), c = MathF.Cos(a), s = MathF.Sin(a);
            D.Zig(20f, C(Black, 0.5f), c * (r - 40f), y + s * (r - 40f), c * (r + 40f), y + s * (r + 40f));
            D.Zig(12f, C(White), c * (r - 40f), y + s * (r - 40f), c * (r + 40f), y + s * (r + 40f));
            for (int k = 0; k < Marks.Count; k++)
            {
                float x = -AreaWidth / 2f + 62f + k * 52f, yy = -Height / 2f + 50f;
                D.Disc(x, yy, 21f, C(Black, 0.5f));
                D.Disc(x, yy, 15f, C(k < Index ? Marks[k].Burnt ? Red : Green : k == Index ? GoldLight : 0x6B5543));
            }
            if (!Used) Hand(150f, _wheelY + 40f, Clock % 1.9f < 1.2f);
        }
    }
}
