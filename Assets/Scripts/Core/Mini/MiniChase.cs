using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Kapkaç: çatıların üstünde kovalamaca. Dokun: zıpla; aşağı kaydır: çamaşırın altından kay. Düşersen tente seni geri
    /// fırlatır, çay bardağı hızlandırır. Hırsıza yetişince YAKALA! yazınca dokun, üstüne atla. Dükkânda güvenlik varsa
    /// görevli kovalar ve daha hızlı yaklaşır.
    /// </summary>
    public sealed class MiniChase : MiniPlay
    {
        private const float Meter = 56f, Gravity = 3600f, ViewScale = 1.2f, RunnerScale = 0.68f, Width = 1080f;
        private const float FarAway = 17.5f; // bu kadar açılınca kaçar
        private static readonly string[] Facades = { "Mini/facade_sari", "Mini/facade_mavi", "Mini/facade_pembe", "Mini/facade_krem" };

        private enum State { Run, Dive, Got, Lost }
        private enum Kind { Chimney, Laundry, Dish, Tank, Box, Tea }
        internal enum Pose { Run, Jump, Fall, Slide, Dive, Hit, Down, Win }

        private sealed class Building
        {
            public float X, Y, W, Awning, Squash;
            public int Facade;
            public Building Next;
            public float End => X + W;
        }

        private sealed class Obstacle
        {
            public Kind Kind;
            public float X, Y, W, H, Vx, Vy, Dead, Rot;
            public bool Rolling;
            public Building On;
        }

        private sealed class Bird
        {
            public float X, Y, Vx, Vy, T;
            public bool Left, Fly;
        }

        private sealed class Runner
        {
            public string Art;
            public float X, Y, Vy, Phase, Slide;
            public bool Ground = true;
        }

        /// <summary>Hırsız yakalandı mı?</summary>
        public bool Caught => _state == State.Got;
        public int Mistakes => _hits + _falls;
        public float Distance => (_thief.X - _hero.X) / Meter;
        /// <summary>YAKALA! yazısı ekranda, dokununca üstüne atlar.</summary>
        public bool CanGrab => _ready > 0f;
        public bool Running => _state == State.Run;
        public override bool FullScreen => true;
        public override bool Clean => Mistakes == 0;

        private readonly MiniWatch _watch;
        private readonly bool _guard;
        private readonly float _bonus;
        private readonly Runner _hero, _thief;
        private readonly List<Building> _roofs = new List<Building>();
        private readonly List<Obstacle> _things = new List<Obstacle>();
        private readonly List<Bird> _birds = new List<Bird>();
        private int _made, _facade, _hits, _falls, _jumps, _slides;
        private float _camX, _camY, _zoom = 1f, _slow = 1f, _ready, _t, _throw = 4f, _sprint;
        private State _state = State.Run;
        private float _hit, _boost, _wantSlide, _diveX, _diveY;
        private bool _won, _touch, _touchDone, _touchJump;
        private MiniVec _touchAt;
        private float _touchTime, _flash;
        private string _flashText = "", _lost = "";

        /// <summary>Çentik ve alt çubuk payı: başlık ve alttaki yazılar bunların dışında kalır.</summary>
        public float TopInset, BottomInset;

        /// <summary>speedBonus: güvenlik seviyesinin yaklaşma hızına katkısı.</summary>
        public MiniChase(MiniWatch watch, bool guard, float speedBonus, int seed) : base(seed)
        {
            _watch = watch ?? new MiniWatch(Catalog.Get("t0_klasik")); // boş vitrinle antrenman
            _guard = guard;
            _bonus = MathF.Max(0f, speedBonus);
            _hero = new Runner { Art = guard ? "Mini/r_guard" : "Mini/r_player" };
            _thief = new Runner { Art = "Mini/r_thief", X = 11.5f * Meter, Phase = 1.4f };
            Limit = Fast = 48f;
            Hint = "Dokun: zıpla. Aşağı kaydır: altından kay.";
        }

        private float Base => Height * 0.6f;

        protected override void Layout()
        {
            if (_roofs.Count > 0) return;
            AddBuilding();
            for (int i = 0; i < 4; i++) AddBuilding();
            _hero.Y = _thief.Y = _roofs[0].Y;
            _camX = _hero.X - 240f;
        }

        // ------------------------------------------------------------------
        //  Çatılar

        private void AddBuilding()
        {
            bool first = _roofs.Count == 0;
            var last = first ? null : _roofs[_roofs.Count - 1];
            int n = first ? 5 : _roofs.Count < 3 ? 2 + _roofs.Count : Pick(2, 4, 4, 5, 3);
            float gap = first ? 0f : Rand(190f, 250f + MathF.Min(60f, Time * 2f));
            var b = new Building
            {
                X = first ? -500f : last.End + gap, W = n * 340f, Facade = _facade++ % 4,
                Y = first ? Base : Clamp(last.Y + Rand(-95f, 120f), Base - 120f, Base + 130f),
            };
            _roofs.Add(b);
            if (first) return;
            last.Awning = MathF.Max(last.Y, b.Y) + 235f;
            last.Next = b;
            int count = n == 2 ? 0 : n == 5 ? 2 : 1;
            float x = b.X + Rand(570f, 640f);
            for (int i = 0; i < count && x <= b.End - 330f; i++)
            {
                // İlk ikisi öğretir: önce zıplanacak baca, sonra altından kayılacak çamaşır
                var kind = _made == 0 ? Kind.Chimney : _made == 1 ? Kind.Laundry
                    : Pick(Kind.Chimney, Kind.Laundry, Kind.Dish, Kind.Tank, Kind.Chimney, Kind.Laundry);
                _made++;
                _things.Add(Make(kind, x, b));
                x += Rand(600f, 680f);
            }
            if (Chance(0.55f))
            {
                float bx = b.X + Rand(120f, b.W - 160f);
                for (int i = 0; i < 4; i++)
                    _birds.Add(new Bird { X = bx + i * 44f + Rand(-10f, 10f), Y = b.Y, Left = i % 2 != 0, T = Rand(0f, 1f) });
            }
            if (Chance(0.42f)) _things.Add(new Obstacle { Kind = Kind.Tea, X = b.X + Rand(200f, b.W - 200f), Y = b.Y - Rand(150f, 230f), On = b });
        }

        private static Obstacle Make(Kind kind, float x, Building b)
        {
            float w = kind == Kind.Chimney ? 108f : kind == Kind.Dish ? 122f : kind == Kind.Tank ? 176f : kind == Kind.Laundry ? 437f : 96f;
            float h = kind == Kind.Chimney ? 133f : kind == Kind.Dish ? 138f : kind == Kind.Tank ? 168f : kind == Kind.Laundry ? 342f : 96f;
            return new Obstacle { Kind = kind, X = x, Y = b.Y, W = w, H = h, On = b };
        }

        private Building Roof(float x) => _roofs.Find(b => x > b.X - 14f && x < b.End + 10f);

        // ------------------------------------------------------------------
        //  Hamleler

        protected override void Down(MiniVec p)
        {
            _touch = true;
            _touchDone = _touchJump = false;
            _touchAt = p;
            _touchTime = Clock;
            if (_state != State.Run) return;
            if (_ready > 0f)
            {
                Dive();
                _touchDone = true;
            }
            else if (_hero.Ground && _hit <= 0f) _touchJump = true;
        }

        protected override void Move(MiniVec p, MiniVec d)
        {
            if (!_touch || _touchDone || _state != State.Run || p.Y - _touchAt.Y <= 46f) return;
            _touchDone = true;
            Slide();
        }

        protected override void Up(MiniVec p)
        {
            if (_touch && _touchJump && !_touchDone) Jump();
            _touch = false;
        }

        /// <summary>Klavye: yukarı/boşluk.</summary>
        public void KeyJump()
        {
            if (_ready > 0f) Dive();
            else Jump();
        }

        /// <summary>Klavye: aşağı.</summary>
        public void KeySlide() => Slide();

        private void Slide()
        {
            if (_ready > 0f || _state != State.Run) return;
            if (_hero.Ground)
            {
                _hero.Slide = 0.78f;
                _slides++;
                Play(MiniSfx.Whoosh);
                return;
            }
            // Havadayken: hızla in, konunca kay
            _hero.Vy = MathF.Max(_hero.Vy, 900f);
            _wantSlide = 0.25f;
        }

        private void Jump()
        {
            if (!_hero.Ground || _state != State.Run) return;
            Leap(_hero, 1370f);
            _jumps++;
            Play(MiniSfx.Boing);
        }

        private void Leap(Runner a, float v)
        {
            a.Vy = -v;
            a.Ground = false;
            a.Slide = 0f;
            Dust(a, 5, 20f, -160f, 30f);
        }

        private void Dust(Runner a, int count, float spread, float v0, float v1)
        {
            for (int i = 0; i < count; i++)
            {
                var p = Part(a.X + Rand(-spread, spread), a.Y - 4f, Rand(v0, v1), Rand(-120f, -10f), C(0xE9DFC8), Rand(6f, 13f), 0.38f);
                p.Alpha = 0.6f;
                p.World = true;
            }
        }

        private void Dive()
        {
            _state = State.Dive;
            _t = 0f;
            _diveX = _hero.X;
            _diveY = _hero.Y;
            _ready = 0f;
            Play(MiniSfx.Whoosh);
        }

        private void Lose(string why)
        {
            if (_state != State.Run) return;
            _state = State.Lost;
            _t = 0f;
            _lost = why;
            _ready = 0f;
            Play(MiniSfx.Buzz);
        }

        protected override void Timeout() => Lose("Nefesin yetmedi, hırsız kaçtı… Bir dahaki sefere!");

        // ------------------------------------------------------------------

        private Building Run(Runner a, float dt, float v)
        {
            a.X += v * dt;
            a.Phase += v * dt * 0.0165f;
            a.Slide = MathF.Max(0f, a.Slide - dt);
            var b = Roof(a.X);
            if (a.Ground)
            {
                if (b != null)
                {
                    a.Y = b.Y;
                    return b;
                }
                a.Ground = false;
                a.Vy = 0f;
            }
            a.Vy += Gravity * dt;
            float before = a.Y;
            a.Y += a.Vy * dt;
            if (b == null || a.Vy <= 0f || a.Y < b.Y || before > b.Y + 34f) return b;
            a.Y = b.Y;
            a.Vy = 0f;
            a.Ground = true;
            Dust(a, 7, 26f, -200f, 60f);
            if (a != _hero) return b;
            Play(MiniSfx.Tick, 0.45f, 0.5f);
            if (_wantSlide <= 0f) return b;
            a.Slide = 0.7f;
            _wantSlide = 0f;
            return b;
        }

        protected override void Tick(float dt0)
        {
            Used = true; // koşu hemen başlar
            if (_roofs.Count == 0) Layout();
            _slow = Lerp(_slow, _state == State.Run && _ready > 0f ? 0.55f : _state == State.Dive ? 0.7f : 1f, Rate(9f, dt0));
            float dt = dt0 * _slow, v0 = 620f + MathF.Min(170f, Time * 5f);
            _flash -= dt0;
            if (_state == State.Run) TickRun(dt, dt0, v0);
            else if (_state == State.Dive) TickDive(dt);
            else if (_state == State.Got)
            {
                _t += dt;
                if (_t > 0.4f && !_won)
                {
                    _won = true;
                    Play(MiniSfx.Fanfare);
                    for (int i = 0; i < 14; i++)
                    {
                        var p = Part(_hero.X - 60f + Rand(-110f, 110f), _hero.Y - 320f + Rand(-100f, 100f), 0f, 0f, C(0xFFF6C8), Rand(16f, 32f), Rand(0.5f, 0.9f));
                        p.Star = p.World = true;
                        p.Delay = Rand(0f, 0.3f);
                    }
                }
                if (_t > 1.9f) Finish(Mistakes == 0 ? 1f : Mistakes < 3 ? 0.8f : 0.6f, "Hırsız yakalandı, saat geri alındı!");
            }
            else
            {
                _t += dt;
                Run(_hero, dt, MathF.Max(0f, 420f - _t * 380f));
                _thief.X += 900f * dt;
                if (_t > 1.2f) Finish(0.1f, _lost);
            }
            TickThings(dt, v0);
            TickCamera(dt, dt0);
            Progress = Clamp01(1f - Distance / 11f);
        }

        private void TickRun(float dt, float dt0, float v0)
        {
            // Basınca kısacık bekler: dokunma mı kaydırma mı belli olsun
            if (_touch && _touchJump && !_touchDone && Clock - _touchTime > 0.055f)
            {
                _touchJump = false;
                Jump();
            }
            _hit = MathF.Max(0f, _hit - dt);
            _boost = MathF.Max(0f, _boost - dt);
            _wantSlide = MathF.Max(0f, _wantSlide - dt);
            var h = _hero;
            float v = v0 * (_hit > 0.45f ? 0.58f : 1f) + (_boost > 0f ? 95f : 0f);
            var ahead = _roofs.Find(b => b.X > h.X - 10f);
            if (!h.Ground && ahead != null && h.X + v * dt > ahead.X - 34f && h.X < ahead.X && h.Y > ahead.Y + 30f)
            {
                v = 0f; // karşı duvara çarptı, tenteye düşüyor
                h.X = ahead.X - 34f;
            }
            Run(h, dt, v);
            var gap = _roofs.Find(b => b.Next != null && h.X > b.End - 20f && h.X < b.Next.X + 20f);
            if (!h.Ground && gap != null && h.Vy > 0f && h.Y > gap.Awning - 6f)
            {
                h.Y = gap.Awning - 6f;
                h.Vy = -MathF.Sqrt(2f * Gravity * (gap.Awning - gap.Next.Y + 130f));
                gap.Squash = 1f;
                _falls++;
                _boost = 1.4f;
                Shake = 9f;
                Play(MiniSfx.Boing, 0.8f);
            }
            RunThief(dt, v0);
            Collide();

            float near = Distance;
            var roof = Roof(h.X);
            float room = roof != null ? roof.End - _thief.X : 0f;
            if (_ready <= 0f && near < 2.1f && h.Ground && _thief.Ground && roof != null && room > 90f && _hit <= 0f)
            {
                _ready = 0.001f;
                Play(MiniSfx.Ding, 1.2f);
            }
            if (_ready > 0f)
            {
                _ready += dt0;
                if (near > 3f || roof == null) _ready = 0f;
                else if (near < 1.15f) _thief.X = h.X + 1.15f * Meter;
                if (_ready > 1.9f)
                {
                    _ready = 0f;
                    _sprint = 1.1f;
                    Wrong(null);
                }
            }
            if (near > FarAway) Lose("Gözden kayboldu… Bir dahaki sefere!");
            if (near > 0f && near < 1f) _thief.X = h.X + Meter;
        }

        /// <summary>Hırsız kendi yolunu bulur: engelin üstünden atlar, çamaşırın altından kayar, arada kutu atar.</summary>
        private void RunThief(float dt, float v0)
        {
            var a = _thief;
            _sprint = MathF.Max(0f, _sprint - dt);
            float d = Distance, v = v0 - 24f - _bonus * 40f - MathF.Max(0f, d - 7f) * 11f + (_sprint > 0f ? 200f : 0f);
            if (a.Ground)
            {
                var b = Roof(a.X);
                var next = _things.Find(q => q.Kind != Kind.Tea && q.On == b && q.Dead <= 0f && q.X > a.X && q.X - a.X < v * 0.23f + q.W / 2f);
                if (next != null)
                {
                    if (next.Kind == Kind.Laundry) a.Slide = 0.62f;
                    else Leap(a, 1330f);
                }
                else if (b != null && b.End - a.X < 24f) Leap(a, 1250f);
                _throw -= dt;
                if (_throw <= 0f && d > 5f && d < 11f && b != null && b.End - a.X > 420f && a.X - b.X > 560f &&
                    !_things.Exists(q => q.On == b && q.Kind != Kind.Tea && MathF.Abs(q.X - a.X) < 560f))
                {
                    _throw = Rand(4.5f, 7f);
                    var box = Make(Kind.Box, a.X - 40f, b);
                    box.Y = b.Y - 190f;
                    box.Vy = -420f;
                    box.Rolling = true;
                    _things.Add(box);
                    Play(MiniSfx.Whoosh);
                }
            }
            Run(a, dt, v);
            var on = _roofs.Find(b => a.X > b.X - 14f && a.X < b.End);
            if (on == null || a.Ground || a.Y <= on.Y) return;
            a.Y = on.Y; // hırsız hiç düşmez
            a.Ground = true;
            a.Vy = 0f;
        }

        private void Collide()
        {
            var h = _hero;
            foreach (var q in _things)
            {
                if (q.Dead > 0f) continue;
                float dx = MathF.Abs(q.X - h.X);
                if (q.Kind == Kind.Tea)
                {
                    if (dx >= 60f || h.Y - 230f >= q.Y + 40f || h.Y <= q.Y - 60f) continue;
                    q.Dead = 9f;
                    _boost = 1.1f;
                    Play(MiniSfx.Pop, 1.4f);
                    Play(MiniSfx.Ding, 1.5f);
                    for (int i = 0; i < 12; i++)
                        Part(q.X, q.Y, Rand(-260f, 260f), Rand(-320f, 60f), C(Pick(0xF2A03C, 0xFFE9A8)), Rand(5f, 11f), 0.5f, 700f).World = true;
                    continue;
                }
                if (_hit > 0f) continue;
                if (q.Kind == Kind.Laundry)
                {
                    if (dx >= 150f) continue;
                    if (h.Slide > 0f) h.Slide = MathF.Max(h.Slide, 0.1f);
                    else if (h.Y > q.Y - q.H + 20f) Bump(q, "Çamaşıra dolandın! Aşağı kaydır, altından geç.");
                    continue;
                }
                if (dx >= q.W / 2f + 16f || h.Y <= q.Y - q.H + 12f) continue;
                if (h.Vy > 0f && h.Y < q.Y - q.H + 60f)
                {
                    h.Y = q.Y - q.H; // üstüne basıp sekti
                    Leap(h, 760f);
                    Play(MiniSfx.Tick, 0.7f);
                }
                else Bump(q, "Çarptın! Dokunup üstünden zıpla.");
            }
        }

        private void Bump(Obstacle q, string message)
        {
            _hits++;
            _hit = 0.95f;
            _hero.Slide = 0f;
            q.Dead = 0.01f;
            q.Vx = 420f;
            q.Vy = -640f;
            Shake = 20f;
            Play(MiniSfx.Thud);
            Play(MiniSfx.Buzz);
            _flash = 1.7f;
            _flashText = message;
            for (int i = 0; i < 16; i++)
            {
                int color = q.Kind == Kind.Laundry ? Pick(0xF7F1E2, 0x5FA0C8, 0xF2B84B) : Pick(0xB9583E, 0xD8CBB4, 0x8C7F68);
                var p = Part(q.X, q.Y - 60f, Rand(-120f, 520f), Rand(-560f, 40f), C(color), Rand(7f, 15f), 0.7f, 1700f);
                p.Square = p.World = true;
            }
        }

        private void TickDive(float dt)
        {
            _t += dt;
            float k = Clamp01(_t / 0.32f);
            _thief.X += 300f * dt;
            var b = Roof(_thief.X);
            if (b != null) _thief.Y = b.Y;
            else
            {
                Building back = null; // çatının ucunda durur
                foreach (var q in _roofs)
                    if (q.End < _thief.X + 5f) back = q;
                if (back != null) _thief.X = back.End - 20f;
            }
            _hero.X = Lerp(_diveX, _thief.X - 60f, k);
            _hero.Y = Lerp(_diveY, _thief.Y, k) - MathF.Sin(k * MathF.PI) * 74f;
            if (k < 1f) return;
            _state = State.Got;
            _t = 0f;
            Shake = 20f;
            Play(MiniSfx.Thud);
            Play(MiniSfx.Star, 1.19f);
            _hero.Y = _thief.Y;
            for (int i = 0; i < 26; i++)
            {
                float a = Rand(0f, Tau), s = Rand(140f, 620f);
                Part(_thief.X, _thief.Y - 90f, MathF.Cos(a) * s, MathF.Sin(a) * s - 120f, C(Pick(White, GoldLight, 0xE9DFC8)), Rand(8f, 18f),
                    Rand(0.4f, 0.8f), 900f).World = true;
            }
        }

        private void TickThings(float dt, float v0)
        {
            foreach (var q in _things)
            {
                if (q.Rolling)
                {
                    q.Vy += Gravity * 0.6f * dt;
                    q.Y += q.Vy * dt;
                    if (q.Y < q.On.Y) q.X -= 60f * dt;
                    q.Rot -= dt * 7f;
                    if (q.Y >= q.On.Y)
                    {
                        q.Y = q.On.Y;
                        q.Rot = 0f;
                        if (q.Vy > 260f) q.Vy *= -0.35f;
                        else q.Rolling = false;
                    }
                }
                if (q.Dead <= 0f) continue;
                q.Dead += dt;
                q.Rolling = false;
                q.Vy += Gravity * 0.6f * dt;
                q.X += q.Vx * dt;
                q.Y += q.Vy * dt;
            }
            foreach (var q in _birds)
            {
                q.T += dt;
                if (!q.Fly && (MathF.Abs(q.X - _hero.X) < 330f || MathF.Abs(q.X - _thief.X) < 170f))
                {
                    q.Fly = true;
                    q.Vx = Rand(120f, 360f) + v0 * 0.35f;
                    q.Vy = Rand(-560f, -380f);
                    if (Chance(0.4f)) Play(MiniSfx.Coo, 1f, 0.4f);
                }
                if (!q.Fly) continue;
                q.X += q.Vx * dt;
                q.Y += q.Vy * dt;
                q.Vy -= 120f * dt;
            }
            while (_roofs[_roofs.Count - 1].End < _thief.X + 1700f) AddBuilding();
            if (_roofs[0].End < _camX - 200f) _roofs.RemoveAt(0);
            _things.RemoveAll(q => q.X < _camX - 400f || q.Dead > 1.5f);
            _birds.RemoveAll(q => q.X < _camX - 200f || q.Y < _camY - 100f);
            foreach (var b in _roofs) b.Squash = MathF.Max(0f, b.Squash - dt * 2.6f);
        }

        private void TickCamera(float dt, float dt0)
        {
            float near = Clamp01(1f - (Distance - 1.5f) / 5f);
            var b = Roof(_hero.X + 120f) ?? Roof(_hero.X);
            float ty = (b != null ? b.Y : _hero.Y) - Base;
            _camX = Lerp(_camX, _hero.X - Lerp(185f, 330f, near), Rate(9f, dt));
            _camY = Lerp(_camY, Clamp(ty, -140f, 160f), Rate(3.5f, dt));
            _zoom = Lerp(_zoom, _state == State.Got ? 1.28f : _ready > 0f || _state == State.Dive ? 1.1f : 1f, Rate(5f, dt0));
        }

        // ------------------------------------------------------------------
        //  Testler için

        /// <summary>Otomatik oyuncu: şimdi ne yapmalı? 0 hiç, 1 zıpla, 2 kay, 3 yakala.</summary>
        public int Advice()
        {
            if (_state != State.Run) return 0;
            if (_ready > 0f) return 3;
            if (!_hero.Ground || _hit > 0f) return 0;
            var b = Roof(_hero.X);
            if (b == null) return 0;
            float v = 620f + MathF.Min(170f, Time * 5f);
            foreach (var q in _things)
            {
                if (q.Kind == Kind.Tea || q.Dead > 0f || q.On != b || q.X <= _hero.X) continue;
                if (q.X - _hero.X >= v * 0.24f + q.W / 2f) continue;
                if (q.Kind != Kind.Laundry) return 1;
                return _hero.Slide > 0f ? 0 : 2;
            }
            return b.End - _hero.X < 40f ? 1 : 0;
        }

        // ------------------------------------------------------------------
        //  Çizim

        private void Tiles(string art, float y, float w, float h, float speed)
        {
            float x = -((_camX * speed % w + w) % w);
            for (; x < Width + 100f; x += w)
                if (x + w > -100f) D.Part(art, 0f, 0f, 1f, 1f, x, y, w + 1f, h);
        }

        protected override void Draw()
        {
            float fx = (_hero.X - _camX + 60f) * ViewScale, fy = Base + (_hero.Y - _camY - 130f - Base) * ViewScale;
            D.Save();
            if (_zoom > 1.001f)
            {
                D.Translate(fx, fy);
                D.Scale(_zoom, _zoom);
                D.Translate(-fx, -fy);
            }
            // Gök ve uzak şehir
            float sky = MathF.Max(1f, (Height * 0.78f + 80f) / 1600f), horizon = Height * 0.6f - _camY * 0.12f, mid = Height * 0.72f - _camY * 0.35f;
            D.Part("Mini/sky", 0f, 0f, 1f, 1f, (Width - 1080f * sky) * 0.7f, Height * 0.78f - 1600f * sky - _camY * 0.05f, 1080f * sky, 1600f * sky);
            Tiles("Mini/skyline", horizon - 330f, 1620f, 420f, 0.08f);
            D.Rect(-100f, horizon + 80f, Width + 200f, Height, C(0xD98F78));
            Tiles("Mini/midtown", mid - 380f, 1620f, 620f, 0.32f);
            D.Rect(-100f, mid + 236f, Width + 200f, Height, C(0xD79C78));
            Tiles("Mini/midtown", mid + 28f, 2106f, 806f, 0.5f);

            D.Translate(0f, Base);
            D.Scale(ViewScale, ViewScale);
            D.Translate(-_camX, -Base - _camY);
            float left = _camX - 160f, right = _camX + Width / ViewScale + 160f;
            foreach (var b in _roofs)
            {
                if (b.X > right || b.End + 400f < left) continue;
                if (b.Next != null)
                {
                    float w = b.Next.X - b.End + 16f, sq = b.Squash;
                    D.Img("Mini/awning", b.End + w / 2f - 8f, b.Awning - 10f + MathF.Sin(sq * 9f) * 26f * sq, w, 134f * (1f - 0.25f * sq), 0f, 1f, 0.5f, 0f);
                }
                for (float x = b.X; x < b.End - 1f; x += 340f)
                    if (x < right && x + 340f > left) D.Part(Facades[b.Facade], 0f, 0f, 1f, 1f, x - 0.5f, b.Y, 341f, 1100f);
                D.Img("Mini/eave", b.X - 14f, b.Y, 40f, 90f, 0f, 1f, 0.5f, 0f);
                D.Img("Mini/eave", b.End + 14f, b.Y, 40f, 90f, 0f, 1f, 0.5f, 0f, -1f);
            }
            foreach (var q in _things)
                if (q.X > left - 300f && q.X < right + 300f) DrawThing(q);
            foreach (var q in _birds)
                D.Img(q.Fly && (int)(q.T * 14f) % 2 != 0 ? "Mini/pigeon2" : "Mini/pigeon1", q.X, q.Y - (q.Fly ? 30f : 0f), 62f, 58f, 0f, 1f, 0.5f,
                    q.Fly ? 0.5f : 0.76f, q.Left && !q.Fly ? -1f : 1f);
            DrawShade(_thief);
            DrawShade(_hero);
            DrawThief();
            DrawHero();
            DrawParticles(true);
            D.Restore();
        }

        private void DrawThing(Obstacle q)
        {
            if (q.Kind == Kind.Tea)
            {
                if (q.Dead > 0f) return;
                float y = q.Y + MathF.Sin(Clock * 4f + q.X) * 9f;
                D.Glow(q.X, y, 0f, 80f, C(0xFFF0AA, 0.75f));
                D.Img("Minigame/pickup_tea", q.X, y, 76f, 104f);
                return;
            }
            if (q.Dead <= 0f) D.Img("UI/shadow", q.X, q.On.Y + 2f, q.W * 1.05f, 26f, 0f, 0.6f);
            string art = q.Kind == Kind.Chimney ? "Mini/ob_chimney" : q.Kind == Kind.Laundry ? "Mini/ob_laundry" : q.Kind == Kind.Dish ? "Mini/ob_dish"
                : q.Kind == Kind.Tank ? "Mini/ob_tank" : "Mini/ob_box";
            D.Img(art, q.X, q.Y + 3f, q.W, q.H, q.Dead > 0f ? q.Dead * 6f : q.Rot, q.Dead > 0f ? Clamp01(1.4f - q.Dead) : 1f, 0.5f, q.Rot != 0f ? 0.5f : 1f);
        }

        private void DrawShade(Runner a)
        {
            var b = Roof(a.X);
            if (b != null) D.Img("UI/shadow", a.X, b.Y + 3f, 150f * Clamp(1f - (b.Y - a.Y) / 500f, 0.3f, 1f), 26f, 0f, 0.7f);
        }

        private void DrawThief()
        {
            var a = _thief;
            bool got = _state == State.Got;
            var pose = got ? Pose.Down : a.Slide > 0f ? Pose.Slide : !a.Ground ? Pose.Jump : Pose.Run;
            DrawRunner(a.Art, a.X + (got ? 26f : 0f), a.Y, pose, a.Phase, false);
            if ((_state == State.Run || _state == State.Lost) && pose != Pose.Slide)
                _watch.Full(D, a.X + 62f + MathF.Sin(a.Phase) * 6f, a.Y - 150f - (pose == Pose.Jump ? 60f : 0f), 46f, 0.5f);
            if (!got) return;
            for (int i = 0; i < 4; i++)
            {
                float t = Clock * 4f + i * Tau / 4f;
                D.Img("Icons/star", a.X - 40f + MathF.Cos(t) * 60f, a.Y - 168f + MathF.Sin(t) * 18f, 32f, 32f);
            }
        }

        private void DrawHero()
        {
            var a = _hero;
            bool got = _state == State.Got;
            if (_hit > 0f && _hit < 0.6f && (int)(Clock * 16f) % 2 != 0) return; // çarpınca yanıp söner
            var pose = _state == State.Dive ? Pose.Dive : got ? _won ? Pose.Win : Pose.Slide : _hit > 0.3f ? Pose.Hit : a.Slide > 0f ? Pose.Slide
                : a.Ground ? Pose.Run : a.Vy > 500f ? Pose.Fall : Pose.Jump;
            DrawRunner(a.Art, a.X - (got ? 90f : 0f), a.Y, pose, a.Phase, _won);
            if (_boost <= 0f || _state != State.Run) return;
            for (int i = 0; i < 4; i++)
            {
                float r = Clock * 9f + i * 0.37f;
                r -= MathF.Floor(r);
                D.Box(a.X - 190f - r * 60f, a.Y - 60f - i * 46f, 60f + r * 60f, 6f, 3f, C(White, 0.6f));
            }
        }

        private const float Deg = MathF.PI / 180f;
        private const uint BackTint = 0xB8B8B8FFu; // arkada kalan kol ve bacak daha koyu

        /// <summary>Koşucunun duruşu. Açılar derece: uyluk ve diz (öndeki, arkadaki), kol ve dirsek (öndeki, arkadaki),
        /// gövde eğimi, baş; Hip kalça yüksekliği.</summary>
        internal struct Limbs
        {
            public float ThighA, KneeA, ThighB, KneeB, ArmA, ElbowA, ArmB, ElbowB, Lean, Hip, Head;

            public Limbs(float thighA, float kneeA, float thighB, float kneeB, float armA, float elbowA, float armB, float elbowB, float lean,
                float hip = 0f, float head = 0f)
            {
                ThighA = thighA;
                KneeA = kneeA;
                ThighB = thighB;
                KneeB = kneeB;
                ArmA = armA;
                ElbowA = elbowA;
                ArmB = armB;
                ElbowB = elbowB;
                Lean = lean;
                Head = head;
                Hip = hip > 0f ? hip : MathF.Max(Reach(thighA, kneeA), Reach(thighB, kneeB)); // basan ayak yerde kalsın
            }
        }

        internal static Limbs Bend(Pose pose, float phase)
        {
            float s = MathF.Sin(phase), c = MathF.Cos(phase);
            switch (pose)
            {
                case Pose.Jump: return new Limbs(74f, 92f, -22f, 38f, 118f, 34f, -50f, 60f, 16f, 150f);
                case Pose.Fall: return new Limbs(46f, 52f, 4f, 60f, 150f + MathF.Sin(phase * 3f) * 18f, 20f, 128f, 30f, 6f, 158f);
                case Pose.Slide: return new Limbs(84f, 8f, 80f, 152f, -62f, 24f, 34f, 70f, -52f, 48f, 40f);
                case Pose.Dive: return new Limbs(-74f, 14f, -88f, 26f, 172f, 8f, 160f, 14f, 82f, 86f, -46f);
                case Pose.Hit: return new Limbs(34f, 50f, -14f, 44f, 96f + MathF.Sin(phase * 4f) * 22f, 40f, 60f, 60f, 36f);
                case Pose.Down: return new Limbs(130f, 80f, 92f, 10f, -34f, 20f, -50f, 30f, -24f, 34f, 14f);
                case Pose.Win: return new Limbs(9f, 5f, -8f, 6f, 172f, 6f, -26f, 96f, 0f);
                default:
                    return new Limbs(40f * s + 8f, 16f + 82f * MathF.Max(0f, c), -40f * s + 8f, 16f + 82f * MathF.Max(0f, -c),
                        -44f * s, 88f, 44f * s, 88f, 13f + 2f * MathF.Cos(phase * 2f));
            }
        }

        /// <summary>Eklemli koşucu; (x,y) ayak bastığı yer, phase koşu evresi.</summary>
        private void DrawRunner(string art, float x, float y, Pose pose, float phase, bool hold)
        {
            var q = Bend(pose, phase);
            D.Save();
            D.Translate(x, y);
            D.Scale(RunnerScale, RunnerScale);
            D.Translate(0f, -q.Hip);
            float sx = MathF.Sin(q.Lean * Deg) * 104f, sy = -MathF.Cos(q.Lean * Deg) * 104f;
            Arm(art, sx, sy, q.ArmB, -q.ElbowB, BackTint);
            Leg(art, q.ThighB, q.KneeB, BackTint);
            Leg(art, q.ThighA, q.KneeA, MiniDraw.White);
            D.Save();
            D.Rotate(q.Lean * Deg);
            D.Save();
            D.Translate(4f, -118f);
            D.Rotate((-q.Lean * 0.75f + q.Head) * Deg);
            D.Part(art + "_head", 0f, 0f, 1f, 1f, -52f, -104f, 126f, 120f);
            D.Restore();
            D.Part(art + "_torso", 0f, 0f, 1f, 1f, -60f, -140f, 118f, 160f);
            D.Restore();
            Arm(art, sx, sy, q.ArmA, -q.ElbowA, MiniDraw.White);
            if (hold)
            {
                float a = q.ArmA * Deg, b = (q.ArmA + q.ElbowA) * Deg;
                _watch.Full(D, sx + MathF.Sin(a) * 54f + MathF.Sin(b) * 92f, sy + MathF.Cos(a) * 54f + MathF.Cos(b) * 92f, 92f);
            }
            D.Restore();
        }

        private static float Reach(float t, float k) => 72f * MathF.Cos(t * Deg) + 105f * MathF.Cos((t - k) * Deg);

        private void Arm(string art, float x, float y, float a, float b, uint tint)
        {
            D.Save();
            D.Translate(x, y);
            D.Rotate(-a * Deg);
            D.Save();
            D.Translate(0f, 54f);
            D.Rotate(b * Deg);
            D.Part(art + "_armL", 0f, 0f, 1f, 1f, -26f, -18f, 56f, 108f, tint);
            D.Restore();
            D.Part(art + "_armU", 0f, 0f, 1f, 1f, -24f, -20f, 48f, 96f, tint);
            D.Restore();
        }

        private void Leg(string art, float a, float b, uint tint)
        {
            D.Save();
            D.Rotate(-a * Deg);
            D.Save();
            D.Translate(0f, 72f);
            D.Rotate(b * Deg);
            D.Part(art + "_legL", 0f, 0f, 1f, 1f, -30f, -20f, 94f, 130f, tint);
            D.Restore();
            D.Part(art + "_legU", 0f, 0f, 1f, 1f, -30f, -24f, 60f, 120f, tint);
            D.Restore();
        }

        // ------------------------------------------------------------------
        //  Üst bilgi ve ipuçları

        protected override void Over()
        {
            D.Rect(0f, 0f, Width, 300f + TopInset, C(0x120C08, 0.78f), C(0x120C08, 0f));
            D.Save();
            D.Translate(0f, TopInset);
            D.Text(_guard ? "Güvenlik peşinde!" : "Yankesici kaçıyor!", 540f, 66f, 50, C(GoldLight));
            const float bx = 110f, bw = 860f;
            float d = MathF.Max(0f, Distance), k = Clamp01(d / 16f);
            D.Box(bx - 6f, 128f, bw + 12f, 40f, 20f, C(Black, 0.6f));
            D.Box(bx, 134f, MathF.Max(28f, bw * k), 28f, 14f, C(d < 5f ? Green : d < 12f ? Gold : Red));
            D.Img(_hero.Art + "_head", bx - 6f, 146f, 92f, 88f);
            D.Img("Mini/r_thief_head", bx + bw * k + 20f, 146f, 92f, 88f);
            D.Text((int)MathF.Ceiling(d) + " metre", 540f, 206f, 32, C(White));
            float left = Clamp01(1f - Time / Limit);
            D.Box(340f, 236f, 400f, 12f, 6f, C(Black, 0.5f));
            if (left > 0.01f) D.Box(340f, 236f, 400f * left, 12f, 6f, C(left > 0.3f ? GoldLight : Red));
            D.Restore();

            if (_state != State.Run) return;
            float low = Height - BottomInset; // alttaki yazıların dayandığı çizgi
            float sx = (_thief.X - _camX) * ViewScale;
            if (sx > Width - 10f)
            {
                // Hırsız ekranın dışında: kenarda yüzü ve oku
                float y = Clamp(Base + (_thief.Y - _camY - 120f - Base) * ViewScale, 340f + TopInset, low - 500f);
                D.Disc(Width - 70f, y, 56f, C(0x120C08, 0.75f));
                D.Img("Mini/r_thief_head", Width - 74f, y, 80f, 76f);
                D.Poly(C(Red), Width - 8f, y, Width - 30f, y - 18f, Width - 30f, y + 18f);
            }
            if (_ready > 0f)
            {
                float p = 1f + MathF.Sin(Clock * 14f) * 0.05f;
                D.Save();
                D.Translate(540f, low - 330f);
                D.Scale(p, p);
                D.Box(-290f, -80f, 580f, 160f, 60f, C(Black, 0.35f));
                D.Box(-290f, -90f, 580f, 160f, 60f, C(GoldLight));
                D.Text("YAKALA!", 0f, -10f, 86, C(OnGold), 0, false);
                D.Restore();
                Hand(560f, low - 290f, MathF.Sin(Clock * 14f) > 0f);
            }
            else if (_flash > 0f)
            {
                D.Save();
                D.Alpha *= Clamp01(_flash * 3f);
                D.Box(110f, low - 226f, 860f, 76f, 30f, C(0x120C08, 0.82f));
                D.Text(_flashText, 540f, low - 188f, 33, C(Warm), 0, true, 800f);
                D.Restore();
            }
            else Teach();
        }

        /// <summary>İlk zıplama ve kaymalarda el ne yapacağını gösterir.</summary>
        private void Teach()
        {
            bool slide = _slides < 2 && _things.Exists(q => q.Kind == Kind.Laundry && q.Dead <= 0f && q.X - _hero.X > 60f && q.X - _hero.X < 820f);
            bool jump = !slide && _jumps < 2 && (Time < 3f || _jumps < 1);
            if (!slide && !jump) return;
            float low = Height - BottomInset;
            D.Box(200f, low - 520f, 680f, 90f, 34f, C(0x120C08, 0.8f));
            D.Text(jump ? "Dokun: zıpla" : "Aşağı kaydır: altından geç", 540f, low - 475f, 40, C(White), 0, true, 620f);
            float t = Clock % 1.1f;
            if (jump) Hand(540f, low - 370f, t < 0.5f);
            else Hand(540f, low - 400f + Smooth(t / 0.7f) * 130f, true);
        }
    }
}
