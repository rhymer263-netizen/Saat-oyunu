using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Tasarım masası: ortada tasarladığın saat canlı durur, altta beş parça sekmesi ve parçaların kendileri bir rafta
    /// kayar. Dokunduğun parça saate uçup oturur. Saatin parçasına dokunmak sekmesini açar, saati yana kaydırmak sıradaki
    /// parçayı dener, zar hepsini karıştırır. Fiyat ve stok bilgisini ekran verir (Views/Screens/CraftScreens.Design.cs).
    /// </summary>
    public sealed class MiniDesigner : MiniPlay
    {
        public sealed class Option
        {
            public string Id, Name, Note;
            public int Tier;
            public bool InStock, Missing; // kutuda var; ne kutuda ne siparişte
        }

        private static readonly string[] Names = { "Kasa", "Bezel", "Kadran", "İbre", "Kayış" };
        private const float CardW = 190f, Pitch = 204f;

        public readonly List<Option>[] Options = new List<Option>[Crafting.PartCount];
        public string[] Parts { get; }
        public int Kind { get; private set; } = (int)PartKind.Kadran;
        /// <summary>Seçim değişti: ekran değer ve maliyeti yeniden hesaplar.</summary>
        public Action Changed;

        // Yandaki künye (ekran doldurur)
        public string Title = "", Sub = "", Value = "", Cost = "";
        public int SubColor = Soft;

        private readonly Func<string[], WatchModel> _build;
        private MiniWatch _watch;
        private float _scroll, _speed, _swap = 1f, _dice = 1f, _moved, _wx, _wdx;
        private int _swapKind = -1; // -1: hepsi
        private MiniVec _start;
        private int _grab;          // 0 yok, 1 raf, 2 saat
        private bool _follow = true;

        public MiniDesigner(string[] parts, List<Option>[] options, Func<string[], WatchModel> build, int seed) : base(seed)
        {
            Parts = parts;
            Options = options;
            _build = build;
            Limit = 1e9f; // süresiz: istediği kadar düşünsün
            Rebuild();
        }

        private float Top => -Height / 2f;
        private float WatchX => -208f;
        private float WatchY => Top + (Height - 420f) / 2f + 8f;
        private float U => MathF.Min(1.12f, (Height - 440f) / 560f);
        private float TabY => Height / 2f - 348f;
        private float ShelfY => Height / 2f - 146f;

        public MiniVec TabPos(int kind) => new MiniVec((kind - 2) * 198f, TabY);
        public MiniVec DicePos => new MiniVec(365f, TabY - 112f);
        /// <summary>Raftaki i. parçanın yeri (ekranda olmayabilir).</summary>
        public MiniVec CardPos(int i) => new MiniVec(-390f + i * Pitch - _scroll, ShelfY);

        private void Rebuild()
        {
            var model = _build(Parts);
            _watch = model != null ? new MiniWatch(model) : null;
        }

        private int Selected(int kind) => Options[kind].FindIndex(o => o.Id == Parts[kind]);
        private float MaxScroll => MathF.Max(0f, (Options[Kind].Count - 1) * Pitch - 780f);

        protected override void Layout()
        {
            Center();
            _scroll = _wx;
        }

        /// <summary>Raf seçili parçaya kaysın.</summary>
        private void Center()
        {
            _wx = Clamp(Selected(Kind) * Pitch - 390f, 0f, MaxScroll);
            _follow = true;
        }

        public void Open(int kind)
        {
            if (kind == Kind) return;
            Kind = kind;
            Center();
            _scroll = _wx;
            _speed = 0f;
            Play(MiniSfx.Tick, 1.2f);
        }

        public void Choose(int kind, int index)
        {
            var o = Options[kind][index];
            if (Parts[kind] == o.Id) return;
            Parts[kind] = o.Id;
            _swapKind = kind;
            _swap = 0f;
            Rebuild();
            Play(MiniSfx.Whoosh, 1.2f, 0.5f);
            Changed?.Invoke();
        }

        /// <summary>Zar: her parça rastgele (yalnız bulunabilen parçalardan).</summary>
        public void Shuffle()
        {
            for (int k = 0; k < Parts.Length; k++)
            {
                var ok = Options[k].FindAll(o => !o.Missing);
                if (ok.Count > 0) Parts[k] = ok[Rng.Next(ok.Count)].Id;
            }
            _swapKind = -1;
            _swap = _dice = 0f;
            Rebuild();
            Center();
            Play(MiniSfx.Boing, 1.2f, 0.6f);
            Changed?.Invoke();
        }

        protected override void Down(MiniVec p)
        {
            _start = p;
            _moved = 0f;
            _speed = 0f;
            _wdx = 0f;
            _grab = p.Y > TabY + 60f ? 1 : p.Y < TabY - 60f && p.X < 60f ? 2 : 0;
            if (MiniVec.Dist(p, DicePos) < 80f)
            {
                Shuffle();
                _grab = 0;
                return;
            }
            if (p.Y <= TabY - 56f || p.Y > TabY + 60f) return;
            for (int k = 0; k < Names.Length; k++)
                if (MathF.Abs(p.X - TabPos(k).X) < 96f) Open(k);
        }

        protected override void Move(MiniVec p, MiniVec d)
        {
            _moved = MathF.Max(_moved, MiniVec.Dist(p, _start));
            if (_grab == 1)
            {
                _follow = false;
                _scroll = Clamp(_scroll - d.X, -60f, MaxScroll + 60f);
                _speed = Lerp(_speed, -d.X * 60f, 0.5f);
            }
            else if (_grab == 2) _wdx += d.X;
        }

        protected override void Up(MiniVec p)
        {
            int grab = _grab;
            _grab = 0;
            if (grab == 1 && _moved < 16f)
            {
                _speed = 0f;
                int i = (int)MathF.Floor((p.X + 390f + _scroll) / Pitch + 0.5f);
                if (i >= 0 && i < Options[Kind].Count) Choose(Kind, i);
                return;
            }
            if (grab != 2) return;
            if (MathF.Abs(_wdx) > 70f)
            {
                int n = Options[Kind].Count, i = Selected(Kind);
                if (n > 1) Choose(Kind, ((i + (_wdx < 0f ? 1 : -1)) % n + n) % n);
                Center();
                return;
            }
            if (_moved > 16f || _watch == null) return;
            // Saatin neresine dokunduysa o parçanın sekmesi
            float x = (p.X - WatchX) / U, y = (p.Y - WatchY) / U, r = MathF.Sqrt(x * x + y * y), dial = _watch.DialRadius;
            if (r > 150f) { if (MathF.Abs(x) < 70f) Open((int)PartKind.Kayis); }
            else if (r < 32f) Open((int)PartKind.Ibre);
            else if (r < dial * 0.97f) Open((int)PartKind.Kadran);
            else if (r < 126f) Open((int)PartKind.Bezel);
            else Open((int)PartKind.Kasa);
        }

        protected override void Tick(float dt)
        {
            float old = _swap;
            _swap = MathF.Min(1f, _swap + dt * 3.2f);
            _dice = MathF.Min(1f, _dice + dt * 1.8f);
            if (old < 0.72f && _swap >= 0.72f)
            {
                Play(MiniSfx.Pop, 1f, 0.6f);
                Twinkle(WatchX, WatchY, 5, 110f * U);
            }
            if (_grab == 1) return;
            if (_follow) _scroll = Lerp(_scroll, _wx, Rate(9f, dt));
            else
            {
                _scroll += _speed * dt;
                _speed *= MathF.Exp(-4.5f * dt);
                _scroll = Lerp(_scroll, Clamp(_scroll, 0f, MaxScroll), Rate(14f, dt));
            }
        }

        private static readonly int[] TierColors = { 0x9AA7B0, 0x5FB878, 0x4F9BE0, 0xA877E0, 0xE8B830, 0xE2584A };
        private static int TierColor(int tier) => TierColors[Math.Max(0, Math.Min(TierColors.Length - 1, tier))];

        protected override void Draw()
        {
            D.Box(-505f, Top, 1010f, Height, 34f, C(0x1B110B));
            D.Img("Minigame/strap_mat", 0f, Top + (Height - 410f) / 2f, 1004f, Height - 418f);
            DrawWatch();
            DrawCard();
            DrawTabs();
            DrawShelf();
        }

        private void DrawWatch()
        {
            float x = WatchX, y = WatchY, w = 545f * U;
            D.Img("Mini/as_holder", x, y, w, w);
            if (_watch == null) return;
            float t = Ease(_swap);
            foreach (var kind in Order)
            {
                bool moving = _swap < 1f && (_swapKind < 0 || _swapKind == (int)kind);
                float s = 1f, dy = 0f, a = 1f;
                if (moving)
                {
                    float k = _swapKind < 0 ? Clamp01(_swap * 1.8f - (int)kind * 0.16f) : _swap;
                    t = Ease(k);
                    s = 1f + 0.5f * (1f - t);
                    dy = -(1f - t) * 150f;
                    a = Clamp01(k * 4f);
                }
                D.Save();
                D.Alpha *= a;
                if (moving)
                {
                    D.Save();
                    D.Translate(10f * (1f - t), 60f * (1f - t));
                    _watch.Piece(D, kind, x, y, U * s, 0, C(Black, 0.3f * (1f - t)));
                    D.Restore();
                }
                _watch.Piece(D, kind, x, y + dy, U * s);
                D.Restore();
            }
        }

        private static readonly PartKind[] Order = { PartKind.Kayis, PartKind.Kasa, PartKind.Bezel, PartKind.Kadran, PartKind.Ibre };

        private void DrawCard()
        {
            float x = 86f, y = Top + 26f, w = 404f, h = Height - 420f - 170f;
            D.Box(x, y + 6f, w, h, 30f, C(Black, 0.4f));
            D.Box(x, y, w, h, 30f, C(0xF6EFDD));
            D.BoxLine(x + 8f, y + 8f, w - 16f, h - 16f, 24f, 3f, C(0xD9B25A));
            float cx = x + w / 2f;
            D.Text(Title, cx, y + 58f, 44, C(0x3A2413), 0, false, w - 40f);
            D.Text(Sub, cx, y + 106f, 28, C(SubColor), 0, false, w - 40f);
            D.Rect(x + 40f, y + 134f, w - 80f, 2f, C(0xD9B25A));
            float row = MathF.Min(62f, (h - 250f) / 5f), ty = y + 150f + row / 2f;
            for (int k = 0; k < Names.Length; k++, ty += row)
            {
                var o = Options[k].Find(q => q.Id == Parts[k]);
                D.Text(Names[k], x + 28f, ty, 25, C(0x8A6A48), -1, false);
                if (o != null) D.Text(o.Name, x + w - 28f, ty, 25, C(o.Missing ? 0xB03A2E : 0x3A2413), 1, false, w - 156f);
            }
            D.Rect(x + 40f, y + h - 104f, w - 80f, 2f, C(0xD9B25A));
            D.Text("Değeri", x + 28f, y + h - 74f, 26, C(0x8A6A48), -1, false);
            D.Text(Value, x + w - 28f, y + h - 74f, 32, C(0x2E7D46), 1, false, w - 150f);
            D.Text("Masrafı", x + 28f, y + h - 34f, 26, C(0x8A6A48), -1, false);
            D.Text(Cost, x + w - 28f, y + h - 34f, 32, C(0xB05A1E), 1, false, w - 150f);

            // Zar
            var p = DicePos;
            float roll = (1f - Ease(_dice)) * Tau, hop = MathF.Sin(_dice * MathF.PI) * 34f * (_dice < 1f ? 1f : 0f);
            D.Text("KARIŞTIR", p.X - 72f, p.Y, 34, C(Warm), 1);
            D.Save();
            D.Translate(p.X, p.Y - hop);
            D.Rotate(roll - 0.14f);
            D.Box(-46f, -40f, 92f, 92f, 20f, C(Black, 0.4f));
            D.Box(-46f, -46f, 92f, 92f, 20f, C(0xB03A2E));
            D.Box(-42f, -44f, 84f, 82f, 18f, C(0xD8564A));
            foreach (var (dx, dy) in Pips) D.Disc(dx * 23f, dy * 23f - 3f, 8.5f, C(White));
            D.Restore();
        }

        private static readonly (float, float)[] Pips = { (-1f, -1f), (1f, -1f), (0f, 0f), (-1f, 1f), (1f, 1f) };

        private void DrawTabs()
        {
            for (int k = 0; k < Names.Length; k++)
            {
                var p = TabPos(k);
                bool on = k == Kind;
                D.Box(p.X - 94f, p.Y - 47f, 188f, 100f, 26f, C(Black, 0.4f));
                D.Box(p.X - 94f, p.Y - 51f, 188f, 100f, 26f, C(on ? GoldLight : 0x3B2A1E));
                D.Save();
                if (!on) D.Alpha *= 0.85f;
                MiniWatch.Thumb(D, Parts[k], (PartKind)k, p.X - 60f, p.Y - 2f, 50f, 66f);
                D.Restore();
                D.Text(Names[k], p.X + 28f, p.Y - 1f, 30, C(on ? OnGold : Soft), 0, false, 112f);
            }
        }

        private void DrawShelf()
        {
            float y = ShelfY, h = 268f;
            D.Box(-505f, y - h / 2f, 1010f, h, 30f, C(0x3A1C0D));
            D.Box(-505f, y - h / 2f, 1010f, h - 8f, 30f, C(0x6B3A1E));
            D.Rect(-505f, y + 84f, 1010f, 22f, C(0x8E5630), C(0x5A2E16));
            var list = Options[Kind];
            for (int i = 0; i < list.Count; i++)
            {
                var p = CardPos(i);
                if (p.X < -620f || p.X > 620f) continue;
                var o = list[i];
                bool on = o.Id == Parts[Kind];
                float a = Clamp01((600f - MathF.Abs(p.X)) / 60f), up = on ? -6f + MathF.Sin(Clock * 3f) * 3f : 0f;
                D.Save();
                D.Alpha *= a;
                D.Box(p.X - CardW / 2f, y - 116f, CardW, 204f, 22f, C(on ? 0xFFF3CF : 0x2A170D, on ? 1f : 0.75f));
                D.BoxLine(p.X - CardW / 2f, y - 116f, CardW, 204f, 22f, on ? 6f : 3f, C(on ? GoldLight : TierColor(o.Tier), on ? 1f : 0.7f));
                D.Disc(p.X, y - 28f, 66f, C(on ? 0xE8D6A4 : 0x5D5148, 0.8f));
                D.Save();
                if (o.Missing) D.Alpha *= 0.45f;
                MiniWatch.Thumb(D, o.Id, (PartKind)Kind, p.X, y - 28f + up, 138f, 138f);
                D.Restore();
                if (o.InStock)
                {
                    D.Box(p.X - 88f, y - 112f, 92f, 32f, 14f, C(Green));
                    D.Text("KUTUDA", p.X - 42f, y - 96f, 19, C(White), 0, false, 84f);
                }
                D.Text(o.Name, p.X, y + 58f, 22, C(on ? OnGold : Soft), 0, false, CardW - 18f);
                D.Text(o.Note, p.X, y + 109f, 24, C(o.InStock ? GreenLight : o.Missing ? 0xFF9A8A : Warm), 0, true, CardW + 6f);
                D.Restore();
            }
        }

        protected override void Over()
        {
            if (Used || Clock < 1.2f) return;
            float t = Clock % 2.6f, m = Smooth((t - 0.5f) / 1f);
            Hand(330f - 300f * m, ShelfY, t > 0.4f && t < 1.6f);
        }
    }
}
