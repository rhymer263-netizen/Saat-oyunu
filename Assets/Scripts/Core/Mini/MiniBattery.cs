using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Pilli saat, dört adım. Sök: akmış pili yuvasından çek. Temizle: yeşil oksidi pamukla ov. Tak: yuvada yazan kodun
    /// pilini tepsiden seç. Ayar: akrep ile yelkovanı çevirip saati duvardaki saate getir.
    /// </summary>
    public sealed class MiniBattery : MiniPlateRepair
    {
        public sealed class Spot
        {
            public float X, Y, Dirt = 1f; // plaka birimi
            internal float Size, Rot;
        }

        public sealed class Cell : Item
        {
            public string Code;
            internal float Size;
        }

        private const float WellX = 160f, WellY = 80f, WellR = 168f, DialR = 372f;
        private static readonly string[][] Codes =
        {
            new[] { "SR626", "SR621", "SR521" }, new[] { "SR920", "SR927", "SR916" }, new[] { "CR2032", "CR2016", "CR1632" }, new[] { "LR44", "LR41", "LR54" },
        };

        public readonly List<Spot> Spots = new List<Spot>();
        public readonly List<Cell> Cells = new List<Cell>();
        /// <summary>Yuvanın istediği pil.</summary>
        public string Need { get; }
        /// <summary>Saatin gösterdiği ve göstermesi gereken dakika (12 saatlik kadran: 0-720).</summary>
        public float Minutes { get; private set; }
        public int Target { get; }
        public bool Ready => Stage < 3 || _dial >= 1f;

        private readonly Item _old = new Item { Slot = 1 };
        private bool _gone;
        private float _fallX, _fallY, _fallVx, _fallVy, _fallRot;
        private MiniVec _tip;
        private float _rub, _dial, _hold, _lastA, _click, _badT, _sec;
        private bool _turning;

        public MiniBattery(int seed) : base(seed, "Sök", "Temizle", "Tak", "Ayar")
        {
            Hint = "Akmış pili değiştir, saati ayarla.";
            Status = "Akmış pili yuvasından çek, çıkar.";
            for (int i = 0; i < 7; i++)
            {
                float a = i < 6 ? i * Tau / 6f + Rand(-0.25f, 0.25f) : 0f, r = i < 6 ? Rand(92f, 118f) : Rand(0f, 30f);
                Spots.Add(new Spot { X = WellX + MathF.Cos(a) * r, Y = WellY + MathF.Sin(a) * r, Size = Rand(120f, 160f), Rot = Rand(0f, 6f) });
            }
            var set = (string[])Pick(Codes).Clone();
            Need = set[Rng.Next(3)];
            Shuffle(set);
            for (int i = 0; i < 3; i++) Cells.Add(new Cell { Slot = i, Code = set[i], Size = set[i] == Need ? 1f : 0.93f });
            Target = Rng.Next(720);
            float off = Rand(26f, 75f) * (Chance(0.5f) ? 1f : -1f);
            Minutes = (Target + off + 720f) % 720f;
        }

        public MiniVec OldPos => At(WellX, WellY);
        public MiniVec SpotPos(Spot s) => At(s.X, s.Y);
        public MiniVec TrayPos(Cell c) => new MiniVec(SlotX(c.Slot), TrayY - 26f);
        /// <summary>Yelkovanın verilen dakikadaki ucu.</summary>
        public MiniVec DialPos(float minute)
        {
            float a = minute / 60f * Tau - MathF.PI / 2f;
            return new MiniVec(MathF.Cos(a) * DialR * 0.75f * Ps, Py + MathF.Sin(a) * DialR * 0.75f * Ps);
        }

        /// <summary>Pamuğun ucu parmağın üstündedir.</summary>
        public static float TipLift => 84f;

        protected override void Layout()
        {
            base.Layout();
            foreach (var c in Cells)
            {
                Home(c);
                if (c == Dragged) continue;
                c.X = c.HomeX;
                c.Y = c.HomeY;
                c.Scale = c.HomeScale;
            }
            if (Dragged == _old || _gone) return;
            _old.HomeX = _old.X = OldPos.X;
            _old.HomeY = _old.Y = OldPos.Y;
        }

        private void Home(Cell c)
        {
            c.HomeX = c.Placed ? OldPos.X : SlotX(c.Slot);
            c.HomeY = c.Placed ? OldPos.Y : TrayY - 26f;
            c.HomeScale = c.Placed ? 1f : 0.52f / Ps;
        }

        protected override void Down(MiniVec p)
        {
            Press = true;
            Idle = 0f;
            if (Stage == 0)
            {
                if (MiniVec.Dist(p, OldPos) < (WellR + 50f) * Ps) Grab(_old, p);
                else Status = "Yeşil yeşil akmış pili tut.";
            }
            else if (Stage == 1) _tip = new MiniVec(p.X, p.Y - TipLift);
            else if (Stage == 2)
            {
                if (p.Y <= TrayY - 160f) return;
                foreach (var c in Cells)
                    if (!c.Placed && MathF.Abs(p.X - SlotX(c.Slot)) < 160f)
                    {
                        Grab(c, p);
                        Status = "Yuvada " + Need + " yazıyor.";
                        return;
                    }
            }
            else if (Stage == 3 && _dial >= 1f && MiniVec.Dist(p.X, p.Y, 0f, Py) < DialR * Ps * 1.25f)
            {
                _turning = true;
                _lastA = MathF.Atan2(p.Y - Py, p.X);
            }
        }

        protected override void Move(MiniVec p, MiniVec d)
        {
            Idle = 0f;
            if (Dragged != null)
            {
                Carry(p, d);
                if (Dragged == _old && MiniVec.Dist(_old.X, _old.Y, OldPos.X, OldPos.Y) > WellR * Ps * 1.5f) Throw();
                return;
            }
            if (Stage == 1)
            {
                _tip = new MiniVec(p.X, p.Y - TipLift);
                float len = MathF.Sqrt(d.X * d.X + d.Y * d.Y);
                bool any = false;
                foreach (var s in Spots)
                {
                    if (s.Dirt <= 0f || MiniVec.Dist(_tip, SpotPos(s)) > 92f * Ps) continue;
                    any = true;
                    s.Dirt -= len / 330f;
                    if (s.Dirt > 0f) continue;
                    s.Dirt = 0f;
                    var q = SpotPos(s);
                    Play(MiniSfx.Pop, 1f + 0.08f * Cleaned);
                    Twinkle(q.X, q.Y, 3, 40f);
                }
                if (any)
                {
                    _rub += len;
                    if (_rub > 90f)
                    {
                        _rub = 0f;
                        Play(MiniSfx.Brush, Rand(0.95f, 1.2f), 0.5f);
                        Burst(_tip.X, _tip.Y, 3, 220f, 7f, 0x8FD6BC, 0xDDF3EA);
                    }
                }
                Status = "Yeşil lekeleri pamukla ov: " + Cleaned + "/" + Spots.Count;
                if (Cleaned < Spots.Count) return;
                Stage = 2;
                Play(MiniSfx.Ding, 1.1f);
                Hint = "Yuvada yazan kodun pilini tak.";
                Status = "Tertemiz! Şimdi " + Need + " yazan pili bul.";
                return;
            }
            if (Stage != 3 || !_turning) return;
            float a = MathF.Atan2(p.Y - Py, p.X);
            if (MiniVec.Dist(p.X, p.Y, 0f, Py) > 50f * Ps)
            {
                float turn = Turn(_lastA, a);
                Minutes = (Minutes + turn / Tau * 60f + 720f) % 720f;
                _click += MathF.Abs(turn);
                if (_click > 0.21f)
                {
                    _click %= 0.21f;
                    Play(MiniSfx.Tick, 1.3f, 0.45f);
                }
            }
            _lastA = a;
        }

        private int Cleaned
        {
            get
            {
                int n = 0;
                foreach (var s in Spots) n += s.Dirt <= 0f ? 1 : 0;
                return n;
            }
        }

        private void Throw()
        {
            Dragged = null;
            _gone = true;
            _fallX = _old.X;
            _fallY = _old.Y;
            _fallVx = _old.X >= OldPos.X ? 520f : -520f;
            _fallVy = -700f;
            Stage = 1;
            Play(MiniSfx.Thud);
            Play(MiniSfx.Whoosh);
            Shake = 9f;
            Burst(_fallX, _fallY, 18, 480f, 9f, 0x8FD6BC, 0xDDF3EA, 0x4E9A7E);
            Status = "Pil akmış! Yuvadaki yeşil oksidi pamukla ov.";
        }

        protected override void Up(MiniVec p)
        {
            Press = _turning = false;
            var q = Drop();
            var c = q as Cell;
            if (c == null)
            {
                if (q == _old) Status = "Pili yuvasından iyice dışarı çek.";
                return;
            }
            Home(c);
            if (MiniVec.Dist(c.X, c.Y, OldPos.X, OldPos.Y) > WellR * Ps + 40f)
            {
                Status = "Pili boş yuvaya sürükle.";
                return;
            }
            if (c.Code != Need)
            {
                Errors++;
                _badT = 0.7f;
                Wrong("Bu " + c.Code + ". Yuva " + Need + " istiyor, kodu iyi oku.");
                return;
            }
            c.Placed = true;
            c.Pop = 1f;
            Home(c);
            Stage = 3;
            Play(MiniSfx.Thud);
            Play(MiniSfx.Ding, 1.2f);
            Burst(OldPos.X, OldPos.Y, 22, 520f, 10f, GoldLight, White);
            Hint = "Yelkovanı çevir, saat doğruyu göstersin.";
            Status = "Pil oturdu! Yelkovanı tutup çevir.";
        }

        /// <summary>Hedefe kaç dakika var? (eksi: saat geride)</summary>
        public float Off
        {
            get
            {
                float d = (Minutes - Target) % 720f;
                return d > 360f ? d - 720f : d < -360f ? d + 720f : d;
            }
        }

        protected override void Tick(float dt)
        {
            if (!Press) Idle += dt;
            _badT -= dt;
            _sec += dt * (Stage >= 4 ? 1f : 0f);
            foreach (var c in Cells) Glide(c, dt);
            if (!_gone) Glide(_old, dt);
            else if (_fallY < Height)
            {
                _fallVy += 2900f * dt;
                _fallX += _fallVx * dt;
                _fallY += _fallVy * dt;
                _fallRot += dt * 7f;
            }
            if (Ending(dt, "Pil yeni, saat dakik.", "Pilin üstündeki kodu yuvayla karşılaştır.")) return;
            if (Stage == 3)
            {
                _dial = MathF.Min(1f, _dial + dt * (_dial < 0.05f ? 0.12f : 2.4f));
                float off = Off;
                if (_dial >= 1f && MathF.Abs(off) < 1.6f)
                {
                    _hold += dt;
                    Status = "Tamam, öyle bırak…";
                    if (_hold > 0.45f)
                    {
                        Minutes = Target;
                        Win("Tik tak… saat çalışıyor!");
                        return;
                    }
                }
                else
                {
                    _hold = 0f;
                    if (_dial >= 1f && Press)
                        Status = (off < 0f ? "Saat geride" : "Saat ileride") + (MathF.Abs(off) < 8f ? ", az kaldı." : ": " + (off < 0f ? "ileri" : "geri") + " çevir.");
                }
            }
            Progress = Stage == 0 ? 0f : Stage == 1 ? 0.12f + 0.28f * Cleaned / Spots.Count : Stage == 2 ? 0.45f
                : 0.65f + 0.3f * Clamp01(1f - MathF.Abs(Off) / 75f);
        }

        private static string TimeText(int m) => (m / 60 == 0 ? 12 : m / 60) + ":" + (m % 60).ToString("00");

        private void DrawCell(Cell c, float alpha = 1f)
        {
            float w = 336f * Ps * c.Scale * c.Size * PopScale(c);
            if (c == Dragged) D.Shadow("Mini/bat_new", c.X, c.Y, w, w, 6f, 24f, 0.5f);
            D.Img("Mini/bat_new", c.X, c.Y, w, w, 0f, alpha);
            D.Text(c.Code, c.X, c.Y + w * 0.06f, Math.Max(20, (int)(w * 0.17f)), C(0x2A3138), 0, false, w * 0.72f);
            D.Text("3 V", c.X, c.Y + w * 0.24f, Math.Max(16, (int)(w * 0.1f)), C(0x59626A), 0, false);
        }

        protected override void Draw()
        {
            DrawMat();
            DrawPlate("Mini/qz_plate");
            var o = OldPos;
            foreach (var s in Spots)
            {
                if (s.Dirt <= 0f) continue;
                var p = SpotPos(s);
                float w = s.Size * Ps * (0.6f + 0.4f * s.Dirt);
                D.Img("Mini/oxide", p.X, p.Y, w, w, s.Rot, 0.35f + 0.65f * s.Dirt);
            }
            if (Stage >= 1 && Stage < 3) Tag(Need, 120f * Ps, Py + 300f * Ps, 210f, 0xD9B25A, OnGold, 38);
            if (Stage == 2) D.Ring(o.X, o.Y, WellR * Ps, WellR * Ps, 8f, _badT > 0f ? C(Red) : C(GoldLight, 0.35f + 0.5f * Pulse));
            if (Stage == 0) D.Glow(o.X, o.Y, WellR * Ps * 0.9f, WellR * Ps * 1.6f, C(0xFF4A3A, 0.35f + 0.35f * Pulse));
            foreach (var c in Cells)
                if (c.Placed) DrawCell(c);
            if (!_gone) DrawOld(_old.X, _old.Y, 0f);

            // Tepsi: önce pamuk, sonra piller
            if (Stage < 3 || _dial < 1f)
            {
                float dy = Stage == 3 ? Ease(_dial) * 330f : 0f;
                D.Img("Mini/tray3", 0f, TrayY + dy, 1000f, 280f);
                if (Stage < 2)
                {
                    if (!(Stage == 1 && Press)) D.Img("Mini/t_swab", -30f, TrayY - 100f, 230f, 230f);
                    D.Text(Stage == 0 ? "PAMUK" : "OV", SlotX(2), TrayY - 14f, 40, C(Soft, 0.7f));
                }
                foreach (var c in Cells)
                    if (!c.Placed && c != Dragged && Stage >= 2)
                    {
                        float y = c.Y;
                        c.Y += dy;
                        DrawCell(c);
                        c.Y = y;
                    }
            }
            if (_dial > 0.05f) DrawDial();
            DrawSteps();
            if (_gone && _fallY < Height) DrawOld(_fallX, _fallY, _fallRot);
            var held = Dragged as Cell;
            if (held != null) DrawCell(held);
        }

        private void DrawOld(float x, float y, float rot)
        {
            float w = 346f * Ps, jig = Stage == 0 && Dragged == null ? MathF.Sin(Clock * 40f) * 1.6f : 0f;
            if (Dragged == _old) D.Shadow("Mini/bat_old", x, y, w, w, 6f, 24f, 0.5f);
            D.Img("Mini/bat_old", x + jig, y, w, w, rot);
        }

        /// <summary>Saat ters çevrildi: kadran plakanın üstünü kaplar, altta duvar saati.</summary>
        private void DrawDial()
        {
            float k = Ease(_dial), r = DialR * Ps;
            D.Save();
            D.Translate(0f, Py);
            D.Scale(MathF.Max(0.02f, k), 1f); // saat kendi ekseninde ters döner
            D.Img("UI/shadow", 0f, 26f, 1010f * Ps, 1010f * Ps, 0f, 0.75f);
            D.Disc(0f, 8f, r * 1.27f, C(0x3A434B));
            D.Disc(0f, 0f, r * 1.27f, C(0xAEB7BE));
            D.Disc(0f, -4f, r * 1.25f, C(0xE3E9EE));
            D.Disc(0f, 0f, r * 1.13f, C(0x59626A));
            D.Disc(0f, 0f, r * 1.1f, C(0x1F4A6B));
            D.Glow(-r * 0.3f, -r * 0.4f, r * 0.1f, r * 0.95f, C(0x6FB4E0, 0.35f));
            for (int i = 0; i < 60; i++)
            {
                float a = i / 60f * Tau, s = MathF.Sin(a), c = -MathF.Cos(a), q = i % 5 == 0 ? 0.93f : 0.98f;
                D.Zig(i % 5 == 0 ? 9f : 4f, C(Warm, i % 5 == 0 ? 1f : 0.6f), s * r * q, c * r * q, s * r * 1.04f, c * r * 1.04f);
                if (i % 5 == 0) D.Text((i == 0 ? 12 : i / 5).ToString(), s * r * 0.78f, c * r * 0.78f, (int)(62f * Ps), C(Warm), 0, false);
            }
            D.Text("QUARTZ", 0f, r * 0.36f, (int)(34f * Ps), C(Warm, 0.7f), 0, false);
            float ma = Minutes / 60f * Tau, ha = Minutes / 720f * Tau;
            if (Stage == 3 && Idle > 1.2f) D.Glow(MathF.Sin(ma) * r * 0.75f, -MathF.Cos(ma) * r * 0.75f, 20f, 90f, C(GoldLight, 0.3f + 0.3f * Pulse));
            HandShape(ha, r * 0.52f, 17f, 0xF5CD4E);
            HandShape(ma, r * 0.86f, 12f, White);
            float sa = MathF.Floor(_sec * 1f) / 60f * Tau;
            D.Zig(5f, C(0xE2584A), -MathF.Sin(sa) * r * 0.2f, MathF.Cos(sa) * r * 0.2f, MathF.Sin(sa) * r * 0.92f, -MathF.Cos(sa) * r * 0.92f);
            D.Disc(0f, 0f, 20f * Ps, C(0xD9A93A));
            D.Disc(-4f, -5f, 7f * Ps, C(0xFFF6D8));
            if (Shine > 0f) Gleam(0f, 0f, Round, r * 1.25f, Shine, 0.6f);
            D.Restore();

            float y = TrayY + (1f - k) * 330f;
            D.Box(-480f, y - 118f, 960f, 250f, 40f, C(0x3A1C0D));
            D.Box(-480f, y - 126f, 960f, 250f, 40f, C(0x6B3A1E));
            D.Box(-452f, y - 100f, 904f, 198f, 26f, C(0x08140F));
            D.Text("ŞU AN SAAT", -420f, y - 62f, 34, C(0x7CFFB0, 0.6f), -1, false);
            D.Text(TimeText(Target), -420f, y + 24f, 118, C(0x7CFFB0), -1, false);
            float off = Off;
            bool good = Stage >= 4 || MathF.Abs(off) < 1.6f;
            int col = good ? 0x7CFFB0 : MathF.Abs(off) < 8f ? 0xF5E27A : 0xFF8E7A;
            D.Text("SENİN SAAT", 420f, y - 62f, 34, C(col, 0.7f), 1, false);
            D.Text(TimeText((int)MathF.Round(Minutes) % 720), 420f, y + 24f, 118, C(col), 1, false);
        }

        private void HandShape(float a, float len, float w, int rgb)
        {
            D.Save();
            D.Rotate(a);
            for (int i = 0; i < 2; i++)
            {
                float o = i == 0 ? 7f : 0f;
                uint c = i == 0 ? C(Black, 0.35f) : C(rgb);
                D.Poly(c, -w * 0.6f + o, 60f * Ps + o, -w + o, -len * 0.55f + o, o, -len + o, w + o, -len * 0.55f + o, w * 0.6f + o, 60f * Ps + o);
            }
            D.Restore();
        }

        protected override void Over()
        {
            if (Stage == 1 && Press) D.Img("Mini/t_swab", _tip.X, _tip.Y, 420f, 420f, 0f, 1f, 0.09f, 0.09f);
            if (Press) return;
            var o = OldPos;
            if (Stage == 0)
            {
                float t = Clock % 1.5f, m = Smooth((t - 0.3f) / 0.8f);
                Hand(o.X + m * 60f, o.Y - m * 300f * Ps, t > 0.2f && t < 1.2f);
            }
            else if (Stage == 1 && Idle > 0.8f) Hand(o.X + MathF.Sin(Clock * 7f) * 90f, o.Y + 30f, true);
            else if (Stage == 3 && _dial >= 1f && Idle > 1.2f)
            {
                var q = DialPos(Minutes + MathF.Sin(Clock * 2.4f) * 5f);
                Hand(q.X, q.Y, true);
            }
        }
    }
}
