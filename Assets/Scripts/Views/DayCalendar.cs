using System;
using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Dükkânın duvarındaki yaprak takvim: her sabah dünkü yaprak kopar, altından bugünkü çıkar. Aynı güne birkaç olay
    /// denk gelirse en önemlisi büyük resimle, ötekiler altında "ayrıca" diye yazar. Dokununca olayların açıklaması açılır.
    /// </summary>
    public static class DayCalendar
    {
        // Ölçüler Tools/ArtGen/art.js dayBoard ile aynı
        private const float BoardWidth = 500f, BoardHeight = 790f;
        private const float LeafWidth = 406f, LeafHeight = 596f;
        private const float Side = 20f;
        private const int MaxRows = 2;
        private const float PhotoAspect = 2f;

        private static readonly Color Paper = Theme.Hex(0xFBF4E2);
        private static readonly Color Navy = Theme.Hex(0x23303F);
        private static readonly Color Red = Theme.Hex(0xB8322A);
        private static readonly Color Green = Theme.Hex(0x2E7D46);
        private static readonly Color Slate = Theme.Hex(0x4B6178);
        private static readonly Color Faint = Theme.Hex(0x8D7C66);
        private static readonly Color Brown = Theme.Hex(0x4A3626);
        private static readonly float[] DigitWidth = { 109f, 66f, 91f, 92f, 90f, 87f, 102f, 84f, 97f, 102f };

        private static Color ToneColor(DayTone tone) => tone == DayTone.Good ? Green : tone == DayTone.Bad ? Red : Slate;

        /// <summary>Takvimi sahneye asar. room: tezgâhın üstünde kalan yükseklik.</summary>
        public static void Hang(RectTransform back, GameUI ui, float room)
        {
            var g = ui.Game;
            var items = DayPages.For(g);
            var board = UIKit.MakeArt(back, "Shop/takvim", "DayCalendar");
            UIKit.PlaceBottom(board.rectTransform, 292f, 4f, BoardWidth, BoardHeight);
            float fit = Mathf.Min(1f, room / BoardHeight);
            board.rectTransform.localScale = new Vector3(fit, fit, 1f);
            UIKit.AddButton(board, () => Open(ui, 0));

            var name = UIKit.MakeBold(board.transform, UIKit.UpperTr(g.ActiveShop.name), 30, Theme.Hex(0xF2DCA0), TextAnchor.MiddleCenter);
            name.font = UIKit.Serif;
            UIKit.PlaceTL(name.rectTransform, 62f, 74f, 376f, 46f);
            Fit(name, 360f, 18);

            var leaf = Leaf(board.transform, g, g.State.day);
            Events(leaf, ui, items);
            if (g.State.day > 1 && g.Phase == DayPhase.Morning) TearYesterday(board.transform, g);
            var bar = UIKit.MakeArt(board.transform, "Shop/takvim_cita", "Bar");
            bar.raycastTarget = false;
            UIKit.PlaceTL(bar.rectTransform, 37f, 121f, 426f, 30f);
        }

        /// <summary>Misafir varken takvim görünmez; alt paneldeki küçük yaprağa dokununca günün olayları açılır.</summary>
        public static void Small(Transform row, GameUI ui)
        {
            const float size = 104f;
            var g = ui.Game;
            var items = DayPages.For(g);
            var leaf = UIKit.MakePanel(row, Paper, 16f, "SmallDay");
            UIKit.FixedSize(leaf.gameObject, size, size);
            var strip = UIKit.MakePanel(leaf.transform, Red, 16f, "Strip");
            UIKit.DockTop(strip.rectTransform, 30f);
            strip.raycastTarget = false;
            var square = UIKit.MakeImage(strip.transform, null, Red, "Square");
            square.raycastTarget = false;
            UIKit.Stretch(square.rectTransform, 0f, 0f, 15f, 0f);
            var num = Digits(leaf.transform, Calendar.DateOf(g.State.day), 52f, Navy);
            UIKit.Set(num, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 11f), num.sizeDelta);
            UIKit.AddButton(leaf, () => Open(ui, 0));
            if (items[0].Id == DayPages.AdviceId) return;
            var badge = UIKit.MakeCircle(leaf.transform, Red, "Count");
            badge.raycastTarget = false;
            UIKit.Set(badge.rectTransform, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(-6f, -6f), new Vector2(44f, 44f));
            UIKit.MakeOutline(badge.transform, Theme.Cream, 22f);
            UIKit.Stretch(UIKit.MakeBold(badge.transform, items.Count.ToString(), 26, Color.white, TextAnchor.MiddleCenter).rectTransform);
        }

        // ------------------------------------------------------------------
        //  Yaprak
        // ------------------------------------------------------------------

        /// <summary>Boş yaprak: ay, günün sayısı, haftanın günü, kaçıncı gün ve hava.</summary>
        private static RectTransform Leaf(Transform board, ShopGame g, int day)
        {
            var paper = UIKit.MakeArt(board, "Shop/takvim_yaprak", "Leaf");
            paper.raycastTarget = false;
            var leaf = paper.rectTransform;
            UIKit.PlaceTL(leaf, 47f, 134f, LeafWidth, LeafHeight);
            var ink = DayEvents.WeekdayIndex(day) == 6 ? Red : Navy; // pazar kırmızı

            var bar = UIKit.MakeImage(leaf, null, ink, "Month");
            bar.raycastTarget = false;
            UIKit.PlaceTL(bar.rectTransform, 14f, 18f, LeafWidth - 28f, 38f);
            UIKit.Stretch(UIKit.MakeBold(bar.transform, Spaced(UIKit.UpperTr(Calendar.MonthName(day))), 26, Theme.Hex(0xFDF6E4), TextAnchor.MiddleCenter).rectTransform);

            var num = Digits(leaf, Calendar.DateOf(day), 110f, ink);
            UIKit.Set(num, new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(LeafWidth / 2f, -66f), num.sizeDelta);

            At(UIKit.MakeBold(leaf, "GÜN", 22, Faint, TextAnchor.MiddleCenter), 14f, 76f, 104f, 28f);
            Fit(At(UIKit.MakeBold(leaf, day.ToString(), 46, Brown, TextAnchor.MiddleCenter), 14f, 102f, 104f, 54f), 100f, 26);
            var w = g.WeatherOn(day);
            var icon = UIKit.MakeIcon(leaf, Calendar.WeatherIcon(w), 62f, SkyColor(w));
            icon.raycastTarget = false;
            UIKit.PlaceTL(icon.rectTransform, LeafWidth - 97f, 72f, 62f, 62f);
            Fit(At(UIKit.MakeBold(leaf, Calendar.WeatherName(w), 22, Faint, TextAnchor.MiddleCenter), LeafWidth - 120f, 134f, 108f, 28f), 106f, 17);

            var name = At(UIKit.MakeBold(leaf, UIKit.UpperTr(DayEvents.WeekdayName(day)), 29, ink, TextAnchor.MiddleCenter), 60f, 182f, LeafWidth - 120f, 36f);
            float half = name.preferredWidth / 2f + 14f;
            foreach (float x in new[] { Side, LeafWidth / 2f + half })
            {
                var line = UIKit.MakeImage(leaf, null, ink, "Line");
                line.raycastTarget = false;
                UIKit.PlaceTL(line.rectTransform, x, 199f, LeafWidth / 2f - half - Side, 3f);
            }
            return leaf;
        }

        /// <summary>Bugünün olayları: bir tane ise resmi ve açıklamasıyla, birkaç tane ise ötekiler altta satır satır.</summary>
        private static void Events(RectTransform leaf, GameUI ui, List<DayItem> items)
        {
            var main = items[0];
            bool alone = items.Count == 1;
            float y = 224f, photo = alone ? 166f : items.Count == 2 ? 178f : 122f;
            Photo(leaf, main.Art, Side, y, LeafWidth - 2f * Side, photo, 10f);
            y += photo + 5f;
            var title = At(UIKit.MakeBold(leaf, main.Title, 35, main.Tone == DayTone.Plain ? Navy : ToneColor(main.Tone), TextAnchor.MiddleCenter), 12f, y, LeafWidth - 24f, 44f);
            title.font = UIKit.Serif;
            Fit(title, LeafWidth - 30f, 22);
            y += 46f;
            if (alone)
            {
                float room = LeafHeight - y - (main.Effect.Length > 0 ? 58f : 16f);
                Body(leaf, main.Body, y, room, 28, 20);
                if (main.Effect.Length > 0) Pill(leaf, main, LeafHeight - 50f, 36f);
                return;
            }
            if (main.Effect.Length > 0) Pill(leaf, main, y, 36f);
            else Body(leaf, main.Body, y - 4f, 48f, 21, 19);
            y += 42f;
            At(UIKit.MakeBold(leaf, "AYRICA", 19, Faint, TextAnchor.MiddleCenter), LeafWidth / 2f - 60f, y, 120f, 24f);
            foreach (float x in new[] { Side, LeafWidth / 2f + 58f })
            {
                var line = UIKit.MakeImage(leaf, null, Theme.Hex(0xCDBB92), "Line");
                line.raycastTarget = false;
                UIKit.PlaceTL(line.rectTransform, x, y + 11f, LeafWidth / 2f - 58f - Side, 2f);
            }
            y += 27f;
            int rest = items.Count - 1;
            for (int i = 0; i < Mathf.Min(rest, MaxRows); i++)
                Row(leaf, ui, items, i + 1, y + i * 62f, rest > MaxRows && i == MaxRows - 1 ? rest - i : 1);
        }

        /// <summary>"Ayrıca" satırı. count &gt; 1 ise sığmayan olaylar tek satırda toplanır.</summary>
        private static void Row(RectTransform leaf, GameUI ui, List<DayItem> items, int index, float y, int count)
        {
            const float width = LeafWidth - 28f, height = 57f, left = 116f;
            var item = items[index];
            var row = UIKit.MakePanel(leaf, Theme.Hex(0xEFE3C6), 9f, "Row");
            UIKit.PlaceTL(row.rectTransform, 14f, y, width, height);
            UIKit.AddButton(row, () => Open(ui, index));
            Photo(row.rectTransform, item.Art, 13f, 5f, 94f, 47f, 6f);
            var tone = UIKit.MakePanel(row.transform, count > 1 ? Slate : ToneColor(item.Tone), 3f, "Tone");
            tone.raycastTarget = false;
            UIKit.PlaceTL(tone.rectTransform, 0f, 0f, 6f, height);
            string title = item.Title, sub = item.Effect.Length > 0 ? item.Effect : "okumak için dokun";
            if (count > 1)
            {
                title = count + " olay daha";
                var names = new List<string>();
                for (int i = index; i < items.Count; i++) names.Add(items[i].Title);
                sub = Shorten(string.Join(", ", names), 30);
            }
            Fit(At(UIKit.MakeBold(row.transform, title, 25, Navy, TextAnchor.MiddleLeft), left, 3f, width - left - 8f, 28f), width - left - 8f, 19);
            Fit(At(UIKit.MakeBold(row.transform, sub, 21, count > 1 ? Faint : ToneColor(item.Tone), TextAnchor.MiddleLeft), left, 29f, width - left - 8f, 25f), width - left - 8f, 17);
        }

        private static string Shorten(string text, int length) => text.Length <= length ? text : text.Substring(0, length - 1).TrimEnd(' ', ',') + "…";

        private static void Pill(RectTransform leaf, DayItem item, float y, float height)
        {
            var pill = UIKit.MakePanel(leaf, ToneColor(item.Tone), height / 2f, "Effect");
            pill.raycastTarget = false;
            var label = UIKit.MakeBold(pill.transform, item.Effect, 24, Color.white, TextAnchor.MiddleCenter);
            Fit(label, LeafWidth - 80f, 18);
            float width = label.preferredWidth + 40f;
            UIKit.PlaceTL(pill.rectTransform, (LeafWidth - width) / 2f, y, width, height);
            UIKit.Stretch(label.rectTransform);
        }

        /// <summary>Kâğıda sığana kadar küçülen açıklama; en küçükte de sığmazsa "…" ile biter (tamamı dokununca açılır).</summary>
        private static void Body(RectTransform leaf, string text, float y, float height, int size, int smallest)
        {
            const float width = LeafWidth - 44f;
            var label = UIKit.MakeLabel(leaf, text, size, Theme.Hex(0x3B2C20), TextAnchor.MiddleCenter);
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.PlaceTL(label.rectTransform, 22f, y, width, height);
            while (label.fontSize > smallest && label.preferredHeight > height) label.fontSize--;
            while (label.preferredHeight > height && text.Length > 20)
            {
                int cut = text.LastIndexOf(' ', text.Length - 2);
                if (cut < 20) break;
                text = text.Substring(0, cut);
                label.text = text.TrimEnd(' ', ',', '.', ':', ';', '!') + "…";
            }
        }

        private static RectTransform Photo(RectTransform parent, string art, float x, float y, float width, float height, float radius)
        {
            var rim = UIKit.MakePanel(parent, Brown, radius + 1f, "Photo");
            rim.raycastTarget = false;
            UIKit.PlaceTL(rim.rectTransform, x, y, width, height);
            float line = radius > 7f ? 3f : 2f;
            var hole = UIKit.MakePanel(rim.transform, Color.white, radius - 1f, "Hole");
            hole.raycastTarget = false;
            UIKit.Stretch(hole.rectTransform, line, line, line, line);
            hole.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var img = UIKit.MakeArt(hole.transform, "Calendar/" + art, "Art");
            img.raycastTarget = false;
            img.rectTransform.pivot = new Vector2(0.5f, art == "hirsiz" ? 0.85f : 0.35f); // yassı çerçevede üstten kırpılır (hırsızın yüzü kesilmesin)
            var fit = img.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = PhotoAspect;
            return rim.rectTransform;
        }

        /// <summary>Takvimin büyük rakamları (yazı tipinin rakamları satırın altına sarktığı için çizim).</summary>
        private static RectTransform Digits(Transform parent, int number, float height, Color color)
        {
            const float cellWidth = 120f, cellHeight = 124f;
            float k = height / cellHeight, x = 0f;
            var box = UIKit.MakeRect("Digits", parent);
            foreach (char ch in number.ToString())
            {
                int d = ch - '0';
                var img = UIKit.MakeImage(box, Art.Cell("Shop/takvim_rakam", d, 10), color, "Digit");
                img.raycastTarget = false;
                UIKit.PlaceTL(img.rectTransform, x - (cellWidth - DigitWidth[d]) / 2f * k, 0f, cellWidth * k, height);
                x += DigitWidth[d] * k;
            }
            box.sizeDelta = new Vector2(x, height);
            return box;
        }

        private static string Spaced(string text) => string.Join(" ", text.ToCharArray());

        private static Color SkyColor(Weather w)
        {
            switch (w)
            {
                case Weather.Gunesli: return Theme.Hex(0xE9A92E);
                case Weather.Yagmurlu: return Theme.Hex(0x5F86A8);
                case Weather.Karli: return Theme.Hex(0x7FA9C4);
                default: return Theme.Hex(0x93A5B5);
            }
        }

        private static Text At(Text label, float x, float y, float width, float height)
        {
            label.raycastTarget = false;
            UIKit.PlaceTL(label.rectTransform, x, y, width, height);
            return label;
        }

        /// <summary>Tek satırlık yazıyı enine sığana kadar küçültür.</summary>
        private static Text Fit(Text label, float width, int smallest)
        {
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            while (label.fontSize > smallest && label.preferredWidth > width) label.fontSize--;
            return label;
        }

        // ------------------------------------------------------------------
        //  Kopan yaprak
        // ------------------------------------------------------------------

        private static string _tornKey;
        private static float _tornAt;

        /// <summary>Günün ilk görünüşünde dünkü yaprak kopup düşer (ekran o sırada yeniden kurulsa da kaldığı yerden).</summary>
        private static void TearYesterday(Transform board, ShopGame g)
        {
            string key = g.State.seed + "/" + g.State.day;
            bool fresh = _tornKey != key;
            if (fresh)
            {
                _tornKey = key;
                _tornAt = Time.unscaledTime;
            }
            float age = Time.unscaledTime - _tornAt;
            if (age >= LeafFall.Length) return;
            int day = g.State.day - 1;
            var leaf = Leaf(board, g, day);
            Photo(leaf, Calendar.SceneOf(day, g.WeatherOn(day)), Side, 224f, LeafWidth - 2f * Side, 186f, 10f);
            var last = g.State.lastReport;
            if (last != null && last.day == day)
            {
                long change = last.moneyEnd - last.moneyStart;
                At(UIKit.MakeBold(leaf, "O gün kasa", 25, Faint, TextAnchor.MiddleCenter), 20f, 436f, LeafWidth - 40f, 34f);
                Fit(At(UIKit.MakeBold(leaf, Money.FormatSigned(change), 44, change < 0 ? Red : Green, TextAnchor.MiddleCenter), 20f, 470f, LeafWidth - 40f, 60f), LeafWidth - 50f, 24);
            }
            LeafFall.Play(leaf, age);
        }

        // ------------------------------------------------------------------
        //  Açıklama penceresi
        // ------------------------------------------------------------------

        /// <summary>Günün olayları: seçilen büyük resmi ve bütün açıklamasıyla, ötekiler altında; dokununca yer değişir.</summary>
        public static void Open(GameUI ui, int selected)
        {
            var g = ui.Game;
            var items = DayPages.For(g);
            var item = items[Mathf.Clamp(selected, 0, items.Count - 1)];
            var modal = Modal.Open(ui.OverlayLayer, Calendar.LongDate(g.State.day));

            var photo = UIKit.MakeRect("PhotoBox", modal.Body);
            float tall = items.Count > 6 ? 290f : 400f; // kalabalık günde pencere kısa ekrana da sığsın
            UIKit.FixedSize(photo.gameObject, 848f, tall);
            UIKit.Stretch(Photo(photo, item.Art, 0f, 0f, 848f, tall, 24f));
            var title = UIKit.MakeBold(modal.Body, item.Title, 50, Theme.TextWarm, TextAnchor.MiddleCenter);
            title.font = UIKit.Serif;
            if (item.Effect.Length > 0) UIKit.MakeTag(UIKit.MakeRow(modal.Body, 0f, false, TextAnchor.MiddleCenter), item.Effect, ToneColor(item.Tone), Color.white, 30, 54f);
            UIKit.MakeLabel(modal.Body, item.Body, 34, Theme.TextSoft, TextAnchor.MiddleCenter);

            if (items.Count > 1)
            {
                UIKit.MakeBold(modal.Body, items.Count == 2 ? "Bugün ayrıca" : "Bugün ayrıca " + (items.Count - 1) + " olay", 28, Theme.Gold, TextAnchor.MiddleCenter);
                foreach (var other in items)
                {
                    if (other == item) continue;
                    int index = items.IndexOf(other);
                    float height = items.Count > 6 ? 80f : items.Count > 5 ? 92f : 108f;
                    var row = UIKit.MakePanel(modal.Body, Theme.PanelLight, 20f, "Other");
                    UIKit.FixedSize(row.gameObject, 848f, height);
                    UIKit.AddButton(row, () =>
                    {
                        modal.Close();
                        Open(ui, index);
                    });
                    float pw = (height - 20f) * PhotoAspect, left = pw + 32f;
                    Photo(row.rectTransform, other.Art, 10f, 10f, pw, height - 20f, 12f);
                    Fit(At(UIKit.MakeBold(row.transform, other.Title, 34, Theme.Text, TextAnchor.MiddleLeft), left, 10f, 848f - left - 70f, height / 2f - 8f), 848f - left - 70f, 24);
                    string sub = other.Effect.Length > 0 ? other.Effect : "okumak için dokun";
                    var color = other.Tone == DayTone.Good ? Theme.PositiveText : other.Tone == DayTone.Bad ? Theme.NegativeText : Theme.TextSoft;
                    Fit(At(UIKit.MakeBold(row.transform, sub, 27, color, TextAnchor.MiddleLeft), left, height / 2f + 2f, 848f - left - 70f, height / 2f - 12f), 848f - left - 70f, 20);
                }
            }

            UIKit.MakeSpacer(modal.Body, 4f);
            string label, icon;
            var place = PlaceOf(item.Go, out label, out icon);
            var buttons = UIKit.MakeRow(modal.Body, 20f, true);
            UIKit.EqualWidth(UIKit.MakeButton(buttons, "TAMAM", place == null ? ButtonStyle.Gold : ButtonStyle.Dark, modal.Close, "check", 112f, 40));
            if (place == null) return;
            UIKit.EqualWidth(UIKit.MakeButton(buttons, label, ButtonStyle.Gold, () =>
            {
                modal.Close();
                ui.GoTo(place.Value);
            }, icon, 112f, 40));
        }

        private static GameUI.Place? PlaceOf(DayGo go, out string label, out string icon)
        {
            switch (go)
            {
                case DayGo.Fair: label = "FUARA GİT"; icon = "tent"; return GameUI.Place.Fair;
                case DayGo.Flea: label = "PAZARA GİT"; icon = "search"; return GameUI.Place.Flea;
                case DayGo.Hall: label = "SALONA GİT"; icon = "gavel"; return GameUI.Place.AuctionHall;
                case DayGo.Contest: label = "KUPAYA GİT"; icon = "trophy"; return GameUI.Place.Contest;
                case DayGo.Show: label = "STÜDYOYA GİT"; icon = "play"; return GameUI.Place.Show;
                case DayGo.Brand: label = "STÜDYOYA GİT"; icon = "play"; return GameUI.Place.Brand;
                case DayGo.Cabinet: label = "VİTRİNE GİT"; icon = "cabinet"; return GameUI.Place.Cabinet;
                default: label = icon = null; return null;
            }
        }
    }

    /// <summary>Takvimden kopan yaprak: sağ üstünden yırtılır, sallanarak tezgâhın arkasına düşer.</summary>
    public sealed class LeafFall : MonoBehaviour
    {
        private const float Wait = 0.45f, Tear = 0.4f, Fall = 1.15f;
        public const float Length = Wait + Tear + Fall;

        private RectTransform _rt;
        private CanvasGroup _group;
        private Vector2 _home;
        private float _time;

        public static void Play(RectTransform leaf, float age)
        {
            var f = leaf.gameObject.AddComponent<LeafFall>();
            f._rt = leaf;
            f._home = leaf.anchoredPosition;
            f._time = age;
            f._group = leaf.gameObject.AddComponent<CanvasGroup>();
            f._group.blocksRaycasts = false;
            f.Apply();
        }

        private void Update()
        {
            float before = _time;
            _time += Time.unscaledDeltaTime;
            if (before < Wait && _time >= Wait) Sfx.Play(Sfx.Kind.Paper, 0.8f);
            if (_time >= Length)
            {
                Destroy(gameObject);
                return;
            }
            Apply();
        }

        private void Apply()
        {
            float tear = Mathf.Clamp01((_time - Wait) / Tear), fall = Mathf.Clamp01((_time - Wait - Tear) / Fall);
            float angle = -11f * tear * tear + Mathf.Sin(fall * 7f) * 9f - 16f * fall;
            _rt.localRotation = Quaternion.Euler(0f, 0f, angle);
            _rt.anchoredPosition = _home + new Vector2(-170f * fall + 26f * Mathf.Sin(fall * 6f), -10f * tear - 1050f * fall * fall);
            _group.alpha = Mathf.Clamp01((1f - fall) / 0.25f);
        }
    }
}
