using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Pilli saatin devresi, dört adım. Bul: akımın ışıkları yolda akar, yanık parçada kesilir; o parçaya dokun.
    /// Değiştir: aynı parçanın yenisini tepsiden tak. Lehimle: kopuk iki yolu havyayla çiz. Çalıştır: şalteri çek.
    /// </summary>
    public sealed class MiniCircuit : MiniPlateRepair
    {
        public sealed class Chip
        {
            public float X, Y;     // plaka birimi
            public int Kind;       // 0 kristal, 1 çip, 2 sığaç
            public int Order;      // akımın geçiş sırası
            internal bool Asked;
        }

        public sealed class Spare : Item
        {
            public int Kind;
        }

        private static readonly string[] Art = { "kristal", "cip", "sigac" };
        private static readonly string[] KindName = { "kristal", "çip", "sığaç" };
        private static readonly float[] Xs = { -240f, 0f, 240f }, Ys = { -130f, 110f };
        private const float SourceY = -340f, LampY = 318f, ChipW = 176f;

        public readonly List<Chip> Chips = new List<Chip>();      // akım sırasıyla
        public readonly List<Spare> Spares = new List<Spare>();
        public Chip Burnt { get; }
        /// <summary>Lehimlenen yol (0, 1) ve ne kadarı çizildi.</summary>
        public int Joint { get; private set; }
        public float Solder { get; private set; }
        public float Switch { get; private set; }

        private bool _iron, _pull;
        private float _fx, _fy, _fvx, _fvy, _frot = -99f, _badT, _live, _box, _grab, _smoke;
        private Chip _bad;
        private MiniVec _tip;

        public MiniCircuit(int seed) : base(seed, "Bul", "Değiştir", "Lehimle", "Çalıştır")
        {
            Hint = "Akımı izle, yanık parçayı bul ve değiştir.";
            Status = "Sarı akımı izle: hangi parçada kesiliyor?";
            var order = Route();
            for (int i = 0; i < 6; i++)
                Chips.Add(new Chip { X = Xs[order[i] % 3], Y = Ys[order[i] / 3], Order = i, Kind = i % 3 });
            // Türler karışsın (her türden ikişer tane)
            for (int i = 5; i > 0; i--)
            {
                int j = Rng.Next(i + 1);
                (Chips[i].Kind, Chips[j].Kind) = (Chips[j].Kind, Chips[i].Kind);
            }
            Burnt = Chips[1 + Rng.Next(5)];
            var kinds = new List<int> { 0, 1, 2 };
            Shuffle(kinds);
            for (int i = 0; i < 3; i++) Spares.Add(new Spare { Slot = i, Kind = kinds[i] });
        }

        /// <summary>Altı parçayı komşudan komşuya dolaşan rastgele yol: üst sıradan başlar, alt sırada biter.</summary>
        private List<int> Route()
        {
            while (true)
            {
                var path = new List<int> { Rng.Next(3) };
                while (path.Count < 6)
                {
                    int at = path[path.Count - 1];
                    var next = new List<int>();
                    for (int k = 0; k < 6; k++)
                        if (!path.Contains(k) && Math.Abs(k % 3 - at % 3) <= 1) next.Add(k);
                    if (next.Count == 0) break;
                    path.Add(next[Rng.Next(next.Count)]);
                }
                if (path.Count == 6 && path[5] >= 3) return path;
            }
        }

        public MiniVec ChipPos(Chip c) => At(c.X, c.Y);
        public MiniVec TrayPos(Spare s) => new MiniVec(SlotX(s.Slot), TrayY - 14f);
        public static float TipLift => 90f;
        public MiniVec SwitchPos(float v) => new MiniVec(Lerp(-300f, 300f, v), TrayY + 10f);

        /// <summary>k. yolun iki ucu: 0 pil ile ilk parça arası … 6 son parça ile lamba arası.</summary>
        private void Leg(int k, out MiniVec a, out MiniVec b)
        {
            a = k == 0 ? At(0f, SourceY) : ChipPos(Chips[k - 1]);
            b = k == 6 ? At(0f, LampY) : ChipPos(Chips[k]);
        }

        /// <summary>Kopuk yol: yanık parçaya giren ve ondan çıkan yolun parça kenarından ötesi. u: 0-1.</summary>
        public MiniVec SolderPoint(int joint, float u)
        {
            Leg(Burnt.Order + joint, out var a, out var b);
            float len = MiniVec.Dist(a, b), cut = MathF.Min(0.36f, 84f * Ps / len);
            float t = Lerp(cut, 1f - cut, u);
            return new MiniVec(Lerp(a.X, b.X, t), Lerp(a.Y, b.Y, t));
        }

        protected override void Layout()
        {
            base.Layout();
            foreach (var s in Spares)
            {
                Home(s);
                if (s == Dragged) continue;
                s.X = s.HomeX;
                s.Y = s.HomeY;
                s.Scale = s.HomeScale;
            }
        }

        private void Home(Spare s)
        {
            var p = s.Placed ? ChipPos(Burnt) : TrayPos(s);
            s.HomeX = p.X;
            s.HomeY = p.Y;
            s.HomeScale = s.Placed ? 1f : 1.05f / Ps;
        }

        protected override void Down(MiniVec p)
        {
            Press = true;
            Idle = 0f;
            if (Stage == 0)
            {
                Chip c = null;
                float best = 125f * Ps;
                foreach (var q in Chips)
                {
                    float d = MiniVec.Dist(p, ChipPos(q));
                    if (d >= best) continue;
                    best = d;
                    c = q;
                }
                if (c == null) return;
                if (c != Burnt)
                {
                    if (!c.Asked) Errors++;
                    c.Asked = true;
                    _bad = c;
                    _badT = 0.7f;
                    Wrong(c.Order < Burnt.Order ? "Bu sağlam, akım içinden geçiyor. İlerisine bak." : "Akım buraya hiç gelmiyor. Daha önce kesiliyor.");
                    return;
                }
                var o = ChipPos(c);
                _fx = o.X;
                _fy = o.Y;
                _fvx = o.X >= 0f ? 560f : -560f;
                _fvy = -820f;
                _frot = 0f;
                Stage = 1;
                Play(MiniSfx.Thud);
                Play(MiniSfx.Whoosh);
                Shake = 10f;
                Burst(o.X, o.Y, 22, 520f, 10f, 0x3A1C0A, 0xFF9A3C, 0x59626A);
                Hint = "Aynı parçanın yenisini boş yere tak.";
                Status = "Buldun, yanmış! Yerine yeni " + KindName[Burnt.Kind] + " tak.";
            }
            else if (Stage == 1)
            {
                if (p.Y <= TrayY - 150f) return;
                foreach (var s in Spares)
                    if (MathF.Abs(p.X - SlotX(s.Slot)) < 160f)
                    {
                        Grab(s, p);
                        return;
                    }
            }
            else if (Stage == 2)
            {
                _iron = true;
                _tip = new MiniVec(p.X, p.Y - TipLift);
            }
            else if (Stage == 3 && _box >= 1f && p.Y > TrayY - 170f)
            {
                _pull = true;
                _grab = SwitchPos(Switch).X - p.X;
                if (MathF.Abs(_grab) > 150f)
                {
                    _pull = false;
                    Status = "Kolu tut, sağa çek.";
                }
            }
        }

        protected override void Move(MiniVec p, MiniVec d)
        {
            Idle = 0f;
            if (Dragged != null) Carry(p, d);
            else if (Stage == 2 && _iron)
            {
                _tip = new MiniVec(p.X, p.Y - TipLift);
                Melt();
            }
            else if (Stage == 3 && _pull)
            {
                float v = Clamp01((p.X + _grab + 300f) / 600f);
                if (MathF.Abs(v - Switch) > 0.04f) Play(MiniSfx.Tick, 1f + v * 0.6f, 0.4f);
                Switch = v;
                if (v < 0.985f) return;
                Switch = 1f;
                _pull = false;
                Win("Devre çalıştı, saniyeler akıyor!");
            }
        }

        /// <summary>Havyanın ucu lehimin ucuna yakınsa yol dolar; ileriye atlanamaz.</summary>
        private void Melt()
        {
            if (Joint > 1) return;
            var a = SolderPoint(Joint, 0f);
            var b = SolderPoint(Joint, 1f);
            float dx = b.X - a.X, dy = b.Y - a.Y, len = MathF.Sqrt(dx * dx + dy * dy);
            float u = ((_tip.X - a.X) * dx + (_tip.Y - a.Y) * dy) / (len * len);
            float off = MathF.Abs((_tip.X - a.X) * dy - (_tip.Y - a.Y) * dx) / len;
            if (off > 58f || u < Solder - 70f / len)
            {
                Status = "Parlayan kopuk yolun üstünden git.";
                return;
            }
            if (u > Solder + 90f / len)
            {
                Status = "Atlama: yolu ucundan başlayarak çiz.";
                return;
            }
            if (u <= Solder) return;
            Solder = MathF.Min(1f, u);
            _smoke += 1f;
            if (_smoke > 4f)
            {
                _smoke = 0f;
                Play(MiniSfx.Spray, 1.4f, 0.25f);
                Burst(_tip.X, _tip.Y, 2, 260f, 6f, 0xFFD27A, 0xFFF6D8);
            }
            Status = "Güzel, yolun sonuna kadar.";
            if (Solder < 0.96f) return;
            Joint++;
            Solder = 0f;
            Play(MiniSfx.Ding, 1f + 0.15f * Joint);
            Twinkle(b.X, b.Y, 6, 50f);
            Status = "Tuttu! Bir kopuk yol daha var.";
            if (Joint < 2) return;
            Stage = 3;
            _iron = false;
            Hint = "Şalteri çek, devre çalışsın.";
            Status = "Lehim tamam. Şalteri sağa çek.";
        }

        protected override void Up(MiniVec p)
        {
            Press = _iron = _pull = false;
            var s = Drop() as Spare;
            if (s == null)
            {
                if (Stage == 3 && Switch < 1f) Switch = 0f;
                return;
            }
            Home(s);
            var o = ChipPos(Burnt);
            if (MiniVec.Dist(s.X, s.Y, o.X, o.Y) > 150f * Ps)
            {
                Status = "Parlayan boş yere bırak.";
                return;
            }
            if (s.Kind != Burnt.Kind)
            {
                Errors++;
                _bad = Burnt;
                _badT = 0.7f;
                Wrong("Bu " + KindName[s.Kind] + ", ayakları uymadı. Buradaki " + KindName[Burnt.Kind] + " idi.");
                return;
            }
            s.Placed = true;
            s.Pop = 1f;
            Home(s);
            Stage = 2;
            Play(MiniSfx.Thud);
            Play(MiniSfx.Ding, 1.1f);
            Burst(o.X, o.Y, 18, 460f, 9f, GoldLight, White);
            Hint = "Kopuk yolları havyayla lehimle.";
            Status = "Oturdu! Kopuk yolu ucundan çizerek lehimle.";
        }

        protected override void Tick(float dt)
        {
            if (!Press) Idle += dt;
            _badT -= dt;
            foreach (var s in Spares) Glide(s, dt);
            if (_frot > -90f && _fy < Height)
            {
                _fvy += 2900f * dt;
                _fx += _fvx * dt;
                _fy += _fvy * dt;
                _frot += dt * 8f;
            }
            if (Stage >= 3) _box = MathF.Min(1f, _box + dt * 3f);
            if (Stage >= 4) _live += dt;
            if (Ending(dt, "Devre pırıl pırıl, saat çalışıyor.", "Akımın nerede kesildiğine bak, önce ona dokun.")) return;
            Progress = Stage == 0 ? 0f : Stage == 1 ? 0.25f : Stage == 2 ? 0.45f + 0.2f * (Joint + Solder) : 0.88f + 0.1f * Switch;
        }

        // ------------------------------------------------------------------

        private void DrawChip(int kind, bool burnt, float x, float y, float s, float rot = 0f)
        {
            float w = ChipW * Ps * s;
            D.Img("Mini/" + (burnt ? "cb_" : "c_") + Art[kind], x, y, w, w, rot);
        }

        protected override void Draw()
        {
            DrawMat();
            DrawPlate("Mini/pcb");
            for (int k = 0; k < 7; k++) DrawLeg(k);
            DrawFlow();

            // Pil ucu ve lamba
            var s0 = At(0f, SourceY);
            float bw = 104f * Ps;
            D.Img("Mini/bat_new", s0.X, s0.Y, bw, bw);
            var lamp = At(0f, LampY);
            bool on = Stage >= 4;
            if (on) D.Glow(lamp.X, lamp.Y, 40f, 190f * Ps, C(0xFFE07A, 0.75f));
            D.Disc(lamp.X, lamp.Y + 4f, 47f * Ps, C(0x0A2A1C, 0.6f));
            D.Disc(lamp.X, lamp.Y, 46f * Ps, C(0xD9B25A));
            D.Disc(lamp.X, lamp.Y, 37f * Ps, C(on ? 0xFFE98A : 0x4A3A22));
            D.Disc(lamp.X - 11f * Ps, lamp.Y - 12f * Ps, 10f * Ps, C(White, on ? 0.95f : 0.3f));

            foreach (var c in Chips)
            {
                var p = ChipPos(c);
                if (c == Burnt && Stage >= 1)
                {
                    if (Stage > 1) continue;
                    float w = ChipW * Ps;
                    D.Glow(p.X, p.Y, w * 0.4f, w * 0.85f, C(GoldLight, 0.2f + 0.25f * Pulse));
                    D.Img("Mini/c_" + Art[c.Kind], p.X, p.Y, w, w, 0f, 0.55f, tint: C(0x04120B));
                    D.BoxLine(p.X - w / 2f, p.Y - w / 2f, w, w, 16f, 5f, C(_badT > 0f ? Red : GoldLight, 0.8f));
                    continue;
                }
                DrawChip(c.Kind, false, p.X, p.Y, 1f);
                if (_badT > 0f && _bad == c) D.Ring(p.X, p.Y, 104f * Ps, 104f * Ps, 10f, C(Red));
                else if (Stage == 0 && c.Asked) Check(p.X + 62f * Ps, p.Y - 62f * Ps, 1.4f, 9f);
            }
            foreach (var s in Spares)
                if (s.Placed) DrawChip(s.Kind, false, s.X, s.Y, s.Scale * PopScale(s));
            if (Shine > 0f) Gleam(0f, Py, Round, 476f * Ps, Shine, 0.5f);

            if (_box < 1f)
            {
                float dy = Ease(_box) * 330f;
                D.Save();
                D.Alpha *= Stage == 0 ? 0.55f : 1f;
                D.Img("Mini/tray3", 0f, TrayY + dy, 1000f, 280f);
                foreach (var s in Spares)
                    if (!s.Placed && s != Dragged) DrawChip(s.Kind, false, s.X, s.Y + dy, s.Scale);
                D.Restore();
                if (Stage == 2 && !_iron) D.Img("Mini/t_iron", -120f, TrayY - 110f, 250f, 250f);
            }
            if (_box > 0f) DrawSwitch(TrayY + (1f - Ease(_box)) * 330f);
            DrawSteps();
            if (_frot > -90f && _fy < Height) DrawChip(Burnt.Kind, true, _fx, _fy, 1.1f, _frot);
            var held = Dragged as Spare;
            if (held == null) return;
            float hw = ChipW * Ps * held.Scale * 1.05f;
            D.Shadow("Mini/c_" + Art[held.Kind], held.X, held.Y, hw, hw, 6f, 22f, 0.5f);
            DrawChip(held.Kind, false, held.X, held.Y, held.Scale * 1.05f);
        }

        private void DrawLeg(int k)
        {
            Leg(k, out var a, out var b);
            int joint = k - Burnt.Order;
            bool cut = (joint == 0 || joint == 1) && Stage >= 1 && joint >= Joint;
            D.Zig(22f * Ps, C(0x07291B, 0.7f), a.X, a.Y + 3f, b.X, b.Y + 3f);
            D.Zig(14f * Ps, C(cut ? 0x5A4A2A : 0xD9B25A), a.X, a.Y, b.X, b.Y);
            if (!cut) D.Zig(4f * Ps, C(0xFFF2C0, 0.7f), a.X, a.Y - 3f, b.X, b.Y - 3f);
            if (!cut || Stage != 2) return;
            var p = SolderPoint(joint, 0f);
            var q = SolderPoint(joint, 1f);
            bool now = joint == Joint;
            D.Zig(26f * Ps, C(0x04120B, 0.85f), p.X, p.Y, q.X, q.Y);
            if (!now) return;
            for (int i = 0; i < 9; i++)
            {
                var d = SolderPoint(joint, (i + 0.5f) / 9f);
                D.Disc(d.X, d.Y, 6f, C(0xFF9A3C, 0.4f + 0.5f * Pulse));
            }
            var e = SolderPoint(joint, Solder);
            if (Solder > 0f)
            {
                D.Zig(24f * Ps, C(0x7D8891), p.X, p.Y + 2f, e.X, e.Y + 2f);
                D.Zig(18f * Ps, C(0xE9EEF2), p.X, p.Y, e.X, e.Y);
            }
            D.Glow(e.X, e.Y, 8f, 52f, C(0xFFB04A, 0.5f + 0.4f * Pulse));
        }

        /// <summary>Akımın ışıkları: pilden çıkar, yanık parçada söner. Onarılınca lambaya kadar gider.</summary>
        private void DrawFlow()
        {
            if (Stage >= 1 && Stage < 4) return;
            int legs = Stage == 0 ? Burnt.Order + 1 : 7;
            float speed = Stage == 0 ? 1.55f : 5f;
            int waves = Stage == 0 ? 2 : 4;
            for (int w = 0; w < waves; w++)
            for (int i = 0; i < 5; i++)
            {
                float t = (Clock * speed + w * legs / (float)waves) % legs - i * 0.085f;
                if (t < 0f) continue;
                int k = Math.Min(legs - 1, (int)t);
                Leg(k, out var a, out var b);
                float u = t - k, x = Lerp(a.X, b.X, u), y = Lerp(a.Y, b.Y, u), al = 1f - i * 0.18f;
                if (i == 0) D.Glow(x, y, 6f, 46f * Ps, C(0xFFE07A, 0.8f));
                D.Disc(x, y, (13f - i * 1.6f) * Ps, C(0xFFF6C8, al));
            }
        }

        private void DrawSwitch(float y)
        {
            D.Box(-480f, y - 118f, 960f, 250f, 40f, C(0x3A1C0D));
            D.Box(-480f, y - 126f, 960f, 250f, 40f, C(0x6B3A1E));
            D.Box(-400f, y - 60f, 800f, 140f, 70f, C(0x14181C));
            D.Box(-394f, y - 54f, 788f * Switch + (Switch > 0f ? 0f : 0.1f), 128f, 64f, C(Green, Switch > 0.05f ? 0.8f : 0f));
            D.Text("KAPALI", -200f, y - 92f, 32, C(Soft, 0.7f), 0, false);
            D.Text("AÇIK", 260f, y - 92f, 32, C(Soft, 0.7f), 0, false);
            if (Switch < 0.3f)
                for (int i = 0; i < 3; i++)
                {
                    float x = -60f + i * 90f, a = 0.25f + 0.6f * Clamp01(1f - MathF.Abs(Clock * 1.6f % 1f * 4f - i - 0.6f));
                    D.Zig(12f, C(White, a), x, y - 16f, x + 26f, y + 10f, x, y + 36f);
                }
            float kx = Lerp(-300f, 300f, Switch);
            D.Disc(kx, y + 18f, 88f, C(Black, 0.4f));
            D.Disc(kx, y + 10f, 86f, C(0x7A5410));
            D.Disc(kx, y + 6f, 82f, C(GoldLight));
            D.Disc(kx - 18f, y - 14f, 30f, C(0xFFF6D8, 0.6f));
            for (int i = -1; i <= 1; i++) D.Rect(kx - 5f + i * 24f, y - 24f, 10f, 62f, C(0x7A5410, 0.7f));
        }

        protected override void Over()
        {
            if (Stage == 2 && _iron) D.Img("Mini/t_iron", _tip.X, _tip.Y, 430f, 430f, 0f, 1f, 0.047f, 0.047f);
            if (Press) return;
            if (Stage == 2 && Idle > 1.2f)
            {
                var p = SolderPoint(Math.Min(1, Joint), Clock * 0.6f % 1f);
                Hand(p.X, p.Y, true);
            }
            else if (Stage == 3 && _box >= 1f && Idle > 1f)
            {
                var p = SwitchPos(Smooth(Clock * 0.7f % 1f));
                Hand(p.X, p.Y, true);
            }
        }
    }
}
