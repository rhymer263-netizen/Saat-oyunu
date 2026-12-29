using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Söküm makinesi: saat cam odadaki döner tablaya iner, kolu çekince iki kıskaç kavrar, ışıklı çubuk baştan aşağı tarar,
    /// saat gözünün önünde kat kat açılır ve parçalar üstten alta birer birer çekmecelere uçar. Kırılan parça duman olur;
    /// taklit çıkanı yaylı boks eldiveni dışarı atar. Makine çalışırken dokunmak onu hızlandırır, kol basılı kalırsa durmaz.
    /// </summary>
    public sealed class MiniDismantler : MiniPlay
    {
        private sealed class Bit
        {
            public string Model;
            public PartKind Kind;
            public float X, Y, Vx, Vy, Rot, Spin, T, GoalX, GoalY, Size;
            public bool Broken, Home;
        }

        private const float Enter = 0.42f;                              // saat tablaya iner
        private const float Caught = 0.3f, Scanned = 0.78f, Opened = 1.2f; // kolu çektikten sonra: kavrandı, tarandı, açıldı
        private const float First = 1.36f, Beat = 0.19f, Next = 2.62f;  // parçalar uçar; sıradaki saat
        private const float Flat = 0.38f, U = 0.92f;                    // havadaki katların basıklığı, saatin boyu
        private const float Cx = 450f, Cy = 596f;                       // cam odanın ortası (makine çiziminin pikseli)

        // Üstten alta sökülme sırası (makine katı seçilmez, kasayla birlikte gider)
        private static readonly PartKind[] Peel = { PartKind.Bezel, PartKind.Ibre, PartKind.Kadran, PartKind.Kasa, PartKind.Kayis };

        private readonly List<ShopGame.MachineResult> _jobs;
        private readonly List<MiniWatch> _watches = new List<MiniWatch>();
        private readonly List<Bit> _bits = new List<Bit>();
        private readonly int[] _count = new int[Crafting.PartCount];
        private int _at, _sound, _broken;
        private bool _run, _press, _auto;
        private float _t, _wait, _lever, _downY, _moved, _boost, _gear, _end, _bump;
        private string _line = "";

        public MiniDismantler(IList<ShopGame.MachineResult> jobs, int seed) : base(seed)
        {
            _jobs = new List<ShopGame.MachineResult>(jobs);
            foreach (var j in _jobs) _watches.Add(MiniWatch.Parted(j.Model) ?? new MiniWatch(j.Model));
            Limit = 600f;
            Hint = "Kırmızı kolu aşağı çek, makine söksün.";
            Status = " ";
        }

        /// <summary>Kaçıncı saatte.</summary>
        public int Index => _at;
        /// <summary>Saat tablada, kolun çekilmesini bekliyor.</summary>
        public bool Ready => _at < _jobs.Count && !_run && _t >= Enter;
        /// <summary>Kolun topuzu.</summary>
        public MiniVec KnobPos
        {
            get
            {
                float a = _lever * 2.7f;
                return M(905f, 700f - MathF.Cos(a) * 300f);
            }
        }

        private float S => MathF.Min(1.02f, (Height - 24f) / 1480f);
        private MiniVec M(float x, float y) => new MiniVec((x - 500f) * S, Height / 2f - 12f + (y - 1480f) * S); // makine çiziminin pikseli
        private static float BinX(int kind) => 148f + kind * 151f;

        // ------------------------------------------------------------------
        //  Dokunma

        protected override void Down(MiniVec p)
        {
            _press = true;
            _downY = p.Y;
            _moved = 0f;
            if (!_run) return;
            _boost = 1f;
            Play(MiniSfx.Tick, 1.4f, 0.5f);
        }

        protected override void Move(MiniVec p, MiniVec d)
        {
            _moved = MathF.Max(_moved, MathF.Abs(p.Y - _downY));
            if (_run || _auto) return;
            float was = _lever;
            _lever = MathF.Max(_lever, Clamp01((p.Y - _downY) / (380f * S)));
            if ((int)(was * 8f) != (int)(_lever * 8f)) Play(MiniSfx.Tick, 0.8f + _lever * 0.5f, 0.5f);
            if (_lever > 0.82f && Ready) Pull();
        }

        protected override void Up(MiniVec p)
        {
            _press = false;
            if (!_run && Ready && _moved < 24f) _auto = true; // dokunmak da kolu indirir
        }

        private void Pull()
        {
            _run = true;
            _auto = false;
            _t = 0f;
            _sound = 0;
            _lever = 1f;
            _broken = 0;
            Used = true;
            Shake = 6f;
            Play(MiniSfx.Thud, 0.8f);
            Play(MiniSfx.Squeak, 0.8f, 0.4f);
            _line = "KAVRANIYOR";
        }

        // ------------------------------------------------------------------

        protected override void Tick(float dt)
        {
            _boost = MathF.Max(0f, _boost - dt * 0.7f);
            _bump = MathF.Max(0f, _bump - dt * 4f);
            foreach (var b in _bits) Fly(b, dt * (1f + _boost));
            _bits.RemoveAll(b => b.Broken && b.T > 1.1f);
            bool busy = _at < _jobs.Count;
            _gear += dt * (_run ? 5f + _boost * 6f : 0.5f);
            SetLoop(MiniLoop.Wheel, _run ? 0.32f : 0f, 0.8f + _boost * 0.25f);

            if (_auto)
            {
                _lever = MathF.Min(1f, _lever + dt * 5f);
                if (_lever >= 1f && Ready) Pull();
            }
            else if (!_press || _run && _t > 0.25f && !_press) _lever = Approach(_lever, 0f, dt * 3.2f);

            if (!busy)
            {
                _end += dt;
                Progress = 1f;
                int all = 0;
                foreach (int n in _count) all += n;
                _line = all + " PARÇA KUTUDA";
                Status = "Bitti, parçalar kutuda!";
                if (_end > 1.3f) Finish(1.0, "");
                return;
            }
            var job = _jobs[_at];
            Status = (_at + 1) + "/" + _jobs.Count + "  ·  " + job.Model.FullName;
            if (!_run)
            {
                float old = _t;
                _t += dt;
                if (old < Enter * 0.6f && _t >= Enter * 0.6f)
                {
                    _bump = 1f;
                    Play(MiniSfx.Thud, 1.2f, 0.5f);
                }
                Progress = (float)_at / _jobs.Count;
                if (!Ready) return;
                _line = "KOLU ÇEK";
                _wait += dt;
                // Kol basılı duruyorsa makine ara vermez; hiç dokunulmazsa kendi başlar
                if (_press && _lever > 0.82f || _wait > 6f) Pull();
                return;
            }
            _wait = 0f;
            _t += dt * (1f + _boost * 1.6f);
            Progress = (_at + Clamp01(_t / Next)) / _jobs.Count;
            if (At(0, Caught)) { Play(MiniSfx.Tick, 0.7f); _line = "TARANIYOR"; }
            if (At(1, Caught + 0.12f)) Play(MiniSfx.Whoosh, 1.5f, 0.35f);
            if (job.Fake) Kick();
            else Strip(job);
            if (_t < Next) return;
            _run = false;
            _t = 0f;
            _at++;
        }

        /// <summary>Sıradaki olay anı geldi mi (bir kez doğru döner)?</summary>
        private bool At(int order, float time)
        {
            if (_sound != order || _t < time) return false;
            _sound++;
            return true;
        }

        private void Strip(ShopGame.MachineResult job)
        {
            if (At(2, Scanned))
            {
                Play(MiniSfx.Pop, 0.8f);
                Play(MiniSfx.Whoosh, 0.9f, 0.5f);
                _line = "SÖKÜLÜYOR";
            }
            for (int i = 0; i < Peel.Length; i++)
            {
                if (!At(3 + i, First + i * Beat)) continue;
                var kind = Peel[i];
                bool broken = !job.Kept.Contains(kind);
                var from = M(Cx, LayerY(kind));
                var to = M(BinX((int)kind), 1246f);
                _bits.Add(new Bit
                {
                    Model = Donor(job.Model, kind), Kind = kind, X = from.X, Y = from.Y, GoalX = to.X + Rand(-13f, 13f), GoalY = to.Y + Rand(-13f, 13f),
                    Size = kind == PartKind.Kayis ? 250f : 230f, Broken = broken, Vx = Rand(-320f, 320f), Vy = Rand(-560f, -380f), Spin = Rand(-7f, 7f), Rot = Rand(-0.35f, 0.35f),
                });
                if (!broken)
                {
                    Play(MiniSfx.Pop, 1f + i * 0.12f, 0.5f);
                    continue;
                }
                _broken++;
                _line = UpperName(kind) + " KIRILDI";
                Shake = 8f;
                Play(MiniSfx.Buzz, 1.1f, 0.5f);
                Burst(from.X, from.Y, 18, 460f, 11f, 0x8A7A6A, 0xFF9A3C, 0xB9A98F);
            }
            if (At(3 + Peel.Length, First + Peel.Length * Beat + 0.1f)) _line = _broken == 0 ? "HEPSİ SAĞLAM" : (Peel.Length - _broken) + " PARÇA SAĞLAM";
        }

        /// <summary>Taklit: alarm çalar, yaylı eldiven saati dışarı atar.</summary>
        private void Kick()
        {
            if (At(2, Scanned))
            {
                Play(MiniSfx.Buzz);
                Shake = 12f;
                _line = "TAKLİT!";
            }
            if (!At(3, KickAt)) return;
            var c = M(Cx, Cy);
            Shake = 18f;
            Play(MiniSfx.Boing);
            Play(MiniSfx.Thud, 0.7f);
            Burst(c.X - 60f * S, c.Y, 20, 620f, 10f, GoldLight, White, 0xFF9A3C);
        }

        private const float KickAt = 1.36f;

        private void Fly(Bit b, float dt)
        {
            b.T += dt;
            if (b.Home) return;
            if (b.Broken)
            {
                if (b.T < 0.16f) return; // önce titrer
                b.X += b.Vx * dt;
                b.Y += b.Vy * dt;
                b.Vy += 1900f * dt;
                b.Rot += b.Spin * dt;
                return;
            }
            if (b.T < FlyFor) return;
            b.Home = true;
            _count[(int)b.Kind]++;
            Play(MiniSfx.Ding, 0.9f + (int)b.Kind * 0.1f, 0.4f);
            Twinkle(b.GoalX, b.GoalY, 3, 34f);
        }

        private const float FlyFor = 0.46f;

        private static string UpperName(PartKind kind) => kind == PartKind.Ibre ? "İBRE" : kind == PartKind.Kayis ? "KAYIŞ" : Crafting.PartNames[(int)kind].ToUpperInvariant();

        private static string Donor(WatchModel m, PartKind kind)
        {
            var c = Crafting.IsCustom(m) ? Crafting.Parse(m.Id) : null;
            return c != null ? c.Parts[(int)kind] : m.Id;
        }

        // ------------------------------------------------------------------
        //  Çizim

        /// <summary>Açılmış saatte katın yeri (makine çiziminin pikseli).</summary>
        private static float LayerY(PartKind kind) => kind == PartKind.Kayis ? 792f : kind == PartKind.Kasa ? 606f : kind == PartKind.Kadran ? 460f : kind == PartKind.Ibre ? 395f : 340f;

        protected override void Draw()
        {
            D.Img("Mini/pol_bench", 0f, 0f, 1020f, MathF.Max(Height, 1530f));
            D.Rect(-510f, -Height / 2f, 1020f, Height, C(0x14100C, 0.45f));
            float jig = _run ? MathF.Sin(Clock * 70f) * 1.5f * (1f + _boost) : 0f;
            D.Save();
            D.Translate(jig, 0f);
            var body = M(500f, 740f);
            D.Img("Mini/sokmatik", body.X, body.Y, 1000f * S, 1480f * S);
            DrawBulbs();
            DrawRoom();
            DrawDisplay();
            DrawBins();
            DrawLever();
            foreach (var b in _bits) DrawBit(b);
            DrawCounts();
            D.Restore();
        }

        private bool FakeNow => _run && _at < _jobs.Count && _jobs[_at].Fake && _t >= Scanned;

        /// <summary>Tabelanın çevresinde yürüyen ampuller.</summary>
        private void DrawBulbs()
        {
            bool alarm = FakeNow, party = _at >= _jobs.Count;
            int n = 0;
            void Bulb(float x, float y)
            {
                var p = M(x, y);
                bool on = alarm ? Clock * 5f % 1f < 0.5f : party ? (n + (int)(Clock * 8f)) % 2 == 0 : _run ? (n + (int)(Clock * 12f)) % 3 == 0 : (n + (int)(Clock * 3f)) % 3 == 0;
                int c = alarm ? 0xFF6A52 : 0xFFE9A6;
                if (on) D.Glow(p.X, p.Y, 4f * S, 26f * S, C(c, 0.7f));
                D.Disc(p.X, p.Y, 8f * S, C(on ? c : 0x8E6414));
                n++;
            }
            for (int i = 0; i < 12; i++) Bulb(181f + i * 48.9f, 37f);
            for (int i = 0; i < 2; i++) Bulb(750f, 82f + i * 48f);
            for (int i = 11; i >= 0; i--) Bulb(181f + i * 48.9f, 177f);
            for (int i = 1; i >= 0; i--) Bulb(150f, 82f + i * 48f);
            // Her saat için bir lamba: bitti yeşil, taklit kırmızı, sıradaki sarı
            for (int i = 0; i < _jobs.Count; i++)
            {
                var p = M(450f + (i - (_jobs.Count - 1) / 2f) * 58f, 221f);
                bool done = i < _at, now = i == _at;
                int c = done ? _jobs[i].Fake ? 0xFF6A52 : GreenLight : now ? GoldLight : 0x4A140C;
                if (done || now) D.Glow(p.X, p.Y, 6f * S, 30f * S, C(c, now ? 0.35f + 0.3f * MathF.Sin(Clock * 6f) : 0.45f));
                D.Disc(p.X, p.Y, 13f * S, C(0x4A0C06));
                D.Disc(p.X, p.Y, 10f * S, C(c));
                D.Disc(p.X - 3f * S, p.Y - 3f * S, 3f * S, C(White, 0.6f));
            }
        }

        private void DrawRoom()
        {
            // Arka duvarda dönen çarklar
            void Gear(string art, float x, float y, float w, float turn)
            {
                var p = M(x, y);
                D.Img(art, p.X, p.Y, w * S, w * S, turn, 1f, tint: C(0x5FB3C4, 0.3f));
            }
            Gear("Mini/g28", 196f, 420f, 180f, _gear * 0.4f);
            Gear("Mini/g16", 300f, 336f, 104f, -_gear * 0.7f);
            Gear("Mini/g22", 706f, 400f, 150f, -_gear * 0.5f);
            Gear("Mini/g16", 742f, 508f, 104f, _gear * 0.7f);
            bool fake = FakeNow;
            var c = M(Cx, Cy);
            if (fake) D.Rect(c.X - 353f * S, M(0f, 274f).Y, 706f * S, 636f * S, C(0xFF2A1A, 0.12f + 0.14f * MathF.Sin(Clock * 14f)));
            if (_at < _jobs.Count) DrawWatch(_jobs[_at], _watches[_at], c);
            // Camın parlaması
            D.Poly(C(White, 0.07f), c.X - 330f * S, c.Y - 300f * S, c.X - 190f * S, c.Y - 300f * S, c.X - 330f * S, c.Y + 60f * S);
            D.Poly(C(White, 0.05f), c.X + 250f * S, c.Y + 300f * S, c.X + 330f * S, c.Y + 120f * S, c.X + 330f * S, c.Y + 300f * S);
        }

        private void DrawWatch(ShopGame.MachineResult job, MiniWatch w, MiniVec c)
        {
            float u = U * S;
            float open = _run && !job.Fake ? Smooth((_t - Scanned) / (Opened - Scanned)) : 0f;
            float shadow = Clamp01(_run ? 1f : _t / Enter) * (1f - open * 0.4f);
            var foot = M(Cx, 850f);
            D.Save();
            D.Translate(foot.X, foot.Y);
            D.Scale(1f, 0.14f);
            D.Glow(0f, 0f, 60f * S, 190f * S, C(Black, 0.55f * shadow));
            D.Restore();
            if (open > 0.02f)
            {
                DrawOpen(w, u, open);
                return;
            }
            float x = c.X, y = c.Y, rot = 0f, fade = 1f;
            if (!_run)
            {
                // Yukarıdaki kapaktan iner, hafifçe zıplar
                float k = Clamp01(_t / (Enter * 0.6f));
                y = Lerp(c.Y - 190f * S, c.Y, k * k) - MathF.Sin(_bump * MathF.PI) * 14f * S;
                fade = Clamp01(k * 2.2f);
                if (_t > Enter) y += MathF.Sin((_t - Enter) * 2.2f) * 5f * S;
            }
            else if (job.Fake && _t > KickAt)
            {
                float k = _t - KickAt;
                x += k * 1500f * S;
                y += (-560f * k + 700f * k * k) * S;
                rot = k * 9f;
                fade = 1f - Clamp01((k - 0.5f) * 2.5f);
            }
            else if (job.Fake && _t > Scanned) x += MathF.Sin(Clock * 60f) * 5f * S;
            D.Save();
            D.Alpha *= fade;
            D.Translate(x, y);
            D.Rotate(rot);
            w.Whole(D, 0f, 0f, u);
            D.Restore();
            if (!_run) return;
            DrawClaws(c, u);
            DrawScan(c);
            if (job.Fake) DrawGlove(c);
        }

        /// <summary>Saat kat kat açık: sökülen katlar üstten eksilir.</summary>
        private void DrawOpen(MiniWatch w, float u, float open)
        {
            float flat = Lerp(1f, Flat, open);
            int gone = 0;
            while (gone < Peel.Length && _t >= First + gone * Beat) gone++;
            var mid = M(Cx, Cy);
            for (int n = 0; n < 6; n++)
            {
                float hover = MathF.Sin(Clock * 3f + n) * 3f * S * open;
                if (n == 2)
                {
                    // Makine katı kasayla birlikte gider
                    if (gone < 4) MiniWatch.Movement(D, mid.X, Lerp(mid.Y, M(Cx, 530f).Y, open) + hover, u, flat, (open - 0.25f) / 0.75f, Clock);
                    continue;
                }
                var kind = n == 0 ? PartKind.Kayis : n == 1 ? PartKind.Kasa : n == 3 ? PartKind.Kadran : n == 4 ? PartKind.Ibre : PartKind.Bezel;
                if (Array.IndexOf(Peel, kind) < gone) continue;
                w.Sheet(D, kind, mid.X, Lerp(mid.Y, M(Cx, LayerY(kind)).Y, open) + hover, u, flat, open, 1f);
            }
        }

        /// <summary>İki yandan uzanan kıskaçlar kasayı tutar.</summary>
        private void DrawClaws(MiniVec c, float u)
        {
            float k = Smooth(_t / Caught) * (1f - Smooth((_t - Scanned + 0.12f) / 0.2f));
            if (k <= 0.01f) return;
            for (int side = -1; side <= 1; side += 2)
            {
                float wall = c.X + side * 350f * S, tip = c.X + side * Lerp(330f * S, 136f * u, k), back = tip + side * 190f * S;
                float a = MathF.Min(wall, back), b = MathF.Max(wall, back);
                if ((back - wall) * side < 0f)
                {
                    D.Box(a, c.Y - 17f * S, b - a, 34f * S, 4f, C(0x20252B));
                    D.Rect(a, c.Y - 13f * S, b - a, 26f * S, C(0xDCE3E8), C(0x6A747C));
                }
                FromWall("Mini/sm_claw", wall, tip, c.Y, 200f * S, 130f * S);
            }
        }

        /// <summary>Tarayıcı çubuk yukarıdan aşağı iner.</summary>
        private void DrawScan(MiniVec c)
        {
            float k = (_t - Caught) / (Scanned - Caught);
            if (k <= 0f || k >= 1f) return;
            float y = Lerp(c.Y - 290f * S, c.Y + 260f * S, Smooth(k));
            D.Rect(c.X - 340f * S, y - 90f * S, 680f * S, 90f * S, C(0x7CF0B0, 0f), C(0x7CF0B0, 0.34f));
            D.Glow(c.X, y, 20f * S, 220f * S, C(0x7CF0B0, 0.25f));
            D.Rect(c.X - 344f * S, y - 4f * S, 688f * S, 8f * S, C(0xD9FFEA));
        }

        private void DrawGlove(MiniVec c)
        {
            float k = _t < KickAt - 0.1f ? 0f : _t < KickAt ? (_t - KickAt + 0.1f) / 0.1f : 1f - Clamp01((_t - KickAt - 0.25f) / 0.45f);
            if (k <= 0.01f) return;
            float wall = c.X - 350f * S, fist = Lerp(wall + 40f * S, c.X - 60f * S, k), from = fist - 226f * S;
            if (from > wall)
            {
                float x = wall, step = (from + 14f * S - wall) / 9f;
                for (int i = 0; i < 9; i++, x += step)
                {
                    float up = i % 2 == 0 ? -1f : 1f;
                    D.Zig(15f * S, C(0x20252B), x, c.Y - up * 26f * S, x + step, c.Y + up * 26f * S);
                    D.Zig(9f * S, C(0xC9D1D8), x, c.Y - up * 26f * S, x + step, c.Y + up * 26f * S);
                }
            }
            FromWall("Mini/sm_glove", wall, fist, c.Y, 230f * S, 200f * S);
        }

        /// <summary>Duvardan çıkan resim: ucu (sağ kenarı) tip'te; duvarın içinde kalan kısmı çizilmez.</summary>
        private void FromWall(string art, float wall, float tip, float y, float w, float h)
        {
            float seen = MathF.Min(w, MathF.Abs(tip - wall)), dir = tip > wall ? 1f : -1f;
            D.Grid(art, tip - dir * seen, y - h / 2f, dir * seen, h, 1, 1, new[] { MiniDraw.White, MiniDraw.White, MiniDraw.White, MiniDraw.White }, 1f - seen / w, 1f);
        }

        private void DrawDisplay()
        {
            var p = M(450f, 1043f);
            bool bad = FakeNow || _line.EndsWith("KIRILDI", StringComparison.Ordinal);
            bool ask = Ready;
            int c = bad ? 0xFF7A62 : ask ? GoldLight : 0x7CF0B0;
            float a = ask ? 0.78f + 0.22f * MathF.Sin(Clock * 7f) : 1f;
            string top = _at < _jobs.Count ? _jobs[_at].Model.Name : "İŞ TAMAM";
            D.Text(top, p.X, p.Y - 23f * S, (int)(29f * S), C(0x7CF0B0, 0.75f), 0, false, 690f * S);
            D.Text(_line, p.X, p.Y + 17f * S, (int)(47f * S), C(c, a), 0, false, 690f * S);
            for (int i = 0; i < 15; i++) D.Rect(p.X - 364f * S, p.Y - 45f * S + i * 6.2f * S, 728f * S, 1.6f, C(Black, 0.22f));
        }

        private void DrawBins()
        {
            for (int k = 0; k < Crafting.PartCount; k++)
            {
                var p = M(BinX(k), 1343f);
                D.Text(k == (int)PartKind.Ibre ? "İBRE" : UpperName((PartKind)k), p.X, p.Y, (int)(25f * S), C(0x4A2412), 0, false, 104f * S);
            }
        }

        private void DrawCounts()
        {
            for (int k = 0; k < Crafting.PartCount; k++)
            {
                if (_count[k] == 0) continue;
                var p = M(BinX(k) + 52f, 1184f);
                D.Disc(p.X, p.Y + 3f, 26f * S, C(Black, 0.4f));
                D.Disc(p.X, p.Y, 26f * S, C(Green));
                D.Text(_count[k].ToString(), p.X, p.Y, (int)(33f * S), C(White), 0, false);
            }
        }

        private void DrawBit(Bit b)
        {
            float k = Smooth(b.T / FlyFor), x = b.X, y = b.Y, s = b.Size * S, rot = b.Rot;
            if (b.Home || !b.Broken)
            {
                if (b.Home) k = 1f;
                x = Lerp(b.X, b.GoalX, k);
                y = Lerp(b.Y, b.GoalY, k * k) - MathF.Sin(k * MathF.PI) * 70f * S;
                s = Lerp(s, 108f * S, k);
                rot = b.Rot * k + MathF.Sin(k * MathF.PI) * b.Rot * 3f;
            }
            else if (b.T < 0.16f) x += MathF.Sin(b.T * 180f) * 9f * S;
            D.Save();
            D.Alpha *= b.Broken ? 1f - Clamp01((b.T - 0.5f) / 0.55f) : 1f;
            D.Translate(x, y);
            D.Rotate(rot);
            if (!b.Broken) D.Scale(1f, Lerp(Flat, 1f, k));
            MiniWatch.Thumb(D, b.Model, b.Kind, 0f, 0f, s, s, b.Broken ? C(0xB0604A) : MiniDraw.White);
            D.Restore();
        }

        /// <summary>Yandaki kol: aşağı çekilirken öne doğru büyür.</summary>
        private void DrawLever()
        {
            var o = M(905f, 700f);
            var p = KnobPos;
            float near = 1f + 0.22f * MathF.Sin(_lever * 2.7f), r = 62f * S * near;
            D.Zig(34f * S * near, C(0x20252B), o.X, o.Y, p.X, p.Y);
            D.Zig(25f * S * near, C(0xA9B3BB), o.X, o.Y, p.X, p.Y);
            D.Zig(8f * S * near, C(0xF4F7F9), o.X - 5f * S, o.Y, p.X - 5f * S, p.Y);
            D.Disc(o.X, o.Y, 27f * S, C(0x20252B));
            D.Disc(o.X, o.Y, 22f * S, C(0xC9D1D8));
            if (Ready) D.Glow(p.X, p.Y, r * 0.8f, r * 2f, C(GoldLight, 0.35f + 0.25f * MathF.Sin(Clock * 6f)));
            D.Img("Mini/sm_knob", p.X, p.Y, r * 2.25f, r * 2.25f);
        }

        protected override void Over()
        {
            if (!Ready || _press || _auto || _wait < (_at == 0 ? 0.7f : 2.2f)) return;
            // Kolu nasıl çekeceğini gösterir
            float t = Clock % 1.6f, k = Smooth((t - 0.35f) / 0.7f);
            Hand(KnobPos.X - 14f * S, KnobPos.Y + 330f * S * k, t > 0.25f && t < 1.2f);
        }
    }
}
