using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Yetkili bayinin dergisi: toptancının masasında duran, parmakla sayfa sayfa çevrilen katalog. Üstteki renkli
    /// ayraçlar bölümlere atlar; dokunulan saat kırmızı kalemle halka içine alınır, sipariş verilince damgalanır.
    /// Sayfaların çizimi MiniMagazine.Pages.cs içindedir.
    /// </summary>
    public sealed partial class MiniMagazine : MiniVenue
    {
        private const float PageW = 900f;
        private const float Edge = 60f; // sırttaki gölge ve soldaki sayfanın görünen kenarı

        private sealed class Entry
        {
            public MiniWatch Watch;
            public bool Open;
            public long Price, Market;
            public int Order; // 0 yok, 1 yolda, 2 geldi
        }

        private struct Slip
        {
            public int Id;
            public WatchModel Model;
            public string Status;
            public long Paid;
            public bool Ready;
        }

        /// <summary>Dokunulan yer (sayfa biriminde).</summary>
        private struct Zone
        {
            public float X, Y, W, H;
            public WatchModel Model;
            public int Page, Order;
        }

        private readonly List<MagazinePage> _pages = Magazine.Build();
        private readonly Dictionary<string, Entry> _entries = new Dictionary<string, Entry>();
        private readonly List<Slip> _slips = new List<Slip>();
        private readonly List<Zone> _zones = new List<Zone>();
        private readonly WatchModel _star;
        private int _issue, _month, _openCount;
        private string _shop = "", _district = "";
        private string[][] _talk = Array.Empty<string[]>();

        private float _k = 1f, _ox, _oy, _h = 1180f;

        // Sayfa çevirme: _under altta durur, _flip soldaki sırttan döner (0: düz duruyor, 1: çevrildi)
        private bool _turning, _held;
        private int _flip, _under;
        private float _turn, _goal;
        private MiniVec _press;
        private bool _swiped;
        private int _swipeTo = -1;

        private float _pen = 9f, _stamp = 9f, _drop;
        private string _stamped;
        private bool _touched;

        /// <summary>Açık sayfa.</summary>
        public int Page { get; private set; }
        /// <summary>Halka içine alınmış saat (yoksa null).</summary>
        public WatchModel Selected { get; private set; }
        /// <summary>Fişte seçili sipariş (yoksa 0).</summary>
        public int SelectedOrder { get; private set; }
        /// <summary>Sayfa ya da seçim değişti.</summary>
        public Action Changed;

        public IReadOnlyList<MagazinePage> Pages => _pages;
        public MagazinePage Current => _pages[Page];

        public MiniMagazine(Customer seller, int day, int page, int seed) : base(seller, 24, seed)
        {
            _star = Magazine.Star(day);
            _issue = Magazine.Issue(day);
            _month = Calendar.MonthOf(day);
            foreach (var p in _pages)
                foreach (var m in p.Models) _entries[m.Id] = new Entry { Watch = new MiniWatch(m) };
            Page = (int)Clamp(page, 0f, _pages.Count - 1);
            PickDefault();
            _drop = Page == 0 ? 0f : 1f;
        }

        /// <summary>Açık modeller, bugünkü fiyatlar ve yoldaki siparişler.</summary>
        public void Update(ShopGame g)
        {
            _openCount = 0;
            foreach (var e in _entries.Values)
            {
                var m = e.Watch.Model;
                e.Open = g.HasSold(m.Id);
                e.Price = g.DealerPrice(m);
                e.Market = Money.RoundNice(Dealer.NewValue(m) * g.FxMultiplier(m));
                e.Order = 0;
                if (e.Open) _openCount++;
            }
            _slips.Clear();
            foreach (var o in g.OpenDealerOrders)
            {
                if (o.Model == null) continue;
                bool ready = o.Status == DealerOrderStatus.Ready;
                Entry e;
                if (_entries.TryGetValue(o.modelId, out e)) e.Order = Math.Max(e.Order, ready ? 2 : 1);
                _slips.Add(new Slip { Id = o.id, Model = o.Model, Status = Dealer.StatusText(o, g.State.day), Paid = o.price, Ready = ready });
            }
            if (!_slips.Exists(s => s.Id == SelectedOrder)) SelectedOrder = 0;
            if (SelectedOrder == 0 && Current.Kind == MagazinePageKind.Slip) PickDefault();
            _shop = ShopNames.Title(g.ActiveShop);
            _district = g.ActiveShop.districtId;
            _talk = Magazine.Interview(g);
        }

        public int PageOf(WatchModel m) => m == null ? -1 : _pages.FindIndex(p => p.Models.Contains(m));

        public int PageOf(MagazinePageKind kind) => _pages.FindIndex(p => p.Kind == kind);

        public int PageOf(WatchTier section) => _pages.FindIndex(p => p.Kind == MagazinePageKind.Brand && p.Section == section);

        /// <summary>Saatin sayfasını açar ve onu seçer.</summary>
        public void Show(WatchModel m)
        {
            int page = PageOf(m);
            if (page < 0) return;
            TurnTo(page);
            Select(m);
        }

        public void Select(WatchModel m)
        {
            if (Selected != m) _pen = 0f;
            Selected = m;
        }

        /// <summary>Sayfayı çevirir (uzağa da olsa tek hamlede).</summary>
        public void TurnTo(int page)
        {
            page = (int)Clamp(page, 0f, _pages.Count - 1);
            if (page == Page) return;
            bool next = page > Page;
            _flip = next ? Page : page;
            _under = next ? page : Page;
            _turn = next ? 0f : 1f;
            Land(page, next ? 1f : 0f);
        }

        private void Land(int page, float goal)
        {
            _turning = true;
            _held = false;
            _goal = goal;
            _touched = true;
            Play(MiniSfx.Whoosh, 1.25f, 0.55f);
            if (page == Page) return;
            Page = page;
            PickDefault();
        }

        private void PickDefault()
        {
            Selected = Current.Models.Count > 0 ? Current.Models[0] : null;
            SelectedOrder = 0;
            _pen = 0f;
            if (Current.Kind != MagazinePageKind.Slip || _slips.Count == 0) return;
            int ready = _slips.FindIndex(s => s.Ready);
            SelectedOrder = _slips[Math.Max(0, ready)].Id;
        }

        /// <summary>Sipariş verildi: saatin üstüne damga iner.</summary>
        public void Stamp(WatchModel m)
        {
            _stamped = m.Id;
            _stamp = 0f;
        }

        protected override void Layout()
        {
            float top = -Height / 2f + Top + 66f, bottom = Height / 2f - 34f, room = bottom - top;
            float w = MathF.Min(892f, room / 1.02f);
            _k = w / PageW;
            _h = MathF.Min(room / _k, 1290f);
            _ox = -w / 2f + 8f;
            _oy = top + (room - _h * _k) / 2f;
        }

        // ------------------------------------------------------------------
        //  Dokunma

        protected override void Down(MiniVec p)
        {
            _press = p;
            _swiped = false;
            _swipeTo = -1;
        }

        protected override void Move(MiniVec p, MiniVec d)
        {
            float dx = p.X - _press.X;
            if (!_swiped)
            {
                if (MathF.Abs(dx) < 16f) return;
                _swiped = true;
                int to = dx < 0f ? Page + 1 : Page - 1;
                if (to < 0 || to >= _pages.Count) return;
                _swipeTo = to;
                _flip = Math.Min(Page, to);
                _under = Math.Max(Page, to);
                _turning = _held = true;
            }
            if (!_held) return;
            float t = Clamp01((MathF.Abs(dx) - 16f) / 760f);
            if (dx < 0f != _swipeTo > Page) t = 0f;
            _turn = _swipeTo > Page ? t : 1f - t;
        }

        protected override void Up(MiniVec p)
        {
            if (_held)
            {
                bool next = _swipeTo > Page;
                float t = next ? _turn : 1f - _turn;
                int to = t > 0.13f ? _swipeTo : Page;
                bool turned = to != Page;
                Land(to, turned == next ? 1f : 0f);
                if (turned) Changed?.Invoke();
                return;
            }
            if (_swiped) return;
            float x = (p.X - _ox) / _k, y = (p.Y - _oy) / _k;
            for (int i = _zones.Count - 1; i >= 0; i--)
            {
                var z = _zones[i];
                if (x < z.X || x > z.X + z.W || y < z.Y || y > z.Y + z.H) continue;
                if (z.Page >= 0)
                {
                    if (z.Page == Page) return;
                    TurnTo(z.Page);
                }
                else if (z.Model != null)
                {
                    _touched = true;
                    Select(z.Model);
                    Play(MiniSfx.Brush, 1.5f, 0.6f);
                }
                else
                {
                    SelectedOrder = z.Order;
                    Play(MiniSfx.Pop, 1f, 0.5f);
                }
                Changed?.Invoke();
                return;
            }
            // Boşluğa dokunuş: sağ kenar ileri, sol kenar geri
            int step = x > PageW * 0.72f ? 1 : x < PageW * 0.28f ? -1 : 0;
            if (step == 0 || Page + step < 0 || Page + step >= _pages.Count) return;
            TurnTo(Page + step);
            Changed?.Invoke();
        }

        protected override void Tick(float dt)
        {
            base.Tick(dt);
            _pen += dt;
            if (_drop < 1f)
            {
                float was = _drop;
                _drop = MathF.Min(1f, _drop + dt / 0.38f);
                if (was < 0.8f && _drop >= 0.8f) Play(MiniSfx.Thud, 1.1f, 0.6f);
            }
            if (_stamped != null)
            {
                float was = _stamp;
                _stamp += dt;
                if (was < 0.22f && _stamp >= 0.22f)
                {
                    Play(MiniSfx.Thud, 0.9f, 1f);
                    Shake = 9f;
                }
                if (_stamp > 1f) _stamped = null;
            }
            if (!_turning || _held) return;
            _turn = Approach(_turn, _goal, dt * (1.1f + 2.3f * MathF.Sin(MathF.PI * Clamp(_turn, 0.04f, 0.96f))));
            if (_turn == _goal) _turning = false;
        }

        // ------------------------------------------------------------------
        //  Çizim

        protected override void Draw()
        {
            _zones.Clear();
            Desk();
            float fall = Ease(_drop);
            D.Save();
            D.Translate(_ox, _oy);
            D.Scale(_k, _k);
            if (fall < 1f)
            {
                D.Translate(PageW / 2f, _h / 2f);
                D.Scale(1.25f - 0.25f * fall, 1.25f - 0.25f * fall);
                D.Rotate((1f - fall) * -0.12f);
                D.Translate(-PageW / 2f, -_h / 2f);
                D.Alpha = Clamp01(fall * 3f);
            }
            int front = _turning ? _under : Page;
            D.Box(10f, 18f, PageW + 12f, _h + 4f, 14f, C(Black, 0.28f));
            Bookmarks();
            for (int i = 3; i > 0; i--) // alttaki sayfaların kenarı
                D.Box(6f, i * 3f, PageW + i * 3f - 6f, _h, 6f, C(i % 2 == 0 ? 0xE9E2D2 : 0xCFC6B2));
            if (_turning ? _flip > 0 : Page > 0) LeftPage();
            DrawPage(front, !_turning);
            if (_turning) Turning();
            D.Restore();
        }

        /// <summary>Ahşap masa; dergi üstünde durur.</summary>
        private void Desk()
        {
            float top = -Height / 2f;
            D.Rect(-512f, top, 1024f, Height, C(0x6E452A), C(0x57341E));
            for (int i = 0; i < 6; i++)
            {
                float y = top + Height * i / 6f;
                D.Rect(-512f, y, 1024f, 4f, C(Black, 0.22f));
                D.Rect(-512f, y + 4f, 1024f, 3f, C(White, 0.05f));
                for (int j = 0; j < 4; j++)
                    D.Rect(-512f + (j * 293f + i * 131f) % 900f, y + 40f + (j * 67f + i * 29f) % (Height / 6f - 60f), 210f, 3f, C(Black, 0.07f));
            }
        }

        /// <summary>Soldaki (çevrilmiş) sayfanın görünen kenarı.</summary>
        private void LeftPage()
        {
            D.Rect(-140f, 3f, 140f, _h, C(0xF1EBDD));
            Side(-140f, 3f, 80f, _h, C(Black, 0.02f), C(Black, 0.06f));
            Side(-60f, 3f, 60f, _h, C(Black, 0.06f), C(Black, 0.42f));
        }

        /// <summary>Soldan sağa renk geçişi.</summary>
        private void Side(float x, float y, float w, float h, uint left, uint right)
        {
            var c = D.Colors(4);
            c[0] = c[2] = left;
            c[1] = c[3] = right;
            D.Grid(null, x, y, w, h, 1, 1, c);
        }

        private void Turning()
        {
            float a = _turn * MathF.PI, c = MathF.Cos(a), lift = MathF.Sin(a);
            // Kalkan sayfanın alttakine düşen gölgesi
            if (c > 0f)
            {
                D.Rect(0f, 0f, PageW, _h, C(Black, 0.16f * lift * c));
                Side(PageW * c, 0f, MathF.Min(150f, PageW - PageW * c), _h, C(Black, 0.34f * lift), C(Black, 0f));
            }
            D.Save();
            D.Translate(0f, _h / 2f);
            D.Scale(MathF.Max(0.004f, MathF.Abs(c)), 1f + 0.055f * lift);
            D.Translate(0f, -_h / 2f);
            if (c >= 0f)
            {
                DrawPage(_flip, false);
                Side(0f, 0f, PageW, _h, C(Black, 0.1f * lift), C(Black, 0.34f * lift));
                Side(PageW * 0.62f, 0f, PageW * 0.2f, _h, C(White, 0f), C(White, 0.22f * lift));
            }
            else
            {
                D.Rect(-PageW, 0f, PageW, _h, C(0xF1EBDD));
                Side(-PageW, 0f, PageW, _h, C(Black, 0.05f), C(Black, 0.05f + 0.35f * lift));
            }
            D.Restore();
        }

        private static readonly string[] MarkNames = { "LİSTE", "EKONOMİK", "ORTA", "PREMİUM", "LÜKS", "FİŞ" };

        /// <summary>Derginin üstünden çıkan bölüm ayraçları.</summary>
        private void Bookmarks()
        {
            float w = (PageW - 40f) / MarkNames.Length;
            for (int i = 0; i < MarkNames.Length; i++)
            {
                int page = i == 0 ? PageOf(MagazinePageKind.Contents) : i == 5 ? PageOf(MagazinePageKind.Slip) : PageOf((WatchTier)i);
                bool on = i == 0 ? Page == page : i == 5 ? Current.Kind == MagazinePageKind.Slip : Current.Models.Count > 0 && (int)Current.Section == i;
                int color = i == 0 ? 0xD9503F : i == 5 ? 0xF1EBDD : (int)Catalog.TierColor((WatchTier)i);
                float x = 20f + i * w, y = on ? -56f : -46f;
                D.Box(x + 4f, y, w - 8f, 90f, 12f, C(on ? color : Mul(color, 0.82f)));
                if (on) D.Rect(x + 16f, y + 6f, w - 32f, 4f, C(White, 0.5f));
                D.Text(MarkNames[i], x + w / 2f, y + 26f, 23, C(i == 5 || i == 4 ? 0x3A2410 : 0xFFFFFF), 0, false, w - 22f);
                if (i == 5 && _slips.Count > 0)
                {
                    bool ready = _slips.Exists(s => s.Ready);
                    D.Disc(x + w - 14f, y + 4f, 17f, C(ready ? 0xD9503F : 0x2E6DB5));
                    D.Text(_slips.Count.ToString(), x + w - 14f, y + 4f, 21, C(White), 0, false);
                }
                _zones.Add(new Zone { X = x, Y = -70f, W = w, H = 72f, Page = page });
            }
        }
    }
}
