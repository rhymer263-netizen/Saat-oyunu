using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Mobilyacının vitrin reyonu: dükkândaki dolabın aynısı. Açık gözlerde kendi saatlerin durur, sıradaki göz parlar,
    /// ilerideki gözler tahtayla kapalıdır. Büyütünce tahta sökülür, gözün ışığı yanar.
    /// </summary>
    public sealed class MiniCabinet : MiniVenue
    {
        private const int Columns = 4, Rows = 4;

        private readonly List<MiniWatch> _watches = new List<MiniWatch>();
        private int _slots;
        private float _grow = -1f;
        private float _x, _y, _w, _h, _floor;

        public MiniCabinet(Customer seller, IEnumerable<WatchModel> watches, int level, int seed) : base(seller, 17, seed)
        {
            _slots = Upgrades.DisplayCapacity(level);
            foreach (var m in watches) if (m != null) _watches.Add(new MiniWatch(m));
        }

        /// <summary>Dolaba bir göz daha açılır.</summary>
        public void Grow() => _grow = 0f;

        protected override void Layout()
        {
            float top = -Height / 2f + Top;
            _floor = Height / 2f - 96f;
            _h = MathF.Min(980f, _floor - top - 24f);
            _w = 624f;
            _x = -150f;
            _y = _floor - _h;
        }

        protected override void Up(MiniVec p)
        {
            if (p.X < _x || p.X > _x + _w || p.Y < _y || p.Y > _floor) return;
            int c = (int)((p.X - _x) / (_w / Columns)), r = (int)((p.Y - _y) / (_h / Rows)), i = r * Columns + c;
            Play(MiniSfx.Tick, 1.1f, 0.5f);
            Say(i < _slots ? i < _watches.Count ? "Bak, " + _watches[i].Model.Name + " ne güzel durdu!" : "Burası boş. Bir saat daha sığar." : "Dolabı büyütünce burası da açılır.");
        }

        protected override void Tick(float dt)
        {
            base.Tick(dt);
            if (_grow < 0f) return;
            float was = _grow;
            _grow += dt;
            var p = Center(_slots);
            if (was < 0.3f && _grow >= 0.3f)
            {
                Play(MiniSfx.Thud, 1f, 0.9f);
                Shake = 7f;
                Burst(p.X, p.Y, 16, 340f, 9f, 0x9A6A3E, 0xC98F56, 0xE7C895);
            }
            if (_grow < 1.1f) return;
            _grow = -1f;
            _slots++;
            Play(MiniSfx.Ding, 1.1f, 0.8f);
            Twinkle(p.X, p.Y, 9, 80f);
        }

        private MiniVec Center(int i) => new MiniVec(_x + _w / Columns * (i % Columns + 0.5f), _y + _h / Rows * (i / Columns + 0.5f));

        protected override void Draw()
        {
            float top = -Height / 2f;
            D.Rect(-512f, top, 1024f, Height, C(0xD9C7A2), C(0xEBDDBE));
            for (float x = -512f; x < 512f; x += 64f) D.Rect(x, top, 18f, Height, C(0xCFBB92, 0.6f));
            D.Rect(-512f, _floor - 60f, 1024f, 60f, C(0x8A5A36));
            D.Rect(-512f, _floor - 64f, 1024f, 8f, C(0xA8743F));
            D.Rect(-512f, _floor, 1024f, 300f, C(0xB27C4C), C(0x8E5F38));
            for (int i = -6; i <= 6; i++) D.Zig(3f, C(0x8A5A36, 0.6f), i * 100f, _floor, i * 150f, _floor + 130f);

            // Dolap
            float pad = 26f;
            D.Poly(C(Black, 0.18f), _x - pad, _floor, _x + _w + pad, _floor, _x + _w + pad + 40f, _floor + 26f, _x - pad - 10f, _floor + 26f);
            D.Box(_x - pad, _y - pad - 34f, _w + pad * 2f, _h + pad + 40f, 18f, C(0x4A2E1A));
            D.Box(_x - pad - 14f, _y - pad - 46f, _w + pad * 2f + 28f, 38f, 14f, C(0x6B4226));
            D.Rect(_x - pad - 4f, _y - pad - 40f, _w + pad * 2f + 8f, 6f, C(0xC98F56, 0.7f));
            D.Rect(_x, _y, _w, _h, C(0x2A1710));
            float cw = _w / Columns, ch = _h / Rows, size = MathF.Min(cw * 0.66f, ch * 0.56f);
            for (int i = 0; i < Columns * Rows; i++) Cell(i, _x + i % Columns * cw, _y + i / Columns * ch, cw, ch, size);
            for (int r = 1; r < Rows; r++)
            {
                D.Rect(_x, _y + r * ch - 7f, _w, 14f, C(0x6B4226));
                D.Rect(_x, _y + r * ch - 7f, _w, 4f, C(0xA8743F));
            }
            for (int c = 1; c < Columns; c++) D.Rect(_x + c * cw - 5f, _y, 10f, _h, C(0x5A3822));
            D.BoxLine(_x - 4f, _y - 4f, _w + 8f, _h + 8f, 6f, 8f, C(0xC9A23B));
            // Camdaki yansıma
            D.Poly(C(White, 0.06f), _x + 40f, _y, _x + 150f, _y, _x + 20f, _y + _h, _x, _y + _h, _x, _y + 180f);
            D.Poly(C(White, 0.05f), _x + _w - 170f, _y, _x + _w - 120f, _y, _x + _w - 300f, _y + _h, _x + _w - 350f, _y + _h);

            // Satıcı
            float sw = 380f, sx = -338f, sy = Height / 2f + 6f;
            SellerBust(sx, sy, sw);
            Bubble(-350f, sy - sw * 1.2f + 26f, sx + 6f, 27, 330f);
        }

        private void Cell(int i, float x, float y, float w, float h, float size)
        {
            float cx = x + w / 2f, cy = y + h / 2f;
            bool open = i < _slots, next = i == _slots, growing = next && _grow >= 0f;
            float lit = open ? 1f : growing ? Smooth((_grow - 0.35f) / 0.5f) : 0f;
            if (lit > 0f)
            {
                D.Rect(x, y, w, h, C(0x7A2A3A, lit), C(0x4A1420, lit));
                D.Poly(C(0xFFE9A8, 0.2f * lit), cx - 14f, y, cx + 14f, y, cx + w * 0.42f, y + h, cx - w * 0.42f, y + h);
                D.Box(cx - 20f, y + 4f, 40f, 8f, 4f, C(0xFFF3C8, lit));
                // Kadife yastık
                D.Box(cx - w * 0.32f, y + h - 38f, w * 0.64f, 26f, 12f, C(0xA83A50, lit));
                D.Box(cx - w * 0.28f, y + h - 37f, w * 0.56f, 9f, 5f, C(0xD06A7E, 0.6f * lit));
                if (open && i < _watches.Count)
                {
                    _watches[i].Full(D, cx, cy - 6f, size, i % 2 == 0 ? -0.05f : 0.05f);
                }
            }
            if (open) return;
            // Tahta
            float off = growing ? Smooth(_grow / 0.8f) : 0f;
            D.Save();
            D.Translate(cx, cy + off * off * 420f);
            D.Rotate(off * 0.7f);
            D.Alpha = 1f - Smooth((off - 0.6f) / 0.4f);
            for (int k = 0; k < 4; k++)
            {
                D.Rect(-w / 2f, -h / 2f + k * h / 4f, w, h / 4f, C(k % 2 == 0 ? 0x8A5E3A : 0x7E5433));
                D.Rect(-w / 2f, -h / 2f + (k + 1) * h / 4f - 3f, w, 3f, C(Black, 0.25f));
                D.Disc(-w / 2f + 16f, -h / 2f + (k + 0.5f) * h / 4f, 3.5f, C(0x3A2414));
                D.Disc(w / 2f - 16f, -h / 2f + (k + 0.5f) * h / 4f, 3.5f, C(0x3A2414));
            }
            if (next)
            {
                float g = 0.5f + 0.5f * MathF.Sin(Clock * 3.4f);
                D.BoxLine(-w / 2f + 9f, -h / 2f + 9f, w - 18f, h - 18f, 10f, 5f, C(0xF5CD4E, 0.6f + 0.4f * g));
                float r = MathF.Min(w, h) * 0.27f * (1f + 0.05f * g);
                D.Disc(2f, 4f, r, C(Black, 0.3f));
                D.Disc(0f, 0f, r, C(0xE8B830));
                D.Disc(0f, 0f, r * 0.86f, C(0xF5CD4E));
                D.Text("+1", 0f, 0f, (int)(r * 0.95f), C(0x3A2508), 0, false);
            }
            D.Restore();
        }
    }

    /// <summary>
    /// Mobilyacının boya-cam-tabela reyonu: arkada örnek köşe (seçilen boya, cam ya da tabela o an üstünde), önde tezgâhta
    /// ürünler. Dokunulan ürün örnek köşede denenir.
    /// </summary>
    public sealed class MiniBooth : MiniVenue
    {
        private readonly LookPart _part;
        private readonly string _name;
        private readonly IReadOnlyList<LookOption> _options;
        private readonly long[] _costs;
        private readonly MiniWatch[] _watches;
        private int _current, _shown, _before;
        private float _change = 9f;
        private float _bench, _bx, _by, _bw, _bh;

        public Action<int> Picked;

        public MiniBooth(Customer seller, LookPart part, int current, Func<int, long> cost, string shopName, IEnumerable<WatchModel> watches, int seed)
            : base(seller, 17, seed)
        {
            _part = part;
            _options = Looks.Options(part);
            _costs = new long[_options.Count];
            for (int i = 0; i < _costs.Length; i++) _costs[i] = cost(i);
            _current = _shown = _before = current;
            _name = shopName;
            var list = new List<MiniWatch>();
            foreach (var m in watches) if (m != null && list.Count < 4) list.Add(new MiniWatch(m));
            foreach (string id in new[] { "t0_klasik", "t1_kasi_retro", "t1_kasi_dalgic", "t1_svoc_gent" })
                if (list.Count < 4 && Catalog.Get(id) != null) list.Add(new MiniWatch(Catalog.Get(id)));
            while (list.Count < 4) list.Add(new MiniWatch(null));
            _watches = list.ToArray();
        }

        public int Shown => _shown;

        /// <summary>Örnek köşede bunu dene.</summary>
        public void Show(int index)
        {
            if (index == _shown) return;
            _before = _shown;
            _shown = index;
            _change = 0f;
            Play(_part == LookPart.Wall ? MiniSfx.Brush : _part == LookPart.Glass ? MiniSfx.Squeak : MiniSfx.Whoosh, 1f, 0.6f);
        }

        /// <summary>Satın alındı: artık dükkânda bu var.</summary>
        public void Bought(int index)
        {
            _current = index;
            Play(MiniSfx.Fanfare, 1.1f, 0.5f);
            Burst(_bx + _bw / 2f, _by + _bh * 0.4f, 26, 460f, 11f, _options[index].Color, 0xF4C04C, 0xFFFFFF);
            Twinkle(_bx + _bw / 2f, _by + _bh * 0.4f, 10, 180f);
        }

        protected override void Layout()
        {
            float top = -Height / 2f + Top;
            _bench = Height / 2f - 190f;
            _bx = -176f;
            _bw = 662f;
            _bh = Clamp(_bench - 232f - top, 300f, 760f);
            _by = _bench - 206f - _bh;
        }

        private MiniVec ProductAt(int i)
        {
            int n = _options.Count;
            float x0 = -150f, x1 = 500f, step = (x1 - x0) / n;
            return new MiniVec(x0 + step * (i + 0.5f), _bench + 22f);
        }

        protected override void Up(MiniVec p)
        {
            float step = 650f / _options.Count;
            for (int i = 0; i < _options.Count; i++)
            {
                var q = ProductAt(i);
                if (!Hit(p, q.X - step / 2f, q.Y - 200f, step, 330f)) continue;
                Show(i);
                Picked?.Invoke(i);
                return;
            }
        }

        protected override void Tick(float dt)
        {
            base.Tick(dt);
            _change += dt;
        }

        protected override void Draw()
        {
            float top = -Height / 2f;
            D.Rect(-512f, top, 1024f, Height, C(0x5E6E78), C(0x7C8E98));
            for (float y = top; y < _bench; y += 92f) D.Rect(-512f, y, 1024f, 4f, C(Black, 0.08f));
            for (int i = 0; i < 6; i++) D.Rect(-512f + i * 205f, top, 4f, Height, C(Black, 0.07f));

            // Örnek köşenin çerçevesi
            D.Box(_bx - 16f, _by - 16f, _bw + 32f, _bh + 34f, 14f, C(Black, 0.28f));
            D.Box(_bx - 14f, _by - 20f, _bw + 28f, _bh + 34f, 12f, C(0x4A3524));
            switch (_part)
            {
                case LookPart.Glass: GlassBooth(); break;
                case LookPart.Sign: SignBooth(); break;
                default: WallBooth(); break;
            }
            D.BoxLine(_bx - 7f, _by - 7f, _bw + 14f, _bh + 14f, 8f, 14f, C(0x8A5A36));
            D.BoxLine(_bx - 2f, _by - 2f, _bw + 4f, _bh + 4f, 5f, 3f, C(0xE7C895, 0.6f));

            // Satıcı ve tezgâh
            float sw = MathF.Min(400f, (_bench - top - Top) * 0.62f), sx = -346f;
            SellerBust(sx, _bench + 34f, sw);
            D.Rect(-512f, _bench, 1024f, Height, C(0x8A5A36), C(0x6B4226));
            D.Rect(-512f, _bench, 1024f, 44f, C(0xB98552));
            D.Rect(-512f, _bench, 1024f, 6f, C(0xE0B07A));
            D.Rect(-512f, _bench + 44f, 1024f, 10f, C(Black, 0.22f));
            for (int i = 0; i < _options.Count; i++) Product(i);
            D.Box(-492f, _bench + 74f, 300f, 82f, 12f, C(0x4A2E1A));
            D.Text(_part == LookPart.Wall ? "BOYA" : _part == LookPart.Glass ? "CAM" : "TABELA", -342f, _bench + 115f, 40, C(0xF4C04C), 0, true, 270f);
            Bubble(-350f, _bench + 34f - sw * 1.2f + 26f, sx + 6f, 27, 330f);
        }

        // ------------------------------------------------------------------
        //  Örnek köşeler

        private void WallBooth()
        {
            float t = Smooth(_change / 1.1f), floor = _by + _bh * 0.86f;
            int from = _options[_before].Color, to = _options[_shown].Color;
            Paint(_bx, _bw, floor, from, _options[_before].Quality);
            if (t > 0f) Paint(_bx, _bw * t, floor, to, _options[_shown].Quality);
            // Lambri ve yer
            float wains = floor - _bh * 0.13f;
            D.Rect(_bx, wains, _bw, floor - wains, C(0x6B4226));
            D.Rect(_bx, wains, _bw, 7f, C(0xA8743F));
            for (int i = 0; i < 6; i++) D.Box(_bx + 12f + i * _bw / 6f, wains + 16f, _bw / 6f - 24f, floor - wains - 26f, 5f, C(0x5A3520));
            D.Rect(_bx, floor, _bw, _by + _bh - floor, C(0xB27C4C), C(0x8E5F38));
            // Köşedeki eşyalar: duvar rengi neyin yanında nasıl duruyor
            float k = Clamp(_bh / 560f, 0.6f, 1.15f);
            D.Img("Furniture/koltuk", _bx + _bw - 176f * k, floor + 24f, 310f * k, 280f * k, 0f, 1f, 0.5f, 1f);
            D.Img("Furniture/guguklu", _bx + 104f * k, _by + 26f, 150f * k, 331f * k, 0f, 1f, 0.5f, 0f);
            D.Img("Furniture/bitki", _bx + 96f * k, floor + 26f, 118f * k, 184f * k, 0f, 1f, 0.5f, 1f);
            float cx = _bx + _bw * 0.6f, cy = _by + _bh * 0.24f, r = 80f * k;
            D.Disc(cx + 5f, cy + 8f, r, C(Black, 0.22f));
            D.Disc(cx, cy, r, C(0xC9A23B));
            D.Disc(cx, cy, r * 0.84f, C(0xFFF8E8));
            for (int i = 0; i < 12; i++) D.Disc(cx + MathF.Cos(i * Tau / 12f) * r * 0.7f, cy + MathF.Sin(i * Tau / 12f) * r * 0.7f, i % 3 == 0 ? 5f * k : 3f * k, C(0x3A2A1E));
            float a = Clock * 0.5f;
            D.Zig(6f * k, C(0x2A1D15), cx, cy, cx + r * 0.4f, cy - r * 0.22f);
            D.Zig(4.5f * k, C(0x2A1D15), cx, cy, cx - r * 0.3f, cy - r * 0.5f);
            D.Zig(2.5f, C(0xC8372D), cx, cy, cx + MathF.Sin(a) * r * 0.62f, cy - MathF.Cos(a) * r * 0.62f);
            // Rulo
            if (_change < 1.15f)
            {
                float rx = _bx + _bw * t, ry = _by + (wains - _by) * (0.5f + 0.42f * MathF.Sin(_change * 17f));
                D.Zig(7f, C(0xC9CED6), rx + 26f, ry, rx + 60f, ry, rx + 60f, ry + 66f);
                D.Box(rx + 49f, ry + 58f, 22f, 96f, 9f, C(0xC8423A));
                D.Box(rx - 26f, ry - 58f, 52f, 116f, 14f, C(Mul(to, 0.92f)));
                D.Box(rx - 20f, ry - 54f, 14f, 108f, 7f, C(White, 0.25f));
            }
        }

        private void Paint(float x, float w, float floor, int color, int quality)
        {
            D.Rect(x, _by, w, floor - _by, C(Mul(color, 1.06f)), C(Mul(color, 0.9f)));
            if (quality < 2) return;
            for (int i = 0; i < 16; i++)
            {
                float px = _bx + (i * 173f + 40f) % _bw, py = _by + (i * 97f + 30f) % (_bh * 0.68f);
                if (px > x + w) continue;
                D.Star(px, py, 9f + 7f * MathF.Abs(MathF.Sin(Clock * 1.6f + i)), C(0xFFF3C0, 0.65f));
            }
        }

        private void GlassBooth()
        {
            D.Rect(_bx, _by, _bw, _bh, C(0xE9DCC0), C(0xD2BE96));
            float cy = _by + _bh * 0.3f, h = _bh * 0.42f, x = _bx + 34f, w = _bw - 68f;
            for (int i = 0; i < 3; i++)
            {
                float lx = _bx + _bw * (0.2f + i * 0.3f);
                D.Rect(lx - 2.5f, _by, 5f, _bh * 0.1f, C(0x3A2C20));
                D.Poly(C(0x2F6E5E), lx - 14f, _by + _bh * 0.1f, lx + 14f, _by + _bh * 0.1f, lx + 40f, _by + _bh * 0.17f, lx - 40f, _by + _bh * 0.17f);
                D.Poly(C(0xFFF0BE, 0.35f), lx - 36f, _by + _bh * 0.17f, lx + 36f, _by + _bh * 0.17f, lx + 104f, cy, lx - 104f, cy);
            }
            // Tezgâh
            D.Box(x - 10f, cy - 16f, w + 20f, 24f, 8f, C(0xA8743F));
            D.Rect(x, cy + 4f, w, h, C(0x5A1A28), C(0x7A2A3A));
            D.Rect(x, cy + h, w, _by + _bh - cy - h - 26f, C(0x7A4A2C), C(0x5A3520));
            D.Rect(x, cy + h, w, 8f, C(0xB98552));
            for (int i = 0; i < 4; i++) D.Box(x + 14f + i * (w - 12f) / 4f, cy + h + 24f, (w - 12f) / 4f - 18f, MathF.Max(8f, _by + _bh - cy - h - 76f), 6f, C(0x68391F));
            float size = MathF.Min(w / 4f * 0.56f, h * 0.56f);
            bool crystal = _options[_shown].Quality >= 2;
            for (int i = 0; i < 4; i++)
            {
                float wx = x + w * (i + 0.5f) / 4f;
                D.Glow(wx, cy + h * 0.5f, 10f, h * 0.52f, C(0xFFF0BE, crystal ? 0.4f : 0.2f));
                D.Box(wx - size * 0.5f, cy + h - 32f, size, 22f, 10f, C(0xA83A50));
                _watches[i].Full(D, wx, cy + h * 0.5f, size, (i % 2 == 0 ? -1f : 1f) * 0.05f);
            }
            // Cam: eskisi sağa kayar, yenisi soldan gelir
            float t = Smooth(_change / 0.7f);
            Glass(x, cy + 4f, w * t, h, _options[_shown], true);
            if (t < 1f) Glass(x + w * t, cy + 4f, w * (1f - t), h, _options[_before], false);
            if (t < 1f) D.Rect(x + w * t - 4f, cy + 4f, 8f, h, C(White, 0.8f));
            D.BoxLine(x, cy + 4f, w, h, 4f, 7f, C(0xC9A23B));
            if (crystal && t >= 1f)
                for (int i = 0; i < 4; i++) D.Star(x + w * (i + 0.5f) / 4f + size * 0.42f, cy + h * 0.24f, 18f * MathF.Abs(MathF.Sin(Clock * 1.8f + i * 1.3f)), C(0xFFFFFF, 0.9f));
        }

        private void Glass(float x, float y, float w, float h, LookOption o, bool shine)
        {
            if (w <= 1f) return;
            float a = o.Quality == 1 ? 0.42f : o.Quality == 2 ? 0.08f : 0.22f;
            D.Rect(x, y, w, h, C(o.Color, a), C(o.Color, a * 0.8f));
            if (o.Quality == 2 || w < 240f) return;
            float s = shine ? (Clock * 0.12f % 1.4f - 0.2f) * w : w * 0.3f;
            float x0 = x + Clamp(s, 0f, w - 90f);
            D.Poly(C(White, o.Quality == 1 ? 0.16f : 0.2f), x0 + 46f, y, x0 + 86f, y, x0 + 40f, y + h, x0, y + h);
        }

        private void SignBooth()
        {
            // Sokaktan dükkânın önü
            D.Rect(_bx, _by, _bw, _bh, C(0xC9A98A), C(0xB08C6A));
            for (float y = _by; y < _by + _bh - 40f; y += 34f) D.Rect(_bx, y, _bw, 3f, C(Black, 0.07f));
            float sy = _by + _bh * 0.08f, sh = _bh * 0.24f, sx = _bx + 40f, sw = _bw - 80f, floor = _by + _bh - 34f;
            float wy = sy + sh + _bh * 0.17f;
            // Vitrin ve kapı
            D.Rect(_bx + 34f, wy, _bw - 68f, floor - wy, C(0x4A2E1A));
            D.Rect(_bx + 50f, wy + 14f, _bw * 0.58f, floor - wy - 54f, C(0xFFE3A0), C(0xF2B765));
            D.Rect(_bx + _bw * 0.7f, wy + 14f, _bw * 0.2f, floor - wy - 14f, C(0x6B4226));
            D.Rect(_bx + _bw * 0.7f + 16f, wy + 32f, _bw * 0.2f - 32f, (floor - wy) * 0.5f, C(0xFFD98A));
            D.Disc(_bx + _bw * 0.7f + 14f, wy + (floor - wy) * 0.72f, 7f, C(0xF4C04C));
            float ws = MathF.Min(_bw * 0.14f, (floor - wy) * 0.4f);
            for (int i = 0; i < 3; i++) _watches[i].Full(D, _bx + 50f + _bw * 0.58f * (i + 0.5f) / 3f, wy + (floor - wy) * 0.46f, ws, 0f);
            // Tente
            float ay = sy + sh + 14f, ah = _bh * 0.12f;
            for (int i = 0; i < 10; i++)
            {
                float x0 = _bx + 24f + i * (_bw - 48f) / 10f, x1 = x0 + (_bw - 48f) / 10f;
                D.Poly(C(i % 2 == 0 ? 0xB5271F : 0xFFF6E0), x0, ay, x1, ay, x1, ay + ah, x0, ay + ah);
                D.Disc((x0 + x1) / 2f, ay + ah, (x1 - x0) / 2f, C(i % 2 == 0 ? 0xB5271F : 0xFFF6E0));
            }
            D.Rect(_bx, floor, _bw, _by + _bh - floor, C(0x8D8478));
            // Tabela: eskisi iner, yenisi yerine asılır
            float t = _change / 0.9f;
            if (t < 0.45f) Board(sx + sw / 2f, sy + sh / 2f - 420f * Smooth(t / 0.45f), sw, sh, _options[_before], _name, 1f - Smooth((t - 0.25f) / 0.2f), 0f);
            else
            {
                float q = Smooth((t - 0.45f) / 0.55f), swing = t < 1.8f ? MathF.Sin(t * 9f) * 0.03f * MathF.Exp(-(t - 0.45f) * 2f) : 0f;
                Board(sx + sw / 2f, sy + sh / 2f - 260f * (1f - q), sw, sh, _options[_shown], _name, q, swing);
            }
        }

        /// <summary>Dükkân tabelası; ortası (x,y).</summary>
        private void Board(float x, float y, float w, float h, LookOption o, string text, float alpha, float rot)
        {
            D.Save();
            D.Translate(x, y);
            D.Rotate(rot);
            D.Alpha *= Clamp01(alpha);
            float r = h * 0.16f;
            D.Box(-w / 2f + 4f, -h / 2f + 9f, w, h, r, C(Black, 0.35f));
            if (o.Quality == 0)
            {
                D.Box(-w / 2f, -h / 2f, w, h, r, C(o.Color));
                for (int i = 1; i < 4; i++) D.Rect(-w / 2f + 8f, -h / 2f + i * h / 4f, w - 16f, 3f, C(Black, 0.16f));
                D.BoxLine(-w / 2f + 7f, -h / 2f + 7f, w - 14f, h - 14f, r * 0.7f, 4f, C(0xF1E6CF, 0.55f));
            }
            else if (o.Quality == 1)
            {
                D.Box(-w / 2f, -h / 2f, w, h, r, C(Mul(o.Color, 0.8f)));
                D.Box(-w / 2f + 5f, -h / 2f + 5f, w - 10f, h - 10f, r * 0.8f, C(0xE6C27A));
                D.Box(-w / 2f + 9f, -h / 2f + h * 0.4f, w - 18f, h * 0.54f, r * 0.7f, C(o.Color, 0.55f));
                for (int i = 0; i < 4; i++) D.Disc((i % 2 == 0 ? -1f : 1f) * (w / 2f - h * 0.2f), (i < 2 ? -1f : 1f) * (h / 2f - h * 0.2f), h * 0.05f, C(0x7A5A1E));
            }
            else
            {
                D.Box(-w / 2f, -h / 2f, w, h, r, C(0xC9A24A));
                D.Box(-w / 2f + 5f, -h / 2f + 5f, w - 10f, h - 10f, r * 0.8f, C(o.Color));
                D.Zig(2.5f, C(White, 0.12f), -w * 0.4f, -h * 0.4f, -w * 0.2f, h * 0.05f, -w * 0.28f, h * 0.42f);
                D.Zig(2.5f, C(White, 0.1f), w * 0.2f, -h * 0.42f, w * 0.34f, 0f, w * 0.26f, h * 0.42f);
            }
            int ink = o.Quality == 0 ? 0xF1E6CF : o.Quality == 1 ? 0x3A2A12 : 0xE8C46A;
            if (!string.IsNullOrEmpty(text)) D.Text(text, 0f, 0f, (int)(h * 0.44f), C(ink), 0, o.Quality != 1, w - h * 0.6f);
            else
                for (int i = 0; i < 3; i++) D.Rect(-w * 0.28f + i * w * 0.2f, -h * 0.1f, w * 0.15f, h * 0.2f, C(ink, 0.9f));
            if (o.Quality == 2)
            {
                float s = Clock * 0.35f % 1f;
                D.Star(-w * 0.4f + s * w * 0.8f, -h * 0.18f, h * 0.22f * MathF.Sin(s * MathF.PI), C(0xFFF6D8, 0.9f));
            }
            D.Restore();
        }

        // ------------------------------------------------------------------
        //  Tezgâhtaki ürünler

        private void Product(int i)
        {
            var o = _options[i];
            var p = ProductAt(i);
            bool sel = i == _shown;
            float step = 650f / _options.Count, y = p.Y - (sel ? 12f + 3f * MathF.Sin(Clock * 4f) : 0f);
            D.Poly(C(Black, 0.2f), p.X - step * 0.36f, p.Y + 2f, p.X + step * 0.36f, p.Y + 2f, p.X + step * 0.42f, p.Y + 12f, p.X - step * 0.42f, p.Y + 12f);
            if (sel) D.Glow(p.X, y - 60f, 20f, 110f, C(0xFFE9A8, 0.55f));
            if (_part == LookPart.Wall) Can(p.X, y, step * 0.8f, o);
            else if (_part == LookPart.Glass) Pane(p.X, y, step * 0.62f, o);
            else Board(p.X, y - 54f, step * 0.86f, 96f, o, "", 1f, 0f);
            bool cur = i == _current;
            string text = cur ? _part == LookPart.Wall ? "SENDE" : _part == LookPart.Glass ? "TAKILI" : "ASILI" : _costs[i] > 0 ? Money.Format(_costs[i]) : "BEDAVA";
            Tag(p.X, _bench + 86f, text, cur ? 2 : sel ? 1 : 0, _options.Count > 4 ? 19 : 26, step - 6f);
            // Şıklık yıldızları
            for (int q = 0; q < o.Quality; q++) D.Img("Icons/star", p.X + (q - (o.Quality - 1) / 2f) * 32f, _bench + 134f, 30f, 30f, 0f, 1f, 0.5f, 0.5f, 1f, 1f, C(0xF5CD4E));
        }

        private void Can(float x, float y, float w, LookOption o)
        {
            float h = w * 1.08f;
            D.Arc(x, y - h * 0.94f, w * 0.44f, 4f, -MathF.PI, 0f, C(0x98A2AE));
            D.Box(x - w / 2f, y - h, w, h, 9f, C(0xC9CED6));
            D.Rect(x - w / 2f + w * 0.7f, y - h + 6f, w * 0.18f, h - 12f, C(White, 0.4f));
            D.Rect(x - w / 2f, y - h * 0.78f, w, h * 0.56f, C(o.Color));
            D.Rect(x - w / 2f, y - h * 0.78f, w, 4f, C(White, 0.4f));
            D.Rect(x - w / 2f, y - h * 0.26f, w, 4f, C(Black, 0.2f));
            D.Box(x - w / 2f - 3f, y - h - 5f, w + 6f, 13f, 6f, C(0xE6EAEE));
            // Kapaktan akan boya
            D.Box(x - w * 0.3f, y - h - 2f, w * 0.36f, h * 0.2f, 8f, C(o.Color));
            D.Box(x - w * 0.2f, y - h, w * 0.12f, h * 0.34f, 6f, C(o.Color));
            if (o.Quality >= 2) D.Star(x + w * 0.14f, y - h * 0.5f, 15f + 5f * MathF.Sin(Clock * 3f), C(0xFFF6D8));
        }

        private void Pane(float x, float y, float w, LookOption o)
        {
            float h = 134f;
            D.Box(x - w * 0.42f, y - 14f, w * 0.84f, 15f, 5f, C(0x6B4226));
            D.Poly(C(o.Color, o.Quality == 1 ? 0.85f : 0.62f), x - w / 2f + 16f, y - h, x + w / 2f + 8f, y - h, x + w / 2f - 8f, y - 8f, x - w / 2f, y - 8f);
            D.Zig(4f, C(White, 0.9f), x - w / 2f + 16f, y - h, x + w / 2f + 8f, y - h, x + w / 2f - 8f, y - 8f, x - w / 2f, y - 8f, x - w / 2f + 16f, y - h);
            D.Poly(C(White, 0.45f), x - w * 0.1f, y - h + 5f, x + w * 0.06f, y - h + 5f, x - w * 0.12f, y - 12f, x - w * 0.28f, y - 12f);
            if (o.Quality >= 2)
                for (int i = 0; i < 3; i++) D.Star(x + (i - 1) * w * 0.3f, y - h * (0.4f + 0.22f * (i % 2)), 14f * MathF.Abs(MathF.Sin(Clock * 2f + i)), C(0xFFFFFF));
        }
    }
}
