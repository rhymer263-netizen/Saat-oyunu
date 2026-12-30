using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Dükkânını döşe: üstte dükkânın kendisi, altta eşya rafı. Depodaki eşya raftan sürüklenir ya da dokununca boş bir yere
    /// konur; odadaki eşya parmakla taşınır, çevrilir, rengi değişir, depoya döner. Alınmamış eşya da odaya konup denenir,
    /// beğenilirse oradan satın alınır. Birbirine yakışan eşyalar yan yana gelince köşe olur ve bonus verir. Duvar, zemin
    /// ve tezgâh da buradan seçilir. Alışverişi ekran yapar; sahne ona sorar.
    /// </summary>
    public sealed class MiniRoom : MiniInterior
    {
        public const int Yer = 0, Duvar = 1, Tavan = 2, Tezgah = 3, Oda = 4, Koseler = 5;
        private const float PanelH = 372f, TabH = 64f, CardW = 184f, CardGap = 12f, CardH = 262f;
        private static readonly string[] TabNames = { "YER", "DUVAR", "TAVAN", "TEZGÂH", "ODA", "KÖŞELER" };
        private static readonly LookPart[] LookParts = { LookPart.Wall, LookPart.Floor, LookPart.Counter };

        private readonly List<RoomGood>[] _shelf = new List<RoomGood>[4];
        private readonly List<(LookPart part, int index)> _looks = new List<(LookPart, int)>();
        private readonly List<int> _nookList = new List<int>();
        private readonly float[] _scroll = new float[6];

        private float _panel, _speed, _tabT = 9f, _selT = 9f, _bannerT = 9f, _style, _noteT = 9f, _tryT = 9f;
        private int _tab, _banner = -1;
        private RoomItem _sel, _drag;
        private bool _moved, _ok, _fresh, _pressing, _scrolling;
        private MiniVec _grab, _press, _home;
        private int _pressCard = -1;      // -1: yok
        private int _try = -1;            // denenen (parası ödenmemiş) duvar/zemin/tezgâh, _looks sırası
        private float _visit = -1f;
        private MiniPerson _guest;
        private string _line = "", _note = "", _before;

        // Ekranın verdikleri
        public Func<RoomGood, long> Price = g => 0;
        public Func<LookPart, int, long> LookPrice = (p, i) => 0;
        public Func<long> Money = () => long.MaxValue;
        /// <summary>Eşyayı bu renkte satın al; olduysa true.</summary>
        public Func<RoomGood, int, bool> Buy = (g, c) => false;
        /// <summary>Duvarı/zemini/tezgâhı değiştir (gerekirse öde); olduysa true.</summary>
        public Func<LookPart, int, bool> TakeLook = (p, i) => false;
        /// <summary>Yerleşim değişti: kaydet.</summary>
        public Action<RoomPlan> Changed;
        /// <summary>Tabeladaki adı değiştir.</summary>
        public Action Rename;

        public MiniRoom(ShopState shop, List<Trophy> trophies, IEnumerable<WatchModel> watches, int seed) : base(shop, trophies, seed)
        {
            Top = 60f;
            ShowCounter = true;
            SetWatches(watches);
            for (int i = 0; i < 4; i++) _shelf[i] = new List<RoomGood>();
            for (int pass = 0; pass < 2; pass++)
                foreach (var g in RoomGoods.All)
                {
                    if (g.Fixed) continue;
                    bool own = g.District == Plan.District;
                    if (own != (pass == 0) || g.District != null && !own && shop.Owns(g) == 0) continue;
                    _shelf[ShelfOf(g)].Add(g);
                }
            foreach (var part in LookParts)
                for (int i = 0; i < Looks.Options(part, shop.districtId).Count; i++) _looks.Add((part, i));
            for (int i = 0; i < RoomGoods.Nooks.Length; i++) if (RoomGoods.Nooks[i].Available(shop.districtId)) _nookList.Add(i);
            _style = Plan.Style;
        }

        public static int ShelfOf(RoomGood g) => g.Kind == RoomKind.Wall ? Duvar : g.Kind == RoomKind.Ceiling ? Tavan : g.Kind == RoomKind.Counter ? Tezgah : Yer;

        /// <summary>Oyuncunun yerleştirdiği eşya sayısı (tabela ve kupa rafı sayılmaz).</summary>
        private int Loose
        {
            get
            {
                int n = 0;
                foreach (var p in Plan.Items) if (!p.Good.Fixed && !p.Trial) n++;
                return n;
            }
        }

        public RoomItem Selected => _sel;

        protected override void Layout()
        {
            _panel = Height / 2f - PanelH;
            // Tezgâhın altı panelin üstüne oturur; kısa ekranda tezgâhın sadece üstü görünür
            float tall = _panel + Height / 2f - Top - 60f;
            float shown = Clamp(tall / Unit + RoomPlan.Ceil - 330f, 96f, 246f);
            FloorY = _panel - (330f + shown) * Unit;
        }

        /// <summary>Bu eşyadan depoda kaç tane var?</summary>
        private int Stored(RoomGood g)
        {
            int n = Shop.Owns(g);
            foreach (var p in Plan.Items) if (p.Good.Id == g.Id && !p.Trial) n--;
            return Math.Max(0, n);
        }

        private RoomItem Trial => Plan.Items.Find(p => p.Trial);

        private void Recount(bool banner)
        {
            var was = new List<int>(Plan.Nooks);
            Plan.Recount();
            if (!banner) return;
            foreach (int i in Plan.Nooks)
            {
                if (was.Contains(i)) continue;
                _banner = i;
                _bannerT = 0f;
                Play(MiniSfx.Star, 1f, 0.8f);
                var used = new List<RoomItem>();
                Plan.Match(RoomGoods.Nooks[i], used);
                foreach (var p in used)
                {
                    p.Pop = 0f;
                    RoomPlan.Bounds(p, out float x0, out float y0, out float x1, out float y1);
                    var c = ToScreen((x0 + x1) / 2f, (y0 + y1) / 2f);
                    Twinkle(c.X, c.Y, 5, (x1 - x0) * 0.4f);
                }
            }
        }

        /// <summary>Yerleşim değişti: köşeleri say, kaydet.</summary>
        private void Settled(bool banner = true)
        {
            Recount(banner);
            Changed?.Invoke(Plan);
        }

        private void Tell(string text, bool bad = true)
        {
            _note = text;
            _noteT = 0f;
            if (bad) Play(MiniSfx.Buzz, 1f, 0.4f);
        }

        // ------------------------------------------------------------------
        //  Dışarıdan çağrılanlar

        public void Open(int tab)
        {
            _tab = tab;
            _tabT = 0f;
            _sel = null;
            _speed = 0f;
            Play(MiniSfx.Tick, 1.1f);
        }

        /// <summary>Mobilyacıdan gelindi: eşyanın rafını açar, eşyayı odaya koyar (sahipse seçer).</summary>
        public void Show(string id, int color)
        {
            var g = RoomGoods.Get(id);
            if (g == null) return;
            Open(ShelfOf(g));
            int i = _shelf[_tab].IndexOf(g);
            if (i >= 0) _scroll[_tab] = Clamp(-(i * (CardWide + CardGap)) + 300f, -MaxScroll, 0f);
            Take(g, color);
        }

        public void CallGuest()
        {
            if (_visit >= 0f) return;
            _visit = 0f;
            _guest = new MiniPerson(Rng.Next(9000), Chance(0.5f), Math.Min(4, Plan.Index + Rng.Next(2)), Persona.Siradan);
            _line = GuestLine();
            Play(MiniSfx.Ding, 1.3f, 0.6f);
        }

        private string GuestLine()
        {
            if (Loose == 0) return "Taşınıyor musunuz? İçerisi bomboş!";
            if (Plan.Blocked) return "Kapının önü dolmuş, zor geçtim.";
            if (Plan.Nooks.Count > 0 && Chance(0.75f)) return RoomGoods.Nooks[Plan.Nooks[Rng.Next(Plan.Nooks.Count)]].Line;
            var loose = Plan.Items.FindAll(i => !i.Good.Fixed);
            var p = loose[Rng.Next(loose.Count)];
            if (Plan.Style < 30f) return "Biraz sade ama temiz bir dükkân.";
            return p.Good.Kind == RoomKind.Ceiling ? "Tavana baktım kaldım, çok hoş olmuş." : Pick("Şu " + Small(p.Good.Name) + " ne kadar yakışmış!", "İçerisi pek şık olmuş, eline sağlık.", "Bizim eve de böyle bir köşe lazım.");
        }

        private static string Small(string s) => s.Replace('I', 'ı').Replace('İ', 'i').ToLowerInvariant();

        /// <summary>Zar: sahip olunan bütün eşyalarla rastgele ama derli toplu bir dükkân.</summary>
        public void Shuffle()
        {
            var goods = new List<RoomItem>();
            foreach (var g in RoomGoods.All)
            {
                if (g.Fixed) continue;
                var here = Plan.Items.FindAll(p => p.Good == g && !p.Trial);
                for (int i = 0; i < Shop.Owns(g); i++) goods.Add(new RoomItem { Good = g, Color = i < here.Count ? here[i].Color : g.ColorNames == null ? 0 : Rng.Next(g.ColorNames.Length) });
            }
            if (goods.Count == 0) { Tell("Deponda eşya yok. Raftan bir şey seç."); return; }
            List<RoomItem> best = null;
            float top = -1f;
            var fixedItems = Plan.Items.FindAll(p => p.Good.Fixed);
            for (int t = 0; t < 8; t++)
            {
                Plan.Items.Clear();
                Plan.Items.AddRange(fixedItems);
                foreach (var g in goods)
                {
                    var p = new RoomItem { Good = g.Good, Color = g.Color };
                    float side = Chance(0.5f) ? 1f : -1f, x, y = 0f;
                    bool tall = g.Good.H > 400f;
                    switch (g.Good.Kind)
                    {
                        case RoomKind.Wall: x = side * Rand(250f, 430f); y = Rand(-720f, -430f); break;
                        case RoomKind.Ceiling: x = side * Rand(0f, 430f); break;
                        case RoomKind.Counter: x = Rand(-440f, 60f); break;
                        case RoomKind.Rug: x = 0f; y = 250f; break;
                        default: x = side * (tall ? 430f : Rand(220f, 430f)); y = tall ? Rand(26f, 60f) : Rand(60f, 260f); break;
                    }
                    if (g.Good.Kind == RoomKind.Rug)
                    {
                        if (Plan.Count(g.Good.Id) > 0) continue; // üst üste halı serilmez
                        p.X = x;
                        p.Y = y;
                        RoomPlan.Keep(p);
                    }
                    else if (!Plan.Settle(p, x, y, 1e9f, true)) continue;
                    p.Flip = !g.Good.Text && p.X > 0f && g.Good.Is("otur");
                    p.Pop = -Rand(0f, 0.5f);
                    Plan.Items.Add(p);
                }
                Plan.Recount();
                float score = Plan.Style + Rand(0f, 9f);
                if (score <= top) continue;
                top = score;
                best = new List<RoomItem>(Plan.Items);
            }
            Plan.Items.Clear();
            Plan.Items.AddRange(best);
            _sel = null;
            Play(MiniSfx.Pop, 0.9f);
            Settled(false);
        }

        /// <summary>Bütün eşyaları depoya kaldırır; boş odada bir daha basınca son yerleşimi geri kurar.</summary>
        public void Clear()
        {
            _sel = null;
            if (Loose == 0)
            {
                if (_before != null) Plan.Read(_before, Shop);
                else Plan.Arrange(Shop);
            }
            else
            {
                _before = Plan.Write();
                Plan.Items.RemoveAll(p => !p.Good.Fixed);
                Tell("Hepsi depoda. Bir daha basarsan geri gelir.", false);
            }
            Play(MiniSfx.Whoosh, 1f, 0.5f);
            Settled(false);
        }

        /// <summary>Raftaki eşyaya dokunuldu: depodaysa odaya konur, yoksa denenir; hepsi odadaysa oradaki seçilir.</summary>
        private void Take(RoomGood g, int color = -1)
        {
            var p = Pull(g, color);
            if (p == null)
            {
                var here = Plan.Items.Find(q => q.Good == g);
                if (here == null) return;
                Select(here);
                here.Pop = 0f;
                Play(MiniSfx.Tick, 1.2f, 0.5f);
                return;
            }
            float side = Chance(0.5f) ? 1f : -1f, x = g.Kind == RoomKind.Counter ? -380f : side * 330f;
            float y = g.Kind == RoomKind.Wall ? -590f : g.Kind == RoomKind.Floor ? (g.H > 400f ? 40f : 170f) : 0f;
            if (g.Kind == RoomKind.Rug)
            {
                p.X = 0f;
                p.Y = 250f;
                RoomPlan.Keep(p);
            }
            else if (!Plan.Settle(p, x, y, 1e9f, true) && !Plan.Settle(p, x, y, 1e9f))
            {
                Tell(g.Kind == RoomKind.Wall ? "Duvarda yer kalmadı. Bir eşyayı küçült ya da kaldır." : g.Kind == RoomKind.Counter ? "Tezgâhta yer kalmadı."
                    : g.Kind == RoomKind.Ceiling ? "Tavanda yer kalmadı." : "Yerde boş yer kalmadı.");
                return;
            }
            if (p.Size > 0) Tell("Sığsın diye küçülttüm", false);
            Drop(p);
            Plan.Items.Add(p);
            Select(p);
            if (p.Trial) Recount(false);
            else Settled();
        }

        /// <summary>Raftan bir eşya alır: depodaki ya da denenecek yenisi. Dükkânda en çok sayıdaysa null.</summary>
        private RoomItem Pull(RoomGood g, int color = -1)
        {
            bool stored = Stored(g) > 0;
            if (!stored && Shop.Owns(g) >= g.Max) return null;
            if (!stored) Plan.Items.RemoveAll(q => q.Trial); // bir seferde bir eşya denenir
            return new RoomItem { Good = g, Trial = !stored, Color = color >= 0 && g.ColorNames != null ? color : 0 };
        }

        private void Select(RoomItem p)
        {
            _sel = p;
            _selT = 0f;
        }

        private void Drop(RoomItem p)
        {
            p.Pop = 0f;
            Play(p.Good.Kind == RoomKind.Floor || p.Good.Kind == RoomKind.Counter ? MiniSfx.Thud : MiniSfx.Tick, 1.1f, 0.6f);
            if (p.Good.Kind != RoomKind.Floor) return;
            var c = ToScreen(p.X, p.Y);
            for (int i = 0; i < 10; i++)
            {
                var q = Part(c.X + Rand(-1f, 1f) * p.Good.W * 0.45f, c.Y, Rand(-160f, 160f), Rand(-60f, 6f), C(0xF4EBD6, 0.7f), Rand(8f, 18f), Rand(0.3f, 0.6f));
                q.Grow = 1.5f;
            }
        }

        private void Remove(RoomItem p)
        {
            Plan.Items.Remove(p);
            if (_sel == p) _sel = null;
            Play(MiniSfx.Whoosh, 1.2f, 0.5f);
            if (p.Trial) Recount(false);
            else Settled();
        }

        private void BuyTrial()
        {
            var p = _sel;
            if (Money() < Price(p.Good)) { Tell("Kasada yeterli para yok."); return; }
            if (!Buy(p.Good, p.Color)) return;
            p.Trial = false;
            p.Pop = 0f;
            _sel = null;
            Play(MiniSfx.Fanfare, 1.1f, 0.6f);
            var c = ToScreen(p.X, p.Y);
            RoomPlan.Bounds(p, out _, out float y0, out _, out float y1);
            Twinkle(c.X, FloorY + (y0 + y1) / 2f * Unit, 9, p.Good.W * 0.4f);
            Settled();
        }

        // ------------------------------------------------------------------
        //  Duvar, zemin, tezgâh

        protected override string LookArt(LookPart part)
        {
            if (_try >= 0 && _looks[_try].part == part) return Looks.Options(part, Shop.districtId)[_looks[_try].index].Art;
            return base.LookArt(part);
        }

        private void PickLook(int i)
        {
            var (part, index) = _looks[i];
            string was = LookArt(part);
            if (_try >= 0 && _looks[_try].part != part) _try = -1;
            if (Looks.Selected(Shop, part) == index) _try = -1;
            else if (Looks.Owned(Shop, part, index))
            {
                if (!TakeLook(part, index)) return;
                _try = -1;
            }
            else
            {
                _try = i;
                _tryT = 0f;
            }
            if (was == LookArt(part)) return;
            Changing = part;
            ChangedFrom = was;
            ChangeT = 0f;
            Play(part == LookPart.Wall ? MiniSfx.Brush : MiniSfx.Pop, 1f, 0.6f);
        }

        private void BuyTried()
        {
            var (part, index) = _looks[_try];
            if (Money() < LookPrice(part, index)) { Tell("Kasada yeterli para yok."); return; }
            if (!TakeLook(part, index)) return;
            _try = -1;
            Play(MiniSfx.Fanfare, 1.1f, 0.6f);
        }

        // ------------------------------------------------------------------
        //  Dokunma

        private float HeadY => -Height / 2f + Top + 46f;
        private MiniVec Button(int i) => new MiniVec(452f - i * 100f, HeadY);

        private int CardCount => _tab < 4 ? _shelf[_tab].Count : _tab == Oda ? _looks.Count : _nookList.Count;
        private float CardWide => _tab == Koseler ? 330f : CardW;
        private float StripY => _panel + 14f + TabH + 14f;
        private float CardX(int i) => -496f + _scroll[_tab] + i * (CardWide + CardGap) + (_tab == Oda ? (i < 8 ? i / 4 : 2) * 22f : 0f);
        private float MaxScroll => MathF.Max(0f, CardX(CardCount - 1) - _scroll[_tab] + CardWide - 496f);

        private int CardAt(MiniVec p)
        {
            if (p.Y < StripY - 6f || _sel != null) return -1;
            for (int i = 0; i < CardCount; i++) if (p.X >= CardX(i) && p.X <= CardX(i) + CardWide) return i;
            return -1;
        }

        protected override void Down(MiniVec p)
        {
            _moved = _scrolling = false;
            _pressing = true;
            _press = p;
            _pressCard = -1;
            _speed = 0f;
            for (int i = 0; i < 4; i++)
                if (MiniVec.Dist(p, Button(i)) < 50f)
                {
                    _pressing = false;
                    if (i == 0) Shuffle();
                    else if (i == 1) { Dusk = Dusk > 0.5f ? 0f : 1f; Play(MiniSfx.Tick, Dusk > 0.5f ? 0.8f : 1.3f); }
                    else if (i == 2) CallGuest();
                    else Clear();
                    return;
                }
            if (_try >= 0 && MathF.Abs(p.Y - TryY) < 52f)
            {
                _pressing = false;
                if (p.X > 152f && p.X < 386f) BuyTried();
                else if (p.X >= 386f) PickLook(_looks.FindIndex(l => l.part == _looks[_try].part && l.index == Looks.Selected(Shop, l.part)));
                return;
            }
            if (p.Y > _panel)
            {
                if (p.Y < StripY - 6f)
                {
                    int t = (int)((p.X + 500f) / (1000f / 6f));
                    if (t >= 0 && t < 6) Open(t);
                    _pressing = false;
                    return;
                }
                if (_sel != null)
                {
                    DownSelected(p);
                    _pressing = false;
                    return;
                }
                _pressCard = CardAt(p);
                return;
            }
            // Odadaki eşya: en üstte çizilenden başla
            var r = ToRoom(p);
            Sort();
            RoomItem hit = null;
            for (int i = Order.Count - 1; i >= 0 && hit == null; i--)
            {
                RoomPlan.Bounds(Order[i], out float x0, out float y0, out float x1, out float y1);
                float m = Order[i].Good.W < 160f ? -10f : 8f;
                if (r.X > x0 + m && r.X < x1 - m && r.Y > y0 && r.Y < y1) hit = Order[i];
            }
            if (hit == null)
            {
                _sel = null;
                _pressing = false;
                return;
            }
            if (_sel != hit)
            {
                Select(hit);
                Play(MiniSfx.Tick, 1.2f, 0.5f);
            }
            _drag = hit;
            _fresh = false;
            _grab = new MiniVec(hit.X - r.X, hit.Y - r.Y);
            _home = new MiniVec(hit.X, hit.Y);
            _ok = true;
        }

        private void DownSelected(MiniVec p)
        {
            var g = _sel.Good;
            if (g.ColorNames != null)
                for (int i = 0; i < 4; i++)
                    if (MiniVec.Dist(p, SwatchAt(i)) < 50f)
                    {
                        if (_sel.Color == i) return;
                        _sel.Color = i;
                        _sel.Pop = 0.12f;
                        Play(MiniSfx.Pop, 1.2f);
                        if (!_sel.Trial) Settled();
                        return;
                    }
            for (int i = 0; i < 3; i++)
            {
                var b = ActionAt(i);
                if (MathF.Abs(p.X - b.X) > 98f || MathF.Abs(p.Y - b.Y) > 44f) continue;
                if (i == 0)
                {
                    if (g.Kind == RoomKind.Wall)
                    {
                        if (!Plan.Resize(_sel)) { Tell("Burada başka boyu sığmıyor."); return; }
                        _sel.Pop = 0.12f;
                        Play(MiniSfx.Pop, 1.25f - _sel.Size * 0.12f);
                    }
                    else if (g.Text) { Play(MiniSfx.Buzz, 1f, 0.3f); return; }
                    else
                    {
                        _sel.Flip = !_sel.Flip;
                        _sel.Pop = 0.12f;
                        Play(MiniSfx.Tick, 1.3f);
                    }
                    if (!_sel.Trial) Settled();
                }
                else if (i == 1)
                {
                    if (!g.Fixed) Remove(_sel);
                    else if (g.Id == RoomGoods.Sign) Rename?.Invoke();
                    else Play(MiniSfx.Buzz, 1f, 0.3f);
                }
                else if (_sel.Trial) BuyTrial();
                else
                {
                    _sel = null;
                    Play(MiniSfx.Tick);
                }
                return;
            }
        }

        private MiniVec SwatchAt(int i) => new MiniVec(-206f + i * 100f, StripY + 180f);
        private MiniVec ActionAt(int i) => new MiniVec(392f, StripY + 44f + i * 86f);

        protected override void Move(MiniVec p, MiniVec d)
        {
            if (_drag != null)
            {
                if (!_moved && MiniVec.Dist(p, _press) < 10f) return;
                _moved = true;
                var r = ToRoom(p);
                _drag.X = r.X + _grab.X;
                _drag.Y = r.Y + _grab.Y;
                RoomPlan.Keep(_drag);
                _ok = Plan.Fits(_drag);
                return;
            }
            if (!_pressing) return;
            float dx = p.X - _press.X, dy = p.Y - _press.Y;
            if (!_scrolling && _pressCard >= 0 && _tab < 4 && dy < -26f && -dy > MathF.Abs(dx) * 0.8f)
            {
                // Raftan odaya
                var g = _shelf[_tab][_pressCard];
                _drag = Pull(g);
                if (_drag == null)
                {
                    _pressing = false;
                    Tell(g.Max == 1 ? "Bu zaten dükkânda duruyor." : "Bundan en çok " + g.Max + " tane konur.");
                    return;
                }
                _fresh = _moved = true;
                _grab = g.Kind == RoomKind.Floor ? new MiniVec(0f, g.H * 0.35f) : new MiniVec(0f, g.Kind == RoomKind.Wall ? -20f : 0f);
                Plan.Items.Add(_drag);
                Play(MiniSfx.Pop, 1.1f);
                Move(p, d);
                return;
            }
            if (!_scrolling && MathF.Abs(dx) > 14f) _scrolling = true;
            if (!_scrolling) return;
            _scroll[_tab] = Clamp(_scroll[_tab] + d.X, -MaxScroll - 60f, 60f);
            _speed = Lerp(_speed, d.X * 60f, 0.5f);
        }

        protected override void Up(MiniVec p)
        {
            _pressing = false;
            if (_drag != null)
            {
                var q = _drag;
                _drag = null;
                if (!_moved) return;
                if (!q.Good.Fixed && p.Y > _panel + 40f && !(q.Good.Kind == RoomKind.Counter && p.Y < _panel + 90f)) // rafa geri
                {
                    Plan.Items.Remove(q);
                    _sel = null;
                    Play(MiniSfx.Whoosh, 1.2f, 0.5f);
                    if (_fresh || q.Trial) Recount(false);
                    else Settled();
                    return;
                }
                if (!_ok)
                {
                    float x = q.X, y = q.Y;
                    int size = q.Size;
                    // Önce bırakılan yere yakın dener, olmazsa küçültür, olmazsa duvarın kalanına bakar
                    if (!Plan.Settle(q, x, y, 330f) && !(_fresh && Plan.Settle(q, x, y, 1e9f)))
                    {
                        if (_fresh)
                        {
                            Plan.Items.Remove(q);
                            _sel = null;
                            Tell("Burada yer kalmadı.");
                            return;
                        }
                        q.Size = size;
                        q.X = _home.X;
                        q.Y = _home.Y;
                    }
                    else if (q.Size > size) Tell("Sığsın diye küçülttüm", false);
                }
                Drop(q);
                _sel = q;
                _selT = _fresh ? 0f : 9f;
                if (q.Trial) Recount(false);
                else Settled();
                return;
            }
            if (_scrolling || _pressCard < 0 || MiniVec.Dist(p, _press) > 24f) return;
            if (_tab < 4) Take(_shelf[_tab][_pressCard]);
            else if (_tab == Oda) PickLook(_pressCard);
        }

        // ------------------------------------------------------------------
        //  Zaman

        protected override void Tick(float dt)
        {
            base.Tick(dt);
            _tabT += dt;
            _selT += dt;
            _bannerT += dt;
            _noteT += dt;
            _tryT += dt;
            _style = Lerp(_style, Plan.Style, Rate(5f, dt));
            if (!_pressing || !_scrolling)
            {
                _scroll[_tab] += _speed * dt;
                _speed *= MathF.Exp(-5f * dt);
                _scroll[_tab] = Lerp(_scroll[_tab], Clamp(_scroll[_tab], -MaxScroll, 0f), Rate(14f, dt));
            }
            if (_visit < 0f) return;
            float was = _visit;
            _visit += dt;
            if (was < 2.6f && _visit >= 2.6f) Say(_line);
            if (_visit > 9.8f) _visit = -1f;
        }

        // ------------------------------------------------------------------
        //  Çizim

        protected override RoomItem Held => _drag != null && _moved ? _drag : null;
        protected override bool HeldFits => _ok;
        protected override bool HoldsDoor => _visit >= 0f && (_visit < 1.5f || _visit > 8.6f);

        protected override void Guides()
        {
            if (Held != null) Guide(_drag);
        }

        protected override void Marks()
        {
            if (_sel != null && _drag == null) Frame(_sel);
            var t = Trial;
            if (t == null || t == Held) return;
            RoomPlan.Bounds(t, out float x0, out float y0, out float x1, out float y1);
            Tag(Clamp((x0 + x1) / 2f, -430f, 430f), MathF.Max(y0 - 34f, RoomPlan.Ceil + 60f), Core.Money.Format(Price(t.Good)), 1, 32);
        }

        protected override void Draw()
        {
            Room();
            if (_visit > 2.6f && _visit < 7.6f) Bubble(0f, MathF.Max(ToScreen(0f, -390f).Y, HeadY + 210f), 0f, 34, 700f);
            Header();
            Panel();
            if (_try >= 0) TryBar();
            else if (_noteT < 2.6f)
            {
                float a = Clamp01(_noteT * 6f) * (1f - Smooth((_noteT - 2.2f) / 0.4f)), w = MathF.Min(940f, 90f + _note.Length * 17f), ny = _panel - 62f;
                D.Save();
                D.Alpha *= a;
                D.Box(-w / 2f, ny - 34f, w, 68f, 30f, C(0x24170F, 0.94f));
                D.BoxLine(-w / 2f, ny - 34f, w, 68f, 30f, 3f, C(GoldLight, 0.8f));
                D.Text(_note, 0f, ny, 30, C(0xF6EAD0), 0, false, w - 40f);
                D.Restore();
            }
        }

        private float TryY => _panel - 66f;

        /// <summary>Denenen duvar/zemin/tezgâhın adı, fiyatı ve düğmeleri.</summary>
        private void TryBar()
        {
            var (part, index) = _looks[_try];
            var o = Looks.Options(part, Shop.districtId)[index];
            long cost = LookPrice(part, index);
            bool can = Money() >= cost;
            float y = TryY + 30f * (1f - Ease(_tryT * 5f));
            D.Box(-492f, y - 50f, 984f, 104f, 28f, C(0x000000, 0.4f));
            D.Box(-492f, y - 54f, 984f, 104f, 28f, C(0x24170F, 0.96f));
            D.BoxLine(-492f, y - 54f, 984f, 104f, 28f, 3f, C(GoldLight, 0.8f));
            D.Text(o.Name, -462f, y - 21f, 34, C(0xF6EAD0), -1, false, 590f);
            int now = Looks.Current(Shop, part).Quality;
            string text = o.Quality > now ? "Zengin müşteri +%" + ((o.Quality - now) * Looks.RichPerQuality * 100).ToString("0.#", new System.Globalization.CultureInfo("tr-TR"))
                : part == LookPart.Counter ? "Sadece görünüş" : o.Quality < now ? "Şimdikinden sade" : "Aynı kalitede, başka renk";
            D.Text(text, -462f, y + 20f, 26, C(o.Quality > now ? GreenLight : Soft), -1, false, 590f);
            D.Box(156f, y - 38f, 226f, 72f, 20f, C(can ? 0x2E8F55 : 0x5A4636));
            D.Text(part == LookPart.Wall ? "BOYAT" : part == LookPart.Floor ? "DÖŞET" : "TAKTIR", 269f, y - 18f, 25, C(0xFFFFFF), 0, false);
            D.Text(Core.Money.Format(cost), 269f, y + 13f, 27, C(can ? 0xFFF0B8 : 0xFF9A8A), 0, false, 210f);
            D.Box(396f, y - 38f, 80f, 72f, 20f, C(0xA63A2E));
            D.Zig(7f, C(0xFFFFFF), 422f, y - 16f, 450f, y + 12f);
            D.Zig(7f, C(0xFFFFFF), 450f, y - 16f, 422f, y + 12f);
        }

        /// <summary>Sürüklerken nereye konabileceği.</summary>
        private void Guide(RoomItem p)
        {
            float a = 0.5f + 0.2f * MathF.Sin(Clock * 5f);
            uint c = C(0xFFF3C8, a);
            if (p.Good.Kind == RoomKind.Wall)
            {
                float l = Plan.DoorLeft - Plan.DoorTrim, r = Plan.DoorLeft + Plan.DoorWidth + Plan.DoorTrim, t = Plan.DoorTop - Plan.DoorCap;
                Dash(c, -478f, -858f, 478f, -858f, 478f, -10f, r, -10f, r, t, l, t, l, -10f, -478f, -10f, -478f, -858f);
            }
            else if (p.Good.Kind == RoomKind.Floor || p.Good.Kind == RoomKind.Rug)
                Dash(c, -476f, 10f, 476f, 10f, 530f, 70f, 530f, 318f, -530f, 318f, -530f, 70f, -476f, 10f);
            else if (p.Good.Kind == RoomKind.Ceiling) Dash(c, -478f, -884f, 478f, -884f);
            else { Dash(c, -526f, 352f, 126f, 352f); Dash(c, 400f, 352f, 526f, 352f); }
        }

        private void Dash(uint c, params float[] xy)
        {
            for (int i = 0; i + 3 < xy.Length; i += 2)
            {
                float x0 = xy[i], y0 = xy[i + 1], dx = xy[i + 2] - x0, dy = xy[i + 3] - y0, len = MathF.Sqrt(dx * dx + dy * dy);
                for (float t = 0f; t < len; t += 34f)
                {
                    float b = MathF.Min(len, t + 20f);
                    D.Zig(5f, c, x0 + dx * t / len, y0 + dy * t / len, x0 + dx * b / len, y0 + dy * b / len);
                }
            }
        }

        private void Frame(RoomItem p)
        {
            RoomPlan.Bounds(p, out float x0, out float y0, out float x1, out float y1);
            float g = 10f + 3f * MathF.Sin(Clock * 4f), l = MathF.Min(46f, MathF.Min(x1 - x0, y1 - y0) * 0.3f);
            x0 -= g; y0 -= g; x1 += g; y1 += g * 0.6f;
            for (int k = 0; k < 2; k++)
            {
                uint c = k == 0 ? C(0x000000, 0.35f) : C(GoldLight);
                float w = k == 0 ? 11f : 6f;
                D.Zig(w, c, x0, y0 + l, x0, y0, x0 + l, y0);
                D.Zig(w, c, x1 - l, y0, x1, y0, x1, y0 + l);
                D.Zig(w, c, x0, y1 - l, x0, y1, x0 + l, y1);
                D.Zig(w, c, x1 - l, y1, x1, y1, x1, y1 - l);
            }
        }

        // ------------------------------------------------------------------
        //  Müşteri

        private float GuestQ => _visit < 0f ? 0f : _visit < 2.5f ? Smooth((_visit - 0.45f) / 2f) : _visit > 7.8f ? 1f - Smooth((_visit - 7.8f) / 1.6f) : 1f;

        protected override float VisitorY => _guest == null || _visit < 0.3f || _visit > 9.5f ? -1f : 6f + 894f * GuestQ * GuestQ;

        protected override void Visitor()
        {
            if (_guest == null || _visit < 0.3f || _visit > 9.5f) return;
            float y = VisitorY, h = 470f * (y + 540f) / 546f, w = h * 0.43f, leg = h * 0.5f, a = Clamp01((_visit - 0.3f) * 4f) * Clamp01((9.5f - _visit) * 4f);
            bool walk = GuestQ > 0f && GuestQ < 1f;
            float st = walk ? MathF.Sin(_visit * 9f) : 0f, bob = walk ? MathF.Abs(st) * h * 0.012f : MathF.Sin(Clock * 1.4f) * 2f;
            int cloth = (int)_guest.Style.Cloth;
            D.Save();
            D.Alpha *= a;
            D.Save();
            D.Translate(0f, y);
            D.Scale(1f, 0.16f);
            D.Disc(0f, 0f, w * 0.44f, C(0x000000, 0.25f));
            D.Restore();
            for (int i = -1; i <= 1; i += 2)
            {
                float x = i * w * 0.17f, up = MathF.Max(0f, st * i) * h * 0.03f;
                D.Box(x - w * 0.15f, y - leg - h * 0.04f, w * 0.3f, leg + h * 0.02f - up, w * 0.05f, C(i < 0 ? 0x2E3442 : 0x363D4D));
                D.Box(x - w * 0.17f, y - h * 0.045f - up, w * 0.34f, h * 0.045f, w * 0.06f, C(0x2A1D15));
            }
            for (int i = -1; i <= 1; i += 2)
            {
                // Kollar yürürken sallanır
                float ax = i * w * 0.41f, ay = y - leg - bob, dx = i * w * 0.01f - st * w * 0.05f, ly = h * 0.09f - st * i * h * 0.012f;
                D.Disc(ax + dx, ay + ly + w * 0.05f, w * 0.062f, C((int)_guest.Style.Skin));
                D.Zig(w * 0.165f, C(Mul(cloth, 0.8f)), ax, ay - h * 0.03f, ax + dx, ay + ly);
            }
            D.Box(-w * 0.31f, y - leg - h * 0.08f - bob, w * 0.62f, h * 0.17f, w * 0.07f, C(Mul(cloth, 0.93f)));
            _guest.Bust(D, 0f, y - leg - bob, w, _visit > 2.6f && _visit < 4.4f && !Plan.Blocked && Loose > 0 ? "bigsmile" : Plan.Blocked || Loose == 0 ? "annoyed" : "happy", Blink < 0f);
            D.Restore();
        }

        // ------------------------------------------------------------------
        //  Üst sıra

        private void Header()
        {
            float y = HeadY;
            D.Save();
            if (Held != null) D.Alpha *= 0.3f; // taşırken arkası görünsün
            D.Box(-496f, y - 40f, 372f, 86f, 26f, C(0x000000, 0.35f));
            D.Box(-496f, y - 44f, 372f, 86f, 26f, C(0x2A1C12, 0.92f));
            D.BoxLine(-496f, y - 44f, 372f, 86f, 26f, 3f, C(0xC9A24A));
            D.Text("ŞIKLIK", -472f, y - 1f, 27, C(0xE9DFC8), -1, false);
            for (int i = 0; i < 5; i++)
            {
                float x = -330f + i * 44f, f = Clamp01(_style / 20f - i);
                Fill(x, y - 1f, 22f, 0x5A4636);
                if (f > 0.04f) Fill(x, y - 1f, 22f * (0.4f + 0.6f * f), f > 0.95f ? 0xF5CD4E : 0xD9A02E);
            }
            for (int i = 0; i < 4; i++) Knob(i, Button(i));
            // Kurulu köşeler
            float cx = -496f, cy = y + 76f;
            if (Plan.Blocked) cx += Chip(cx, cy, "Kapının önü kapalı", 0x9A2E26) + 8f;
            foreach (int i in Plan.Nooks)
            {
                if (cx > 260f)
                {
                    cx = -496f;
                    cy += 54f;
                }
                cx += Chip(cx, cy, RoomGoods.Nooks[i].Name, 0x2E7D46) + 8f;
            }
            D.Restore();
            if (_bannerT < 3.6f && _banner >= 0)
            {
                float t = Ease(_bannerT * 3f) * (1f - Smooth((_bannerT - 3.2f) / 0.4f)), by = y + 208f;
                var n = RoomGoods.Nooks[_banner];
                D.Save();
                D.Alpha *= t;
                D.Translate(0f, by - 30f * (1f - t));
                D.Box(-300f, -56f, 600f, 124f, 28f, C(0x000000, 0.35f));
                D.Box(-300f, -62f, 600f, 124f, 28f, C(0xF7EBCB));
                D.BoxLine(-294f, -56f, 588f, 112f, 24f, 4f, C(0xC9A24A));
                D.Text(n.Name, 0f, -22f, 42, C(0x4A2E1C), 0, false, 540f);
                D.Text(n.Bonus, 0f, 27f, 29, C(0x2E7D46), 0, false, 540f);
                D.Restore();
            }
        }

        /// <summary>Yuvarlak düğmeler: zar, gece, müşteri çağır, topla.</summary>
        private void Knob(int i, MiniVec p)
        {
            int fill = i == 0 ? 0xB03A2E : i == 1 ? Mix(0x3E8FCB, 0x22305A, Night) : i == 2 ? 0x2E8F55 : 0x5A4636;
            D.Disc(p.X, p.Y + 5f, 43f, C(0x000000, 0.35f));
            D.Disc(p.X, p.Y, 43f, C(fill));
            D.Ring(p.X, p.Y, 41f, 41f, 3.5f, C(0xFFFFFF, 0.32f));
            if (i == 0)
            {
                D.Save();
                D.Translate(p.X, p.Y);
                D.Rotate(0.2f);
                D.Box(-20f, -20f, 40f, 40f, 9f, C(0xFFFBF0));
                for (int k = 0; k < 5; k++) D.Disc(k == 4 ? 0f : k % 2 == 0 ? -10f : 10f, k == 4 ? 0f : k < 2 ? -10f : 10f, 4f, C(0x4A2E1C));
                D.Restore();
            }
            else if (i == 1) { D.Disc(p.X, p.Y, 20f, C(Mix(0xFFE08A, 0xFFF3C4, Night))); if (Night > 0.5f) D.Disc(p.X + 10f, p.Y - 7f, 18f, C(fill)); }
            else if (i == 2) { D.Disc(p.X, p.Y - 11f, 12f, C(0xFFFFFF)); D.Box(p.X - 21f, p.Y + 4f, 42f, 23f, 12f, C(0xFFFFFF)); }
            else if (Loose > 0)
            {
                D.Box(p.X - 15f, p.Y - 10f, 30f, 30f, 5f, C(0xFFFFFF));
                D.Box(p.X - 20f, p.Y - 19f, 40f, 6f, 3f, C(0xFFFFFF));
                D.Box(p.X - 7f, p.Y - 25f, 14f, 7f, 3f, C(0xFFFFFF));
                for (int k = -1; k <= 1; k++) D.Rect(p.X + k * 8f - 1.5f, p.Y - 5f, 3f, 20f, C(fill));
            }
            else { D.Arc(p.X, p.Y, 17f, 6f, -2.4f, 2.2f, C(0xFFFFFF)); D.Poly(C(0xFFFFFF), p.X - 24f, p.Y - 12f, p.X - 3f, p.Y - 16f, p.X - 14f, p.Y + 3f); }

        }

        private void Fill(float x, float y, float r, int color)
        {
            uint c = C(color);
            var p = new float[10];
            for (int i = 0; i < 5; i++)
            {
                float a = i * Tau / 5f + Tau / 10f;
                p[i * 2] = x + MathF.Sin(a) * r * 0.5f;
                p[i * 2 + 1] = y - MathF.Cos(a) * r * 0.5f;
            }
            D.Poly(c, p);
            for (int i = 0; i < 5; i++)
            {
                float a = i * Tau / 5f;
                int j = (i + 4) % 5;
                D.Poly(c, p[j * 2], p[j * 2 + 1], x + MathF.Sin(a) * r, y - MathF.Cos(a) * r, p[i * 2], p[i * 2 + 1]);
            }
        }

        private float Chip(float x, float y, string s, int color)
        {
            float w = 34f + s.Length * 13.2f;
            D.Box(x, y - 21f, w, 42f, 21f, C(color, 0.92f));
            D.Text(s, x + w / 2f, y, 23, C(0xFFFFFF), 0, false, w - 20f);
            return w;
        }

        // ------------------------------------------------------------------
        //  Raf

        private void Panel()
        {
            float low = Height / 2f + 30f;
            D.Box(-516f, _panel - 6f, 1032f, low - _panel, 30f, C(0x000000, 0.35f));
            D.Box(-516f, _panel, 1032f, low - _panel, 30f, C(0x3A271A));
            D.Rect(-516f, _panel + 26f, 1032f, 50f, C(0x553A26), C(0x3A271A));
            D.Box(-516f, _panel, 1032f, 46f, 30f, C(0x553A26));
            float tw = 1000f / 6f;
            for (int i = 0; i < 6; i++)
            {
                float x = -500f + (i + 0.5f) * tw, y = _panel + 14f + TabH / 2f;
                bool on = i == _tab;
                float g = on ? 3f * MathF.Max(0f, 1f - _tabT * 5f) : 0f;
                D.Box(x - tw / 2f + 4f - g, y - TabH / 2f - g, tw - 8f + g * 2f, TabH + g * 2f, 19f, C(on ? GoldLight : 0x24170F));
                D.Text(TabNames[i], x, y, 26, C(on ? 0x4A2E1C : 0xE9DFC8), 0, false, tw - 24f);
            }
            if (_sel != null && Held == null) { SelectedCard(); return; }
            for (int i = 0; i < CardCount; i++)
            {
                float x = CardX(i);
                if (x > 512f || x + CardWide < -512f) continue;
                if (_tab == Koseler) NookCard(i, x);
                else if (_tab == Oda) LookCard(i, x);
                else GoodCard(_shelf[_tab][i], x, i);
            }
            if (Held == null) return;
            D.Box(-500f, StripY, 1000f, CardH, 24f, C(0x24170F, 0.82f));
            D.Text(_drag.Good.Fixed ? "Tabelanı istediğin yere as" : _drag.Trial ? "Vazgeçersen buraya bırak" : "Depoya kaldırmak için buraya bırak", 0f, StripY + CardH / 2f, 34, C(0xE9DFC8), 0, false);
        }

        private float CardBack(float x, float w, bool on, bool own = false)
        {
            float y = StripY + 40f * (1f - Ease(_tabT * 4f));
            D.Box(x, y + 5f, w, CardH, 22f, C(0x000000, 0.35f));
            D.Box(x, y, w, CardH, 22f, C(on ? GoldLight : own ? 0xB8862A : 0x7A5636));
            D.Box(x + 4f, y + 4f, w - 8f, CardH - 8f, 19f, C(0xF6EAD0));
            return y;
        }

        private void GoodCard(RoomGood g, float x, int i)
        {
            int stored = Stored(g), owned = Shop.Owns(g);
            bool full = stored == 0 && owned >= g.Max;
            float y = CardBack(x, CardW, stored > 0, g.District != null), cx = x + CardW / 2f;
            float s = MathF.Min(150f / g.W, 120f / g.H);
            D.Rect(x + 4f, y + 24f, CardW - 8f, 118f, C(0xEBDCBB));
            D.Box(x + 4f, y + 4f, CardW - 8f, 40f, 19f, C(0xEBDCBB));
            D.Img(g.ArtOf(i % 4), cx, y + 76f, g.W * s, g.H * s, 0f, full ? 0.55f : 1f);
            if (g.Id == "pervane")
                for (int k = 0; k < 4; k++) D.Zig(9f, C(g.Swatches[i % 4]), cx, y + 82f, cx + MathF.Cos(k * 1.57f + 0.4f) * 70f, y + 82f + MathF.Sin(k * 1.57f + 0.4f) * 14f);
            var name = g.Name.Length > 15 ? Wrap(g.Name, 13) : new[] { g.Name };
            for (int k = 0; k < name.Length; k++) D.Text(name[k], cx, y + 164f + (k - (name.Length - 1) / 2f) * 22f, name.Length > 1 ? 21 : 23, C(0x4A2E1C), 0, false, CardW - 16f);
            if (g.ColorNames != null)
                for (int k = 0; k < 4; k++)
                {
                    D.Disc(cx + (k - 1.5f) * 30f, y + 201f, 11.5f, C(0x8A6A4A));
                    D.Disc(cx + (k - 1.5f) * 30f, y + 201f, 10f, C(g.Swatches[k]));
                }
            else
            {
                var gain = Wrap(RoomGoods.EffectText(g, Plan.District), 17);
                for (int k = 0; k < gain.Length; k++) D.Text(gain[k], cx, y + 199f + (k - (gain.Length - 1) / 2f) * 19f, gain.Length > 1 ? 18 : 20, C(0x2E7D46), 0, false, CardW - 14f);
            }
            long cost = Price(g);
            string text = stored > 0 ? "DEPODA" + (stored > 1 ? " " + stored : "") : full ? "ODADA" : Core.Money.Format(cost);
            int fill = stored > 0 ? 0x2E8F55 : full ? 0x9A8A70 : Money() >= cost ? 0xE8B830 : 0xB9A98F;
            D.Box(x + 10f, y + 218f, CardW - 20f, 36f, 12f, C(fill));
            D.Text(text, cx, y + 236f, 23, C(stored > 0 || full ? 0xFFFFFF : 0x3A2508), 0, false, CardW - 30f);
            if (owned <= 0) return;
            D.Disc(x + CardW - 22f, y + 22f, 21f, C(0x2E8F55));
            if (g.Max == 1) Check(x + CardW - 22f, y + 21f, 0.8f, 5.5f);
            else D.Text(owned.ToString(), x + CardW - 22f, y + 22f, 26, C(0xFFFFFF), 0, false);
        }

        private void LookCard(int i, float x)
        {
            var (part, index) = _looks[i];
            var o = Looks.Options(part, Shop.districtId)[index];
            bool on = Looks.Selected(Shop, part) == index, owned = Looks.Owned(Shop, part, index);
            float y = CardBack(x, CardW, on || _try == i), cx = x + CardW / 2f;
            if (part == LookPart.Counter)
            {
                D.Box(x + 14f, y + 20f, CardW - 28f, 118f, 8f, C(0xD9C7A2));
                D.Part(o.Art, 0f, 0f, 0.42f, 1f, x + 14f, y + 40f, CardW - 28f, 90f);
            }
            else D.Part(o.Art.Substring(0, o.Art.Length - 1) + "k" + index, 0f, 0f, 1f, 1f, x + 14f, y + 14f, CardW - 28f, 128f);
            D.Box(x + 14f, y + 124f, CardW - 28f, 28f, 8f, C(on ? 0xB8862A : 0x7A5636));
            D.Text(part == LookPart.Wall ? "DUVAR" : part == LookPart.Floor ? "ZEMİN" : "TEZGÂH", cx, y + 138f, 18, C(0xFFFFFF), 0, false);
            var w = Wrap(o.Name, 13);
            for (int k = 0; k < w.Length; k++) D.Text(w[k], cx, y + 184f + (k - (w.Length - 1) / 2f) * 25f, 22, C(0x4A2E1C), 0, false, CardW - 14f);
            long cost = LookPrice(part, index);
            D.Box(x + 10f, y + 218f, CardW - 20f, 36f, 12f, C(on ? 0xB8862A : owned ? 0x2E8F55 : Money() >= cost ? 0xE8B830 : 0xB9A98F));
            D.Text(on ? "KULLANILIYOR" : owned ? "SENDE" : Core.Money.Format(cost), cx, y + 236f, 22, C(on || owned ? 0xFFFFFF : 0x3A2508), 0, false, CardW - 30f);
        }

        private void NookCard(int i, float x)
        {
            int index = _nookList[i];
            var n = RoomGoods.Nooks[index];
            bool on = Plan.Nooks.Contains(index);
            float w = CardWide, y = CardBack(x, w, on), step = (w - 30f) / n.Show.Length;
            D.Text(n.Name, x + w / 2f, y + 36f, 31, C(0x4A2E1C), 0, false, w - 40f);
            for (int k = 0; k < n.Show.Length; k++)
            {
                var g = RoomGoods.Get(n.Show[k]);
                float cx = x + 15f + step * (k + 0.5f), s = MathF.Min((step - 22f) / g.W, 104f / g.H);
                D.Box(cx - step / 2f + 4f, y + 66f, step - 8f, 122f, 14f, C(on ? 0xD6E8CE : 0xEBDCBB));
                D.Img(g.ArtOf((i + k * 2) % 4), cx, y + 127f, g.W * s, g.H * s);
                if (k > 0) { D.Disc(cx - step / 2f, y + 127f, 15f, C(0x7A5636)); D.Zig(4f, C(0xFFFFFF), cx - step / 2f - 7f, y + 127f, cx - step / 2f + 7f, y + 127f); D.Zig(4f, C(0xFFFFFF), cx - step / 2f, y + 120f, cx - step / 2f, y + 134f); }
            }
            D.Text(n.Bonus, x + w / 2f, y + 221f, 24, C(0x2E7D46), 0, false, w - 26f);
            if (on) { D.Disc(x + w - 24f, y + 24f, 22f, C(0x2E8F55)); Check(x + w - 24f, y + 23f, 0.85f, 6f); }
        }

        /// <summary>Seçili eşyanın tablosu: rengi, çevirme, kaldırma; denenen eşyada satın alma.</summary>
        private void SelectedCard()
        {
            var g = _sel.Good;
            float y = StripY + 40f * (1f - Ease(_selT * 5f));
            D.Box(-500f, y + 5f, 1000f, CardH, 24f, C(0x000000, 0.35f));
            D.Box(-500f, y, 1000f, CardH, 24f, C(0xB8862A));
            D.Box(-496f, y + 4f, 992f, CardH - 8f, 21f, C(0xF6EAD0));
            D.Box(-482f, y + 18f, 196f, CardH - 36f, 16f, C(0xEBDCBB));
            bool wall = g.Kind == RoomKind.Wall;
            float s = MathF.Min(168f / g.W, 200f / g.H) * (wall ? RoomPlan.ScaleOf(_sel) : 1f);
            if (!g.Fixed) D.Img(g.ArtOf(_sel.Color), -384f, y + CardH / 2f, g.W * s, g.H * s, 0f, 1f, 0.5f, 0.5f, _sel.Flip ? -1f : 1f);
            else D.Img(g.Id == RoomGoods.Sign ? "Icons/flag" : "Icons/trophy", -384f, y + CardH / 2f, 120f, 120f, 0f, 1f, 0.5f, 0.5f, 1f, 1f, C(0x8A5A2B));
            D.Text(g.Name, -258f, y + 40f, 37, C(0x4A2E1C), -1, false, 520f);
            string size = wall ? RoomPlan.SizeNames[_sel.Size] : "";
            D.Text(RoomGoods.EffectText(g, Plan.District), -258f, y + 84f, 26, C(0x2E7D46), -1, false, 520f);
            if (g.ColorNames != null)
            {
                D.Text(g.ColorNames[_sel.Color] + (wall ? "  ·  " + size : ""), -258f, y + 120f, 25, C(0x8A6A4A), -1, false, 520f);
                for (int i = 0; i < 4; i++)
                {
                    var p = SwatchAt(i);
                    p.Y += y - StripY;
                    bool on = i == _sel.Color;
                    D.Disc(p.X, p.Y + 3f, on ? 41f : 35f, C(0x000000, 0.2f));
                    D.Disc(p.X, p.Y, on ? 41f : 35f, C(on ? 0x4A2E1C : 0xC9B48C));
                    if (on) D.Disc(p.X, p.Y, 36f, C(0xFFFFFF));
                    D.Disc(p.X, p.Y, 31f, C(g.Swatches[i]));
                }
            }
            else
            {
                var w = Wrap(g.Description, 38);
                for (int k = 0; k < w.Length && k < 3; k++) D.Text(w[k], -258f, y + 124f + k * 31f, 24, C(0x6A4E34), -1, false, 520f);
                if (wall) D.Text(size, -258f, y + 226f, 24, C(0x8A6A4A), -1, false, 520f);
            }
            for (int i = 0; i < 3; i++)
            {
                var p = ActionAt(i);
                p.Y += y - StripY;
                bool buy = i == 2 && _sel.Trial, off = i == 0 && g.Text && !wall || i == 1 && g.Id == RoomGoods.Shelf || buy && Money() < Price(g);
                int c = i == 0 ? 0x3E6E96 : i == 1 ? g.Fixed ? 0x8A5A2B : 0xA63A2E : 0x2E8F55;
                D.Box(p.X - 94f, p.Y - 33f, 188f, 74f, 18f, C(Mul(c, 0.7f), off ? 0.3f : 1f));
                D.Box(p.X - 94f, p.Y - 38f, 188f, 72f, 18f, C(c, off ? 0.3f : 1f));
                if (buy)
                {
                    D.Text("AL", p.X, p.Y - 19f, 27, C(0xFFFFFF, off ? 0.7f : 1f), 0, false);
                    D.Text(Core.Money.Format(Price(g)), p.X, p.Y + 13f, 26, C(off ? 0xA63A2E : 0xFFF0B8), 0, false, 172f);
                }
                else D.Text(i == 0 ? (wall ? "BOYUT" : "ÇEVİR") : i == 1 ? (g.Id == RoomGoods.Sign ? "ADINI YAZ" : _sel.Trial ? "VAZGEÇ" : "KALDIR") : "TAMAM", p.X, p.Y - 2f, 29, C(0xFFFFFF, off ? 0.6f : 1f), 0, false, 176f);
            }
        }
    }
}
