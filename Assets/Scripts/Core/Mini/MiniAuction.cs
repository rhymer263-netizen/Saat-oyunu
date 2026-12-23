using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Mezat sahnesi. Üç yerde aynı sınıf çalışır: pazar günkü salon (arkadan salon, kürsüde mezatçı), telefondaki canlı
    /// yayın (stüdyo, sohbet, kalpler) ve kendi müzayeden (kürsüden salona bakış). Fiyatları oyun tutar; burası yalnız
    /// olanı gösterir: teklif gelince pankart kalkar, mezatçı fiyatı söyler, "satıyorum" lambaları yanar, tokmak iner.
    /// </summary>
    public sealed class MiniAuction : MiniPlay
    {
        public enum Stage { Hall, Stream, Own }

        private sealed class Seat
        {
            public string Name;
            public int Paddle;
            public MiniPerson Person;
            public float X, Y, S;
            public float Raise, RaiseFor;   // pankart (0-1) ve ne kadar daha havada kalacağı
            public float Bounce, BounceFor;
            public float BlinkAt, Nod;
            public string Mood = "neutral";
            public float MoodFor;
            public bool Out;
        }

        private sealed class Heart { public float X, Y, V, Phase, R; public int Color; }
        private sealed class Pop { public string Name, Text; public MiniPerson Person; public float T; public bool Player; }
        private sealed class Line { public string Name, Text; public float T; }

        public const string StreamHost = "Mezatçı Levent";

        private readonly Stage _mode;
        private readonly List<Seat> _seats = new List<Seat>();
        private readonly List<Heart> _hearts = new List<Heart>();
        private readonly List<Pop> _pops = new List<Pop>();
        private readonly List<Line> _chat = new List<Line>();
        private readonly Dictionary<string, MiniPerson> _faces = new Dictionary<string, MiniPerson>();
        private readonly MiniPerson _host;

        private MiniWatch _watch;
        private bool _box;
        private string _lotTitle = "";
        private int _lotNo, _lotCount;
        private bool _star;
        private float _lotIn = 1f;      // saatin sahneye gelişi (0-1)
        private long _price;
        private string _leader = "";
        private bool _playerLeads;
        private float _pricePop;
        private string _say = "";
        private float _sayT, _talk;
        private string _hostMood = "happy";
        private float _hostBlink = 2f;
        private int _call;              // 0 sessiz, 1 satıyorum, 2 satıyorum, 3 sattım
        private float _strike = 1f;     // tokmağın inişi (0-1; 1: durur)
        private bool _struck = true;
        private float _playerRaise, _playerFor;
        private bool _over, _soldToPlayer, _unsold;
        private string _stamp = "";
        private float _stampT;
        private float _flash, _confetti, _heartWait;

        public bool StreamMode => _mode == Stage.Stream;
        public bool OwnMode => _mode == Stage.Own;
        /// <summary>Yayını izleyen sayısı (telefondaki mezat).</summary>
        public int Viewers = 120;
        /// <summary>Kendi müzayedende oyuncu sahnedeki tokmağa dokundu.</summary>
        public Action GavelTapped;
        /// <summary>Tokmak indi (ses ekrandan).</summary>
        public Action Struck;

        public MiniAuction(Stage mode, int seed, IReadOnlyList<HallPerson> crowd = null) : base(seed)
        {
            _mode = mode;
            Limit = 1e9f;
            Used = true;
            _host = mode == Stage.Stream
                ? new MiniPerson(1717, false, 2, Persona.Yazilimci)
                : new MiniPerson(AuctionHall.HostLook, true, 3, Persona.IsInsani);
            if (mode != Stage.Stream) Fill(crowd ?? AuctionHall.People);
        }

        private void Fill(IReadOnlyList<HallPerson> crowd)
        {
            for (int i = 0; i < crowd.Count && i < (_mode == Stage.Own ? 6 : 9); i++)
            {
                var h = crowd[i];
                _seats.Add(new Seat
                {
                    Name = h.Name, Paddle = h.Paddle, Person = new MiniPerson(h.Look, h.Female, 2, h.Persona), BlinkAt = Rand(0.5f, 5f), Nod = Rand(0f, 6f),
                });
            }
        }

        /// <summary>Kısa ekranda salondakiler küçülür: arka sıranın isimleri öndekilerin arkasında kalmasın.</summary>
        private float OwnFit => Math.Clamp(Height / 1374f, 0.7f, 1f);

        protected override void Layout()
        {
            for (int i = 0; i < _seats.Count; i++)
            {
                var s = _seats[i];
                if (_mode == Stage.Own)
                {
                    bool back = i < 3;
                    s.X = back ? -290f + i * 290f : -310f + (i - 3) * 310f;
                    s.Y = back ? -Height * 0.085f : Height * 0.205f;
                    s.S = (back ? 0.86f : 1.06f) * OwnFit;
                }
                else
                {
                    bool back = i < 5;
                    s.X = back ? -400f + i * 200f : new[] { -395f, -205f, 215f, 405f }[i - 5];
                    s.Y = back ? Height * 0.31f : Height * 0.5f + 10f;
                    s.S = back ? 0.78f : 0.98f;
                }
            }
        }

        // ------------------------------------------------------------------
        //  Ekranın çağırdıkları

        /// <summary>Kürsüye yeni parça çıkar.</summary>
        public void SetLot(WatchModel model, bool box, string title, int number, int count, bool star, bool animate = true)
        {
            _watch = model == null ? null : new MiniWatch(model);
            _box = box;
            _lotTitle = title ?? "";
            _lotNo = number;
            _lotCount = count;
            _star = star;
            _lotIn = animate ? 0f : 1f;
            _over = _soldToPlayer = _unsold = false;
            _stamp = "";
            _call = 0;
            _confetti = 0f;
            _pops.Clear();
            foreach (var s in _seats) { s.Mood = "neutral"; s.Raise = s.RaiseFor = 0f; s.Out = false; }
            if (star && animate) _flash = 1.6f;
        }

        /// <summary>Fiyat tabelası (animasyonsuz; ekran yeniden kurulunca).</summary>
        public void SetPrice(long price, string leader, bool player)
        {
            _price = price;
            _leader = leader ?? "";
            _playerLeads = player;
        }

        /// <summary>Yeni teklif: pankart kalkar, fiyat tabelası zıplar, mezatçı söyler.</summary>
        public void Bid(string name, long amount, bool player, int jump = 1, bool snipe = false)
        {
            string old = _leader;
            SetPrice(amount, name, player);
            _pricePop = 1f;
            _call = 0;
            string price = Money.Format(amount);
            Play(MiniSfx.Whoosh, player ? 1.15f : 0.95f, 0.45f);
            if (player)
            {
                _playerRaise = 0f;
                _playerFor = 1.7f;
                Talk(Pick("Sizden " + price + "!", price + ", ön sıradan!", "Güzel! " + price + " oldu."), "bigsmile");
            }
            else
            {
                string who = _mode == Stage.Stream ? "@" + name : name;
                Talk(snipe ? "Son anda! " + price + "!" : jump > 1 ? "Vay! " + price + " birden!"
                    : Pick(who + ": " + price + "!", price + " oldu! Artıran?", price + "! Başka?"), jump > 1 || snipe ? "bigsmile" : "happy");
            }
            foreach (var s in _seats)
            {
                if (s.Name == name && !player)
                {
                    s.RaiseFor = 1.6f;
                    s.BounceFor = 0.5f;
                    SetMood(s, "happy", 60f);
                }
                else if (s.Name == old) SetMood(s, jump > 1 ? "annoyed" : "neutral", 3f);
                else if (jump > 1 && Chance(0.5f)) SetMood(s, "bigsmile", 1.4f);
            }
            if (_mode == Stage.Stream)
            {
                _pops.Insert(0, new Pop { Name = player ? "Sen" : "@" + name, Text = price, Person = player ? null : Face(name), Player = player });
                if (_pops.Count > 3) _pops.RemoveAt(3);
                for (int i = 0; i < (jump > 1 || snipe ? 9 : 4); i++) AddHeart();
            }
        }

        /// <summary>"Satıyorum" çağrısı: 1 ve 2; 0 lambaları söndürür.</summary>
        public void Call(int level)
        {
            if (level == _call || _over) return;
            _call = level;
            if (level == 0) return;
            Play(MiniSfx.Tick, 0.7f + level * 0.15f, 0.9f);
            string price = Money.Format(_price);
            Talk(level == 1 ? price + "... Satıyorum..." : "Satıyoruuum...", "happy");
        }

        /// <summary>Tokmak iner: satıldı.</summary>
        public void Sold(string name, long price, bool player)
        {
            if (_over) return;
            SetPrice(price, name, player);
            _over = true;
            _soldToPlayer = player;
            _call = 3;
            _strike = 0f;
            _struck = false;
            _stamp = player ? "SENİN!" : "SATILDI";
            _stampT = 0f;
            Talk(player ? "SATTIM! Hayırlı olsun!" : "SATTIM! " + (_mode == Stage.Stream ? "@" + name : name) + "!", "bigsmile");
            foreach (var s in _seats)
            {
                s.BounceFor = 1.8f;
                SetMood(s, s.Name == name && !player ? "bigsmile" : "happy", 60f);
                if (s.Name == name && !player) s.RaiseFor = 2.2f;
            }
        }

        /// <summary>Parça satılmadan geri çekildi.</summary>
        public void Passed(string text = "GERİ ÇEKİLDİ")
        {
            if (_over) return;
            _over = _unsold = true;
            _call = 0;
            _stamp = text;
            _stampT = 0f;
            foreach (var s in _seats) SetMood(s, Chance(0.5f) ? "annoyed" : "neutral", 60f);
        }

        /// <summary>Mezat bitmiş hâliyle açılır (ekran yeniden kurulunca).</summary>
        public void ShowSold(bool player)
        {
            _over = true;
            _soldToPlayer = player;
            _call = 3;
            _stamp = player ? "SENİN!" : "SATILDI";
            _stampT = 10f;
        }

        /// <summary>Kendi müzayedende: kimse artırmıyor.</summary>
        public void Silence(int level)
        {
            foreach (var s in _seats)
            {
                s.Nod += 0.5f;
                if (s.Name != _leader && Chance(0.3f + level * 0.12f)) SetMood(s, level >= 3 ? "annoyed" : "neutral", 4f);
            }
            _call = Math.Min(2, level);
        }

        /// <summary>Öndeki alıcı vazgeçti.</summary>
        public void Withdraw(string name, long price, string leader)
        {
            foreach (var s in _seats)
                if (s.Name == name) { SetMood(s, "annoyed", 60f); s.RaiseFor = 0f; }
            SetPrice(price, leader, false);
            _pricePop = 1f;
            Play(MiniSfx.Buzz, 0.8f, 0.6f);
        }

        /// <summary>Hikâye anlatıldı: salon ısınır.</summary>
        public void Excite()
        {
            foreach (var s in _seats) { SetMood(s, Chance(0.6f) ? "bigsmile" : "happy", 5f); s.BounceFor = 0.5f; }
            _call = 0;
        }

        public void Say(string text) => Talk(text, "happy");

        /// <summary>Yayının sohbet satırı.</summary>
        public void Chat(string name, string text)
        {
            _chat.Add(new Line { Name = name, Text = text });
            if (_chat.Count > 3) _chat.RemoveAt(0);
            if (Chance(0.6f)) AddHeart();
        }

        private void Talk(string text, string mood)
        {
            _say = text;
            _sayT = 0f;
            _talk = MathF.Min(1.6f, 0.4f + text.Length * 0.035f);
            _hostMood = mood;
        }

        private void SetMood(Seat s, string mood, float seconds)
        {
            s.Mood = mood;
            s.MoodFor = seconds;
        }

        private MiniPerson Face(string name)
        {
            if (_faces.TryGetValue(name, out var p)) return p;
            uint h = 2166136261;
            foreach (char c in name) h = (h ^ c) * 16777619;
            bool female = name.EndsWith("ayse", StringComparison.Ordinal) || name.EndsWith("selin", StringComparison.Ordinal);
            _faces[name] = p = new MiniPerson((int)(h % 9000), female, 1);
            return p;
        }

        private void AddHeart()
        {
            if (_mode != Stage.Stream || _hearts.Count > 26) return;
            _hearts.Add(new Heart { X = Rand(400f, 470f), Y = Height / 2f - 40f, V = Rand(150f, 260f), Phase = Rand(0f, 6f), R = Rand(18f, 32f), Color = Pick(0xF0506E, 0xFF8A5C, 0xF5CD4E, 0xB07CE8, 0xFF9CB4) });
        }

        // ------------------------------------------------------------------

        private float GavelX => _mode == Stage.Own ? 330f : _mode == Stage.Hall ? 372f : 350f;
        private float GavelY => _mode == Stage.Own ? Height * 0.5f - 126f : _mode == Stage.Hall ? DeskY - 6f : Height * 0.5f - 120f;
        private float DeskY => _mode == Stage.Own ? Height * 0.5f - 114f : Height * 0.06f;

        protected override void Down(MiniVec p)
        {
            if (_mode == Stage.Own && MiniVec.Dist(p.X, p.Y, GavelX - 40f, GavelY - 30f) < 170f) GavelTapped?.Invoke();
            else if (_mode == Stage.Stream) { AddHeart(); AddHeart(); Play(MiniSfx.Pop, 1.2f, 0.25f); }
        }

        protected override void Tick(float dt)
        {
            _lotIn = MathF.Min(1f, _lotIn + dt * 1.6f);
            _pricePop = Approach(_pricePop, 0f, dt * 3f);
            _sayT += dt;
            _talk = MathF.Max(0f, _talk - dt);
            _stampT += dt;
            _hostBlink -= dt;
            if (_hostBlink < -0.13f) _hostBlink = Rand(2f, 5f);
            if (_sayT > 2.6f && !_over) _hostMood = "happy";

            _playerFor -= dt;
            _playerRaise = Approach(_playerRaise, _playerFor > 0f ? 1f : 0f, dt * 5f);
            foreach (var s in _seats)
            {
                s.RaiseFor -= dt;
                s.Raise = Approach(s.Raise, s.RaiseFor > 0f ? 1f : 0f, dt * 5.5f);
                s.BounceFor -= dt;
                s.Bounce = s.BounceFor > 0f ? MathF.Abs(MathF.Sin(Clock * 11f + s.Nod)) * 9f : Approach(s.Bounce, 0f, dt * 50f);
                s.BlinkAt -= dt;
                if (s.BlinkAt < -0.13f) s.BlinkAt = Rand(2f, 6f);
                s.MoodFor -= dt;
                if (s.MoodFor <= 0f && s.Mood != "neutral" && !_over) s.Mood = "neutral";
            }

            if (_strike < 1f)
            {
                _strike = MathF.Min(1f, _strike + dt * 2.6f);
                if (!_struck && _strike > 0.55f)
                {
                    _struck = true;
                    Shake = 16f;
                    Struck?.Invoke();
                    if (Struck == null) Play(MiniSfx.Thud);
                    Burst(GavelX - 70f, GavelY, 14, 340f, 9f, 0xFFE48A, 0xFFFFFF);
                    if (_soldToPlayer || _mode == Stage.Own)
                    {
                        _confetti = 1.6f;
                        Play(MiniSfx.Fanfare, 1f, 0.6f);
                    }
                }
            }
            if (_confetti > 0f)
            {
                _confetti -= dt;
                for (int i = 0; i < 2; i++)
                {
                    var q = Part(Rand(-500f, 500f), -Height / 2f - 10f, Rand(-60f, 60f), Rand(180f, 360f), C(Pick(0xF5CD4E, 0xF0506E, 0x4E8AC8, 0x3FA563, 0xFFFFFF)), Rand(8f, 15f), Rand(1.6f, 2.4f), 120f);
                    q.Square = true;
                    q.Spin = Rand(-7f, 7f);
                    q.Grow = 0.8f;
                }
            }
            if (_flash > 0f)
            {
                float was = _flash;
                _flash -= dt;
                if ((int)(was * 4f) != (int)(_flash * 4f) && _mode != Stage.Stream) Play(MiniSfx.Tick, 1.8f, 0.25f);
            }
            if (_mode == Stage.Stream)
            {
                foreach (var p in _pops) p.T += dt;
                foreach (var l in _chat) l.T += dt;
                _heartWait -= dt;
                if (_heartWait <= 0f) { _heartWait = Rand(0.5f, 1.5f); AddHeart(); }
                for (int i = _hearts.Count - 1; i >= 0; i--)
                {
                    var h = _hearts[i];
                    h.Y -= h.V * dt;
                    h.Phase += dt * 3f;
                    if (h.Y < -Height * 0.24f) _hearts.RemoveAt(i);
                }
            }
        }

        // ------------------------------------------------------------------
        //  Çizim

        protected override void Draw()
        {
            switch (_mode)
            {
                case Stage.Hall: DrawHall(); break;
                case Stage.Stream: DrawStream(); break;
                default: DrawOwn(); break;
            }
        }

        private void DrawHall()
        {
            float h = Height, top = -h / 2f, floor = h * 0.2f;
            // Duvar: bordo kumaş, ahşap lambri
            D.Rect(-512f, top, 1024f, h, C(0x6E2632), C(0x431520));
            for (int i = 0; i < 9; i++)
                for (int k = 0; k < 5; k++)
                {
                    float x = -470f + i * 118f + (k % 2) * 59f, y = top + 60f + k * 96f;
                    D.Poly(C(0x8A3643, 0.5f), x, y - 22f, x + 14f, y, x, y + 22f, x - 14f, y);
                }
            D.Rect(-512f, floor - 150f, 1024f, 160f, C(0x6B4226), C(0x4A2B17));
            for (int i = 0; i < 7; i++) D.BoxLine(-498f + i * 145f, floor - 136f, 128f, 120f, 8f, 4f, C(0x8C5C36));
            D.Rect(-512f, floor - 156f, 1024f, 9f, C(0xA9763F));

            // Perdeler
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 4; i++)
                {
                    float x = s * (512f - i * 27f);
                    D.Poly(C(i % 2 == 0 ? 0x9C1F2E : 0x7F1724), x, top, x - s * 30f, top, x - s * (24f - i * 3f), floor - 10f, x, floor - 10f);
                }
            D.Rect(-512f, top, 1024f, 46f, C(0x8C1A28), C(0x6B111D));
            for (int i = 0; i < 11; i++) D.Arc(-465f + i * 93f, top + 40f, 46f, 9f, 0f, MathF.PI, C(0xD9A441));

            // Fiyat tabelası
            Board(-150f, top + 116f, 560f);
            Lamps(300f, top + 116f);
            // Sahne
            D.Rect(-512f, floor - 8f, 1024f, h, C(0x8A5A34), C(0x4F301A));
            D.Rect(-512f, floor - 8f, 1024f, 10f, C(0xC68C52));
            // Spot
            float beam = 0.10f + 0.02f * MathF.Sin(Clock * 1.7f);
            D.Poly(C(0xFFF0BE, beam), -330f, top + 40f, -270f, top + 40f, -60f, floor + 24f, -380f, floor + 24f);
            D.Glow(-220f, floor + 20f, 40f, 230f, C(0xFFE7A8, 0.35f));
            Stand(-220f, floor + 4f, 1.05f);

            // Kürsü ve mezatçı
            float bob = _talk > 0f ? MathF.Sin(Clock * 15f) * 3f : 0f;
            _host.Bust(D, 235f, DeskY + 76f + bob, 400f, _hostMood, _hostBlink < 0f);
            Podium(262f, DeskY, 330f, floor + 66f - DeskY);
            Gavel(GavelX, GavelY, 1f, _host.Style.Cloth, _host.Style.Skin);
            Bubble(_say, 110f, DeskY - 356f, 44f, 1);

            // Salon: önde oturanlar arkadan
            foreach (var s in _seats)
            {
                float y = s.Y - s.Bounce;
                if (s.Raise > 0.01f) Paddle(s.X + 92f * s.S, y - 70f * s.S - 190f * s.S * Ease(s.Raise), s.S, s.Paddle.ToString(), 0xF3E6C4, s.Person.Style.Cloth, s.Person.Style.Skin, y);
                s.Person.Back(D, s.X, y, s.S);
                Chair(s.X, y, s.S);
            }
            PlayerPaddle(h / 2f);
        }

        private void DrawStream()
        {
            float h = Height, top = -h / 2f, desk = h / 2f - 150f;
            // Stüdyo
            D.Rect(-512f, top, 1024f, h, C(0x3B2A63), C(0x1D1636));
            D.Glow(120f, top + 230f, 40f, 520f, C(0xB26BFF, 0.32f));
            D.Glow(-420f, desk - 60f, 20f, 420f, C(0x2FC6C0, 0.24f));
            // Raflarda saatler
            for (int r = 0; r < 2; r++)
            {
                float y = top + 214f + r * 150f;
                D.Box(-486f, y, 300f, 14f, 6f, C(0x5D4696));
                for (int i = 0; i < 3; i++)
                {
                    float x = -430f + i * 94f;
                    int c = new[] { 0xF0A04B, 0x54C6B8, 0xE46A8A, 0x8FB4F0, 0xF5CD4E, 0xB48CF0 }[r * 3 + i];
                    if ((i + r) % 2 == 0)
                    {
                        D.Disc(x, y - 40f, 38f, C(c));
                        D.Disc(x, y - 40f, 29f, C(0xFFF7E6));
                        float a = Clock * (0.6f + i * 0.2f);
                        D.Zig(5f, C(0x3A2E4A), x, y - 40f, x + MathF.Cos(a) * 20f, y - 40f + MathF.Sin(a) * 20f);
                        D.Zig(5f, C(0x3A2E4A), x, y - 40f, x, y - 54f);
                    }
                    else
                    {
                        D.Box(x - 28f, y - 62f, 56f, 62f, 8f, C(c));
                        D.Box(x - 20f, y - 50f, 40f, 24f, 5f, C(0xFFFFFF, 0.5f));
                    }
                }
            }
            // Halka ışık ve neon yazı
            D.Ring(214f, top + 300f, 236f, 236f, 26f, C(0xFFFFFF, 0.16f));
            D.Ring(214f, top + 300f, 236f, 236f, 12f, C(0xFFE9C4, 0.75f));

            float bob = _talk > 0f ? MathF.Sin(Clock * 15f) * 4f : MathF.Sin(Clock * 1.5f) * 2f;
            _host.Bust(D, 214f, desk + 40f + bob, 500f, _hostMood, _hostBlink < 0f);
            // Masa
            D.Rect(-512f, desk, 1024f, h, C(0x7C5CC4), C(0x4A3488));
            D.Rect(-512f, desk, 1024f, 12f, C(0xA98BEA));
            float glow = 0.6f + 0.4f * MathF.Sin(Clock * 2.4f);
            D.Rect(-512f, desk + 20f, 1024f, 6f, C(0x5BE3DA, glow));
            Stand(-66f, desk + 70f, 1.12f);
            Lamps(352f, desk + 100f);
            Gavel(GavelX + 60f, GavelY + 40f, 0.95f, _host.Style.Cloth, _host.Style.Skin);

            // Rozetler
            float pulse = 1f + 0.04f * MathF.Sin(Clock * 5f);
            D.Save();
            D.Translate(-406f, top + 52f);
            D.Scale(pulse, pulse);
            D.Box(-84f, -30f, 168f, 60f, 18f, C(0xE5304A));
            D.Disc(-54f, 0f, 10f, C(0xFFFFFF, 0.55f + 0.45f * MathF.Sin(Clock * 6f)));
            D.Text("CANLI", 14f, 0f, 32, MiniDraw.White);
            D.Restore();
            D.Box(-306f, top + 22f, 176f, 60f, 18f, C(0x000000, 0.45f));
            D.Img("Icons/people", -274f, top + 52f, 38f, 38f);
            D.Text((Viewers + (int)(6f * MathF.Sin(Clock * 0.7f))).ToString(), -196f, top + 52f, 30, MiniDraw.White);

            Bubble(_say, -20f, top + 146f, 38f, 1);
            // Son teklifler
            for (int i = 0; i < _pops.Count; i++)
            {
                var p = _pops[i];
                float t = Ease(p.T * 3.2f), y = desk - 246f + i * 82f, a = i == 0 ? 1f : i == 1 ? 0.75f : 0.5f;
                float x = Lerp(-860f, -494f, t), w = 312f;
                D.Alpha = a;
                D.Box(x, y - 34f, w, 68f, 34f, C(p.Player ? 0x2F8F57 : i == 0 ? 0xE5304A : 0x000000, p.Player || i == 0 ? 0.92f : 0.5f));
                D.Disc(x + 34f, y, 30f, C(0xFFFFFF, 0.25f));
                if (p.Person != null) p.Person.Bust(D, x + 34f, y + 34f, 74f, i == 0 ? "bigsmile" : "neutral");
                else D.Img("Icons/star", x + 34f, y, 46f, 46f);
                D.Text(p.Name, x + 74f, y - 13f, 24, C(0xFFFFFF, 0.85f), -1, false, 222f);
                D.Text(p.Text, x + 74f, y + 15f, 30, MiniDraw.White, -1, false, 240f);
                D.Alpha = 1f;
            }
            foreach (var q in _hearts)
            {
                float a = Clamp01((q.Y + h * 0.24f) / 160f);
                D.Img("Icons/heart", q.X + MathF.Sin(q.Phase) * 16f, q.Y, q.R * 2f, q.R * 2f, MathF.Sin(q.Phase) * 0.2f, a, 0.5f, 0.5f, 1f, 1f, C(q.Color));
            }
            // Sohbet
            for (int i = 0; i < _chat.Count; i++)
            {
                var l = _chat[i];
                float y = h / 2f - 34f - (_chat.Count - 1 - i) * 50f, w = MathF.Min(620f, 60f + (l.Name.Length + l.Text.Length + 2) * 13.4f);
                float x = Lerp(-520f - w, -494f, Ease(l.T * 4f));
                float nameW = l.Name.Length * 13.2f + 26f;
                D.Box(x, y - 22f, w, 44f, 20f, C(0x000000, i == _chat.Count - 1 ? 0.6f : 0.42f));
                D.Text("@" + l.Name, x + 18f, y, 22, C(GoldLight), -1, false, nameW);
                D.Text(l.Text, x + 24f + nameW, y, 22, MiniDraw.White, -1, false, w - nameW - 40f);
            }
        }

        private void DrawOwn()
        {
            float h = Height, top = -h / 2f;
            // Salonun arkası: kapı, pencereler, avize
            D.Rect(-512f, top, 1024f, h, C(0x7A2D39), C(0x4A1822));
            D.Rect(-512f, top + h * 0.3f, 1024f, h, C(0x6B4226), C(0x3E2413));
            for (int i = 0; i < 7; i++) D.BoxLine(-498f + i * 145f, top + h * 0.3f + 16f, 128f, 180f, 8f, 4f, C(0x8C5C36));
            for (int s = -1; s <= 1; s += 2)
            {
                D.Box(s * 330f - 92f, top + 70f, 184f, 250f, 80f, C(0xD9A441));
                D.Box(s * 330f - 80f, top + 82f, 160f, 238f, 70f, C(0x2E4664));
                D.Glow(s * 330f, top + 190f, 10f, 110f, C(0x9CC4EE, 0.35f));
                D.Rect(s * 330f - 4f, top + 84f, 8f, 236f, C(0xD9A441));
                D.Rect(s * 330f - 80f, top + 190f, 160f, 8f, C(0xD9A441));
            }
            Chandelier(0f, top + 20f);

            foreach (var s in _seats)
                if (s.Name == _leader && !_over) D.Glow(s.X, s.Y - 160f * s.S, 30f, 250f * s.S, C(0xFFE08A, 0.4f + 0.1f * MathF.Sin(Clock * 5f)));
            for (int i = 0; i < _seats.Count; i++)
            {
                var s = _seats[i];
                float y = s.Y - s.Bounce, w = 330f * s.S;
                // Koltuk
                D.Box(s.X - w * 0.36f, y - w * 0.62f, w * 0.72f, w * 0.75f, 34f, C(0x7F1724));
                D.BoxLine(s.X - w * 0.36f, y - w * 0.62f, w * 0.72f, w * 0.75f, 34f, 7f, C(0xD9A441));
                if (s.Raise > 0.01f) Paddle(s.X + w * 0.42f, y - w * 0.18f - w * 0.62f * Ease(s.Raise), s.S * 1.05f, s.Paddle.ToString(), 0xF3E6C4, s.Person.Style.Cloth, s.Person.Style.Skin, y);
                s.Person.Bust(D, s.X, y + w * 0.12f, w, s.Mood, s.BlinkAt < 0f);
                if (i % 3 == 2 || i == _seats.Count - 1) Bench(i - i % 3, i, s.Y + w * 0.12f - 8f, i < 3 ? 90f : h);
            }

            // Kürsün
            float d = DeskY;
            D.Rect(-512f, d + 6f, 1024f, 100f, C(0x000000, 0.25f));
            D.Poly(C(0x8A5A34), -512f, d + 26f, -430f, d - 20f, 430f, d - 20f, 512f, d + 26f);
            D.Rect(-512f, d + 26f, 1024f, 110f, C(0x6B4226), C(0x42270F));
            D.Rect(-512f, d + 22f, 1024f, 9f, C(0xC68C52));
            Stand(-330f, d + 40f, 0.71f * OwnFit);
            Board(-20f, d - 34f, 330f);
            Lamps(-20f, d + 48f);
            Gavel(GavelX, GavelY, 1.25f, 0x2E3A55, 0xE8B992);
            if (_call >= 1 && !_over)
            {
                float a = 0.5f + 0.5f * MathF.Sin(Clock * 7f);
                D.Ring(GavelX - 50f, GavelY - 20f, 126f, 126f, 8f, C(GoldLight, a));
            }
        }

        /// <summary>Oturanların önündeki ahşap sıra: gövdeler arkasında kalır, isimler üstünde yazar.</summary>
        private void Bench(int from, int to, float y, float height)
        {
            D.Rect(-512f, y, 1024f, height, C(0x7A4E2C), C(0x4A2D18));
            D.Rect(-512f, y, 1024f, 9f, C(0xC68C52));
            for (int i = from; i <= to; i++) NameTag(_seats[i], y + 48f);
        }

        private void NameTag(Seat s, float y)
        {
            float w = 60f + s.Name.Length * 13f;
            bool lead = s.Name == _leader && !_playerLeads;
            D.Box(s.X - w / 2f, y - 34f, w, 40f, 18f, C(lead ? 0xE8B830 : 0x000000, lead ? 0.95f : 0.5f));
            D.Text(s.Name, s.X, y - 14f, 22, C(lead ? 0x3A2410 : 0xFFFFFF), 0, false, w - 16f);
        }

        private void Chandelier(float x, float y)
        {
            D.Rect(x - 3f, y - 30f, 6f, 70f, C(0xD9A441));
            D.Arc(x, y + 20f, 120f, 9f, 0.1f, MathF.PI - 0.1f, C(0xD9A441), true);
            for (int i = -2; i <= 2; i++)
            {
                float cx = x + i * 58f, cy = y + 134f - MathF.Abs(i) * 34f;
                D.Rect(cx - 5f, cy - 34f, 10f, 26f, C(0xFFF7E6));
                D.Glow(cx, cy - 44f, 4f, 70f, C(0xFFE7A8, 0.5f + 0.08f * MathF.Sin(Clock * 6f + i)));
                D.Disc(cx, cy - 42f, 7f, C(0xFFF3C0));
                D.Poly(C(0xBFE0F2, 0.8f), cx, cy + 22f, cx + 7f, cy + 8f, cx, cy - 4f, cx - 7f, cy + 8f);
            }
        }

        /// <summary>Fiyat tabelası: parça numarası, fiyat, önde olan.</summary>
        private void Board(float x, float y, float w)
        {
            bool own = _mode == Stage.Own;
            float h = own ? 116f : 152f;
            D.Box(x - w / 2f - 8f, y - h / 2f - 8f, w + 16f, h + 16f, 18f, C(0xD9A441));
            D.Box(x - w / 2f, y - h / 2f, w, h, 12f, C(0x17131A));
            float k = 1f + 0.14f * _pricePop;
            uint c = C(_playerLeads ? 0x7CE39C : 0xFFD86A);
            if (!own && _lotCount > 0)
            {
                D.Text("PARÇA " + _lotNo + "/" + _lotCount, x - w / 2f + 22f, y - h / 2f + 26f, 24, C(0xB9A98F), -1, false);
                if (_star) D.Text("GÜNÜN YILDIZI", x + w / 2f - 22f, y - h / 2f + 26f, 24, C(0xFFD86A), 1, false);
            }
            D.Save();
            D.Translate(x, own ? y - 16f : y + 8f);
            D.Scale(k, k);
            D.Text(_price > 0 ? Money.Format(_price) : "—", 0f, 0f, own ? 50 : 62, c, 0, false, w - 40f);
            D.Restore();
            string lead = _price <= 0 ? "teklif bekleniyor" : _playerLeads ? "teklif sende" : _leader;
            D.Text(lead, x, y + h / 2f - 24f, 25, C(0xE9DFC8), 0, false, w - 40f);
        }

        /// <summary>Kadife standın üstünde saat (ya da kapalı kutu).</summary>
        private void Stand(float x, float y, float s)
        {
            float t = Ease(_lotIn), drop = (1f - t) * -140f;
            D.Save();
            D.Translate(x, y);
            D.Scale(s, s);
            // Silindir kaide
            D.Box(-118f, -46f, 236f, 84f, 20f, C(0x4A0F1A));
            D.Box(-118f, -58f, 236f, 40f, 20f, C(0xA32638));
            D.Box(-104f, -54f, 208f, 16f, 8f, C(0xC94A5A, 0.7f));
            D.Rect(-118f, 14f, 236f, 8f, C(0xD9A441));
            D.Alpha *= t;
            D.Translate(0f, drop);
            if (_box) Crate();
            else if (_watch != null)
            {
                D.Glow(0f, -190f, 20f, 210f, C(_star ? 0xFFD86A : 0xFFF0BE, 0.34f));
                D.Poly(C(0x2A1015), -56f, -46f, 56f, -46f, 34f, -120f, -34f, -120f);
                _watch.Full(D, 0f, -196f + MathF.Sin(Clock * 1.3f) * 3f, 196f);
                if (_star)
                    for (int i = 0; i < 4; i++)
                    {
                        float q = (Clock * 0.6f + i * 0.25f) % 1f;
                        D.Star(MathF.Cos(i * 1.7f + 0.4f) * 118f, -190f + MathF.Sin(i * 2.3f) * 110f, 12f * MathF.Sin(q * MathF.PI), C(0xFFF3C0));
                    }
            }
            D.Restore();
            if (_stamp.Length > 0)
            {
                float q = Clamp01(_stampT * 4f - 0.6f);
                if (q > 0f)
                {
                    float k = s * (1f + (1f - Ease(q)) * 1.2f);
                    float w = 70f + _stamp.Length * 25f;
                    D.Save();
                    D.Translate(x, y - 170f * s);
                    D.Rotate(-0.18f);
                    D.Scale(k, k);
                    D.Alpha *= q;
                    D.Box(-w / 2f, -38f, w, 76f, 12f, C(_unsold ? 0x5A5560 : _soldToPlayer || _mode == Stage.Own ? 0x2F8F57 : 0xC22B3C));
                    D.BoxLine(-w / 2f + 7f, -31f, w - 14f, 62f, 8f, 4f, C(0xFFFFFF, 0.8f));
                    D.Text(_stamp, 0f, 0f, 40, MiniDraw.White, 0, false, w - 30f);
                    D.Restore();
                }
            }
        }

        private void Crate()
        {
            float r = MathF.Sin(Clock * 7f) * 0.012f;
            D.Save();
            D.Translate(0f, -50f);
            D.Rotate(r);
            D.Box(-100f, -170f, 200f, 170f, 12f, C(0x5E3E22));
            for (int i = 0; i < 3; i++) D.Box(-94f, -164f + i * 54f, 188f, 48f, 6f, C(i % 2 == 0 ? 0x9A6C3C : 0x8A5E32));
            D.Box(-94f, -164f, 26f, 158f, 5f, C(0x6E4824));
            D.Box(68f, -164f, 26f, 158f, 5f, C(0x6E4824));
            D.Box(-108f, -190f, 216f, 34f, 10f, C(0xA97843));
            D.Text("?", 0f, -84f, 96, C(0xFFE08A));
            D.Restore();
        }

        private void Podium(float x, float y, float w, float h)
        {
            D.Poly(C(0x3E2413), x - w / 2f + 8f, y + 20f, x + w / 2f - 8f, y + 20f, x + w / 2f - 28f, y + h, x - w / 2f + 28f, y + h);
            D.Poly(C(0x7A4A28), x - w / 2f + 16f, y + 20f, x + w / 2f - 16f, y + 20f, x + w / 2f - 36f, y + h - 6f, x - w / 2f + 36f, y + h - 6f);
            D.Box(x - w / 2f - 14f, y, w + 28f, 30f, 12f, C(0x9A6236));
            D.Box(x - w / 2f - 8f, y + 3f, w + 16f, 9f, 4f, C(0xCB9259));
            // Mikrofon
            D.Zig(6f, C(0x2B2B33), x - 96f, y + 4f, x - 84f, y - 46f, x - 58f, y - 66f);
            D.Disc(x - 52f, y - 70f, 15f, C(0x2B2B33));
            D.Disc(x - 56f, y - 74f, 6f, C(0x6B6B75));
        }

        /// <summary>Satıyorum, satıyorum, sattım lambaları.</summary>
        private void Lamps(float x, float y)
        {
            D.Box(x - 104f, y - 32f, 208f, 64f, 30f, C(0x17131A));
            for (int i = 0; i < 3; i++)
            {
                bool on = _call > i;
                int c = _call >= 3 ? 0x4FD27A : i == 0 ? 0xF5CD4E : 0xF08A3C;
                float lx = x + (i - 1) * 62f;
                if (on) D.Glow(lx, y, 10f, 54f, C(c, 0.6f));
                D.Disc(lx, y, 21f, C(on ? c : 0x3A3340));
                D.Disc(lx - 6f, y - 7f, 6f, C(0xFFFFFF, on ? 0.8f : 0.18f));
            }
        }

        private void Gavel(float x, float y, float s, uint sleeve, uint skin)
        {
            // Kütük
            D.Save();
            D.Translate(x, y);
            D.Scale(s, s);
            D.Box(-118f, -14f, 96f, 24f, 10f, C(0x4A2B17));
            D.Box(-118f, -20f, 96f, 16f, 8f, C(0x8C5C36));
            float r;
            bool held = _strike < 1f;
            if (_strike < 0.45f) r = Lerp(0f, 0.95f, Smooth(_strike / 0.45f));
            else if (_strike < 0.58f) r = Lerp(0.95f, 0f, (_strike - 0.45f) / 0.13f);
            else r = 0.2f * MathF.Sin((_strike - 0.58f) / 0.42f * MathF.PI);
            if (!held && _call >= 1 && !_over) { r = 0.32f + 0.05f * MathF.Sin(Clock * 5f); held = true; }
            D.Translate(62f, -30f);
            D.Rotate(r);
            if (held)
            {
                D.Poly(C((int)sleeve), 34f, -24f, 150f, 20f, 140f, 84f, 26f, 26f);
                D.Box(16f, -26f, 30f, 54f, 8f, C(0xF2EFE8));
            }
            D.Box(-124f, -9f, 140f, 18f, 9f, C(0x9A6236));
            D.Box(-124f, -7f, 130f, 6f, 3f, C(0xCB9259));
            D.Box(-158f, -46f, 58f, 78f, 14f, C(0x6B3E1E));
            D.Box(-152f, -42f, 20f, 70f, 9f, C(0x9A6236));
            D.Rect(-158f, -26f, 58f, 8f, C(0xD9A441));
            D.Rect(-158f, 6f, 58f, 8f, C(0xD9A441));
            if (held)
            {
                D.Disc(4f, 2f, 25f, C((int)skin));
                for (int i = 0; i < 3; i++) D.Box(-18f + i * 13f, -18f, 11f, 30f, 6f, C(Shade((int)skin, 0.93f)));
            }
            D.Restore();
        }

        private static int Shade(int c, float k) =>
            ((int)(((c >> 16) & 255) * k) << 16) | ((int)(((c >> 8) & 255) * k) << 8) | (int)((c & 255) * k);

        /// <summary>Numaralı pankart, elde.</summary>
        private void Paddle(float x, float y, float s, string number, int color, uint sleeve, uint skin, float shoulderY)
        {
            D.Save();
            D.Translate(x, y);
            D.Scale(s, s);
            float arm = (shoulderY - y) / s;
            D.Box(-19f, 40f, 38f, MathF.Max(20f, arm - 40f), 18f, C((int)sleeve));
            D.Rotate(0.06f * MathF.Sin(Clock * 9f));
            D.Box(-6f, -10f, 12f, 70f, 5f, C(0x8C5C36));
            D.Disc(0f, -44f, 57f, C(0xA9763F));
            D.Disc(0f, -44f, 50f, C(color));
            D.Text(number, 0f, -44f, number.Length > 2 ? 36 : 50, C(0x3A2410), 0, false, 84f);
            D.Disc(0f, 42f, 21f, C((int)skin));
            D.Restore();
        }

        private void PlayerPaddle(float bottom)
        {
            float t = Ease(_playerRaise), y = bottom - 40f - 250f * t + (1f - t) * 60f;
            Paddle(5f, y, 1.45f, "SEN", _playerLeads || _playerRaise > 0f ? 0xF5CD4E : 0xF3E6C4, 0x2E3A55, 0xE8B992, bottom + 40f);
        }

        private void Chair(float x, float y, float s)
        {
            D.Save();
            D.Translate(x, y);
            D.Scale(s, s);
            D.Box(-88f, -84f, 176f, 170f, 26f, C(0x7F1724));
            D.BoxLine(-88f, -84f, 176f, 170f, 26f, 8f, C(0xD9A441));
            for (int i = -1; i <= 1; i++) D.Disc(i * 44f, -34f, 6f, C(0x5A0D18));
            D.Restore();
        }

        /// <summary>Konuşma balonu; kuyruk side yönünde aşağı bakar.</summary>
        private void Bubble(string text, float x, float y, float size, int side)
        {
            if (string.IsNullOrEmpty(text) || _sayT > 2.8f) return;
            float t = Ease(_sayT * 6f), a = Clamp01((2.8f - _sayT) * 4f);
            float w = MathF.Min(540f, 64f + text.Length * size * 0.54f);
            float cx = MathF.Max(-490f + w / 2f, MathF.Min(490f - w / 2f, x));
            D.Save();
            D.Translate(cx, y);
            D.Scale(t, t);
            D.Alpha *= a;
            D.Poly(C(0xFFFBEF), side * 20f, 26f, side * 66f, 26f, side * 92f, 74f);
            D.Box(-w / 2f, -42f, w, 84f, 34f, C(0xFFFBEF));
            D.Text(text, 0f, 0f, (int)size, C(0x3A2410), 0, false, w - 40f);
            D.Restore();
        }

        protected override void Over()
        {
            if (_flash > 0f && _mode != Stage.Stream)
            {
                float f = (_flash * 4f) % 1f;
                D.Star(-420f + ((int)(_flash * 4f) * 277) % 840, Height * 0.24f, 70f * f, C(0xFFFFFF, f));
                if (f > 0.8f) D.Rect(-512f, -Height / 2f, 1024f, Height, C(0xFFFFFF, (f - 0.8f) * 0.5f));
            }
        }
    }
}
