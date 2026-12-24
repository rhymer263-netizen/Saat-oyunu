using System;

namespace SaatOyunu.Core
{
    /// <summary>
    /// "Gece kapı çalıyor" sahnesi: karanlık dükkânın içinden cam kapıya bakarız. Dışarıda sokak lambası, camda yalnızca
    /// karaltısı görünen biri ve elindeki saat. Kapı açılınca yüzü aydınlanır; hırsızsa içeri dalar.
    /// </summary>
    public sealed class MiniKnock : MiniVenue
    {
        private const float DoorHalf = 300f;
        private const int Night = 0x0B1024, Ink = 0x0D1226, Wood = 0x3B261B, WoodLight = 0x54382A, Brass = 0xC9A23B;

        private readonly KnockState _k;
        private readonly MiniPerson _who, _mate = new MiniPerson(4123, false, 1);
        private readonly MiniWatch _watch;
        private readonly Weather _weather;
        private readonly bool _alarm;
        private readonly int[] _panes = new int[26];

        private KnockStage _stage;
        private int _asked;
        private string _line;
        private float _knockT = -0.9f, _open, _near, _endT, _swing;
        private int _thumps;
        private float _top, _sill, _base, _w, _street;

        /// <summary>Hangi gecenin sahnesi (ekran yeniden kurulunca aynı sahne sürer).</summary>
        public int Day => _k.day;
        public bool Ended => _stage == KnockStage.Done;
        /// <summary>Bitiş animasyonunun süresi; düğme bundan önce de basılabilir.</summary>
        public float EndTime => _endT;

        public MiniKnock(KnockState k, Weather weather, bool alarm, int seed) : base(null, 30, seed)
        {
            _k = k;
            _weather = weather;
            _alarm = alarm;
            _who = new MiniPerson(k.look, k.female, k.Kind == KnockKind.Treasure ? 3 : k.Kind == KnockKind.Fake ? 2 : 0, ShopGame.KnockPersona(k.Kind));
            _watch = new MiniWatch(k.watch != null ? k.watch.Model : null);
            for (int i = 0; i < _panes.Length; i++) _panes[i] = Rng.Next(0, 9);
            _stage = k.Stage;
            _asked = k.asked;
            _open = _stage == KnockStage.Waiting ? 0f : 1f;
            Speak(k.line);
            SayT = _stage == KnockStage.Waiting ? -1.4f : 0f; // önce tık tık, sonra ses
        }

        private void Speak(string line)
        {
            _line = line;
            Say(line, Face);
        }

        private string Face
        {
            get
            {
                switch (_k.Kind)
                {
                    case KnockKind.Bargain: return _k.End == KnockEnd.Bought ? "happy" : "neutral";
                    case KnockKind.Stolen: return "annoyed";
                    case KnockKind.Fake: return "bigsmile";
                    default: return "happy";
                }
            }
        }

        /// <summary>Kaydın son hâli: kapı açıldı mı, ne dedi, iş bitti mi.</summary>
        public void Update()
        {
            if (_k.line != _line) Speak(_k.line);
            if (_k.asked != _asked)
            {
                _asked = _k.asked;
                Play(MiniSfx.Pop, 0.9f, 0.5f);
            }
            if (_k.Stage == _stage) return;
            bool wasShut = _stage == KnockStage.Waiting;
            _stage = _k.Stage;
            if (_stage == KnockStage.Done) _endT = 0f;
            if (_k.End == KnockEnd.Ignored) return;
            if (wasShut)
            {
                Play(MiniSfx.Ding, 0.9f, 0.6f);
                Play(MiniSfx.Whoosh, 0.7f, 0.5f);
            }
            if (_k.End == KnockEnd.Robbed || _k.End == KnockEnd.Saved)
            {
                Play(MiniSfx.Thud, 0.8f, 0.9f);
                Shake = 26f;
                if (_k.End == KnockEnd.Saved) Play(MiniSfx.Buzz, 1.3f, 0.9f);
            }
            else if (_k.End == KnockEnd.Bought || _k.End == KnockEnd.Friendly && _k.Kind == KnockKind.Finder) Play(MiniSfx.Star, 1f, 0.6f);
        }

        private bool Thief => _k.End == KnockEnd.Robbed || _k.End == KnockEnd.Saved;
        private bool Kept => _k.End == KnockEnd.Bought || _k.Kind == KnockKind.Finder && _k.End == KnockEnd.Friendly;

