using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Tamirciler Kupası sahnesi: aşağıdan yukarı büyüyen eleme ağacı (sekiz yüz, dört, iki, kupa). Bir tur bitince
    /// kazananların kartı dalı tırmanır, dal altın rengine döner; elenenler solar ve puanları altlarında kalır. Kupa
    /// bitince tören: kazandıysan kupa senin ellerinde ve çarşı ayakta; değilse kürsüde şampiyon ve senin madalyan.
    /// Kuralları Bracket bilir, burası yalnız gösterir.
    /// </summary>
    public sealed class MiniBracket : MiniPlay
    {
        private const float StepTime = 1.15f;

        private readonly Bracket _cup;
        private readonly List<double> _scores;
        private readonly MiniPerson[] _faces;
        private readonly MiniPerson _me = Player();
        private readonly string _champion;  // son şampiyon (taç takar)
        private readonly float[] _blink = new float[8];

        private int _shown;      // görünen kat (0: yalnız yapraklar, 3: şampiyon belli)
        private float _t;        // sıradaki kata geçiş (0-1)
        private float _wait;
        private float _pulse;
        private float _confetti;
        private bool _ceremony;
        private float _cer;
        private float _flash;
        private int _place;

        /// <summary>Üstteki çipler için bırakılan boşluk.</summary>
        public float Top = 250f;
        /// <summary>Ağaç son tura kadar açıldı mı?</summary>
        public bool Settled => _shown >= Target;
        /// <summary>Ağaç yeni açıldı (ekran paneli yeniler).</summary>
        public Action Settling;

        public MiniBracket(Bracket cup, List<double> scores, string lastChampion, bool animateLast, int seed) : base(seed)
        {
            Limit = 1e9f;
            Used = true;
            _cup = cup;
            _scores = scores;
            _champion = lastChampion;
            _faces = new MiniPerson[Rivals.All.Count];
            for (int i = 0; i < _faces.Length; i++)
            {
                var r = Rivals.All[i];
                _faces[i] = new MiniPerson(r.Look, r.Female, r.Tier, r.Persona);
            }
            for (int i = 0; i < _blink.Length; i++) _blink[i] = Rand(0.5f, 5f);
            _shown = Target;
            if (animateLast && scores.Count > 0)
            {
                _shown = scores.Count - 1;
                _wait = 0.35f;
            }
        }

        /// <summary>Oyuncunun sahnelerdeki yüzü.</summary>
        public static MiniPerson Player() => new MiniPerson(CustomerStyle.PlayerLook, false, 1, Persona.Esnaf);

        private int Target => _cup.Over(_scores) ? Bracket.Rounds : Math.Min(Bracket.Rounds, _scores.Count);

        /// <summary>Yeni puan eklendi: ağaç kaldığı yerden tırmanır.</summary>
        public void Continue() => _wait = 0.3f;

        /// <summary>Animasyonu beklemeden sonuna atlar.</summary>
        public void Skip()
        {
            _shown = Target;
            _t = 0f;
            Settling?.Invoke();
        }

        /// <summary>Kupa töreni.</summary>
        public void Ceremony(int place)
        {
            _ceremony = true;
            _place = place;
            _cer = 0f;
            if (place <= 3) Play(MiniSfx.Fanfare, 1f, 0.7f);
            _confetti = place == 1 ? 6f : 1.6f;
        }

        public bool InCeremony => _ceremony;

        // ------------------------------------------------------------------
        //  Yerleşim

        private float _s = 1f;
        private readonly float[] _y = new float[4];

        protected override void Layout()
        {
            float free = Height - Top - 40f;
            _s = Clamp(free / 1010f, 0.62f, 1.12f);
            float bottom = Height / 2f - 68f * _s;
            // Boy bollaştıkça katların arası açılır
            float gap = (free - 68f * _s - (174f + 184f + 206f + 180f) * _s) / 3f;
            gap = Clamp(gap, 34f, 150f);
            _y[0] = bottom;
            _y[1] = _y[0] - 174f * _s - gap;
            _y[2] = _y[1] - 184f * _s - gap;
            _y[3] = _y[2] - 118f * _s;
        }

        private static float SlotX(int level, int i)
        {
            float step = 126f * (1 << level);
            return -441f - 63f + step * (i + 0.5f);
        }

        private float CardW(int level) => new[] { 114f, 126f, 146f, 168f }[level] * (level == 0 ? 1f : _s < 1f ? 0.5f + 0.5f * _s : _s);
        private float CardH(int level) => CardW(level) * 1.36f * (level == 0 ? Clamp(_s, 0.8f, 1.05f) : 1f);

        protected override void Down(MiniVec p)
        {
            if (_ceremony)
            {
                Burst(p.X, p.Y, 14, 420f, 12f, 0xF4C04C, 0xE8475A, 0x5AA7D0, 0xFFFFFF);
                Play(MiniSfx.Pop, 1.1f, 0.4f);
                return;
            }
            if (!Settled) Skip();
        }

        protected override void Tick(float dt)
        {
            _pulse += dt;
            for (int i = 0; i < _blink.Length; i++)
            {
                _blink[i] -= dt;
                if (_blink[i] < -0.13f) _blink[i] = Rand(2f, 6f);
            }
            if (_ceremony)
            {
                _cer += dt;
                _flash -= dt;
                if (_flash < 0f && _place == 1) _flash = Rand(0.25f, 0.8f);
            }
            else if (_shown < Target)
            {
                if (_wait > 0f) _wait -= dt;
                else
                {
                    if (_t == 0f) Play(MiniSfx.Whoosh, 0.9f + _shown * 0.12f, 0.5f);
                    _t += dt / StepTime;
                    if (_t >= 1f)
                    {
                        _t = 0f;
                        _shown++;
                        _wait = 0.45f;
                        for (int i = 0; i < 8 >> _shown; i++)
                            if (_cup.At(_shown, i, _scores) == Bracket.Player)
                            {
                                Play(MiniSfx.Star, 1f + _shown * 0.1f);
                                Burst(SlotX(_shown, i), SlotY(_shown) - 80f, 20, 420f, 11f, 0xF4C04C, 0xFFF3C0, 0xFFFFFF);
                            }
                        Play(MiniSfx.Ding, 0.9f + _shown * 0.1f, 0.4f);
                        if (_shown == Bracket.Rounds) _confetti = 1.4f;
                        if (_shown >= Target) Settling?.Invoke();
                    }
                }
            }
            if (_confetti > 0f)
            {
                _confetti -= dt;
                for (int i = 0; i < 2; i++)
                {
                    var q = Part(Rand(-520f, 520f), -Height / 2f - 10f, Rand(-60f, 60f), Rand(200f, 380f), C(Pick(0xF5CD4E, 0xF0506E, 0x4E8AC8, 0x3FA563, 0xFFFFFF)), Rand(8f, 15f), Rand(2f, 3.2f), 110f);
                    q.Square = true;
                    q.Grow = 0.8f;
                }
            }
        }

        private float SlotY(int level) => _y[level];

        // ------------------------------------------------------------------
        //  Çizim

        protected override void Draw()
        {
            Hall();
            if (_ceremony)
            {
                if (_place == 1) Lift();
                else Podium();
                return;
            }
            Tree();
        }

        private void Hall()
        {
            float h = Height, top = -h / 2f;
            D.Rect(-512f, top, 1024f, h, C(0x1C2550), C(0x46509A));
            float a = 0.09f + 0.02f * MathF.Sin(Clock * 1.3f);
            CupArt.Beam(D, -400f, top + 60f, -240f, h / 2f, 150f, a);
            CupArt.Beam(D, -150f, top + 60f, -60f, h / 2f, 140f, a);
            CupArt.Beam(D, 150f, top + 60f, 60f, h / 2f, 140f, a);
            CupArt.Beam(D, 400f, top + 60f, 240f, h / 2f, 150f, a);
            CupArt.Truss(D, top, -400f, -150f, 150f, 400f);
        }

        private void Tree()
        {
            float h = Height, top = -h / 2f;
            // Tribün: ağacın iki yanında kararan kalabalık
            for (int r = 0; r < 2; r++)
                for (int i = 0; i < 12; i++)
                {
                    float x = -520f + i * 94f + r * 40f, y = _y[2] - 30f + r * 70f + 5f * MathF.Sin(Clock * 1.6f + i * 1.7f + r);
                    int c = r == 0 ? 0x2B3668 : 0x26305E;
                    D.Disc(x, y, 30f, C(c));
                    D.Box(x - 48f, y + 24f, 96f, h, 36f, C(c));
                }
            float board = _y[1] - CardH(1) - 40f;
            D.Rect(-512f, _y[2] + 60f, 1024f, h, C(0x26305E, 0f), C(0x1A2146, 0.9f));
            CupArt.Bunting(D, -540f, top + 70f, -150f, top + 120f, 60f, 9, Clock * 1.6f);
            CupArt.Bunting(D, 150f, top + 120f, 540f, top + 70f, 60f, 9, Clock * 1.6f + 2f);

            // Tabela (kupa şampiyonun tepesine çıkınca yerini ona bırakır)
            float sy = top + Top + 2f;
            D.Save();
            D.Alpha *= _shown == 3 ? 0f : _shown == 2 && _t > 0f ? 1f - Smooth(_t) : 1f;
            D.Box(-262f, sy - 38f, 524f, 76f, 14f, C(0x8E2219));
            D.Box(-262f, sy - 42f, 524f, 76f, 14f, C(0xC8372D));
            D.BoxLine(-253f, sy - 33f, 506f, 58f, 10f, 4f, C(0xF4C04C));
            D.Text("TAMİRCİLER KUPASI", 0f, sy - 4f, 40, C(0xFFF4DC), 0, true, 480f);
            D.Restore();

            // Dallar: önce sönük, üstüne yanan
            for (int level = 0; level < 3; level++)
                for (int i = 0; i < 8 >> level; i++) Branch(level, i, false);
            for (int level = 0; level < 3; level++)
                for (int i = 0; i < 8 >> level; i++)
                {
                    int who = Who(level, i);
                    if (who == Bracket.Unknown) continue;
                    bool done = level < _shown, moving = level == _shown && _t > 0f;
                    if ((done || moving) && Winner(level, i)) Branch(level, i, true, done ? 1f : Smooth(_t));
                }

            // Kupa: şampiyonun yerinin tepesinde
            float cx = 0f, cy = _y[3] - (_shown == 3 ? CardH(3) + 8f : CardH(3) * 0.36f) * 1f;
            float cs = _s * 1.02f;
            D.Glow(cx, cy - 100f * cs, 20f, 230f * cs, C(0xFFE08A, 0.5f + 0.1f * MathF.Sin(Clock * 2.2f)));
            for (int i = 0; i < 12; i++)
            {
                float r = Clock * 0.25f + i * Tau / 12f, r0 = 110f * cs, r1 = 200f * cs, w = 0.09f;
                D.Poly(C(0xFFE9A8, 0.13f), cx + MathF.Cos(r - w) * r0, cy - 110f * cs + MathF.Sin(r - w) * r0, cx + MathF.Cos(r - w) * r1, cy - 110f * cs + MathF.Sin(r - w) * r1,
                    cx + MathF.Cos(r + w) * r1, cy - 110f * cs + MathF.Sin(r + w) * r1, cx + MathF.Cos(r + w) * r0, cy - 110f * cs + MathF.Sin(r + w) * r0);
            }
            CupArt.Cup(D, cx, cy, cs, 1, Clock * 0.35f);

            // Sıradaki maç: iki kartın çevresinde ışık
            if (!_cup.Over(_scores) && _shown == Target)
            {
                int round = _scores.Count, mine = _cup.SlotOf(round);
                float a = 0.55f + 0.45f * MathF.Sin(_pulse * 4f);
                foreach (int i in new[] { mine, mine ^ 1 })
                {
                    float w = CardW(round) + 18f, ch = CardH(round) + 18f;
                    D.Glow(SlotX(round, i), SlotY(round) - ch / 2f, w * 0.3f, w * 0.95f, C(0xFFE08A, 0.35f * a));
                    D.BoxLine(SlotX(round, i) - w / 2f, SlotY(round) - ch + 9f, w, ch, 20f, 6f, C(i == mine ? 0xF5CD4E : 0xFF7A6B, a));
                }
            }

            for (int level = 0; level <= 3; level++)
                for (int i = 0; i < 8 >> level; i++)
                {
                    int who = Who(level, i);
                    float x = SlotX(level, i), y = SlotY(level);
                    if (who == Bracket.Unknown)
                    {
                        if (level < 3) Empty(level, x, y);
                        continue;
                    }
                    bool moving = level == _shown && _t > 0f && level < 3;
                    bool lost = level < 3 && (level < _shown || moving) && !Winner(level, i);
                    Card(level, x, y, who, lost, level < 3 && level < _shown);
                }
            // Tırmanan kartlar
            if (_t > 0f && _shown < 3)
                for (int i = 0; i < 8 >> _shown; i++)
                {
                    if (!Winner(_shown, i)) continue;
                    var p = Climb(_shown, i, Smooth(_t));
                    float k = Smooth(_t);
                    Card(k < 0.5f ? _shown : _shown + 1, p.X, p.Y, _cup.At(_shown, i, _scores), false, false);
                }
            // VS rozeti
            if (!_cup.Over(_scores) && _shown == Target)
            {
                int round = _scores.Count, a = _cup.SlotOf(round) & ~1;
                float x = (SlotX(round, a) + SlotX(round, a + 1)) / 2f, y = SlotY(round) - CardH(round) * 0.5f, k = 1f + 0.06f * MathF.Sin(_pulse * 4f);
                D.Disc(x, y, 31f * k, C(0x8E2219));
                D.Disc(x, y - 2f, 28f * k, C(0xE0463A));
                D.Text("VS", x, y - 2f, 28, C(0xFFF4DC));
            }
        }

        private int Who(int level, int i) => level <= _shown ? _cup.At(level, i, _scores) : Bracket.Unknown;

        /// <summary>Bu yuvadaki, kendi maçını kazandı mı?</summary>
        private bool Winner(int level, int i) => level < 3 && _cup.At(level + 1, i >> 1, _scores) == _cup.At(level, i, _scores) && _cup.At(level, i, _scores) != Bracket.Unknown;

        private MiniVec Climb(int level, int i, float t)
        {
            float x0 = SlotX(level, i), y0 = SlotY(level), x1 = SlotX(level + 1, i >> 1), y1 = SlotY(level + 1);
            return new MiniVec(Lerp(x0, x1, Smooth(Clamp01((t - 0.2f) / 0.6f))), Lerp(y0, y1, Smooth(t)));
        }

        private void Branch(int level, int i, bool lit, float t = 1f)
        {
            float x0 = SlotX(level, i), y0 = SlotY(level) - CardH(level) + 6f, x1 = SlotX(level + 1, i >> 1), y1 = SlotY(level + 1) + 4f;
            if (level == 2)
            {
                // Finalistlerden şampiyona: yandan girer
                y0 = SlotY(2) - CardH(2) * 0.42f;
                x0 += (x1 > x0 ? 1f : -1f) * CardW(2) * 0.4f;
                float mx = Lerp(x0, x1, 0.45f), ty = SlotY(3) - CardH(3) * 0.4f;
                Path(lit, t, x0, y0, mx, y0, mx, ty, x1, ty);
                return;
            }
            float my = (y0 + y1) / 2f;
            Path(lit, t, x0, y0, x0, my, x1, my, x1, y1);
        }

        private void Path(bool lit, float t, params float[] p)
        {
            if (!lit)
            {
                D.Zig(13f, C(0x141A38), p);
                D.Zig(7f, C(0x5B66A8), p);
                return;
            }
            // Yalnız geçilen kısmı yanar
            float total = 0f;
            for (int k = 2; k < p.Length; k += 2) total += MiniVec.Dist(p[k - 2], p[k - 1], p[k], p[k + 1]);
            float left = total * t;
            var pts = new List<float> { p[0], p[1] };
            for (int k = 2; k < p.Length && left > 0f; k += 2)
            {
                float d = MiniVec.Dist(p[k - 2], p[k - 1], p[k], p[k + 1]), q = d <= 0f ? 1f : MathF.Min(1f, left / d);
                pts.Add(Lerp(p[k - 2], p[k], q));
                pts.Add(Lerp(p[k - 1], p[k + 1], q));
                left -= d;
            }
            var xy = pts.ToArray();
            D.Zig(22f, C(0xF4C04C, 0.25f), xy);
            D.Zig(11f, C(0xF4C04C), xy);
            D.Zig(4f, C(0xFFF3C0), xy);
        }

        private void Empty(int level, float x, float y)
        {
            float w = CardW(level), h = CardH(level);
            D.Box(x - w / 2f, y - h, w, h, 16f, C(0x1A2146, 0.92f));
            D.BoxLine(x - w / 2f, y - h, w, h, 16f, 4f, C(0x5B66A8));
            D.Text("?", x, y - h * 0.54f, (int)(w * 0.5f), C(0x7F8AC8));
        }

        private static readonly int[] Tints = { 0x7A3B52, 0x7A6A4A, 0x3F6E86, 0x8A5A34, 0x6B4A86, 0x55705E, 0xB0622E };

        private void Card(int level, float x, float y, int who, bool lost, bool scored)
        {
            float w = CardW(level), h = CardH(level), name = MathF.Max(28f, w * 0.27f);
            bool me = who == Bracket.Player;
            var person = me ? _me : _faces[who];
            string text = me ? "SEN" : Rivals.All[who].Name;
            float a = lost ? 0.62f : 1f;
            D.Box(x - w / 2f + 3f, y - h + 7f, w, h, 16f, C(0x000000, 0.35f));
            D.Box(x - w / 2f - 4f, y - h - 4f, w + 8f, h + 8f, 19f, C(me ? 0xF4C04C : lost ? 0x59618E : 0xE9DFC8));
            int tint = me ? 0x3E6FA3 : Tints[who];
            D.Box(x - w / 2f, y - h, w, h, 16f, C(lost ? 0x3B4270 : tint));
            D.Glow(x, y - h * 0.62f, w * 0.1f, w * 0.52f, C(0xFFFFFF, lost ? 0.05f : 0.2f));
            string mood = lost ? "annoyed" : level == 3 ? "bigsmile" : level > 0 ? "happy" : "neutral";
            person.Bust(D, x, y - name + 3f, w * 0.96f, mood, _blink[me ? 7 : who] < 0f, a);
            // İsim şeridi
            uint strip = C(me ? 0xF4C04C : lost ? 0x4A5284 : 0x2A1C12);
            D.Box(x - w / 2f, y - name, w, name, 14f, strip);
            D.Rect(x - w / 2f, y - name, w, name * 0.5f, strip);
            D.Text(text, x, y - name * 0.5f - 1f, (int)(name * 0.76f), C(me ? 0x3A2508 : lost ? 0xB9BFE0 : 0xFFF4DC), 0, false, w - 12f);
            // Son şampiyonun tacı
            if (level == 0 && (me ? _champion == "sen" : Rivals.All[who].Id == _champion) && !lost)
                D.Img("Icons/crown", x, y - h - 8f, 52f, 52f, 0.05f * MathF.Sin(Clock * 2f), 1f, 0.5f, 0.62f, 1f, 1f, C(0xF5CD4E));
            if (scored)
            {
                double sc = me ? _scores[level] : _cup.ScoreOf(who, level);
                string pc = "%" + (int)Math.Round(sc * 100);
                D.Box(x - 34f, y + 6f, 68f, 30f, 14f, C(lost ? 0x141A38 : 0x2F8F57, 0.92f));
                D.Text(pc, x, y + 21f, 22, C(lost ? 0xB9BFE0 : 0xFFFFFF), 0, false);
            }
        }

        // ------------------------------------------------------------------
        //  Tören

        /// <summary>Sahnenin önündeki kalabalık: bütün rakipler sana bakıyor, en önde Kenan (o alkışlamıyor).</summary>
        private void Lift()
        {
            float h = Height, top = -h / 2f, t = Ease(_cer / 1.1f);
            int kenan = Rivals.IndexOf("kenan");
            CupArt.Bunting(D, -540f, top + 70f, 0f, top + 110f, 70f, 12, Clock * 1.8f);
            CupArt.Bunting(D, 0f, top + 110f, 540f, top + 70f, 70f, 12, Clock * 1.8f + 2f);
            float front = h * 0.31f;
            // Arka sıralar
            for (int r = 0; r < 3; r++)
                for (int i = 0; i < 11; i++)
                {
                    float x = -510f + i * 102f + (r % 2) * 46f, y = front - 330f + r * 72f - MathF.Abs(MathF.Sin(Clock * 6f + i * 1.9f + r * 2f)) * 16f;
                    int c = new[] { 0x343F7C, 0x2D3870, 0x273163 }[r];
                    D.Disc(x, y, 34f, C(c));
                    D.Box(x - 52f, y + 26f, 104f, 300f, 40f, C(c));
                    if ((i + r) % 3 != 0) continue;
                    float arm = MathF.Sin(Clock * 6f + i) * 6f;
                    D.Zig(20f, C(c), x - 44f, y + 60f, x - 62f + arm, y - 40f);
                    D.Zig(20f, C(c), x + 44f, y + 60f, x + 62f + arm, y - 40f);
                }
            // Rakipler: dördü arkada, üçü önde
            int[] back = { Rivals.IndexOf("sabri"), Rivals.IndexOf("nermin"), Rivals.IndexOf("ferhat"), Rivals.IndexOf("ayten") };
            for (int i = 0; i < 4; i++) Fan(back[i], -372f + i * 248f, front + 60f, 250f, "bigsmile", i);
            Fan(Rivals.IndexOf("hayri"), -330f, front + 210f, 300f, "bigsmile", 5f);
            Fan(Rivals.IndexOf("arda"), 330f, front + 210f, 300f, "bigsmile", 6.4f);
            float ky = front + 214f;
            _faces[kenan].Bust(D, 0f, ky, 300f, "annoyed", _blink[kenan] < 0f);
            // Bariyer
            D.Rect(-512f, front + 190f, 1024f, h, C(0x7A4A2E), C(0x3E2413));
            D.Rect(-512f, front + 190f, 1024f, 12f, C(0xC98F56));
            for (int i = 0; i < 9; i++) D.Poly(C(i % 2 == 0 ? 0xF4C04C : 0xC8372D), -500f + i * 120f, front + 202f, -420f + i * 120f, front + 202f, -460f + i * 120f, front + 250f);

            // Ellerin ve kupa
            float cy = Lerp(h / 2f + 420f, h * 0.02f, t) + MathF.Sin(Clock * 2.2f) * 9f, sway = 0.05f * MathF.Sin(Clock * 1.7f);
            float s = Clamp(h / 1150f, 0.85f, 1.35f) * 1.5f;
            D.Glow(0f, cy - 160f * s / 1.5f, 40f, 420f, C(0xFFE08A, 0.55f));
            for (int i = 0; i < 14; i++)
            {
                float r = Clock * 0.3f + i * Tau / 14f, w = 0.07f, r0 = 150f, r1 = 560f, y = cy - 150f * s / 1.5f;
                D.Poly(C(0xFFE9A8, 0.12f * t), MathF.Cos(r - w) * r0, y + MathF.Sin(r - w) * r0, MathF.Cos(r - w) * r1, y + MathF.Sin(r - w) * r1,
                    MathF.Cos(r + w) * r1, y + MathF.Sin(r + w) * r1, MathF.Cos(r + w) * r0, y + MathF.Sin(r + w) * r0);
            }
            Arm(-1f, cy, s);
            Arm(1f, cy, s);
            CupArt.Cup(D, 0f, cy, s, 1, Clock * 0.5f, sway);
            Fingers(-1f, cy, s, sway);
            Fingers(1f, cy, s, sway);
            Ribbon("ŞAMPİYON!", top + Top + 20f, t);
        }

        private void Fan(int who, float x, float y, float w, string mood, float phase) =>
            _faces[who].Bust(D, x, y - MathF.Abs(MathF.Sin(Clock * 5.4f + phase * 1.3f)) * 22f, w, mood, _blink[who] < 0f);

        private void Arm(float side, float cy, float s)
        {
            float hx = side * 62f * s / 1.1f, hy = cy - 30f * s;
            D.Poly(C(0xDEDACE), side * 400f, Height / 2f + 40f, side * 210f, Height / 2f + 40f, hx - side * 26f, hy + 70f, hx + side * 44f, hy + 50f);
            D.Poly(C(0xF2EFE8), side * 380f, Height / 2f + 40f, side * 250f, Height / 2f + 40f, hx - side * 14f, hy + 70f, hx + side * 38f, hy + 54f);
            D.Box(hx - 42f, hy + 34f, 84f, 40f, 16f, C(0xFFFFFF));
            D.Box(hx - 36f, hy - 20f, 72f, 74f, 32f, C(0xE4AD82));
        }

        /// <summary>Kaidenin üstüne sarılan parmaklar.</summary>
        private void Fingers(float side, float cy, float s, float rot)
        {
            D.Save();
            D.Translate(0f, cy);
            D.Rotate(rot);
            for (int i = 0; i < 4; i++)
            {
                float x = side * (36f + 0f * i) * s / 1.1f, y = -40f * s + i * 17f * s / 1.5f;
                D.Box(x - 26f + side * 8f, y - 9f, 62f - 10f * MathF.Abs(i - 1.2f), 19f, 9.5f, C(i % 2 == 0 ? 0xEDBB92 : 0xE4AD82));
            }
            D.Restore();
        }

        private void Podium()
        {
            float h = Height, top = -h / 2f, t = Ease(_cer / 0.9f), floor = h / 2f - 36f;
            float s = Clamp(h / 1100f, 0.75f, 1.2f);
            for (int r = 0; r < 2; r++)
                for (int i = 0; i < 12; i++)
                {
                    float x = -520f + i * 94f + r * 40f, y = floor - 420f * s + r * 76f - MathF.Abs(MathF.Sin(Clock * 4f + i * 1.7f + r)) * 8f;
                    int c = r == 0 ? 0x2F3A72 : 0x283264;
                    D.Disc(x, y, 32f, C(c));
                    D.Box(x - 50f, y + 26f, 100f, h, 38f, C(c));
                }
            CupArt.Bunting(D, -540f, top + 70f, 0f, top + 110f, 70f, 12, Clock * 1.6f);
            CupArt.Bunting(D, 0f, top + 110f, 540f, top + 70f, 70f, 12, Clock * 1.6f + 2f);
            D.Rect(-512f, floor - 40f, 1024f, h, C(0x8A5A34), C(0x4F301A));
            D.Rect(-512f, floor - 40f, 1024f, 9f, C(0xC68C52));

            int champ = _cup.Champion(_scores);
            // Finalin kaybedeni ve yarı finalistler
            int a = _cup.At(2, 0, _scores), b = _cup.At(2, 1, _scores), second = a == champ ? b : a, third = Bracket.Unknown;
            for (int i = 0; i < 4; i++)
            {
                int who = _cup.At(1, i, _scores);
                if (who == champ || who == second || who == Bracket.Unknown) continue;
                if (third == Bracket.Unknown || who == Bracket.Player) third = who;
            }
            Step(-318f, floor, 250f * s, 2, second, s, t);
            Step(318f, floor, 190f * s, 3, third, s, t);
            Step(0f, floor, 330f * s, 1, champ, s, t);
            Ribbon(_place == 2 ? "GÜMÜŞ MADALYA" : _place == 3 ? "BRONZ MADALYA" : "KÜRSÜ", top + Top + 20f, t);
        }

        private void Step(float x, float floor, float height, int place, int who, float s, float t)
        {
            float w = 290f * MathF.Min(1f, 0.8f + 0.2f * s), y = floor - height * t;
            int k = place - 1;
            if (who != Bracket.Unknown)
            {
                bool me = who == Bracket.Player;
                float bw = 262f * MathF.Min(1.05f, s), by = y + 6f - (place == 1 ? MathF.Abs(MathF.Sin(Clock * 3f)) * 10f : 0f);
                if (place == 1 || me) D.Glow(x, by - bw * 0.6f, 30f, bw * 0.95f, C(0xFFE08A, 0.4f));
                (me ? _me : _faces[who]).Bust(D, x, by, bw, place == 1 ? "bigsmile" : me ? "happy" : "neutral", _blink[me ? 7 : who] < 0f);
                if (place == 1) CupArt.Cup(D, x + bw * 0.52f, by + 4f, 0.72f * s, 1, Clock * 0.4f, 0.08f);
                CupArt.Medal(D, x, by - bw * 0.1f, 0.62f * s, place);
            }
            D.Rect(x - w / 2f, y, w, floor - y, C(CupArt.Metal[k, 0]), C(CupArt.Metal[k, 1]));
            D.Rect(x - w / 2f, y, w, 14f, C(CupArt.Metal[k, 2]));
            D.Rect(x + w / 2f - 34f, y + 14f, 34f, floor - y - 14f, C(0x000000, 0.1f));
            D.Text(place.ToString(), x, y + 74f * s, (int)(88f * s), C(0xFFFFFF));
            if (who == Bracket.Unknown) return;
            string name = who == Bracket.Player ? "SEN" : Rivals.All[who].Name;
            if (floor - y < 130f * s) return;
            float nw = 60f + name.Length * 19f;
            D.Box(x - nw / 2f, y + 128f * s - 24f, nw, 48f, 22f, C(who == Bracket.Player ? 0x3A2508 : 0x000000, who == Bracket.Player ? 1f : 0.4f));
            D.Text(name, x, y + 128f * s, 30, C(who == Bracket.Player ? 0xF5CD4E : 0xFFFFFF), 0, false, nw - 20f);
        }

        private void Ribbon(string text, float y, float t)
        {
            float w = (120f + text.Length * 40f) * t;
            if (w < 40f) return;
            D.Poly(C(0x8E2219), -w / 2f - 58f, y - 26f, -w / 2f + 30f, y - 26f, -w / 2f + 30f, y + 62f, -w / 2f - 58f, y + 62f, -w / 2f - 26f, y + 18f);
            D.Poly(C(0x8E2219), w / 2f + 58f, y - 26f, w / 2f - 30f, y - 26f, w / 2f - 30f, y + 62f, w / 2f + 58f, y + 62f, w / 2f + 26f, y + 18f);
            D.Box(-w / 2f, y - 46f, w, 92f, 10f, C(0xC8372D));
            D.Rect(-w / 2f, y - 38f, w, 4f, C(0xF4C04C));
            D.Rect(-w / 2f, y + 34f, w, 4f, C(0xF4C04C));
            D.Text(text, 0f, y, 62, C(0xFFF4DC), 0, true, MathF.Max(20f, w - 40f));
        }

        protected override void Over()
        {
            if (!_ceremony || _place != 1 || _flash > 0.12f) return;
            float x = -460f + (int)(_cer * 7f) * 311 % 920, y = Height * 0.12f + (int)(_cer * 5f) * 71 % 120;
            D.Star(x, y, 64f, C(0xFFFFFF, 0.9f));
            D.Glow(x, y, 4f, 90f, C(0xFFFFFF, 0.7f));
        }
    }
}
