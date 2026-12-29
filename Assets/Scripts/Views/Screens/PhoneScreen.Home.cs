using System;
using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    // Telefonun ana ekranı: canlı duvar kâğıdı (vakte ve havaya göre), saat, iki küçük pencere (sıradaki etkinlik, servet),
    // kaydırılan bildirimler ve uygulama simgeleri. Resimler: Art/Phone (Tools/CarStudio/duvar.py).
    public sealed partial class PhoneScreen
    {
        private const float WallAspect = 1000f / 1900f;
        private const float HeaderHeight = 214f;
        private const float WidgetHeight = 236f;
        private const float DockHeight = 456f;
        private const float IconSize = 142f;
        private const int AppColumns = 3;
        private static readonly Color Glass = new Color(0.07f, 0.06f, 0.14f, 0.58f);

        private void BuildHome(ScreenHost host, RectTransform screen)
        {
            var wall = UIKit.MakeArt(screen, "Phone/" + WallpaperId(), "Wallpaper");
            UIKit.Stretch(wall.rectTransform);
            CoverPhoto(wall, 0.5f, WallAspect);
            // Tepedeki saat ve durum çubuğu her gökyüzünde okunsun
            UIKit.MakeShadeOverlay(screen, new Color(0.04f, 0.04f, 0.12f, 0.42f), false).raycastTarget = false;

            HomeClock(screen);
            HomeWidgets(screen);
            AppDock(screen);

            var area = UIKit.MakeRect("Notifications", screen);
            UIKit.Stretch(area, 0f, 0f, StatusHeight + HeaderHeight + WidgetHeight + 14f, HomeBarHeight + DockHeight + 18f);
            HomeNotifications(host.MakeScrollIn(area, 12f, 24f, 14f, 30));
        }

        /// <summary>Vakit (sabah, gündüz, akşam) ve havaya göre duvar kâğıdı.</summary>
        private string WallpaperId()
        {
            var g = Game;
            string time = g.Phase == DayPhase.Morning ? "sabah"
                : g.Phase == DayPhase.Evening || string.CompareOrdinal(Clock(), "17:00") >= 0 ? "aksam" : "gunduz";
            string sky = g.TodayWeather == Weather.Karli ? "kar" : g.TodayWeather == Weather.Yagmurlu ? "yagmur" : "acik";
            return "duvar_" + time + "_" + sky;
        }

        /// <summary>Kocaman saat, tarih ve sağda hava.</summary>
        private void HomeClock(RectTransform screen)
        {
            var g = Game;
            var shadow = new Color(0f, 0f, 0f, 0.4f);
            var clock = UIKit.MakeBold(screen, Clock(), 138, Color.white);
            UIKit.AddShadow(clock, shadow, 4f);
            UIKit.PlaceTL(clock.rectTransform, 40f, StatusHeight + 14f, 560f, 146f);
            var date = UIKit.MakeBold(screen, Calendar.DateText(g.State.day) + ", " + g.WeekdayName, 36, Color.white);
            UIKit.AddShadow(date, shadow, 3f);
            UIKit.PlaceTL(date.rectTransform, 46f, StatusHeight + 152f, 600f, 48f);

            var w = g.TodayWeather;
            bool starry = g.Phase == DayPhase.Evening && w == Weather.Gunesli; // akşam güneş yok
            var corner = new Vector2(1f, 1f);
            var icon = UIKit.MakeIcon(screen, starry ? "moon" : Calendar.WeatherIcon(w), 104f, starry ? Theme.Hex(0xFFEFC2) : WeatherTint(w));
            UIKit.AddShadow(icon, shadow, 4f);
            UIKit.Set(icon.rectTransform, corner, new Vector2(0.5f, 1f), new Vector2(-126f, -StatusHeight - 36f), new Vector2(104f, 104f));
            var name = UIKit.MakeBold(screen, starry ? "Açık" : Calendar.WeatherName(w), 32, Color.white, TextAnchor.MiddleCenter);
            UIKit.AddShadow(name, shadow, 3f);
            UIKit.Set(name.rectTransform, corner, new Vector2(0.5f, 1f), new Vector2(-126f, -StatusHeight - 154f), new Vector2(220f, 46f));
        }

        // ------------------------------------------------------------------
        //  Küçük pencereler
        // ------------------------------------------------------------------

        private void HomeWidgets(RectTransform screen)
        {
            var row = UIKit.MakeRect("Widgets", screen);
            UIKit.DockTop(row, WidgetHeight, StatusHeight + HeaderHeight);
            NextWidget(Widget(row, App.Calendar, 0f));
            MoneyWidget(Widget(row, App.Bank, 0.5f));
        }

        /// <summary>Satırın yarısını kaplayan pencere (left: 0 soldaki, 0.5 sağdaki).</summary>
        private RectTransform Widget(RectTransform row, App app, float left)
        {
            var box = UIKit.MakePanel(row, Glass, 42f, "Widget");
            var rt = box.rectTransform;
            rt.anchorMin = new Vector2(left, 0f);
            rt.anchorMax = new Vector2(left + 0.5f, 1f);
            rt.offsetMin = new Vector2(left > 0f ? 9f : 30f, 0f);
            rt.offsetMax = new Vector2(left > 0f ? -30f : -9f, 0f);
            UIKit.AddButton(box, () => Open(app));
            return box.rectTransform;
        }

        /// <summary>Takvimde sıradaki iş ya da etkinlik.</summary>
        private void NextWidget(RectTransform box)
        {
            var g = Game;
            var v = UIKit.VStack(box.gameObject, 14f, 0, TextAnchor.UpperLeft);
            v.padding = new RectOffset(26, 22, 22, 18);
            var soon = g.CalendarEntries(g.State.day, g.State.day + 13);
            UIKit.MakeBold(box, "SIRADA", 23, Theme.Hex(0xFFB08A));
            if (soon.Count == 0)
            {
                Wrapped(box, "Takvimde yakın bir etkinlik yok.", 28, Theme.TextSoft);
                return;
            }
            var e = soon[0];
            var row = UIKit.MakeRow(box, 20f);
            TearOff(row, e.Day, 116f);
            var col = UIKit.MakeColumn(row, 4f);
            UIKit.MakeBold(col, e.Title.Split('(')[0].TrimEnd(), 31, Color.white).horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.MakeLabel(col, Calendar.Relative(e.Day, g.State.day), 26, e.Day <= g.State.day + 1 ? Theme.GoldLight : Theme.TextSoft);
        }

        /// <summary>Servet ve son günlerin çizgisi; oyunun başında kredi limiti.</summary>
        private void MoneyWidget(RectTransform box)
        {
            var g = Game;
            var s = g.State;
            var top = UIKit.MakeRect("Texts", box);
            UIKit.Stretch(top, 26f, 22f, 22f, 0f);
            UIKit.VStack(top.gameObject, 2f, 0, TextAnchor.UpperLeft);
            bool debt = s.bankDebt > 0;
            UIKit.MakeBold(top, debt ? "KREDİ BORCUN" : "SERVETİN", 23, Theme.Hex(0x7FE0CF));
            UIKit.MakeBold(top, Money.Format(debt ? s.bankDebt : g.Wealth), 40, debt ? Theme.NegativeText : Color.white);
            if (s.wealthLog.Count < 2)
            {
                Wrapped(top, "Kredi limitin " + Money.Format(g.LoanLimit) + ".", 25, Theme.TextSoft);
                return;
            }
            var values = new List<double>();
            foreach (long x in s.wealthLog) values.Add(x);
            values.Add(g.Wealth);
            double lo = values[0], hi = values[0];
            foreach (double x in values)
            {
                lo = Math.Min(lo, x);
                hi = Math.Max(hi, x);
            }
            double pad = Math.Max((hi - lo) * 0.15, Math.Max(1.0, Math.Abs(hi) * 0.002));
            var line = UIKit.MakeRect("Line", box).gameObject.AddComponent<LineChart>();
            line.color = g.Wealth >= s.wealthLog[0] ? BankTeal : Theme.Hex(0xF09A7E);
            line.raycastTarget = false;
            line.Set(values, lo - pad, hi + pad, values.Count);
            UIKit.Stretch(line.rectTransform, 24f, 30f, 112f, 18f);
        }

        // ------------------------------------------------------------------
        //  Uygulamalar
        // ------------------------------------------------------------------

        private void AppDock(RectTransform screen)
        {
            var dock = UIKit.MakePanel(screen, Glass, 58f, "Dock");
            UIKit.DockBottom(dock.rectTransform, DockHeight, HomeBarHeight);
            dock.rectTransform.offsetMin += new Vector2(22f, 0f);
            dock.rectTransform.offsetMax -= new Vector2(22f, 0f);
            UIKit.VStack(dock.gameObject, 6f, 0, TextAnchor.MiddleCenter).padding = new RectOffset(12, 12, 20, 10);
            RectTransform row = null;
            for (int i = 0; i < AppCount; i++)
            {
                if (i % AppColumns == 0) row = UIKit.MakeRow(dock.transform, 0f, true);
                AppIcon(row, (App)(i + 1));
            }
        }

        private void AppIcon(Transform parent, App app)
        {
            var cell = UIKit.MakeRect("App", parent);
            UIKit.SetLayout(cell.gameObject, minHeight: 206f, preferredWidth: 0f, preferredHeight: 206f, flexibleWidth: 1f);
            var icon = AppArt(cell, app, IconSize);
            UIKit.PlaceTop(icon.rectTransform, 0f, 6f, IconSize, IconSize);
            icon.raycastTarget = true;
            Tutorial.Tag(UIKit.AddButton(icon, () => Open(app)), "phone." + AppIds[(int)app]);
            int badge = app == App.Social ? Game.UnseenPostResults.Count + Game.UnseenTrends + Game.SocialUnread
                : app == App.Badges ? Game.UnclaimedAchievements
                : app == App.Calendar ? Game.TodayNews.Count
                : app == App.SariSite ? SariSiteBadge : 0;
            if (badge > 0)
            {
                var dot = UIKit.MakeCircle(cell, Live, "Badge");
                UIKit.PlaceTop(dot.rectTransform, IconSize * 0.46f, -6f, 54f, 54f);
                UIKit.AddShadow(dot, new Color(0f, 0f, 0f, 0.4f), 3f);
                var n = UIKit.MakeBold(dot.transform, badge > 99 ? "99" : badge.ToString(), 30, Theme.Text, TextAnchor.MiddleCenter);
                UIKit.Stretch(n.rectTransform);
            }
            var label = UIKit.MakeBold(cell, AppNames[(int)app], 27, Color.white, TextAnchor.MiddleCenter);
            UIKit.AddShadow(label, new Color(0f, 0f, 0f, 0.5f), 2f);
            UIKit.PlaceTop(label.rectTransform, 0f, IconSize + 14f, 280f, 38f);
        }

        /// <summary>Uygulamanın simgesi; Takvim'inkinde bugünün tarihi yazar.</summary>
        private Image AppArt(Transform parent, App app, float size)
        {
            var icon = UIKit.MakeArt(parent, "Phone/app_" + AppIds[(int)app], "Icon");
            if (app != App.Calendar) return icon;
            int day = Game.State.day;
            var name = UIKit.MakeBold(icon.transform, UIKit.UpperTr(Calendar.ShortWeekdays[DayEvents.WeekdayIndex(day)]), Mathf.RoundToInt(size * 0.17f), Color.white, TextAnchor.MiddleCenter);
            Between(name.rectTransform, 0.71f, 0.96f);
            var num = UIKit.MakeBold(icon.transform, Calendar.DateOf(day).ToString(), Mathf.RoundToInt(size * 0.46f), Theme.Ink, TextAnchor.MiddleCenter);
            Between(num.rectTransform, 0.06f, 0.68f);
            return icon;
        }

        /// <summary>Üst nesnenin yüksekliğinin iki oranı arasına oturtur (genişliği tam).</summary>
        private static void Between(RectTransform rt, float bottom, float top)
        {
            rt.anchorMin = new Vector2(0f, bottom);
            rt.anchorMax = new Vector2(1f, top);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        // ------------------------------------------------------------------
        //  Bildirimler: önce önemliler (beyaz), sonra sıradanlar (koyu cam); dokununca ilgili sayfa açılır
        // ------------------------------------------------------------------

        private void HomeNotifications(RectTransform list)
        {
            var g = Game;
            var s = g.State;
            var news = g.TodayNews;
            if (news.Count > 0) Notification(list, App.Calendar, news[0].title, news[0].body, true, OpenNews);
            if (g.UnclaimedAchievements > 0)
                Notification(list, App.Badges, g.UnclaimedAchievements + " ödül seni bekliyor", "Yeni rozet kazandın. Ödülünü almak için dokun.", true);
            if (SariSiteBadge > 0) Notification(list, App.SariSite, "Dükkânların seni arıyor", SariSiteAlert(), true);
            var deal = g.SocialUnread > 0 ? g.SocialInbox.Find(d => !d.seen) : null;
            if (deal != null) Notification(list, App.Social, "@" + deal.who, deal.Last.text, true, OpenMessages);

            bool stolen = false, heirloom = false;
            int open = 0;
            foreach (var lot in g.AuctionLots)
            {
                if (lot.Done) continue;
                open++;
                if (lot.stolenId > 0) stolen = true;
                if (lot.heirloom) heirloom = true;
            }
            if (heirloom) Notification(list, App.Auction, "Dedenin saati mezatta!", "Seri no " + Heirloom.Serial + ", sakın kaçırma.", true);
            else if (g.HeirloomStage == HeirloomStep.Buyer)
                Notification(list, App.Auction, "Dedenin saati için teklif", "@" + g.HeirloomBuyer + " saati " + Money.Format(g.HeirloomOffer) + "'ye geri veriyor.", true);
            if (stolen) Notification(list, App.Auction, "Çalınan saatin mezatta!", "Geri almak için teklif ver.", true);
            if (g.HallOpen && g.HallLotsLeft > 0)
                Notification(list, App.Calendar, AuctionHall.Name + " bugün açık", g.HallLotsLeft + " seçme saat satılıyor. Haritadan git!", true);

            var results = g.UnseenPostResults;
            if (results.Count > 0)
            {
                int likes = 0, gained = 0;
                foreach (var p in results)
                {
                    likes += p.likes;
                    gained += p.gained;
                }
                Notification(list, App.Social, Digits(likes) + " beğeni!", (results.Count > 1 ? results.Count + " gönderin" : results[0].day == s.day - 1 ? "Dünkü gönderin" : "Son gönderin") +
                    " sana " + Digits(gained) + " takipçi getirdi.", true);
            }
            foreach (var t in g.VisibleTrends)
            {
                bool rumor = t.Rumor(s.day);
                Notification(list, App.Social, (rumor ? "Söylenti: " : "Gündem: ") + Trends.Name(t.Category),
                    rumor ? "Yarın fiyatları %" + t.percent + " artabilir." : "Fiyatları bugün %" + t.percent + " daha yüksek (pahalı saatte daha az).", !t.seen);
            }

            if (g.State.bankDebt > 0)
                Notification(list, App.Bank, "Kredi borcun " + Money.Format(s.bankDebt), "Her gece %1 faiz işler, erken kapat.", false, OpenLoan);
            else if (g.InsuredCount == 0 && g.StockMarketValue > 20_000)
                Notification(list, App.Bank, "Vitrinin değerli", "Saatlerini hırsıza karşı sigortala.", false, OpenInsurance);
            if (!g.PostedToday && s.inventory.Count > 0)
                Notification(list, App.Social, s.followers == 0 ? "Dükkânının hesabını aç" : "Bugün paylaşmadın",
                    s.followers == 0 ? "Vitrindeki bir saati paylaş, müşteri gelsin." : Digits(s.followers) + " takipçin yeni gönderi bekliyor.", false, OpenShare);
            Notification(list, App.Auction, open > 0 ? "Bugün " + open + " lot açık artırmada" : "Bugünün mezatı bitti",
                open > 0 ? "Rakiplerden önce teklif ver." : "Yarın sabah yeni saatler gelecek.");
        }

        private void Notification(RectTransform list, App app, string title, string text, bool important = false, Action open = null)
        {
            var card = UIKit.MakePanel(list, important ? new Color(1f, 0.99f, 0.97f, 0.95f) : Glass, 34f, "Notification");
            var h = UIKit.HStack(card.gameObject, 20f, 0, TextAnchor.MiddleLeft);
            h.padding = new RectOffset(20, 24, 16, 18);
            var icon = AppArt(card.transform, app, 84f);
            UIKit.FixedSize(icon.gameObject, 84f, 84f);
            var col = UIKit.MakeColumn(card.transform, 0f);
            var top = UIKit.MakeRow(col, 12f);
            var name = UIKit.MakeBold(top, title, 30, important ? Theme.Ink : Color.white);
            name.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.SetLayout(name.gameObject, flexibleWidth: 1f);
            UIKit.MakeLabel(top, AppNames[(int)app], 21, important ? Theme.InkMuted : Theme.TextMuted, TextAnchor.MiddleRight);
            Wrapped(col, text, 26, important ? Theme.Hex(0x4E463C) : Theme.TextSoft);
            UIKit.AddButton(card, open ?? (() => Open(app)));
        }
    }
}
