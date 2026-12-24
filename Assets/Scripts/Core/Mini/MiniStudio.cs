using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Kadran TV stüdyosu: ampullü tabela, dev ekran, sunucu Nazlı, sehpada saat ve üç yarışmacı kürsüsü. "Kaç Para Eder?"
    /// (<see cref="MiniShow"/>) ve "Hangi Marka?" (<see cref="MiniBrand"/>) burada geçer. Cevap kilitlenince önce konukların
    /// tahtası, sonra dev ekranda doğrusu açılır.
    /// </summary>
    public abstract class MiniStudio : MiniPlay
    {
        protected const float RevealTime = 3.4f;

        private readonly MiniPerson _host = new MiniPerson(PriceShow.HostLook, true, 3, Persona.IsInsani);
        private readonly MiniPerson[] _people = new MiniPerson[3];
        protected readonly string[] Names = new string[3];
        private readonly float[] _blink = { 1f, 2.2f, 3.1f, 4f };
        private readonly int[] _points = new int[3];

        protected MiniWatch Watch;
        protected int Index;             // kaçıncı saat
        private float _in = 1f;          // yeni saatin gelişi
        protected bool Closing;          // cevap verildi, tahtalar açılıyor ya da açıldı
        protected float Rev = 99f;       // açılış süresi
        private int _beat;
        private string[] _say = Array.Empty<string>();
        private float _sayT = 9f;
        private float _confetti;
        protected int Final;             // final derecesi (0: yayın sürüyor)

        /// <summary>Üstteki çipler için bırakılan boşluk.</summary>
        public float Top = 250f;
        /// <summary>Oyuncu cevabını seçebilir mi?</summary>
        public bool Active;
        /// <summary>Açılış bitti, sonuç okunabilir.</summary>
        public Action Revealed;

        public bool Revealing => Closing && Rev < RevealTime;
        protected bool Shown => Closing && Rev > 2.95f;

        // Oyunun kendisi
        protected abstract string Title { get; }
        /// <summary>Dev ekrandaki yazı.</summary>
        protected abstract string Board(out uint color);
        /// <summary>Kürsüdeki tahtada yazan; open: tahta açıldı mı.</summary>
        protected abstract string Desk(int who, bool open, out uint color);
        protected abstract bool Good(int who);
        protected abstract int Gain(int who);
        protected abstract string Verdict();
        /// <summary>Kürsünün üstündeki etiket ("%5 içinde"); yoksa null.</summary>
        protected virtual string Badge(int who) => null;
        protected virtual void Exhibit(float x, float y, float w, float rot) => Watch.Full(D, x, y, w, rot);
        /// <summary>Kürsülerin altındaki şerit (fiyat cetveli ya da aşamalar).</summary>
        protected abstract void Strip();

        protected MiniStudio(ShowGuest[] guests, int seed) : base(seed)
        {
            Limit = 1e9f;
            Used = true;
            _people[0] = new MiniPerson(CustomerStyle.PlayerLook, false, 1, Persona.Esnaf);
            Names[0] = "SEN";
            for (int i = 0; i < 2; i++)
            {
                var g = guests[i];
                _people[i + 1] = new MiniPerson(g.Look, g.Female, g.Tier, g.Persona);
                Names[i + 1] = g.Name;
            }
        }

        protected void Bring(WatchModel model, int index, int[] points, bool animate)
        {
            Watch = new MiniWatch(model);
            Index = index;
            Closing = false;
            Rev = 99f;
            Final = 0;
            _in = animate ? 0f : 1f;
            for (int i = 0; i < 3; i++) _points[i] = points[i];
            if (animate) Play(MiniSfx.Whoosh, 1f, 0.6f);
        }

        protected void Close()
        {
            Closing = true;
            Rev = 0f;
            _beat = 0;
            Active = false;
            Say(Pick("Tahtalar açılıyor!", "Herkes hazır mı? Açılıyor!", "Bakalım kim bildi!"));
        }

        public void Say(string text)
        {
            var lines = new List<string>();
            string line = "";
            foreach (string word in text.Split(' '))
            {
                if (line.Length > 0 && line.Length + word.Length + 1 > 19)
                {
                    lines.Add(line);
                    line = "";
                }
                line = line.Length == 0 ? word : line + " " + word;
            }
            lines.Add(line);
            _say = lines.ToArray();
            _sayT = 0f;
        }

        public void Finale(int place)
        {
            Final = place;
            _confetti = place == 1 ? 5f : 0.8f;
            Active = false;
            Play(MiniSfx.Fanfare, 1f, 0.7f);
            Say(place == 1 ? "Ve kazanan... SEN! Tebrikler!" : "Bugünlük bu kadar, alkışlar!");
        }

        // ------------------------------------------------------------------

        private float _stage, _s = 1f;
        /// <summary>Alt şeridin ortası.</summary>
        protected float Lane;

        protected override void Layout()
        {
            Lane = Height / 2f - 74f;
            _stage = Height / 2f - 176f;     // kürsülerin tabanı
            _s = Clamp((_stage + Height / 2f - Top) / 830f, 0.7f, 1.12f);
        }

        protected override void Tick(float dt)
        {
            _in = MathF.Min(1f, _in + dt * 1.5f);
            _sayT += dt;
            for (int i = 0; i < 4; i++)
            {
                _blink[i] -= dt;
                if (_blink[i] < -0.13f) _blink[i] = Rand(2f, 6f);
            }
            if (Closing && Rev < RevealTime)
            {
                Rev += dt;
                Beat(1, 0.5f, () => Play(MiniSfx.Pop, 1f, 0.7f));
                Beat(2, 0.95f, () => Play(MiniSfx.Pop, 1.15f, 0.7f));
                if (Rev > 1.3f && Rev < 2.5f && (int)(Rev * 16f) != (int)((Rev - dt) * 16f)) Play(MiniSfx.Tick, 0.8f + Rev * 0.3f, 0.5f);
                Beat(3, 2.55f, () =>
                {
                    Play(MiniSfx.Ding, 1f, 1f);
                    Shake = 8f;
                });
                Beat(4, 2.95f, () =>
                {
                    for (int i = 0; i < 3; i++)
                    {
                        _points[i] += Gain(i);
                        if (Good(i)) Burst(SeatX(i), _stage - 330f * _s, 22, 420f, 11f, 0xF4C04C, 0xFFF3C0, 0xFFFFFF);
                    }
                    if (Good(0))
                    {
                        Play(MiniSfx.Star, 1.1f);
                        _confetti = 0.7f;
                    }
                    Say(Verdict());
                });
                if (Rev >= RevealTime) Revealed?.Invoke();
            }
            if (_confetti > 0f)
            {
                _confetti -= dt;
                for (int i = 0; i < 2; i++)
                {
                    var q = Part(Rand(-520f, 520f), -Height / 2f - 10f, Rand(-60f, 60f), Rand(200f, 380f), C(Pick(0xF5CD4E, 0xF0506E, 0x4E8AC8, 0x3FA563, 0xFFFFFF)), Rand(8f, 15f), Rand(2f, 3f), 110f);
                    q.Square = true;
                    q.Grow = 0.8f;
                }
            }
        }

        protected void Beat(int n, float at, Action act)
        {
            if (_beat != n - 1 || Rev < at) return;
            _beat = n;
            act();
        }

        // ------------------------------------------------------------------
        //  Çizim

        private static float SeatX(int who) => who == 0 ? 0f : who == 1 ? -340f : 340f;

        protected override void Draw()
        {
            float h = Height, top = -h / 2f;
            D.Rect(-512f, top, 1024f, h, C(0x15315C), C(0x2A6FA0));
            // Işın gibi açılan duvar
            for (int i = 0; i < 16; i += 2)
            {
                float a0 = i * Tau / 16f + Clock * 0.03f, a1 = a0 + Tau / 16f, r = 1500f, cy = top + Top + 230f * _s;
                D.Poly(C(0xFFFFFF, 0.045f), 0f, cy, MathF.Cos(a0) * r, cy + MathF.Sin(a0) * r, MathF.Cos(a1) * r, cy + MathF.Sin(a1) * r);
            }
            CupArt.Truss(D, top, -380f, -130f, 130f, 380f);
            CupArt.Beam(D, -380f, top + 60f, -150f, _stage, 150f, 0.08f);
            CupArt.Beam(D, 380f, top + 60f, 150f, _stage, 150f, 0.08f);

            Marquee(top + Top + 4f);
            Screen(top + Top + 112f * _s);
            Floor();
            Host(top);
            Pedestal(top);
            for (int i = 1; i <= 2; i++) Seat(i);
            Seat(0);
            D.Rect(-512f, Lane - 84f, 1024f, Height, C(0x0F1C3A));
            D.Rect(-512f, Lane - 84f, 1024f, 5f, C(0xC9A23B));
            if (Final == 0) Strip();
            Bubble(top);
        }

        private void Marquee(float y)
        {
            float w = 640f, h = 92f;
            D.Box(-w / 2f + 4f, y - h / 2f + 8f, w, h, 26f, C(0x000000, 0.3f));
            D.Box(-w / 2f, y - h / 2f, w, h, 26f, C(0xE8872E));
            D.Box(-w / 2f + 12f, y - h / 2f + 12f, w - 24f, h - 24f, 18f, C(0xB5271F));
            int n = 30;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n * 2f * (w + h - 40f), bx, by;
                float W = w - 20f, H = h - 14f;
                float per = 2f * (W + H), q = i * per / n;
                if (q < W) { bx = -W / 2f + q; by = -H / 2f; }
                else if (q < W + H) { bx = W / 2f; by = -H / 2f + q - W; }
                else if (q < 2f * W + H) { bx = W / 2f - (q - W - H); by = H / 2f; }
                else { bx = -W / 2f; by = H / 2f - (q - 2f * W - H); }
                bool on = (i + (int)(Clock * 5f)) % 3 != 0;
                if (on) D.Glow(bx, y + by, 3f, 15f, C(0xFFF0B0, 0.7f));
                D.Disc(bx, y + by, 5.5f, C(on ? 0xFFF6CE : 0xC98A3A));
            }
            D.Text(Title, 0f, y - 1f, 54, C(0xFFF1C4), 0, true, w - 80f);
        }

        /// <summary>Arkadaki dev ekran: önce soru işaretleri, sonra doğru cevap.</summary>
        private void Screen(float y)
        {
            float w = 470f, h = 130f * _s, x = 210f;
            D.Box(x - w / 2f - 10f, y - 10f, w + 20f, h + 20f, 18f, C(0xC9A23B));
            D.Box(x - w / 2f, y, w, h, 12f, C(0x101A33));
            for (int i = 0; i < 5; i++)
            {
                bool past = i < Index || i == Index && Closing && !Revealing;
                D.Disc(x - 80f + i * 40f, y + 22f * _s, 9f, C(past ? 0x7CE09D : i == Index ? 0xF4C04C : 0x3A4A78));
            }
            uint c = C(0xF4C04C);
            string text = Final > 0 ? Final == 1 ? "KAZANDIN!" : Final + ". OLDUN" : Board(out c);
            float k = Closing && Rev > 2.55f && Rev < 2.9f ? 1.14f : 1f;
            D.Save();
            D.Translate(x, y + h * 0.6f);
            D.Scale(k, k);
            D.Text(text, 0f, 0f, (int)(60f * _s), c, 0, true, w - 40f);
            D.Restore();
        }

        private void Floor()
        {
            float y = _stage - 90f;
            D.Rect(-512f, y, 1024f, Height, C(0x1B2E58), C(0x0F1C3A));
            D.Rect(-512f, y, 1024f, 7f, C(0x5AC8E8, 0.8f));
            for (int i = -5; i <= 5; i++) D.Zig(3f, C(0x5AC8E8, 0.16f), i * 70f, y, i * 190f, y + 260f);
        }

        private void Host(float top)
        {
            float w = 330f * _s, y = top + Top + 528f * _s, bob = _sayT < 1.4f ? MathF.Sin(Clock * 14f) * 3f : MathF.Sin(Clock * 1.5f) * 2f;
            _host.Bust(D, -318f, y + bob, w, Final == 1 || _sayT < 1.2f ? "bigsmile" : "happy", _blink[3] < 0f);
            // Mikrofon
            float mx = -318f + w * 0.24f, my = y - w * 0.3f + bob;
            D.Save();
            D.Translate(mx, my);
            D.Rotate(-0.35f);
            D.Box(-8f, 0f, 16f, 78f, 6f, C(0x23252B));
            D.Disc(0f, -8f, 20f, C(0x3A3F4A));
            D.Disc(-5f, -13f, 7f, C(0x7A8290));
            D.Box(-17f, 14f, 34f, 20f, 5f, C(0xE8872E));
            D.Disc(0f, 56f, 23f, C((int)_host.Style.Skin));
            D.Restore();
            // Sunucunun masası
            D.Box(-500f, y - 24f, 372f, 62f, 14f, C(0xB5271F));
            D.Box(-500f, y - 30f, 372f, 14f, 7f, C(0xE8872E));
            D.Text(PriceShow.Channel, -314f, y + 10f, 26, C(0xFFF1C4), 0, false);
        }

        private void Pedestal(float top)
        {
            if (Watch == null) return;
            float x = 210f, y = top + Top + 515f * _s, k = _s, t = Ease(_in);
            D.Glow(x, y - 130f * k, 30f, 250f * k, C(0xFFF0BE, 0.45f));
            D.Poly(C(0x000000, 0.2f), x - 170f * k, y + 46f * k, x + 170f * k, y + 46f * k, x + 130f * k, y + 64f * k, x - 130f * k, y + 64f * k);
            D.Box(x - 150f * k, y + 12f * k, 300f * k, 40f * k, 18f, C(0xB9862A));
            D.Box(x - 150f * k, y, 300f * k, 34f * k, 17f, C(0xF4C04C));
            D.Box(x - 134f * k, y + 5f * k, 268f * k, 12f * k, 6f, C(0xFFE9A8));
            D.Save();
            D.Alpha = t;
            float dx = (1f - t) * 260f, wob = MathF.Sin(Clock * 0.9f) * 0.05f;
            D.Poly(C(0x15223F), x + dx - 46f * k, y + 6f, x + dx + 46f * k, y + 6f, x + dx + 26f * k, y - 60f * k, x + dx - 26f * k, y - 60f * k);
            Exhibit(x + dx, y - 128f * k, 164f * k, wob);
            for (int i = 0; i < 3; i++)
            {
                float q = (Clock * 0.5f + i * 0.33f) % 1f;
                D.Star(x + dx + MathF.Cos(i * 2.3f + 0.6f) * 110f * k, y - 130f * k + MathF.Sin(i * 1.9f) * 100f * k, 13f * MathF.Sin(q * MathF.PI), C(0xFFF6D8));
            }
            D.Restore();
        }

        /// <summary>Yarışmacı kürsüsü: yüz, isim, puan ve tahta.</summary>
        private void Seat(int who)
        {
            float k = MathF.Min(1f, _s + 0.08f), x = SeatX(who), w = 300f, ph = 178f * k, y = _stage - ph;
            bool me = who == 0, good = Shown && Good(who), first = Final > 0 && who == Leader();
            if (Final > 0) good = false;
            if (good || first) D.Glow(x, y - 90f * k, 30f, 240f * k, C(0xFFE08A, 0.5f + 0.12f * MathF.Sin(Clock * 6f)));
            string mood = first || good ? "bigsmile" : Shown && Final == 0 ? "annoyed" : "happy";
            float hop = good || first ? MathF.Abs(MathF.Sin(Clock * 7f + who)) * 14f : 0f;
            _people[who].Bust(D, x, y + 8f - hop, 236f * k, mood, _blink[who] < 0f);
            int body = me ? 0xE8872E : who == 1 ? 0x3E86C4 : 0x8A4CB0;
            D.Box(x - w / 2f + 4f, y + 6f, w, ph, 20f, C(0x000000, 0.3f));
            D.Box(x - w / 2f, y, w, ph, 20f, C(Dim(body, 0.72f)));
            D.Box(x - w / 2f, y, w, ph - 12f, 20f, C(body));
            D.Box(x - w / 2f - 8f, y - 10f, w + 16f, 26f, 13f, C(good || first ? 0xF4C04C : 0xF2EFE8));
            // Puan ve isim
            D.Text(Names[who], x - w / 2f + 20f, y + 40f * k, 29, C(0xFFFFFF), -1, true, 180f);
            float pop = good && Rev < 3.3f ? 1.3f : 1f;
            D.Disc(x + w / 2f - 40f, y + 42f * k, 27f * pop, C(0x101A33));
            D.Text(_points[who].ToString(), x + w / 2f - 40f, y + 41f * k, (int)((_points[who] > 9 ? 29f : 34f) * pop), C(0xF4C04C), 0, false);
            // Tahta
            float sy = y + 74f * k, sh = 78f * k;
            D.Box(x - w / 2f + 16f, sy, w - 32f, sh, 12f, C(0x101A33));
            uint c = C(0xFFFFFF);
            string text = Final > 0 ? _points[who] + " puan" : Desk(who, me || Closing && Rev > (who == 1 ? 0.5f : 0.95f), out c);
            D.Text(text, x, sy + sh / 2f, (int)(42f * k), c, 0, false, w - 56f);
            string badge = Shown && Final == 0 ? Badge(who) : null;
            if (badge != null)
            {
                float bw = badge.Length * 15f + 34f;
                D.Save();
                D.Translate(x + w / 2f - 66f, y - 26f * k);
                D.Rotate(0.1f);
                D.Box(-bw / 2f, -22f, bw, 44f, 14f, C(0x2F8F57));
                D.Text(badge, 0f, 0f, 25, C(0xFFFFFF), 0, false);
                D.Restore();
            }
        }

        private int Leader() => Final == 1 ? 0 : _points[1] >= _points[2] ? 1 : 2;

        private static int Dim(int c, float k) =>
            ((int)(((c >> 16) & 255) * k) << 16) | ((int)(((c >> 8) & 255) * k) << 8) | (int)((c & 255) * k);

        private void Bubble(float top)
        {
            if (_say.Length == 0 || _sayT > 4f) return;
            float t = Ease(_sayT * 5f), a = Clamp01((4f - _sayT) * 4f), w = 0f, lh = 37f;
            foreach (string l in _say) w = MathF.Max(w, l.Length * 17.5f);
            w = MathF.Min(420f, w + 52f);
            float h = _say.Length * lh + 30f, x = MathF.Max(-500f + w / 2f, -318f), y = top + Top + 176f * _s;
            D.Save();
            D.Translate(x, y);
            D.Scale(t, t);
            D.Alpha *= a;
            D.Poly(C(0xFFFBEF), -20f, -8f, 30f, -8f, -2f, 32f);
            D.Box(-w / 2f, -h, w, h, 26f, C(0xFFFBEF));
            for (int i = 0; i < _say.Length; i++) D.Text(_say[i], 0f, -h + 15f + lh * (i + 0.5f), 31, C(0x3A2410), 0, false, w - 30f);
            D.Restore();
        }
    }
}
