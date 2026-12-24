using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    // Sarı Site ilanlarının ortak parçaları: fotoğraflı liste kartı, ilan sayfası, etiketler, yuvarlak yüzler.
    // Dört sekme de bunları kullanır: PhoneScreen.SariSite.cs (mülklerim), .Estate.cs (emlak), .Staff.cs (eleman), .Cars.cs (vasıta).
    public sealed partial class PhoneScreen
    {
        private const int AdSide = 24; // listelerin iki yanındaki boşluk

        private static readonly Color AdInner = Theme.Hex(0x322C3A);
        private static readonly Color AdGreen = Theme.Hex(0x3FA563);
        private static readonly Color AdRed = Theme.Hex(0xC8423A);

        private string _openAd;        // sayfası açık olan ilan (null: liste). Dükkân ve emlakta semt, vasıtada araç kimliği, elemanda numara
        private int _adPhoto;          // ilanda gösterilen fotoğraf (0'dan başlar)
        private float _listScroll;     // ilandan dönünce listede kalınan yer
        private bool _restoreList;

        private void OpenAd(ScreenHost host, string id)
        {
            _listScroll = host.Scroll != null ? host.Scroll.content.anchoredPosition.y : 0f;
            _openAd = id;
            // Kendi dükkânın akşamsa akşam fotoğrafıyla açılır
            _adPhoto = _siteTab == SiteTab.Shops && Cars.Get(id) == null && Game.Phase == DayPhase.Evening ? 1 : 0;
            Ui.RefreshNow();
        }

        private void BackToList()
        {
            CloseAd();
            _restoreList = true;
            Ui.RefreshNow();
        }

        private void CloseAd()
        {
            _openAd = null;
            _adPhoto = 0;
            _restoreList = false;
        }

        /// <summary>Sarı Site'nin başka bir sekmesine geçer; ad verilirse o ilanın sayfası açılır.</summary>
        private void GoToSiteTab(SiteTab tab, string ad = null)
        {
            CloseAd();
            _siteTab = tab;
            _openAd = ad;
            _listScroll = 0f;
            Ui.RefreshNow();
        }

        public override void AfterLayout(ScreenHost host)
        {
            ChatScroll(host);
            TrimNotifications();
            RevealDay(host);
            if (!_restoreList) return;
            _restoreList = false;
            if (_app != App.SariSite || host.Scroll == null) return;
            var list = host.Scroll.content;
            float max = Mathf.Max(0f, list.rect.height - host.Scroll.viewport.rect.height);
            list.anchoredPosition = new Vector2(0f, Mathf.Clamp(_listScroll, 0f, max));
        }

        // ------------------------------------------------------------------
        //  Liste kartı

        /// <summary>Üstünde kenardan kenara fotoğraf olan kart; her yeri ilanı açar. Dönen sütun fotoğrafın altıdır.</summary>
        private RectTransform AdCard(ScreenHost host, Transform parent, string id, float photoHeight, out RectTransform photo, int pad = 26)
        {
            Image card;
            var body = PhotoCard(parent, photoHeight, out photo, out card, pad);
            UIKit.AddButton(card, () => OpenAd(host, id));
            return body;
        }

        /// <summary>Üstünde kenardan kenara fotoğraf olan kart. Dönen sütun fotoğrafın altıdır.</summary>
        private static RectTransform PhotoCard(Transform parent, float photoHeight, out RectTransform photo, out Image card, int pad = 26)
        {
            card = UIKit.MakePanel(parent, CardDark, Theme.CardRadius, "Listing");
            card.gameObject.AddComponent<Mask>().showMaskGraphic = true; // fotoğrafın üst köşeleri kartla birlikte yuvarlanır
            UIKit.VStack(card.gameObject, 0f);
            photo = PhotoFrame(card.transform, photoHeight);
            var body = UIKit.MakeColumn(card.transform, 14f);
            body.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(pad, pad, 18, 22);
            return body;
        }

        /// <summary>Kartın başlığı: kalın ad, altında küçük satır, sağda "ilanı aç" oku.</summary>
        private static void AdTitle(RectTransform body, string title, string sub, Color subColor, int subSize = 26)
        {
            var row = UIKit.MakeRow(body, 14f);
            var col = UIKit.MakeColumn(row, 2f);
            UIKit.MakeBold(col, title, 34, Theme.Text).horizontalOverflow = HorizontalWrapMode.Wrap;
            var label = UIKit.MakeLabel(col, sub, subSize, subColor, TextAnchor.MiddleLeft, subSize > 28 ? FontStyle.Bold : FontStyle.Normal);
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            var go = UIKit.MakeIcon(row, "arrowleft", 38f, Theme.TextMuted);
            go.rectTransform.localScale = new Vector3(-1f, 1f, 1f); // sağa bakan ok
        }

        /// <summary>Fotoğrafın köşesindeki etiket: SAHİBİNDEN, AÇIK, KAPALI...</summary>
        private static void AdTag(RectTransform photo, string text, Color back, Color ink, string icon, bool right = false)
        {
            var bg = UIKit.MakePanel(photo, back, 14f, "Tag");
            var h = UIKit.HStack(bg.gameObject, 10f, 0, TextAnchor.MiddleCenter);
            h.padding = new RectOffset(16, 16, 0, 0);
            h.childControlHeight = false;
            UIKit.MakeIcon(bg.transform, icon, 28f, ink);
            var label = UIKit.MakeBold(bg.transform, text, 24, ink, TextAnchor.MiddleCenter);
            UIKit.FitTextHeight(label, 24);
            UIKit.FitContent(bg.gameObject, true, false);
            var corner = new Vector2(right ? 1f : 0f, 1f);
            UIKit.Set(bg.rectTransform, corner, corner, new Vector2(right ? -16f : 16f, -16f), new Vector2(0f, 48f));
        }

        /// <summary>Yan yana iki koyu kutu: küçük açıklama, altında kalın değer.</summary>
        private static void AdPair(RectTransform body, string a, string aValue, Color aColor, string b, string bValue, Color bColor)
        {
            var row = UIKit.MakeRow(body, 14f, true);
            AdBox(row, a, aValue, aColor);
            AdBox(row, b, bValue, bColor);
        }

        private static void AdBox(RectTransform row, string label, string value, Color color)
        {
            var box = UIKit.MakePanel(row, AdInner, 18f, "Box");
            UIKit.VStack(box.gameObject, 2f, 0, TextAnchor.MiddleLeft).padding = new RectOffset(20, 20, 12, 12);
            UIKit.EqualWidth(box);
            UIKit.MakeLabel(box.transform, label, 23, Theme.TextMuted);
            UIKit.MakeBold(box.transform, value, 30, color);
        }

        /// <summary>Kartın içindeki renkli uyarı şeridi (tezgâhtar yok, ev sahibi zam istiyor...).</summary>
        private static void AdStrip(RectTransform body, string text, Color back, string icon)
        {
            var strip = UIKit.MakePanel(body, back, 18f, "Strip");
            var h = UIKit.HStack(strip.gameObject, 16f);
            h.padding = new RectOffset(20, 20, 14, 14);
            UIKit.MakeIcon(strip.transform, icon, 38f, Color.white);
            var label = UIKit.MakeBold(strip.transform, text, 25, Color.white);
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.SetLayout(label.gameObject, flexibleWidth: 1f);
        }

        /// <summary>Listenin üstündeki kısa açıklama.</summary>
        private static void AdNote(RectTransform list, string text)
        {
            UIKit.MakeLabel(list, text, 24, Theme.TextMuted).horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        private static void AdHeading(RectTransform list, string text)
        {
            UIKit.MakeBold(list, text, 32, Theme.GoldLight);
        }

        // ------------------------------------------------------------------
        //  İlan sayfası

        /// <summary>İlan sayfasının iskeleti: sarı "geri" çubuğu ve altında kaydırılan boş sayfa.</summary>
        private RectTransform AdPage(ScreenHost host, RectTransform area, string back, string note)
        {
            var bar = UIKit.MakeImage(area, null, SiteYellow, "ListingBar");
            UIKit.DockTop(bar.rectTransform, 92f);
            UIKit.AddButton(bar, BackToList);
            var arrow = UIKit.MakeIcon(bar.transform, "arrowleft", 40f, SiteInk);
            UIKit.Set(arrow.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(28f, 0f), new Vector2(40f, 40f));
            var title = UIKit.MakeBold(bar.transform, back, 34, SiteInk);
            UIKit.Stretch(title.rectTransform, 84f, 320f, 0f, 0f);
            var no = UIKit.MakeLabel(bar.transform, note, 24, SiteInk, TextAnchor.MiddleRight);
            UIKit.Stretch(no.rectTransform, 400f, 28f, 0f, 0f);

            var listArea = UIKit.MakeRect("ListArea", area);
            UIKit.Stretch(listArea, 0f, 0f, 92f, 0f);
            return host.MakeScrollIn(listArea, 0f, 40f, 18f, 0);
        }

        /// <summary>Fotoğrafların altında bilgi kartlarının dizildiği sütun.</summary>
        private static RectTransform AdBody(RectTransform list)
        {
            var body = UIKit.MakeColumn(list, 18f);
            body.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(AdSide, AdSide, 0, 0);
            return body;
        }

        /// <summary>Yan yana üç küçük kutu: ikon, kalın değer, açıklama.</summary>
        private static RectTransform AdStats(RectTransform card)
        {
            return UIKit.MakeRow(card, 14f, true);
        }

        private static void AdStat(RectTransform row, string icon, string value, string caption, Color? color = null)
        {
            var box = UIKit.MakePanel(row, AdInner, 20f, "Stat");
            UIKit.VStack(box.gameObject, 2f, 0, TextAnchor.UpperCenter).padding = new RectOffset(8, 8, 16, 16);
            UIKit.EqualWidth(box);
            UIKit.MakeIcon(box.transform, icon, 40f, Theme.GoldLight);
            UIKit.MakeBold(box.transform, value, 28, color ?? Theme.Text, TextAnchor.MiddleCenter);
            UIKit.MakeLabel(box.transform, caption, 22, Theme.TextMuted, TextAnchor.MiddleCenter).horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        /// <summary>Her ilanın hep aynı kalan numarası.</summary>
        private static string ListingNo(string id)
        {
            int n = 0;
            foreach (char c in id) n = (n * 31 + c) % 9_000_000;
            return (1_000_000 + n).ToString();
        }

        // ------------------------------------------------------------------
        //  Fotoğraflar

        /// <summary>Telefon ekranının iç genişliği (fotoğraf kenardan kenara).</summary>
        private static float PhotoWidth(ScreenHost host)
        {
            float w = host.Root.rect.width;
            if (w < 100f) w = SafeAreaFitter.ReferenceWidth;
            return w - 2f * (SideMargin + Bezel);
        }

        /// <summary>Listedeki bir kartın (ve fotoğrafının) genişliği.</summary>
        private static float AdCardWidth(ScreenHost host) => PhotoWidth(host) - 2f * AdSide;

        /// <summary>Taşanı kesen fotoğraf çerçevesi.</summary>
        private static RectTransform PhotoFrame(Transform parent, float height)
        {
            var frame = UIKit.MakeRect("Photo", parent);
            UIKit.SetLayout(frame.gameObject, -1f, height, -1f, height, 1f, 0f);
            frame.gameObject.AddComponent<RectMask2D>();
            return frame;
        }

        /// <summary>Fotoğrafı çerçeveyi dolduracak şekilde oturtur. keep: kırpılırken korunan yer (0 alt, 0.5 orta, 1 üst).</summary>
        private static void CoverPhoto(Image img, float keep = 0.5f, float aspect = 4f / 3f)
        {
            img.raycastTarget = false;
            img.rectTransform.pivot = new Vector2(0.5f, keep); // AspectRatioFitter resmi pivotundan hizalar
            var fit = img.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = aspect;
        }

        /// <summary>Fotoğrafın sağ altındaki koyu "1 / 5" etiketi.</summary>
        private static Text PhotoCounter(RectTransform photo, string text)
        {
            var chip = UIKit.MakePanel(photo, new Color(0f, 0f, 0f, 0.62f), 14f, "Count");
            UIKit.Set(chip.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-16f, 16f), new Vector2(110f, 46f));
            var label = UIKit.MakeBold(chip.transform, text, 26, Color.white, TextAnchor.MiddleCenter);
            UIKit.Stretch(label.rectTransform);
            return label;
        }

        /// <summary>Beyaz çerçeveli yuvarlak yüz (çalışanlar, ev sahibi).</summary>
        private static RectTransform RoundFace(Transform parent, Customer who, float size, Color back, Expression mood = Expression.Happy)
        {
            var ring = UIKit.MakeCircle(parent, new Color(1f, 1f, 1f, 0.9f), "Face");
            UIKit.FixedSize(ring.gameObject, size, size);
            var disc = UIKit.MakeCircle(ring.transform, back, "Disc");
            UIKit.Stretch(disc.rectTransform, 4f, 4f, 4f, 4f);
            disc.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var art = (RectTransform)CustomerAvatar.Create(disc.transform, who, size * 1.32f, mood).transform;
            UIKit.Set(art, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, size * 0.07f), art.sizeDelta);
            return ring.rectTransform;
        }
    }
}