        protected override void Layout()
        {
            _top = -Height / 2f + Top - 26f;
            _sill = Height / 2f - 84f;
            _base = _sill + 6f; // eşiğin hemen dışında durur, belden aşağısını kapının tahtası örter
            _w = Clamp((_base - 236f + Height / 2f - Top) / 0.957f, 330f, 560f);
            _street = _sill - 118f - 0.36f * _w;
        }

        protected override void Tick(float dt)
        {
            base.Tick(dt);
            bool open = _stage == KnockStage.Offer || _stage == KnockStage.Done && _k.End != KnockEnd.Ignored && !(_endT > 2.2f && !Thief);
            _open = Approach(_open, open ? 1f : 0f, dt * (Thief ? 5f : 2.2f));
            _near = Approach(_near, _asked == 2 && _stage == KnockStage.Waiting ? 1f : 0f, dt * 2.6f);
            _swing += dt;
            if (_stage == KnockStage.Done)
            {
                _endT += dt;
                if (_k.End == KnockEnd.Saved && _endT < 3.4f) Shake = MathF.Max(Shake, 3f);
                return;
            }
            if (_stage != KnockStage.Waiting) return;
            // Tak tak tak: ilk gelişte, sonra sabırsızlandıkça
            _knockT += dt;
            int due = _knockT < 0f ? 0 : _knockT < 0.26f ? 1 : _knockT < 0.52f ? 2 : 3;
            if (due > _thumps)
            {
                _thumps = due;
                Play(MiniSfx.Thud, 1.25f, SayT < 0f ? 0.9f : 0.45f);
                Shake = MathF.Max(Shake, SayT < 0f ? 9f : 3f);
            }
            if (_knockT > 8f)
            {
                _knockT = 0f;
                _thumps = 0;
            }
        }

        // ------------------------------------------------------------------

        protected override void Draw()
        {
            Outside();
            if (Thief) Burglar(false);
            else Person();
            Leaf();
            Room();
            if (Thief) Burglar(true);
            if (Kept && _endT > 0.5f) Prize();
            if (_stage == KnockStage.Waiting) Fist();
            if (!(_stage == KnockStage.Done && _endT > 5f && !Kept) && SayT >= 0f && _k.End != KnockEnd.Ignored)
            {
                float head = Thief ? _sill + 70f - 1.33f * _w
                    : _base - ((_k.Signs & KnockSign.Hat) != 0 ? 1.09f : (_k.Signs & KnockSign.Hood) != 0 ? 1.05f : 0.99f) * _w;
                Bubble(20f, head - 38f, 0f, 30, 660f);
            }
            if (_k.End == KnockEnd.Saved)
            {
                float a = MathF.Max(0f, MathF.Sin(_endT * 9f)) * Clamp01(3.6f - _endT);
                D.Rect(-512f, -Height / 2f, 1024f, Height, C(0xE0281E, 0.26f * a));
            }
        }

