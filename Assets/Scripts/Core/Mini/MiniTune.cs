using System;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Melodi silindiri: yedi çan yan yana, altlarında pirinç silindir. Deliğe dokununca pim çakılır (çan tek vuruş çalar), pime
    /// dokununca sökülür; her sırada bir pim olur. ÇAL silindiri baştan sona döndürür, zar yeni bir beste dener. Çanlar beş notalı
    /// diziden olduğu için ne dizilse kulağa hoş gelir. Bitince beste Tune'dadır (ClockTower.CleanTune biçimi).
    /// </summary>
    public sealed class MiniTune : MiniPlay
    {
        private const int Rows = ClockTower.TuneSteps, Cols = ClockTower.TuneBells;
        private const float ColW = 124f, BellY = 128f, DrumW = 900f, ButtonH = 112f;
        private static readonly int[] Colors = { 0xE0524A, 0xF0903A, 0xF2C443, 0x6DB95A, 0x3FA8C8, 0x5A78D6, 0x9A62C8 };

        private readonly int[] _pins = new int[Rows]; // 0 boş, 1-7 çan
        private readonly float[] _swing = new float[Cols], _pop = new float[Rows];
        private float _play = -1f, _dice, _ready;
        private int _last = -1;

        public MiniTune(string tune, int seed) : base(seed)
        {
            Limit = 1e9f;
            Hint = "Deliklere pim çak, besteni dinle";
            Read(ClockTower.CleanTune(tune));
        }

        public string Tune
        {
            get
            {
                var c = new char[Rows];
                for (int i = 0; i < Rows; i++) c[i] = (char)('0' + _pins[i]);
                return new string(c);
            }
        }

        public bool Playing => _play >= 0f;

        private void Read(string tune)
        {
            for (int i = 0; i < Rows; i++) _pins[i] = tune[i] - '0';
        }

        // ------------------------------------------------------------------
        //  Yerler

        private float Top => -Height / 2f;
        private float DrumTop => Top + 300f;
        private float DrumBottom => Height / 2f - ButtonH - 50f;
        private float RowH => (DrumBottom - DrumTop - 44f) / Rows;
        public MiniVec HolePos(int row, int bell) => new MiniVec((bell - (Cols - 1) / 2f) * ColW, DrumTop + 22f + (row + 0.5f) * RowH);
        private float ButtonY => Height / 2f - 22f - ButtonH / 2f;
        public MiniVec PlayPos => new MiniVec(-330f, ButtonY);
        public MiniVec DicePos => new MiniVec(-60f, ButtonY);
        public MiniVec DonePos => new MiniVec(290f, ButtonY);

        protected override void Down(MiniVec p)
        {
            if (MathF.Abs(p.Y - ButtonY) < ButtonH / 2f + 8f)
            {
                if (MathF.Abs(p.X - PlayPos.X) < 145f) { Start(); return; }
                if (MathF.Abs(p.X - DicePos.X) < 105f) { Compose(); return; }
                if (MathF.Abs(p.X - DonePos.X) < 215f && _ready <= 0f) { Save(); return; }
                return;
            }
            // Çanın kendisine de vurulur
            if (p.Y < DrumTop - 16f)
            {
                int b = (int)MathF.Round(p.X / ColW + (Cols - 1) / 2f);
                if (b >= 0 && b < Cols) Strike(b);
                return;
            }
            int row = (int)MathF.Floor((p.Y - DrumTop - 22f) / RowH), bell = (int)MathF.Round(p.X / ColW + (Cols - 1) / 2f);
            if (row < 0 || row >= Rows || bell < 0 || bell >= Cols) return;
            _play = -1f;
            _pop[row] = 1f;
            if (_pins[row] == bell + 1)
            {
                _pins[row] = 0;
                Play(MiniSfx.Pop, 0.8f, 0.5f);
                return;
            }
            _pins[row] = bell + 1;
            Play(MiniSfx.Tick, 0.8f, 0.6f);
            Strike(bell);
        }

        private void Start()
        {
            _play = 0f;
            _last = -1;
            Play(MiniSfx.Tick, 1.1f, 0.5f);
        }

        /// <summary>Zar: komşu çanlarda gezinen, arada soluklanan bir beste.</summary>
        private void Compose()
        {
            int at = Rng.Next(1, Cols - 1);
            for (int i = 0; i < Rows; i++)
            {
                at = Math.Max(0, Math.Min(Cols - 1, at + Pick(-2, -1, -1, 1, 1, 2, 3)));
                if (at == Cols - 1 && Chance(0.6f)) at -= 2;
                _pins[i] = i > 0 && i < Rows - 1 && Chance(0.18f) ? 0 : at + 1;
                _pop[i] = 1f;
            }
            _pins[Rows - 1] = 1;
            _dice = 1f;
            Start();
        }

        private void Save()
        {
            bool any = false;
            foreach (int p in _pins) any |= p > 0;
            if (!any) { Wrong("Silindir boş, birkaç pim çak", 8f); return; }
            _ready = 1f;
            Start();
            Hint = "";
            Status = "Kulenin sesi artık bu beste!";
        }

        private void Strike(int bell)
        {
            _swing[bell] = 1f;
            Play(MiniSfx.Ding, 0.42f * ClockTower.BellPitch(bell), 0.9f);
            var p = HolePos(0, bell);
            Twinkle(p.X, Top + BellY + 60f, 3, 44f);
        }

        protected override void Tick(float dt)
        {
            _dice = MathF.Max(0f, _dice - dt * 1.6f);
            for (int i = 0; i < Cols; i++) _swing[i] = MathF.Max(0f, _swing[i] - dt * 1.3f);
            for (int i = 0; i < Rows; i++) _pop[i] = MathF.Max(0f, _pop[i] - dt * 4f);
            if (_play < 0f) return;
            _play += dt / ClockTower.TuneStep;
            int now = (int)_play;
            if (now != _last && now < Rows)
            {
                _last = now;
                if (_pins[now] > 0) Strike(_pins[now] - 1);
            }
            if (_play < Rows + 0.6f) return;
            _play = -1f;
            if (_ready > 0f) Finish(1.0, "Kule artık senin bestenle çalacak.");
        }

        // ------------------------------------------------------------------

        protected override void Draw()
        {
            D.Part("Kule/room", 0.08f, 0.42f, 0.92f, 0.78f, -512f, Top - 2f, 1024f, Height + 4f, C(0x8A7A68));
            D.Rect(-512f, Top - 2f, 1024f, 250f, C(0x140C06, 0.62f), C(0x140C06, 0.05f));

            // Çan kirişi
            D.Box(-486f, Top + 34f, 972f, 44f, 10f, C(0x000000, 0.35f));
            D.Box(-486f, Top + 26f, 972f, 44f, 10f, C(0x4C2A14));
            D.Box(-486f, Top + 26f, 972f, 16f, 8f, C(0x8A5530));
            for (int i = 0; i < Cols; i++)
            {
                float x = HolePos(0, i).X, s = 0.86f - i * 0.055f, a = MathF.Sin(Clock * 16f) * 0.26f * _swing[i] * _swing[i];
                D.Rect(x - 3f, Top + 60f, 6f, BellY - 60f, C(0x2E363B));
                if (_swing[i] > 0f) D.Glow(x, Top + BellY + 60f, 16f, 100f, C(Colors[i], 0.5f * _swing[i]));
                D.Img("Kule/bell", x, Top + BellY - 14f, 118f * s, 141f * s, a, 1f, 0.5f, 0.06f);
                D.Disc(x, Top + 48f, 11f, C(0x3A2410));
                D.Disc(x, Top + 47f, 8.5f, C(Colors[i]));
            }

            // Silindir: kenarları koyulaşan pirinç, iki başında çark
            float h = DrumBottom - DrumTop;
            for (int s = -1; s <= 1; s += 2)
            {
                D.Box(s * 474f - 20f, DrumTop + h * 0.2f, 40f, h * 0.6f, 12f, C(0x22292E));
                D.Box(s * 474f - 14f, DrumTop + h * 0.2f + 4f, 28f, h * 0.6f - 8f, 9f, C(0x7E8F98));
            }
            D.Box(-DrumW / 2f + 8f, DrumTop + 12f, DrumW, h, 26f, C(0x000000, 0.4f));
            D.Box(-DrumW / 2f - 5f, DrumTop - 5f, DrumW + 10f, h + 10f, 28f, C(0x5A3A0C));
            D.Box(-DrumW / 2f, DrumTop, DrumW, h, 24f, C(0xB8862A));
            D.Rect(-DrumW / 2f, DrumTop + 22f, DrumW, h * 0.28f, C(0xB8862A), C(0xF2CF72));
            D.Rect(-DrumW / 2f, DrumTop + 22f + h * 0.28f, DrumW, h * 0.16f, C(0xF2CF72), C(0xF2CF72));
            D.Rect(-DrumW / 2f, DrumTop + 22f + h * 0.44f, DrumW, h * 0.56f - 44f, C(0xF2CF72), C(0xA87722));

            float line = _play >= 0f && _play < Rows ? HolePos(0, 0).Y - RowH / 2f + _play * RowH : -1e9f;
            for (int r = 0; r < Rows; r++)
            {
                float y = HolePos(r, 0).Y;
                if (r > 0) D.Rect(-DrumW / 2f + 14f, y - RowH / 2f - 1f, DrumW - 28f, r % 4 == 0 ? 3.5f : 1.5f, C(0x6B4312, r % 4 == 0 ? 0.55f : 0.25f));
                if (_play >= 0f && r == _last) D.Box(-DrumW / 2f + 10f, y - RowH / 2f + 2f, DrumW - 20f, RowH - 4f, 14f, C(0xFFFFFF, 0.36f));
                for (int c = 0; c < Cols; c++)
                {
                    var p = HolePos(r, c);
                    float q = MathF.Min(17f, RowH * 0.3f);
                    if (_pins[r] != c + 1)
                    {
                        D.Disc(p.X, p.Y + 1.5f, q * 0.62f, C(0xFFE9A8, 0.6f));
                        D.Disc(p.X, p.Y, q * 0.58f, C(0x4A2E0C));
                        continue;
                    }
                    float s = q * (1.32f + 0.35f * MathF.Sin(_pop[r] * MathF.PI));
                    D.Disc(p.X + 4f, p.Y + 7f, s, C(0x3A2410, 0.45f));
                    D.Disc(p.X, p.Y, s, C(TowerArt.Mix(Colors[c], 0x201008, 0.5f)));
                    D.Disc(p.X, p.Y - 2f, s * 0.86f, C(Colors[c]));
                    D.Disc(p.X - s * 0.28f, p.Y - s * 0.34f, s * 0.26f, C(0xFFFFFF, 0.7f));
                }
            }
            if (line > -1e8f)
            {
                D.Rect(-DrumW / 2f - 14f, line - 3f, DrumW + 28f, 6f, C(0xC8322E));
                D.Poly(C(0xC8322E), -DrumW / 2f - 34f, line - 17f, -DrumW / 2f - 34f, line + 17f, -DrumW / 2f - 8f, line);
                D.Poly(C(0xC8322E), DrumW / 2f + 8f, line, DrumW / 2f + 34f, line + 17f, DrumW / 2f + 34f, line - 17f);
            }

            Button(PlayPos.X, 280f, 0x2F62A6, 0x5A8FD6);
            D.Poly(C(White), PlayPos.X - 86f, ButtonY - 24f, PlayPos.X - 48f, ButtonY, PlayPos.X - 86f, ButtonY + 24f);
            D.Text("DİNLE", PlayPos.X + 30f, ButtonY, 40, C(White), 0, true, 170f);
            Button(DicePos.X, 200f, 0xB03A2E, 0xE0665A);
            D.Save();
            D.Translate(DicePos.X, ButtonY);
            D.Rotate(_dice * _dice * 9f + 0.2f);
            D.Box(-29f, -29f, 58f, 58f, 13f, C(0xFFFBF0));
            for (int i = 0; i < 5; i++) D.Disc(i == 4 ? 0f : i % 2 == 0 ? -14f : 14f, i == 4 ? 0f : i < 2 ? -14f : 14f, 5.8f, C(0x4A2E1C));
            D.Restore();
            Button(DonePos.X, 420f, 0x2E7D46, 0x55B873);
            D.Text("BESTEYİ TAK", DonePos.X, ButtonY, 42, C(White), 0, true, 380f);
        }

        private void Button(float x, float w, int dark, int light)
        {
            D.Box(x - w / 2f, ButtonY - ButtonH / 2f + 8f, w, ButtonH, 26f, C(0x000000, 0.4f));
            D.Box(x - w / 2f, ButtonY - ButtonH / 2f, w, ButtonH, 26f, C(TowerArt.Mix(dark, 0x000000, 0.35f)));
            D.Box(x - w / 2f, ButtonY - ButtonH / 2f, w, ButtonH - 8f, 26f, C(dark));
            D.Box(x - w / 2f + 8f, ButtonY - ButtonH / 2f + 6f, w - 16f, 34f, 17f, C(light, 0.55f));
        }
    }
}
