using System;
using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    // Telefon: Takvim — ay sayfası (günün havası, 6 günlük tahmin, seçilen günün işleri), resimli etkinlikler ve gazete.
    public sealed partial class PhoneScreen
    {
        private enum CalTab { Month, Events, News }

        private CalTab _calTab;
        private int _calendarOffset; // gösterilen ay (bugünün ayına göre 0, +1, +2)
        private int _calendarDay;    // ay sayfasında seçilen gün (0: bugün)
        private RectTransform _dayPanel;
        private bool _revealDay;     // gün yeni seçildi: altındaki liste görünecek kadar kaydır

        private static readonly Color CalToday = Theme.Hex(0xE0A43A);
        private static readonly Color CalCell = Theme.Hex(0x322C3A);
        private static readonly Color CalPast = Theme.Hex(0x1E1B22);
        private static readonly Color CalOn = Theme.Hex(0xFFF1DC);
        private static readonly Color CalRed = Theme.Hex(0xD8432F);
        private static readonly Color GiftPink = Theme.Hex(0xB23A68);
        private const float SceneAspect = 2f;                 // Art/Calendar resimleri 960x480
        private const int EventsAhead = 8 * 7;

        private void ResetCalendar()
        {
            _calTab = CalTab.Month;
            _calendarOffset = 0;
            _calendarDay = 0;
        }

        private void OpenNews()
        {
            _calTab = CalTab.News;
            Open(App.Calendar);
        }

        private void BuildCalendar(ScreenHost host, RectTransform area)
        {
            RectTransform tabs;
            var page = TabBar(area, AppShade(App.Calendar), out tabs);
            CalTabButton(tabs, CalTab.Month, "Takvim", "calendar", false);
            CalTabButton(tabs, CalTab.Events, "Etkinlikler", "tent", false);
            CalTabButton(tabs, CalTab.News, "Haberler", "megaphone", Game.TodayNews.Count > 0);
            switch (_calTab)
            {
                case CalTab.Events: BuildEvents(host, page); break;
                case CalTab.News: BuildNews(host, page); break;
                default: BuildMonth(host, page); break;
            }
        }

        private void CalTabButton(RectTransform tabs, CalTab tab, string label, string icon, bool dot)
        {
            TabButton(tabs, _calTab == tab, label, icon, Theme.Text, CalOn, Theme.Hex(0x8E3517), dot, () =>
            {
                _calTab = tab;
                Ui.RefreshNow();
            });
        }

        // ------------------------------------------------------------------
        //  Ay sayfası
        // ------------------------------------------------------------------

        private void BuildMonth(ScreenHost host, RectTransform area)
        {
            var g = Game;
            var list = host.MakeScrollIn(area, 0f, 40f, 18f, 0);
            TodayScene(host, list);
            var body = AdBody(list);
            var special = g.TodaySpecial;
            if (special != null) AdStrip(body, "Bugün " + special.Name + "! " + special.Description, GiftPink, special.Icon);
            Forecast(body);
            MonthPage(body);
            DayPanel(body, _calendarDay > 0 ? _calendarDay : g.State.day);
        }

        /// <summary>Bugünün mevsimi ve havasıyla İstanbul; üstünde kocaman tarih.</summary>
        private void TodayScene(ScreenHost host, RectTransform list)
        {
            var g = Game;
            int today = g.State.day;
            var w = g.TodayWeather;
            var photo = PhotoFrame(list, PhotoWidth(host) * 0.44f);
            CoverPhoto(UIKit.MakeArt(photo, "Calendar/" + Calendar.SceneOf(today, w), "Scene"), 0.6f, SceneAspect);
            UIKit.MakeShadeOverlay(photo, new Color(0.05f, 0.04f, 0.08f, 0.85f)).raycastTarget = false;

            var date = UIKit.MakeBold(photo, Calendar.DateText(today), 74, Color.white);
            UIKit.AddShadow(date, new Color(0f, 0f, 0f, 0.5f), 3f);
            UIKit.Set(date.rectTransform, Vector2.zero, Vector2.zero, new Vector2(30f, 56f), new Vector2(620f, 90f));
            var day = UIKit.MakeBold(photo, g.WeekdayName + "  ·  dükkânda " + today + ". gün", 28, Theme.TextWarm);
            UIKit.AddShadow(day, new Color(0f, 0f, 0f, 0.5f), 2f);
            UIKit.Set(day.rectTransform, Vector2.zero, Vector2.zero, new Vector2(32f, 20f), new Vector2(620f, 40f));

            var corner = new Vector2(1f, 0f);
            var icon = UIKit.MakeIcon(photo, Calendar.WeatherIcon(w), 84f, WeatherTint(w));
            UIKit.AddShadow(icon, new Color(0f, 0f, 0f, 0.4f), 3f);
            UIKit.Set(icon.rectTransform, corner, new Vector2(0.5f, 0f), new Vector2(-100f, 58f), new Vector2(84f, 84f));
            var name = UIKit.MakeBold(photo, Calendar.WeatherName(w), 28, Color.white, TextAnchor.MiddleCenter);
            UIKit.AddShadow(name, new Color(0f, 0f, 0f, 0.5f), 2f);
            UIKit.Set(name.rectTransform, corner, new Vector2(0.5f, 0f), new Vector2(-100f, 20f), new Vector2(200f, 40f));
        }

        /// <summary>Altı günlük hava tahmini, altında bugünkü havanın müşteriye etkisi.</summary>
        private void Forecast(RectTransform body)
        {
            var g = Game;
            int today = g.State.day;
            var card = Card(body, 16, 12f);
            var row = UIKit.MakeRow(card, 8f, true);
            for (int d = today; d < today + Calendar.ForecastDays; d++)
            {
                var w = g.WeatherOn(d);
                var cell = UIKit.MakePanel(row, d == today ? Theme.WithAlpha(CalToday, 0.28f) : CalCell, 18f, "Day");
                UIKit.EqualWidth(cell);
                UIKit.VStack(cell.gameObject, 4f, 0, TextAnchor.MiddleCenter).padding = new RectOffset(0, 0, 10, 10);
                UIKit.MakeBold(cell.transform, d == today ? "Bugün" : Calendar.ShortWeekdays[DayEvents.WeekdayIndex(d)], 23,
                    d == today ? Theme.Text : Theme.TextSoft, TextAnchor.MiddleCenter);
                UIKit.MakeIcon(cell.transform, Calendar.WeatherIcon(w), 58f, WeatherTint(w));
            }
            Wrapped(card, Calendar.WeatherNote(g.TodayWeather), 24, Theme.TextMuted).alignment = TextAnchor.MiddleCenter;
        }

        private void MonthPage(RectTransform body)
        {
            var g = Game;
            int today = g.State.day;
            int month = Calendar.MonthNumber(today) + _calendarOffset;
            int first = Calendar.FirstDayOfMonth(month);

            var card = Card(body, 16, 8f);
            var nav = UIKit.MakeRow(card, 12f, false, TextAnchor.MiddleCenter);
            MonthArrow(nav, -1);
            var title = UIKit.MakeBold(nav, UIKit.UpperTr(Calendar.MonthName(first)), 38, Theme.Text, TextAnchor.MiddleCenter);
            UIKit.SetLayout(title.gameObject, flexibleWidth: 1f, minHeight: 80f);
            MonthArrow(nav, 1);

            var byDay = new Dictionary<int, List<CalendarEntry>>();
            foreach (var e in g.CalendarEntries(first, first + Calendar.MonthLength - 1))
            {
                List<CalendarEntry> day;
                if (!byDay.TryGetValue(e.Day, out day)) byDay[e.Day] = day = new List<CalendarEntry>();
                day.Add(e);
            }

            var names = UIKit.MakeRow(card, 8f, true);
            for (int i = 0; i < 7; i++)
            {
                var t = UIKit.MakeBold(names, Calendar.ShortWeekdays[i], 23, i == 6 ? Theme.Hex(0xE58A6E) : Theme.TextMuted, TextAnchor.MiddleCenter);
                UIKit.EqualWidth(t);
            }
            for (int week = 0; week < Calendar.MonthLength / 7; week++)
            {
                var row = UIKit.MakeRow(card, 8f, true);
                for (int i = 0; i < 7; i++)
                {
                    int d = first + week * 7 + i;
                    List<CalendarEntry> entries;
                    byDay.TryGetValue(d, out entries);
                    DayCell(row, d, entries);
                }
            }
        }

        private void MonthArrow(RectTransform nav, int step)
        {
            var b = UIKit.MakeRoundButton(nav, "arrowleft", () =>
            {
                _calendarOffset += step;
                _calendarDay = _calendarOffset == 0 ? 0
                    : Calendar.FirstDayOfMonth(Calendar.MonthNumber(Game.State.day) + _calendarOffset);
                Ui.RefreshNow();
            }, 80f);
            if (step > 0) b.transform.localScale = new Vector3(-1f, 1f, 1f); // sağa bakan ok
            UIKit.SetInteractable(b, _calendarOffset + step >= 0 && _calendarOffset + step <= 2);
        }

        /// <summary>Ay sayfasında bir gün: tarih, sağ üstte (tahmin günlerinde) hava, ortada olay, altta diğer olayların noktaları.</summary>
        private void DayCell(Transform row, int day, List<CalendarEntry> entries)
        {
            var g = Game;
            int today = g.State.day;
            bool past = day < today, selected = day == (_calendarDay > 0 ? _calendarDay : today);
            if (entries != null) entries.Sort((a, b) => Priority(a.Kind).CompareTo(Priority(b.Kind)));
            var main = entries != null ? entries[0] : null;

            var back = past ? CalPast : day == today ? Theme.Hex(0x6B4F24)
                : main != null ? Color.Lerp(CalCell, EntryColor(main.Kind), 0.16f) : CalCell;
            var cell = UIKit.MakePanel(row, back, 16f, "Cell");
            UIKit.SetLayout(cell.gameObject, minHeight: 112f, preferredHeight: 112f);
            UIKit.EqualWidth(cell);
            if (selected) UIKit.MakeOutline(cell.transform, day == today ? CalToday : Color.white, 16f, "Selected", true);

            var num = UIKit.MakeBold(cell.transform, Calendar.DateOf(day).ToString(), 25, past ? Theme.TextDim : Theme.Text, TextAnchor.UpperLeft);
            UIKit.Stretch(num.rectTransform, 11f, 0f, 7f, 60f);
            if (!past && day < today + Calendar.ForecastDays)
            {
                var w = g.WeatherOn(day);
                var sky = UIKit.MakeIcon(cell.transform, Calendar.WeatherIcon(w), 30f, WeatherTint(w));
                UIKit.Set(sky.rectTransform, Vector2.one, Vector2.one, new Vector2(-8f, -7f), new Vector2(30f, 30f));
            }
            if (main != null)
            {
                float fade = past ? 0.4f : 1f;
                var ic = UIKit.MakeIcon(cell.transform, main.Icon, 44f, Theme.WithAlpha(EntryColor(main.Kind), fade));
                UIKit.Place(ic.rectTransform, 44f, 44f, 0f, -12f);
                int dots = Mathf.Min(4, entries.Count - 1);
                for (int i = 0; i < dots; i++)
                {
                    var dot = UIKit.MakeCircle(cell.transform, Theme.WithAlpha(EntryColor(entries[i + 1].Kind), fade), "Dot");
                    UIKit.PlaceBottom(dot.rectTransform, (i - (dots - 1) * 0.5f) * 17f, 8f, 11f, 11f);
                }
            }
            UIKit.AddButton(cell, () =>
            {
                _calendarDay = day;
                _revealDay = true;
                Ui.RefreshNow();
            });
        }

        /// <summary>Seçilen günün kutusu ekranın altında kaldıysa sayfayı kutu görünecek kadar yukarı alır.</summary>
        private void RevealDay(ScreenHost host)
        {
            if (!_revealDay) return;
            _revealDay = false;
            if (_app != App.Calendar || _dayPanel == null || host.Scroll == null) return;
            var list = host.Scroll.content;
            float view = host.Scroll.viewport.rect.height;
            float max = Mathf.Max(0f, list.rect.height - view);
            // Gün kutusu listedeki son parça: sonuna kadar kaydırmak yeter; kutu uzunsa başı ekranda kalsın
            float top = list.rect.height - _dayPanel.rect.height - 60f;
            float y = Mathf.Min(max, top);
            if (y > list.anchoredPosition.y) list.anchoredPosition = new Vector2(0f, y);
        }

        /// <summary>Seçilen günün işleri: kopan takvim yaprağı ve o günkü olaylar.</summary>
        private void DayPanel(RectTransform body, int day)
        {
            var g = Game;
            int today = g.State.day;
            var card = _dayPanel = Card(body, 24, 18f);
            var head = UIKit.MakeRow(card, 22f);
            TearOff(head, day);
            var col = UIKit.MakeColumn(head, 2f);
            UIKit.MakeBold(col, DayEvents.WeekdayName(day), 36, Theme.Text);
            UIKit.MakeLabel(col, Calendar.Relative(day, today), 26, day == today ? CalToday : Theme.TextMuted);
            if (day >= today && day < today + Calendar.ForecastDays)
            {
                var w = g.WeatherOn(day);
                UIKit.MakeIcon(head, Calendar.WeatherIcon(w), 54f, WeatherTint(w));
                UIKit.SetLayout(UIKit.MakeBold(head, Calendar.WeatherName(w), 26, Theme.TextSoft).gameObject, flexibleWidth: 0f);
            }

            var entries = g.CalendarEntries(day, day);
            entries.Sort((a, b) => Priority(a.Kind).CompareTo(Priority(b.Kind)));
            foreach (var e in entries)
            {
                UIKit.MakeDivider(card, new Color(1f, 1f, 1f, 0.07f), 2f);
                var row = IconLine(card, e.Icon, EntryColor(e.Kind), e.Title, e.Detail);
                if (day == today) GoButton(row, e.Kind);
            }
            if (day == today && g.DueTonight > 0)
            {
                UIKit.MakeDivider(card, new Color(1f, 1f, 1f, 0.07f), 2f);
                UIKit.MakeInfoRow(card, "Bu akşam ödenecek kira ve maaş", Money.Format(g.DueTonight), Theme.NegativeText, 26);
            }
            else if (entries.Count == 0)
                Wrapped(card, day < today ? "O gün geride kaldı." : "Takvimde bir şey yok, sıradan bir gün.", 26, Theme.TextMuted);
        }

        /// <summary>Kırmızı başlıklı takvim yaprağı: ayın adı ve gün.</summary>
        private static RectTransform TearOff(Transform parent, int day, float width = 108f)
        {
            float height = width * 1.08f, strip = width * 0.34f;
            var leaf = UIKit.MakePanel(parent, Theme.Hex(0xFFFDF6), 16f, "TearOff");
            UIKit.FixedSize(leaf.gameObject, width, height);
            var red = UIKit.MakePanel(leaf.transform, CalRed, 16f, "Month");
            UIKit.DockTop(red.rectTransform, strip);
            var square = UIKit.MakeImage(red.transform, null, CalRed, "Square"); // şeridin alt köşeleri düz
            UIKit.Stretch(square.rectTransform, 0f, 0f, strip * 0.5f, 0f);
            var month = UIKit.MakeBold(red.transform, UIKit.UpperTr(Calendar.MonthName(day)), Mathf.RoundToInt(width * 0.19f), Color.white, TextAnchor.MiddleCenter);
            UIKit.Stretch(month.rectTransform);
            var num = UIKit.MakeBold(leaf.transform, Calendar.DateOf(day).ToString(), Mathf.RoundToInt(width * 0.52f), Theme.Ink, TextAnchor.MiddleCenter);
            UIKit.Stretch(num.rectTransform, 0f, 0f, strip, 0f);
            return leaf.rectTransform;
        }

        // ------------------------------------------------------------------
        //  Etkinlikler
        // ------------------------------------------------------------------

        private void BuildEvents(ScreenHost host, RectTransform area)
        {
            var g = Game;
            int today = g.State.day;
            var list = host.MakeScrollIn(area, 24f, 40f, 20f, AdSide);
            var all = g.CalendarEntries(today, today + EventsAhead);

            // Kendi işlerin: ödemeler ve teslimler (kiradan yalnız sıradaki)
            var mine = all.FindAll(e => IsMine(e.Kind) && e.Day <= today + 13);
            var rent = mine.Find(e => e.Kind == CalendarKind.Rent);
            mine.RemoveAll(e => e.Kind == CalendarKind.Rent && e != rent);
            if (mine.Count > 0)
            {
                AdHeading(list, "Senin işlerin");
                var card = Card(list, 24, 16f);
                for (int i = 0; i < mine.Count; i++)
                {
                    if (i > 0) UIKit.MakeDivider(card, new Color(1f, 1f, 1f, 0.07f), 2f);
                    var e = mine[i];
                    var row = IconLine(card, e.Icon, EntryColor(e.Kind), e.Title, e.Detail);
                    int left = e.Day - today;
                    UIKit.MakeTag(row, Countdown(left), left <= 1 ? AdRed : AdInner, Color.white, 23, 46f);
                }
            }

            // Gündem: Saatgram'da konuşulan saatler
            var trends = g.VisibleTrends;
            if (trends.Count > 0)
            {
                AdHeading(list, "Gündemdeki saatler");
                var card = Card(list, 24, 16f);
                for (int i = 0; i < trends.Count; i++)
                {
                    if (i > 0) UIKit.MakeDivider(card, new Color(1f, 1f, 1f, 0.07f), 2f);
                    var t = trends[i];
                    var row = IconLine(card, Trends.Icon(t.Category), EntryColor(CalendarKind.Trend), Trends.Name(t.Category) + " +%" + t.percent, Trends.Headline(t));
                    bool rumor = t.Rumor(today);
                    UIKit.MakeTag(row, rumor ? "SÖYLENTİ" : t.endDay <= today ? "SON GÜN" : (t.endDay - today + 1) + " GÜN DAHA", rumor ? Theme.Hex(0x7A5A20) : AdInner,
                        Color.white, 22, 46f);
                }
            }

            // Etkinlikler: her birinin sıradaki günü, resmiyle
            AdHeading(list, "Yaklaşan etkinlikler");
            var shown = new List<CalendarEntry>();
            foreach (var e in all)
                if (!IsMine(e.Kind) && e.Kind != CalendarKind.Trend && !shown.Exists(x => x.Kind == e.Kind && x.Id == e.Id)) shown.Add(e);
            float width = AdCardWidth(host);
            foreach (var e in shown) EventCard(list, e, width, all.FindAll(x => x.Kind == e.Kind && x.Id == e.Id && x.Day > e.Day + 1));
        }

        private void EventCard(RectTransform list, CalendarEntry e, float width, List<CalendarEntry> later)
        {
            int today = Game.State.day, left = e.Day - today;
            RectTransform photo;
            Image card;
            var body = PhotoCard(list, width * 0.44f, out photo, out card);
            CoverPhoto(UIKit.MakeArt(photo, "Calendar/" + EventArt(e), "Photo"), 0.4f, SceneAspect);
            var leaf = TearOff(photo, e.Day, 124f);
            var corner = new Vector2(0f, 1f);
            UIKit.Set(leaf, corner, corner, new Vector2(18f, -18f), leaf.sizeDelta);
            AdTag(photo, Countdown(left), left == 0 ? AdGreen : left <= 3 ? CalRed : new Color(0f, 0f, 0f, 0.66f), Color.white, "clock", true);

            UIKit.MakeBold(body, e.Title, 36, Theme.Text);
            Wrapped(body, e.Detail, 26, Theme.TextSoft);
            var special = e.Id != null ? Calendar.GetSpecial(e.Id) : null;
            if (special != null)
            {
                if (special.Categories.Length > 0)
                {
                    var names = new List<string>();
                    foreach (var c in special.Categories) names.Add(Trends.Label(c));
                    var row = UIKit.MakeRow(body, 12f);
                    UIKit.MakeIcon(row, "tag", 34f, Theme.GoldLight);
                    var t = UIKit.MakeBold(row, "Çok satacaklar: " + (names.Count >= Trends.CategoryCount ? "her çeşit saat" : string.Join(", ", names)), 25, Theme.GoldLight);
                    t.horizontalOverflow = HorizontalWrapMode.Wrap;
                    UIKit.SetLayout(t.gameObject, flexibleWidth: 1f);
                }
                int start = e.Day - special.LeadDays;
                AdPair(body, "O gün müşteri", "+%" + Mathf.RoundToInt((float)(special.CustomerFactor - 1.0) * 100f), Theme.PositiveText,
                    special.Gift ? "Hediye telaşı başlar" : "Gelenler", !special.Gift ? "sıkı pazarlıkçı" : start <= today ? "başladı bile" : Calendar.DateText(start), Theme.Text);
            }
            if (later.Count > 0)
            {
                var days = new List<string>();
                for (int i = 0; i < Mathf.Min(3, later.Count); i++) days.Add(Calendar.DateText(later[i].Day));
                UIKit.MakeLabel(body, "Sonrakiler: " + string.Join(", ", days), 24, Theme.TextMuted);
            }
            if (left == 0) GoButton(body, e.Kind);
        }

        /// <summary>Olay bugünse oraya götüren düğme (haritadaki mekânlar ve banka).</summary>
        private void GoButton(Transform parent, CalendarKind kind)
        {
            Action go = null;
            switch (kind)
            {
                case CalendarKind.Fair: go = () => Ui.GoTo(GameUI.Place.Fair); break;
                case CalendarKind.FleaMarket: go = () => Ui.GoTo(GameUI.Place.Flea); break;
                case CalendarKind.Hall: if (Game.HallOpen) go = () => Ui.GoTo(GameUI.Place.AuctionHall); break;
                case CalendarKind.Loan: go = OpenLoan; break;
                case CalendarKind.MasterVisit: if (Game.MasterVisitToday) go = () => Ui.GoTo(GameUI.Place.Master); break;
                case CalendarKind.Competition: if (Game.CompetitionToday || Game.CompetitionRunning) go = () => Ui.GoTo(GameUI.Place.Contest); break;
                case CalendarKind.Brand: if (Game.BrandToday || Game.BrandRunning) go = () => Ui.GoTo(GameUI.Place.Brand); break;
                case CalendarKind.Show: if (Game.ShowToday || Game.ShowRunning) go = () => Ui.GoTo(GameUI.Place.Show); break;
            }
            if (go == null) return;
            var b = UIKit.MakeButton(parent, "GİT", ButtonStyle.Gold, go, "map", 84f, 32);
            if (parent.GetComponent<HorizontalLayoutGroup>() != null) UIKit.SetLayout(b.gameObject, minWidth: 170f, preferredWidth: 170f);
        }

        /// <summary>Etkinliğin resmi (Art/Calendar); özel günde günün kimliği.</summary>
        private static string EventArt(CalendarEntry e)
        {
            switch (e.Kind)
            {
                case CalendarKind.Fair: return "fuar";
                case CalendarKind.FleaMarket: return "bitpazari";
                case CalendarKind.Hall: return "mezat";
                case CalendarKind.Competition: return "yarisma";
                case CalendarKind.MasterVisit: return "usta";
                case CalendarKind.Show: return "yayin";
                case CalendarKind.Brand: return "marka";
                default: return e.Id;
            }
        }

        private static string Countdown(int days) => days <= 0 ? "BUGÜN" : days == 1 ? "YARIN" : days + " GÜN";

        /// <summary>Ödemeler ve teslimler; ötekiler herkesin takvimindeki etkinlikler.</summary>
        private static bool IsMine(CalendarKind kind)
        {
            switch (kind)
            {
                case CalendarKind.OrderDeadline:
                case CalendarKind.Return:
                case CalendarKind.Rent:
                case CalendarKind.Loan:
                case CalendarKind.Service: return true;
                default: return false;
            }
        }

        private static int Priority(CalendarKind kind)
        {
            switch (kind)
            {
                case CalendarKind.OrderDeadline: return 0;
                case CalendarKind.Loan: return 1;
                case CalendarKind.Special: return 2;
                case CalendarKind.Fair: return 3;
                case CalendarKind.Return: return 4;
                case CalendarKind.Competition: return 5;
                case CalendarKind.MasterVisit:
                case CalendarKind.Show:
                case CalendarKind.Brand: return 6;
                case CalendarKind.FleaMarket: return 7;
                case CalendarKind.Service: return 8;
                case CalendarKind.Hall: return 9;
                case CalendarKind.Rent: return 10;
                default: return 11;
            }
        }

        private static Color EntryColor(CalendarKind kind)
        {
            switch (kind)
            {
                case CalendarKind.Special:
                case CalendarKind.GiftSeason: return Theme.Hex(0xF08AB4);
                case CalendarKind.Fair: return Theme.Hex(0xF0B04A);
                case CalendarKind.Competition: return Theme.Hex(0xF7D25E);
                case CalendarKind.FleaMarket: return Theme.Hex(0xD9AE80);
                case CalendarKind.MasterVisit: return Theme.Hex(0x9DBEFF);
                case CalendarKind.Show:
                case CalendarKind.Brand: return Theme.Hex(0xF59A4C);
                case CalendarKind.OrderDeadline:
                case CalendarKind.Loan: return Theme.NegativeText;
                case CalendarKind.Hall: return Theme.Hex(0xE9857E);
                case CalendarKind.Return: return Theme.Hex(0x78B8F5);
                case CalendarKind.Rent: return Theme.Hex(0xC7B6E8);
                case CalendarKind.Service: return Theme.Hex(0x7FD6CF);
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

        // ------------------------------------------------------------------
        //  Haberler: Çarşı Postası
        // ------------------------------------------------------------------

        private const int MaxStories = 9, StoryDays = 14;

        private void BuildNews(ScreenHost host, RectTransform area)
        {
            var g = Game;
            int today = g.State.day;
            var list = host.MakeScrollIn(area, 24f, 40f, 20f, AdSide);
            const int pad = 30;
            float width = AdCardWidth(host) - pad * 2f;
            var line = new Color(0.17f, 0.13f, 0.1f, 0.35f);

            var paper = UIKit.MakePaper(list, pad, 16f);
            var head = UIKit.MakeArt(paper, "Calendar/gazete", "Masthead");
            UIKit.SetLayout(head.gameObject, minHeight: width * 0.18f, preferredHeight: width * 0.18f);
            var info = UIKit.MakeRow(paper, 10f, true);
            foreach (var x in new[] { (Calendar.LongDate(today), TextAnchor.MiddleLeft), ("Sayı " + today + "  ·  Fiyatı bir çay", TextAnchor.MiddleRight) })
                UIKit.EqualWidth(UIKit.MakeLabel(info, x.Item1, 23, Theme.InkMuted, x.Item2));
            UIKit.MakeDivider(paper, line, 2f);

            var stories = g.NewsStories().FindAll(s => today - s.Item.day <= StoryDays);
            if (stories.Count == 0)
            {
                InkText(paper, "Çarşıda yaprak kımıldamıyor", 42, Theme.Ink, true);
                NewsPhoto(paper, "Calendar/" + Calendar.SceneOf(today, g.TodayWeather), SceneAspect, width);
                InkText(paper, "Haber yok, bu da iyi haber. Esnaf çayını yudumluyor, saatler işliyor.", 28, Theme.Ink);
                return;
            }
            for (int i = 0; i < stories.Count && i < MaxStories; i++)
            {
                var s = stories[i];
                var n = s.Item;
                var ink = n.bad ? Theme.Hex(0xA8281F) : Theme.Ink;
                string when = Calendar.DateText(n.day) + "  ·  " + Calendar.Relative(n.day, today) + (s.Days > 1 ? "  ·  " + s.Days + " gündür sürüyor" : "");
                if (i == 0)
                {
                    InkText(paper, n.title, 46, ink, true);
                    InkText(paper, when, 23, Theme.InkMuted);
                    float aspect;
                    string art = NewsArt(n, out aspect);
                    var photo = NewsPhoto(paper, art, aspect, width);
                    if (art.StartsWith("Site/", StringComparison.Ordinal)) SignName(photo, g.ActiveShop, width);
                    InkText(paper, n.body, 29, Theme.Ink);
                    continue;
                }
                UIKit.MakeDivider(paper, line, i == 1 ? 4f : 2f);
                var row = UIKit.MakeRow(paper, 18f, false, TextAnchor.UpperLeft);
                UIKit.MakeIcon(row, string.IsNullOrEmpty(n.icon) ? "info" : n.icon, 52f, ink);
                var col = UIKit.MakeColumn(row, 4f);
                InkText(col, n.title, 29, ink, true);
                InkText(col, n.body, 25, Theme.Ink);
                InkText(col, when, 21, Theme.InkMuted);
            }
        }

        private static void InkText(Transform parent, string text, int size, Color color, bool bold = false)
        {
            var t = Wrapped(parent, text, size, color);
            if (bold) t.fontStyle = FontStyle.Bold;
        }

        /// <summary>Gazete fotoğrafı: ince çerçeveli, sararmış baskı.</summary>
        private static RectTransform NewsPhoto(Transform paper, string art, float aspect, float width)
        {
            var photo = PhotoFrame(paper, width * 0.42f);
            var img = UIKit.MakeArt(photo, art, "Photo");
            CoverPhoto(img, aspect < SceneAspect ? ShopPhotoKeep : 0.45f, aspect);
            img.color = new Color(1f, 0.9f, 0.74f);
            UIKit.Stretch(UIKit.MakeOutline(photo, Theme.WithAlpha(Theme.Ink, 0.7f), 2f, "Frame").rectTransform);
            return img.rectTransform;
        }

        /// <summary>Haberin fotoğrafı: konusuna uygun yer; yoksa o günün İstanbul'u.</summary>
        private string NewsArt(NewsItem n, out float aspect)
        {
            aspect = SceneAspect;
            switch (n.icon)
            {
                case "gavel": return "Calendar/mezat";
                case "trophy": return "Calendar/yarisma";
                case "wrench": return "Calendar/usta";
                case "play": return "Calendar/yayin";
            }
            if (n.bad || n.icon == "shop")
            {
                aspect = 4f / 3f;
                return ShopPhoto(Game.ActiveShop, n.icon == "mask");
            }
            return "Calendar/" + Calendar.SceneOf(n.day, Game.WeatherOn(n.day));
        }
    }
}