        /// <summary>Kapının ardındaki sokak: ay, karşı apartmanlar, sokak lambası, yağmur ya da kar.</summary>
        private void Outside()
        {
            float top = -Height / 2f;
            D.Rect(-DoorHalf - 20f, top, DoorHalf * 2f + 40f, Height, C(0x18224A), C(0x2B3566));
            float my = _top + 122f;
            D.Glow(-170f, my, 30f, 170f, C(0xCFE0FF, 0.38f));
            D.Disc(-170f, my, 38f, C(0xF3F1DC));
            D.Disc(-181f, my - 10f, 9f, C(0xDEDBC0));
            D.Disc(-160f, my + 8f, 12f, C(0xE2DFC6));
            D.Disc(-176f, my + 17f, 6f, C(0xDEDBC0));
            D.Disc(-156f, my - 17f, 5f, C(0xE2DFC6));
            // Apartmanlar
            float[] bx = { -330f, -190f, -40f, 110f, 236f };
            float[] bh = { 0.62f, 0.44f, 0.56f, 0.40f, 0.66f };
            int pane = 0;
            for (int i = 0; i < bx.Length; i++)
            {
                float h = (_street - _top) * bh[i], w = 148f, y = _street - h;
                D.Rect(bx[i], y, w, h + 4f, C(i % 2 == 0 ? 0x141B3A : 0x192145));
                D.Rect(bx[i], y, w, 8f, C(0x232C58));
                for (int r = 0; r < 3; r++)
                for (int c = 0; c < 2; c++)
                {
                    float wy = y + 28f + r * 62f;
                    if (wy > _street - 40f) continue;
                    bool lit = _panes[pane++ % _panes.Length] == 0;
                    D.Box(bx[i] + 24f + c * 58f, wy, 34f, 40f, 3f, lit ? C(0xF6CB72) : C(0x0E1430));
                    if (lit) D.Glow(bx[i] + 41f + c * 58f, wy + 20f, 10f, 46f, C(0xF6CB72, 0.25f));
                }
            }
            // Kaldırım ve yol
            D.Rect(-DoorHalf - 20f, _street, DoorHalf * 2f + 40f, _sill - _street + 20f, C(0x232A4E), C(0x3A4270));
            D.Rect(-DoorHalf - 20f, _street, DoorHalf * 2f + 40f, 7f, C(0x4A5488));
            // Sokak lambası
            const float lx = 232f;
            float ly = MathF.Max(_top + 90f, _street - 300f);
            D.Poly(C(0xFFE3A0, 0.13f), lx - 16f, ly + 20f, lx + 16f, ly + 20f, lx + 150f, _sill, lx - 170f, _sill);
            D.Rect(lx - 5f, ly, 10f, _street - ly + 14f, C(0x0A0E20));
            D.Box(lx - 14f, _street + 2f, 28f, 16f, 4f, C(0x0A0E20));
            D.Poly(C(0x0A0E20), lx - 13f, ly - 26f, lx + 13f, ly - 26f, lx + 26f, ly + 10f, lx - 26f, ly + 10f);
            float flick = MathF.Sin(Clock * 23f) > 0.97f ? 0.5f : 1f;
            D.Box(lx - 17f, ly - 14f, 34f, 26f, 6f, C(0xFFE9B0, flick));
            D.Glow(lx, ly + 2f, 12f, 130f, C(0xFFDD90, 0.55f * flick));
            var signs = _k.Signs;
            if ((signs & KnockSign.Taxi) != 0) Taxi(-196f, _street + 22f);
            if ((signs & KnockSign.Motorbike) != 0) Motorbike(-206f, _street + 24f);
            if ((signs & KnockSign.Second) != 0)
            {
                // Köşede bekleyen ikinci kişi ve kaldırıma düşen gölgesi
                float bob = MathF.Sin(Clock * 0.9f) * 5f;
                float mx = 184f + bob, my2 = _street - 20f;
                D.Poly(C(0x05070F, 0.4f), 126f, _street + 100f, 240f, _street + 100f, 110f, _street + 190f, -40f, _street + 190f);
                D.Poly(C(0x05070F), mx - 74f, my2 - 2f, mx + 74f, my2 - 2f, mx + 64f, my2 + 60f, mx - 64f, my2 + 60f);
                foreach (float leg in new[] { -1f, 1f })
                    D.Poly(C(0x05070F), mx + leg * 2f, my2 + 56f, mx + leg * 64f, my2 + 56f, mx + leg * 54f, my2 + 124f, mx + leg * 10f, my2 + 124f);
                _mate.Shade(D, mx, my2, 178f, C(0x05070F));
            }
            Fall();
        }

        private void Fall()
        {
            bool rain = _weather == Weather.Yagmurlu, snow = _weather == Weather.Karli;
            if (!rain && !snow) return;
            float h = _sill - _top;
            for (int i = 0; i < 40; i++)
            {
                float sx = (i * 97 % 600) - 300f, sp = 0.6f + i * 37 % 10 / 14f;
                if (rain)
                {
                    float y = _top + (Clock * 900f * sp + i * 173f) % h;
                    D.Zig(2.5f, C(0xAFC4FF, 0.4f), sx, y, sx - 6f, y + 30f);
                }
                else
                {
                    float y = _top + (Clock * 80f * sp + i * 173f) % h;
                    D.Disc(sx + MathF.Sin(Clock * sp + i) * 14f, y, 2.5f + i % 3, C(White, 0.75f));
                }
            }
        }

        private void Taxi(float x, float y)
        {
            D.Box(x - 96f, y - 62f, 192f, 56f, 16f, C(0x3A3216));
            D.Poly(C(0x2C2611), x - 66f, y - 58f, x - 44f, y - 104f, x + 44f, y - 104f, x + 66f, y - 58f);
            D.Poly(C(0x56628F), x - 52f, y - 62f, x - 36f, y - 96f, x + 36f, y - 96f, x + 52f, y - 62f);
            D.Box(x - 26f, y - 122f, 52f, 18f, 5f, C(0xFFD34A));
            D.Text("TAKSİ", x, y - 113f, 13, C(0x3A2508), 0, false, 48f);
            foreach (float s in new[] { -66f, 66f })
            {
                D.Box(x + s - 15f, y - 14f, 30f, 20f, 6f, C(0x07090F));
                D.Glow(x + s, y - 36f, 12f, 84f, C(0xFFF3C4, 0.6f));
                D.Disc(x + s, y - 36f, 13f, C(0xFFFBE4));
            }
        }

