using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Adım adım tezgâh oyunlarının ortak tabanı (pil, devre, zemberek, saat toplama, söküm): üstte adım çubuğu, ortada iş,
    /// altta tepsi. Tepsideki parçalar parmağın biraz üstünde taşınır, yerine bırakılınca oturur.
    /// </summary>
    public abstract class MiniBench : MiniPlay
    {
        /// <summary>Tepsiden yerine sürüklenen parça.</summary>
        public class Item
        {
            public int Slot;
            public float X, Y;
            public bool Placed;
            internal float HomeX, HomeY, HomeScale = 1f, Scale = 1f, Pop;
        }

        /// <summary>Kaçıncı adım; adım sayısına eşitse iş bitti.</summary>
        public int Stage { get; protected set; }
        public int Errors { get; protected set; }
        public override bool Clean => Errors == 0;

        protected readonly string[] Steps;
        protected Item Dragged;
        protected bool Press;
        protected float Idle = 9f, End, Shine = -1f;
        private float _offX, _offY;

        protected MiniBench(int seed, params string[] steps) : base(seed)
        {
            Steps = steps;
        }

        protected float Pulse => 0.5f + 0.5f * MathF.Sin(Clock * 7f);

        protected void Grab(Item q, MiniVec p)
        {
            Dragged = q;
            _offX = q.X - p.X;
            _offY = q.Y - p.Y;
            Play(MiniSfx.Tick, 1.1f);
        }

        /// <summary>Parça parmağın biraz üstüne kayar, altında kalmaz.</summary>
        protected void Carry(MiniVec p, MiniVec d, float lift = -54f)
        {
            float e = MathF.Min(1f, MathF.Sqrt(d.X * d.X + d.Y * d.Y) / 160f);
            _offX = Lerp(_offX, 0f, e);
            _offY = Lerp(_offY, lift, e);
            Dragged.X = p.X + _offX;
            Dragged.Y = p.Y + _offY;
        }

        protected Item Drop()
        {
            var q = Dragged;
            Dragged = null;
            return q;
        }

        protected void Glide(Item q, float dt)
        {
            float e = Rate(17f, dt);
            q.Pop = MathF.Max(0f, q.Pop - dt * 3.6f);
            if (q != Dragged)
            {
                q.X = Lerp(q.X, q.HomeX, e);
                q.Y = Lerp(q.Y, q.HomeY, e);
            }
            q.Scale = Lerp(q.Scale, q == Dragged ? 1f : q.HomeScale, e);
        }

        protected static float PopScale(Item q) => 1f + 0.12f * MathF.Sin(q.Pop * MathF.PI);

        protected void DrawMat()
        {
            float topH = Height - 306f;
            D.Img("Minigame/strap_mat", 0f, -Height / 2f + topH / 2f + 4f, 1000f, topH);
        }

        protected void DrawSteps()
        {
            int n = Steps.Length;
            float pitch = 984f / n, w = pitch - 16f, y = -Height / 2f + 48f;
            for (int i = 0; i < n; i++)
            {
                float x = (i - (n - 1) / 2f) * pitch, dx = x - w / 2f + 37f;
                bool on = Stage == i, ok = Stage > i;
                D.Box(x - w / 2f, y - 33f, w, 70f, 35f, C(Black, 0.4f));
                D.Box(x - w / 2f, y - 36f, w, 70f, 35f, C(on ? GoldLight : ok ? Green : 0x3B332C));
                if (n > 4)
                {
                    D.Text(Steps[i], x, y, 32, C(on ? OnGold : ok ? White : Muted), 0, false, w - 18f);
                    continue;
                }
                D.Disc(dx, y - 1f, 25f, on ? C(OnGold) : C(Black, 0.3f));
                if (ok) Check(dx, y - 1f, 1f, 7f);
                else D.Text((i + 1).ToString(), dx, y, 34, C(on ? GoldLight : Muted), 0, false);
                D.Text(Steps[i], x + 28f, y, 36, C(on ? OnGold : ok ? White : Muted), 0, false, w - 78f);
            }
        }

        /// <summary>Küçük yazılı etiket.</summary>
        protected void Tag(string s, float x, float y, float w, int bg, int fg = White, int size = 34)
        {
            D.Box(x - w / 2f, y - 26f, w, 58f, 18f, C(Black, 0.45f));
            D.Box(x - w / 2f, y - 30f, w, 58f, 18f, C(bg));
            D.Text(s, x, y - 1f, size, C(fg), 0, false, w - 20f);
        }
    }

    /// <summary>Makinenin yuvarlak plakası üstünde oynanan tamirler: plaka birimi 960x970 çizimin pikselidir, ortası (0,0).</summary>
    public abstract class MiniPlateRepair : MiniBench
    {
        protected float Ps = 0.9f, Py, TrayY;

        protected MiniPlateRepair(int seed, params string[] steps) : base(seed, steps)
        {
            Limit = 60f;
            Fast = 20f;
            Slow = 48f;
        }

        protected override void Layout()
        {
            TrayY = Height / 2f - 146f;
            float top = Height - 306f - 96f;
            Ps = MathF.Min(1.03f, top / 972f);
            Py = -Height / 2f + 96f + top / 2f;
        }

        protected MiniVec At(float x, float y) => new MiniVec(x * Ps, Py + y * Ps);
        protected static float SlotX(int i) => (i - 1) * 324f;

        protected void DrawPlate(string art)
        {
            D.Img("UI/shadow", 0f, Py + 26f, 1010f * Ps, 1010f * Ps, 0f, 0.75f);
            D.Img(art, 0f, Py + 5f * Ps, 960f * Ps, 970f * Ps);
        }

        /// <summary>İş bitti: ışık geçer, sonra puan verilir.</summary>
        protected void Win(string status)
        {
            Stage = Steps.Length;
            Shine = 0f;
            Play(MiniSfx.Ding, 1.4f);
            Play(MiniSfx.Fanfare, 1f, 0.6f);
            Burst(0f, Py, 34, 640f, 11f, GoldLight, White);
            Twinkle(0f, Py, 18, 330f);
            Status = status;
            Progress = 1f;
        }

        protected bool Ending(float dt, string clean, string sloppy)
        {
            if (Stage < Steps.Length) return false;
            End += dt;
            Shine += dt * 1.2f;
            if (Chance(dt * 5f)) Play(MiniSfx.Tick, 1.2f);
            if (End > 1.15f) Finish(TimeScore(Fast, Slow) - Errors * 0.08f, Errors > 0 ? sloppy : clean);
            return true;
        }
    }
}
