using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Toptancının deposu: çelik rafta kutusu açık duran günün saatleri. Dokunulan kutu öne çıkar; alınan kutu kapanır,
    /// raftan inip el arabasına konur.
    /// </summary>
    public sealed class MiniDepot : MiniVenue
    {
        private sealed class Offer
        {
            public MiniWatch Watch;
            public string Brand;
            public long Price;
            public int Color;
            public bool Sold;
        }

        private readonly List<Offer> _offers = new List<Offer>();
        private float _y0, _y1, _row, _floor;
        private int _fly = -1;
        private float _flyT;

        public int Selected { get; private set; } = -1;
        public Action<int> Picked;

        public MiniDepot(Customer seller, IList<SupplierOffer> offers, int seed) : base(seller, 24, seed)
        {
            foreach (var o in offers)
            {
                var m = o.Model;
                _offers.Add(m == null ? null : new Offer
                {
                    Watch = new MiniWatch(m), Brand = m.BrandLabel, Price = o.price, Color = (int)Catalog.TierColor(m.Tier), Sold = o.sold,
                });
            }
        }

        public void Select(int index) => Selected = index;

        /// <summary>Alındı: kutu kapanıp el arabasına gider.</summary>
        public void Take(int index)
        {
            if (index < 0 || index >= _offers.Count || _offers[index] == null) return;
            if (_fly >= 0) _offers[_fly].Sold = true;
            _fly = index;
            _flyT = 0f;
        }

        protected override void Layout()
        {
            float strip = Clamp(Height * 0.27f, 280f, 410f);
            _y0 = -Height / 2f + Top + 26f;
            _y1 = Height / 2f - strip;
            _row = (_y1 - _y0) / 2f;
            _floor = Height / 2f - 46f;
        }

        private MiniVec Bay(int i) => new MiniVec(i % 2 == 0 ? -240f : 240f, _y0 + _row * (i / 2 + 1) - 42f);

        private float BoxH => _row * 0.72f;

        protected override void Up(MiniVec p)
        {
            for (int i = 0; i < _offers.Count && i < 4; i++)
            {
                if (_offers[i] == null) continue;
                var b = Bay(i);
                if (!Hit(p, b.X - 236f, b.Y - _row + 42f, 472f, _row)) continue;
                Selected = i;
                Play(MiniSfx.Pop, 1f + i * 0.06f, 0.5f);
                Picked?.Invoke(i);
                return;
            }
        }

        protected override void Tick(float dt)
        {
            base.Tick(dt);
            if (_fly < 0) return;
            float was = _flyT;
            _flyT += dt;
            if (was < 0.28f && _flyT >= 0.28f) Play(MiniSfx.Tick, 0.8f, 0.9f);
            if (was < 0.45f && _flyT >= 0.45f) Play(MiniSfx.Whoosh, 1f, 0.6f);
            if (_flyT < 1.15f) return;
            _offers[_fly].Sold = true;
            var t = Stack(SoldCount - 1);
            _fly = -1;
            Play(MiniSfx.Thud, 1f, 0.9f);
            Shake = 6f;
            Burst(t.X, t.Y, 12, 260f, 8f, 0xE7C895, 0xC99562, 0xFFFFFF);
            Twinkle(t.X, t.Y - 40f, 6, 60f);
        }

        private int SoldCount
        {
            get
            {
                int n = 0;
                foreach (var o in _offers) if (o != null && o.Sold) n++;
                return n;
            }
        }

        private MiniVec Stack(int i) => new MiniVec(346f, _floor - 26f - i * 58f);

        // ------------------------------------------------------------------

        protected override void Draw()
        {
            float top = -Height / 2f;
            // Sac duvar, tavan kirişi, sarkan lambalar
            D.Rect(-512f, top, 1024f, Height, C(0x5B6B74), C(0x7F9099));
            for (float x = -512f; x < 512f; x += 32f)
            {
                D.Rect(x, top, 12f, Height, C(Black, 0.07f));
                D.Rect(x + 12f, top, 4f, Height, C(White, 0.06f));
            }
            for (int i = 0; i < 2; i++)
            {
                float lx = i == 0 ? -240f : 240f, ly = _y0 - 18f;
                D.Rect(lx - 3f, top, 6f, ly - top - 20f, C(0x22282C));
                D.Poly(C(0x2F3A40), lx - 18f, ly - 26f, lx + 18f, ly - 26f, lx + 62f, ly, lx - 62f, ly);
                D.Glow(lx, ly + 4f, 14f, 90f, C(0xFFF0BE, 0.7f));
                D.Poly(C(0xFFF0BE, 0.12f), lx - 56f, ly, lx + 56f, ly, lx + 230f, _y1, lx - 230f, _y1);
            }
            // Zemin
            D.Rect(-512f, _y1 + 20f, 1024f, Height, C(0x8A8C88), C(0x6A6C69));
            D.Rect(-512f, _y1 + 20f, 1024f, 8f, C(Black, 0.2f));
            for (int i = -9; i < 9; i++)
            {
                float x = i * 64f;
                D.Poly(C(i % 2 == 0 ? 0xE8B830 : 0x2B2B2B, 0.75f), x, _floor + 14f, x + 64f, _floor + 14f, x + 44f, _floor + 32f, x - 20f, _floor + 32f);
            }

            // Raf
            D.Rect(-500f, _y0 - 6f, 1000f, _y1 - _y0 + 6f, C(0x2B343A, 0.72f));
            for (int r = 0; r < 2; r++) Shelf(_y0 + _row * (r + 1) - 42f);
            foreach (float x in new[] { -506f, -13f, 480f })
            {
                D.Rect(x, _y0 - 26f, 26f, _y1 - _y0 + 70f, C(0x2F62A8));
                D.Rect(x + 3f, _y0 - 26f, 5f, _y1 - _y0 + 70f, C(0x6D9BD8));
                for (float y = _y0 - 10f; y < _y1 + 20f; y += 34f) D.Box(x + 10f, y, 9f, 15f, 4f, C(0x17324F));
            }
            for (int i = 0; i < _offers.Count && i < 4; i++) if (i != Selected) Bay(i, false);
            if (Selected >= 0 && Selected < 4 && Selected < _offers.Count) Bay(Selected, true);
            for (int i = 0; i < _offers.Count && i < 4; i++)
            {
                var o = _offers[i];
                if (o == null) continue;
                var b = Bay(i);
                Tag(b.X, b.Y + 21f, o.Sold ? "ALINDI" : i == _fly ? "SENİN" : Money.Format(o.Price), o.Sold || i == _fly ? 2 : i == Selected ? 1 : 0, 29, 330f);
            }

            Trolley();
            float strip = Height / 2f - _y1, w = Clamp(strip * 0.98f, 270f, 380f), sy = Height / 2f + 6f;
            SellerBust(-352f, sy, w);
            SideBubble(-352f + w * 0.36f, sy - w * 0.8f, 28, 440f);
            if (_fly >= 0) Fly();
        }

        private void Shelf(float y)
        {
            D.Rect(-490f, y, 980f, 10f, C(0xC9A06A));
            D.Rect(-490f, y + 8f, 980f, 32f, C(0xD9702A));
            D.Rect(-490f, y + 8f, 980f, 6f, C(0xF29A52));
            D.Rect(-490f, y + 40f, 980f, 10f, C(Black, 0.3f));
        }

        private void Bay(int i, bool sel)
        {
            var o = _offers[i];
            if (o == null) return;
            var b = Bay(i);
            float h = BoxH;
            // Arkadaki kapalı kutular
            float cw = MathF.Min(150f, h * 0.62f), side = i % 2 == 0 ? 1f : -1f;
            Carton(b.X + side * 158f, b.Y, cw, h * 0.42f, null, 0xB98552, 0.9f);
            Carton(b.X + side * 150f, b.Y - h * 0.42f, cw * 0.86f, h * 0.34f, null, 0xC99562, 0.86f);
            float x = b.X - side * 40f;
            if (o.Sold || i == _fly && _flyT > 0.45f)
            {
                D.Box(x - h * 0.4f, b.Y - 10f, h * 0.8f, 10f, 5f, C(White, 0.08f));
                D.Text("YERİ BOŞALDI", x, b.Y - h * 0.4f, 24, C(White, 0.35f), 0, false, h * 0.9f);
                return;
            }
            float k = sel ? 1.1f + 0.012f * MathF.Sin(Clock * 3f) : 1f;
            if (sel)
            {
                D.Glow(x, b.Y - h * 0.5f, h * 0.2f, h * 0.95f, C(0xFFE9A8, 0.55f));
                D.Box(x - h * 0.56f, b.Y - 4f, h * 1.12f, 12f, 6f, C(Black, 0.35f));
            }
            Watchbox(x, b.Y + (sel ? 5f : 0f), h * k, o, i == _fly ? Clamp01(_flyT / 0.3f) : 0f, sel ? 1f : 0.9f);
        }

        /// <summary>Saat kutusu: kapağı arkaya açık, içinde saat. (x,y) alt ortası; close 0-1 kapanış.</summary>
        private void Watchbox(float x, float y, float h, Offer o, float close, float light)
        {
            float w = h * 0.94f, lip = h * 0.24f;
            int body = Mul(o.Color, 0.62f * light), edge = Mul(o.Color, 0.9f * light);
            D.Box(x - w / 2f + 4f, y - h + 6f, w, h, 12f, C(Black, 0.28f));
            D.Box(x - w / 2f, y - h, w, h, 12f, C(body));
            D.Box(x - w / 2f + 9f, y - h + 9f, w - 18f, h - lip - 6f, 8f, C(Mul(0xF6EDDA, light)));
            D.Rect(x - w / 2f + 9f, y - lip - 26f, w - 18f, 26f, C(Mul(0xE2D3B4, light)));
            D.Glow(x, y - h * 0.58f, 8f, h * 0.34f, C(White, 0.5f));
            float ww = h * 0.46f;
            D.Box(x - ww * 0.42f, y - lip - 14f, ww * 0.84f, 18f, 9f, C(Black, 0.14f));
            if (close < 0.9f) o.Watch.Full(D, x, y - h * 0.53f + 6f, ww, 0f);
            if (close > 0f) D.Box(x - w / 2f, y - h, w, (h - lip) * Smooth(close) + 8f, 12f, C(Mul(body, 1.12f)));
            D.Box(x - w / 2f - 6f, y - lip, w + 12f, lip, 9f, C(edge));
            D.Rect(x - w / 2f - 2f, y - lip + 4f, w + 4f, 5f, C(White, 0.28f));
            D.Box(x - w * 0.3f, y - lip * 0.74f, w * 0.6f, lip * 0.54f, 6f, C(0xF4D27A));
            D.Text(o.Brand, x, y - lip * 0.47f, (int)MathF.Max(14f, lip * 0.4f), C(0x4A2E0A), 0, false, w * 0.56f);
        }

        private void Parcel(float x, float y, float w, float h, Offer o)
        {
            D.Box(x - w / 2f + 3f, y - h + 5f, w, h, 8f, C(Black, 0.25f));
            D.Box(x - w / 2f, y - h, w, h, 8f, C(Mul(o.Color, 0.68f)));
            D.Rect(x - w / 2f, y - h * 0.62f, w, 4f, C(Black, 0.25f));
            D.Rect(x - w / 2f + 4f, y - h + 5f, w - 8f, 4f, C(White, 0.3f));
            D.Text(o.Brand, x, y - h * 0.3f, (int)(h * 0.32f), C(0xF9E2A0), 0, false, w - 20f);
        }

        /// <summary>El arabası: bugün alınan kutular üstüne dizilir.</summary>
        private void Trolley()
        {
            float x = 346f, y = _floor;
            D.Poly(C(Black, 0.2f), x - 130f, y + 4f, x + 130f, y + 4f, x + 150f, y + 18f, x - 110f, y + 18f);
            float up = MathF.Min(300f, Height / 2f - _y1 - 92f);
            foreach (float s in new[] { -1f, 1f })
                D.Zig(11f, C(0xC8423A), x + s * 74f, y - 16f, x + s * 74f, y - up + 24f, x + s * 40f, y - up);
            D.Zig(11f, C(0xC8423A), x - 40f, y - up, x + 40f, y - up);
            for (int i = 1; i < 4; i++) D.Rect(x - 70f, y - up * i / 4.2f, 140f, 7f, C(0x9E322B));
            D.Box(x - 112f, y - 24f, 224f, 13f, 5f, C(0x3A3F44));
            foreach (float s in new[] { -1f, 1f })
            {
                D.Disc(x + s * 84f, y - 4f, 25f, C(0x23262A));
                D.Disc(x + s * 84f, y - 4f, 12f, C(0xC9CED6));
                D.Disc(x + s * 84f, y - 4f, 4.5f, C(0x5A6068));
            }
            int n = 0;
            foreach (var o in _offers)
            {
                if (o == null || !o.Sold) continue;
                var p = Stack(n);
                Parcel(p.X + (n % 2 == 0 ? -4f : 6f), p.Y, 176f, 56f, o);
                n++;
            }
            if (n == 0 && _fly < 0) D.Text("SENİN ARABAN", x, y - 50f, 22, C(White, 0.75f), 0, true, 200f);
        }

        private void Fly()
        {
            if (_flyT < 0.45f) return;
            var o = _offers[_fly];
            var a = Bay(_fly);
            var b = Stack(SoldCount);
            float t = Smooth((_flyT - 0.45f) / 0.7f), h = BoxH;
            float x = Lerp(a.X - (_fly % 2 == 0 ? 40f : -40f), b.X, t), y = Lerp(a.Y, b.Y, t) - MathF.Sin(t * MathF.PI) * 150f;
            D.Save();
            D.Translate(x, y);
            D.Rotate(MathF.Sin(t * MathF.PI) * 0.25f);
            Parcel(0f, 0f, Lerp(h * 0.94f, 176f, t), Lerp(h, 56f, t), o);
            D.Restore();
        }
    }

    /// <summary>
    /// Toptancının atölye reyonu: her rafta bir malzeme, soldan sağa beş kalite. Dokunulan ürün sepete düşer; soldaki
    /// levhada o işin aleti durur. Önde tezgâh: sepet ve hediye kutuları.
    /// </summary>
    public sealed class MiniSupply : MiniVenue
    {
        private struct Flying
        {
            public int Slot;
            public float T;
        }

        /// <summary>Rafların sırası: aletlerin açılma sırası.</summary>
        private static readonly WatchDefect[] Kinds = { WatchDefect.Kirli, WatchDefect.KayisEski, WatchDefect.Cizik, WatchDefect.Bozuk };
        private static readonly string[] KindTitles = { "TEMİZLİK", "KAYIŞ", "POLİSAJ", "TAMİR" };

        private readonly int[] _basket;
        private readonly List<Flying> _flying = new List<Flying>();
        private readonly int[] _stock = new int[Repairs.SupplySlots], _need = new int[Repairs.SupplySlots], _tools = new int[4];
        private int _gifts;
        private float _y0, _row, _counter, _bump = 9f, _paid = 9f, _giftT = 9f;

        /// <summary>Seçili malzeme (Repairs.SupplySlot).</summary>
        public int Selected;
        public Action<int> Picked;
        public Action<ToolDef> ToolPicked;
        public Action GiftPicked;

        public MiniSupply(Customer seller, int[] basket, int seed) : base(seller, 22, seed)
        {
            _basket = basket;
        }

        /// <summary>Atölyedeki stok, eksikler ve aletler (0 kilitli, 1 satılık, 2 atölyede).</summary>
        public void Update(ShopGame g)
        {
            for (int i = 0; i < Repairs.SupplySlots; i++)
            {
                var defect = Repairs.All[i / Repairs.SupplyGrades].Defect;
                int grade = i % Repairs.SupplyGrades;
                _stock[i] = g.SupplyCount(defect, grade);
                _need[i] = Math.Max(0, g.WatchesNeeding(defect, grade) - _stock[i]);
            }
            for (int k = 0; k < 4; k++)
            {
                var tool = Repairs.ToolFor(Kinds[k]);
                _tools[k] = tool == null || g.HasTool(tool.Id) ? 2 : g.ToolUnlocked(tool) ? 1 : 0;
            }
            _gifts = g.State.giftBoxes;
        }

        /// <summary>Ürün raftan sepete uçar.</summary>
        public void Drop(int slot)
        {
            _flying.Add(new Flying { Slot = slot });
            Play(MiniSfx.Pop, 1f + slot % 5 * 0.05f, 0.6f);
        }

        /// <summary>Kasada ödendi: sepet boşalır.</summary>
        public void Pay()
        {
            _paid = 0f;
            _flying.Clear();
            Play(MiniSfx.Ding, 1f, 1f);
            Burst(BasketX, _counter - 40f, 24, 420f, 10f, 0xF4C04C, 0xFFF3C0, 0x7CE09D);
        }

        public void GiftBought()
        {
            _giftT = 0f;
            Play(MiniSfx.Star, 1.1f, 0.7f);
            Twinkle(GiftX, _counter - 50f, 8, 70f);
        }

        private const float ShelfLeft = -318f, Col = 163f, BasketX = 40f, GiftX = 372f;

        protected override void Layout()
        {
            float counter = Clamp(Height * 0.24f, 268f, 360f);
            _counter = Height / 2f - counter * 0.31f;
            _y0 = -Height / 2f + Top + 58f;
            _row = (Height / 2f - counter - _y0) / 4f;
        }

        private MiniVec ProductAt(int k, int grade) => new MiniVec(ShelfLeft + Col * (grade + 0.5f), _y0 + _row * (k + 1) - 40f);

        private static int SlotOf(int k, int grade) => Repairs.SupplySlot(Kinds[k], grade);

        protected override void Up(MiniVec p)
        {
            if (Hit(p, GiftX - 120f, _counter - 130f, 250f, 240f))
            {
                GiftPicked?.Invoke();
                return;
            }
            if (p.Y < _y0 || p.Y > _y0 + _row * 4f) return;
            int k = (int)Clamp((p.Y - _y0) / _row, 0f, 3f);
            if (p.X < ShelfLeft)
            {
                var tool = Repairs.ToolFor(Kinds[k]);
                if (tool != null) ToolPicked?.Invoke(tool);
                return;
            }
            int grade = (int)Clamp((p.X - ShelfLeft) / Col, 0f, 4f);
            Selected = SlotOf(k, grade);
            Picked?.Invoke(Selected);
        }

        protected override void Tick(float dt)
        {
            base.Tick(dt);
            _bump += dt;
            _paid += dt;
            _giftT += dt;
            for (int i = _flying.Count - 1; i >= 0; i--)
            {
                var f = _flying[i];
                f.T += dt / 0.42f;
                _flying[i] = f;
                if (f.T < 1f) continue;
                _flying.RemoveAt(i);
                _bump = 0f;
                Play(MiniSfx.Tick, 0.9f, 0.7f);
            }
        }

        // ------------------------------------------------------------------

        protected override void Draw()
        {
            float top = -Height / 2f;
            D.Rect(-512f, top, 1024f, Height, C(0x6B4A30), C(0x553820));
            for (int i = 0; i < 9; i++) D.Rect(-512f + i * 128f, top, 5f, Height, C(Black, 0.16f));
            // Kalite başlıkları
            for (int gr = 0; gr < 5; gr++)
            {
                float x = ShelfLeft + Col * (gr + 0.5f);
                D.Box(x - Col / 2f + 6f, _y0 - 46f, Col - 12f, 38f, 12f, C(Mul((int)Catalog.TierColor((WatchTier)gr), 0.86f)));
                D.Text(Crafting.UpperTr(Repairs.SupplyGradeName(gr)), x, _y0 - 27f, 21, C(White), 0, true, Col - 22f);
            }
            for (int k = 0; k < 4; k++) Row(k);
            Counter();
            foreach (var f in _flying)
            {
                int kind = Array.IndexOf(Kinds, Repairs.All[f.Slot / 5].Defect);
                var a = ProductAt(kind, f.Slot % 5);
                float t = Smooth(f.T), size = Lerp(MathF.Min(Col * 0.84f, _row * 0.68f), 84f, t);
                D.Save();
                D.Translate(Lerp(a.X, BasketX, t), Lerp(a.Y - size / 2f, _counter - 60f, t) - MathF.Sin(t * MathF.PI) * 90f);
                D.Rotate(t * 1.4f);
                Goods(Kinds[kind], 0f, 0f, size, Accent(f.Slot % 5));
                D.Restore();
            }
        }

        private static int Accent(int grade) => (int)Catalog.TierColor((WatchTier)grade);

        private void Row(int k)
        {
            float y = _y0 + _row * k, shelf = y + _row - 40f;
            bool usable = _tools[k] == 2;
            D.Rect(ShelfLeft - 4f, y, 830f, _row, C(0x2F1D12), C(0x24160D));
            D.Glow(ShelfLeft + 410f, y + 14f, 40f, 420f, C(0xFFE9A8, 0.1f));
            float size = MathF.Min(Col * 0.84f, _row * 0.68f);
            for (int gr = 0; gr < 5; gr++)
            {
                int slot = SlotOf(k, gr);
                var p = ProductAt(k, gr);
                bool sel = slot == Selected;
                if (sel)
                {
                    D.Box(p.X - Col / 2f + 5f, y + 7f, Col - 10f, _row - 50f, 14f, C(0xF5CD4E, 0.2f));
                    D.BoxLine(p.X - Col / 2f + 6f, y + 8f, Col - 12f, _row - 52f, 13f, 4f, C(0xF5CD4E, 0.75f + 0.25f * MathF.Sin(Clock * 4f)));
                }
                // Arkada sıradaki ürün, önde alınacak olan
                D.Save();
                D.Alpha = usable ? 1f : 0.7f;
                D.Save();
                D.Alpha *= 0.45f;
                Goods(Kinds[k], p.X + size * 0.2f, p.Y - size * 0.53f, size * 0.86f, Accent(gr));
                D.Restore();
                Goods(Kinds[k], p.X - size * 0.06f, p.Y - size * 0.48f - (sel ? 4f : 0f), size, Accent(gr));
                D.Restore();
                if (_need[slot] > 0)
                {
                    float q = 1f + 0.05f * MathF.Sin(Clock * 5f);
                    float w = 104f * q;
                    D.Box(p.X - w / 2f, y + 10f, w, 32f * q, 10f, C(0xE8622A));
                    D.Text(_need[slot] + " LAZIM", p.X, y + 10f + 16f * q, 20, C(White), 0, false, w - 8f);
                }
                if (_stock[slot] > 0)
                {
                    float bx = p.X + Col / 2f - 32f, by = shelf - 24f;
                    D.Disc(bx, by, 22f, C(0x14100C, 0.85f));
                    D.Ring(bx, by, 21f, 21f, 3f, C(0x7CE09D));
                    D.Text(_stock[slot] > 99 ? "99+" : _stock[slot].ToString(), bx, by, _stock[slot] > 99 ? 16 : 21, C(White), 0, false, 38f);
                }
            }
            // Raf tahtası ve fiyat şeridi
            D.Rect(ShelfLeft - 4f, shelf, 830f, 40f, C(0x9A6A3E));
            D.Rect(ShelfLeft - 4f, shelf, 830f, 6f, C(0xC98F56));
            D.Rect(ShelfLeft - 4f, shelf + 40f, 830f, 8f, C(Black, 0.35f));
            for (int gr = 0; gr < 5; gr++)
            {
                int slot = SlotOf(k, gr);
                float x = ShelfLeft + Col * (gr + 0.5f);
                D.Box(x - Col / 2f + 9f, shelf + 8f, Col - 18f, 28f, 6f, C(slot == Selected ? 0xF4C04C : 0xFFF7E2));
                D.Rect(x - Col / 2f + 9f, shelf + 14f, 6f, 16f, C(Accent(gr)));
                D.Text(Money.Format(Repairs.SupplyPrice(Kinds[k], gr)), x + 2f, shelf + 22f, 21, C(0x3A2410), 0, false, Col - 34f);
            }
            ToolBoard(k, y);
        }

        /// <summary>Soldaki levha: işin adı ve aleti.</summary>
        private void ToolBoard(int k, float y)
        {
            float x = -506f, w = 178f, h = _row - 6f, cx = x + w / 2f;
            var tool = Repairs.ToolFor(Kinds[k]);
            int state = _tools[k];
            int edge = state == 2 ? 0x3FA563 : state == 1 ? 0xE8B830 : 0x8A7A68;
            D.Box(x + 3f, y + 6f, w, h, 14f, C(Black, 0.3f));
            D.Box(x, y, w, h, 14f, C(0xC9A06A));
            D.Box(x + 6f, y + 6f, w - 12f, h - 12f, 10f, C(0xB98A54));
            for (float px = x + 22f; px < x + w - 10f; px += 27f)
                for (float py = y + 52f; py < y + h - 46f; py += 27f) D.Disc(px, py, 2.6f, C(0x7A5630, 0.6f));
            D.Box(x + 6f, y + 6f, w - 12f, 38f, 10f, C(0x4A2E1A));
            D.Text(KindTitles[k], cx, y + 25f, 24, C(0xF6E3B0), 0, false, w - 26f);
            float s = Clamp(h - 104f, 44f, 104f), cy = y + 46f + (h - 88f) / 2f;
            string icon = tool == null ? "sparkle" : tool.Icon;
            if (state == 1) D.Glow(cx, cy, 10f, s * 0.95f, C(0xFFF0BE, 0.6f + 0.25f * MathF.Sin(Clock * 4f)));
            D.Img("Icons/" + icon, cx + 2f, cy + 4f, s, s, 0f, 0.35f, 0.5f, 0.5f, 1f, 1f, C(Black));
            D.Img("Icons/" + icon, cx, cy, s, s, 0f, state == 0 ? 0.55f : 1f, 0.5f, 0.5f, 1f, 1f, C(state == 0 ? 0x6E5A44 : 0x3A2414));
            if (state == 0) Lock(cx + s * 0.3f, cy + s * 0.16f, 0.95f);
            string text = tool == null ? "ALET İSTEMEZ" : state == 2 ? "ALETİN VAR" : state == 1 ? Money.Format(tool.Cost) : "KİLİTLİ";
            D.Box(x + 6f, y + h - 42f, w - 12f, 36f, 10f, C(edge));
            D.Text(text, cx, y + h - 24f, 21, C(state == 1 ? 0x3A2508 : White), 0, false, w - 24f);
        }

        private void Counter()
        {
            float y = _counter, bottom = Height / 2f;
            float sw = (y + 14f - _y0 - _row * 4f) / 1.18f;
            D.Rect(-512f, _y0 + _row * 4f + 8f, 1024f, bottom, C(0x3A2417), C(0x2E1C11));
            SellerBust(-404f, y + 22f, sw);
            D.Rect(-512f, y, 1024f, bottom - y, C(0x8A5A36), C(0x5E3A20));
            D.Rect(-512f, y, 1024f, 30f, C(0xB98552));
            D.Rect(-512f, y, 1024f, 5f, C(0xE0B07A));
            D.Rect(-512f, y + 30f, 1024f, 8f, C(Black, 0.22f));
            Basket(y + 20f);
            Gifts(y + 16f);
            SideBubble(-404f + sw * 0.4f, y - sw * 0.62f, 25, 400f, 4.5f);
        }

        private void Basket(float y)
        {
            int total = 0;
            foreach (int n in _basket) total += n;
            total -= _flying.Count;
            float fit = MathF.Min(1f, (y - _y0 - _row * 4f - 14f) / 204f);
            float bump = 1f + 0.08f * MathF.Exp(-_bump * 7f) * MathF.Cos(_bump * 22f), w = 300f, h = 96f;
            D.Save();
            D.Translate(BasketX, y);
            D.Scale(fit / bump, fit * bump);
            D.Poly(C(Black, 0.25f), -w * 0.46f, -2f, w * 0.5f, -2f, w * 0.54f, 10f, -w * 0.42f, 10f);
            D.Arc(0f, -h + 4f, w * 0.36f, 9f, -MathF.PI, 0f, C(0x2B2B2B));
            // Sepetteki ürünler
            int drawn = 0;
            for (int i = 0; i < _basket.Length && drawn < 7; i++)
                for (int c = 0; c < _basket[i] && c < 2 && drawn < 7 && drawn < total; c++, drawn++)
                {
                    float x = (drawn % 4 - 1.5f) * 62f + (drawn >= 4 ? 30f : 0f), py = drawn >= 4 ? -h - 6f : -h + 22f;
                    D.Save();
                    D.Translate(x, py);
                    D.Rotate((drawn * 37 % 11 - 5) * 0.05f);
                    Goods(Repairs.All[i / 5].Defect, 0f, 0f, 88f, Accent(i % 5));
                    D.Restore();
                }
            D.Poly(C(0xC8423A), -w / 2f, -h + 22f, w / 2f, -h + 22f, w * 0.42f, 0f, -w * 0.42f, 0f);
            for (int i = 0; i < 9; i++)
            {
                float t = i / 8f - 0.5f;
                D.Zig(5f, C(0x9E322B), t * w * 0.94f, -h + 26f, t * w * 0.8f, -4f);
            }
            D.Rect(-w * 0.46f, -h + 52f, w * 0.92f, 5f, C(0x9E322B));
            D.Box(-w / 2f - 6f, -h + 12f, w + 12f, 16f, 8f, C(0xE2524A));
            if (total > 0)
            {
                D.Disc(w / 2f - 6f, -h + 4f, 30f, C(0x3A2508));
                D.Disc(w / 2f - 6f, -h + 4f, 27f, C(0xF4C04C));
                D.Text(total > 99 ? "99+" : total.ToString(), w / 2f - 6f, -h + 4f, total > 99 ? 20 : 28, C(0x3A2508), 0, false, 50f);
            }
            else D.Text(_paid < 2.5f ? "TEŞEKKÜRLER!" : "SEPET BOŞ", 0f, -h / 2f + 16f, 25, C(0xFFF3E0), 0, true, w * 0.7f);
            D.Restore();
        }

        private void Gifts(float y)
        {
            float pop = 1f + 0.12f * MathF.Exp(-_giftT * 5f) * MathF.Cos(_giftT * 16f);
            D.Save();
            D.Translate(GiftX, y);
            D.Scale(pop, pop);
            Gift(-52f, 0f, 74f, 0xE07AA0);
            Gift(38f, 0f, 74f, 0x6C8FD8);
            Gift(-8f, -58f, 66f, 0xF2C14E);
            D.Restore();
            Tag(GiftX, y + 34f, ShopGame.GiftBoxPack + " KUTU " + Money.Format(ShopGame.GiftBoxPackCost), 0, 23, 250f);
            if (_gifts > 0) Tag(GiftX + 84f, y - 96f, _gifts + " VAR", 2, 18);
        }

        private void Gift(float x, float y, float w, int c)
        {
            float h = w * 0.78f;
            D.Box(x - w / 2f, y - h, w, h, 5f, C(c));
            D.Box(x - w / 2f - 4f, y - h, w + 8f, h * 0.26f, 5f, C(Mul(c, 1.12f)));
            D.Rect(x - w * 0.08f, y - h, w * 0.16f, h, C(0xFFF6E0));
            D.Arc(x - w * 0.13f, y - h - 7f, w * 0.12f, 6f, 0f, Tau, C(0xFFF6E0));
            D.Arc(x + w * 0.13f, y - h - 7f, w * 0.12f, 6f, 0f, Tau, C(0xFFF6E0));
        }

        // ------------------------------------------------------------------
        //  Malzeme çizimleri (Views/SupplyArt ile aynı)

        /// <summary>Malzeme: (x,y) ortası, size kare boyu, accent kalitenin rengi.</summary>
        private void Goods(WatchDefect kind, float x, float y, float size, int accent)
        {
            float s = size / 200f;
            D.Save();
            D.Translate(x, y);
            D.Scale(s, s);
            switch (kind)
            {
                case WatchDefect.Kirli:
                    B(0xC7E4F0, 26f, 104f, 124f, 0f, -28f, 0.75f);
                    B(0x49A8D8, 20f, 90f, 80f, 0f, -45f);
                    B(0xC7E4F0, 10f, 58f, 46f, 0f, 44f, 0.75f);
                    B(accent, 8f, 50f, 26f, 0f, 78f);
                    B(accent, 4f, 34f, 12f, 34f, 84f);
                    B(0x3A3A3A, 4f, 12f, 34f, 16f, 58f);
                    B(0xFFF6E0, 6f, 84f, 48f, 0f, -26f);
                    B(accent, 3f, 84f, 10f, 0f, -45f);
                    D.Star(0f, 21f, 16f, C(accent));
                    B(White, 5f, 10f, 84f, -38f, -24f, 0.45f);
                    break;
                case WatchDefect.Cizik:
                    D.Rotate(0.38f);
                    B(0xE4E7EB, 14f, 128f, 54f, -10f, 0f);
                    B(0xB8BEC6, 7f, 128f, 14f, -10f, -20f);
                    B(0xA4ABB4, 4f, 16f, 62f, -80f, 0f);
                    B(0xC9CED5, 8f, 20f, 40f, 62f, 0f);
                    B(accent, 8f, 30f, 42f, 85f, 0f);
                    B(accent, 4f, 54f, 54f, -16f, 0f);
                    D.Star(-16f, 0f, 16f, C(White));
                    B(White, 4f, 104f, 7f, -10f, 15f, 0.5f);
                    break;
                case WatchDefect.KayisEski:
                    D.Rotate(-0.49f);
                    B(0x8B5A2E, 24f, 54f, 192f, 0f, -6f);
                    D.BoxLine(-20f, -80f, 40f, 172f, 16f, 3f, C(0xE1BF8C, 0.75f));
                    for (int i = 0; i < 3; i++) D.Disc(0f, 34f + i * 22f, 5.5f, C(0x3B2414));
                    B(0x6E4422, 4f, 62f, 14f, 0f, 42f);
                    D.BoxLine(-36f, -90f, 72f, 36f, 9f, 8f, C(accent));
                    B(accent, 2f, 6f, 34f, 0f, 72f);
                    B(White, 4f, 8f, 150f, -16f, -10f, 0.18f);
                    break;
                default:
                    B(0x7C5A3A, 10f, 168f, 62f, 0f, 50f);
                    B(0x5F4229, 8f, 150f, 46f, 0f, 50f);
                    B(0x9A6B42, 12f, 178f, 114f, 0f, -26f);
                    B(0x3E2A1A, 8f, 158f, 84f, 0f, -18f);
                    for (int r = 0; r < 2; r++)
                        for (int c = 0; c < 3; c++)
                        {
                            float px = -52f + c * 52f, py = -2f - r * 36f;
                            B(0x5A3D27, 6f, 46f, 32f, px, py);
                            int q = (r * 3 + c) % 3;
                            if (q == 0)
                            {
                                D.Disc(px - 7f, -py, 10f, C(0xD8B45A));
                                D.Disc(px - 7f, -py, 3.5f, C(0x5A3D27));
                                D.Disc(px + 11f, -py - 3f, 6f, C(0xC7CDD4));
                            }
                            else if (q == 1)
                            {
                                B(0xC7CDD4, 2f, 26f, 5f, px, py + 6f);
                                B(0xC7CDD4, 2f, 26f, 5f, px + 2f, py - 4f);
                            }
                            else
                            {
                                D.Disc(px - 10f, -py - 2f, 5f, C(0xC0392B));
                                D.Disc(px + 2f, -py + 4f, 5f, C(0xC0392B));
                                D.Disc(px + 12f, -py - 4f, 5f, C(0xC0392B));
                            }
                        }
                    B(accent, 4f, 84f, 22f, 0f, -70f);
                    break;
            }
            D.Restore();
        }

        /// <summary>Yuvarlak köşeli kutu; (x,y) ortası, y yukarı doğru.</summary>
        private void B(int color, float r, float w, float h, float x, float y, float a = 1f) => D.Box(x - w / 2f, -y - h / 2f, w, h, r, C(color, a));
    }
}