        private void Motorbike(float x, float y)
        {
            float v = MathF.Sin(Clock * 40f) * 1.2f;
            D.Ring(x - 56f, y - 26f, 27f, 27f, 10f, C(0x05070F));
            D.Ring(x + 56f, y - 26f, 27f, 27f, 10f, C(0x05070F));
            D.Poly(C(0x05070F), x - 58f, y - 30f + v, x - 30f, y - 66f + v, x + 26f, y - 66f + v, x + 44f, y - 34f + v, x + 10f, y - 22f + v, x - 24f, y - 22f + v);
            D.Box(x - 48f, y - 78f + v, 64f, 16f, 8f, C(0x10152B));
            D.Zig(8f, C(0x05070F), x + 56f, y - 26f + v, x + 36f, y - 92f + v, x + 14f, y - 98f + v);
            D.Glow(x + 48f, y - 76f + v, 10f, 90f, C(0xFFF3C4, 0.65f));
            D.Disc(x + 48f, y - 76f + v, 11f, C(0xFFFBE4));
            for (int i = 0; i < 3; i++)
            {
                float t = (Clock * 0.8f + i / 3f) % 1f;
                D.Disc(x - 84f - t * 34f, y - 26f - t * 26f, 7f + t * 14f, C(0xB9C2E0, 0.3f * (1f - t)));
            }
        }

        // ------------------------------------------------------------------
        //  Kapıdaki

