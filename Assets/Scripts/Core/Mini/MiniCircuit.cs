using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Pilli saatin devresi. Kapağı açılmış büyük bir saat: üstte ölü ekran, lamba ve zil; altta devre kartı ve pil. Sök: tüten
    /// yanık parçaları cımbızla çek. Bağla: pilden yukarı tek bir yol çıkar; sıradaki karo parlar, dokundukça döner, doğru
    /// oturunca kilitlenir ve akım ilerler. Lehimle: parlayan ekleri havyayla tuttur; saat canlanır.
    /// </summary>
    public sealed class MiniCircuit : MiniPlateRepair
    {
        public const int Cols = 4, Rows = 4;
        private const int N = 1, E = 2, S = 4, W = 8; // yönler: üst, sağ, alt, sol
        private const float Cell = 172f, BoardY = 138f; // birim: saat çiziminin pikseli, ortası (0,0)

        public sealed class Tile
        {
            public int Col, Row;
            /// <summary>Yolun açıldığı yanlar (1 üst, 2 sağ, 4 alt, 8 sol); 0: döndürülmeyen yer.</summary>
            public int Mask;
            /// <summary>Doğru duruşu (yalnız akım yolundakilerde).</summary>
            public int Goal;
            public int Part = -1;       // döndürülmeyen yerde duran parça
            public bool Burnt;          // üstünde yanık parça var
            internal float Turn, Lit, Pop, Smoke, Loose;
            internal int Depth = -1;
            internal bool Was;
        }

        public sealed class Joint
        {
            public float X, Y;          // birim
            public float Heat;          // 0-1
            public bool Done => Heat >= 1f;
        }

        private static readonly string[] Art = { "kristal", "cip", "sigac" };

        public readonly Tile[] Tiles = new Tile[Cols * Rows];
        public readonly List<Joint> Joints = new List<Joint>();
        /// <summary>Akımın yolu, pilden yukarı sırayla. Son karonun üst ucu ekranı, lambayı ve zili besler.</summary>
        public readonly List<Tile> Road = new List<Tile>();
        public readonly int Source;
        private readonly bool _digital;
        private readonly float[] _reach = new float[3];
        private float _feed, _wait;

        private Tile _pulled;
        private float _px, _py, _strain;
        private bool _free, _iron, _full;
        private MiniVec _tip;
        private float _fx, _fy = 9999f, _fvx, _fvy, _frot;
        private int _fkind;
        private float _live, _hum;

        /// <summary>digital: ekran rakamlı; değilse küçük kadranlı (akrep-yelkovan motoru).</summary>
        public MiniCircuit(int seed, bool digital = true) : base(seed, "Sök", "Bağla", "Lehimle")
        {
            _digital = digital;
            Limit = 110f;
            Fast = 28f;
            Slow = 80f;
            Hint = "Tüten yanık parçaları cımbızla çekip çıkar.";
            Status = "Saat ölmüş. Yanık parçaya bas ve çek.";
            Source = Rng.Next(Cols);
            for (int i = 0; i < Tiles.Length; i++) Tiles[i] = new Tile { Col = i % Cols, Row = i / Cols };
            Lay();

            // Yol dışındaki yerler döndürülmez: birkaçında sağlam parça durur
            var rest = new List<Tile>();
            foreach (var t in Tiles) if (t.Goal == 0) rest.Add(t);
            Shuffle(rest);
            int part = Rng.Next(3);
            for (int i = 0; i < rest.Count && i < 6; i++) rest[i].Part = part++ % 3;
            // İki karo yerinde başlar, ötekiler bir ya da iki dokunuş ister
            var mixed = new List<Tile>(Road);
            Shuffle(mixed);
            for (int i = 0; i < mixed.Count; i++)
            {
                var t = mixed[i];
                t.Mask = i < 2 ? t.Goal : Spin(t.Goal, t.Goal == (N | S) || t.Goal == (E | W) ? 1 : 2 + Rng.Next(2));
            }
            // Yanık parçalar birbirinden uzak iki karoda
            int first = Rng.Next(Road.Count / 2);
            foreach (int i in new[] { first, first + Road.Count / 2 })
            {
                Road[i].Burnt = true;
                Road[i].Part = Rng.Next(3);
            }
            // Lehim yerleri: yolun başında, ortasında ve sonunda üç ek
            foreach (int i in new[] { 0, Road.Count / 2 - 1, Road.Count - 2 })
            {
                Tile a = Road[i], b = Road[i + 1];
                Joints.Add(new Joint { X = (CenterX(a.Col) + CenterX(b.Col)) / 2f, Y = (CenterY(a.Row) + CenterY(b.Row)) / 2f });
            }
            Flow();
        }

        // ------------------------------------------------------------------
        //  Kart

        private static float CenterX(int col) => (col - (Cols - 1) / 2f) * Cell;
        private static float CenterY(int row) => BoardY + (row - (Rows - 1) / 2f) * Cell;

        private static int Spin(int mask, int quarters)
        {
            for (int i = 0; i < quarters; i++) mask = ((mask << 1) | (mask >> 3)) & 15;
            return mask;
        }

        private Tile Slot(int col, int row) => col < 0 || row < 0 || col >= Cols || row >= Rows ? null : Tiles[row * Cols + col];

        private static void Side(int side, out int dx, out int dy)
        {
            dx = side == E ? 1 : side == W ? -1 : 0;
            dy = side == S ? 1 : side == N ? -1 : 0;
        }

        /// <summary>Pilden en üst sıraya giden kıvrımlı tek yol: 6-8 karo, kendine hiç değmez.</summary>
        private void Lay()
        {
            var sides = new List<int> { N, E, W, S };
            while (true)
            {
                Road.Clear();
                foreach (var t in Tiles) t.Goal = 0;
                var at = Slot(Source, Rows - 1);
                Road.Add(at);
                int into = S;
                while (at != null)
                {
                    if (at.Row == 0 && Road.Count >= 6)
                    {
                        at.Goal = into | N;
                        return;
                    }
                    Tile next = null;
                    Shuffle(sides);
                    foreach (int s in sides)
                    {
                        Side(s, out int dx, out int dy);
                        var n = Slot(at.Col + dx, at.Row + dy);
                        if (n == null || Road.Contains(n)) continue;
                        int touch = 0;
                        foreach (var r in Road) if (Math.Abs(r.Col - n.Col) + Math.Abs(r.Row - n.Row) == 1) touch++;
                        if (touch != 1) continue;
                        at.Goal = into | s;
                        into = Spin(s, 2);
                        next = n;
                        break;
                    }
                    if (next == null || Road.Count == 8) break;
                    Road.Add(at = next);
                }
            }
        }

        /// <summary>Akım nereye kadar gidiyor? Pilden başlayıp karşılıklı açılan yollardan yayılır.</summary>
        private void Flow()
        {
            foreach (var t in Tiles) t.Depth = -1;
            var queue = new Queue<Tile>();
            var first = Slot(Source, Rows - 1);
            if (!first.Burnt && (first.Mask & S) != 0)
            {
                first.Depth = 0;
                queue.Enqueue(first);
            }
            while (queue.Count > 0)
            {
                var t = queue.Dequeue();
                for (int s = 1; s <= 8; s <<= 1)
                {
                    if ((t.Mask & s) == 0) continue;
                    Side(s, out int dx, out int dy);
                    var n = Slot(t.Col + dx, t.Row + dy);
                    if (n == null || n.Burnt || n.Depth >= 0 || (n.Mask & Spin(s, 2)) == 0) continue;
                    n.Depth = t.Depth + 1;
                    queue.Enqueue(n);
                }
            }
            var last = Road[Road.Count - 1];
            _full = last.Depth >= 0 && last.Mask == last.Goal;
        }

        private static bool Right(Tile t) => t.Depth >= 0 && t.Mask == t.Goal;

        /// <summary>Sıradaki karo: akımın takıldığı ilk yer. Bağlantı tamsa null.</summary>
        public Tile Next => Road.Find(t => !Right(t));

        public MiniVec TilePos(Tile t) => At(CenterX(t.Col), CenterY(t.Row));
        public MiniVec JointPos(Joint j) => At(j.X, j.Y);

        protected override void Layout()
        {
            float room = Height - 96f;
            Ps = MathF.Min(1.02f, room / 1290f);
            Py = -Height / 2f + 96f + room / 2f;
            TrayY = Height / 2f;
        }

        // ------------------------------------------------------------------
        //  Dokunma

        private Tile Under(MiniVec p)
        {
            foreach (var t in Tiles)
            {
                var c = TilePos(t);
                if (MathF.Abs(p.X - c.X) <= Cell * Ps / 2f && MathF.Abs(p.Y - c.Y) <= Cell * Ps / 2f) return t;
            }
            return null;
        }

        protected override void Down(MiniVec p)
        {
            Press = true;
            Idle = 0f;
            _tip = p;
            var t = Under(p);
            if (Stage == 0)
            {
                // Parmak yanına değse de en yakın yanık parça tutulur
                foreach (var o in Tiles)
                    if (o.Burnt && MiniVec.Dist(p, TilePos(o)) < Cell * 0.95f * Ps && (t == null || !t.Burnt)) t = o;
                if (t == null) return;
                if (t.Burnt)
                {
                    _pulled = t;
                    _free = false;
                    _strain = t.Loose;
                    var c = TilePos(t);
                    _px = c.X;
                    _py = c.Y;
                    Play(MiniSfx.Tick, 0.9f);
                    return;
                }
                t.Pop = 1f;
                Play(MiniSfx.Tick, 0.7f, 0.4f);
                Status = "Orası sağlam. Dumanı tüten parçayı çek.";
            }
            else if (Stage == 1)
            {
                if (t == null) return;
                t.Pop = 1f;
                if (t.Mask == 0 || Right(t))
                {
                    Play(MiniSfx.Tick, 0.7f, 0.4f);
                    Status = t.Mask == 0 ? "Burası sabit. Parlayan karoya dokun." : "Orası tamam. Parlayan karoya geç.";
                    return;
                }
                t.Mask = Spin(t.Mask, 1);
                t.Turn += 1f;
                _wait = 0f;
                Play(MiniSfx.Tick, 1.25f, 0.9f);
                Flow();
                if (!Right(t)) return;
                Play(MiniSfx.Pop, 0.9f + 0.08f * t.Depth, 0.6f);
                var c = TilePos(t);
                Twinkle(c.X, c.Y, 5, 60f * Ps);
                Status = _full ? "Akım yukarı ulaştı!" : "Klik! Akım ilerliyor, sıradaki karo.";
            }
            else if (Stage == 2) _iron = true;
        }

        /// <summary>Yolun baştan kaçı bağlandı.</summary>
        private int Reached
        {
            get
            {
                int n = 0;
                while (n < Road.Count && Right(Road[n])) n++;
                return n;
            }
        }

        protected override void Move(MiniVec p, MiniVec d)
        {
            Idle = 0f;
            _tip = p;
            if (_pulled == null) return;
            var c = TilePos(_pulled);
            float dx = p.X - c.X, dy = p.Y - c.Y, len = MathF.Sqrt(dx * dx + dy * dy), snap = 80f * Ps;
            if (!_free)
            {
                // Lehim bırakana kadar parça direnir
                _strain = MathF.Max(_pulled.Loose, Clamp01(_pulled.Loose + len / snap));
                _px = c.X + dx * 0.22f;
                _py = c.Y + dy * 0.22f;
                if (Chance(0.25f)) Play(MiniSfx.Tick, 0.6f + _strain * 0.5f, 0.3f);
                if (_strain < 1f) return;
                Pop();
            }
            _px = p.X;
            _py = p.Y;
        }

        /// <summary>Lehim bıraktı, parça elde.</summary>
        private void Pop()
        {
            var c = TilePos(_pulled);
            _free = true;
            _pulled.Burnt = false;
            _pulled.Pop = 1f;
            Shake = 8f;
            Play(MiniSfx.Pop, 0.8f);
            Play(MiniSfx.Thud, 1.1f, 0.5f);
            Burst(c.X, c.Y, 16, 480f, 8f, 0xFF9A3C, 0xFFE9A6, 0x59626A);
            Puff(c.X, c.Y, 7);
        }

        protected override void Up(MiniVec p)
        {
            Press = _iron = false;
            if (_pulled == null) return;
            var t = _pulled;
            if (!_free)
            {
                // Çekemeyen dokuna dokuna da gevşetir
                t.Loose = MathF.Max(_strain, t.Loose) + 0.4f;
                if (t.Loose < 1f)
                {
                    _pulled = null;
                    Status = "Gevşedi! Bir daha çek.";
                    return;
                }
                Pop();
            }
            _pulled = null;
            _fx = _px;
            _fy = _py;
            _fvx = _px >= 0f ? 420f : -420f;
            _fvy = -520f;
            _frot = 0f;
            _fkind = t.Part;
            t.Part = -1;
            Play(MiniSfx.Whoosh, 1.1f, 0.5f);
            foreach (var o in Tiles)
                if (o.Burnt)
                {
                    Status = "Çıktı! Bir yanık parça daha var.";
                    return;
                }
            Stage = 1;
            Idle = 0f;
            Flow();
            Play(MiniSfx.Ding, 1.1f);
            Hint = "Parlayan karoya dokun, dönsün: akım pilden yukarı ulaşsın.";
            Status = "Yolu pilden başlayarak bağla.";
        }

        // ------------------------------------------------------------------

        protected override void Tick(float dt)
        {
            if (!Press) Idle += dt;
            _hum += dt;
            _wait += dt;
            foreach (var t in Tiles)
            {
                t.Turn = MathF.Max(0f, t.Turn - dt * (5.5f + t.Turn * 3f));
                t.Pop = MathF.Max(0f, t.Pop - dt * 4f);
                // Akım komşudan komşuya yayılır
                bool ready = t.Depth == 0;
                if (t.Depth > 0)
                    foreach (var o in Tiles) ready |= o.Depth == t.Depth - 1 && o.Lit > 0.55f && Math.Abs(o.Col - t.Col) + Math.Abs(o.Row - t.Row) == 1;
                bool on = Stage >= 1 && t.Depth >= 0 && ready && t.Turn < 0.4f;
                t.Lit = Approach(t.Lit, on ? 1f : 0f, dt * (on ? 9f : 6f));
                if (on && t.Lit > 0.5f)
                {
                    if (!t.Was && Stage == 1) Play(MiniSfx.Ding, 0.8f + 0.07f * t.Depth, 0.28f);
                    t.Was = true;
                }
                else if (!on) t.Was = false;
                if (!t.Burnt) continue;
                t.Smoke -= dt;
                if (t.Smoke > 0f) continue;
                t.Smoke = Rand(0.1f, 0.2f);
                var c = t == _pulled ? new MiniVec(_px, _py) : TilePos(t);
                Puff(c.X, c.Y - 10f * Ps, 1);
                if (Chance(0.16f)) Burst(c.X + Rand(-30f, 30f), c.Y, 3, 300f, 5f, 0xFFE07A, 0xFF9A3C);
            }
            // Akım besleme yolundan önce lambaya, sonra ekrana ve zile varır
            _feed = Approach(_feed, _full && Road[Road.Count - 1].Lit > 0.9f ? 1f : 0f, dt * 5f);
            for (int i = 0; i < 3; i++)
            {
                bool on = (i == 0 ? _feed : _reach[i - 1]) >= 0.9f;
                if (on && _reach[i] <= 0f)
                {
                    Play(MiniSfx.Star, 0.9f + 0.15f * i, 0.8f);
                    var e = At(EndX(i), -360f);
                    Twinkle(e.X, e.Y, 7, 70f * Ps);
                }
                _reach[i] = Approach(_reach[i], on ? 1f : 0f, dt * 5f);
            }

            if (_fy < Height)
            {
                _fvy += 2900f * dt;
                _fx += _fvx * dt;
                _fy += _fvy * dt;
                _frot += dt * 9f;
            }

            if (Stage == 1 && _reach[2] >= 1f)
            {
                Stage = 2;
                Idle = 0f;
                Play(MiniSfx.Fanfare, 1.2f, 0.4f);
                Hint = "Parlayan ekleri havyayla tuttur.";
                Status = "Bağlandı! Ekleri lehimle ki kopmasın.";
            }
            if (Stage == 2) Weld(dt);
            if (Stage >= 3) _live += dt;
            int plucked = 2;
            foreach (var t in Tiles) if (t.Burnt) plucked--;
            float heat = 0f;
            foreach (var j in Joints) heat += j.Heat;
            if (Stage < 3) Progress = Stage == 0 ? 0.1f * plucked : Stage == 1 ? 0.2f + 0.5f * Reached / Road.Count : 0.72f + 0.26f * heat / Joints.Count;
            else if (_live > 2f) Finish(TimeScore(Fast, Slow), "Saat cin gibi, tıkır tıkır çalışıyor.");
            else if (_live > 0.55f && _live - dt <= 0.55f) Play(MiniSfx.Ding, 1.9f, 0.9f);
            else if (_live > 0.75f && _live - dt <= 0.75f) Play(MiniSfx.Ding, 1.9f, 0.9f);
        }

        /// <summary>Havya ucunun altındaki ek ısınır, lehim erir ve tutar.</summary>
        private void Weld(float dt)
        {
            int done = 0;
            foreach (var j in Joints)
            {
                if (j.Done) { done++; continue; }
                var c = JointPos(j);
                if (!_iron || MiniVec.Dist(_tip, c) > 115f * Ps) continue;
                j.Heat = MathF.Min(1f, j.Heat + dt / 0.4f);
                if (Chance(dt * 26f)) Burst(c.X, c.Y, 2, 330f, 5f, 0xFFD27A, 0xFFF6D8);
                if (Chance(dt * 9f)) Puff(c.X, c.Y, 1);
                if (Chance(dt * 12f)) Play(MiniSfx.Spray, 1.5f, 0.2f);
                if (!j.Done) continue;
                done++;
                Play(MiniSfx.Ding, 0.95f + 0.12f * done);
                Twinkle(c.X, c.Y, 6, 44f * Ps);
                Status = done < Joints.Count ? "Tuttu! " + (Joints.Count - done) + " ek kaldı." : "Tamam!";
            }
            if (done < Joints.Count) return;
            _iron = false;
            Win("Saat canlandı!");
            Shake = 12f;
        }

        private void Puff(float x, float y, int n)
        {
            for (int i = 0; i < n; i++)
            {
                var q = Part(x + Rand(-24f, 24f) * Ps, y, Rand(-26f, 26f), Rand(-150f, -80f), C(Chance(0.5f) ? 0x8A9199 : 0x5C636B), Rand(13f, 22f) * Ps, Rand(0.7f, 1.2f), -30f);
                q.Grow = 2.4f;
                q.Alpha = 0.42f;
            }
        }

        // ------------------------------------------------------------------
        //  Çizim

        private float EndX(int i) => i == 0 ? -274f : i == 1 ? 0f : 274f;

        protected override void Draw()
        {
            D.Img("Mini/ct_desk", 0f, 0f, 1020f, MathF.Max(Height, 1700f));
            D.Glow(0f, Py, 260f, 900f, C(0xFFD9A0, 0.3f));
            D.Rect(-510f, -Height / 2f, 1020f, 260f, C(Black, 0.45f), C(Black, 0f));
            D.Rect(-510f, Height / 2f - 260f, 1020f, 260f, C(Black, 0f), C(Black, 0.5f));
            // Kayış saatin altından geçer
            float sw = 600f * Ps;
            D.Rect(-sw / 2f - 8f, -Height / 2f, sw + 16f, Height, C(Black, 0.35f));
            D.Rect(-sw / 2f, -Height / 2f, sw, Height, C(0x23282E));
            D.Rect(-sw / 2f, -Height / 2f, sw * 0.06f, Height, C(0x3A424B));
            D.Rect(sw / 2f - sw * 0.06f, -Height / 2f, sw * 0.06f, Height, C(0x14181C));
            for (float y = -Height / 2f + 24f; y < Height / 2f; y += 58f) D.Rect(-sw * 0.36f, y, sw * 0.72f, 14f, C(0x14181C));

            D.Save();
            D.Translate(0f, Py);
            D.Scale(Ps, Ps);
            D.Img("Mini/ct_watch", 0f, 0f, 1000f, 1300f);
            DrawWindow();
            DrawFeeds();
            foreach (var t in Tiles) if (t.Turn <= 0.01f) DrawTile(t);
            foreach (var t in Tiles) if (t.Turn > 0.01f) DrawTile(t);
            if (Stage == 1) DrawNext();
            if (Stage >= 2) foreach (var j in Joints) DrawJoint(j);
            foreach (var t in Tiles) if (t.Burnt && t != _pulled) DrawBurnt(t);
            D.Restore();
            if (Shine > 0f || Stage >= 3)
            {
                Shine = _live * 1.3f;
                Gleam(0f, Py, Round, 400f * Ps, Shine, 0.35f);
            }
            DrawSteps();
            if (_fy < Height) Chip(_fkind, true, _fx, _fy, Ps * 1.05f, _frot);
            if (_pulled == null) return;
            // Çekilen parça ve onu tutan lehim telleri
            var c = TilePos(_pulled);
            if (!_free)
            {
                float a = 1f - _strain * 0.5f;
                for (int i = -1; i <= 1; i += 2)
                    D.Zig((12f - 8f * _strain) * Ps, C(0xC9D1D8, a), c.X + i * 46f * Ps, c.Y + 20f * Ps, _px + i * 40f * Ps, _py + 14f * Ps);
            }
            float jit = _free ? 0f : _strain * 4f;
            Chip(_pulled.Part, true, _px + Rand(-jit, jit), _py + Rand(-jit, jit), Ps * (_free ? 1.12f : 1f + 0.08f * _strain), 0f);
        }

        private void Chip(int kind, bool burnt, float x, float y, float s, float rot)
        {
            float w = 152f * s;
            D.Img("Mini/" + (burnt ? "cb_" : "c_") + Art[Math.Max(0, kind)], x, y, w, w, rot);
        }

        private void DrawBurnt(Tile t)
        {
            float x = CenterX(t.Col), y = CenterY(t.Row), k = 0.5f + 0.5f * MathF.Sin(_hum * 9f + t.Col);
            D.Glow(x, y, 20f, 104f, C(0xFF6A2C, 0.18f + 0.3f * k));
            D.Img("Mini/cb_" + Art[t.Part], x, y, 152f, 152f);
        }

        /// <summary>Pilden karta ve karttan pencereye giden sabit yollar.</summary>
        private void DrawFeeds()
        {
            float top = CenterY(0) - Cell / 2f, low = CenterY(Rows - 1) + Cell / 2f, x = CenterX(Road[Road.Count - 1].Col);
            const float bus = -296f; // pencerenin altındaki ortak hat
            for (int k = 0; k < 2; k++)
            {
                // Önce hepsinin gölgesi, sonra teller
                Wire(k, _feed, x, top + 2f, x, bus);
                Wire(k, _reach[0], EndX(0), bus, EndX(1), bus);
                Wire(k, _reach[2], EndX(1), bus, EndX(2), bus);
                Wire(k, _reach[0], EndX(0), bus + 12f, EndX(0), -330f);
                Wire(k, _reach[1], EndX(1), bus, EndX(1), -330f);
                Wire(k, _reach[2], EndX(2), bus + 12f, EndX(2), -330f);
            }
            float sx = CenterX(Source);
            float on = Stage >= 1 ? 1f : 0f;
            D.Box(sx - 62f, low - 6f, 124f, 78f, 30f, C(0x0A0D10));
            D.Box(sx - 58f, low - 6f, 116f, 74f, 28f, C(0x39424B));
            if (on > 0f) D.Glow(sx, low + 28f, 30f, 96f, C(0xFFD45A, 0.3f + 0.2f * Pulse));
            D.Img("Mini/bat_new", sx, low + 26f, 92f, 92f);
        }

        private void Wire(int pass, float lit, float ax, float ay, float bx, float by)
        {
            if (pass == 0)
            {
                D.Zig(34f, C(0x05080C, 0.9f), ax, ay + 2f, bx, by + 2f);
                return;
            }
            D.Zig(22f, Metal(lit), ax, ay, bx, by);
            if (lit > 0f) D.Zig(8f, C(0xFFFBE6, lit * Wave(7)), ax, ay, bx, by);
        }

        private float Wave(int depth) => Stage == 2 ? 0.35f : 0.55f + 0.45f * MathF.Sin(_hum * 9f - depth * 1.25f);

        private static uint Metal(float lit)
        {
            int Mix(int a, int b) => (int)(a + (b - a) * lit);
            return C((Mix(0xA8, 0xFF) << 16) | (Mix(0x74, 0xCF) << 8) | Mix(0x48, 0x4E));
        }

        private void DrawTile(Tile t)
        {
            float x = CenterX(t.Col), y = CenterY(t.Row), pop = 1f + 0.05f * MathF.Sin(t.Pop * MathF.PI);
            const float h = Cell / 2f;
            D.Save();
            D.Translate(x, y);
            D.Scale(pop, pop);
            if (t.Mask == 0)
            {
                // Sabit yer: kartın çukurunda sağlam bir parça
                D.Box(-h + 6f, -h + 6f, Cell - 12f, Cell - 12f, 20f, C(0x0F2440, 0.55f));
                if (t.Part < 0)
                {
                    // Boş yer: dört delik
                    for (int i = 0; i < 4; i++) D.Disc(i % 2 * 56f - 28f, i / 2 * 56f - 28f, 9f, C(0x2F6296, 0.55f));
                }
                else D.Img("Mini/c_" + Art[t.Part], 0f, 0f, 132f, 132f);
                D.Restore();
                return;
            }
            if (t.Turn > 0.01f)
            {
                D.Rotate(-t.Turn * MathF.PI / 2f);
                float lift = 1f - 0.07f * MathF.Sin(MathF.Min(1f, t.Turn) * MathF.PI);
                D.Scale(lift, lift);
            }
            D.Box(-h + 4f, -h + 9f, Cell - 8f, Cell - 8f, 22f, C(0x07121F, 0.8f));
            D.Box(-h + 4f, -h + 4f, Cell - 8f, Cell - 8f, 22f, C(Blend(0x2F6296, 0x3E7DB8, t.Lit)));
            D.Box(-h + 8f, -h + 8f, Cell - 16f, Cell - 18f, 19f, C(Blend(0x265382, 0x2F6CA6, t.Lit)));
            Track(t.Mask, 38f, C(0x0B1C30, 0.85f), 2f);
            Track(t.Mask, 26f, Metal(t.Lit), 0f);
            Track(t.Mask, 6f, C(0xFFE3B8, 0.35f * (1f - t.Lit)), -4f);
            if (t.Lit > 0.02f)
            {
                D.Glow(0f, 0f, 8f, 70f, C(0xFFD45A, 0.3f * t.Lit));
                Track(t.Mask, 10f, C(0xFFFBE6, t.Lit * Wave(t.Depth)), 0f);
            }
            D.Restore();
        }

        /// <summary>Sıradaki karonun çerçevesi parlar; oyuncu duraklarsa karo hafifçe silkinir.</summary>
        private void DrawNext()
        {
            var t = Next;
            if (t == null || t.Turn > 0.3f) return;
            float x = CenterX(t.Col), y = CenterY(t.Row), k = Pulse, g = 4f * k;
            D.Glow(x, y, 50f, 150f, C(GoldLight, 0.16f + 0.16f * k));
            D.BoxLine(x - Cell / 2f + 2f - g, y - Cell / 2f + 2f - g, Cell - 4f + g * 2f, Cell - 4f + g * 2f, 24f, 8f, C(GoldLight, 0.65f + 0.35f * k));
            if (_wait > 3f && t.Pop <= 0f)
            {
                t.Pop = 1f;
                _wait = 1.2f;
            }
        }

        private static int Blend(int a, int b, float t)
        {
            int r = (int)Lerp(a >> 16 & 255, b >> 16 & 255, t), g = (int)Lerp(a >> 8 & 255, b >> 8 & 255, t), l = (int)Lerp(a & 255, b & 255, t);
            return r << 16 | g << 8 | l;
        }

        /// <summary>Karonun yolu: köşe dönüşleri kavisli, düz ve çatallılar ortadan geçer.</summary>
        private void Track(int m, float w, uint c, float dy)
        {
            const float h = Cell / 2f;
            float q = MathF.PI / 2f;
            switch (m)
            {
                case N | E: D.Arc(h, -h + dy, h, w, q, 2f * q, c); return;
                case E | S: D.Arc(h, h + dy, h, w, 2f * q, 3f * q, c); return;
                case S | W: D.Arc(-h, h + dy, h, w, 3f * q, 4f * q, c); return;
                case W | N: D.Arc(-h, -h + dy, h, w, 0f, q, c); return;
            }
            bool v = (m & N) != 0 && (m & S) != 0, z = (m & W) != 0 && (m & E) != 0;
            if (v) D.Rect(-w / 2f, -h, w, Cell, c);
            if (z) D.Rect(-h, -w / 2f + dy, Cell, w, c);
            if (!v && (m & N) != 0) D.Rect(-w / 2f, -h, w, h, c);
            if (!v && (m & S) != 0) D.Rect(-w / 2f, 0f, w, h, c);
            if (!z && (m & E) != 0) D.Rect(0f, -w / 2f + dy, h, w, c);
            if (!z && (m & W) != 0) D.Rect(-h, -w / 2f + dy, h, w, c);
        }

        private void DrawJoint(Joint j)
        {
            if (j.Done || Stage >= 3)
            {
                D.Disc(j.X, j.Y + 5f, 29f, C(Black, 0.35f));
                D.Disc(j.X, j.Y, 28f, C(0x7D8891));
                D.Disc(j.X, j.Y - 1f, 25f, C(0xD5DCE2));
                D.Disc(j.X - 8f, j.Y - 9f, 9f, C(White, 0.95f));
                return;
            }
            float p = Pulse;
            D.Glow(j.X, j.Y, 14f, 66f + 14f * p, C(0xFF9A3C, 0.45f + 0.35f * p));
            D.Ring(j.X, j.Y, 32f, 32f, 7f, C(0xFFE07A));
            D.Disc(j.X, j.Y, 26f, C(0x2A1608));
            if (j.Heat <= 0f) return;
            D.Disc(j.X, j.Y, 26f * MathF.Sqrt(j.Heat), C(0xFFB04A));
            D.Disc(j.X, j.Y, 15f * MathF.Sqrt(j.Heat), C(0xFFF6D8));
        }

        // ---- Üst pencere: lamba, ekran, zil

        private void DrawWindow()
        {
            const float y = -403f;
            bool live = Stage >= 3;
            float power = live ? 1f : 0f, kick = live ? 1f - Clamp01(_live * 1.6f) : 0f;

            // Lamba
            float a = MathF.Max(power, _reach[0] * 0.45f);
            float x = EndX(0);
            if (a > 0f) D.Glow(x, y - 8f, 34f, 120f + 60f * kick, C(0xFFD45A, 0.7f * a));
            D.Box(x - 27f, y + 38f, 54f, 50f, 9f, C(0x59626A));
            for (int i = 0; i < 3; i++) D.Rect(x - 27f, y + 48f + i * 13f, 54f, 5f, C(0x2B3036));
            D.Disc(x, y - 8f, 54f, C(0x2B3036));
            D.Disc(x, y - 8f, 50f, C(Blend(0x4A4334, 0xFFE07A, a)));
            D.Zig(5f, C(Blend(0x8A7A5A, 0xFFFBE6, a)), x - 16f, y + 24f, x - 12f, y - 4f, x - 4f, y - 16f, x + 4f, y - 4f, x + 12f, y - 16f, x + 16f, y + 24f);
            D.Disc(x - 17f, y - 26f, 11f, C(White, 0.25f + 0.55f * a));

            // Zil
            a = MathF.Max(power, _reach[2] * 0.45f);
            x = EndX(2);
            float ring = live && _live < 1.5f ? MathF.Sin(_live * 46f) * 0.2f * (1.5f - _live) : 0f;
            if (a > 0f) D.Glow(x, y, 30f, 120f, C(0xFFB04A, 0.35f * a));
            D.Save();
            D.Translate(x, y - 58f);
            D.Rotate(ring);
            int brass = Blend(0x6B5A34, 0xF5CD4E, a), deep = Blend(0x453A22, 0xB07E1E, a);
            D.Disc(0f, 114f, 17f, C(deep));
            D.Disc(0f, 4f, 13f, C(deep));
            D.Disc(0f, 46f, 43f, C(brass));
            D.Rect(-43f, 46f, 86f, 40f, C(brass));
            D.Poly(C(brass), -43f, 82f, 43f, 82f, 60f, 104f, -60f, 104f);
            D.Box(-62f, 98f, 124f, 14f, 7f, C(deep));
            D.Box(-29f, 24f, 13f, 60f, 6f, C(White, 0.2f + 0.35f * a));
            D.Restore();
            if (live && _live < 1.6f)
                for (int i = 0; i < 2; i++)
                {
                    float r = 84f + (_live * 90f + i * 26f) % 52f, f = 1f - (r - 84f) / 52f;
                    D.Arc(x, y, r, 7f, -0.55f, 0.55f, C(GoldLight, 0.8f * f), true);
                    D.Arc(x, y, r, 7f, MathF.PI - 0.55f, MathF.PI + 0.55f, C(GoldLight, 0.8f * f), true);
                }

            // Ekran ya da küçük kadran
            a = MathF.Max(power, _reach[1] * 0.5f);
            if (_digital) Lcd(y, a, live);
            else Dial(y, a, live);
        }

        private void Lcd(float y, float a, bool live)
        {
            if (live) D.Glow(0f, y, 90f, 240f, C(0x7CE0C0, 0.3f));
            D.Box(-187f, y - 91f, 374f, 182f, 26f, C(0x59626A));
            D.Box(-179f, y - 83f, 358f, 166f, 20f, C(Blend(0x39423A, live ? 0xBFF2D2 : 0x8FA693, a)));
            D.Box(-179f, y - 83f, 358f, 60f, 20f, C(White, 0.05f + 0.08f * a));
            // Ölü ekranda ara sıra bir çizgi titrer; canlanınca önce bütün çizgiler yanar
            string text = live && _live > 0.55f ? "1008" : "8888";
            float on = live ? _live < 0.55f ? 0.95f : 0.95f : 0.07f + 0.12f * a;
            for (int i = 0; i < 4; i++)
            {
                float x = -124f + i * 74f + (i > 1 ? 26f : 0f);
                float flick = !live && MathF.Sin(_hum * 2.3f + i * 1.7f) > 0.93f && MathF.Sin(_hum * 61f) > 0f ? 0.35f : 0f;
                Digit(text[i] - '0', x, y + 4f, on + flick);
            }
            bool blink = live && (_live < 0.55f || _live * 2f % 1f < 0.6f);
            for (int i = -1; i <= 1; i += 2) D.Box(-6f, y + 4f + i * 26f - 7f, 14f, 14f, 3f, C(0x10201A, blink ? 0.95f : 0.08f));
        }

        private static readonly int[] Segs = { 0x77, 0x24, 0x5D, 0x6D, 0x2E, 0x6B, 0x7B, 0x25, 0x7F, 0x6F };

        /// <summary>Yedi çizgili rakam; bitler: üst, sol üst, sağ üst, orta, sol alt, sağ alt, alt.</summary>
        private void Digit(int n, float x, float y, float a)
        {
            const float w = 27f, h = 50f, t = 13f;
            int m = Segs[n];
            uint c = C(0x10201A, a);
            void Flat(float sy) => D.Poly(c, x - w + 4f, sy, x - w + 10f, sy - t / 2f, x + w - 10f, sy - t / 2f, x + w - 4f, sy, x + w - 10f, sy + t / 2f, x - w + 10f, sy + t / 2f);
            void Tall(float sx, float y0, float y1) => D.Poly(c, sx, y0 + 3f, sx + t / 2f, y0 + 9f, sx + t / 2f, y1 - 9f, sx, y1 - 3f, sx - t / 2f, y1 - 9f, sx - t / 2f, y0 + 9f);
            if ((m & 1) != 0) Flat(y - h);
            if ((m & 2) != 0) Tall(x - w, y - h, y);
            if ((m & 4) != 0) Tall(x + w, y - h, y);
            if ((m & 8) != 0) Flat(y);
            if ((m & 16) != 0) Tall(x - w, y, y + h);
            if ((m & 32) != 0) Tall(x + w, y, y + h);
            if ((m & 64) != 0) Flat(y + h);
        }

        private void Dial(float y, float a, bool live)
        {
            if (live) D.Glow(0f, y, 90f, 230f, C(0xFFE9A6, 0.3f));
            D.Disc(0f, y, 110f, C(0x59626A));
            D.Disc(0f, y - 1f, 106f, C(0xC9D1D8));
            D.Disc(0f, y, 96f, C(Blend(0x5A5E60, 0xFBF6E8, a)));
            for (int i = 0; i < 12; i++)
            {
                float s = MathF.Sin(i * Tau / 12f), c = MathF.Cos(i * Tau / 12f), l = i % 3 == 0 ? 66f : 76f;
                D.Zig(i % 3 == 0 ? 7f : 4f, C(0x1E1E1E, 0.85f), s * l, y - c * l, s * 85f, y - c * 85f);
            }
            float sec = live ? _live * 2f : 0.02f * MathF.Sin(_hum * 11f);
            void Needle(float turn, float len, float w, int c) =>
                D.Zig(w, C(c), -MathF.Sin(turn) * 14f, y + MathF.Cos(turn) * 14f, MathF.Sin(turn) * len, y - MathF.Cos(turn) * len);
            Needle(-1f + (live ? _live * 0.08f : 0f), 46f, 10f, 0x1E1E1E);
            Needle(1f + (live ? _live * 0.9f : 0f), 68f, 7f, 0x1E1E1E);
            Needle(2.6f + (live ? sec * 1.4f : sec), 78f, 4f, 0xC8423A);
            D.Disc(0f, y, 8f, C(0xC8423A));
        }

        protected override void Over()
        {
            if (_pulled != null) D.Img("Mini/t_tweezer", _px + 6f, _py - 4f, 430f, 430f, 0f, 1f, 0.047f, 0.047f);
            if (Stage == 2 && _iron) D.Img("Mini/t_iron", _tip.X, _tip.Y, 430f, 430f, 0f, 1f, 0.047f, 0.047f);
            if (Press) return;
            if (Stage == 0 && Idle > 1.4f)
            {
                foreach (var t in Tiles)
                {
                    if (!t.Burnt) continue;
                    var c = TilePos(t);
                    float k = Smooth(Clamp01(Clock * 0.8f % 1.4f));
                    Hand(c.X + 130f * k, c.Y - 150f * k, true);
                    break;
                }
            }
            else if (Stage == 1 && Idle > 2.2f && Next != null)
            {
                var c = TilePos(Next);
                Hand(c.X, c.Y, Clock * 1.3f % 1f < 0.4f);
            }
            else if (Stage == 2 && Idle > 1.6f)
                foreach (var j in Joints)
                {
                    if (j.Done) continue;
                    var c = JointPos(j);
                    Hand(c.X, c.Y, true);
                    break;
                }
        }
    }
}
