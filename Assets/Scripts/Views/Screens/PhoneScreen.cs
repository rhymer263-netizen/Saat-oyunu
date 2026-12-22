using System;
using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>Her karede bir işlev çağırır (telefondaki geri sayım ve mezat canlandırması için).</summary>
    public sealed class FrameTicker : MonoBehaviour
    {
        public Action Tick;

        private void Update()
        {
            if (Tick != null) Tick();
        }
    }

    /// <summary>
    /// Telefon: ana ekranda duvar kağıdı, saat, bildirim kartları ve üç uygulama.
    ///   Saatgram    : vitrindeki saatlerini paylaş, takipçi kazan; takipçiler müşteri olarak döner.
    ///   Zaman Bank  : kredi çek / öde, vadeli hesaba para yatır / çek.
    ///   Canlı Mezat : açık artırmada rakiplerle teklif yarıştırarak saat al ya da saatini mezatta sat.
    /// Açık artırmanın geri sayımı bu ekranda tutulur; başka yere geçilirse mezat o anki teklifle biter.
    /// </summary>
    public sealed partial class PhoneScreen : ScreenView
    {
        private enum App
        {
            Home = 0,
            Social = 1,
            Bank = 2,
            Auction = 3,
            Calendar = 4,
            Badges = 5,
            SariSite = 6,
        }

        // Telefonun ölçüleri
        private const float SideMargin = 44f;
        private const float BottomMargin = 22f;
        private const float Bezel = 20f;
        private const float StatusHeight = 66f;
        private const float AppBarHeight = 112f;
        private const float HomeBarHeight = 54f;

        private static readonly string[] AppNames =
            { "", SocialMedia.AppName, Bank.AppName, Auctions.AppName, "Takvim", "Rozetler", "Sarı Site" };
        private static readonly string[] AppIds = { "", "social", "bank", "auction", "calendar", "badges", "sarisite" };
        private static readonly string[] AppGlyphs = { "", "camera", "bank", "gavel", "calendar", "trophy", "home" };
        private static readonly Color[] AppColors =
        {
            Theme.Hex(0x1B1F4A), Theme.Hex(0xC8357A), Theme.Hex(0x11505A), Theme.Hex(0x9A1D34), Theme.Hex(0xC2552B), Theme.Hex(0x8A6420),
            Theme.Hex(0xE8B400),
        };
        private const int AppCount = 6;

        // Takvimde gösterilen ay (bugünün ayına göre 0, +1, +2)
        private int _calendarOffset;

        private static readonly Color ScreenDark = Theme.Hex(0x17141C);
        private static readonly Color CardDark = Theme.Hex(0x25212B);
        private static readonly Color Live = Theme.Hex(0xE5483D);

        // Mezat süreleri (saniye)
        private const float FirstCountdown = 7f;
        private const float BidCountdown = 5f;

        private App _app = App.Home;
        private bool _sellTab;

        // Saatgram'da bu açılışta ilk kez görülen gönderi sonuçları (gün numaraları)
        private readonly List<int> _freshPosts = new List<int>();

        // Süren mezatın zamanlaması
        private float _deadline;
        private float _rivalAt = -1f;
        private bool _rivalsIdle;   // şu fiyata artıracak rakip kalmadı (oyuncu teklif verene kadar)
        private bool _snipeChecked; // bu son saniyelerde pusudaki rakibe bakıldı
        private Text _countdownText;
        private RectTransform _countdownFill;

        // Mezatta satış canlandırması
        private AuctionSale _sale;
        private float _saleStart;
        private readonly List<GameObject> _saleRows = new List<GameObject>();
        private GameObject _saleResult;
        private Text _salePrice;
        private Text _saleLeader;

        public PhoneScreen(GameUI ui) : base(ui)
        {
        }

        public override string StateKey =>
            "phone|" + _app + "|" + _sellTab + "|" + Game.State.day + "|" + (Game.Auction != null) + "|" + (_sale != null) + "|" +
            _calendarOffset + "|" + _siteTab + "|" + _openAd;

        public override void OnHide()
        {
            CloseAd();
            FinishAuctionNow();
            _sale = null;
            _freshPosts.Clear();
        }

        /// <summary>Süren mezatı o anki en yüksek teklifle bitirir (telefondan çıkılınca).</summary>
        private void FinishAuctionNow()
        {
            var a = Game.Auction;
            if (a != null && !a.Finished) Ui.Report(Game.AuctionClose());
            if (a != null) Game.AuctionDismiss();
            ResetRivalClock();
        }

        private void ResetRivalClock()
        {
            _rivalAt = -1f;
            _rivalsIdle = false;
            _snipeChecked = false;
        }

        private void Open(App app)
        {
            if (_app == App.Auction && app != App.Auction) FinishAuctionNow();
            if (app != App.Auction) _sale = null;
            if (app != App.Social) _freshPosts.Clear();
            if (app != App.Calendar) _calendarOffset = 0;
            CloseAd();
            _app = app;
            if (app == App.Bank) Game.GuideVisit(Onboarding.Bank);
            else if (app == App.Auction) Game.GuideVisit(Onboarding.Auction);
            else if (app == App.Calendar) Game.GuideVisit(Onboarding.Calendar);
            else if (app == App.SariSite) Game.GuideVisit(Onboarding.SariSite);
            Ui.RefreshNow();
        }

        /// <summary>Telefonun ana ekranında mıyız?</summary>
        public bool AtHome => _app == App.Home;

        /// <summary>Açık uygulamayı kapatıp ana ekrana döner (Telefon sekmesine yeniden dokununca).</summary>
        public void Home() => Open(App.Home);

        // ------------------------------------------------------------------
        //  Telefonun gövdesi
        // ------------------------------------------------------------------

        public override void Build(ScreenHost host)
        {
            var root = host.Root;
            ShopBackdrop(root, Game.ActiveShop, 0.35f);
            _countdownText = null;
            _countdownFill = null;
            _saleRows.Clear();
            _saleResult = null;

            // Gövde: koyu çerçeve, içinde yuvarlak köşeli ekran
            var body = UIKit.MakePanel(root, Theme.Hex(0x0B0B0E), 96f, "Phone");
            UIKit.AddShadow(body, new Color(0f, 0f, 0f, 0.6f), 16f);
            body.raycastTarget = true;
            UIKit.Stretch(body.rectTransform, SideMargin, SideMargin, host.HudBottom + 22f, BottomMargin);
            var rim = UIKit.MakeOutline(body.transform, Theme.Hex(0x4A4A55), 96f, "Rim", true);
            rim.raycastTarget = false;
            foreach (float y in new[] { 260f, 380f })
            {
                var key = UIKit.MakePanel(body.transform, Theme.Hex(0x2A2A32), 4f, "SideKey");
                key.rectTransform.anchorMin = key.rectTransform.anchorMax = new Vector2(1f, 1f);
                key.rectTransform.pivot = new Vector2(0f, 1f);
                key.rectTransform.sizeDelta = new Vector2(8f, 90f);
                key.rectTransform.anchoredPosition = new Vector2(0f, -y);
            }

            var screen = UIKit.MakePanel(body.transform, ScreenDark, 78f, "Screen");
            UIKit.Stretch(screen.rectTransform, Bezel, Bezel, Bezel, Bezel);
            // Yuvarlak köşeli maske: duvar kâğıdı ve uygulamalar ekranın köşelerinden taşmasın
            screen.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var s = screen.rectTransform;

            if (_app == App.Home) BuildHome(host, s);
            else BuildApp(host, s);

            StatusBar(s);
            HomeBar(s);
        }

        /// <summary>Oyundaki saate göre telefonun saati: sabah 08:45, dükkân açıkken müşterilerle ilerler, akşam 19:30.</summary>
        private string Clock()
        {
            var g = Game;
            if (g.Phase == DayPhase.Morning) return "08:45";
            if (g.Phase == DayPhase.Evening) return "19:30";
            int total = Mathf.Max(1, g.State.customersToday);
            int minutes = 9 * 60 + Mathf.RoundToInt(9f * 60f * g.State.customerIndex / total);
            return (minutes / 60).ToString("00") + ":" + (minutes % 60).ToString("00");
        }

        private void StatusBar(RectTransform screen)
        {
            var bar = UIKit.MakeRect("StatusBar", screen);
            UIKit.DockTop(bar, StatusHeight);
            // Sarı Site'nin açık sarı başlığında yazılar koyu olur
            var ink = _app == App.SariSite ? SiteInk : Theme.Text;
            var time = UIKit.MakeBold(bar, Clock(), 30, ink, TextAnchor.MiddleLeft);
            UIKit.Stretch(time.rectTransform, 64f, 0f, 8f, 0f);

            var notch = UIKit.MakePanel(bar, Theme.Hex(0x0B0B0E), 22f, "Notch");
            UIKit.PlaceTop(notch.rectTransform, 0f, 12f, 200f, 44f);

            // Sağda sinyal çubukları ve pil
            for (int i = 0; i < 4; i++)
            {
                var sig = UIKit.MakePanel(bar, ink, 2f, "Signal");
                sig.rectTransform.anchorMin = sig.rectTransform.anchorMax = new Vector2(1f, 0.5f);
                sig.rectTransform.pivot = new Vector2(0f, 0f);
                sig.rectTransform.sizeDelta = new Vector2(8f, 10f + i * 6f);
                sig.rectTransform.anchoredPosition = new Vector2(-190f + i * 13f, -14f);
            }
            var battery = UIKit.MakeOutline(bar, ink, 8f, "Battery");
            battery.rectTransform.anchorMin = battery.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            battery.rectTransform.pivot = new Vector2(1f, 0.5f);
            battery.rectTransform.sizeDelta = new Vector2(62f, 30f);
            battery.rectTransform.anchoredPosition = new Vector2(-60f, 4f);
            var level = UIKit.MakePanel(battery.transform, ink, 4f, "Level");
            UIKit.Stretch(level.rectTransform, 5f, 18f, 5f, 5f);
        }

        private void HomeBar(RectTransform screen)
        {
            var hit = UIKit.MakeImage(screen, null, new Color(0f, 0f, 0f, 0f), "HomeBar");
            UIKit.DockBottom(hit.rectTransform, HomeBarHeight);
            var pill = UIKit.MakePanel(hit.transform, new Color(1f, 1f, 1f, 0.75f), 5f, "Pill");
            UIKit.Place(pill.rectTransform, 260f, 10f);
            if (_app != App.Home) UIKit.AddButton(hit, () => Open(App.Home));
        }

        // ------------------------------------------------------------------
        //  Ana ekran
        // ------------------------------------------------------------------

        private void BuildHome(ScreenHost host, RectTransform screen)
        {
            var g = Game;
            var wall = UIKit.MakeArt(screen, "Phone/wallpaper", "Wallpaper");
            UIKit.Stretch(wall.rectTransform);
            var fit = wall.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = 900f / 1700f;

            var clock = UIKit.MakeBold(screen, Clock(), 150, Theme.Text, TextAnchor.MiddleCenter);
            UIKit.AddShadow(clock, new Color(0f, 0f, 0f, 0.35f), 4f);
            UIKit.PlaceTop(clock.rectTransform, 0f, StatusHeight + 40f, 800f, 170f);
            var date = UIKit.MakeBold(screen, "Gün " + g.State.day + "  ·  " + g.WeekdayName, 36, Theme.TextSoft,
                TextAnchor.MiddleCenter);
            UIKit.PlaceTop(date.rectTransform, 0f, StatusHeight + 210f, 800f, 50f);

            // Bildirimler: dokununca ilgili uygulama açılır.
            var list = UIKit.MakeRect("Notifications", screen);
            UIKit.Stretch(list, 34f, 34f, StatusHeight + 300f, 330f);
            var v = UIKit.VStack(list.gameObject, 18f, 0, TextAnchor.UpperCenter);
            v.childControlHeight = true;
            v.childForceExpandHeight = false;

            // Haberler (gece hırsız, polis, ünlü...) ve alınmamış rozet ödülleri en üstte
            var news = g.TodayNews;
            if (news.Count > 0)
                Notification(list, App.Calendar, news[0].title + ": " + news[0].body, true);
            if (g.UnclaimedAchievements > 0)
                Notification(list, App.Badges, g.UnclaimedAchievements + " rozetin ödülü seni bekliyor. Almak için dokun!", true);
            if (SariSiteBadge > 0)
                Notification(list, App.SariSite, SariSiteAlert(), true);

            var results = g.UnseenPostResults;
            if (results.Count > 0)
            {
                var last = results[0];
                int gained = 0;
                foreach (var p in results) gained += p.gained;
                string text = (last.day == g.State.day - 1 ? "Dünkü" : "Gün " + last.day) + " gönderin " + Digits(last.likes) +
                              " beğeni aldı!";
                if (results.Count > 1) text += " (+" + (results.Count - 1) + " gönderi daha)";
                text += " +" + Digits(gained) + " takipçi. Görmek için dokun.";
                Notification(list, App.Social, text, true);
            }
            else
            {
                string social = g.PostedToday
                    ? "Bugünkü gönderin yayında. Beğeniler yarın belli olur."
                    : g.State.followers == 0
                        ? "Dükkânının hesabını aç: vitrindeki bir saati paylaş!"
                        : "Takipçilerin yeni gönderi bekliyor (" + Digits(g.State.followers) + " takipçi).";
                Notification(list, App.Social, social);
            }

            foreach (var t in g.VisibleTrends.GetRange(0, Math.Min(1, g.VisibleTrends.Count)))
            {
                bool rumor = t.Rumor(g.State.day);
                Notification(list, App.Social, (rumor ? "SÖYLENTİ: " : "GÜNDEM: ") + Trends.Name(t.Category) + " " +
                                                (rumor ? "yarın" : "bugün") + " +%" + t.percent + "! Haberi okumak için dokun.", !t.seen);
            }

            // Takvim: sıradaki önemli olay
            var upcoming = g.CalendarEntries(g.State.day, g.State.day + 13);
            if (upcoming.Count > 0 && news.Count == 0)
            {
                var e = upcoming[0];
                Notification(list, App.Calendar, UIKit.UpperTr(Calendar.Relative(e.Day, g.State.day)) + ": " + e.Title +
                                                 (string.IsNullOrEmpty(e.Detail) ? "" : " — " + e.Detail));
            }

            int open = 0;
            bool stolenLot = false, heirloomLot = false;
            foreach (var lot in g.AuctionLots)
            {
                if (!lot.Done) open++;
                if (!lot.Done && lot.stolenId > 0) stolenLot = true;
                if (!lot.Done && lot.heirloom) heirloomLot = true;
            }
            string auction = heirloomLot
                ? "Dedenin saati bugün mezatta! Seri no " + Heirloom.Serial + ", kaçırma."
                : g.HeirloomStage == HeirloomStep.Buyer
                    ? "@" + g.HeirloomBuyer + " dedenin saatini " + Money.Format(g.HeirloomOffer) + "'ye geri vermeye razı."
                    : stolenLot
                        ? "Çalınan saatin mezatta çıktı! Geri almak için teklif ver."
                        : open > 0
                            ? "Bugün " + open + " saat açık artırmada. Kaçırma!"
                            : "Bugünün mezatı bitti. Yarın yeni saatler gelecek.";
            Notification(list, App.Auction, auction, stolenLot || heirloomLot);

            string bank = g.State.bankDebt > 0
                ? "Kredi borcun " + Money.Format(g.State.bankDebt) + ". Her gün %1 faiz işler."
                : g.State.bankSavings > 0
                    ? "Vadeli hesabında " + Money.Format(g.State.bankSavings) + " var."
                    : g.InsuredCount == 0 && g.StockMarketValue > 20_000
                        ? "Vitrinin değerli! Saatlerini tek tek sigortalayıp hırsızlığa karşı kendini koru."
                        : "Kredi limitin " + Money.Format(g.LoanLimit) + ". İhtiyacın olursa buradayız.";
            if (list.childCount < 6) Notification(list, App.Bank, bank);

            // Uygulama simgeleri (alt rafta)
            var dock = UIKit.MakePanel(screen, new Color(1f, 1f, 1f, 0.16f), 60f, "Dock");
            UIKit.PlaceBottom(dock.rectTransform, 0f, HomeBarHeight + 14f, 920f, 250f);
            var h = UIKit.HStack(dock.gameObject, 0f, 0, TextAnchor.MiddleCenter, true);
            h.childControlHeight = false;
            for (int i = 1; i <= AppCount; i++) AppIcon(dock.transform, (App)i);
        }

        private void AppIcon(Transform parent, App app)
        {
            var cell = UIKit.MakeRect("App", parent);
            UIKit.SetLayout(cell.gameObject, flexibleWidth: 1f, minHeight: 230f, preferredHeight: 230f);
            cell.sizeDelta = new Vector2(0f, 230f);
            var icon = UIKit.MakeArt(cell, "Phone/app_" + AppIds[(int)app], "Icon");
            UIKit.PlaceTop(icon.rectTransform, 0f, 22f, 112f, 112f);
            icon.raycastTarget = true;
            Tutorial.Tag(UIKit.AddButton(icon, () => Open(app)), "phone." + AppIds[(int)app]);
            int badge = app == App.Social ? Game.UnseenPostResults.Count + Game.UnseenTrends
                : app == App.Badges ? Game.UnclaimedAchievements
                : app == App.Calendar ? Game.TodayNews.Count
                : app == App.SariSite ? SariSiteBadge : 0;
            if (badge > 0)
            {
                var dot = UIKit.MakeCircle(cell, Live, "Badge");
                UIKit.PlaceTop(dot.rectTransform, 56f, 2f, 50f, 50f);
                UIKit.AddShadow(dot, new Color(0f, 0f, 0f, 0.4f), 3f);
                var n = UIKit.MakeBold(dot.transform, badge.ToString(), 30, Theme.Text, TextAnchor.MiddleCenter);
                UIKit.Stretch(n.rectTransform);
            }
            var label = UIKit.MakeBold(cell, AppNames[(int)app], 21, Theme.Text, TextAnchor.MiddleCenter);
            UIKit.AddShadow(label, new Color(0f, 0f, 0f, 0.5f), 2f);
            UIKit.PlaceTop(label.rectTransform, 0f, 152f, 140f, 40f);
        }

        private void Notification(RectTransform list, App app, string text, bool highlight = false)
        {
            var card = UIKit.MakePanel(list, highlight ? Theme.WithAlpha(AppColors[(int)app], 0.88f) : new Color(0.08f, 0.07f, 0.12f, 0.72f),
                36f, "Notification");
            card.raycastTarget = true;
            var h = UIKit.HStack(card.gameObject, 18f, 0, TextAnchor.MiddleLeft);
            h.padding = new RectOffset(22, 26, 20, 20);
            h.childControlHeight = true;
            h.childForceExpandHeight = false;
            var icon = UIKit.MakeArt(card.transform, "Phone/app_" + AppIds[(int)app], "Icon");
            UIKit.FixedSize(icon.gameObject, 76f, 76f);
            var col = UIKit.MakeColumn(card.transform, 2f);
            UIKit.MakeBold(col, UIKit.UpperTr(AppNames[(int)app]), 22, Theme.TextMuted);
            var t = UIKit.MakeLabel(col, text, 28, Theme.Text);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.AddButton(card, () => Open(app));
        }

        // ------------------------------------------------------------------
        //  Uygulama çerçevesi
        // ------------------------------------------------------------------

        private void BuildApp(ScreenHost host, RectTransform screen)
        {
            bool site = _app == App.SariSite; // parlak sarı başlık, koyu yazı
            var color = site ? SiteYellow : AppColors[(int)_app];
            var ink = site ? SiteInk : Theme.Text;
            var bg = UIKit.MakeImage(screen, null, ScreenDark, "AppBackground");
            UIKit.Stretch(bg.rectTransform);

            // Başlık çubuğu (durum çubuğunun altına kadar uygulamanın renginde)
            var head = UIKit.MakeImage(screen, null, color, "AppBar");
            UIKit.DockTop(head.rectTransform, StatusHeight + AppBarHeight);
            if (!site)
            {
                var shine = UIKit.MakeShadeOverlay(head.transform, new Color(0f, 0f, 0f, 0.28f));
                shine.raycastTarget = false;
            }

            var title = UIKit.MakeRect("Title", head.transform);
            title.anchorMin = new Vector2(0f, 0f);
            title.anchorMax = new Vector2(1f, 0f);
            title.pivot = new Vector2(0.5f, 0f);
            title.sizeDelta = new Vector2(0f, AppBarHeight);
            title.anchoredPosition = Vector2.zero;
            var tr = UIKit.HStack(title.gameObject, 14f, 0, TextAnchor.MiddleCenter);
            tr.childControlHeight = false;
            tr.childForceExpandWidth = false;
            if (!site) UIKit.MakeIcon(title, AppGlyphs[(int)_app], 52f, Theme.Text);
            int size = site ? 52 : 44;
            var label = UIKit.MakeBold(title, site ? "sarı site" : AppNames[(int)_app], size, ink, TextAnchor.MiddleCenter);
            if (!site) UIKit.AddShadow(label, new Color(0f, 0f, 0f, 0.3f), 2f);
            UIKit.FitTextHeight(label, size);

            var back = UIKit.MakeImage(head.transform, null, new Color(0f, 0f, 0f, 0f), "Back");
            back.rectTransform.anchorMin = back.rectTransform.anchorMax = new Vector2(0f, 0f);
            back.rectTransform.pivot = new Vector2(0f, 0f);
            back.rectTransform.sizeDelta = new Vector2(120f, AppBarHeight);
            back.rectTransform.anchoredPosition = Vector2.zero;
            var arrow = UIKit.MakeIcon(back.transform, "arrowleft", 46f, ink);
            UIKit.Place(arrow.rectTransform, 46f, 46f, 6f, 0f);
            UIKit.AddButton(back, () =>
            {
                if (_openAd != null) BackToList(); // açık ilandan önce listeye dönülür
                else Open(App.Home);
            });

            var area = UIKit.MakeRect("AppArea", screen);
            UIKit.Stretch(area, 0f, 0f, StatusHeight + AppBarHeight, HomeBarHeight);

            switch (_app)
            {
                case App.Social:
                    BuildSocial(host, area);
                    break;
                case App.Bank:
                    BuildBank(host, area);
                    break;
                case App.Auction:
                    BuildAuction(host, area);
                    break;
                case App.Calendar:
                    BuildCalendar(host, area);
                    break;
                case App.Badges:
                    BuildBadges(host, area);
                    break;
                case App.SariSite:
                    BuildSariSite(host, area);
                    break;
            }
        }

        // ------------------------------------------------------------------
        //  Saatgram
        // ------------------------------------------------------------------

        private void BuildSocial(ScreenHost host, RectTransform area)
        {
            var g = Game;
            var list = host.MakeScrollIn(area, 26f, 40f, 22f, 26);

            // Gece gelen beğeniler: Saatgram açılınca bir kez gösterilir.
            var unseen = g.UnseenPostResults;
            if (unseen.Count > 0)
            {
                foreach (var p in unseen) _freshPosts.Add(p.day);
                g.MarkPostResultsSeen();
            }
            if (_freshPosts.Count > 0) Results(list);

            // Gündem: trend haberleri
            var trends = g.VisibleTrends;
            if (trends.Count > 0)
            {
                Section(list, "Gündem");
                foreach (var t in trends) TrendPost(list, t);
                g.MarkTrendsSeen();
            }

            // Profil
            var profile = Card(list);
            var top = UIKit.MakeRow(profile, 24f);
            var avatar = UIKit.MakeCircle(top, Theme.Gold, "Avatar");
            UIKit.FixedSize(avatar.gameObject, 130f, 130f);
            var ring = UIKit.MakeOutline(avatar.transform, AppColors[(int)App.Social], 65f, "Ring", true);
            ring.raycastTarget = false;
            var ai = UIKit.MakeIcon(avatar.transform, "watch", 74f, Theme.OnGold);
            UIKit.Place(ai.rectTransform, 74f, 74f);
            var stats = UIKit.MakeRow(top, 0f, true);
            UIKit.SetLayout(stats.gameObject, flexibleWidth: 1f);
            Stat(stats, g.State.posts.Count.ToString(), "gönderi");
            Stat(stats, Digits(g.State.followers), "takipçi");
            Stat(stats, "+" + g.SocialCustomers, "müşteri/gün");
            UIKit.MakeBold(profile, "@" + Handle(), 32, Theme.Text);
            UIKit.MakeLabel(profile, (string.IsNullOrEmpty(g.ActiveShop.name) ? "" : g.ActiveShop.name + ": ") +
                "Saat alır, satar, tamir ederiz. " + g.ActiveDistrict.Name + " dükkânımıza bekleriz!", 26,
                Theme.TextMuted);

            if (g.SocialCustomers < SocialMedia.MaxCustomers)
            {
                int per = SocialMedia.FollowersPerCustomer;
                int next = (g.State.followers / per + 1) * per;
                Progress(profile, (float)(g.State.followers % per) / per, AppColors[(int)App.Social]);
                UIKit.MakeLabel(profile, "Her " + per + " takipçi dükkânına günde +1 müşteri getirir. Sonrakine " +
                                         Digits(next - g.State.followers) + " takipçi kaldı.", 24, Theme.TextSoft);
            }
            else
            {
                UIKit.MakeLabel(profile, "Takipçilerin dükkânına günde +" + SocialMedia.MaxCustomers + " müşteri getiriyor (en fazla).", 24,
                    Theme.PositiveText);
            }

            // Gönderilerin: profilde küçük fotoğraflar (en yenisi başta)
            if (g.State.posts.Count > 0) ProfileGrid(profile);

            Tutorial.Offer("saatgram"); // kısa film: paylaş, beğeni topla, müşteri gelsin

            // Bugünün paylaşımı
            Section(list, "Bugün paylaş");
            if (g.PostedToday)
            {
                var note = Card(list);
                UIKit.MakeWarning(note, "Bugünkü gönderin yayında. Kaç beğeni aldığını yarın göreceksin; yeni bir saati de yarın paylaşabilirsin.",
                    Theme.PositiveText, "check");
            }
            else if (g.State.inventory.Count == 0)
            {
                var note = Card(list);
                UIKit.MakeWarning(note, "Paylaşacak saatin yok. Önce vitrine saat koy.", Theme.TextSoft, "info");
            }
            else
            {
                var where = new List<string>();
                foreach (var s in g.TodayPostScenes) where.Add(PostScenes.Name(s));
                var hint = UIKit.MakeLabel(list, "Bugün çekim yapabileceğin yerler: " + string.Join(", ", where) +
                                                 ". Bir saate dokun, fotoğrafın yerini seç. Saate yakışan yer daha çok beğeni getirir.",
                    26, Theme.TextMuted);
                hint.horizontalOverflow = HorizontalWrapMode.Wrap;
                WatchGrid(list, g.State.inventory, AskPostScene, "camera", "post.watch");
            }

            // Akış: başkalarının bugünkü ve dünkü gönderileri; senin gönderin de aralarında
            Section(list, "Akış");
            Feed(list);
        }

        /// <summary>Gönderilerin gece topladığı beğeniler (üstte, büyük).</summary>
        private void Results(RectTransform list)
        {
            var g = Game;
            var card = UIKit.MakeCard(list, Theme.WithAlpha(AppColors[(int)App.Social], 0.9f), 28, 10);
            var head = UIKit.MakeRow(card, 14f);
            UIKit.MakeIcon(head, "heart", 48f, Theme.Text);
            UIKit.MakeBold(head, "Gönderilerin beğeni topladı!", 36, Theme.Text);
            int gained = 0;
            foreach (var post in g.State.posts)
            {
                if (!_freshPosts.Contains(post.day)) continue;
                var model = Catalog.Get(post.modelId);
                if (model == null) continue;
                gained += post.gained;
                var row = UIKit.MakeRow(card, 18f);
                var icon = WatchIcon.Create(row, model, 70f, post.defects);
                UIKit.FixedSize(icon.gameObject, 70f, 70f * WatchIcon.Aspect);
                var col = UIKit.MakeColumn(row, 0f);
                UIKit.MakeBold(col, model.FullName, 28, Theme.Text);
                UIKit.MakeLabel(col, "Gün " + post.day + " gönderisi", 22, Theme.TextSoft);
                var right = UIKit.MakeColumn(row, 0f, 0f, TextAnchor.MiddleRight);
                UIKit.MakeBold(right, Digits(post.likes) + " beğeni", 34, Theme.Text, TextAnchor.MiddleRight);
                UIKit.MakeBold(right, "+" + Digits(post.gained) + " takipçi", 26, Theme.PositiveText, TextAnchor.MiddleRight);
            }
            UIKit.MakeLabel(card, "Toplam +" + Digits(gained) + " takipçi. Şu an " + Digits(g.State.followers) + " takipçin var, " +
                                  "günde +" + g.SocialCustomers + " müşteri getiriyorlar.", 26, Theme.Text)
                .horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        private string Handle()
        {
            return "saatci." + Game.ActiveShop.districtId;
        }

        private static void Stat(Transform row, string value, string caption)
        {
            var col = UIKit.MakeColumn(row, 0f, 1f, TextAnchor.MiddleCenter);
            UIKit.EqualWidth(col);
            UIKit.MakeBold(col, value, 40, Theme.Text, TextAnchor.MiddleCenter);
            UIKit.MakeLabel(col, caption, 22, Theme.TextMuted, TextAnchor.MiddleCenter);
        }

        /// <summary>Gündem haberi: hangi tarz saatin fiyatı fırladı, ne kadar sürecek, vitrinde kaç tane var.</summary>
        private void TrendPost(RectTransform list, TrendState t)
        {
            var g = Game;
            bool rumor = t.Rumor(g.State.day);
            var color = rumor ? Theme.Warning : Theme.Positive;
            var card = Card(list, 24, 12f);
            var head = UIKit.MakeRow(card, 14f);
            var av = UIKit.MakeCircle(head, color, "Avatar");
            UIKit.FixedSize(av.gameObject, 64f, 64f);
            var ic = UIKit.MakeIcon(av.transform, Trends.Icon(t.Category), 38f, Theme.Text);
            UIKit.Place(ic.rectTransform, 38f, 38f);
            var name = UIKit.MakeBold(head, "@" + t.author, 28, Theme.Text);
            UIKit.SetLayout(name.gameObject, flexibleWidth: 1f);
            UIKit.MakeTag(head, rumor ? "SÖYLENTİ" : "TREND", color, Theme.Text, 22, 40f, rumor ? "chat" : "arrowup");

            var text = UIKit.MakeLabel(card, Trends.Headline(t), 30, Theme.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;

            int days = t.endDay - t.startDay + 1;
            string when = rumor ? "Yarından itibaren " + days + " gün"
                : t.endDay == g.State.day ? "Sadece bugün!" : "Bugün ve yarın";
            var chips = UIKit.MakeRow(card, 12f, true);
            UIKit.MakeTile(chips, Trends.Icon(t.Category), color, "+%" + t.percent, Trends.Name(t.Category), 96f, 36, color);
            UIKit.MakeTile(chips, "calendar", Theme.TextSoft, when, rumor ? "fiyatlar yükselecek" : "fiyatlar yüksek", 96f, 26);

            var mine = g.WatchesIn(t.Category);
            if (mine.Count == 0)
            {
                UIKit.MakeLabel(card, "Vitrininde bu tarzda saat yok. " + (rumor ? "Bugün bulursan yarın kârlı satarsın!" : "Satıcılar da trendi duydu, biraz pahalı ister."),
                    24, Theme.TextMuted).horizontalOverflow = HorizontalWrapMode.Wrap;
                return;
            }
            var line = UIKit.MakeLabel(card, "Vitrininde bu tarzda " + mine.Count + " saat var" +
                                             (rumor ? ": satma, yarını bekle!" : ": alıcılar bunlar için daha çok para verir. Etiketi yükselt!"),
                24, color == Theme.Warning ? Theme.Warning : Theme.PositiveText, TextAnchor.MiddleLeft, FontStyle.Bold);
            line.horizontalOverflow = HorizontalWrapMode.Wrap;
            var row = UIKit.MakeRow(card, 10f);
            for (int i = 0; i < mine.Count && i < 5; i++)
            {
                var frame = UIKit.MakePanel(row, Theme.Hex(0x3A2230), 16f, "Mini");
                UIKit.FixedSize(frame.gameObject, 110f, 120f);
                var w = WatchIcon.Create(frame.transform, mine[i].Model, 86f, mine[i].defects);
                UIKit.Place(w, 86f, 86f * WatchIcon.Aspect * 0.85f);
            }
        }

        // Saatgram gönderileri
        private const float PostPhotoHeight = 675f;  // telefondaki kart 900 birim genişliğinde, fotoğraf 4:3
        private const float ModalPhotoHeight = 600f; // açılır penceredeki kart biraz daha dar
        private const float ScenePhotoHeight = 300f; // sahne seçimindeki küçük fotoğraflar
        private const float GridCell = 266f;         // profildeki kare fotoğraflar
        private const int FeedToday = 6;
        private const int FeedYesterday = 3;
        private static readonly Color HeartColor = Theme.Hex(0xE0457B);
        private static readonly Color[] AvatarColors =
        {
            Theme.Hex(0x3F7CAC), Theme.Hex(0x8E5BB5), Theme.Hex(0x2E8B6E), Theme.Hex(0xC0563B), Theme.Hex(0xB08A2E),
            Theme.Hex(0x5A6B7A), Theme.Hex(0xA6466B),
        };

        /// <summary>Akıştaki bir gönderi (başkasının ya da senin).</summary>
        private sealed class PostView
        {
            public string Author, When, Caption, Likes, CommentAuthor, Comment;
            public PostScene Scene;
            public WatchModel Model;
            public int Defects, Look, Comments;
            public IList<string> Extras;
            public bool Mine, Shop, Fresh;
        }

        /// <summary>Akış: bugünün ve dünün gönderileri (başkalarının; senin o günkü gönderin de araya girer).</summary>
        private void Feed(RectTransform list)
        {
            var g = Game;
            int day = g.State.day;
            FeedDay(list, SocialMedia.Feed(g.State.seed, day, FeedToday, g.TodayWeather, 0), OwnPostOn(day));
            if (day > 1)
                FeedDay(list, SocialMedia.Feed(g.State.seed, day - 1, FeedYesterday, g.WeatherOn(day - 1), 1), OwnPostOn(day - 1));
        }

        private void FeedDay(RectTransform list, List<FeedPost> posts, SocialPost mine)
        {
            const int at = 1; // senin gönderin ikinci sırada
            bool placed = false;
            for (int i = 0; i < posts.Count; i++)
            {
                if (i == at && mine != null)
                {
                    PostCard(list, OwnView(mine), PostPhotoHeight);
                    placed = true;
                }
                PostCard(list, FeedView(posts[i]), PostPhotoHeight);
            }
            if (!placed && mine != null) PostCard(list, OwnView(mine), PostPhotoHeight);
        }

        private SocialPost OwnPostOn(int day)
        {
            foreach (var p in Game.State.posts)
                if (p.day == day) return p;
            return null;
        }

        private static string Ago(int days) => days <= 0 ? "bugün" : days == 1 ? "dün" : days + " gün önce";

        private static PostView FeedView(FeedPost p)
        {
            var model = Catalog.Get(p.ModelId);
            if (model == null) return null;
            return new PostView
            {
                Author = p.Author,
                When = Ago(p.DaysAgo),
                Caption = p.Text,
                Likes = Digits(p.Likes) + " beğeni",
                CommentAuthor = p.CommentAuthor,
                Comment = p.Comment,
                Comments = p.Comment == null ? 0 : 1 + p.Likes / 60,
                Scene = p.Scene,
                Model = model,
                Look = p.Look,
                Extras = p.Extras,
                Shop = p.Shop,
            };
        }

        private PostView OwnView(SocialPost post)
        {
            var g = Game;
            var model = Catalog.Get(post.modelId);
            if (model == null) return null;
            var v = new PostView
            {
                Author = Handle(),
                When = Ago(g.State.day - post.day),
                Caption = post.caption,
                Likes = post.revealed
                    ? Digits(post.likes) + " beğeni  ·  +" + Digits(post.gained) + " takipçi"
                    : "Beğeniler yarın belli olacak…",
                Scene = SceneOf(post),
                Model = model,
                Defects = post.defects,
                Extras = ExtrasOf(post),
                Mine = true,
                Fresh = _freshPosts.Contains(post.day),
            };
            if (post.revealed)
            {
                SocialMedia.OwnComment(g.State.seed, post.day, out v.CommentAuthor, out v.Comment);
                v.Comments = 1 + post.likes / 60;
            }
            return v;
        }

        private static PostScene SceneOf(SocialPost post) =>
            PostScenes.IsValid(post.scene) ? (PostScene)post.scene : PostScene.Vitrin;

        private static IList<string> ExtrasOf(SocialPost post) =>
            string.IsNullOrEmpty(post.extras) ? null : post.extras.Split(',');

        /// <summary>Gönderi kartı: hesap ve çekim yeri, fotoğraf, beğeniler, saatin adı, açıklama ve ilk yorum.</summary>
        private static void PostCard(RectTransform parent, PostView v, float photoHeight)
        {
            if (v == null) return;
            var card = Card(parent, 0, 0f);
            var head = UIKit.MakeRow(card, 16f);
            head.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(24, 24, 18, 14);
            Avatar(head, v);
            var names = UIKit.MakeColumn(head, 2f, 1f);
            var nameRow = UIKit.MakeRow(names, 10f);
            UIKit.MakeBold(nameRow, "@" + v.Author, 28, Theme.Text);
            if (v.Mine) UIKit.MakeTag(nameRow, "SEN", Theme.Gold, Theme.OnGold, 18, 34f);
            else if (v.Shop) UIKit.MakeTag(nameRow, "DÜKKÂN", AppColors[(int)App.Social], Theme.Text, 18, 34f);
            if (v.Fresh) UIKit.MakeTag(nameRow, "YENİ", Theme.Positive, Theme.Text, 18, 34f);
            UIKit.MakeLabel(names, PostScenes.Name(v.Scene), 22, Theme.TextMuted);
            UIKit.MakeLabel(head, v.When, 22, Theme.TextMuted, TextAnchor.MiddleRight);

            var photo = PostPhoto.Create(card, v.Scene, v.Model, v.Defects, v.Extras);
            UIKit.SetLayout(photo.gameObject, minHeight: photoHeight, preferredHeight: photoHeight);

            var body = UIKit.MakeColumn(card, 8f);
            body.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(24, 24, 14, 24);
            var bar = UIKit.MakeRow(body, 10f);
            UIKit.MakeIcon(bar, "heart", 36f, HeartColor);
            UIKit.MakeBold(bar, v.Likes, 28, Theme.Text);
            if (v.Comments > 0)
            {
                var gap = UIKit.MakeRect("Gap", bar);
                UIKit.FixedSize(gap.gameObject, 12f, 10f);
                UIKit.MakeIcon(bar, "chat", 32f, Theme.TextSoft);
                UIKit.MakeBold(bar, Digits(v.Comments), 26, Theme.TextSoft);
            }
            var tagRow = UIKit.MakeRow(body, 8f);
            UIKit.MakeTag(tagRow, v.Model.FullName, Theme.Shade, Theme.TextSoft, 20, 38f, "watch");
            var caption = UIKit.MakeLabel(body, Rich(v.Author, v.Caption), 26, Theme.TextSoft);
            caption.horizontalOverflow = HorizontalWrapMode.Wrap;
            if (!string.IsNullOrEmpty(v.Comment))
            {
                if (v.Comments > 1) UIKit.MakeLabel(body, Digits(v.Comments) + " yorumun tümünü gör", 22, Theme.TextDim);
                var comment = UIKit.MakeLabel(body, Rich(v.CommentAuthor, v.Comment), 24, Theme.TextMuted);
                comment.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
        }

        private static void Avatar(Transform row, PostView v)
        {
            var color = v.Mine ? Theme.Gold
                : v.Shop ? AppColors[(int)App.Social]
                : AvatarColors[(v.Look & 0x7fffffff) % AvatarColors.Length];
            var av = UIKit.MakeCircle(row, color, "Avatar");
            UIKit.FixedSize(av.gameObject, 68f, 68f);
            if (v.Mine || v.Shop)
            {
                var ic = UIKit.MakeIcon(av.transform, v.Mine ? "watch" : "shop", 38f, v.Mine ? Theme.OnGold : Theme.Text);
                UIKit.Place(ic.rectTransform, 38f, 38f);
                return;
            }
            var letter = UIKit.MakeBold(av.transform, UIKit.UpperTr(v.Author.Substring(0, 1)), 32, Theme.Text, TextAnchor.MiddleCenter);
            UIKit.Stretch(letter.rectTransform);
        }

        /// <summary>"kullanıcı yazı #etiket": kullanıcı adı kalın, etiketler mavi.</summary>
        private static string Rich(string author, string text)
        {
            var sb = new System.Text.StringBuilder();
            sb.Append("<b>").Append(author).Append("</b> ");
            var words = (text ?? "").Split(' ');
            for (int i = 0; i < words.Length; i++)
            {
                if (i > 0) sb.Append(' ');
                var w = words[i];
                if (w.Length > 1 && (w[0] == '#' || w[0] == '@')) sb.Append("<color=#7FB2FF>").Append(w).Append("</color>");
                else sb.Append(w);
            }
            return sb.ToString();
        }

        /// <summary>Profildeki gönderi ızgarası (3 sütun, en yenisi başta); dokununca gönderi büyür.</summary>
        private void ProfileGrid(RectTransform profile)
        {
            const int columns = 3;
            var posts = Game.State.posts;
            RectTransform row = null;
            int shown = 0;
            foreach (var post in posts)
            {
                var model = Catalog.Get(post.modelId);
                if (model == null) continue;
                if (shown % columns == 0)
                {
                    row = UIKit.MakeRow(profile, 6f, true);
                    UIKit.SetLayout(row.gameObject, minHeight: GridCell, preferredHeight: GridCell);
                    row.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = true;
                }
                shown++;
                var photo = PostPhoto.Create(row, SceneOf(post), model, post.defects, ExtrasOf(post));
                UIKit.SetLayout(photo.gameObject, preferredWidth: 0f, flexibleWidth: 1f, minHeight: GridCell);
                var chip = UIKit.MakeTag(photo, post.revealed ? Digits(post.likes) : "yarın", new Color(0f, 0f, 0f, 0.62f), Theme.Text, 20, 38f,
                    post.revealed ? "heart" : "clock");
                UIKit.FitContent(chip.gameObject, true, false);
                UIKit.Set(chip, Vector2.zero, Vector2.zero, new Vector2(10f, 10f), new Vector2(0f, 38f));
                if (_freshPosts.Contains(post.day))
                {
                    var fresh = UIKit.MakeTag(photo, "YENİ", Theme.Positive, Theme.Text, 18, 34f);
                    UIKit.FitContent(fresh.gameObject, true, false);
                    UIKit.Set(fresh, Vector2.one, Vector2.one, new Vector2(-10f, -10f), new Vector2(0f, 34f));
                }
                var item = post;
                UIKit.AddButton(photo.GetComponent<Image>(), () => ShowPost(item));
            }
            // Son satırı boş hücrelerle doldur (fotoğraflar aynı boyda kalsın)
            if (row != null)
                for (int i = shown % columns; i != 0 && i < columns; i++)
                {
                    var spacer = UIKit.MakeRect("Empty", row);
                    UIKit.SetLayout(spacer.gameObject, preferredWidth: 0f, flexibleWidth: 1f);
                }
        }

        private void ShowPost(SocialPost post)
        {
            var modal = Modal.Open(Ui.OverlayLayer, "Gönderin");
            PostCard(modal.Body, OwnView(post), ModalPhotoHeight);
            UIKit.MakeButton(modal.Body, "Kapat", ButtonStyle.Dark, modal.Close, null, 96f, 32);
        }

        /// <summary>Saati nerede çekelim? Bugünkü yerler, saatle birlikte küçük fotoğrafları ve saate ne kadar yakıştıkları.</summary>
        private void AskPostScene(WatchItem watch)
        {
            var g = Game;
            var modal = Modal.Open(Ui.OverlayLayer, "Nerede çekelim?");
            var info = UIKit.MakeLabel(modal.Body, watch.Model.FullName + ". Saate yakışan yer daha çok beğeni getirir.", 28,
                Theme.TextSoft, TextAnchor.MiddleCenter);
            info.horizontalOverflow = HorizontalWrapMode.Wrap;
            var extras = g.TrayExtras(watch);
            var scenes = g.TodayPostScenes;
            RectTransform row = null;
            for (int i = 0; i < scenes.Count; i++)
            {
                if (i % 2 == 0)
                {
                    row = UIKit.MakeRow(modal.Body, 18f, true);
                    row.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = true;
                }
                var scene = scenes[i];
                int fit = PostScenes.Fit(scene, watch.Model, watch.defects, watch.box);
                var tile = UIKit.MakeCard(row, CardDark, 10, 6f, false);
                UIKit.SetLayout(tile.gameObject, preferredWidth: 0f, flexibleWidth: 1f);
                var photo = PostPhoto.Create(tile, scene, watch.Model, watch.defects, extras);
                UIKit.SetLayout(photo.gameObject, minHeight: ScenePhotoHeight, preferredHeight: ScenePhotoHeight);
                UIKit.MakeBold(tile, PostScenes.Name(scene), 28, Theme.Text, TextAnchor.MiddleCenter);
                var color = fit >= 2 ? Theme.PositiveText : fit <= 0 ? Theme.NegativeText : Theme.TextMuted;
                var why = UIKit.MakeLabel(tile, FitNote(scene, fit, watch), 22, color, TextAnchor.MiddleCenter);
                why.horizontalOverflow = HorizontalWrapMode.Wrap;
                var chosen = scene;
                var pick = UIKit.AddButton(tile.GetComponent<Image>(), () =>
                {
                    modal.Close();
                    Ui.Report(g.PostWatch(watch.id, (int)chosen));
                });
                if (i == 0) Tutorial.Tag(pick, "post.scene");
            }
            if (row != null && scenes.Count % 2 == 1)
            {
                var spacer = UIKit.MakeRect("Empty", row);
                UIKit.SetLayout(spacer.gameObject, preferredWidth: 0f, flexibleWidth: 1f);
            }
            UIKit.MakeButton(modal.Body, "Vazgeç", ButtonStyle.Dark, modal.Close, null, 90f, 30);
        }

        /// <summary>Sahnenin bu saate uyumu, nedeniyle birlikte.</summary>
        private static string FitNote(PostScene scene, int fit, WatchItem watch)
        {
            if (scene == PostScene.KutuAcilisi && !watch.box) return "Kutusu yok: -%25 beğeni";
            if (scene == PostScene.Tezgah && watch.defects != 0) return "Restorasyon: kusur cezası yok, +%35";
            if (scene == PostScene.Makro && watch.defects != 0) return "Yakın planda kusurlar belli olur";
            return PostScenes.FitText(fit);
        }

        // ------------------------------------------------------------------
        //  Takvim: ay sayfası, hava tahmini, yaklaşan olaylar, haberler
        // ------------------------------------------------------------------

        private static readonly Color CalToday = Theme.Hex(0xE0A43A);
        private static readonly Color CalCell = Theme.Hex(0x2B2631);
        private static readonly Color CalPast = Theme.Hex(0x1E1B22);

        private void BuildCalendar(ScreenHost host, RectTransform area)
        {
            var g = Game;
            int today = g.State.day;
            var list = host.MakeScrollIn(area, 26f, 40f, 20f, 26);

            // Bugün
            var top = Card(list, 28, 8f);
            var row = UIKit.MakeRow(top, 20f);
            var weather = g.TodayWeather;
            UIKit.MakeIcon(row, Calendar.WeatherIcon(weather), 96f, WeatherTint(weather));
            var col = UIKit.MakeColumn(row, 0f, 1f);
            UIKit.MakeBold(col, Calendar.LongDate(today), 40, Theme.Text);
            UIKit.MakeLabel(col, "Gün " + today + "  ·  " + Calendar.WeatherName(weather), 26, Theme.TextSoft);
            var note = UIKit.MakeLabel(top, Calendar.WeatherNote(weather), 24, Theme.TextMuted);
            note.horizontalOverflow = HorizontalWrapMode.Wrap;
            var special = g.TodaySpecial;
            if (special != null) UIKit.MakeWarning(top, "Bugün " + special.Name + "! " + special.Description, Theme.PositiveText, special.Icon);

            // Haberler
            var news = g.State.news;
            int shown = 0;
            for (int i = news.Count - 1; i >= 0 && shown < 4; i--)
            {
                var item = news[i];
                if (today - item.day > 6) continue;
                if (shown == 0) Section(list, "Haberler");
                shown++;
                var card = Card(list, 24, 6f);
                var head = UIKit.MakeRow(card, 14f);
                UIKit.MakeIcon(head, string.IsNullOrEmpty(item.icon) ? "info" : item.icon, 48f, item.bad ? Theme.NegativeText : Theme.PositiveText);
                var hc = UIKit.MakeColumn(head, 0f, 1f);
                UIKit.MakeBold(hc, item.title, 28, item.bad ? Theme.NegativeText : Theme.PositiveText);
                UIKit.MakeLabel(hc, Calendar.DateText(item.day) + "  ·  " + Calendar.Relative(item.day, today), 22, Theme.TextDim);
                var body = UIKit.MakeLabel(card, item.body, 24, Theme.TextSoft);
                body.horizontalOverflow = HorizontalWrapMode.Wrap;
            }

            // Hava tahmini
            Section(list, "Hava tahmini");
            var forecast = Card(list, 18, 0f);
            var fr = UIKit.MakeRow(forecast, 6f, true);
            for (int d = today; d < today + Calendar.ForecastDays; d++)
            {
                var w = g.WeatherOn(d);
                var cell = UIKit.MakePanel(fr, d == today ? Theme.WithAlpha(CalToday, 0.25f) : CalCell, 18f, "Day");
                UIKit.SetLayout(cell.gameObject, minHeight: 150f, preferredHeight: 150f, flexibleWidth: 1f);
                var v = UIKit.VStack(cell.gameObject, 2f, 0, TextAnchor.MiddleCenter);
                v.childControlHeight = false;
                v.childForceExpandWidth = false;
                v.padding = new RectOffset(0, 0, 10, 10);
                var dn = UIKit.MakeBold(cell.transform, d == today ? "Bugün" : Calendar.ShortWeekdays[DayEvents.WeekdayIndex(d)], 22,
                    Theme.TextSoft, TextAnchor.MiddleCenter);
                UIKit.FitTextHeight(dn, 22);
                UIKit.MakeIcon(cell.transform, Calendar.WeatherIcon(w), 62f, WeatherTint(w));
                var dt = UIKit.MakeBold(cell.transform, Calendar.DateOf(d).ToString(), 22, Theme.TextMuted, TextAnchor.MiddleCenter);
                UIKit.FitTextHeight(dt, 22);
            }

            // Ay sayfası
            int month = Calendar.MonthNumber(today) + _calendarOffset;
            int first = Calendar.FirstDayOfMonth(month);
            var nav = UIKit.MakeRow(list, 12f, true);
            var prev = UIKit.MakeButton(nav, "", ButtonStyle.Dark, () =>
            {
                _calendarOffset = Mathf.Max(0, _calendarOffset - 1);
                Ui.RefreshNow();
            }, "arrowleft", 76f, 28);
            UIKit.SetLayout(prev.gameObject, minWidth: 110f, preferredWidth: 110f, flexibleWidth: 0f);
            UIKit.SetInteractable(prev, _calendarOffset > 0);
            var mt = UIKit.MakeBold(nav, UIKit.UpperTr(Calendar.MonthName(first)) + "  ·  " + (month + 1) + ". AY", 34, Theme.Text,
                TextAnchor.MiddleCenter);
            UIKit.SetLayout(mt.gameObject, flexibleWidth: 1f, minHeight: 76f);
            var nextB = UIKit.MakeButton(nav, "", ButtonStyle.Dark, () =>
            {
                _calendarOffset = Mathf.Min(2, _calendarOffset + 1);
                Ui.RefreshNow();
            }, "arrowup", 76f, 28);
            nextB.transform.GetChild(0).GetChild(0).localRotation = Quaternion.Euler(0f, 0f, -90f);
            UIKit.SetLayout(nextB.gameObject, minWidth: 110f, preferredWidth: 110f, flexibleWidth: 0f);
            UIKit.SetInteractable(nextB, _calendarOffset < 2);

            var entries = g.CalendarEntries(first, first + Calendar.MonthLength - 1);
            var byDay = new Dictionary<int, CalendarEntry>();
            foreach (var e in entries)
                if (!byDay.ContainsKey(e.Day) || Priority(e.Kind) < Priority(byDay[e.Day].Kind)) byDay[e.Day] = e;

            var grid = Card(list, 14, 6f);
            var wh = UIKit.MakeRow(grid, 6f, true);
            foreach (var wd in Calendar.ShortWeekdays)
            {
                var t = UIKit.MakeBold(wh, wd, 22, Theme.TextMuted, TextAnchor.MiddleCenter);
                UIKit.SetLayout(t.gameObject, flexibleWidth: 1f, minHeight: 34f);
            }
            for (int week = 0; week < 4; week++)
            {
                var wr = UIKit.MakeRow(grid, 6f, true);
                for (int i = 0; i < 7; i++)
                {
                    int d = first + week * 7 + i;
                    CalendarEntry e;
                    byDay.TryGetValue(d, out e);
                    DayCell(wr, g, d, today, e);
                }
            }
            var legend = UIKit.MakeLabel(list, "Çadır: saat fuarı  ·  Kupa: tamirci yarışması  ·  Büyüteç: bit pazarı  ·  Anahtar: ustanın ziyareti  ·  " +
                                               "Hediye: özel gün  ·  Yıldız: sipariş son günü", 22, Theme.TextDim);
            legend.horizontalOverflow = HorizontalWrapMode.Wrap;

            // Yaklaşanlar
            var upcoming = g.CalendarEntries(today, today + 27);
            if (upcoming.Count > 0)
            {
                Section(list, "Yaklaşanlar");
                foreach (var e in upcoming)
                {
                    var card = Card(list, 22, 4f);
                    var r = UIKit.MakeRow(card, 16f);
                    UIKit.MakeIcon(r, e.Icon, 54f, EntryColor(e.Kind));
                    var c = UIKit.MakeColumn(r, 0f, 1f);
                    UIKit.MakeBold(c, e.Title, 28, Theme.Text);
                    UIKit.MakeLabel(c, Calendar.LongDate(e.Day) + "  ·  " + Calendar.Relative(e.Day, today), 22, Theme.TextMuted);
                    if (!string.IsNullOrEmpty(e.Detail))
                    {
                        var dl = UIKit.MakeLabel(card, e.Detail, 22, Theme.TextSoft);
                        dl.horizontalOverflow = HorizontalWrapMode.Wrap;
                    }
                }
            }
        }

        private static int Priority(CalendarKind kind)
        {
            switch (kind)
            {
                case CalendarKind.OrderDeadline: return 0;
                case CalendarKind.Special: return 1;
                case CalendarKind.Fair: return 2;
                case CalendarKind.Competition: return 3;
                case CalendarKind.MasterVisit: return 4;
                case CalendarKind.FleaMarket: return 5;
                case CalendarKind.Trend: return 6;
                default: return 7;
            }
        }

        private static Color EntryColor(CalendarKind kind)
        {
            switch (kind)
            {
                case CalendarKind.Special:
                case CalendarKind.GiftSeason: return Theme.Hex(0xE07AA0);
                case CalendarKind.Fair: return Theme.Hex(0xE0A43A);
                case CalendarKind.Competition: return Theme.Hex(0xF2C14E);
                case CalendarKind.FleaMarket: return Theme.Hex(0xC79A6B);
                case CalendarKind.MasterVisit: return Theme.Hex(0x8FB4FF);
                case CalendarKind.OrderDeadline: return Theme.NegativeText;
                default: return Theme.PositiveText;
            }
        }

        private static Color WeatherTint(Weather w)
        {
            switch (w)
            {
                case Weather.Gunesli: return Theme.Gold;
                case Weather.Yagmurlu: return Theme.Hex(0x8FB4FF);
                case Weather.Karli: return Theme.Hex(0xEAF4FF);
                default: return Theme.TextSoft;
            }
        }

        /// <summary>Ay sayfasında bir gün: tarih, olay simgesi ya da (tahmin günlerinde) hava.</summary>
        private static void DayCell(Transform row, ShopGame g, int day, int today, CalendarEntry e)
        {
            bool past = day < today;
            var cell = UIKit.MakePanel(row, day == today ? Theme.WithAlpha(CalToday, 0.3f) : past ? CalPast : CalCell, 14f, "Cell");
            UIKit.SetLayout(cell.gameObject, minHeight: 112f, preferredHeight: 112f, flexibleWidth: 1f, preferredWidth: 0f);
            if (day == today) UIKit.MakeOutline(cell.transform, CalToday, 14f);
            var num = UIKit.MakeBold(cell.transform, Calendar.DateOf(day).ToString(), 24, past ? Theme.TextDim : Theme.Text,
                TextAnchor.UpperLeft);
            UIKit.Stretch(num.rectTransform, 10f, 4f, 6f, 60f);
            string icon = null;
            Color color = Theme.TextSoft;
            if (e != null)
            {
                icon = e.Icon;
                color = EntryColor(e.Kind);
            }
            else if (day >= today && day < today + Calendar.ForecastDays)
            {
                var w = g.WeatherOn(day);
                icon = Calendar.WeatherIcon(w);
                color = WeatherTint(w);
            }
            if (icon != null)
            {
                var ic = UIKit.MakeIcon(cell.transform, icon, 50f, past ? Theme.WithAlpha(color, 0.4f) : color);
                UIKit.Place(ic.rectTransform, 50f, 50f, 12f, -16f);
            }
        }

        // ------------------------------------------------------------------
        //  Rozetler
        // ------------------------------------------------------------------

        private void BuildBadges(ScreenHost host, RectTransform area)
        {
            var list = host.MakeScrollIn(area, 26f, 40f, 18f, 26);
            AchievementCards.Build(list, Ui, Card);
        }

        // ------------------------------------------------------------------
        //  Zaman Bank
        // ------------------------------------------------------------------

        private void BuildBank(ScreenHost host, RectTransform area)
        {
            var g = Game;
            var s = g.State;
            var list = host.MakeScrollIn(area, 26f, 40f, 22f, 26);
            bool closed = g.Phase == DayPhase.Evening;

            var summary = Card(list, 30, 14f);
            UIKit.MakeBold(summary, "HESAP ÖZETİ", 24, Theme.TextMuted);
            var row = UIKit.MakeRow(summary, 12f, true);
            UIKit.MakeTile(row, "coin", null, Money.Format(s.money), "kasan", 110f, 32);
            UIKit.MakeTile(row, "bank", Theme.PositiveText, Money.Format(s.bankSavings), "vadeli hesap", 110f, 32);
            var debt = UIKit.MakeTile(row, "warning", s.bankDebt > 0 ? Theme.NegativeText : Theme.TextMuted,
                Money.Format(s.bankDebt), "kredi borcu", 110f, 32, s.bankDebt > 0 ? Theme.NegativeText : (Color?)null);
            UIKit.SetLayout(debt.gameObject, flexibleWidth: 1f);
            if (closed)
                UIKit.MakeWarning(summary, "Mesai bitti. Banka işlemleri yarın sabah.", Theme.TextSoft, "moon");

            BuildFx(list);

            // Kredi
            Section(list, "Kredi");
            var loan = Card(list, 30, 14f);
            UIKit.MakeInfoRow(loan, "Kredi limitin", Money.Format(g.LoanLimit), null, 30);
            UIKit.MakeInfoRow(loan, "Çekilebilir", Money.Format(g.LoanAvailable), g.LoanAvailable > 0 ? Theme.PositiveText : Theme.TextMuted, 30);
            if (s.bankDebt > 0)
            {
                string due = s.garnish ? "haciz: satışlardan kesiliyor"
                    : s.collectorDay > 0 ? "görevli geldi, son gün " + g.CollectorDeadline
                    : g.LoanDaysLeft <= 0 ? "bugün" : "gün " + g.LoanDueDay + " (" + g.LoanDaysLeft + " gün kaldı)";
                UIKit.MakeInfoRow(loan, "Son ödeme", due, g.LoanDaysLeft <= 3 || s.collectorDay > 0 ? Theme.NegativeText : (Color?)null, 30);
            }
            UIKit.MakeLabel(loan, "Aynı anda tek kredi çekilir ve " + Bank.LoanDays + " gün içinde tamamen kapatılmalı. Kapatmazsan " +
                                  "tahsilat görevlisi gelir, " + Bank.CollectorGraceDays + " gün süre verir; sonra borç kadar saatine " +
                                  "el konur, yetmezse her satışının yarısı kesilir. Kredi kapanınca " + Bank.LoanCooldownDays +
                                  " gün yeni kredi yok. Borca her gün %1 faiz işler. Limitin itibarın ve dükkânlarınla büyür.",
                24, Theme.TextMuted);
            string block = g.BorrowBlock;
            if (block != null && !closed) UIKit.MakeWarning(loan, block, Theme.Warning, "lock");
            long small = Money.RoundNice(Math.Max(500, g.LoanLimit / 10));
            var borrow = UIKit.MakeRow(loan, 14f, true);
            AmountButton(borrow, "Çek", small, ButtonStyle.Green, () => g.Borrow(Math.Min(small, g.LoanAvailable)),
                !closed && g.LoanAvailable > 0);
            AmountButton(borrow, "Limitin tamamı", g.LoanAvailable, ButtonStyle.Green, () => g.Borrow(g.LoanAvailable),
                !closed && g.LoanAvailable > 0);
            if (s.bankDebt > 0)
            {
                var repay = UIKit.MakeRow(loan, 14f, true);
                long part = Math.Min(small, s.bankDebt);
                AmountButton(repay, "Öde", part, ButtonStyle.Gold, () => g.Repay(part), !closed && s.money >= part);
                AmountButton(repay, "Borcu kapat", s.bankDebt, ButtonStyle.Gold, () => g.Repay(s.bankDebt),
                    !closed && s.money >= s.bankDebt);
            }

            // Vadeli hesap
            Section(list, "Vadeli hesap");
            var save = Card(list, 30, 14f);
            UIKit.MakeLabel(save, "Hesaptaki paraya her gün %0,2 faiz işler. Kasada duran para faiz getirmez.", 24, Theme.TextMuted);
            long quarter = Money.RoundNice(Math.Max(0, s.money) * 0.25);
            long half = Money.RoundNice(Math.Max(0, s.money) * 0.5);
            var dep = UIKit.MakeRow(save, 14f, true);
            AmountButton(dep, "Yatır", quarter, ButtonStyle.Blue, () => g.Deposit(quarter), !closed && quarter > 0 && quarter <= s.money);
            AmountButton(dep, "Yatır", half, ButtonStyle.Blue, () => g.Deposit(half), !closed && half > 0 && half <= s.money);
            if (s.bankSavings > 0)
            {
                var wd = UIKit.MakeRow(save, 14f, true);
                AmountButton(wd, "Hepsini çek", s.bankSavings, ButtonStyle.Dark, () => g.Withdraw(s.bankSavings), !closed);
            }

            // Saat sigortası: saatler tek tek sigortalanır
            Section(list, "Saat sigortası");
            var ins = Card(list, 30, 14f);
            var head = UIKit.MakeRow(ins, 14f);
            int insuredCount = g.InsuredCount;
            UIKit.MakeIcon(head, "shield", 56f, insuredCount > 0 ? Theme.PositiveText : Theme.TextMuted);
            var hc = UIKit.MakeColumn(head, 0f, 1f);
            UIKit.MakeBold(hc, insuredCount + " / " + s.inventory.Count + " SAAT SİGORTALI", 30,
                insuredCount > 0 ? Theme.PositiveText : Theme.Warning);
            UIKit.MakeLabel(hc, "Saati seç, piyasa değerinin %" + Mathf.RoundToInt((float)(SaatOyunu.Core.Security.InsuranceRate * 100)) +
                                "'u kadar primi bir kere öde. Çalınırsa (gece hırsızı ya da yankesici) değerinin %" +
                                Mathf.RoundToInt((float)(SaatOyunu.Core.Security.InsurancePayout * 100)) + "'ini öderiz.", 24,
                Theme.TextMuted).horizontalOverflow = HorizontalWrapMode.Wrap;
            if (insuredCount > 0) UIKit.MakeInfoRow(ins, "Sigortalı saatlerin değeri", Money.Format(g.InsuredValue), null, 28);
            UIKit.MakeInfoRow(ins, "Bu gece hırsız riski", "%" + (g.RobberyRisk * 100).ToString("0.0"),
                g.RobberyRisk > 0.02 ? Theme.NegativeText : (Color?)null, 28);
            if (g.SafeSlots > 0)
                UIKit.MakeInfoRow(ins, "Gece kasada korunan saat", g.SafeSlots + " adet (en değerliler)", Theme.PositiveText, 26);
            UIKit.MakeLabel(ins, "Saat satılınca sigortası da biter. Güvenlik ve kasa riski azaltır (mobilyacıda çelik kasa var).",
                22, Theme.TextDim).horizontalOverflow = HorizontalWrapMode.Wrap;
            if (s.inventory.Count == 0)
                UIKit.MakeWarning(ins, "Vitrinde sigortalanacak saat yok.", Theme.TextSoft, "info");

            var sorted = new List<WatchItem>(s.inventory);
            sorted.Sort((a, b) => b.MarketValue.CompareTo(a.MarketValue));
            foreach (var w in sorted)
            {
                var card = Card(list, 22, 10f);
                var wrow = UIKit.MakeRow(card, 18f);
                WatchFrame(wrow, w.Model, w.defects, 120f);
                var col = UIKit.MakeColumn(wrow, 2f);
                UIKit.MakeBold(col, BrandText(w.Model), 22, Theme.TierColor(w.Model.Tier));
                UIKit.MakeBold(col, w.Model.Name, 28, Theme.Text);
                UIKit.MakeLabel(col, "Piyasa değeri: " + Money.Format(w.MarketValue), 24, Theme.TextSoft);
                int id = w.id;
                if (w.insured)
                {
                    UIKit.MakeBold(col, "SİGORTALI · çalınırsa " +
                                        Money.Format(Money.RoundNice(w.MarketValue * SaatOyunu.Core.Security.InsurancePayout)) + " ödenir",
                        22, Theme.PositiveText);
                }
                else
                {
                    long premium = g.InsurancePremium(w);
                    var b = UIKit.MakeButton(card, "SİGORTALA · " + Money.Format(premium), ButtonStyle.Green,
                        Act(() => g.InsureWatch(id)), "shield", 84f, 28);
                    UIKit.SetInteractable(b, !closed && premium <= s.money);
                }
            }

            // Dünkü faizler
            var last = s.lastReport;
            if (last != null && last.day > 0 && (last.interestPaid > 0 || last.interestEarned > 0))
            {
                Section(list, "Dün gece");
                var night = Card(list, 30, 10f);
                if (last.interestEarned > 0)
                    UIKit.MakeInfoRow(night, "Hesabına işleyen faiz", "+" + Money.Format(last.interestEarned), Theme.PositiveText, 28);
                if (last.interestPaid > 0)
                    UIKit.MakeInfoRow(night, "Borcuna işleyen faiz", "+" + Money.Format(last.interestPaid), Theme.NegativeText, 28);
            }
        }

        private void AmountButton(Transform row, string label, long amount, ButtonStyle style, Func<ActionResult> action, bool enabled)
        {
            var b = UIKit.MakeButton(row, label, style, Act(action), null, 112f, 30, Money.Format(amount));
            UIKit.EqualWidth(b);
            UIKit.SetInteractable(b, enabled && amount > 0);
        }

        // ------------------------------------------------------------------
        //  Zaman Bank: döviz kuru
        // ------------------------------------------------------------------

        private static Color FxColor(double percent) =>
            percent >= 0.05 ? Theme.FxUp : percent <= -0.05 ? Theme.FxDown : Theme.TextMuted;

        /// <summary>Üç döviz: bugünkü kur, günlük değişim, son 30 günün grafiği; varsa yarının kulisi.</summary>
        private void BuildFx(RectTransform list)
        {
            var g = Game;
            Section(list, "Döviz kuru");

            var rumor = g.FxRumorToday;
            if (rumor != null)
            {
                var tip = UIKit.MakeCard(list, Theme.Hex(0x3A2E1C), 26, 10f, false);
                UIKit.MakeOutline(tip, Theme.WithAlpha(Theme.Gold, 0.55f), Theme.CardRadius);
                var head = UIKit.MakeRow(tip, 12f);
                UIKit.MakeIcon(head, "chat", 44f, Theme.Gold);
                UIKit.MakeBold(head, Fx.RumorTitle, 28, Theme.Gold);
                UIKit.MakeLabel(tip, Fx.RumorText(rumor), 26, Theme.TextSoft).horizontalOverflow = HorizontalWrapMode.Wrap;
            }

            var card = Card(list, 30, 14f);
            for (int i = 0; i < Fx.Count; i++)
            {
                var c = (Currency)i;
                if (i > 0) UIKit.MakeDivider(card);
                double change = g.FxChange(c);
                double level = g.FxLevel(c);

                var row = UIKit.MakeRow(card, 18f);
                var col = UIKit.MakeColumn(row, 4f, 1f);
                UIKit.MakeBold(col, UIKit.UpperTr(Fx.Names[i]), 22, Theme.TextMuted);
                UIKit.MakeBold(col, Fx.Units[i] + " = " + Fx.TlText(c, g.FxRate(c)), 32, Theme.Text);
                var today = UIKit.MakeRow(col, 6f);
                if (Math.Abs(change) >= 0.05) UIKit.MakeIcon(today, change > 0 ? "arrowup" : "arrowdown", 26f, FxColor(change));
                UIKit.MakeBold(today, "bugün " + Fx.PercentText(change), 24, FxColor(change));

                var chart = UIKit.MakeColumn(row, 4f, 0f, TextAnchor.UpperRight);
                Sparkline(chart, g.FxHistory(c), 250f, 104f, FxColor(level));
                UIKit.MakeLabel(chart, "son " + Fx.HistoryDays + " gün", 20, Theme.TextDim, TextAnchor.MiddleRight);

                // Saat fiyatlarına etkisi: kurun %80'i yansır.
                double effect = Fx.PassThrough * level;
                string what = Math.Abs(effect) < 0.5 ? "normal fiyatında"
                    : effect > 0 ? Fx.PercentText(effect, false) + " pahalı" : Fx.PercentText(effect, false) + " ucuz";
                UIKit.MakeLabel(card, Fx.Origins[i] + " saatleri " + what, 24,
                    Math.Abs(effect) < 0.5 ? Theme.TextMuted : FxColor(effect), TextAnchor.MiddleLeft, FontStyle.Bold);
            }

            UIKit.MakeDivider(card);
            double local = Fx.LocalShare * Math.Max(0.0, g.FxAverage - 1.0) * 100.0;
            if (g.ImportsExpensive)
                UIKit.MakeWarning(card, "İthal saatler pahalı: müşteriler yerli (markasız) saatlere yöneliyor, onların fiyatı da " +
                                        Fx.PercentText(local) + " arttı.", Theme.FxUp, "info");
            else if (g.ImportsCheap)
                UIKit.MakeWarning(card, "İthal saatler ucuz: toptancıdan ve bayiden stok yapmak için iyi zaman.", Theme.FxDown, "info");
            else
                UIKit.MakeLabel(card, "Yerli (markasız) saatler kurdan etkilenmez; ithal pahalanınca onlara ilgi artar.", 24,
                    Theme.TextMuted).horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.MakeLabel(card, "Toptancı, bayi, fuar ve satıcı fiyatları bugünkü kuru izler; kur fırlamadan önce stok yapan kazanır. " +
                                  "Vitrindeki etiketler kendiliğinden değişmez: kur oynayınca Vitrin'deki Etiketler düğmesiyle güncelle.",
                22, Theme.TextDim).horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        /// <summary>Kurun son günleri çubuk grafik olarak; ince çizgi başlangıç kuru, en sağdaki çubuk bugün.</summary>
        private static void Sparkline(Transform parent, List<double> values, float width, float height, Color color)
        {
            var box = UIKit.MakePanel(parent, Theme.Well, 14f, "Chart");
            UIKit.FixedSize(box.gameObject, width, height);
            if (values == null || values.Count == 0) return;

            double lo = 1.0, hi = 1.0;
            foreach (var v in values)
            {
                lo = Math.Min(lo, v);
                hi = Math.Max(hi, v);
            }
            double span = Math.Max(0.04, hi - lo);
            lo -= span * 0.2;
            hi += span * 0.12;
            span = hi - lo;

            const float pad = 10f;
            float innerW = width - pad * 2f, innerH = height - pad * 2f;
            int slots = Math.Max(Fx.HistoryDays, values.Count);
            float slot = innerW / slots;
            float barW = Mathf.Max(2f, slot * 0.68f);
            int first = slots - values.Count; // grafik sağa yaslı: oyunun ilk günlerinde sol taraf boş kalır

            float baseY = pad + (float)((hi - 1.0) / span) * innerH;
            var line = UIKit.MakePanel(box.transform, new Color(1f, 1f, 1f, 0.22f), 0f, "Base");
            UIKit.PlaceTL(line.rectTransform, pad, baseY - 1f, innerW, 2f);

            for (int i = 0; i < values.Count; i++)
            {
                float h = Mathf.Max(3f, (float)((values[i] - lo) / span) * innerH);
                bool last = i == values.Count - 1;
                var bar = UIKit.MakePanel(box.transform, last ? Theme.Gold : Theme.WithAlpha(color, 0.6f), 0f, "Bar");
                float x = pad + (first + i) * slot + (slot - barW) * 0.5f;
                UIKit.PlaceTL(bar.rectTransform, x, pad + innerH - h, barW, h);
            }
        }

        // ------------------------------------------------------------------
        //  Canlı Mezat
        // ------------------------------------------------------------------

        private void BuildAuction(ScreenHost host, RectTransform area)
        {
            var g = Game;
            if (g.Auction != null)
            {
                BuildLive(host, area, g.Auction);
                return;
            }
            if (_sale != null)
            {
                BuildSale(host, area, _sale);
                return;
            }

            // Al / Sat sekmeleri
            var tabs = UIKit.MakeRect("Tabs", area);
            UIKit.DockTop(tabs, 110f);
            var h = UIKit.HStack(tabs.gameObject, 16f, 0, TextAnchor.MiddleCenter, true);
            h.padding = new RectOffset(26, 26, 18, 6);
            h.childControlHeight = false;
            var buy = UIKit.MakeButton(tabs, "Saat al", _sellTab ? ButtonStyle.Dark : ButtonStyle.Red, () =>
            {
                _sellTab = false;
                Ui.RefreshNow();
            }, "gavel", 84f, 30);
            UIKit.EqualWidth(buy);
            var sell = UIKit.MakeButton(tabs, "Saatini sat", _sellTab ? ButtonStyle.Red : ButtonStyle.Dark, () =>
            {
                _sellTab = true;
                Ui.RefreshNow();
            }, "tag", 84f, 30);
            UIKit.EqualWidth(sell);

            var listArea = UIKit.MakeRect("ListArea", area);
            UIKit.Stretch(listArea, 0f, 0f, 110f, 0f);
            var list = host.MakeScrollIn(listArea, 18f, 40f, 22f, 26);
            if (_sellTab) BuildSellList(list);
            else BuildLotList(list);
        }

        private void BuildLotList(RectTransform list)
        {
            var g = Game;
            UIKit.MakeLabel(list, "Bugün açık artırmadaki saatler. Rakiplerden yüksek teklif ver, süre bitince saat senin! Çoğu bakım ister. " +
                                  "Bazen içi görünmeyen gizemli kutular da düşer: içinden saatler ve tamir malzemeleri çıkar. Her kutunun riski farklı; " +
                                  "kasalar ya boş ya efsane çıkar, çekmeceler daha garantidir!",
                26, Theme.TextMuted);
            if (g.Phase == DayPhase.Evening)
                UIKit.MakeWarning(list, "Bugünün mezatı kapandı. Yarın sabah yeni saatler gelecek.", Theme.TextSoft, "moon");
            if (g.HeirloomStage == HeirloomStep.Buyer) HeirloomBuyerCard(list);

            bool tagged = false;
            for (int i = 0; i < g.AuctionLots.Count; i++)
            {
                var lot = g.AuctionLots[i];
                var model = lot.Model;
                var card = Card(list, 24, 14f);
                var row = UIKit.MakeRow(card, 20f);
                row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperLeft;
                var col = (RectTransform)null;
                if (lot.IsBox)
                {
                    BoxFrame(row, lot.box, 190f);
                    col = UIKit.MakeColumn(row, 4f);
                    UIKit.MakeTag(col, "İÇİ GÖRÜNMEZ", Theme.Hex(0x6B3FA0), Theme.Text, 22, 40f, "lock");
                    UIKit.MakeBold(col, MysteryBoxes.Name(lot.box), 34, Theme.Text);
                    RiskRow(col, MysteryBoxes.Risk(lot.box));
                    var desc = UIKit.MakeLabel(col, MysteryBoxes.Description(lot.box), 22, Theme.TextMuted);
                    desc.horizontalOverflow = HorizontalWrapMode.Wrap;
                    var hint = UIKit.MakeLabel(col, "İçinde: " + MysteryBoxes.ContentsHint(lot.box), 22, Theme.TextSoft);
                    hint.horizontalOverflow = HorizontalWrapMode.Wrap;
                }
                else
                {
                    WatchFrame(row, model, lot.defects, 190f);
                    col = UIKit.MakeColumn(row, 4f);
                    var brand = UIKit.MakeRow(col, 10f);
                    UIKit.MakeBold(brand, BrandText(model), 24, Theme.TierColor(model.Tier));
                    TierTag(brand, model.Tier, 22, 40f);
                    UIKit.MakeBold(col, model.Name, 34, Theme.Text);
                    CategoryRow(col, model, 20, 36f);
                    var cond = UIKit.MakeRow(col, 10f);
                    UIKit.MakeStars(cond, Stars(lot.Condition), 5, 26f);
                    UIKit.MakeLabel(cond, Catalog.ConditionName(lot.Condition), 24, Theme.TextMuted);
                    if (lot.defects != 0) DefectLine(col, lot.defects);
                }
                UIKit.MakeLabel(col, "Satıcı: @" + Auctions.Nicknames[Mathf.Clamp(lot.seller, 0, Auctions.Nicknames.Length - 1)], 22,
                    Theme.TextDim);
                if (lot.heirloom)
                {
                    UIKit.MakeTag(col, "DEDENİN SAATİ!", Theme.Gold, Theme.OnGold, 22, 42f, "clock");
                    var note = UIKit.MakeLabel(col, "Seri no " + Heirloom.Serial + ". Kazanırsan vitrine değil atölyene gelir. " +
                                                    "Kaçırırsan alan kişi sana ancak pahalıya verir.", 22, Theme.GoldLight);
                    note.horizontalOverflow = HorizontalWrapMode.Wrap;
                }
                if (lot.stolenId > 0)
                {
                    UIKit.MakeTag(col, "SENDEN ÇALINAN SAAT!", Live, Theme.Text, 22, 42f, "mask");
                    var note = UIKit.MakeLabel(col, "Seri numarası aynı. Satıcı ucuza elden çıkarıyor: geri almak için teklif ver!", 22,
                        Theme.Warning);
                    note.horizontalOverflow = HorizontalWrapMode.Wrap;
                }

                var prices = UIKit.MakeRow(card, 12f, true);
                if (lot.IsBox)
                {
                    MysteryBoxes.TypicalRange(lot.box, lot.boxTier, out long low, out long high);
                    UIKit.MakeTile(prices, "box", Theme.TextSoft, Money.Format(low) + " – " + Money.Format(high),
                        "içerik genelde bu aralıkta", 96f, 30);
                }
                else
                    UIKit.MakeTile(prices, "search", Theme.TextSoft, Money.Format(lot.MarketValue), "tahmini değer", 96f, 30);
                UIKit.MakeTile(prices, "gavel", Live, Money.Format(lot.startPrice), "açılış fiyatı", 96f, 30);

                if (lot.Done)
                {
                    bool mine = lot.result == 1;
                    var b = UIKit.MakeButton(card, mine ? "SENİN OLDU  ·  " + Money.Format(lot.finalPrice)
                            : "@" + lot.winner + " aldı  ·  " + Money.Format(lot.finalPrice),
                        mine ? ButtonStyle.Green : ButtonStyle.Dark, null, mine ? "check" : "x", 96f, 30);
                    UIKit.SetInteractable(b, false);
                }
                else
                {
                    if (lot.IsBox && g.InventoryFull)
                        UIKit.MakeWarning(card, "Vitrin dolu: kutuya teklif vermek için önce bir saat sat (kutudan saat çıkacak).",
                            Theme.Warning, "info");
                    int index = i;
                    var b = UIKit.MakeButton(card, "MEZATA KATIL", ButtonStyle.Red, () => JoinAuction(index), "gavel", 104f, 34);
                    UIKit.SetInteractable(b, g.Phase != DayPhase.Evening);
                    if (g.Phase != DayPhase.Evening && !tagged)
                    {
                        tagged = true;
                        Tutorial.Tag(b, "auc.join");
                        Tutorial.Offer("auction_join", TutorialStep.Tap("auc.join",
                            "Buradan katıl"));
                    }
                }
            }
        }

        /// <summary>Dedenin saatini mezatta kaçırdın: alan kişi saati daha pahalıya geri vermeye razı.</summary>
        private void HeirloomBuyerCard(RectTransform list)
        {
            var g = Game;
            var card = Card(list, 24, 14f);
            UIKit.MakeOutline(card, Theme.WithAlpha(Theme.Gold, 0.6f), Theme.CardRadius);
            var row = UIKit.MakeRow(card, 20f);
            row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperLeft;
            WatchFrame(row, Heirloom.Model, Heirloom.Defects, 170f);
            var col = UIKit.MakeColumn(row, 4f);
            UIKit.MakeTag(col, "DEDENİN SAATİ", Theme.Gold, Theme.OnGold, 22, 42f, "clock");
            UIKit.MakeBold(col, Heirloom.Model.Name, 32, Theme.Text);
            UIKit.MakeLabel(col, "Mezatta @" + g.HeirloomBuyer + " aldı. Hikâyeyi duyunca yumuşadı: \"Dedenin hatırına sana veririm.\"",
                22, Theme.TextSoft).horizontalOverflow = HorizontalWrapMode.Wrap;
            long price = g.HeirloomOffer;
            var b = UIKit.MakeButton(card, "GERİ SATIN AL  ·  " + Money.Format(price), ButtonStyle.Gold, Act(g.BuyHeirloomFromBuyer), "coin",
                104f, 32);
            UIKit.SetInteractable(b, g.State.money >= price && g.Phase != DayPhase.Evening);
            if (g.State.money < price)
                UIKit.MakeLabel(card, "Kasada " + Money.Format(price) + " olunca alabilirsin; teklif bekliyor.", 22, Theme.TextMuted);
        }

        private void JoinAuction(int index)
        {
            var result = Game.StartAuction(index);
            if (!result.Ok)
            {
                Ui.Report(result);
                return;
            }
            _deadline = Time.unscaledTime + FirstCountdown;
            ResetRivalClock();
            Ui.RefreshNow();
        }

        private void BuildSellList(RectTransform list)
        {
            var g = Game;
            UIKit.MakeLabel(list, "Günde bir saatini mezata koyabilirsin. Teklifler toplanır, en yüksek teklife satılır. Mezat %" +
                                  Mathf.RoundToInt((float)(Auctions.CommissionRate * 100)) + " komisyon alır.", 26, Theme.TextMuted);
            if (g.SoldAtAuctionToday)
            {
                var note = Card(list);
                UIKit.MakeWarning(note, "Bugün zaten mezatta saat sattın. Yarın yine gel.", Theme.PositiveText, "check");
                return;
            }
            if (g.State.inventory.Count == 0)
            {
                var note = Card(list);
                UIKit.MakeWarning(note, "Vitrinde satacak saatin yok.", Theme.TextSoft, "info");
                return;
            }
            if (g.Phase == DayPhase.Evening)
                UIKit.MakeWarning(list, "Mezat kapandı. Yarın sabah saatini satabilirsin.", Theme.TextSoft, "moon");

            var current = g.Current;
            foreach (var w in g.State.inventory)
            {
                var model = w.Model;
                var card = Card(list, 22, 12f);
                var row = UIKit.MakeRow(card, 18f);
                WatchFrame(row, model, w.defects, 140f);
                var col = UIKit.MakeColumn(row, 2f);
                UIKit.MakeBold(col, BrandText(model), 22, Theme.TierColor(model.Tier));
                UIKit.MakeBold(col, model.Name, 30, Theme.Text);
                if (w.defects != 0) DefectLine(col, w.defects);
                long min, max;
                g.AuctionSaleRangeToday(w, out min, out max);
                UIKit.MakeLabel(col, "Tahmini: " + Money.Format(min) + " – " + Money.Format(max), 24, Theme.TextSoft);
                if (g.IsTrending(w)) UIKit.MakeBold(col, "TREND! Bugün fiyatı yüksek", 22, Theme.PositiveText);
                UIKit.MakeLabel(col, "Alış: " + Money.Format(w.purchasePrice), 22, Theme.TextDim);
                int id = w.id;
                bool busy = current != null && current.IsOpen && current.Customer.Watch != null && current.Customer.Watch.id == w.id;
                bool broken = w.IsBroken;
                if (broken) UIKit.MakeBold(col, "Bozuk saat mezata konamaz, önce tamir ettir.", 22, Theme.NegativeText);
                var b = UIKit.MakeButton(card, broken ? "BOZUK: MEZAT ALMAZ" : busy ? "MÜŞTERİ BAKIYOR" : "MEZATA KOY", ButtonStyle.Red,
                    () => SellAtAuction(id), "gavel", 92f, 30);
                UIKit.SetInteractable(b, !broken && !busy && g.Phase != DayPhase.Evening);
            }
        }

        private void SellAtAuction(int watchId)
        {
            AuctionSale sale;
            var result = Game.SellAtAuction(watchId, out sale);
            if (!result.Ok || sale == null)
            {
                Ui.Report(result);
                return;
            }
            _sale = sale;
            _saleStart = Time.unscaledTime;
            Ui.RefreshNow();
        }

        // ------------------------------------------------------------------
        //  Canlı açık artırma (saat alırken)
        // ------------------------------------------------------------------

        private void BuildLive(ScreenHost host, RectTransform area, AuctionSession a)
        {
            var g = Game;
            var lot = a.Lot;
            var model = lot.Model;
            var list = host.MakeScrollIn(area, 22f, 40f, 18f, 26);

            // Sahne: spot ışığında saat, CANLI rozeti
            var stage = UIKit.MakeImage(list, null, Theme.Hex(0x2A1420), "Stage");
            float stageHeight = a.Finished && a.Opened != null ? 300f : 420f; // kutu açılınca kartlara yer kalsın
            UIKit.SetLayout(stage.gameObject, minHeight: stageHeight, preferredHeight: stageHeight);
            var glow = UIKit.MakeArt(stage.transform, "UI/glow", "Glow");
            glow.color = Theme.WithAlpha(Theme.GoldLight, 0.45f);
            UIKit.Place(glow.rectTransform, 560f, 560f);
            if (lot.IsBox)
            {
                float boxSize = a.Finished && a.Opened != null ? 200f : 260f;
                var boxArt = BoxArt(stage.transform, lot.box, boxSize, a.Finished && a.PlayerWon);
                UIKit.Place(boxArt, boxSize, boxSize);
            }
            else
            {
                var watch = WatchIcon.Create(stage.transform, model, 250f, lot.defects);
                UIKit.Place(watch, 250f, 250f * WatchIcon.Aspect);
            }
            if (!a.Finished)
            {
                var live = UIKit.MakeTag(stage.transform, "CANLI", Live, Theme.Text, 26, 50f, "gavel");
                UIKit.IgnoreLayout(live.gameObject);
                UIKit.FitContent(live.gameObject, true, false);
                live.anchorMin = live.anchorMax = new Vector2(0f, 1f);
                live.pivot = new Vector2(0f, 1f);
                live.anchoredPosition = new Vector2(20f, -20f);
                Pulse.Attach(live, 0.06f, 1f);
                var viewers = UIKit.MakeTag(stage.transform, a.Viewers + " izliyor",
                    new Color(0f, 0f, 0f, 0.55f), Theme.Text, 24, 50f, "people");
                UIKit.IgnoreLayout(viewers.gameObject);
                UIKit.FitContent(viewers.gameObject, true, false);
                viewers.anchorMin = viewers.anchorMax = new Vector2(1f, 1f);
                viewers.pivot = new Vector2(1f, 1f);
                viewers.anchoredPosition = new Vector2(-20f, -20f);
                LiveChat(stage.rectTransform, a);
            }

            var info = UIKit.MakeRow(list, 12f);
            var col = UIKit.MakeColumn(info, 2f);
            UIKit.MakeBold(col, lot.Title, 34, Theme.Text);
            if (lot.heirloom) UIKit.MakeTag(col, "DEDENİN SAATİ  ·  " + Heirloom.Serial, Theme.Gold, Theme.OnGold, 22, 40f, "clock");
            if (lot.IsBox)
            {
                MysteryBoxes.TypicalRange(lot.box, lot.boxTier, out long low, out long high);
                var say = UIKit.MakeLabel(col, "\"" + MysteryBoxes.SellerLine(lot.box, new Rng((ulong)(uint)lot.boxSeed)) + "\"", 24,
                    Theme.TextMuted, TextAnchor.MiddleLeft, FontStyle.Italic);
                say.horizontalOverflow = HorizontalWrapMode.Wrap;
                var meta = UIKit.MakeRow(col, 14f);
                RiskRow(meta, MysteryBoxes.Risk(lot.box));
                UIKit.MakeLabel(meta, "içerik genelde " + Money.Format(low) + " – " + Money.Format(high), 22, Theme.TextSoft);
            }
            else
            {
                var cond = UIKit.MakeRow(col, 10f);
                UIKit.MakeStars(cond, Stars(lot.Condition), 5, 26f);
                UIKit.MakeLabel(cond, Catalog.ConditionName(lot.Condition) + "  ·  değeri ~" + Money.Format(lot.MarketValue), 24,
                    Theme.TextMuted);
                if (lot.defects != 0) DefectLine(col, lot.defects);
            }

            // Fiyat ve önde olan
            var price = UIKit.MakePanel(list, a.PlayerLeads ? Theme.WithAlpha(Theme.Positive, 0.25f) : CardDark, 30f, "Price");
            var pv = UIKit.VStack(price.gameObject, 2f, 0, TextAnchor.MiddleCenter);
            pv.padding = new RectOffset(20, 20, 18, 18);
            UIKit.MakeBold(price.transform, a.Finished ? "SON FİYAT" : "EN YÜKSEK TEKLİF", 24, Theme.TextMuted, TextAnchor.MiddleCenter);
            var big = UIKit.MakeBold(price.transform, Money.Format(a.Price), 76, Theme.Text, TextAnchor.MiddleCenter);
            UIKit.AddShadow(big);
            UIKit.FitTextHeight(big, 76);
            UIKit.MakeBold(price.transform, a.PlayerLeads ? "EN YÜKSEK TEKLİF SENDE!" : "@" + a.Leader, 30,
                a.PlayerLeads ? Theme.PositiveText : Theme.GoldLight, TextAnchor.MiddleCenter);

            if (a.Finished && a.Opened != null) BoxReveal(list, a);
            if (a.Finished && a.AllRevealed)
            {
                var result = Card(list, 26, 14f);
                UIKit.MakeWarning(result, a.ResultText, a.PlayerWon ? Theme.PositiveText : Theme.TextSoft, a.PlayerWon ? "check" : "info");
                UIKit.MakeButton(result, "Mezat listesine dön", ButtonStyle.Gold, () =>
                {
                    g.AuctionDismiss();
                    Ui.RefreshNow();
                }, "arrowleft", 100f, 32);
            }
            else
            {
                // Geri sayım
                var timer = UIKit.MakeRect("Timer", list);
                UIKit.SetLayout(timer.gameObject, minHeight: 74f, preferredHeight: 74f);
                var track = UIKit.MakePanel(timer, Theme.Well, 14f, "Track");
                UIKit.Stretch(track.rectTransform, 0f, 0f, 46f, 0f);
                var fill = UIKit.MakePanel(track.transform, Live, 14f, "Fill");
                _countdownFill = fill.rectTransform;
                _countdownFill.anchorMin = Vector2.zero;
                _countdownFill.anchorMax = new Vector2(1f, 1f);
                _countdownFill.offsetMin = _countdownFill.offsetMax = Vector2.zero;
                _countdownText = UIKit.MakeBold(timer, "", 28, Theme.Text, TextAnchor.UpperCenter);
                UIKit.Stretch(_countdownText.rectTransform, 0f, 0f, 0f, 30f);

                var buttons = UIKit.MakeRow(list, 14f, true);
                long next = a.NextBid;
                var canBid = g.CanBidOn(lot, next);
                bool can = !a.PlayerLeads && canBid.Ok;
                string why = a.PlayerLeads ? "rakipleri bekle" : canBid.Ok ? "+" + Money.Format(a.Step) : canBid.Message;
                var bid = UIKit.MakeButton(buttons, "TEKLİF VER  ·  " + Money.Format(next), ButtonStyle.Red, PlayerBid, "gavel", 124f,
                    34, why);
                UIKit.SetLayout(bid.gameObject, preferredWidth: 0f, flexibleWidth: 3f);
                UIKit.SetInteractable(bid, can);
                Tutorial.Tag(bid, "auc.bid");
                Tutorial.Offer("auction", new TutorialStep
                {
                    Target = "auc.bid", Optional = true,
                    Caption = "Teklif ver, sonunu bekle",
                });
                var quit = UIKit.MakeButton(buttons, "Çekil", ButtonStyle.Dark, () =>
                {
                    FinishAuctionNow();
                    Ui.RefreshNow();
                }, "x", 124f, 30);
                UIKit.SetLayout(quit.gameObject, preferredWidth: 0f, flexibleWidth: 1f);

                var ticker = area.gameObject.AddComponent<FrameTicker>();
                ticker.Tick = AuctionTick;
                AuctionTick();
            }

            // Teklif geçmişi (en yenisi üstte)
            Section(list, "Teklifler");
            RivalChips(list, a);
            var history = Card(list, 24, 8f);
            int shown = 0;
            for (int i = a.Bids.Count - 1; i >= 0 && shown < 8; i--, shown++)
            {
                var b = a.Bids[i];
                var row = UIKit.MakeRow(history, 12f);
                UIKit.MakeIcon(row, b.Player ? "star" : "people", 30f, b.Player ? (Color?)null : Theme.TextMuted);
                var who = UIKit.MakeLabel(row, b.Player ? "Sen" : "@" + b.Name, 28, b.Player ? Theme.PositiveText : Theme.TextSoft,
                    TextAnchor.MiddleLeft, b.Player ? FontStyle.Bold : FontStyle.Normal);
                if (b.Snipe) UIKit.MakeTag(row, "SON SANİYE!", Live, Theme.Text, 20, 36f, "clock");
                else if (b.Jump > 1) UIKit.MakeTag(row, b.Jump + " ADIM ATLADI", Theme.Hex(0x8A5CC0), Theme.Text, 20, 36f, "arrowup");
                var spacer = UIKit.MakeSpacer(row, -1f, 1f);
                UIKit.SetLayout(who.gameObject, flexibleWidth: 0f);
                UIKit.SetLayout(spacer.gameObject, flexibleWidth: 1f);
                UIKit.MakeBold(row, Money.Format(b.Amount), 28, i == a.Bids.Count - 1 ? Theme.GoldLight : Theme.TextMuted,
                    TextAnchor.MiddleRight);
            }
        }

        /// <summary>Canlı yayının köşesinde izleyici yorumları (son üç tanesi, en yenisi altta).</summary>
        private static void LiveChat(RectTransform stage, AuctionSession a)
        {
            if (a.Chat.Count == 0) return;
            var box = UIKit.MakeRect("Chat", stage);
            UIKit.IgnoreLayout(box.gameObject);
            box.anchorMin = new Vector2(0f, 0f);
            box.anchorMax = new Vector2(0f, 0f);
            box.pivot = new Vector2(0f, 0f);
            box.anchoredPosition = new Vector2(18f, 16f);
            box.sizeDelta = new Vector2(640f, 200f);
            var v = UIKit.VStack(box.gameObject, 6f, 0, TextAnchor.LowerLeft);
            v.childForceExpandWidth = false;
            v.childControlWidth = true;
            int from = Mathf.Max(0, a.Chat.Count - 3);
            for (int i = from; i < a.Chat.Count; i++)
            {
                var c = a.Chat[i];
                var bubble = UIKit.MakePanel(box, new Color(0f, 0f, 0f, i == a.Chat.Count - 1 ? 0.62f : 0.42f), 18f, "Msg");
                var h = UIKit.HStack(bubble.gameObject, 8f, 0, TextAnchor.MiddleLeft);
                h.padding = new RectOffset(16, 16, 6, 6);
                h.childForceExpandWidth = false;
                UIKit.FitContent(bubble.gameObject, true, false);
                UIKit.SetLayout(bubble.gameObject, minHeight: 44f, preferredHeight: 44f);
                UIKit.MakeBold(bubble.transform, "@" + c.Name, 21, Theme.GoldLight);
                UIKit.MakeLabel(bubble.transform, c.Text, 21, Theme.Text);
            }
        }

        /// <summary>Mezattaki rakipler: teklif verenler görünür, çekilenler soluk; son saniyeciler girene kadar gizli.</summary>
        private static void RivalChips(RectTransform list, AuctionSession a)
        {
            RectTransform row = null;
            int inRow = 3, hidden = 0;
            foreach (var r in a.Rivals)
            {
                bool seen = a.Bids.Exists(b => !b.Player && b.Name == r.Name);
                if (!seen)
                {
                    hidden++;
                    continue;
                }
                if (inRow >= 3)
                {
                    row = UIKit.MakeRow(list, 10f);
                    inRow = 0;
                }
                inRow++;
                bool lead = !a.PlayerLeads && a.Leader == r.Name;
                UIKit.MakeTag(row, "@" + r.Name + (r.Out ? " (çekildi)" : ""),
                    r.Out ? Theme.Hex(0x2B2631) : lead ? Theme.WithAlpha(Live, 0.85f) : Theme.Hex(0x3A3344),
                    r.Out ? Theme.TextDim : Theme.Text, 20, 38f);
            }
            if (hidden == 0) return;
            if (row == null || inRow >= 3) row = UIKit.MakeRow(list, 10f);
            UIKit.MakeTag(row, "+" + hidden + " sessiz izleyici", Theme.Hex(0x2B2631), Theme.TextMuted, 20, 38f, "lock");
        }

        private void PlayerBid()
        {
            var result = Game.AuctionBid();
            if (!result.Ok)
            {
                Ui.Report(result);
                return;
            }
            float now = Time.unscaledTime;
            _deadline = Mathf.Max(_deadline, now + BidCountdown);
            _rivalAt = now + UnityEngine.Random.Range(0.9f, 2.6f);
            _rivalsIdle = false;
            _snipeChecked = false;
            Ui.RefreshNow();
        }

        /// <summary>Her karede: geri sayımı göster, sırası gelen rakibe teklif verdir, süre bitince mezatı kapat.</summary>
        private void AuctionTick()
        {
            var g = Game;
            var a = g.Auction;
            if (a == null || a.Finished) return;
            float now = Time.unscaledTime;
            if (_deadline <= 0f) _deadline = now + FirstCountdown;

            // Rakipler sen teklif vermesen de kendi aralarında artırır; her teklif arası biraz düşünürler.
            if (_rivalAt < 0f && !_rivalsIdle)
                _rivalAt = now + (a.PlayerLeads ? UnityEngine.Random.Range(0.9f, 2.4f) : UnityEngine.Random.Range(0.7f, 2.0f));
            if (_rivalAt > 0f && now >= _rivalAt)
            {
                _rivalAt = -1f;
                if (g.AuctionRivalTurn())
                {
                    _deadline = Mathf.Max(_deadline, now + BidCountdown);
                    var last = a.Bids[a.Bids.Count - 1];
                    Sfx.Play(last.Jump > 1 ? Sfx.Kind.Whoosh : Sfx.Kind.Tick, 0.6f);
                }
                else _rivalsIdle = true;
            }

            // Son saniyeler: pusudaki rakip girebilir (süre uzar).
            float left = _deadline - now;
            if (left < 2.2f && !_snipeChecked)
            {
                _snipeChecked = true;
                if (g.AuctionSnipe())
                {
                    _deadline = now + BidCountdown;
                    _rivalsIdle = false;
                    _snipeChecked = false;
                    Sfx.Play(Sfx.Kind.Buzz, 0.7f);
                    left = _deadline - now;
                }
            }

            if (left <= 0f)
            {
                _deadline = 0f;
                Ui.Report(g.AuctionClose());
                return;
            }

            if (_countdownFill != null)
                _countdownFill.anchorMax = new Vector2(Mathf.Clamp01(left / BidCountdown), 1f);
            if (_countdownText != null)
            {
                int sec = Mathf.CeilToInt(left);
                _countdownText.text = sec <= 1 ? "Satıyorum... SATIYORUM..." : sec <= 3 ? "Satıyorum... " + sec : "Kalan süre: " + sec + " sn";
                _countdownText.color = sec <= 2 ? Theme.NegativeText : Theme.Text;
            }
        }

        // ------------------------------------------------------------------
        //  Mezatta satış canlandırması
        // ------------------------------------------------------------------

        private const float SaleBidInterval = 0.75f;

        private void BuildSale(ScreenHost host, RectTransform area, AuctionSale sale)
        {
            var list = host.MakeScrollIn(area, 22f, 40f, 18f, 26);
            var model = Catalog.Get(sale.ModelId);

            var stage = UIKit.MakeImage(list, null, Theme.Hex(0x2A1420), "Stage");
            UIKit.SetLayout(stage.gameObject, minHeight: 360f, preferredHeight: 360f);
            var glow = UIKit.MakeArt(stage.transform, "UI/glow", "Glow");
            glow.color = Theme.WithAlpha(Theme.GoldLight, 0.45f);
            UIKit.Place(glow.rectTransform, 500f, 500f);
            if (model != null)
            {
                var watch = WatchIcon.Create(stage.transform, model, 210f);
                UIKit.Place(watch, 210f, 210f * WatchIcon.Aspect);
            }
            var live = UIKit.MakeTag(stage.transform, "SENİN MEZATIN", Live, Theme.Text, 24, 48f, "gavel");
            UIKit.IgnoreLayout(live.gameObject);
            UIKit.FitContent(live.gameObject, true, false);
            live.anchorMin = live.anchorMax = new Vector2(0f, 1f);
            live.pivot = new Vector2(0f, 1f);
            live.anchoredPosition = new Vector2(20f, -20f);

            UIKit.MakeBold(list, sale.ModelName, 34, Theme.Text, TextAnchor.MiddleCenter);
            var price = UIKit.MakePanel(list, CardDark, 30f, "Price");
            var pv = UIKit.VStack(price.gameObject, 2f, 0, TextAnchor.MiddleCenter);
            pv.padding = new RectOffset(20, 20, 18, 18);
            UIKit.MakeBold(price.transform, "EN YÜKSEK TEKLİF", 24, Theme.TextMuted, TextAnchor.MiddleCenter);
            _salePrice = UIKit.MakeBold(price.transform, "—", 76, Theme.Text, TextAnchor.MiddleCenter);
            UIKit.FitTextHeight(_salePrice, 76);
            _saleLeader = UIKit.MakeBold(price.transform, "Teklifler bekleniyor...", 30, Theme.GoldLight, TextAnchor.MiddleCenter);

            // Sonuç (canlandırma bitince görünür)
            var result = Card(list, 26, 10f);
            _saleResult = result.gameObject;
            var sold = UIKit.MakeBold(result, "SATILDI!", 52, Theme.PositiveText, TextAnchor.MiddleCenter);
            UIKit.AddShadow(sold);
            if (sale.Fake)
                UIKit.MakeWarning(result, "Mezat ekspertizi: saat SAHTE çıktı! Ancak taklit fiyatına alıcı buldu.", Theme.NegativeText);
            UIKit.MakeInfoRow(result, "Satış fiyatı", Money.Format(sale.FinalPrice), null, 28);
            UIKit.MakeInfoRow(result, "Mezat komisyonu", "-" + Money.Format(sale.Commission), Theme.NegativeText, 28);
            UIKit.MakeInfoRow(result, "Kasana giren", Money.Format(sale.Net), Theme.PositiveText, 30);
            UIKit.MakeInfoRow(result, "Kâr", Money.FormatSigned(sale.Profit), Theme.SignColor(sale.Profit), 28);
            UIKit.MakeButton(result, "Tamam", ButtonStyle.Gold, () =>
            {
                _sale = null;
                Ui.RefreshNow();
            }, "check", 100f, 32);

            Section(list, "Teklifler");
            var history = Card(list, 24, 8f);
            for (int i = sale.Bids.Count - 1; i >= 0; i--)
            {
                var b = sale.Bids[i];
                var row = UIKit.MakeRow(history, 12f);
                UIKit.MakeIcon(row, "people", 30f, Theme.TextMuted);
                var who = UIKit.MakeLabel(row, "@" + b.Name, 28, Theme.TextSoft);
                UIKit.SetLayout(who.gameObject, flexibleWidth: 1f);
                UIKit.MakeBold(row, Money.Format(b.Amount), 28, i == sale.Bids.Count - 1 ? Theme.GoldLight : Theme.TextMuted,
                    TextAnchor.MiddleRight);
                _saleRows.Insert(0, row.gameObject); // _saleRows[i] = i. teklif
            }

            var ticker = area.gameObject.AddComponent<FrameTicker>();
            ticker.Tick = SaleTick;
            SaleTick();
        }

        private void SaleTick()
        {
            var sale = _sale;
            if (sale == null) return;
            float t = Time.unscaledTime - _saleStart;
            int shown = Mathf.Clamp(Mathf.FloorToInt(t / SaleBidInterval), 0, sale.Bids.Count);
            for (int i = 0; i < _saleRows.Count; i++)
                if (_saleRows[i] != null && _saleRows[i].activeSelf != i < shown) _saleRows[i].SetActive(i < shown);
            if (shown > 0)
            {
                var b = sale.Bids[shown - 1];
                if (_salePrice != null) _salePrice.text = Money.Format(b.Amount);
                if (_saleLeader != null) _saleLeader.text = "@" + b.Name;
            }
            bool done = shown >= sale.Bids.Count && t >= sale.Bids.Count * SaleBidInterval + 0.6f;
            if (_saleResult != null && _saleResult.activeSelf != done) _saleResult.SetActive(done);
        }

        // ------------------------------------------------------------------
        //  Ortak parçalar
        // ------------------------------------------------------------------

        private static RectTransform Card(RectTransform list, int padding = 28, float spacing = 12f)
        {
            var card = UIKit.MakeCard(list, CardDark, padding, spacing, false);
            return card;
        }

        private static void Section(RectTransform list, string text)
        {
            var t = UIKit.MakeBold(list, UIKit.UpperTr(text), 26, Theme.TextMuted);
            UIKit.SetLayout(t.gameObject, minHeight: 46f, preferredHeight: 46f);
        }

        private static void Progress(Transform parent, float value, Color color)
        {
            var track = UIKit.MakePanel(parent, Theme.Well, 9f, "Progress");
            UIKit.SetLayout(track.gameObject, minHeight: 18f, preferredHeight: 18f);
            var fill = UIKit.MakePanel(track.transform, color, 9f, "Fill");
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp(value, 0.04f, 1f), 1f);
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
        }

        private static void DefectLine(Transform parent, int defects)
        {
            var row = UIKit.MakeRow(parent, 8f);
            bool broken = Repairs.Has(defects, WatchDefect.Bozuk);
            UIKit.MakeIcon(row, "wrench", 28f, broken ? Theme.NegativeText : Theme.Warning);
            UIKit.MakeBold(row, Repairs.Names(defects), 24, broken ? Theme.NegativeText : Theme.Warning);
        }

        /// <summary>Mezat listesinde kutunun resmi.</summary>
        private static void BoxFrame(Transform row, int kind, float size)
        {
            var frame = UIKit.MakePanel(row, Theme.Hex(0x3A2230), 24f, "Picture");
            UIKit.FixedSize(frame.gameObject, size, size * 1.15f);
            var art = BoxArt(frame.transform, kind, size * 0.8f, false);
            UIKit.Place(art, size * 0.8f, size * 0.8f);
        }

        /// <summary>
        /// Kutu çizimi (türe göre): saatçi çekmecesi, miras kutusu, kargo paleti, koleksiyoner sandığı, çelik kasa.
        /// Açılmamışsa soru işareti, açıldıysa arkasında ışık.
        /// </summary>
        private static RectTransform BoxArt(Transform parent, int kind, float size, bool opened)
        {
            var root = UIKit.MakeRect("Box", parent);
            if (opened)
            {
                var glow = UIKit.MakeArt(root, "UI/glow", "Glow");
                glow.color = Theme.WithAlpha(Theme.GoldLight, 0.8f);
                UIKit.Place(glow.rectTransform, size * 1.5f, size * 1.5f, 0f, size * 0.25f);
                Pulse.Attach(glow.rectTransform, 0.1f, 1.2f);
            }
            switch (kind)
            {
                case MysteryBoxes.Pallet: PalletArt(root, size); break;
                case MysteryBoxes.Safe: SafeArt(root, size, opened); break;
                case MysteryBoxes.Chest: WoodBoxArt(root, size, opened, Theme.Hex(0x2F5A3E), Theme.Hex(0x1C3826), true, false); break;
                case MysteryBoxes.Heirloom: WoodBoxArt(root, size, opened, Theme.Hex(0x5A3220), Theme.Hex(0x3A1E12), false, false); break;
                default: WoodBoxArt(root, size, opened, Theme.Hex(0x7A5532), Theme.Hex(0x4E3420), false, true); break;
            }
            if (!opened)
            {
                var q = UIKit.MakeBold(root, "?", Mathf.RoundToInt(size * 0.32f), Theme.GoldLight, TextAnchor.MiddleCenter);
                UIKit.AddShadow(q);
                UIKit.Place(q.rectTransform, size * 0.5f, size * 0.45f, size * 0.36f, size * 0.36f);
            }
            return root;
        }

        /// <summary>Tahta kutu: gövde, kapak, pirinç kilit; çekmecede önde tutamak, sandıkta pirinç köşeler.</summary>
        private static void WoodBoxArt(RectTransform root, float size, bool opened, Color wood, Color dark, bool corners, bool handle)
        {
            var brass = Theme.Hex(0xD9A441);
            var body = UIKit.MakePanel(root, wood, size * 0.08f, "Body");
            UIKit.Place(body.rectTransform, size, size * 0.55f, 0f, -size * 0.18f);
            UIKit.MakeOutline(body.transform, dark, size * 0.08f);
            for (int i = 1; i <= 2; i++) // tahta damarları
            {
                var grain = UIKit.MakePanel(body.transform, Theme.WithAlpha(dark, 0.45f), 2f, "Grain");
                UIKit.Place(grain.rectTransform, size * 0.86f, 3f, 0f, size * (0.18f - 0.12f * i));
            }
            if (handle)
            {
                var h = UIKit.MakePanel(body.transform, brass, size * 0.03f, "Handle");
                UIKit.Place(h.rectTransform, size * 0.3f, size * 0.07f, 0f, -size * 0.02f);
            }
            if (corners)
            {
                for (int i = 0; i < 4; i++)
                {
                    var c = UIKit.MakePanel(body.transform, brass, size * 0.02f, "Corner");
                    float x = (i % 2 == 0 ? -1f : 1f) * size * 0.44f;
                    float y = (i < 2 ? 1f : -1f) * size * 0.2f;
                    UIKit.Place(c.rectTransform, size * 0.1f, size * 0.1f, x, y);
                }
            }
            var lid = UIKit.MakePanel(root, dark, size * 0.06f, "Lid");
            UIKit.Place(lid.rectTransform, size * 1.06f, size * 0.2f, 0f, opened ? size * 0.32f : size * 0.15f);
            if (opened) lid.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 12f);
            var lockPlate = UIKit.MakePanel(root, brass, size * 0.03f, "Lock");
            UIKit.Place(lockPlate.rectTransform, size * 0.14f, size * 0.17f, 0f, size * 0.07f);
            var key = UIKit.MakePanel(lockPlate.transform, dark, size * 0.02f, "Keyhole");
            UIKit.Place(key.rectTransform, size * 0.035f, size * 0.07f);
        }

        /// <summary>Kargo paleti: tahta palet üstünde bantlı karton koliler.</summary>
        private static void PalletArt(RectTransform root, float size)
        {
            var plank = Theme.Hex(0x9C7A4C);
            var plankDark = Theme.Hex(0x6B5232);
            var card = Theme.Hex(0xC9965A);
            var cardDark = Theme.Hex(0x9A6E3C);
            var tape = Theme.Hex(0xE8D9A8);
            var pallet = UIKit.MakePanel(root, plank, 4f, "Pallet");
            UIKit.Place(pallet.rectTransform, size * 1.05f, size * 0.1f, 0f, -size * 0.42f);
            UIKit.MakeOutline(pallet.transform, plankDark, 4f);
            for (int i = 0; i < 3; i++)
            {
                var foot = UIKit.MakePanel(root, plankDark, 3f, "Foot");
                UIKit.Place(foot.rectTransform, size * 0.14f, size * 0.08f, (i - 1) * size * 0.42f, -size * 0.5f);
            }
            // Alt sırada iki koli, üstte bir koli
            float[] xs = { -size * 0.25f, size * 0.25f, 0f };
            float[] ys = { -size * 0.2f, -size * 0.2f, size * 0.17f };
            for (int i = 0; i < 3; i++)
            {
                var box = UIKit.MakePanel(root, card, 6f, "Carton");
                UIKit.Place(box.rectTransform, size * 0.48f, size * 0.36f, xs[i], ys[i]);
                UIKit.MakeOutline(box.transform, cardDark, 6f);
                var band = UIKit.MakePanel(box.transform, tape, 2f, "Tape");
                UIKit.Place(band.rectTransform, size * 0.1f, size * 0.36f);
                var label = UIKit.MakePanel(box.transform, Theme.Hex(0xF4EEDC), 2f, "Label");
                UIKit.Place(label.rectTransform, size * 0.12f, size * 0.08f, size * 0.14f, -size * 0.08f);
            }
        }

        /// <summary>Çelik kasa: gri gövde, perçinler, şifre çarkı ve kol; açıldıysa kapak yana döner.</summary>
        private static void SafeArt(RectTransform root, float size, bool opened)
        {
            var steel = Theme.Hex(0x5E6670);
            var steelDark = Theme.Hex(0x3A4048);
            var steelLight = Theme.Hex(0x8A939E);
            var body = UIKit.MakePanel(root, steel, size * 0.06f, "Body");
            UIKit.Place(body.rectTransform, size * 0.9f, size * 0.85f, 0f, -size * 0.04f);
            UIKit.MakeOutline(body.transform, steelDark, size * 0.06f);
            if (opened)
            {
                var inside = UIKit.MakePanel(body.transform, Theme.Hex(0x1E2126), size * 0.04f, "Inside");
                UIKit.Place(inside.rectTransform, size * 0.72f, size * 0.68f);
                var door = UIKit.MakePanel(root, steelLight, size * 0.04f, "Door");
                UIKit.Place(door.rectTransform, size * 0.22f, size * 0.8f, -size * 0.55f, -size * 0.04f);
                UIKit.MakeOutline(door.transform, steelDark, size * 0.04f);
                return;
            }
            var door2 = UIKit.MakePanel(body.transform, steelLight, size * 0.04f, "Door");
            UIKit.Place(door2.rectTransform, size * 0.74f, size * 0.7f);
            UIKit.MakeOutline(door2.transform, steelDark, size * 0.04f);
            for (int i = 0; i < 4; i++) // perçinler
            {
                var rivet = UIKit.MakeCircle(door2.transform, steelDark, "Rivet");
                UIKit.Place(rivet.rectTransform, size * 0.05f, size * 0.05f, (i % 2 == 0 ? -1f : 1f) * size * 0.3f, (i < 2 ? 1f : -1f) * size * 0.28f);
            }
            var dial = UIKit.MakeCircle(door2.transform, steelDark, "Dial");
            UIKit.Place(dial.rectTransform, size * 0.26f, size * 0.26f, -size * 0.08f, 0f);
            var dialFace = UIKit.MakeCircle(dial.transform, Theme.Hex(0xC9CED4), "Face");
            UIKit.Place(dialFace.rectTransform, size * 0.19f, size * 0.19f);
            var tick = UIKit.MakePanel(dialFace.transform, steelDark, 1f, "Tick");
            UIKit.Place(tick.rectTransform, size * 0.02f, size * 0.07f, 0f, size * 0.05f);
            var lever = UIKit.MakePanel(door2.transform, Theme.Hex(0xD9A441), size * 0.02f, "Lever");
            UIKit.Place(lever.rectTransform, size * 0.06f, size * 0.22f, size * 0.22f, 0f);
        }

        /// <summary>Nadirlik rengi: gri, yeşil, mavi, altın.</summary>
        private static Color RarityColor(BoxRarity r)
        {
            switch (r)
            {
                case BoxRarity.Efsane: return Theme.GoldLight;
                case BoxRarity.Nadir: return Theme.Hex(0x4C9BF0);
                case BoxRarity.Iyi: return Theme.Hex(0x5CC97A);
                default: return Theme.Hex(0x9AA0A8);
            }
        }

        /// <summary>Risk göstergesi: 5 nokta (yeşilden kırmızıya), yanında "Risk: az / orta / yüksek".</summary>
        private static void RiskRow(Transform parent, int risk)
        {
            var row = UIKit.MakeRow(parent, 6f);
            UIKit.MakeBold(row, "RİSK", 22, Theme.TextMuted);
            Color[] colors = { Theme.Hex(0x5CC97A), Theme.Hex(0xA8C94C), Theme.Hex(0xE0B23C), Theme.Hex(0xE07A3C), Theme.Hex(0xE0483D) };
            for (int i = 0; i < MysteryBoxes.MaxRisk; i++)
            {
                var pip = UIKit.MakeCircle(row, i < risk ? colors[Mathf.Clamp(risk - 1, 0, colors.Length - 1)] : Theme.WithAlpha(Color.white, 0.15f), "Risk");
                UIKit.FixedSize(pip.gameObject, 22f, 22f);
            }
            string word = risk <= 1 ? "az" : risk <= 2 ? "orta" : risk <= 3 ? "yüksekçe" : "çok yüksek";
            UIKit.MakeLabel(row, word, 22, Theme.TextSoft);
        }

        private int _revealFrom = -1, _revealTo = -1;

        /// <summary>Kutudan sıradaki kartı aç (en değerlisi en sonda): kart çevrilir, nadirliğine göre ses çıkar.</summary>
        private void RevealNext(bool all)
        {
            var g = Game;
            var a = g.Auction;
            if (a == null || a.Opened == null || a.AllRevealed) return;
            int from = a.Revealed;
            var result = all ? g.RevealAllBoxItems() : g.RevealBoxItem();
            if (!result.Ok)
            {
                Ui.Report(result);
                return;
            }
            _revealFrom = from;
            _revealTo = a.Revealed;
            var best = BoxRarity.Siradan;
            for (int i = from; i < a.Revealed; i++)
                if (a.Opened.Items[i].Rarity > best) best = a.Opened.Items[i].Rarity;
            switch (best)
            {
                case BoxRarity.Efsane: Sfx.Play(Sfx.Kind.Fanfare); break;
                case BoxRarity.Nadir: Sfx.Play(Sfx.Kind.Star); break;
                case BoxRarity.Iyi: Sfx.Play(Sfx.Kind.Ding); break;
                default: Sfx.Play(Sfx.Kind.Pop); break;
            }
        }

        /// <summary>Kazanılan kutunun kartları: kapalılar dokununca sırayla açılır; hepsi açılınca toplam ve kâr/zarar.</summary>
        private void BoxReveal(RectTransform list, AuctionSession a)
        {
            var box = a.Opened;
            int count = box.Items.Count;
            Section(list, "Kutudan çıkanlar  ·  " + Mathf.Min(a.Revealed, count) + "/" + count);
            if (!a.AllRevealed)
                UIKit.MakeLabel(list, "Kartlara dokun: en değerlisi en sonda çıkar!", 24, Theme.TextMuted);

            const int columns = 3;
            RectTransform row = null;
            for (int i = 0; i < count; i++)
            {
                if (i % columns == 0)
                {
                    row = UIKit.MakeRow(list, 14f, true);
                    UIKit.SetLayout(row.gameObject, minHeight: BoxCardHeight, preferredHeight: BoxCardHeight);
                    row.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = true;
                }
                bool shown = i < a.Revealed;
                var card = shown ? FaceUpCard(row, box.Items[i]) : FaceDownCard(row, box.Kind, i == a.Revealed);
                if (shown && i >= _revealFrom && i < _revealTo) FlipIn.Play(card, (i - _revealFrom) * 0.12f);
            }
            // Son satırı boş kutucuklarla tamamla (kartlar aynı genişlikte kalsın)
            for (int i = count; i % columns != 0; i++)
            {
                var pad = UIKit.MakeRect("Pad", row);
                UIKit.SetLayout(pad.gameObject, preferredWidth: 0f, flexibleWidth: 1f);
            }
            _revealFrom = _revealTo = -1;

            if (!a.AllRevealed)
            {
                UIKit.MakeButton(list, "HEPSİNİ AÇ", ButtonStyle.Gold, () => RevealNext(true), "box", 100f, 34);
                Tutorial.Offer("box_open", TutorialStep.Tap("box.card",
                    "Karta dokun, aç"));
                return;
            }

            var sum = Card(list, 24, 10f);
            var best = box.BestRarity;
            if (best == BoxRarity.Efsane)
            {
                var banner = UIKit.MakeTag(sum, "EFSANE PARÇA!", Theme.GoldLight, Theme.OnGold, 36, 76f, "star");
                Pulse.Attach(banner, 0.05f, 0.9f);
            }
            int watches = box.Watches.Count, supplies = box.SupplySlots.Count;
            UIKit.MakeLabel(sum, (watches > 0 ? watches + " saat vitrine" : "") + (watches > 0 && supplies > 0 ? "  ·  " : "") +
                                 (supplies > 0 ? supplies + " malzeme atölyeye" : ""), 26, Theme.TextSoft);
            long diff = box.Value - a.Price;
            var total = UIKit.MakeRow(sum, 16f);
            var tl = UIKit.MakeBold(total, "İçeriğin değeri " + Money.Format(box.Value) + "  ·  ödenen " + Money.Format(a.Price), 26, Theme.Text);
            UIKit.SetLayout(tl.gameObject, flexibleWidth: 1f);
            UIKit.MakeBold(total, (diff >= 0 ? "+" : "") + Money.Format(diff), 32, Theme.SignColor(diff), TextAnchor.MiddleRight);
        }

        private const float BoxCardHeight = 330f;

        /// <summary>Kartın altında, kart genişliğinde (iki yandan 12 boşluk) bir şerit.</summary>
        private static void BottomStrip(RectTransform rt, float y, float height)
        {
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, y);
            rt.sizeDelta = new Vector2(-24f, height);
        }

        /// <summary>Kapalı kart: kutunun renginde arka yüz ve soru işareti; dokununca sıradaki kart açılır.</summary>
        private RectTransform FaceDownCard(RectTransform row, int kind, bool next)
        {
            var back = kind == MysteryBoxes.Safe ? Theme.Hex(0x3A4048) : kind == MysteryBoxes.Chest ? Theme.Hex(0x1C3826)
                : kind == MysteryBoxes.Pallet ? Theme.Hex(0x6B5232) : Theme.Hex(0x4E2A3A);
            var card = UIKit.MakePanel(row, back, 24f, "CardBack");
            UIKit.SetLayout(card.gameObject, preferredWidth: 0f, flexibleWidth: 1f, minHeight: BoxCardHeight);
            UIKit.MakeOutline(card.transform, Theme.WithAlpha(Theme.GoldLight, next ? 0.9f : 0.35f), 24f, "Border", next);
            var inner = UIKit.MakeOutline(card.transform, Theme.WithAlpha(Theme.GoldLight, 0.18f), 18f, "Inner");
            UIKit.Stretch(inner.rectTransform, 14f, 14f, 14f, 14f);
            var icon = UIKit.MakeIcon(card.transform, MysteryBoxes.Icon(kind), 64f, Theme.WithAlpha(Theme.GoldLight, 0.5f));
            UIKit.Set(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(64f, 64f));
            var q = UIKit.MakeBold(card.transform, "?", 110, Theme.GoldLight, TextAnchor.MiddleCenter);
            UIKit.AddShadow(q);
            UIKit.Set(q.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(160f, 140f));
            var open = UIKit.AddButton(card, () => RevealNext(false));
            if (next)
            {
                Pulse.Attach(card, 0.03f, 1.1f);
                Tutorial.Tag(open, "box.card");
            }
            return card.rectTransform;
        }

        /// <summary>Açık kart: nadirlik renginde çerçeve ve şerit, saatin resmi (ya da malzeme), adı ve değeri.</summary>
        private static RectTransform FaceUpCard(RectTransform row, BoxItem item)
        {
            var color = RarityColor(item.Rarity);
            var card = UIKit.MakePanel(row, Theme.Hex(0x221A26), 24f, "Card");
            UIKit.SetLayout(card.gameObject, preferredWidth: 0f, flexibleWidth: 1f, minHeight: BoxCardHeight);
            if (item.Rarity == BoxRarity.Efsane)
            {
                var glow = UIKit.MakeArt(card.transform, "UI/glow", "Glow");
                glow.color = Theme.WithAlpha(Theme.GoldLight, 0.55f);
                UIKit.IgnoreLayout(glow.gameObject);
                UIKit.Set(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), new Vector2(300f, 300f));
                Pulse.Attach(glow.rectTransform, 0.08f, 1.1f);
            }
            UIKit.MakeOutline(card.transform, color, 24f, "Border", item.Rarity >= BoxRarity.Nadir);

            var band = UIKit.MakePanel(card.transform, Theme.WithAlpha(color, 0.9f), 10f, "Band");
            UIKit.Set(band.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(170f, 38f));
            var bandText = UIKit.MakeBold(band.transform, MysteryBoxes.RarityName(item.Rarity), 22,
                item.Rarity == BoxRarity.Efsane ? Theme.OnGold : Theme.Hex(0x14110F), TextAnchor.MiddleCenter);
            UIKit.Stretch(bandText.rectTransform);

            string name, sub;
            if (item.IsWatch)
            {
                var w = item.Watch;
                var icon = WatchIcon.Create(card.transform, w.Model, 90f, w.Defects);
                UIKit.Set(icon, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -52f), new Vector2(90f, 90f * WatchIcon.Aspect));
                name = w.Model.FullName;
                sub = Catalog.ConditionName(w.Condition) + (w.Defects != 0 ? "  ·  " + Repairs.Names(w.Defects) : "");
            }
            else
            {
                var defect = item.SupplyDefect;
                var circle = UIKit.MakeCircle(card.transform, Theme.WithAlpha(color, 0.25f), "SupplyBg");
                UIKit.Set(circle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -58f), new Vector2(116f, 116f));
                var icon = UIKit.MakeIcon(circle.transform, Repairs.SupplyIcon(defect), 72f, Theme.GoldLight);
                UIKit.Place(icon.rectTransform, 72f, 72f);
                var countBg = UIKit.MakePanel(card.transform, Theme.Hex(0x14110F), 19f, "Count");
                UIKit.Set(countBg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(54f, -150f), new Vector2(64f, 38f));
                var countText = UIKit.MakeBold(countBg.transform, "×" + item.Count, 24, Theme.Text, TextAnchor.MiddleCenter);
                UIKit.Stretch(countText.rectTransform);
                name = Repairs.SupplyGradeName(item.SupplyGrade) + " " + Repairs.SupplyName(defect).ToLowerInvariant();
                sub = "atölyeye";
            }
            var title = UIKit.MakeBold(card.transform, name, 24, Theme.Text, TextAnchor.UpperCenter);
            title.horizontalOverflow = HorizontalWrapMode.Wrap;
            title.resizeTextForBestFit = true;
            title.resizeTextMinSize = 18;
            title.resizeTextMaxSize = 24;
            BottomStrip(title.rectTransform, 82f, 62f);
            var small = UIKit.MakeLabel(card.transform, sub, 19, Theme.TextMuted, TextAnchor.MiddleCenter);
            small.horizontalOverflow = HorizontalWrapMode.Wrap;
            small.resizeTextForBestFit = true;
            small.resizeTextMinSize = 15;
            small.resizeTextMaxSize = 19;
            BottomStrip(small.rectTransform, 50f, 32f);
            var value = UIKit.MakeBold(card.transform, Money.Format(item.Value), 28, color, TextAnchor.MiddleCenter);
            UIKit.AddShadow(value);
            BottomStrip(value.rectTransform, 12f, 38f);
            return card.rectTransform;
        }

        private static void WatchFrame(Transform row, WatchModel model, int defects, float size)
        {
            var frame = UIKit.MakePanel(row, Theme.Hex(0x3A2230), 24f, "Picture");
            UIKit.FixedSize(frame.gameObject, size, size * 1.15f);
            float w = size * 0.78f;
            var watch = WatchIcon.Create(frame.transform, model, w, defects);
            UIKit.Place(watch, w, w * WatchIcon.Aspect * 0.82f);
        }

        /// <summary>Vitrindeki saatlerin küçük resimleri (4 sütun); dokununca action çalışır.</summary>
        private static void WatchGrid(RectTransform list, List<WatchItem> watches, Action<WatchItem> action, string icon, string tag = null)
        {
            const int columns = 4;
            RectTransform row = null;
            for (int i = 0; i < watches.Count; i++)
            {
                if (i % columns == 0)
                {
                    row = UIKit.MakeRow(list, 14f, true);
                    UIKit.SetLayout(row.gameObject, minHeight: 250f, preferredHeight: 250f);
                    row.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = true;
                }
                var w = watches[i];
                var tile = UIKit.MakePanel(row, CardDark, 24f, "Tile");
                tile.raycastTarget = true;
                UIKit.SetLayout(tile.gameObject, preferredWidth: 0f, flexibleWidth: 1f, minHeight: 250f);
                var pic = WatchIcon.Create(tile.transform, w.Model, 120f, w.defects);
                UIKit.Set(pic, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(120f, 168f));
                var badge = UIKit.MakeCircle(tile.transform, AppColors[(int)App.Social], "Badge");
                UIKit.Set(badge.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(60f, 60f));
                var ic = UIKit.MakeIcon(badge.transform, icon, 34f, Theme.Text);
                UIKit.Place(ic.rectTransform, 34f, 34f);
                var item = w;
                var pick = UIKit.AddButton(tile, () => action(item));
                if (tag != null && i == 0) Tutorial.Tag(pick, tag); // öğreticinin eli ilk saati gösterir
            }
            // Son satırı boş hücrelerle doldur (resimler aynı boyda kalsın)
            if (row != null)
                for (int i = watches.Count % columns; i != 0 && i < columns; i++)
                {
                    var spacer = UIKit.MakeRect("Empty", row);
                    UIKit.SetLayout(spacer.gameObject, preferredWidth: 0f, flexibleWidth: 1f);
                }
        }

        private static string Digits(long value) => Money.Digits(value);
    }
}