        private void Person()
        {
            // Gidişi: sağa döner, karanlıkta kaybolur
            float gone = _stage == KnockStage.Done ? Smooth((_endT - (_k.End == KnockEnd.Ignored ? 0.7f : 1.5f)) / 1.3f) : 0f;
            if (gone >= 1f) return;
            float lit = Smooth(_open * 1.4f - 0.3f);
            float x = gone * 520f, y = _base + MathF.Sin(Clock * 1.5f) * 2.5f, w = _w;
            var signs = _k.Signs;
            D.Save();
            D.Alpha = 1f - gone;
            uint ink = C(Ink);
            int cloth = (int)_who.Style.Cloth;
            uint Lit(int color) => C(Mix(Ink, color, lit));
            // Sokak lambası arkadan vurur: karaltının çevresinde ince bir ışık
            if (lit < 1f) D.Glow(x + 30f, y - 0.55f * w, 0.18f * w, 0.75f * w, C(0xFFE0A0, 0.22f * (1f - lit)));
            if ((signs & KnockSign.Hood) != 0)
            {
                // Kapüşon: sivrice tepesi ve omza inen kenarları; içi zifiri
                uint hood = C(Mix(0x1C2546, Mul(cloth, 0.8f), lit));
                D.Poly(hood, x - 0.05f * w, y - 1.035f * w, x + 0.06f * w, y - 1.03f * w, x + 0.24f * w, y - 0.90f * w, x + 0.30f * w, y - 0.66f * w,
                    x + 0.25f * w, y - 0.42f * w, x - 0.25f * w, y - 0.42f * w, x - 0.30f * w, y - 0.66f * w, x - 0.24f * w, y - 0.90f * w);
                D.Poly(hood, x - 0.25f * w, y - 0.43f * w, x + 0.25f * w, y - 0.43f * w, x + 0.34f * w, y - 0.29f * w, x - 0.34f * w, y - 0.29f * w);
                D.Zig(0.012f * w, C(Mix(0x2A3560, cloth, lit)), x - 0.02f * w, y - 1.02f * w, x - 0.19f * w, y - 0.90f * w, x - 0.25f * w, y - 0.66f * w, x - 0.21f * w, y - 0.46f * w);
                Oval(x, y - 0.665f * w, 0.235f * w, 0.285f * w, C(Mix(0x070A16, Mul(cloth, 0.4f), lit)));
            }
            _who.Shade(D, x, y, w, (signs & KnockSign.Hood) != 0 ? C(Mix(0x0A0E1E, Ink, lit)) : ink);
            if (lit > 0.01f)
            {
                D.Glow(x, y - 0.4f * w, 0.2f * w, 0.8f * w, C(0xFFD38A, 0.22f * lit));
                _who.Bust(D, x, y, w, SayT < 1.4f && Mood == "happy" ? "bigsmile" : Mood, Blink < 0f, lit);
            }
            if ((signs & KnockSign.Hat) != 0)
            {
                Oval(x, y - 0.855f * w, 0.33f * w, 0.05f * w, Lit(0x4A3A30));
                D.Poly(Lit(0x5A483C), x - 0.21f * w, y - 0.86f * w, x - 0.18f * w, y - 1.03f * w, x - 0.05f * w, y - 1.075f * w, x, y - 1.05f * w,
                    x + 0.05f * w, y - 1.075f * w, x + 0.18f * w, y - 1.03f * w, x + 0.21f * w, y - 0.86f * w);
                D.Rect(x - 0.208f * w, y - 0.905f * w, 0.416f * w, 0.042f * w, Lit(0x2A201A));
            }
            int skin = (int)_who.Style.Skin;
            if ((signs & KnockSign.Suitcase) != 0)
            {
                float sx = x - 0.36f * w, sy = y - 0.20f * w;
                D.Arc(sx, sy - 0.27f * w, 0.06f * w, 0.026f * w, -MathF.PI, 0f, Lit(0x2A1A10));
                D.Box(sx - 0.17f * w, sy - 0.27f * w, 0.34f * w, 0.30f * w, 0.03f * w, Lit(0x8A5A34));
                foreach (float s in new[] { -0.1f, 0.1f }) D.Rect(sx + s * w - 0.015f * w, sy - 0.27f * w, 0.03f * w, 0.30f * w, Lit(0x5A3820));
                D.Disc(sx, sy - 0.315f * w, 0.045f * w, Lit(skin));
            }
            if ((signs & KnockSign.Wrist) != 0)
            {
                // Kolunu sıvamış: bileğinde sıra sıra saat
                float ax = x - 0.40f * w, ay = y - 0.52f * w;
                D.Poly(Lit(Mul(cloth, 0.92f)), ax - 0.085f * w, y + 6f, ax - 0.075f * w, ay + 0.25f * w, ax + 0.095f * w, ay + 0.25f * w, ax + 0.12f * w, y + 6f);
                D.Box(ax - 0.05f * w, ay, 0.12f * w, 0.28f * w, 0.05f * w, Lit(Mul(skin, 0.95f)));
                D.Disc(ax + 0.01f * w, ay, 0.075f * w, Lit(skin));
                for (int i = 0; i < 4; i++) D.Box(ax - 0.05f * w + i * 0.034f * w, ay - 0.13f * w + (i == 0 || i == 3 ? 0.02f * w : 0f), 0.03f * w, 0.10f * w, 0.014f * w, Lit(skin));
                for (int i = 0; i < 4; i++)
                {
                    float wy = ay + 0.075f * w + i * 0.052f * w;
                    D.Rect(ax - 0.053f * w, wy - 0.012f * w, 0.126f * w, 0.024f * w, C(i % 2 == 0 ? 0xC9A23B : 0x9AA3B4));
                    D.Disc(ax + 0.01f * w, wy, 0.03f * w, C(i % 2 == 0 ? 0xF1CC62 : 0xD5DCE8));
                    D.Disc(ax + 0.01f * w, wy, 0.02f * w, C(i % 2 == 0 ? 0x20345C : 0xF4F1E4));
                }
            }
            if ((signs & KnockSign.Cane) != 0)
            {
                float cx = x + 0.44f * w, cy = y - 0.42f * w;
                D.Rect(cx - 0.014f * w, cy, 0.028f * w, 0.42f * w, Lit(0x8A5A34));
                D.Arc(cx - 0.05f * w, cy, 0.05f * w, 0.028f * w, -MathF.PI, 0f, Lit(0x8A5A34), true);
                D.Disc(cx - 0.05f * w, cy - 0.045f * w, 0.048f * w, Lit(skin));
            }
            if (!(Kept && _stage == KnockStage.Done && _endT > 0.5f)) Held(x, y, w, Lit(skin));
            D.Restore();
        }

        private void Oval(float x, float y, float rx, float ry, uint c)
        {
            D.Save();
            D.Translate(x, y);
            D.Scale(rx / 100f, ry / 100f);
            D.Disc(0f, 0f, 100f, c);
            D.Restore();
        }

