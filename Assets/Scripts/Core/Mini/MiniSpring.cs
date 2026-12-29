using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Kopuk zemberek, dört adım. Aç: kapağı sola çevirerek sök. Çıkar: kopan iki parçayı dışarı çek. Sar: yeni yayı
    /// parmağını sağa doğru döndürerek mile sar, acele edersen fırlar. Kur: basılı tut, ibre yeşildeyken bırak.
    /// </summary>
    public sealed class MiniSpring : MiniPlateRepair
    {
        private const float DrumR = 304f, Coils = 4f;
        /// <summary>Sarma hızı (rad/sn): üstü tehlikeli.</summary>
        public const float SafeSpeed = 12f;

        public sealed class Shard : Item
        {
            internal float From, To; // sarmalın hangi parçası (0-1)
            internal bool Gone;
            internal float Vx, Vy, Rot;
        }

        public readonly List<Shard> Shards = new List<Shard>();
        /// <summary>Kapak ne kadar açıldı, yay ne kadar sarıldı, ne kadar kuruldu (0-1).</summary>
        public float Lid { get; private set; }
        public float Wound { get; private set; }
        public float Tension { get; private set; }
        public float ZoneFrom { get; private set; }
        public float ZoneTo { get; private set; }
        public int Rounds { get; private set; }
        public bool Ready => Stage != 3 || (_close >= 1f && _pause <= 0f);

        private float _lastA, _spin, _click, _lidFly, _close, _pause, _hot, _jump, _alarm;
        private bool _hold;

        public MiniSpring(int seed) : base(seed, "Aç", "Çıkar", "Sar", "Kur")
        {
            Fast = 19f;
            Hint = "Kopan zembereği çıkar, yenisini sar ve kur.";
            Status = "Kapağı sola doğru çevirerek aç.";
            float cut = Rand(0.44f, 0.56f);
            Shards.Add(new Shard { From = 0f, To = cut - 0.03f });
            Shards.Add(new Shard { From = cut + 0.03f, To = 1f });
            NewZone();
        }

        private void NewZone()
        {
            ZoneFrom = Rand(0.6f, 0.76f);
            ZoneTo = ZoneFrom + (Rounds == 0 ? 0.15f : 0.12f);
        }

        /// <summary>Kutunun ortasından a açısındaki dönüş noktası.</summary>
        public MiniVec TurnPos(float a) => At(MathF.Cos(a) * 200f, MathF.Sin(a) * 200f);
        /// <summary>Parçanın tutulacağı yer.</summary>
        public MiniVec ShardPos(Shard s)
        {
            float t = Lerp(s.From, s.To, 0.8f), a = t * Coils * Tau, r = Lerp(90f, 285f, t);
            return new MiniVec(s.X + MathF.Cos(a) * r * Ps, s.Y + MathF.Sin(a) * r * Ps);
        }

        protected override void Layout()
        {
            base.Layout();
            foreach (var s in Shards)
            {
                s.HomeX = 0f;
                s.HomeY = Py;
                if (s == Dragged || s.Gone) continue;
                s.X = 0f;
                s.Y = Py;
            }
        }

        protected override void Down(MiniVec p)
        {
            Press = true;
            Idle = 0f;
            _lastA = MathF.Atan2(p.Y - Py, p.X);
            if (Stage == 1)
            {
                float r = MiniVec.Dist(p.X, p.Y, 0f, Py) / Ps;
                if (r > DrumR + 60f) return;
                // Dıştan tutan dış parçayı, içten tutan iç parçayı çeker
                var s = Shards[r > 185f ? 1 : 0];
                if (s.Gone) s = Shards[r > 185f ? 0 : 1];
                if (!s.Gone) Grab(s, p);
            }
            else if (Stage == 3 && _close >= 1f && _pause <= 0f) _hold = true;
        }

        protected override void Move(MiniVec p, MiniVec d)
        {
            Idle = 0f;
            var s = Dragged as Shard;
            if (s != null)
            {
                s.X += d.X;
                s.Y += d.Y;
                if (MiniVec.Dist(s.X, s.Y, 0f, Py) < 190f * Ps) return;
                Dragged = null;
                s.Gone = true;
                s.Vx = s.X >= 0f ? 700f : -700f;
                s.Vy = -640f;
                Play(MiniSfx.Boing, 1.1f);
                Play(MiniSfx.Whoosh);
                Shake = 8f;
                Burst(s.X, s.Y, 14, 480f, 8f, 0x8FB4F0, White);
                if (Shards.Exists(q => !q.Gone))
                {
                    Status = "Biri çıktı! Öbür parçayı da çek.";
                    return;
                }
                Stage = 2;
                Hint = "Yeni yayı mile sar: acele etme, fırlar.";
                Status = "Parmağını sağa doğru daire çizerek döndür.";
                return;
            }
            if (Stage != 0 && Stage != 2) return;
            float a = MathF.Atan2(p.Y - Py, p.X), turn = Turn(_lastA, a);
            _lastA = a;
            if (MiniVec.Dist(p.X, p.Y, 0f, Py) < 36f * Ps) return;
            _spin += MathF.Abs(turn);
            _click += MathF.Abs(turn);
            if (_click > 0.32f)
            {
                _click %= 0.32f;
                Play(MiniSfx.Tick, 0.8f + (Stage == 0 ? Lid : Wound) * 0.8f, 0.5f);
            }
            if (Stage == 0)
            {
                Lid = Clamp01(Lid - turn / 4.4f);
                Status = turn > 0.02f ? "Ters yön: kapak sola dönünce açılır." : "Dönüyor, devam et…";
                if (Lid < 1f) return;
                Stage = 1;
                _lidFly = 0.001f;
                Play(MiniSfx.Thud);
                Play(MiniSfx.Whoosh);
                Hint = "Kopan parçaları kutudan çek, çıkar.";
                Status = "İşte kopmuş! Parçaları tutup dışarı çek.";
                return;
            }
            if (_jump > 0f) return;
            Wound = Clamp01(Wound + turn / (Coils * Tau * 0.95f));
            if (turn < -0.03f) Status = "Yay sağa doğru sarılır.";
            if (Wound < 1f) return;
            Stage = 3;
            Play(MiniSfx.Ding, 1.2f);
            Burst(0f, Py, 24, 520f, 10f, 0x8FB4F0, White);
            Hint = "Basılı tut, ibre yeşile girince bırak.";
            Status = "Sarıldı! Şimdi kararında kur.";
        }

        protected override void Up(MiniVec p)
        {
            Press = false;
            Dragged = null;
            if (_hold) Release();
            _hold = false;
        }

        private void Release()
        {
            if (Tension < 0.06f) return;
            if (Tension < ZoneFrom)
            {
                Status = "Az kurdun, yeşile kadar basılı tut.";
                return;
            }
            if (Tension > ZoneTo) return; // taşma Tick'te sayılır
            Rounds++;
            _pause = 0.7f;
            Play(MiniSfx.Star, 1f + 0.2f * Rounds);
            Burst(0f, Py, 20, 480f, 9f, 0x7CFFB0, White);
            Status = Rounds >= 2 ? "Tam kararında!" : "Güzel! Bir kere daha.";
        }

        protected override void Tick(float dt)
        {
            if (!Press) Idle += dt;
            foreach (var s in Shards)
            {
                if (!s.Gone)
                {
                    if (s == Dragged) continue;
                    s.X = Lerp(s.X, 0f, Rate(12f, dt));
                    s.Y = Lerp(s.Y, Py, Rate(12f, dt));
                    continue;
                }
                if (s.Y > Height) continue;
                s.Vy += 2700f * dt;
                s.X += s.Vx * dt;
                s.Y += s.Vy * dt;
                s.Rot += dt * 6f;
            }
            if (_lidFly > 0f) _lidFly = MathF.Min(1f, _lidFly + dt * 2.2f);
            _jump = MathF.Max(0f, _jump - dt * 1.8f);

            // Sarma hızı: ısı doluyorsa yay kaçmak üzere
            float speed = _spin / MathF.Max(0.001f, dt);
            _spin = 0f;
            if (Stage == 2)
            {
                _hot = Lerp(_hot, Press ? Clamp01(speed / SafeSpeed / 1.6f) : 0f, Rate(5f, dt));
                if (_hot > 0.64f)
                {
                    _alarm += dt;
                    Status = "Yavaş! Yay titriyor, kaçacak.";
                    if (_alarm > 0.45f)
                    {
                        _alarm = _hot = 0f;
                        _jump = 1f;
                        Errors++;
                        Wound = MathF.Max(0f, Wound - 0.28f);
                        Play(MiniSfx.Boing, 0.8f);
                        Wrong("Yay fırladı! Sakin sakin sar.");
                    }
                }
                else _alarm = MathF.Max(0f, _alarm - dt);
            }
            if (Ending(dt, "Zemberek tam kıvamında kuruldu.", "Yayı yavaş sar, ibre yeşildeyken bırak.")) return;
            if (Stage == 3) Load(dt);
            Progress = Stage == 0 ? 0.15f * Lid : Stage == 1 ? 0.18f + (Shards.Exists(s => s.Gone) ? 0.1f : 0f)
                : Stage == 2 ? 0.35f + 0.35f * Wound : 0.72f + 0.13f * Rounds;
        }

        private void Load(float dt)
        {
            _close = MathF.Min(1f, _close + dt * 2.6f);
            if (_pause > 0f)
            {
                _pause -= dt;
                if (_pause > 0f) return;
                if (Rounds >= 2)
                {
                    Win("Zemberek kuruldu, makine çalışıyor!");
                    return;
                }
                Tension = 0f;
                NewZone();
                return;
            }
            if (!_hold)
            {
                Tension = MathF.Max(0f, Tension - dt * 0.8f);
                return;
            }
            float old = Tension;
            Tension = MathF.Min(1f, Tension + dt * (Rounds == 0 ? 0.55f : 0.72f));
            if ((int)(old * 22f) != (int)(Tension * 22f)) Play(MiniSfx.Tick, 0.8f + Tension, 0.5f);
            if (Tension <= ZoneTo + 0.02f) return;
            _hold = false;
            Errors++;
            Tension = 0f;
            Play(MiniSfx.Boing, 0.8f);
            Wrong("Fazla kurdun, yay kaçtı! Yeşilde bırak.");
        }

        // ------------------------------------------------------------------

        private readonly List<MiniVec> _pts = new List<MiniVec>();

        /// <summary>Çelik yay: sarmalın a-b arası. squeeze: mile doğru toplanma.</summary>
        private void Coil(float x, float y, float from, float to, float r0, float r1, float turns, float rot, float width, float wave = 0f)
        {
            _pts.Clear();
            int n = Math.Max(8, (int)((to - from) * turns * 34f));
            for (int i = 0; i <= n; i++)
            {
                float t = Lerp(from, to, i / (float)n), a = t * turns * Tau + rot, r = Lerp(r0, r1, t) + MathF.Sin(a * 5f + Clock * 40f) * wave;
                _pts.Add(new MiniVec(x + MathF.Cos(a) * r * Ps, y + MathF.Sin(a) * r * Ps));
            }
            D.Stroke(_pts, false, width * 1.35f * Ps, C(0x16284F), true);
            D.Stroke(_pts, false, width * Ps, C(0x3E6FC4), true);
            D.Stroke(_pts, false, width * 0.3f * Ps, C(0xBFD6FF), true);
        }

        protected override void Draw()
        {
            DrawMat();
            D.Img("UI/shadow", 0f, Py + 30f, 860f * Ps, 860f * Ps, 0f, 0.8f);
            D.Img("Mini/sp_drum", 0f, Py + 5f * Ps, 760f * Ps, 770f * Ps);
            float turn = Stage >= 2 ? Wound * Coils * Tau + Tension * 3f : 0f;
            if (Stage < 2)
                foreach (var s in Shards)
                    if (!s.Gone && s != Dragged) DrawShard(s);
            if (Stage >= 2) DrawSpring(turn);
            float aw = 150f * Ps;
            D.Img("Mini/sp_arbor", 0f, Py, aw, aw, turn);
            if (Stage == 0 || _lidFly > 0f && _lidFly < 1f) DrawLid();
            if (Stage == 2) DrawSpeed();
            if (Stage >= 3) DrawGauge();
            if (Shine > 0f) Gleam(0f, Py, Round, 360f * Ps, Shine, 0.6f);
            DrawTray();
            DrawSteps();
            foreach (var s in Shards)
                if (s.Gone ? s.Y < Height : s == Dragged) DrawShard(s);
        }

        private void DrawShard(Shard s)
        {
            D.Save();
            D.Translate(s.X, s.Y);
            D.Rotate(s.Rot);
            Coil(0f, 0f, s.From, s.To, 90f, 285f, Coils, 0f, 17f);
            // Kopan uç kızarmış
            float t = s.From > 0.01f ? s.From : s.To, a = t * Coils * Tau, r = Lerp(90f, 285f, t) * Ps;
            D.Glow(MathF.Cos(a) * r, MathF.Sin(a) * r, 6f, 48f, C(0xFF4A3A, 0.4f + 0.4f * Pulse));
            D.Disc(MathF.Cos(a) * r, MathF.Sin(a) * r, 11f * Ps, C(0xFF8E5A));
            D.Restore();
        }

        /// <summary>Yeni yay: sarılan kısmı milin çevresinde, kalanı gevşek bir halka gibi kutunun kenarında.</summary>
        private void DrawSpring(float turn)
        {
            float w = Ease(Wound), jig = _hot > 0.62f || _jump > 0f ? 5f : 0f;
            float inner = Lerp(150f, 92f, w), outer = Lerp(286f, Lerp(272f, 190f, Tension), w);
            Coil(0f, Py, 0f, 1f, inner, outer + _jump * 26f, Lerp(1.15f, 5.2f, Wound), turn, Lerp(20f, 15f, w), jig);
            // Dış uç: kutunun duvarındaki kanca
            float a = Lerp(1.15f, 5.2f, Wound) * Tau + turn;
            var p = At(MathF.Cos(a) * outer, MathF.Sin(a) * outer);
            D.Disc(p.X, p.Y, 17f * Ps, C(0x7A5410));
            D.Disc(p.X, p.Y - 2f, 13f * Ps, C(GoldLight));
        }

        private void DrawLid()
        {
            float k = _lidFly > 0f ? Ease(_lidFly) : 0f, s = 1f + 0.03f * Lid + k * 0.25f, w = 620f * Ps;
            D.Save();
            D.Alpha *= 1f - k;
            D.Img("Mini/sp_lid", k * 480f, Py - k * 300f, w * 760f / 608f * s, w * 770f / 608f * s, -Lid * 4.4f - k * 1.2f);
            D.Restore();
            if (_lidFly > 0f) return;
            // Sola dönen ok
            float a0 = -0.6f - Clock * 1.1f % Tau;
            D.Arc(0f, Py, 236f * Ps, 16f, a0, a0 + 1.1f, C(0x1A120D, 0.55f), true);
            D.Arc(0f, Py, 236f * Ps, 9f, a0, a0 + 1.1f, C(White, 0.9f), true);
            var t = At(MathF.Cos(a0) * 236f, MathF.Sin(a0) * 236f);
            D.Save();
            D.Translate(t.X, t.Y);
            D.Rotate(a0);
            D.Poly(C(White, 0.95f), -24f, 6f, 24f, 6f, 0f, -30f);
            D.Restore();
        }

        private void DrawSpeed()
        {
            // Kutunun çevresinde ilerleme, altta hız
            D.Arc(0f, Py, 402f * Ps, 20f, -MathF.PI / 2f, -MathF.PI / 2f + Tau, C(Black, 0.35f));
            if (Wound > 0f) D.Arc(0f, Py, 402f * Ps, 14f, -MathF.PI / 2f, -MathF.PI / 2f + Tau * Wound, C(GreenLight), true);
        }

        private void DrawGauge()
        {
            float r = 402f * Ps, a0 = -MathF.PI * 1.25f, span = MathF.PI * 1.5f;
            D.Save();
            D.Alpha *= Ease(_close);
            D.Arc(0f, Py, r, 48f, a0, a0 + span, C(0x14181C));
            D.Arc(0f, Py, r, 34f, a0, a0 + span * ZoneFrom, C(0xE0A63A));
            D.Arc(0f, Py, r, 34f, a0 + span * ZoneFrom, a0 + span * ZoneTo, C(0x5AD080));
            D.Arc(0f, Py, r, 34f, a0 + span * ZoneTo, a0 + span, C(0xD8483E));
            float a = a0 + span * Tension;
            D.Save();
            D.Translate(0f, Py);
            D.Rotate(a);
            D.Poly(C(Black, 0.4f), 316f * Ps, -13f, 442f * Ps, 6f, 316f * Ps, 25f);
            D.Poly(C(White), 312f * Ps, -17f, 442f * Ps, 0f, 312f * Ps, 17f);
            D.Restore();
            for (int i = 0; i < 2; i++)
            {
                D.Disc(-24f + i * 48f, Py + 384f * Ps, 17f, C(0x1C4A35));
                if (i < Rounds) D.Disc(-24f + i * 48f, Py + 384f * Ps, 13f, C(0x7CFFB0));
            }
            D.Restore();
        }

        private void DrawTray()
        {
            float y = TrayY;
            D.Box(-480f, y - 118f, 960f, 250f, 40f, C(0x3A1C0D));
            D.Box(-480f, y - 126f, 960f, 250f, 40f, C(0x6B3A1E));
            D.Box(-452f, y - 100f, 904f, 198f, 26f, C(0x241812));
            if (Stage == 2)
            {
                D.Text("SARMA HIZI", 0f, y - 62f, 34, C(Soft, 0.8f), 0, false);
                D.Box(-400f, y - 22f, 800f, 62f, 31f, C(0x0E0A08));
                D.Box(-394f, y - 16f, 788f * 0.62f, 50f, 25f, C(Green, 0.45f));
                D.Box(-394f + 788f * 0.64f, y - 16f, 788f * 0.36f, 50f, 25f, C(Red, 0.55f));
                float x = -394f + 788f * Clamp01(_hot);
                D.Box(x - 13f, y - 36f, 26f, 90f, 13f, C(Black, 0.5f));
                D.Box(x - 10f, y - 38f, 20f, 90f, 10f, C(White));
                D.Text(_hot > 0.62f ? "ÇOK HIZLI" : "İYİ", 0f, y + 70f, 32, C(_hot > 0.62f ? 0xFF8E7A : GreenLight), 0, false);
                return;
            }
            string s = Stage == 0 ? "KAPAĞI SOLA ÇEVİR" : Stage == 1 ? "KOPAN YAYI ÇEK" : Stage == 3 ? "BASILI TUT" : "TAMAM";
            string t = Stage == 0 ? "kutunun içinde kopmuş bir yay var" : Stage == 1 ? "iki parça" : Stage == 3 ? "yeşilde bırak" : "zemberek yerinde";
            D.Text(s, 0f, y - 30f, 54, C(_hold ? GoldLight : Warm), 0, false);
            D.Text(t, 0f, y + 40f, 36, C(Muted), 0, false);
        }

        protected override void Over()
        {
            if (Press) return;
            if (Stage == 0 && (Lid < 0.05f || Idle > 1.5f))
            {
                var p = TurnPos(-Clock * 3f);
                Hand(p.X, p.Y, true);
            }
            else if (Stage == 1 && Idle > 1.2f)
            {
                var s = Shards.Find(q => !q.Gone);
                if (s == null) return;
                float m = Smooth((Clock % 1.5f - 0.3f) / 0.8f);
                var p = ShardPos(s);
                Hand(p.X + 60f * m, p.Y - 260f * m, true);
            }
            else if (Stage == 2 && Idle > 1f)
            {
                var p = TurnPos(Clock * 3.4f);
                Hand(p.X, p.Y, true);
            }
            else if (Stage == 3 && _close >= 1f && _pause <= 0f && Idle > 1f) Hand(0f, TrayY - 10f, Clock % 1.6f < 1.1f);
        }
    }
}
