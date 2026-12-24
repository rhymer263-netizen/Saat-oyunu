using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Hikmet Usta'nın atölyesi: duvarda işleyen eski saatler, hediye rafı, buharı tüten çay, tezgâhta sınav saati ve
    /// çıraklık defteri. Muayenede saat ışığa tutulur, dinlenir, kayışı yoklanır; sınav geçilince deftere mühür basılır.
    /// </summary>
    public sealed class MiniMaster : MiniPlay
    {
        private readonly MiniPerson _master;
        private readonly MiniWatch _watch;
        private readonly WatchDefect _defect;
        private readonly HashSet<string> _gifts;
        private int _seals;
        private float _blink = 2f;
        private string _mood = "happy";
        private string[] _say = Array.Empty<string>();
        private float _sayT;
        private int _look = -1;      // süren muayene
        private float _lookT;
        private readonly bool[] _seen = new bool[3];
        private float _stamp = -1f;  // mührün inişi
        private bool _stamped;
        private string _newGift;
        private float _giftT = -1f;
        private int _tickAt;

        /// <summary>Üstteki çipler için bırakılan boşluk.</summary>
        public float Top = 250f;
        /// <summary>Duvar saatleri (ekran cihazın saatini verir).</summary>
        public float Hour = 10f, Minute = 9f, Second;

        public MiniMaster(WatchModel model, WatchDefect defect, IEnumerable<string> gifts, int seals, int seed) : base(seed)
        {
            Limit = 1e9f;
            Used = true;
            _master = new MiniPerson(Contests.MasterLook, false, 1, Persona.Emekli);
            _watch = model == null ? null : new MiniWatch(model);
            _defect = defect;
            _gifts = new HashSet<string>(gifts);
            _seals = seals;
        }

        // ------------------------------------------------------------------
        //  Ekranın çağırdıkları

        /// <summary>Usta konuşur (balon birkaç satır olabilir).</summary>
        public void Say(string text, string mood = "happy")
        {
            _say = Wrap(text, 30);
            _sayT = 0f;
            _mood = mood;
        }

        /// <summary>Daha önce yapılmış muayenenin izi (animasyonsuz).</summary>
        public void MarkSeen(int look) => _seen[look] = true;

        public void Look(int look)
        {
            _look = look;
            _lookT = 0f;
            Play(MiniSfx.Whoosh, 1.1f, 0.4f);
        }

        /// <summary>Sınav geçildi: deftere mühür basılır, sonra hediye rafta parlar.</summary>
        public void Pass(string gift)
        {
            _stamp = 0f;
            _stamped = false;
            _newGift = gift;
        }

        private static string[] Wrap(string text, int width)
        {
            var lines = new List<string>();
            string line = "";
            foreach (string word in (text ?? "").Split(' '))
            {
                if (line.Length > 0 && line.Length + word.Length + 1 > width)
                {
                    lines.Add(line);
                    line = "";
                }
                line = line.Length == 0 ? word : line + " " + word;
            }
            if (line.Length > 0) lines.Add(line);
            return lines.ToArray();
        }

        // ------------------------------------------------------------------

        private float _bench, _s = 1f;

        protected override void Layout()
        {
            _bench = Height / 2f - 330f;
            _s = Clamp((_bench + Height / 2f - Top) / 640f, 0.72f, 1.15f);
        }

        protected override void Tick(float dt)
        {
            _sayT += dt;
            _blink -= dt;
            if (_blink < -0.13f) _blink = Rand(2f, 5f);
            int sec = (int)Clock;
            if (sec != _tickAt)
            {
                _tickAt = sec;
                Play(MiniSfx.Tick, sec % 2 == 0 ? 1f : 0.86f, 0.14f);
            }
            if (_look >= 0)
            {
                float was = _lookT;
                _lookT += dt;
                if (_look == 0 && (int)(was * 2.5f) != (int)(_lookT * 2.5f) && _lookT < 2f)
                {
                    bool bad = _defect == WatchDefect.Bozuk;
                    if (!bad || (int)(_lookT * 2.5f) % 3 != 2) Play(MiniSfx.Tick, bad ? 0.6f : 1.2f, 0.9f);
                }
                if (_look == 1 && was < 0.5f && _lookT >= 0.5f) Twinkle(WatchX, WatchY - 20f, 6, 90f);
                if (_lookT > 2.2f)
                {
                    _seen[_look] = true;
                    _look = -1;
                }
            }
            if (_stamp >= 0f && _stamp < 3f)
            {
                _stamp += dt;
                if (!_stamped && _stamp >= 0.75f)
                {
                    _stamped = true;
                    _seals++;
                    Shake = 14f;
                    Play(MiniSfx.Thud, 0.9f, 1f);
                    var p = SealAt(Math.Min(Contests.SealPage, _seals) - 1);
                    Burst(p.X, p.Y, 12, 260f, 7f, 0xC8372D, 0xE8B830, 0xFFF3C0);
                }
                if (_stamp >= 1.5f && _giftT < 0f && _newGift != null)
                {
                    _giftT = 0f;
                    _gifts.Add(_newGift);
                    Play(MiniSfx.Fanfare, 1f, 0.6f);
                    int i = GiftIndex(_newGift);
                    var g = GiftAt(i);
                    Twinkle(g.X, g.Y - 40f, 10, 70f);
                    Burst(g.X, g.Y - 40f, 18, 380f, 10f, 0xF4C04C, 0xFFF3C0, 0xFFFFFF);
                }
            }
            if (_giftT >= 0f) _giftT += dt;
        }

        private static int GiftIndex(string id)
        {
            for (int i = 0; i < Contests.RareTools.Count; i++) if (Contests.RareTools[i].Id == id) return i;
            return 0;
        }

        // ------------------------------------------------------------------
        //  Çizim

        protected override void Draw()
        {
            float h = Height, top = -h / 2f;
            // Duvar: ahşap kaplama
            D.Rect(-512f, top, 1024f, h, C(0x7C5A3E), C(0x553B20));
            for (int i = 0; i < 9; i++)
            {
                float x = -512f + i * 128f;
                D.Rect(x, top, 5f, h, C(0x000000, 0.2f));
                D.Rect(x + 5f, top, 4f, h, C(0xFFFFFF, 0.05f));
            }
            D.Rect(-512f, top, 1024f, 70f, C(0x3B2414));
            D.Rect(-512f, top + 66f, 1024f, 9f, C(0x9A6A3E));

            Window(-8f, top + Top - 20f, 250f, 300f);
            Clocks(top + Top);
            Shelf(top + Top);
            Lamp(top);

            // Usta
            float bob = MathF.Sin(Clock * 1.4f) * 2f + (_sayT < 1.2f && _say.Length > 0 ? MathF.Sin(Clock * 14f) * 2.5f : 0f);
            float w = 430f * _s;
            _master.Bust(D, -20f, _bench + 26f + bob, w, _mood, _blink < 0f);
            Bench();
            Book();
            Tools();
            ExamWatch();
            Tea(-398f, _bench + 112f);
            Speech(top);
        }

        private void Window(float x, float y, float w, float h)
        {
            // Pencerede akşamüstü: Kız Kulesi ve martı
            D.Box(x - w / 2f - 16f, y - 16f, w + 32f, h + 32f, 14f, C(0x3B2414));
            D.Rect(x - w / 2f, y, w, h, C(0xF2A86A), C(0xF9DFA6));
            D.Glow(x + 60f, y + h * 0.5f, 14f, 90f, C(0xFFF3C8, 0.8f));
            D.Disc(x + 60f, y + h * 0.5f, 24f, C(0xFFF6D8));
            D.Rect(x - w / 2f, y + h * 0.68f, w, h * 0.32f, C(0x5A8FA8), C(0x3E6F8C));
            for (int i = 0; i < 4; i++) D.Rect(x + 34f + MathF.Sin(Clock + i) * 6f, y + h * (0.72f + i * 0.06f), 50f - i * 6f, 4f, C(0xFFF3C8, 0.7f));
            // Kule
            float kx = x - 60f, ky = y + h * 0.7f;
            D.Box(kx - 34f, ky - 8f, 68f, 16f, 6f, C(0x5E4630));
            D.Rect(kx - 22f, ky - 40f, 44f, 34f, C(0xE9DCC0));
            D.Rect(kx - 11f, ky - 78f, 22f, 40f, C(0xF3E9D2));
            D.Poly(C(0x7F4030), kx - 14f, ky - 76f, kx + 14f, ky - 76f, kx, ky - 108f);
            float g = (Clock * 26f) % (w + 80f) - w / 2f - 40f, gy = y + h * 0.22f + MathF.Sin(Clock) * 8f;
            if (g > -w / 2f + 14f && g < w / 2f - 14f) D.Zig(4f, C(0xFFFFFF, 0.9f), x + g - 12f, gy - 5f, x + g - 4f, gy, x + g + 4f, gy, x + g + 12f, gy - 5f);
            D.Rect(x - 5f, y, 10f, h, C(0x4A2E1A));
            D.Rect(x - w / 2f, y + h * 0.42f, w, 9f, C(0x4A2E1A));
        }

        private void Clocks(float y)
        {
            float k = _s;
            Dial(-392f, y + 78f * k, 74f * k, 0x7A3E22, 0xFFF6E0, 0, false);
            Dial(-244f, y + 40f * k, 50f * k, 0xC9A23B, 0xFFFDF4, 1, false);
            // Sarkaçlı duvar saati
            float px = -404f, py = y + 268f * k;
            D.Box(px - 58f * k, py - 70f * k, 116f * k, 236f * k, 14f, C(0x3B2414));
            D.Box(px - 48f * k, py - 60f * k, 96f * k, 216f * k, 10f, C(0x6B3F22));
            D.Poly(C(0x3B2414), px - 72f * k, py - 66f * k, px + 72f * k, py - 66f * k, px, py - 112f * k);
            D.Box(px - 34f * k, py + 46f * k, 68f * k, 100f * k, 8f, C(0x2A1A10));
            float a = 0.32f * MathF.Sin(Clock * MathF.PI);
            float bx = px + MathF.Sin(a) * 72f * k, by = py + 44f * k + MathF.Cos(a) * 74f * k;
            D.Zig(5f, C(0xD9B24A), px, py + 44f * k, bx, by);
            D.Disc(bx, by, 17f * k, C(0xC98A1E));
            D.Disc(bx - 3f, by - 3f, 11f * k, C(0xF4C04C));
            Dial(px, py - 8f * k, 44f * k, 0xC9A23B, 0xFFF6E0, 2, false);
            Dial(-252f, y + 190f * k, 62f * k, 0x2F5F7C, 0xF6EFE0, 3, true);
        }

        /// <summary>Cihazın saatini gösteren duvar saati.</summary>
        private void Dial(float x, float y, float r, int rim, int face, int style, bool square)
        {
            if (square)
            {
                D.Box(x - r + 4f, y - r + 8f, r * 2f, r * 2f, r * 0.3f, C(0x000000, 0.25f));
                D.Box(x - r, y - r, r * 2f, r * 2f, r * 0.3f, C(rim));
                D.Box(x - r * 0.84f, y - r * 0.84f, r * 1.68f, r * 1.68f, r * 0.2f, C(face));
            }
            else
            {
                D.Disc(x + 4f, y + 8f, r, C(0x000000, 0.25f));
                D.Disc(x, y, r, C(rim));
                D.Disc(x, y, r * 0.84f, C(face));
            }
            for (int i = 0; i < 12; i++)
            {
                float a = i * Tau / 12f, r0 = r * 0.74f, r1 = r * (i % 3 == 0 ? 0.56f : 0.65f);
                D.Zig(MathF.Max(2.5f, r * (i % 3 == 0 ? 0.06f : 0.035f)), C(0x3A2A1E), x + MathF.Sin(a) * r0, y - MathF.Cos(a) * r0, x + MathF.Sin(a) * r1, y - MathF.Cos(a) * r1);
            }
            float ha = Hour / 12f * Tau, ma = Minute / 60f * Tau, sa = Second / 60f * Tau + 0.05f * MathF.Exp(-(Second % 1f) * 12f);
            D.Zig(r * 0.09f, C(0x2A1D15), x, y, x + MathF.Sin(ha) * r * 0.42f, y - MathF.Cos(ha) * r * 0.42f);
            D.Zig(r * 0.065f, C(0x2A1D15), x, y, x + MathF.Sin(ma) * r * 0.64f, y - MathF.Cos(ma) * r * 0.64f);
            if (style != 2) D.Zig(2.5f, C(0xC8372D), x - MathF.Sin(sa) * r * 0.14f, y + MathF.Cos(sa) * r * 0.14f, x + MathF.Sin(sa) * r * 0.68f, y - MathF.Cos(sa) * r * 0.68f);
            D.Disc(x, y, r * 0.07f, C(0xC8372D));
        }

        private MiniVec GiftAt(int i)
        {
            float y = -Height / 2f + Top, k = _s;
            return i < 3 ? new MiniVec(222f + i * 104f, y + 116f * k) : new MiniVec(268f + (i - 3) * 118f, y + 296f * k);
        }

        private void Shelf(float y)
        {
            float k = _s;
            for (int r = 0; r < 2; r++)
            {
                float sy = GiftAt(r * 3).Y;
                D.Rect(166f, sy + 14f, 320f, 14f, C(0x000000, 0.22f));
                D.Box(164f, sy, 322f, 18f, 5f, C(0x9A6A3E));
                D.Rect(164f, sy, 322f, 5f, C(0xC98F56));
                D.Rect(192f, sy + 18f, 14f, 26f, C(0x5E3E22));
                D.Rect(444f, sy + 18f, 14f, 26f, C(0x5E3E22));
            }
            for (int i = 0; i < Contests.RareTools.Count; i++)
            {
                var t = Contests.RareTools[i];
                var p = GiftAt(i);
                bool have = _gifts.Contains(t.Id);
                bool fresh = _giftT >= 0f && t.Id == _newGift;
                float pop = fresh ? 1f + 0.25f * MathF.Exp(-_giftT * 3f) * MathF.Cos(_giftT * 14f) : 1f;
                if (have) D.Glow(p.X, p.Y - 44f * k, 8f, (fresh ? 90f : 58f) * k, C(0xFFE08A, fresh ? 0.7f : 0.3f));
                D.Save();
                D.Translate(p.X, p.Y);
                D.Scale(0.92f * k * pop, 0.92f * k * pop);
                Gift(i, have);
                D.Restore();
            }
        }

        /// <summary>Hediye çizimi; kazanılmadıysa karartı.</summary>
        private void Gift(int i, bool have)
        {
            uint Q(int c) => have ? C(c) : C(0x3E2A1B);
            switch (i)
            {
                case 0: // lup
                    D.Box(-24f, -14f, 48f, 14f, 4f, Q(0x3A2A1E));
                    D.Poly(Q(0x2B2B33), -26f, -66f, 26f, -66f, 18f, -14f, -18f, -14f);
                    D.Box(-31f, -80f, 62f, 20f, 8f, Q(0xC9A23B));
                    if (have) D.Box(-22f, -76f, 44f, 8f, 4f, C(0xBFE0F2));
                    break;
                case 1: // altın tornavida
                    D.Box(-32f, -14f, 64f, 14f, 5f, Q(0x7A1F2A));
                    D.Box(-6f, -46f, 12f, 34f, 3f, Q(0xD5DBE1));
                    D.Box(-14f, -100f, 28f, 58f, 10f, Q(0xF4C04C));
                    if (have) for (int r = 0; r < 3; r++) D.Rect(-14f, -92f + r * 14f, 28f, 5f, C(0xC98A1E));
                    break;
                case 2: // çay bardağı
                    D.Box(-34f, -8f, 68f, 9f, 4f, Q(0xE9E2D0));
                    D.Poly(Q(0xB4431C), -20f, -66f, 20f, -66f, 14f, -40f, 20f, -10f, -20f, -10f, -14f, -40f);
                    D.Poly(have ? C(0xF6EFE0, 0.75f) : C(0x3E2A1B), -22f, -78f, 22f, -78f, 20f, -64f, -20f, -64f);
                    if (have) D.Rect(-22f, -78f, 44f, 4f, C(0xF4C04C));
                    break;
                case 3: // mühür
                    D.Box(-26f, -20f, 52f, 20f, 5f, Q(0xC8372D));
                    D.Box(-20f, -32f, 40f, 14f, 4f, Q(0xC9A23B));
                    D.Poly(Q(0x6B3A20), -10f, -32f, 10f, -32f, 14f, -66f, -14f, -66f);
                    D.Disc(0f, -78f, 20f, Q(0x8A4B2A));
                    if (have) D.Disc(-6f, -84f, 6f, C(0xD9A06A));
                    break;
                default: // İsviçre parça kutusu
                    D.Box(-40f, -56f, 80f, 56f, 7f, Q(0xC8372D));
                    D.Box(-40f, -62f, 80f, 16f, 6f, Q(0xE2524A));
                    if (have)
                    {
                        D.Rect(-5f, -40f, 10f, 30f, C(0xFFFFFF));
                        D.Rect(-15f, -30f, 30f, 10f, C(0xFFFFFF));
                    }
                    break;
            }
            if (!have) D.Text("?", 0f, -40f, 34, C(0xB9A98F, 0.75f), 0, false);
        }

        private void Lamp(float top)
        {
            float x = 60f, y = _bench - 520f * _s;
            y = MathF.Max(top + 90f, MathF.Min(y, top + Top + 10f));
            D.Rect(x - 3f, top, 6f, y - top, C(0x23170E));
            float a = 0.16f + (_look == 1 ? 0.18f * MathF.Sin(MathF.PI * Clamp01(_lookT / 2.2f)) : 0f);
            D.Poly(C(0xFFE9A8, a), x - 74f, y + 44f, x + 74f, y + 44f, x + 330f, _bench + 150f, x - 330f, _bench + 150f);
            D.Poly(C(0x23483C), x - 34f, y - 8f, x + 34f, y - 8f, x + 88f, y + 40f, x - 88f, y + 40f);
            D.Poly(C(0x3A7A62), x - 28f, y - 4f, x + 4f, y - 4f, x + 10f, y + 38f, x - 78f, y + 38f);
            D.Box(x - 90f, y + 36f, 180f, 10f, 5f, C(0xC9A23B));
            D.Glow(x, y + 50f, 10f, 100f, C(0xFFF0BE, 0.6f));
            D.Box(x - 20f, y - 26f, 40f, 22f, 8f, C(0xC9A23B));
        }

        private void Bench()
        {
            float y = _bench;
            D.Poly(C(0x9A6A3E), -512f, y + 34f, -470f, y, 470f, y, 512f, y + 34f, 512f, y + 262f, -512f, y + 262f);
            D.Rect(-512f, y + 34f, 1024f, 230f, C(0x9A6A3E), C(0x7C5230));
            for (int i = 0; i < 5; i++) D.Rect(-512f, y + 50f + i * 44f, 1024f, 3f, C(0x000000, 0.08f));
            D.Rect(-512f, y + 258f, 1024f, 12f, C(0xC98F56));
            D.Rect(-512f, y + 270f, 1024f, Height, C(0x5E3E22), C(0x3B2414));
            // Deri altlık
            D.Box(-196f, y + 40f, 432f, 206f, 20f, C(0x000000, 0.2f));
            D.Box(-200f, y + 32f, 432f, 206f, 20f, C(0x5A2F1E));
            D.BoxLine(-188f, y + 44f, 408f, 182f, 14f, 3f, C(0xC98F56, 0.8f));
        }

        private float WatchX => 16f;
        private float WatchY => _bench + 116f;

        private void ExamWatch()
        {
            if (_watch == null) return;
            float t = _look >= 0 ? MathF.Sin(MathF.PI * Clamp01(_lookT / 2.2f)) : 0f;
            float x = WatchX, y = WatchY - 70f * Smooth(t), w = 176f * (1f + 0.28f * Smooth(t));
            float rot = 0.12f + (_look == 2 ? 0.16f * MathF.Sin(_lookT * 9f) * t : 0f);
            D.Glow(x, y, 20f, 190f + 90f * t, C(0xFFF0BE, 0.35f + 0.3f * t));
            _watch.Full(D, x, y, w, rot);
            D.Save();
            D.Translate(x, y);
            D.Rotate(rot);
            float k = w / 176f;
            bool light = _seen[1] || _look == 1 && _lookT > 0.6f, strap = _seen[2] || _look == 2 && _lookT > 0.6f;
            if (light && _defect == WatchDefect.Cizik)
            {
                D.Zig(3f, C(0xFFFFFF, 0.9f), -44f * k, -10f * k, 18f * k, -46f * k);
                D.Zig(2.5f, C(0xFFFFFF, 0.8f), -26f * k, 20f * k, 36f * k, -14f * k);
                D.Zig(2f, C(0xFFFFFF, 0.7f), -6f * k, 40f * k, 34f * k, 16f * k);
            }
            if (light && _defect == WatchDefect.Kirli)
                for (int i = 0; i < 16; i++)
                {
                    float a = i * 2.4f, r = (34f + i * 7 % 24) * k;
                    D.Disc(MathF.Cos(a) * r, MathF.Sin(a) * r, (5f + i % 4) * k, C(0x6B4A2A, 0.6f));
                }
            if (strap && _defect == WatchDefect.KayisEski)
                for (int m = -1; m <= 1; m += 2)
                {
                    float cy = m * 112f * k;
                    D.Zig(3.5f, C(0x1A0E06, 0.85f), -22f * k, cy, -8f * k, cy + 7f * k, 4f * k, cy - 5f * k, 22f * k, cy + 5f * k);
                    D.Zig(2.5f, C(0xE9DCC0, 0.9f), -14f * k, cy + 18f * k, 2f * k, cy + 13f * k, 16f * k, cy + 21f * k);
                }
            D.Restore();
            if (_look == 0)
                for (int i = 0; i < 3; i++)
                {
                    float q = (_lookT * 0.9f + i / 3f) % 1f;
                    bool bad = _defect == WatchDefect.Bozuk;
                    if (bad && i == 2) continue;
                    D.Ring(x, y, (80f + 150f * q) * (bad ? 1f + 0.05f * MathF.Sin(q * 40f) : 1f), 80f + 150f * q, 7f, C(bad ? 0xFF8E84 : 0x7CE09D, (1f - q) * t));
                }
        }

        private MiniVec SealAt(int i) => new MiniVec(-334f + (i % 3) * 52f - (i >= 3 ? -26f : 0f), _bench + 208f + (i / 3) * 0f + (i >= 3 ? 44f : 0f));

        /// <summary>Tezgâhın önünde açık duran çıraklık defteri: beş mühür yeri.</summary>
        private void Book()
        {
            float x = -282f, y = _bench + 220f;
            D.Save();
            D.Translate(x, y);
            D.Box(-124f, -62f, 252f, 144f, 10f, C(0x000000, 0.25f));
            D.Box(-128f, -70f, 252f, 144f, 10f, C(0x7A1F2A));
            D.Box(-120f, -64f, 236f, 130f, 6f, C(0xFBF3DF));
            D.Rect(-120f, -64f, 236f, 26f, C(0xEBDDBB));
            D.Text("ÇIRAKLIK DEFTERİ", -2f, -51f, 19, C(0x7A1F2A), 0, false, 220f);
            D.Restore();
            for (int i = 0; i < Contests.SealPage; i++)
            {
                var p = SealAt(i);
                D.Ring(p.X, p.Y, 20f, 20f, 2.5f, C(0xC9B58A));
                if (i < Math.Min(_seals, Contests.SealPage)) Seal(p.X, p.Y, 1f, 1f);
            }
            // İnen mühür
            if (_stamp >= 0f && _stamp < 1.4f)
            {
                int i = Math.Min(Contests.SealPage, _stamped ? _seals : _seals + 1) - 1;
                var p = SealAt(i);
                float q = _stamp < 0.75f ? 1f - Smooth(_stamp / 0.75f) * Smooth(_stamp / 0.75f) : Smooth((_stamp - 0.85f) / 0.5f);
                D.Save();
                D.Translate(p.X, p.Y - 260f * q);
                D.Scale(1.25f, 1.25f);
                Gift(3, true);
                D.Restore();
            }
        }

        private void Seal(float x, float y, float s, float a)
        {
            D.Disc(x, y, 21f * s, C(0xC8372D, 0.9f * a));
            D.Ring(x, y, 16f * s, 16f * s, 2.5f, C(0xFBF3DF, 0.9f * a));
            CupArt.Star5(D, x, y, 11f * s, C(0xFBF3DF, 0.95f * a));
        }

        private void Tools()
        {
            float x = 300f, y = _bench + 80f;
            // Cımbız, tornavida, lup, çark tepsisi
            D.Save();
            D.Translate(x, y);
            D.Disc(96f, 40f, 62f, C(0x3B2414, 0.5f));
            D.Disc(94f, 34f, 62f, C(0xC9CED6));
            D.Disc(94f, 34f, 52f, C(0xE6EAEE));
            for (int i = 0; i < 5; i++)
            {
                float a = i * 1.26f + 0.4f;
                D.Img("Mini/g" + (i % 3 == 0 ? "16" : i % 3 == 1 ? "22" : "16"), 94f + MathF.Cos(a) * 27f, 34f + MathF.Sin(a) * 27f, i % 3 == 1 ? 36f : 28f, i % 3 == 1 ? 36f : 28f, a + (i == 1 ? Clock * 0.4f : 0f));
            }
            D.Restore();
            D.Save();
            D.Translate(x + 20f, y + 126f);
            D.Rotate(-0.16f);
            D.Box(-90f, -3f, 90f, 7f, 3f, C(0xC9CED6));
            D.Box(0f, -9f, 84f, 19f, 9f, C(0xC8372D));
            D.Box(6f, -6f, 66f, 6f, 3f, C(0xFFFFFF, 0.3f));
            D.Restore();
            D.Save();
            D.Translate(x + 64f, y + 154f);
            D.Rotate(0.08f);
            D.Zig(6f, C(0x98A2AE), -110f, 0f, 60f, -8f);
            D.Zig(6f, C(0xC9CED6), -110f, 0f, 60f, 10f);
            D.Restore();
        }

        private void Tea(float x, float y)
        {
            for (int i = 0; i < 2; i++)
                for (int k = 0; k < 6; k++)
                {
                    float q = (Clock * 0.35f + k / 6f + i * 0.5f) % 1f;
                    D.Disc(x - 8f + i * 18f + MathF.Sin(Clock * 1.6f + q * 7f + i) * 12f * q, y - 92f - q * 90f, 5f + 8f * q, C(0xFFFFFF, 0.22f * MathF.Sin(q * MathF.PI)));
                }
            D.Disc(x, y + 6f, 60f, C(0x000000, 0.12f));
            D.Box(x - 58f, y - 6f, 116f, 18f, 9f, C(0xE9E2D0));
            D.Box(x - 46f, y - 8f, 92f, 9f, 4f, C(0xFFFFFF));
            D.Poly(C(0xB4431C), x - 26f, y - 74f, x + 26f, y - 74f, x + 18f, y - 44f, x + 26f, y - 10f, x - 26f, y - 10f, x - 18f, y - 44f);
            D.Poly(C(0xD9622A, 0.8f), x - 20f, y - 72f, x - 4f, y - 72f, x - 4f, y - 14f, x - 20f, y - 14f, x - 13f, y - 44f);
            D.Poly(C(0xF6EFE0, 0.55f), x - 28f, y - 92f, x + 28f, y - 92f, x + 26f, y - 74f, x - 26f, y - 74f);
            D.Rect(x - 28f, y - 93f, 56f, 4f, C(0xF4C04C));
            D.Box(x + 36f, y - 20f, 22f, 16f, 3f, C(0xFFFFFF));
        }

        private void Speech(float top)
        {
            if (_say.Length == 0) return;
            float t = Ease(_sayT * 5f);
            float lh = 40f, w = 0f;
            foreach (string l in _say) w = MathF.Max(w, l.Length * 17f);
            w = MathF.Min(660f, w + 70f);
            float h = _say.Length * lh + 38f;
            float head = _bench + 26f - 430f * _s * 1.2f, y = MathF.Max(top + Top - 6f + h / 2f, head - h / 2f + 34f), x = 0f;
            D.Save();
            D.Translate(x, y + h / 2f);
            D.Scale(t, t);
            D.Poly(C(0xFFFBEF), 24f, -6f, 74f, -6f, 40f, 44f);
            D.Box(-w / 2f + 3f, -h + 6f, w, h, 32f, C(0x000000, 0.2f));
            D.Box(-w / 2f, -h, w, h, 32f, C(0xFFFBEF));
            for (int i = 0; i < _say.Length; i++) D.Text(_say[i], 0f, -h + 19f + lh * (i + 0.5f), 32, C(0x3A2410), 0, false, w - 40f);
            D.Restore();
        }
    }
}