        /// <summary>Elindeki saat: cama tutunca yaklaşır.</summary>
        private void Held(float x, float y, float w, uint skin)
        {
            float n = Smooth(_near), ww = Lerp(0.20f, 0.44f, n) * w;
            float hx = x + Lerp(0.20f, 0.17f, n) * w, hy = y - Lerp(0.345f, 0.40f, n) * w + MathF.Sin(Clock * 1.9f) * 3f;
            D.Glow(hx, hy, ww * 0.3f, ww * Lerp(1.3f, 0.95f, n), C(0xFFE6A8, 0.3f));
            D.Disc(hx + ww * 0.05f, hy + ww * 0.62f, ww * 0.36f, skin);
            _watch.Full(D, hx, hy, ww, 0.10f);
            for (int i = 0; i < 3; i++) D.Box(hx - ww * 0.30f + i * ww * 0.19f, hy + ww * 0.62f, ww * 0.17f, ww * 0.36f, ww * 0.08f, skin);
            if (_near > 0.95f) Gleam(hx, hy, Round, ww * 0.36f, (Clock * 0.35f) % 1.6f, 0.5f);
        }

        /// <summary>Kapıyı çalan yumruk ve "TAK" yazıları.</summary>
        private void Fist()
        {
            if (_knockT < 0f || _knockT > 1.5f) return;
            float x = -0.36f * _w, y = _base - 0.62f * _w;
            float beat = _knockT < 0.78f ? _knockT % 0.26f / 0.26f : 1f;
            float push = _knockT < 0.78f ? (1f - beat) * 12f : 0f, fade = Clamp01((1.5f - _knockT) * 2f);
            D.Save();
            D.Alpha = fade;
            D.Box(x - 34f, y + 14f, 58f, 130f, 26f, C(Ink));
            D.Box(x - 44f + push * 0.4f, y - 34f - push * 0.3f, 80f, 66f, 26f, C(Ink));
            if (_knockT < 0.9f)
                for (int i = 0; i < 2; i++) D.Arc(x - 4f, y, 62f + i * 26f + beat * 20f, 6f, 3.4f, 5.2f, C(0xFFF3C4, 0.75f * (1f - beat)), true);
            for (int i = 0; i < Math.Min(3, _thumps); i++)
            {
                float t = _knockT - i * 0.26f, s = 0.6f + 0.4f * Ease(t * 7f);
                D.Save();
                D.Translate(x - 6f + (i - 1) * 88f, y - 116f - (i == 1 ? 30f : 0f));
                D.Rotate((i - 1) * 0.12f);
                D.Scale(s, s);
                D.Text("TAK", 0f, 0f, 46, C(0xFFE9A8));
                D.Restore();
            }
            D.Restore();
        }

        // ------------------------------------------------------------------
        //  Kapı ve dükkânın içi

        /// <summary>Camlı kapı kanadı: sol menteşesinden içeri açılır.</summary>
        private void Leaf()
        {
            float k = Lerp(1f, 0.14f, Smooth(_open));
            float h = _sill - _top, skew = (1f - k) * 34f;
            D.Save();
            D.Translate(-DoorHalf, 0f);
            D.Scale(k, 1f);
            // Cam
            D.Rect(50f, _top + 50f, 500f, h - 146f, C(0xA8C4FF, 0.07f), C(0x6A82C8, 0.13f));
            D.Poly(C(White, 0.055f), 90f, _top + 50f, 210f, _top + 50f, 60f, _sill - 96f, 50f, _sill - 96f, 50f, _top + 190f);
            D.Poly(C(White, 0.035f), 270f, _top + 50f, 330f, _top + 50f, 150f, _sill - 96f, 90f, _sill - 96f);
            // Çerçeve
            D.Rect(0f, _top - skew, 54f, h + skew, C(WoodLight), C(Wood));
            D.Rect(546f, _top - skew, 54f, h + skew, C(WoodLight), C(Wood));
            D.Rect(0f, _top - skew, 600f, 54f + skew, C(WoodLight));
            D.Rect(0f, _sill - 100f, 600f, 100f, C(WoodLight), C(Wood));
            D.BoxLine(50f, _top + 50f, 500f, h - 148f, 6f, 5f, C(0x1E120C, 0.8f));
            D.Box(60f, _sill - 80f, 480f, 60f, 8f, C(0x2E1D14));
            D.Box(67f, _sill - 73f, 466f, 46f, 6f, C(0x4A3023));
            // Kol
            D.Box(556f, _sill - 330f, 34f, 116f, 12f, C(Mul(Brass, 0.7f)));
            D.Box(520f, _sill - 292f, 62f, 20f, 10f, C(Brass));
            D.Box(520f, _sill - 292f, 62f, 8f, 4f, C(0xF1D27A));
            D.Restore();
        }

