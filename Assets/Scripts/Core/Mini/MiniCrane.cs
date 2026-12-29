using System;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Kuleyi vinçle dizmek: parça kancada sağa sola sallanır, dokununca iner. Ortaya yakın düşerse işçiler iterek yerine
    /// oturtur, uzağa düşerse vinççi geri çeker. Kaide, katlar, saat katı, kadran, çatı; kule büyüdükçe kamera yükselir.
    /// </summary>
    public sealed class MiniCrane : MiniPlay
    {
        private enum Phase { Swing, Fall, Settle, Back, Next, Finale }

        private const float Perfect = 18f, Near = 105f, World = 0.86f;

        private readonly TowerState _t;
        private readonly TowerSquare _square;
        private readonly int _steps;
        private Phase _phase = Phase.Next;
        private float _time, _x, _y, _vy, _tilt, _cam, _zoom, _good, _phase0, _cheer, _rope = -900f;
        private int _missed;

        /// <summary>Konmuş parça sayısı.</summary>
        public int Built { get; private set; }
        public int Missed => _missed;
        /// <summary>Kancadaki parçanın yana kaçıklığı (kule biriminde); bot ve testler için.</summary>
        public float Offset => _x;
        public bool Swinging => _phase == Phase.Swing;

        public MiniCrane(TowerState tower, int seed) : base(seed)
        {
            _t = tower;
            Limit = 1e9f;
            Hint = "Tam ortadayken dokun";
            _steps = TowerArt.Steps(tower.choice);
            _square = new TowerSquare(Rng, 4);
            _phase0 = Rand(0f, Tau);
        }

        private float Foot => Height / 2f - 250f;
        private float Target => TowerArt.StepY(_t.choice, Built);
        /// <summary>Beklerken parçanın tabanı (kadranda ortası) hedefin bu kadar üstünde.</summary>
        private float HangY => Target - 230f - (Built == TowerArt.HouseStep(_t.choice) + 1 ? 40f : 0f);

        private static string NameOf(int[] choice, int k)
        {
            int n = TowerArt.Floors(choice);
            return k == 0 ? "Kaide" : k <= n ? (n == 1 ? "Ara kat" : k + ". kat") : k == n + 1 ? "Saat katı" : k == n + 2 ? "Kadran" : "Çatı";
        }

        protected override void Down(MiniVec p)
        {
            if (_phase != Phase.Swing) return;
            _phase = Phase.Fall;
            _vy = 200f;
            Play(MiniSfx.Whoosh, 0.9f, 0.5f);
        }

        protected override void Tick(float dt)
        {
            _square.Tick(dt);
            _time += dt;
            _cheer = MathF.Max(0f, _cheer - dt);
            Progress = (float)Built / _steps;
            float speed = 1.75f + 0.14f * Built, amp = 250f;
            switch (_phase)
            {
                case Phase.Next:
                    // Sıradaki parça vinçle gelir
                    _x = MathF.Sin(_phase0) * amp;
                    _y = Lerp(HangY - 900f, HangY, Ease(_time / 0.7f));
                    _tilt = 0f;
                    if (_time < 0.7f) break;
                    _phase = Phase.Swing;
                    _time = 0f;
                    Status = NameOf(_t.choice, Built) + " geliyor";
                    break;
                case Phase.Swing:
                    _x = MathF.Sin(_phase0 + _time * speed) * amp;
                    _y = HangY + MathF.Cos((_phase0 + _time * speed) * 2f) * 6f;
                    _tilt = -MathF.Cos(_phase0 + _time * speed) * 0.05f;
                    break;
                case Phase.Fall:
                    _vy += 3400f * dt;
                    _y += _vy * dt;
                    _tilt *= MathF.Exp(-9f * dt);
                    if (_y < Target) break;
                    _y = Target;
                    Land();
                    break;
                case Phase.Settle:
                    // İşçiler iter
                    _x = Approach(_x, 0f, dt * 260f);
                    _tilt = 0f;
                    if (_x != 0f && (int)(_time * 9f) != (int)((_time - dt) * 9f)) Play(MiniSfx.Squeak, 0.7f, 0.25f);
                    if (_x == 0f && _time > 0.3f) Placed();
                    break;
                case Phase.Back:
                    _y = Lerp(_y, HangY, Rate(5f, dt));
                    if (_time < 0.7f) break;
                    _phase = Phase.Swing;
                    _phase0 = MathF.Asin(Clamp(_x / amp, -1f, 1f));
                    _time = 0f;
                    break;
                default:
                    _zoom = Lerp(_zoom, 1f, Rate(2.6f, dt));
                    if (_time > 1.1f && _time - dt <= 1.1f)
                    {
                        Play(MiniSfx.Fanfare, 1f, 0.8f);
                        _cheer = 9f;
                        Confetti();
                    }
                    if (_time > 3.6f) Finish(Clamp01(_good / _steps), _missed == 0 ? "Her parça bir seferde yerine oturdu." : "Kule dimdik ayakta.");
                    break;
            }
            _rope = _phase == Phase.Fall || _phase == Phase.Settle ? Lerp(_rope, HangY - 260f, Rate(6f, dt)) : _y;
            float cam = MathF.Max(0f, -(Target - 190f) * World - Foot - 40f);
            _cam = Lerp(_cam, _phase == Phase.Finale ? 0f : cam, Rate(3.4f, dt));
        }

        private void Land()
        {
            float off = MathF.Abs(_x);
            _time = 0f;
            var at = Screen(_x, Target);
            if (off > Near)
            {
                _missed++;
                _good -= 0.22f;
                _phase = Phase.Back;
                Wrong("Kaydı! Vinççi geri çekti", 16f);
                return;
            }
            Shake = 13f;
            Play(MiniSfx.Thud, 0.8f + 0.04f * Built, 1f);
            for (int i = 0; i < 22; i++)
            {
                var p = Part(at.X + Rand(-190f, 190f), at.Y, Rand(-230f, 230f), Rand(-110f, 10f), C(0xE8DCC0, 0.75f), Rand(12f, 28f), Rand(0.35f, 0.75f));
                p.Grow = 1.6f;
            }
            if (off <= Perfect)
            {
                _good += 1f;
                Status = "Tam oturdu!";
                Play(MiniSfx.Ding, 0.9f + 0.09f * Built, 0.7f);
                Twinkle(at.X, at.Y - 90f, 14, 170f);
                _x = 0f;
                _phase = Phase.Settle;
                _cheer = 1f;
                return;
            }
            _good += off < Perfect * 2.6f ? 0.86f : 0.66f;
            Status = "İşçiler itiyor…";
            _phase = Phase.Settle;
        }

        private void Placed()
        {
            Built++;
            _time = 0f;
            _x = 0f;
            _phase0 = Chance(0.5f) ? -1.3f : 1.3f;
            if (Built < _steps)
            {
                _phase = Phase.Next;
                _y = HangY - 900f;
                return;
            }
            _phase = Phase.Finale;
            Hint = "";
            Status = "Kule tamam!";
        }

        private void Confetti()
        {
            for (int i = 0; i < 40; i++)
            {
                var p = Part(Rand(-500f, 500f), -Height / 2f - Rand(10f, 200f), Rand(-60f, 60f), Rand(140f, 280f), C(Pick(0xD23A36, GoldLight, 0x4E8AC8, 0x3FA563, 0xD37FA0)), Rand(8f, 15f), Rand(2.2f, 3.6f), 40f);
                p.Square = true;
                p.Grow = 0.9f;
            }
        }

        private float ScaleNow => Lerp(World, MiniTower.FitTower(_t.choice, Foot + Height / 2f - 90f), Smooth(_zoom));
        private MiniVec Screen(float x, float y) => new MiniVec(x * ScaleNow, Foot + _cam + y * ScaleNow);

        // ------------------------------------------------------------------

        protected override void Draw()
        {
            _square.SetTime(11f);
            float foot = Foot + _cam, k = ScaleNow;
            _square.Draw(D, foot, -Height / 2f, Height / 2f, Clock);
            D.Save();
            D.Translate(0f, foot);
            D.Scale(k, k);
            Yard();
            var look = TowerArt.Look.Day(_t.choice, 10f, 9f);
            look.Built = Built;
            look.Clock = Clock;
            look.LiftFrom = 99;
            // Kancadaki kadran çemberin arkasına, ötekiler öne
            bool dial = Built == TowerArt.HouseStep(_t.choice) + 1 && _phase != Phase.Finale;
            TowerArt.Draw(D, _t.choice, look);
            if (_phase != Phase.Finale)
            {
                Hook(dial);
                D.Save();
                D.Translate(_x, _y);
                D.Rotate(_tilt);
                TowerArt.Step(D, _t.choice, Built, 0f, look);
                D.Restore();
            }
            Crew();
            D.Restore();
        }

        /// <summary>Taş yığınları ve iskele ayakları.</summary>
        private void Yard()
        {
            D.Box(-236f, -14f, 472f, 30f, 8f, C(0x8C8474));
            for (int s = -1; s <= 1; s += 2)
                for (int j = 0; j < 3; j++)
                    for (int i = 0; i < 3 - j; i++)
                    {
                        float x = s * 430f - 80f + j * 26f + i * 54f, y = 30f - j * 33f;
                        D.Box(x, y - 32f, 52f, 32f, 4f, C(0x8A7046));
                        D.Box(x + 1f, y - 32f, 50f, 27f, 4f, C(s > 0 ? 0xC76A4C : 0xE2CDA4));
                    }
        }

        private void Hook(bool dial)
        {
            float tall = dial ? 98f : Built == 0 ? 270f : Built <= TowerArt.Floors(_t.choice) ? 180f : Built == TowerArt.HouseStep(_t.choice) ? 420f : 330f;
            bool held = _phase == Phase.Swing || _phase == Phase.Next || _phase == Phase.Back;
            float hy = _rope - tall - 120f, w = dial ? 60f : Built == _steps - 1 ? 16f : 120f, x = _x;
            // Kiriş ekranın tepesinde, araba parçanın üstünde
            float beam = (-Height / 2f + 34f - Foot - _cam) / ScaleNow;
            D.Rect(-700f, beam - 30f, 1400f, 46f, C(0xB0801C));
            D.Rect(-700f, beam - 30f, 1400f, 34f, C(0xF2C443));
            for (int i = 0; i < 24; i++) D.Zig(5f, C(0xB0801C), -690f + i * 60f, beam + 2f, -660f + i * 60f, beam - 26f, -630f + i * 60f, beam + 2f);
            D.Box(x - 58f, beam - 6f, 116f, 46f, 9f, C(0x3A4248));
            D.Disc(x - 34f, beam + 6f, 12f, C(0x8E99A2));
            D.Disc(x + 34f, beam + 6f, 12f, C(0x8E99A2));
            D.Rect(x - 12f, beam + 38f, 5f, MathF.Max(0f, hy - beam - 38f), C(0x2E363B));
            D.Rect(x + 7f, beam + 38f, 5f, MathF.Max(0f, hy - beam - 38f), C(0x2E363B));
            D.Box(x - 30f, hy - 8f, 60f, 44f, 10f, C(0xD6493A));
            D.Rect(x - 30f, hy + 6f, 60f, 9f, C(0xF2C443));
            D.Arc(x, hy + 54f, 17f, 9f, -1.2f, 3.4f, C(0x2E363B), true);
            if (!held) return;
            float topY = _y - tall + 8f;
            D.Zig(6f, C(0x6E5A3A), x, hy + 62f, x - w, topY);
            D.Zig(6f, C(0x6E5A3A), x, hy + 62f, x + w, topY);
        }

        /// <summary>İşçiler: aşağıda iki, itme sırasında parçanın yanında iki kişi.</summary>
        private void Crew()
        {
            bool cheer = _cheer > 0f;
            float t = Clock * 6f, hop = cheer ? MathF.Abs(MathF.Sin(t)) * 12f : 0f;
            _square.Person(D, -290f, 26f - hop, 1.2f, 0xE0803B, 0xDDA77B, 0x2A1D15, 1f, 0f, cheer, true);
            _square.Person(D, 296f, 30f - hop, 1.2f, 0x3E6FA3, 0xF2C9A1, 0x5A3A22, -1f, 0f, cheer, true);
            if (_phase != Phase.Settle || _x == 0f || Built == 0 || Built > TowerArt.HouseStep(_t.choice)) return;
            float s = _x > 0f ? 1f : -1f, half = Built <= TowerArt.Floors(_t.choice) ? 118f : 140f;
            _square.Person(D, _x + s * (half + 22f), Target + 2f, 1.05f, 0x4F8F6A, 0xDDA77B, 0x2A1D15, -s, MathF.Sin(t * 2f) * 9f, false, true);
        }
    }
}
