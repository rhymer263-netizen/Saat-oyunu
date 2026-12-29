using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Söküm makinesinin çalışması (seyirlik): saatler huniden düşer, camın arkasında çarklar döner, parçalar gözlere
    /// dökülür. Kırılan parça duman olur, taklit saat geri fırlar. Ekrana dokunmak makineyi hızlandırır.
    /// </summary>
    public sealed class MiniDismantler : MiniPlay
    {
        private sealed class Bit
        {
            public string Model;
            public PartKind Kind;
            public float X, Y, Vx, Vy, Rot, Spin, T, GoalX, GoalY;
            public bool Broken, Home;
        }

        private readonly List<ShopGame.MachineResult> _jobs;
        private readonly List<MiniWatch> _watches = new List<MiniWatch>();
        private readonly List<Bit> _bits = new List<Bit>();
        private readonly int[] _count = new int[Crafting.PartCount];
        private int _at;
        private float _t, _gear, _heat, _end, _boost;
        private bool _spat;

        public MiniDismantler(IList<ShopGame.MachineResult> jobs, int seed) : base(seed)
        {
            _jobs = new List<ShopGame.MachineResult>(jobs);
            foreach (var j in _jobs) _watches.Add(new MiniWatch(j.Model));
            Limit = 600f;
            Hint = "Dokunursan daha hızlı çalışır.";
            Status = "Makine ısınıyor…";
        }

        /// <summary>Kaçıncı saatte.</summary>
        public int Index => _at;

        private float S => MathF.Min(0.98f, (Height - 190f) / 1100f);
        private float My => Height / 2f - 565f * S;
        private MiniVec M(float x, float y) => new MiniVec((x - 500f) * S, My + (y - 550f) * S); // makine çiziminin pikseli
        private static float BinX(int kind) => 199f + kind * 150f;

        protected override void Down(MiniVec p)
        {
            _boost = 1f;
            Play(MiniSfx.Tick, 1.4f, 0.5f);
        }

        protected override void Tick(float dt)
        {
            _boost = MathF.Max(0f, _boost - dt * 0.7f);
            float speed = 1f + _boost * 2.2f, was = _t;
            dt *= speed;
            bool busy = _at < _jobs.Count;
            _heat = Approach(_heat, busy ? 1f : 0f, dt * 1.5f);
            _gear += dt * _heat * 4f;
            SetLoop(MiniLoop.Wheel, 0.35f * _heat, 0.7f + _heat * 0.25f + _boost * 0.2f);
            foreach (var b in _bits)
            {
                b.T += dt;
                if (b.Home) continue;
                if (b.Broken)
                {
                    b.X += b.Vx * dt;
                    b.Y += b.Vy * dt;
                    b.Vy += 1500f * dt;
                    b.Rot += b.Spin * dt;
                    continue;
                }
                float k = Clamp01(b.T / 0.55f);
                if (k < 1f) continue;
                b.Home = true;
                _count[(int)b.Kind]++;
                Play(MiniSfx.Tick, 0.9f + (int)b.Kind * 0.12f, 0.6f);
                Twinkle(b.GoalX, b.GoalY, 2, 30f);
            }
            _bits.RemoveAll(b => b.Broken && b.T > 1.2f);
            if (!busy)
            {
                _end += dt;
                Progress = 1f;
                Status = "Bitti, parçalar kutuda!";
                if (_end > 1.1f) Finish(1.0, "");
                return;
            }
            var job = _jobs[_at];
            _t += dt;
            Status = (_at + 1) + "/" + _jobs.Count + "  ·  " + job.Model.FullName;
            Progress = (_at + Clamp01(_t / 2f)) / _jobs.Count;
            if (was < 0.55f && _t >= 0.55f)
            {
                Play(MiniSfx.Thud, 0.9f, 0.6f);
                Shake = 5f;
            }
            if (_t > 0.6f && _t < 1.5f && Chance(dt * 14f)) Play(MiniSfx.Tick, Rand(0.7f, 1.3f), 0.35f);
            if (job.Fake)
            {
                if (was < 1.1f && _t >= 1.1f)
                {
                    Play(MiniSfx.Buzz);
                    Shake = 14f;
                    _spat = true;
                }
            }
            else
                for (int k = 0; k < Crafting.PartCount; k++)
                {
                    float at = 1.05f + k * 0.13f;
                    if (was >= at || _t < at) continue;
                    var kind = (PartKind)k;
                    var from = M(500f, 640f);
                    bool broken = !job.Kept.Contains(kind);
                    var to = M(BinX(k), 862f);
                    _bits.Add(new Bit
                    {
                        Model = Donor(job.Model, kind), Kind = kind, X = from.X, Y = from.Y, GoalX = to.X + Rand(-14f, 14f), GoalY = to.Y + Rand(-12f, 12f),
                        Broken = broken, Vx = Rand(-420f, 420f), Vy = Rand(-900f, -600f), Spin = Rand(-9f, 9f), Rot = Rand(-0.4f, 0.4f),
                    });
                    if (!broken) continue;
                    Play(MiniSfx.Pop, 0.6f, 0.6f);
                    Burst(from.X, from.Y, 12, 360f, 12f, 0x8A7A6A, 0x5A4A3C, 0xB9A98F);
                }
            if (_t < 2.05f) return;
            _t = 0f;
            _spat = false;
            _at++;
        }

        private static string Donor(WatchModel m, PartKind kind)
        {
            var c = Crafting.IsCustom(m) ? Crafting.Parse(m.Id) : null;
            return c != null ? c.Parts[(int)kind] : m.Id;
        }

        protected override void Draw()
        {
            D.Img("Mini/pol_bench", 0f, 0f, 1010f, MathF.Max(Height, 1515f));
            float jig = _heat * MathF.Sin(Clock * 60f) * 1.8f * (1f + _boost);
            // Sıradaki saat huniye düşer
            bool busy = _at < _jobs.Count;
            if (busy && _t < 0.55f)
            {
                float k = _t / 0.55f, w = 210f * S;
                var h = M(500f, 60f);
                float y = Lerp(-Height / 2f - 160f, h.Y - 20f, k * k);
                D.Save();
                D.Alpha *= Clamp01((0.55f - _t) / 0.08f);
                _watches[_at].Full(D, h.X, y, w * (1f - 0.35f * k), 0.5f - k * 0.8f);
                D.Restore();
            }
            D.Save();
            D.Translate(jig, 0f);
            D.Img("Mini/sokmatik", 0f, My, 1000f * S, 1100f * S);
            DrawWindow(busy);
            DrawLamps(busy);
            for (int k = 0; k < Crafting.PartCount; k++)
            {
                var p = M(BinX(k), 862f);
                D.Text(k == (int)PartKind.Ibre ? "İbre" : Crafting.PartNames[k], p.X, p.Y + 116f * S, (int)(24f * S), C(Warm), 0, false, 146f * S);
            }
            foreach (var b in _bits)
            {
                float k = Clamp01(b.T / 0.55f), x = b.X, y = b.Y, s = 104f * S;
                if (!b.Broken)
                {
                    x = b.Home ? b.GoalX : Lerp(b.X, b.GoalX, k);
                    y = b.Home ? b.GoalY : Lerp(b.Y, b.GoalY, k) - MathF.Sin(k * MathF.PI) * 90f * S;
                }
                D.Save();
                D.Alpha *= b.Broken ? 1f - Clamp01(b.T / 1.1f) : 1f;
                D.Translate(x, y);
                D.Rotate(b.Broken ? b.Rot : b.Rot * (1f - k) * 6f + b.Rot * 0.5f);
                MiniWatch.Thumb(D, b.Model, b.Kind, 0f, 0f, s, s, b.Broken ? C(0x8A6A5A) : MiniDraw.White);
                D.Restore();
            }
            for (int k = 0; k < Crafting.PartCount; k++)
            {
                if (_count[k] == 0) continue;
                var p = M(BinX(k) + 46f, 806f);
                D.Disc(p.X, p.Y, 25f * S, C(Green));
                D.Text(_count[k].ToString(), p.X, p.Y, (int)(30f * S), C(White), 0, false);
            }
            D.Restore();
            if (_spat && busy)
            {
                // Taklit: huniden geri fırlar
                float k = Clamp01((_t - 1.1f) / 0.9f);
                var h = M(500f, 60f);
                float x = h.X + 330f * k, y = h.Y - MathF.Sin(k * MathF.PI) * 330f * S + k * 160f;
                _watches[_at].Full(D, x, y, 170f * S, k * 5f);
                D.Box(-180f, h.Y - 250f * S, 360f, 84f, 24f, C(0xB03A2E));
                D.Text("TAKLİT!", 0f, h.Y - 250f * S + 42f, 50, C(White));
            }
        }

        private void DrawWindow(bool busy)
        {
            var c = M(500f, 498f);
            float s = S;
            void Gear(string art, float x, float y, float w, float turn) => D.Img(art, c.X + x * s, c.Y + y * s, w * s, w * s, turn);
            Gear("Mini/g28", -140f, 34f, 250f, _gear);
            Gear("Mini/g22", 76f, 60f, 200f, -_gear * 28f / 22f);
            Gear("Mini/g16", 168f, -70f, 150f, _gear * 28f / 16f);
            if (busy && _t > 0.55f && _t < 1.6f)
            {
                // İçeride dağılan saat
                float k = (_t - 0.55f) / 1.05f;
                var job = _jobs[_at];
                for (int i = 0; i < Crafting.PartCount; i++)
                {
                    float a = i * Tau / 5f + _t * 5f, r = 20f + 90f * k;
                    D.Save();
                    D.Alpha *= job.Fake ? 0.4f : 1f - Clamp01(k * 1.6f - 0.6f);
                    D.Translate(c.X + MathF.Cos(a) * r * s, c.Y + MathF.Sin(a) * r * 0.7f * s);
                    D.Rotate(a * 1.5f);
                    MiniWatch.Thumb(D, Donor(job.Model, (PartKind)i), (PartKind)i, 0f, 0f, 120f * s, 120f * s);
                    D.Restore();
                }
            }
            // Camın parlaması
            D.Poly(C(White, 0.1f), c.X - 220f * s, c.Y - 176f * s, c.X - 90f * s, c.Y - 176f * s, c.X - 210f * s, c.Y + 176f * s, c.X - 244f * s, c.Y + 176f * s);
        }

        private void DrawLamps(bool busy)
        {
            bool bad = _spat;
            for (int i = 0; i < 3; i++)
            for (int side = 0; side < 2; side++)
            {
                var p = M(side == 0 ? 144f : 856f, 458f + i * 57f);
                bool on = busy && (bad || (int)(Clock * 6f) % 3 == i);
                int col = bad ? 0xFF5A4A : i == 0 ? 0x7CE09D : i == 1 ? GoldLight : 0x7CC8FF;
                if (on) D.Glow(p.X, p.Y, 14f * S, 60f * S, C(col, 0.6f));
                D.Disc(p.X, p.Y, 20f * S, C(on ? col : 0x2A0E08));
                D.Disc(p.X - 6f * S, p.Y - 6f * S, 6f * S, C(White, on ? 0.8f : 0.2f));
            }
        }
    }
}
