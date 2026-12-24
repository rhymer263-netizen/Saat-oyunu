using System;

namespace SaatOyunu.Core
{
    /// <summary>"Kaç Para Eder?": stüdyoda oyuncunun fiyat cetveli (parmakla sürüklenir), dev ekranda gerçek fiyat.</summary>
    public sealed class MiniShow : MiniStudio
    {
        private const float Tape = 2300f;     // cetvelin boyu

        private ShowRound _round;
        private ShowTurn _turn;
        private float _pos = 0.5f, _speed;
        private bool _drag;
        private long _price;
        private int _tick;
        private bool _hint;

        /// <summary>Cetveldeki fiyat değişti.</summary>
        public Action Changed;

        public long Price => _price;

        public MiniShow(ShowGuest[] guests, int seed) : base(guests, seed)
        {
        }

        public void SetRound(ShowRound round, int index, int[] points, bool animate)
        {
            Bring(round.Watch.Model, index, points, animate);
            _round = round;
            _turn = null;
            _hint = false;
            _pos = 0.5f;
            _speed = 0f;
            Update();
        }

        public void ShowHint() => _hint = true;

        public void Reveal(ShowTurn turn)
        {
            _turn = turn;
            Close();
        }

        /// <summary>İnce ayar: fiyatı bir adım artırır ya da azaltır.</summary>
        public void Nudge(int steps)
        {
            if (!Active || _round == null) return;
            _speed = 0f;
            long was = _price;
            for (int i = 0; i < 60 && _price == was; i++)
            {
                _pos = Clamp01(_pos + steps * 0.0025f);
                Update();
                if (_pos <= 0f || _pos >= 1f) break;
            }
        }

        // ------------------------------------------------------------------
        //  Stüdyo

        protected override string Title => "KAÇ PARA EDER?";
        protected override bool Good(int who) => _turn.Winner == who;
        protected override int Gain(int who) => _turn.Points[who];
        protected override string Badge(int who) => _turn.Bullseye[who] ? "%5 içinde" : null;

        protected override string Verdict() => Good(0) ? _turn.Bullseye[0] ? "İnanılmaz, tam isabet!" : "En yakın tahmin senden!"
            : _turn.Bullseye[_turn.Winner] ? Names[_turn.Winner] + " tam isabet!" : "Bu tur " + Names[_turn.Winner] + "!";

        protected override string Board(out uint color)
        {
            color = C(0xF4C04C);
            if (_turn == null || Rev < 1.3f) return "? ? ?";
            float q = Clamp01((Rev - 1.3f) / 1.25f);
            if (q >= 1f) color = C(0x7CE09D);
            return Money.Format(q >= 1f ? _turn.Value : Money.RoundNice(_round.Low * Math.Pow(_turn.Value / (double)_round.Low, Ease(q))));
        }

        protected override string Desk(int who, bool open, out uint color)
        {
            color = C(0x7F8AC8);
            if (!open || _round == null || who > 0 && _turn == null) return "?";
            color = C(Shown && Good(who) ? 0x7CE09D : who == 0 ? 0xF4C04C : 0xFFFFFF);
            return Money.Format(_turn != null ? _turn.Guesses[who] : _price);
        }

        // ------------------------------------------------------------------
        //  Fiyat cetveli

        private void Update()
        {
            long p = _round == null ? 0 : PriceShow.PriceAt(_round, _pos);
            if (p == _price) return;
            _price = p;
            Changed?.Invoke();
        }

        protected override void Down(MiniVec p)
        {
            if (!Active || p.Y < Lane - 90f) return;
            _drag = true;
            _speed = 0f;
        }

        protected override void Move(MiniVec p, MiniVec d)
        {
            if (!_drag || !Active) return;
            _pos = Clamp01(_pos - d.X / Tape);
            _speed = Lerp(_speed, -d.X / Tape * 60f, 0.4f);
            Update();
        }

        protected override void Up(MiniVec p) => _drag = false;

        protected override void Tick(float dt)
        {
            base.Tick(dt);
            if (!_drag && MathF.Abs(_speed) > 0.002f && Active)
            {
                _pos = Clamp01(_pos + _speed * dt);
                _speed *= MathF.Exp(-6f * dt);
                Update();
            }
            int notch = (int)(_pos * 90f);
            if (notch == _tick) return;
            _tick = notch;
            if (Active) Play(MiniSfx.Tick, 1.3f, 0.25f);
        }

        private static readonly int[] Nice = { 10, 15, 20, 30, 40, 50, 60, 80 };

        protected override void Strip()
        {
            float y = Lane;
            if (_round == null) return;
            float a = Active ? 1f : 0.45f;
            D.Rect(-512f, y - 38f, 1024f, 84f, C(0xF6EFE0, a), C(0xDCCDA6, a));
            float X(double price) => (float)((Math.Log(price / _round.Low) / Math.Log(_round.High / (double)_round.Low) - _pos) * Tape);
            if (_hint)
            {
                float x0 = MathF.Max(-512f, X(_round.HintLow)), x1 = MathF.Min(512f, X(_round.HintHigh));
                if (x1 > x0) D.Rect(x0, y - 38f, x1 - x0, 84f, C(0x7CE09D, 0.65f * a));
            }
            // Uçlar
            float end0 = X(_round.Low), end1 = X(_round.High);
            if (end0 > -512f) D.Rect(-512f, y - 38f, end0 + 512f, 84f, C(0x3A4A78));
            if (end1 < 512f) D.Rect(end1, y - 38f, 512f - end1, 84f, C(0x3A4A78));
            for (int i = 0; i <= 90; i++)
            {
                float x = (i / 90f - _pos) * Tape;
                if (x < -512f || x > 512f) continue;
                D.Rect(x - 1.5f, y - 38f, 3f, i % 5 == 0 ? 26f : 15f, C(0x7A6E5E, a));
            }
            double p10 = Math.Pow(10, Math.Floor(Math.Log10(_round.Low)) - 1);
            for (int e = 0; e < 4; e++, p10 *= 10)
                foreach (int n in Nice)
                {
                    double v = n * p10;
                    if (v < _round.Low || v > _round.High) continue;
                    float x = X(v);
                    if (x < -480f || x > 480f) continue;
                    D.Text(Short((long)v), x, y + 16f, 27, C(0x3A2508, a), 0, false);
                }
            // İbre
            D.Rect(-3f, y - 46f, 6f, 100f, C(0xC8372D, a));
            D.Poly(C(0xC8372D, a), -20f, y - 62f, 20f, y - 62f, 0f, y - 34f);
            if (Active && _speed == 0f && !_drag && _pos == 0.5f)
            {
                float q = MathF.Sin(Clock * 2.4f);
                float ax = 46f + q * 6f, ay = y - 50f; // ibrenin iki yanında, rakamların üstüne binmeden
                D.Zig(7f, C(0xF2C14E), -ax, ay - 10f, -ax - 13f, ay, -ax, ay + 10f);
                D.Zig(7f, C(0xF2C14E), ax, ay - 10f, ax + 13f, ay, ax, ay + 10f);
            }
        }

        private static string Short(long v) =>
            v >= 1_000_000 ? (v / 1_000_000.0).ToString("0.#").Replace('.', ',') + " mn" : v >= 10_000 ? (v / 1000.0).ToString("0.#").Replace('.', ',') + " bin" : Money.Digits(v);
    }
}
