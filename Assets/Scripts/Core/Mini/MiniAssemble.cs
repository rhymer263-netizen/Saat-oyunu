using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Tutucuya konmuş saatin üstünde oynananlar: elle toplama ve söküm. u: saat biriminin ekrandaki boyu.</summary>
    public abstract class MiniWatchBench : MiniBench
    {
        public sealed class Piece : Item
        {
            public PartKind Kind;
            public int Half;            // kayış: -1 üst, 1 alt
            public bool Movement;       // makine (seçilmez, atölyeden)
            internal float Rot;
        }

        public readonly List<Piece> Pieces = new List<Piece>();
        protected readonly MiniWatch Watch;
        protected float U = 2f, Py, BoxY;
        protected readonly int[] SlotOf = new int[Crafting.PartCount];

        protected MiniWatchBench(MiniWatch watch, int seed, params string[] steps) : base(seed, steps)
        {
            Watch = watch;
            var order = new List<int> { 0, 1, 2, 3, 4 };
            Shuffle(order);
            for (int i = 0; i < SlotOf.Length; i++) SlotOf[i] = order[i];
        }

        protected override void Layout()
        {
            float top = Height - 306f - 96f;
            U = MathF.Min(2.05f, (top - 12f) / (MiniWatch.StrapEnd * 2f)); // kayış tokasından ucuna sığar
            Py = -Height / 2f + 96f + top / 2f;
            BoxY = Height / 2f - 168f;
        }

        protected static float SlotX(int slot) => (slot - 2) * 196f;
        public MiniVec Centre => new MiniVec(0f, Py);

        /// <summary>Parçanın kutudaki yeri; saatin ortasına göre çizildiği için kayış yarıları kaydırılır.</summary>
        protected void BoxHome(Piece q)
        {
            float s = 156f / ((q.Movement ? 250f : q.Kind == PartKind.Kasa ? 360f : 285f) * U);
            q.HomeScale = q.Kind == PartKind.Kayis ? 206f / (290f * U) : s;
            q.HomeX = SlotX(SlotOf[(int)q.Kind]) + q.Half * 40f;
            q.HomeY = BoxY - 25f;
        }

        /// <summary>Parça saatin üstünde: ortası saatin ortası, kayış yarılarında uçları.</summary>
        protected void WatchHome(Piece q)
        {
            q.HomeX = 0f;
            q.HomeY = Py + q.Half * 185f * U;
            q.HomeScale = 1f;
        }

        public MiniVec Goal(Piece q) => new MiniVec(0f, Py + q.Half * 185f * U);
        public MiniVec PiecePos(Piece q) => new MiniVec(q.X, q.Y);

        protected void DrawPiece(Piece q, float grow = 1f, uint tint = MiniDraw.White, bool hole = true)
        {
            float u = U * q.Scale * grow;
            D.Save();
            D.Translate(q.X, q.Y);
            if (q.Rot != 0f) D.Rotate(q.Rot);
            if (q.Movement) DrawMovement(0f, 0f, 224f * u, Stage >= Steps.Length ? Clock : 0f);
            else
            {
                Watch.Piece(D, q.Kind, 0f, -q.Half * 185f * u, u, q.Half, tint);
                // Bezel çizimi ortası dolu bir tabaktır; tek başınayken halka gibi dursun
                if (q.Kind == PartKind.Bezel && tint == MiniDraw.White && hole) D.Disc(0f, 0f, Watch.DialRadius * 0.97f * u, C(0x1A1512));
            }
            D.Restore();
        }

        /// <summary>Otomatik makine: w çapında.</summary>
        protected void DrawMovement(float x, float y, float w, float run)
        {
            D.Disc(x + 2f, y + 6f, w * 0.5f, C(Black, 0.35f));
            D.Disc(x, y, w * 0.5f, C(0x7D8891));
            D.Disc(x, y - 1f, w * 0.485f, C(0x39424B));
            D.Img("Watch3D/cal_altin_bridge", x, y, w * 0.97f, w * 0.97f);
            D.Img("Watch3D/cal_altin_balance", x - w * 0.15f, y + w * 0.2f, w * 0.3f, w * 0.3f, run > 0f ? MathF.Sin(run * 13f) * 1.6f : 0.3f);
        }

        protected void DrawHolder()
        {
            float w = 900f * U / 2.05f * 0.98f;
            D.Img("Mini/as_holder", 0f, Py, w, w);
        }

        private static readonly string[] Labels = { "KASA", "BEZEL", "KADRAN", "İBRE", "KAYIŞ" };

        protected void DrawBox(bool movement)
        {
            D.Img("Mini/as_box", 0f, BoxY, 1000f, 330f);
            for (int i = 0; i < Labels.Length; i++)
                D.Text(movement && i == 0 ? "MAKİNE" : Labels[i], SlotX(SlotOf[i]), BoxY + 116f, 26, C(0x4A2412), 0, false, 144f);
        }

        protected Piece PieceAt(MiniVec p, Predicate<Piece> ok)
        {
            Piece best = null;
            float near = 112f;
            foreach (var q in Pieces)
            {
                if (!ok(q)) continue;
                float d = MathF.Max(MathF.Abs(p.X - q.X), MathF.Abs(p.Y - q.Y) * 0.9f);
                if (d >= near) continue;
                near = d;
                best = q;
            }
            return best;
        }

        protected void DrawHeld()
        {
            var q = Dragged as Piece;
            if (q == null) return;
            D.Save();
            D.Translate(8f, 26f);
            DrawPiece(q, 1.03f, C(Black, 0.35f));
            D.Restore();
            DrawPiece(q, 1.03f);
        }
    }

    /// <summary>
    /// Kendi saatini elle topla: seçtiğin parçaları sırayla yerine koyarsın, her birinin işi başka. Kasa tutucuya, makine
    /// içine (üç vida), bezel bastırılarak, kadran çevrilip düzeltilerek, akrep-yelkovan tam ortaya, kayış iki parça.
    /// </summary>
    public sealed class MiniAssemble : MiniWatchBench
    {
        public const int Kasa = 0, Makine = 1, Bezel = 2, Kadran = 3, Ibre = 4, Kayis = 5;

        /// <summary>Parça kondu, şimdi ince işi var: vida, bastırma, düzeltme.</summary>
        public bool Fitting { get; private set; }
        public int Screws { get; private set; }
        /// <summary>Kadranın eğikliği (radyan).</summary>
        public float Tilt { get; private set; }

        private float _press, _lastA, _click, _hold, _badT, _spinT;
        private bool _turning;
        private readonly bool[] _tight = new bool[3];

        public MiniAssemble(MiniWatch watch, int seed) : base(watch, seed, "Kasa", "Makine", "Bezel", "Kadran", "İbre", "Kayış")
        {
            Limit = 110f;
            Fast = 30f;
            Slow = 65f;
            Hint = "Seçtiğin parçaları sırayla yerine koy.";
            Status = "Önce kasayı tutucuya koy.";
            Pieces.Add(new Piece { Kind = PartKind.Kasa });
            Pieces.Add(new Piece { Kind = PartKind.Kasa, Movement = true });
            Pieces.Add(new Piece { Kind = PartKind.Bezel });
            Pieces.Add(new Piece { Kind = PartKind.Kadran });
            Pieces.Add(new Piece { Kind = PartKind.Ibre });
            Pieces.Add(new Piece { Kind = PartKind.Kayis, Half = -1 });
            Pieces.Add(new Piece { Kind = PartKind.Kayis, Half = 1 });
        }

        /// <summary>Şu an konabilecek parça mı?</summary>
        public bool Turn(Piece q) => !Fitting && !q.Placed && StepOf(q) == Stage;

        private static int StepOf(Piece q) => q.Movement ? Makine : q.Kind == PartKind.Kasa ? Kasa : q.Kind == PartKind.Bezel ? Bezel
            : q.Kind == PartKind.Kadran ? Kadran : q.Kind == PartKind.Ibre ? Ibre : Kayis;

        private bool Shown(Piece q) => !q.Movement || Stage >= Makine;

        protected override void Layout()
        {
            base.Layout();
            foreach (var q in Pieces)
            {
                if (q.Placed) WatchHome(q); else BoxHome(q);
                if (q == Dragged) continue;
                q.X = q.HomeX;
                q.Y = q.HomeY;
                q.Scale = q.HomeScale;
            }
        }

        public MiniVec ScrewPos(int i)
        {
            float a = -MathF.PI / 2f + 0.35f + i * Tau / 3f;
            return new MiniVec(MathF.Cos(a) * 103f * U, Py + MathF.Sin(a) * 103f * U);
        }

        public bool Tight(int i) => _tight[i];
        /// <summary>Kadranı çevirmek için tutulacak yer (a: açı).</summary>
        public MiniVec RimPos(float a) => new MiniVec(MathF.Cos(a) * 90f * U, Py + MathF.Sin(a) * 90f * U);

        protected override void Down(MiniVec p)
        {
            Press = true;
            Idle = 0f;
            if (Fitting)
            {
                if (Stage == Makine)
                {
                    for (int i = 0; i < 3; i++)
                    {
                        if (_tight[i] || MiniVec.Dist(p, ScrewPos(i)) > 82f) continue;
                        _tight[i] = true;
                        _spinT = 1f;
                        Screws++;
                        var s = ScrewPos(i);
                        Play(MiniSfx.Tick, 0.8f + 0.2f * Screws);
                        Play(MiniSfx.Squeak, 1.2f, 0.4f);
                        Burst(s.X, s.Y, 8, 260f, 6f, 0x5A9BFF, White);
                        Status = "Vidaları sık: " + Screws + "/3";
                        if (Screws == 3) NextStep("Makine sabit! Bezeli kasanın üstüne koy.");
                        return;
                    }
                    Status = "Mavi vidalara dokun.";
                }
                else if (Stage == Kadran)
                {
                    _turning = true;
                    _lastA = MathF.Atan2(p.Y - Py, p.X);
                }
                return;
            }
            var q = PieceAt(p, w => !w.Placed && Shown(w));
            if (q == null) return;
            if (!Turn(q))
            {
                Play(MiniSfx.Tick, 0.6f);
                Status = "Sıra onda değil: önce " + Steps[Stage].ToLowerInvariant().Replace("i̇", "i") + ".";
                return;
            }
            Grab(q, p);
        }

        protected override void Move(MiniVec p, MiniVec d)
        {
            Idle = 0f;
            if (Dragged != null)
            {
                Carry(p, d, -70f);
                return;
            }
            if (!_turning || Stage != Kadran) return;
            float a = MathF.Atan2(p.Y - Py, p.X);
            if (MiniVec.Dist(p.X, p.Y, 0f, Py) > 40f)
            {
                float turn = MiniPlay.Turn(_lastA, a);
                Tilt = MiniPlay.Turn(0f, Tilt + turn);
                _click += MathF.Abs(turn);
                if (_click > 0.2f)
                {
                    _click %= 0.2f;
                    Play(MiniSfx.Tick, 1.3f, 0.4f);
                }
            }
            _lastA = a;
        }

        protected override void Up(MiniVec p)
        {
            Press = _turning = false;
            var q = Drop() as Piece;
            if (q == null) return;
            var g = Goal(q);
            float off = MiniVec.Dist(q.X, q.Y, g.X, g.Y);
            if (q.Kind == PartKind.Kayis && off > 130f)
            {
                var other = new MiniVec(0f, Py - q.Half * 185f * U);
                if (MiniVec.Dist(q.X, q.Y, other.X, other.Y) < 130f)
                {
                    Slip(q, q.Half < 0 ? "Bu tokalı üst yarı, yukarı tak." : "Bu delikli alt yarı, aşağı tak.");
                    return;
                }
            }
            if (q.Kind == PartKind.Ibre && off > 30f && off < 210f)
            {
                Slip(q, "Tam ortaya gelmedi: göbeğe, kırmızı noktaya bırak.");
                return;
            }
            if (off > 150f)
            {
                Status = "Parçayı saatin üstüne bırak.";
                return;
            }
            q.Placed = true;
            q.Pop = 1f;
            WatchHome(q);
            Play(MiniSfx.Thud);
            Burst(g.X, g.Y, 12, 380f, 8f, GoldLight, White);
            switch (Stage)
            {
                case Kasa:
                    NextStep("Kasa sağlam. Şimdi makineyi içine koy.");
                    break;
                case Makine:
                    Fitting = true;
                    Status = "Üç mavi vidayı sık.";
                    break;
                case Bezel:
                    Fitting = true;
                    _press = 0f;
                    Status = "Basılı tut, bezel otursun.";
                    break;
                case Kadran:
                    Fitting = true;
                    Tilt = Rand(0.7f, 2.2f) * (Chance(0.5f) ? 1f : -1f);
                    Status = "Kadran eğri! Çevir, 12 yukarı gelsin.";
                    break;
                case Ibre:
                    NextStep("Göbeğe oturdu. Kayışın iki yarısını tak.");
                    break;
                default:
                    if (Pieces.Exists(w => !w.Placed)) Status = "Bir yarısı tamam, öbürünü de tak.";
                    else
                    {
                        Stage = Steps.Length;
                        Shine = 0f;
                        Play(MiniSfx.Fanfare, 1f, 0.7f);
                        Burst(0f, Py, 40, 700f, 12f, GoldLight, White, 0x7CE09D);
                        Twinkle(0f, Py, 22, 300f);
                        Hint = "Senin saatin!";
                        Status = "Saatin çalıştı, eline sağlık!";
                    }
                    break;
            }
        }

        private void Slip(Piece q, string why)
        {
            Errors++;
            _badT = 0.6f;
            Wrong(why, 12f);
            BoxHome(q);
        }

        private void NextStep(string status)
        {
            Fitting = false;
            Stage++;
            Play(MiniSfx.Ding, 0.9f + Stage * 0.08f);
            Status = status;
        }

        protected override void Tick(float dt)
        {
            if (!Press) Idle += dt;
            _badT -= dt;
            _spinT = MathF.Max(0f, _spinT - dt * 2.5f);
            foreach (var q in Pieces) Glide(q, dt);
            if (Stage >= Steps.Length)
            {
                End += dt;
                Shine += dt * 1.1f;
                Progress = 1f;
                if (End > 1.4f)
                    Finish(TimeScore(Fast, Slow) - Errors * 0.06f, Errors > 0 ? "Parçayı tam yerine bırakırsan işçilik artar." : "Usta işi! Tek hata yok.");
                return;
            }
            if (Fitting && Stage == Bezel)
            {
                float old = _press;
                _press = Press ? _press + dt / 0.75f : MathF.Max(0f, _press - dt * 1.5f);
                if (Press && (int)(old * 7f) != (int)(_press * 7f)) Play(MiniSfx.Tick, 0.7f + _press * 0.5f, 0.5f);
                if (_press >= 1f)
                {
                    Play(MiniSfx.Pop, 0.8f);
                    Shake = 7f;
                    Burst(0f, Py, 22, 620f, 9f, GoldLight, White);
                    NextStep("Tık! Bezel oturdu. Kadranı yerleştir.");
                }
            }
            else if (Fitting && Stage == Kadran)
            {
                if (MathF.Abs(Tilt) < 0.07f)
                {
                    _hold += dt;
                    if (_hold > 0.28f)
                    {
                        Tilt = 0f;
                        Twinkle(0f, Py, 8, 120f);
                        NextStep("Dümdüz! Akrep ile yelkovanı tam göbeğe koy.");
                    }
                }
                else _hold = 0f;
            }
            foreach (var q in Pieces)
                if (q.Kind == PartKind.Kadran && q.Placed) q.Rot = Stage == Kadran ? Tilt : 0f;
            Progress = MathF.Min(0.98f, (Stage + (Fitting ? 0.5f : 0f)) / Steps.Length);
        }

        protected override void Draw()
        {
            DrawMat();
            DrawHolder();
            var turn = Stage < Steps.Length ? Pieces.Find(Turn) : null;
            if (turn != null && Dragged != null) DrawGhost((Piece)Dragged);
            // Kayış altta, sonra kasa, makine, bezel, kadran, ibre
            for (int i = 5; i < 7; i++)
                if (Pieces[i].Placed) DrawPiece(Pieces[i], PopScale(Pieces[i]));
            for (int i = 0; i < 5; i++)
            {
                if (!Pieces[i].Placed || i == 1 && Stage > Bezel) continue;
                float lift = i == 2 && Fitting && Stage == Bezel ? 1f + 0.07f * (1f - _press) : 1f;
                DrawPiece(Pieces[i], PopScale(Pieces[i]) * lift);
                if (i == 1) DrawScrews();
                // Bezelin açıklığından makine görünür
                if (i == 2 && !Pieces[3].Placed) DrawMovement(0f, Py, Watch.DialRadius * 1.94f * U, 0f);
            }
            if (Fitting) DrawFit();
            if (Shine > 0f) Gleam(0f, Py, Watch.Outline, U, Shine, 0.8f);

            DrawBox(Stage >= Makine);
            foreach (var q in Pieces)
            {
                if (q.Placed || q == Dragged || !Shown(q)) continue;
                bool now = Turn(q);
                if (now) D.Glow(q.X, q.Y, 40f, 118f, C(GoldLight, 0.3f + 0.3f * Pulse));
                D.Save();
                D.Alpha *= now ? 1f : 0.75f;
                DrawPiece(q, now ? 1f + 0.04f * Pulse : 1f);
                D.Restore();
            }
            DrawSteps();
            DrawHeld();
        }

        /// <summary>Sürüklenen parçanın gideceği yer.</summary>
        private void DrawGhost(Piece q)
        {
            var g = Goal(q);
            uint c = C(_badT > 0f ? Red : GoldLight, 0.35f + 0.3f * Pulse);
            if (q.Kind == PartKind.Kayis)
            {
                D.BoxLine(-60f * U, g.Y - 145f * U, 120f * U, 290f * U, 20f, 7f, c);
                return;
            }
            float r = (q.Kind == PartKind.Kasa ? 132f : q.Kind == PartKind.Ibre ? 14f : 118f) * U;
            D.Ring(0f, Py, r, r, 8f, c);
        }

        private void DrawScrews()
        {
            for (int i = 0; i < 3; i++)
            {
                var p = ScrewPos(i);
                float r = 17f * U * 0.62f;
                if (!_tight[i] && Fitting) D.Glow(p.X, p.Y, r, r * 3.4f, C(0x5A9BFF, 0.45f + 0.35f * Pulse));
                D.Disc(p.X, p.Y + 3f, r * 1.12f, C(Black, 0.45f));
                D.Disc(p.X, p.Y, r, C(_tight[i] ? 0x2F6BE0 : 0x5A9BFF));
                D.Save();
                D.Translate(p.X, p.Y);
                D.Rotate(i + (_tight[i] ? 1.2f + _spinT * 5f : 0f));
                D.Rect(-r * 0.8f, -r * 0.16f, r * 1.6f, r * 0.32f, C(0x0E2050));
                D.Restore();
            }
        }

        private void DrawFit()
        {
            float r = 150f * U;
            if (Stage == Bezel)
            {
                D.Arc(0f, Py, r, 26f, -MathF.PI / 2f, -MathF.PI / 2f + Tau, C(Black, 0.4f));
                if (_press > 0f) D.Arc(0f, Py, r, 18f, -MathF.PI / 2f, -MathF.PI / 2f + Tau * MathF.Min(1f, _press), C(GreenLight), true);
            }
            else if (Stage == Kadran)
            {
                bool ok = MathF.Abs(Tilt) < 0.07f;
                float a = -MathF.PI / 2f;
                D.Poly(C(ok ? GreenLight : GoldLight), -20f, Py - r - 26f, 20f, Py - r - 26f, 0f, Py - r + 12f);
                D.Arc(0f, Py, r - 6f, 9f, MathF.Min(a, a + Tilt), MathF.Max(a, a + Tilt), C(ok ? GreenLight : 0xFF8E7A), true);
                D.Disc(MathF.Cos(a + Tilt) * (r - 6f), Py + MathF.Sin(a + Tilt) * (r - 6f), 17f, C(ok ? GreenLight : 0xFF8E7A));
            }
        }

        protected override void Over()
        {
            if (Dragged is Piece h && h.Kind == PartKind.Ibre) D.Disc(0f, Py, 9f, C(0xFF4A3A));
            if (Press || Stage >= Steps.Length || Idle < 1.4f && Used) return;
            if (!Fitting)
            {
                var q = Pieces.Find(Turn);
                if (q == null || Stage > Kasa && Idle < 3f) return;
                var g = Goal(q);
                float t = Clock % 1.8f, m = Smooth((t - 0.35f) / 0.9f);
                Hand(Lerp(q.X, g.X, m), Lerp(q.Y, g.Y, m), t > 0.25f && t < 1.4f);
            }
            else if (Stage == Makine)
            {
                for (int i = 0; i < 3; i++)
                    if (!_tight[i])
                    {
                        var s = ScrewPos(i);
                        Hand(s.X, s.Y, Clock % 0.9f < 0.45f);
                        return;
                    }
            }
            else if (Stage == Bezel) Hand(40f, Py + 40f, Clock % 1.4f < 1f);
            else if (Stage == Kadran)
            {
                var p = RimPos(0.6f + MathF.Sin(Clock * 2.6f) * 0.4f);
                Hand(p.X, p.Y, true);
            }
        }
    }

    /// <summary>Elle söküm, toplamadan basit: parlayan parçayı tut, dışarı çek; kutudaki gözüne kendi gider.</summary>
    public sealed class MiniTakeApart : MiniWatchBench
    {
        public MiniTakeApart(MiniWatch watch, int seed) : base(watch, seed, "Kayış", "İbre", "Kadran", "Bezel", "Kasa")
        {
            Limit = 60f;
            Fast = 13f;
            Slow = 32f;
            Hint = "Parlayan parçayı tut, dışarı çek.";
            Status = "Önce kayışın iki yarısı.";
            Pieces.Add(new Piece { Kind = PartKind.Kayis, Half = -1 });
            Pieces.Add(new Piece { Kind = PartKind.Kayis, Half = 1 });
            Pieces.Add(new Piece { Kind = PartKind.Ibre });
            Pieces.Add(new Piece { Kind = PartKind.Kadran });
            Pieces.Add(new Piece { Kind = PartKind.Bezel });
            Pieces.Add(new Piece { Kind = PartKind.Kasa });
        }

        private static readonly string[] Says =
        {
            "Kayış çıktı. Akrep ile yelkovanı çek.", "Kadranı kaldır.", "Makine göründü. Bezeli çek.", "Son parça: kasa.", "Hepsi kutuda!",
        };

        private float _pull;

        private int StepOf(Piece q) => q.Kind == PartKind.Kayis ? 0 : q.Kind == PartKind.Ibre ? 1 : q.Kind == PartKind.Kadran ? 2 : q.Kind == PartKind.Bezel ? 3 : 4;

        /// <summary>Sırası gelen parça mı? (Placed: kutuya girdi)</summary>
        public bool Turn(Piece q) => !q.Placed && StepOf(q) == Stage;

        protected override void Layout()
        {
            base.Layout();
            foreach (var q in Pieces)
            {
                if (q.Placed) BoxHome(q); else WatchHome(q);
                if (q == Dragged) continue;
                q.X = q.HomeX;
                q.Y = q.HomeY;
                q.Scale = q.HomeScale;
            }
        }

        protected override void Down(MiniVec p)
        {
            Press = true;
            Idle = 0f;
            _pull = 0f;
            Piece best = null;
            foreach (var q in Pieces)
            {
                if (!Turn(q)) continue;
                float rx = q.Kind == PartKind.Kayis ? 75f * U : 150f * U, ry = q.Kind == PartKind.Kayis ? 110f * U : 150f * U;
                if (MathF.Abs(p.X - q.X) < rx + 40f && MathF.Abs(p.Y - q.Y) < ry) best = q;
            }
            if (best != null) Grab(best, p);
            else if (p.Y < BoxY - 170f) Status = "Parlayan parçayı tut.";
        }

        protected override void Move(MiniVec p, MiniVec d)
        {
            Idle = 0f;
            var q = Dragged as Piece;
            if (q == null) return;
            q.X += d.X;
            q.Y += d.Y;
            _pull = MiniVec.Dist(q.X, q.Y, q.HomeX, q.HomeY);
            if (_pull < 135f) return;
            Dragged = null;
            q.Placed = true;
            BoxHome(q);
            Play(MiniSfx.Pop, 0.9f + Stage * 0.12f);
            Play(MiniSfx.Whoosh, 1.1f, 0.5f);
            Burst(q.X, q.Y, 12, 420f, 8f, GoldLight, White);
            if (Pieces.Exists(Turn))
            {
                Status = "Öbür yarısını da çek.";
                return;
            }
            Status = Says[Stage];
            Stage++;
            if (Stage >= Steps.Length) Play(MiniSfx.Fanfare, 1f, 0.6f);
        }

        protected override void Up(MiniVec p)
        {
            Press = false;
            if (Drop() != null) Status = "Biraz daha dışarı çek.";
        }

        protected override void Tick(float dt)
        {
            if (!Press) Idle += dt;
            foreach (var q in Pieces)
            {
                float s = q.Scale;
                Glide(q, dt * (q.Placed ? 0.55f : 1f));
                if (q == Dragged) q.Scale = s;
            }
            Progress = Stage / (float)Steps.Length;
            if (Stage < Steps.Length) return;
            End += dt;
            if (End > 1f) Finish(TimeScore(Fast, Slow), "Parçalar kutuda.");
        }

        protected override void Draw()
        {
            DrawMat();
            DrawHolder();
            DrawBox(false);
            for (int i = 0; i < 2; i++) One(Pieces[i]);
            One(Pieces[5]);
            if (Stage >= 3 && Stage < 5 && !Pieces[5].Placed) DrawMovement(Pieces[5].X, Pieces[5].Y, 224f * U, 0f);
            One(Pieces[4]);
            if (Stage == 3 && !Pieces[4].Placed && Dragged != Pieces[4]) DrawMovement(Pieces[4].X, Pieces[4].Y, Watch.DialRadius * 1.94f * U, 0f);
            One(Pieces[3]);
            One(Pieces[2]);
            foreach (var q in Pieces)
                if (q.Placed) DrawPiece(q);
            DrawSteps();
            DrawHeld();
        }

        private void One(Piece q)
        {
            if (q.Placed || q == Dragged) return;
            if (Turn(q))
            {
                float r = q.Kind == PartKind.Kayis ? 80f : q.Kind == PartKind.Ibre ? 40f : 118f;
                D.Glow(q.X, q.Y, r * U * 0.8f, r * U * 1.5f, C(GoldLight, 0.3f + 0.35f * Pulse));
            }
            DrawPiece(q, Turn(q) ? 1f + 0.025f * Pulse : 1f);
        }

        protected override void Over()
        {
            if (Press || Stage >= Steps.Length || Used && Idle < (Stage == 0 ? 1f : 2.2f)) return;
            var q = Pieces.Find(Turn);
            if (q == null) return;
            float t = Clock % 1.4f, m = Smooth((t - 0.3f) / 0.7f);
            Hand(q.X + 210f * m, q.Y + 40f * m, t > 0.2f && t < 1.1f);
        }
    }
}