        /// <summary>Duvarlar kapının dışında kalan sokağı örter; içeride yalnızca bir gece lambası yanar.</summary>
        private void Room()
        {
            float top = -Height / 2f, bot = Height / 2f;
            uint wall = C(0x2A1C1F), wall2 = C(0x1E1418);
            D.Rect(-512f, top, 512f - DoorHalf - 26f, Height, wall, wall2);
            D.Rect(DoorHalf + 26f, top, 512f - DoorHalf - 26f, Height, wall, wall2);
            D.Rect(-512f, top, 1024f, _top - top - 18f, wall);
            for (int i = 0; i < 4; i++)
            {
                D.Rect(-492f + i * 46f, top, 3f, Height, C(White, 0.025f));
                D.Rect(356f + i * 46f, top, 3f, Height, C(White, 0.025f));
            }
            // Kasa
            D.Rect(-DoorHalf - 30f, _top - 34f, 34f, _sill - _top + 34f, C(0x5E4030));
            D.Rect(DoorHalf - 4f, _top - 34f, 34f, _sill - _top + 34f, C(0x4A3226));
            D.Rect(-DoorHalf - 44f, _top - 46f, DoorHalf * 2f + 88f, 30f, C(0x6E4C38));
            D.Rect(-DoorHalf - 44f, _top - 22f, DoorHalf * 2f + 88f, 6f, C(Black, 0.3f));
            // Zemin ve sokaktan düşen ışık
            D.Rect(-512f, _sill, 1024f, bot - _sill + 4f, C(0x35231B), C(0x1C120E));
            D.Rect(-512f, _sill, 1024f, 5f, C(0x5E4030));
            D.Poly(C(0x9FB4F0, 0.13f + 0.12f * _open), -DoorHalf + 40f, _sill + 6f, DoorHalf - 40f, _sill + 6f, DoorHalf + 60f, bot, -DoorHalf - 60f, bot);
            Bell();
            WallClock(-424f, Clamp(_sill - 420f, _top + 90f, 200f));
            AlarmBox(424f, Clamp(_sill - 430f, _top + 70f, 180f));
            // Gece lambası
            float warm = 0.30f + 0.02f * MathF.Sin(Clock * 3f);
            D.Glow(-470f, bot - 30f, 40f, 430f, C(0xFFB45A, warm));
            D.Glow(480f, bot - 10f, 20f, 300f, C(0xFFB45A, 0.16f));
        }

        private void Bell()
        {
            float a = _open > 0.02f && _swing > 0f ? MathF.Sin(Clock * 22f) * 0.35f * MathF.Exp(-1.6f * (_stage == KnockStage.Done ? _endT : SayT)) : 0f;
            D.Save();
            D.Translate(40f, _top - 22f);
            D.Zig(5f, C(Mul(Brass, 0.8f)), 0f, 0f, 0f, 22f);
            D.Translate(0f, 20f);
            D.Rotate(a);
            D.Poly(C(Brass), -9f, 0f, 9f, 0f, 20f, 34f, -20f, 34f);
            D.Box(-24f, 32f, 48f, 8f, 4f, C(0xF1D27A));
            D.Disc(0f, 44f, 6f, C(Mul(Brass, 0.7f)));
            D.Restore();
        }

        /// <summary>Duvardaki sarkaçlı saat: gece on ikiye on var.</summary>
        private void WallClock(float x, float y)
        {
            D.Box(x - 58f, y - 82f, 116f, 262f, 18f, C(0x17100E));
            D.Box(x - 52f, y - 78f, 104f, 250f, 16f, C(0x4E3223));
            D.Box(x - 38f, y + 48f, 76f, 108f, 8f, C(0x1C120D));
            float a = MathF.Sin(Clock * 3.1f) * 0.24f;
            float px = x + MathF.Sin(a) * 78f, py = y + 40f + MathF.Cos(a) * 78f;
            D.Zig(4f, C(Mul(Brass, 0.8f)), x, y + 46f, px, py);
            D.Disc(px, py, 14f, C(Brass));
            D.Disc(x, y - 18f, 48f, C(Brass));
            D.Disc(x, y - 18f, 42f, C(0xE9DFC2));
            for (int i = 0; i < 12; i++)
            {
                float t = i * Tau / 12f;
                D.Disc(x + MathF.Cos(t) * 34f, y - 18f + MathF.Sin(t) * 34f, i % 3 == 0 ? 3.4f : 2f, C(0x3A2410));
            }
            float m = 50f / 60f * Tau - MathF.PI / 2f, hr = (11f + 50f / 60f) / 12f * Tau - MathF.PI / 2f;
            D.Zig(5f, C(0x2A1A10), x, y - 18f, x + MathF.Cos(hr) * 20f, y - 18f + MathF.Sin(hr) * 20f);
            D.Zig(3.5f, C(0x2A1A10), x, y - 18f, x + MathF.Cos(m) * 30f, y - 18f + MathF.Sin(m) * 30f);
            D.Disc(x, y - 18f, 4f, C(0xC8372D));
        }

