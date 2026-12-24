using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Mini oyunların istediği kısa sesler (Views/Sfx karşılığını çalar).</summary>
    public enum MiniSfx { Pop, Tick, Ding, Buzz, Whoosh, Thud, Star, Fanfare, Boing, Meow, Coo, Brush, Spray, Squeak }

    /// <summary>Sürekli sesler: keçe çark, elektrikli süpürge, çekçek.</summary>
    public enum MiniLoop { None, Wheel, Vacuum, Squeegee }

    public struct MiniSound
    {
        public MiniSfx Kind;
        public float Volume, Pitch;
    }

    /// <summary>
    /// Elle çizilen mini oyunların ortak çekirdeği: dokunma, süre, puan, parçacıklar, el ipucu. Unity'den bağımsızdır;
    /// ekranda Views/MiniStage oynatır, testlerde otomatik oyuncu oynar (Tests/CoreTests/MiniTests.cs).
    /// Alanın ortası (0,0), y aşağı doğru; genişlik 1020 birimdir, yükseklik telefona göre değişir.
    /// </summary>
    public abstract class MiniPlay
    {
        public const float AreaWidth = 1020f;
        protected const float Tau = MiniDraw.Tau;

        // Renkler (Views/Theme ile aynı)
        protected const int Gold = 0xE8B830, GoldLight = 0xF5CD4E, Warm = 0xF3E6C4, Soft = 0xE9DFC8, Muted = 0xB9A98F, Green = 0x3FA563,
            GreenLight = 0x7CE09D, Red = 0xC8423A, Dark = 0x5A4636, OnGold = 0x3A2508, White = 0xFFFFFF, Black = 0x000000;

        /// <summary>Oyunun tarifi; aşamaya göre değişebilir.</summary>
        public string Hint = "";
        /// <summary>Sıradaki hamle ya da olan biten (alttaki satır).</summary>
        public string Status = "";
        public float Progress;
        public bool Done { get; private set; }
        /// <summary>Puan (0-1), Done olunca geçerli.</summary>
        public double Score { get; private set; }
        /// <summary>Bitince söylenecek kısa öğüt.</summary>
        public string Note = "";
        /// <summary>Hatasız mı bitti?</summary>
        public virtual bool Clean => true;

        /// <summary>Süre sınırı ve tam hız puanı için hedef süre (sn).</summary>
        public float Limit = 45f, Fast = 15f;
        /// <summary>Süre puanının 0,4'e indiği süre (sn).</summary>
        public float Slow { get; protected set; } = 40f;
        /// <summary>Zorluk: süre puanı bu katla hesaplanır (1 = normal).</summary>
        public float Hardness = 1f;
        /// <summary>İşleyen süre: ilk dokunuşta başlar.</summary>
        public float Time;
        public float Clock { get; private set; }
        /// <summary>Oyuncu hiç dokundu mu?</summary>
        public bool Used;
        /// <summary>Bütün ekranı kaplayan oyun mu? O zaman (0,0) ekranın sol üst köşesidir.</summary>
        public virtual bool FullScreen => false;

        public float Height { get; private set; } = 1500f;
        public readonly MiniDraw D = new MiniDraw();
        public readonly List<MiniSound> Sounds = new List<MiniSound>();
        public MiniLoop Loop;
        public float LoopLevel, LoopPitch = 1f;
        /// <summary>İstenen sarsıntı; ekran okuyunca sıfırlar.</summary>
        public float Shake;

        protected readonly Random Rng;
        private MiniVec _last;
        private bool _down;

        protected MiniPlay(int seed)
        {
            Rng = new Random(seed);
        }

        // ------------------------------------------------------------------
        //  Ekranın çağırdıkları

        /// <summary>Alanın yüksekliği belli olunca (ve değişince).</summary>
        public void Resize(float height)
        {
            Height = height;
            Layout();
        }

        public void PointerDown(float x, float y)
        {
            if (Done) return;
            Used = true;
            _down = true;
            _last = Local(x, y);
            Down(_last);
        }

        public void PointerMove(float x, float y)
        {
            if (Done || !_down) return;
            var p = Local(x, y);
            var d = new MiniVec(p.X - _last.X, p.Y - _last.Y);
            _last = p;
            Move(p, d);
        }

        public void PointerUp(float x, float y)
        {
            if (!_down) return;
            _down = false;
            if (!Done) Up(Local(x, y));
        }

        private MiniVec Local(float x, float y) => FullScreen ? new MiniVec(x + 540f, y + Height / 2f) : new MiniVec(x, y);

        /// <summary>Süreyi ilerletir (öğretici filmi sürerken çağrılmaz). Süre dolunca oyunu bitirir.</summary>
        public void Advance(float dt)
        {
            if (Done || !Used) return;
            Time += dt;
            if (Time >= Limit) Timeout();
        }

        public void Step(float dt)
        {
            Clock += dt;
            if (!Done || TicksAfterDone) Tick(dt);
            TickParticles(dt);
        }

        /// <summary>Kareyi çizim listesine (D) yazar.</summary>
        public void Paint()
        {
            D.Begin();
            if (FullScreen) D.Translate(-540f, -Height / 2f);
            Draw();
            DrawParticles(false);
            Over();
            D.End();
        }

        // ------------------------------------------------------------------
        //  Oyunların doldurdukları

        protected virtual void Layout() { }
        protected virtual void Down(MiniVec p) { }
        protected virtual void Move(MiniVec p, MiniVec d) { }
        protected virtual void Up(MiniVec p) { }
        protected abstract void Tick(float dt);
        protected abstract void Draw();
        /// <summary>Parçacıkların da üstüne çizilenler (el ipucu, eldeki alet).</summary>
        protected virtual void Over() { }
        protected virtual bool TicksAfterDone => false;

        protected virtual void Timeout() => Finish(MathF.Min(0.35f, Progress * 0.6f), "Süre doldu, iş yarım kaldı.");

        protected void Finish(double score, string note)
        {
            if (Done) return;
            Done = true;
            Score = Math.Max(0.0, Math.Min(1.0, score));
            Note = note;
            LoopLevel = 0f;
        }

        /// <summary>fast saniyede biterse 1; sonrasında yavaş yavaş düşer, en az 0,4.</summary>
        protected float TimeScore(float fast, float slow)
        {
            float t = Time * Hardness;
            return t <= fast ? 1f : MathF.Max(0.4f, 1f - 0.6f * (t - fast) / MathF.Max(1f, slow - fast));
        }

        /// <summary>Bu puanla bitiren biri işi kaç saniyede bitirmiştir (kupada rakibin ilerleyişi buna göre).</summary>
        public float TimeFor(double score) => TimeFor(score, Fast, Slow, Hardness);

        public static float TimeFor(double score, float fast, float slow, float hardness)
        {
            float t = fast + (1f - Clamp((float)score, 0.4f, 1f)) / 0.6f * MathF.Max(1f, slow - fast);
            return t / MathF.Max(0.1f, hardness);
        }

        // ------------------------------------------------------------------
        //  Sayılar

        protected float Rand(float a, float b) => a + (float)Rng.NextDouble() * (b - a);
        protected bool Chance(float p) => Rng.NextDouble() < p;
        protected T Pick<T>(params T[] a) => a[Rng.Next(a.Length)];

        protected void Shuffle<T>(IList<T> a)
        {
            for (int i = a.Count - 1; i > 0; i--)
            {
                int j = Rng.Next(i + 1);
                T t = a[i];
                a[i] = a[j];
                a[j] = t;
            }
        }

        protected static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
        protected static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
        protected static float Lerp(float a, float b, float t) => a + (b - a) * t;
        protected static float Ease(float t) => 1f - MathF.Pow(1f - Clamp01(t), 3f);

        protected static float Smooth(float t)
        {
            t = Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        protected static float Approach(float v, float to, float s) => v < to ? MathF.Min(to, v + s) : MathF.Max(to, v - s);

        /// <summary>Kare hızından bağımsız yumuşak yaklaşma payı.</summary>
        protected static float Rate(float speed, float dt) => 1f - MathF.Exp(-speed * dt);

        /// <summary>a'dan b'ye en kısa dönüş (-pi..pi).</summary>
        protected static float Turn(float a, float b)
        {
            float d = (b - a) % Tau;
            if (d > MathF.PI) d -= Tau;
            if (d < -MathF.PI) d += Tau;
            return d;
        }

        protected static uint C(int rgb, float a = 1f) => MiniDraw.Rgb(rgb, a);

        // ------------------------------------------------------------------
        //  Ses

        protected void Play(MiniSfx kind, float pitch = 1f, float volume = 0.7f)
        {
            if (Sounds.Count < 12) Sounds.Add(new MiniSound { Kind = kind, Volume = volume, Pitch = pitch });
        }

        protected void SetLoop(MiniLoop loop, float level, float pitch = 1f)
        {
            Loop = loop;
            LoopLevel = level;
            LoopPitch = pitch;
        }

        /// <summary>Yanlış hamle: vızıltı ve sarsıntı; açıklaması durum satırında.</summary>
        protected void Wrong(string message, float shake = 18f)
        {
            Play(MiniSfx.Buzz);
            Shake = shake;
            if (message != null) Status = message;
        }

        // ------------------------------------------------------------------
        //  Parçacıklar

        protected sealed class Particle
        {
            public float X, Y, Vx, Vy, R, Life, T, Gravity, Rot, Spin, Grow = 0.2f, Alpha = 1f, Delay;
            public uint Color;
            public bool Square, Star, World;
        }

        private readonly List<Particle> _parts = new List<Particle>();
        private readonly Stack<Particle> _spare = new Stack<Particle>();
        private readonly Particle _none = new Particle();

        protected Particle Part(float x, float y, float vx, float vy, uint color, float r, float life, float gravity = 0f)
        {
            if (_parts.Count > 260) return _none;
            var p = _spare.Count > 0 ? _spare.Pop() : new Particle();
            p.X = x;
            p.Y = y;
            p.Vx = vx;
            p.Vy = vy;
            p.Color = color;
            p.R = r;
            p.Life = life;
            p.Gravity = gravity;
            p.T = 0f;
            p.Rot = Rand(0f, 6f);
            p.Spin = Rand(-8f, 8f);
            p.Grow = 0.2f;
            p.Alpha = 1f;
            p.Delay = 0f;
            p.Square = p.Star = p.World = false;
            _parts.Add(p);
            return p;
        }

        protected void Burst(float x, float y, int count, float speed, float size, params int[] colors)
        {
            for (int i = 0; i < count; i++)
            {
                float a = Rand(0f, Tau), s = speed * Rand(0.3f, 1f);
                Part(x, y, MathF.Cos(a) * s, MathF.Sin(a) * s, C(colors[Rng.Next(colors.Length)]), size * Rand(0.6f, 1.3f), Rand(0.4f, 0.75f), 900f);
            }
        }

        protected void Twinkle(float x, float y, int count, float spread, bool world = false)
        {
            for (int i = 0; i < count; i++)
            {
                var p = Part(x + Rand(-spread, spread), y + Rand(-spread, spread), 0f, 0f, C(0xFFF6C8), Rand(14f, 30f), Rand(0.4f, 0.8f));
                p.Star = true;
                p.Delay = Rand(0f, 0.35f);
                p.World = world;
            }
        }

        private void TickParticles(float dt)
        {
            for (int i = _parts.Count - 1; i >= 0; i--)
            {
                var p = _parts[i];
                if (p.Delay > 0f)
                {
                    p.Delay -= dt;
                    continue;
                }
                p.T += dt;
                if (p.T >= p.Life)
                {
                    _parts.RemoveAt(i);
                    _spare.Push(p);
                    continue;
                }
                p.Vy += p.Gravity * dt;
                p.X += p.Vx * dt;
                p.Y += p.Vy * dt;
                p.Rot += p.Spin * dt;
            }
        }

        /// <summary>world: kamerayla birlikte kayanlar (kovalamaca bunları kendi çizer).</summary>
        protected void DrawParticles(bool world)
        {
            foreach (var p in _parts)
            {
                if (p.World != world || p.Delay > 0f) continue;
                float k = p.T / p.Life, s = p.R * Lerp(1f, p.Grow, k), a = p.Alpha * (1f - k * k);
                if (p.Star) D.Star(p.X, p.Y, p.R * MathF.Sin(k * MathF.PI), p.Color);
                else if (p.Square)
                {
                    D.Save();
                    D.Translate(p.X, p.Y);
                    D.Rotate(p.Rot);
                    D.Rect(-s, -s * 0.6f, s * 2f, s * 1.2f, MiniDraw.Fade(p.Color, a));
                    D.Restore();
                }
                else D.Disc(p.X, p.Y, s, MiniDraw.Fade(p.Color, a));
            }
        }

        // ------------------------------------------------------------------
        //  Ortak çizimler

        /// <summary>Yol gösteren el; parmağının ucu (x,y)'de.</summary>
        protected void Hand(float x, float y, bool press)
        {
            float s = press ? 0.9f : 1f;
            D.Img("UI/hand", x, y, 200f, 200f, 0f, 1f, 0.36f, 0.1f, s, s);
            if (press) D.Ring(x, y, 34f, 34f, 5f, C(White, 0.7f));
        }

        protected void Check(float x, float y, float s, float width) =>
            D.Zig(width, C(White), x - 11f * s, y, x - 3f * s, y + 9f * s, x + 12f * s, y - 9f * s);

        private float[] _gleamR;
        private static readonly float[] GleamRings = { 0f, 0.2f, 0.4f, 0.6f, 0.8f, 0.94f, 1f };

        /// <summary>Yuvarlak bir yüzün üstünden geçen ışık. radii: her yöndeki yarıçap (scale ile çarpılır), t: 0-1.</summary>
        protected void Gleam(float x, float y, float[] radii, float scale, float t, float alpha = 1f)
        {
            if (t <= 0f || t >= 1f) return;
            int n = radii.Length;
            float big = 0f;
            foreach (float r in radii) big = MathF.Max(big, r * scale);
            var c = D.Colors(n * GleamRings.Length);
            float band = Lerp(-1.5f, 1.5f, t);
            for (int k = 0; k < GleamRings.Length; k++)
            for (int i = 0; i < n; i++)
            {
                float a = i * Tau / n, r = radii[i] * scale * GleamRings[k] / big;
                float d = MathF.Abs(MathF.Cos(a) * r + MathF.Sin(a) * r * 0.42f - band) / 0.36f;
                float v = k == GleamRings.Length - 1 ? 0f : Clamp01(1f - d);
                c[k * n + i] = C(White, 0.85f * alpha * v);
            }
            D.Radial(x, y, scale, radii, GleamRings, c);
        }

        /// <summary>Tam daire için yarıçap tablosu.</summary>
        protected float[] Round
        {
            get
            {
                if (_gleamR != null) return _gleamR;
                _gleamR = new float[48];
                for (int i = 0; i < 48; i++) _gleamR[i] = 1f;
                return _gleamR;
            }
        }
    }

    /// <summary>Yumuşak rastgele leke dokusu (kir, toz): 0-1 arası değerler.</summary>
    public sealed class MiniNoise
    {
        private readonly float[] _v;
        private readonly int _n;
        private readonly float _cells;

        public MiniNoise(int cells, Random rng)
        {
            _cells = cells;
            _n = cells + 2;
            _v = new float[_n * _n];
            for (int i = 0; i < _v.Length; i++) _v[i] = (float)rng.NextDouble();
        }

        public float At(float u, float v) => 0.6f * Layer(u * _cells * 0.34f, v * _cells * 0.34f) + 0.4f * Layer(u * _cells, v * _cells);

        private float Layer(float x, float y)
        {
            int ix = Math.Max(0, Math.Min(_n - 2, (int)x)), iy = Math.Max(0, Math.Min(_n - 2, (int)y));
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            float a = _v[iy * _n + ix] + (_v[iy * _n + ix + 1] - _v[iy * _n + ix]) * fx;
            float b = _v[(iy + 1) * _n + ix] + (_v[(iy + 1) * _n + ix + 1] - _v[(iy + 1) * _n + ix]) * fx;
            return a + (b - a) * fy;
        }
    }
}