        /// <summary>Alarm kutusu: güvenlik varsa yeşil yanar, hırsızda kırmızı çalar.</summary>
        private void AlarmBox(float x, float y)
        {
            bool ring = _k.End == KnockEnd.Saved && _alarm;
            D.Box(x - 44f, y - 58f, 92f, 122f, 14f, C(Black, 0.35f));
            D.Box(x - 46f, y - 62f, 92f, 122f, 14f, C(_alarm ? 0xC9CED6 : 0x6A6E76));
            D.Box(x - 32f, y - 48f, 64f, 32f, 6f, C(0x10231A));
            if (_alarm) D.Text(ring ? "ALARM" : "AÇIK", x, y - 32f, 16, C(ring ? 0xFF6A5A : 0x6CE08A), 0, false, 58f);
            for (int i = 0; i < 6; i++) D.Box(x - 31f + i % 3 * 23f, y - 4f + i / 3 * 24f, 17f, 16f, 4f, C(0x4A4F58));
            var led = ring ? 0xFF3A2A : _alarm ? 0x46D67A : 0x3A3F47;
            D.Disc(x, y + 50f, 5f, C(led));
            if (_alarm) D.Glow(x, y + 50f, 3f, ring ? 120f : 26f, C(led, ring ? 0.4f + 0.4f * MathF.Sin(_endT * 9f) : 0.5f));
        }

        /// <summary>Kapı açılınca dalan hırsız. front: içeri girdikten sonraki hâli (duvarların önünde).</summary>
        private void Burglar(bool front)
        {
            float t = _endT;
            bool saved = _k.End == KnockEnd.Saved;
            float inside = Smooth(t / 0.5f), leave = saved ? Smooth((t - 1.3f) / 0.8f) : Smooth((t - 1.9f) / 0.8f);
            bool within = t > 0.35f && leave < 0.45f;
            if (front != within || leave >= 1f) return;
            float h = Lerp(0.95f, 1.35f, inside) * _w * Lerp(1f, 0.72f, leave), x = Lerp(0f, saved ? -20f : 10f, inside) + leave * 330f;
            float y = Lerp(_sill - 60f, _sill + 70f, inside * (1f - leave));
            string pose = t < 0.45f || leave > 0.02f ? (int)(t * 9f) % 2 == 0 ? "burglar_walk1" : "burglar_walk2" : saved ? "burglar_look" : "burglar_grab";
            float bob = pose.StartsWith("burglar_walk", StringComparison.Ordinal) ? MathF.Abs(MathF.Sin(t * 14f)) * 12f : 0f;
            D.Img("Minigame/" + pose, x, y - bob, h * 560f / 820f, h, 0f, 1f - Smooth((leave - 0.7f) / 0.3f), 0.5f, 1f);
        }

        /// <summary>Alınan saat ışıklar içinde öne gelir.</summary>
        private void Prize()
        {
            float t = Smooth((_endT - 0.5f) / 0.6f), w = Lerp(0.22f * _w, 230f, t);
            float x = Lerp(0.20f * _w, 0f, t), y = Lerp(_base - 0.345f * _w, _base - 0.38f * _w, t) + MathF.Sin(Clock * 1.7f) * 6f * t;
            D.Glow(x, y, 60f, 300f * t + 60f, C(0xFFE39A, 0.55f * t));
            for (int i = 0; i < 5; i++)
            {
                // Çevresinde yanıp sönen parıltılar
                float a = i * Tau / 5f + 0.4f, q = MathF.Sin(Clock * 2.2f + i * 1.9f);
                if (q > 0f) D.Star(x + MathF.Cos(a) * 190f, y + MathF.Sin(a) * 200f, 26f * q * t, C(0xFFF6D8, 0.9f * t));
            }
            _watch.Full(D, x, y, w, MathF.Sin(Clock * 1.1f) * 0.05f);
            if (t >= 1f) Gleam(x, y, _watch.Outline, w / 300f, (Clock * 0.5f) % 1.8f, 0.6f);
        }
    }
}
