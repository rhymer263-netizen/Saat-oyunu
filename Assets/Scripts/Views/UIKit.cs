using System;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// uGUI nesnelerini koddan kurmak için kısa yardımcılar (panel, yazı, buton, liste, kaydırma alanı...).
    /// Tüm ekranlar bu fonksiyonlarla çizilir; sahneye ya da prefab'a ihtiyaç yoktur.
    /// </summary>
    public static class UIKit
    {
        private const int UILayer = 5;
        private static Font _font;

        public static Font Font
        {
            get
            {
                if (_font == null)
                {
                    // Unity 2022.2+ : LegacyRuntime.ttf, daha eski sürümler: Arial.ttf
                    _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    if (_font == null) _font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                }
                return _font;
            }
        }

        // ------------------------------------------------------------------
        //  Temel nesneler
        // ------------------------------------------------------------------

        public static RectTransform MakeRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = UILayer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        /// <summary>Ebeveynini tamamen kaplar (kenar boşluklarıyla).</summary>
        public static void Stretch(RectTransform rt, float left = 0f, float right = 0f, float top = 0f, float bottom = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        /// <summary>Ebeveynin ortasına sabit boyutta yerleştirir (layout dışı çizimler için).</summary>
        public static void Place(RectTransform rt, float width, float height, float x = 0f, float y = 0f)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(width, height);
            rt.anchoredPosition = new Vector2(x, y);
        }

        /// <summary>Renkli, yuvarlak köşeli bir kutu. radius 0 ise köşeler keskin olur.</summary>
        public static Image MakePanel(Transform parent, Color color, float radius = Theme.CardRadius, string name = "Panel")
        {
            var rt = MakeRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            if (radius > 0f)
            {
                img.sprite = Sprites.Rounded;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = Sprites.RoundedRadius / radius;
            }
            return img;
        }

        public static Image MakeCircle(Transform parent, Color color, string name = "Circle")
        {
            var rt = MakeRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = Sprites.Circle;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static Text MakeLabel(Transform parent, string text, int size = Theme.FontBody, Color? color = null,
            TextAnchor align = TextAnchor.MiddleLeft, FontStyle style = FontStyle.Normal)
        {
            var rt = MakeRect("Text", parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = color ?? Theme.Text;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true;
            t.raycastTarget = false;
            t.lineSpacing = 1.05f;
            t.text = text;
            return t;
        }

        public static Button MakeButton(Transform parent, string label, Color background, Action onClick,
            int fontSize = Theme.FontBody, Color? textColor = null, float height = Theme.ButtonHeight, float radius = 30f)
        {
            var img = MakePanel(parent, background, radius, "Button");
            img.raycastTarget = true;

            var button = img.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
            colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.5f);
            colors.fadeDuration = 0.06f;
            button.colors = colors;
            if (onClick != null) button.onClick.AddListener(() => onClick());

            var text = MakeLabel(img.transform, label, fontSize, textColor ?? Theme.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(text.rectTransform, 18f, 18f, 6f, 6f);

            SetLayout(img.gameObject, minHeight: height, preferredHeight: height);
            return button;
        }

        // ------------------------------------------------------------------
        //  Yerleşim (layout)
        // ------------------------------------------------------------------

        public static LayoutElement SetLayout(GameObject go, float minWidth = -1f, float minHeight = -1f,
            float preferredWidth = -1f, float preferredHeight = -1f, float flexibleWidth = -1f, float flexibleHeight = -1f)
        {
            // Dikkat: Unity nesnelerinde "??" kullanılmaz (sahte null), bu yüzden açık kontrol.
            var le = go.GetComponent<LayoutElement>();
            if (le == null) le = go.AddComponent<LayoutElement>();
            if (minWidth >= 0f) le.minWidth = minWidth;
            if (minHeight >= 0f) le.minHeight = minHeight;
            if (preferredWidth >= 0f) le.preferredWidth = preferredWidth;
            if (preferredHeight >= 0f) le.preferredHeight = preferredHeight;
            if (flexibleWidth >= 0f) le.flexibleWidth = flexibleWidth;
            if (flexibleHeight >= 0f) le.flexibleHeight = flexibleHeight;
            return le;
        }

        /// <summary>Sabit boyut (hem min hem tercih edilen).</summary>
        public static void FixedSize(GameObject go, float width, float height)
        {
            SetLayout(go, minWidth: width, minHeight: height, preferredWidth: width, preferredHeight: height,
                flexibleWidth: 0f, flexibleHeight: 0f);
            var rt = go.transform as RectTransform;
            if (rt != null) rt.sizeDelta = new Vector2(width, height);
        }

        public static VerticalLayoutGroup VStack(GameObject go, float spacing = 16f, int padding = 0,
            TextAnchor align = TextAnchor.UpperLeft)
        {
            var v = go.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.padding = new RectOffset(padding, padding, padding, padding);
            v.childAlignment = align;
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            return v;
        }

        public static HorizontalLayoutGroup HStack(GameObject go, float spacing = 16f, int padding = 0,
            TextAnchor align = TextAnchor.MiddleLeft, bool expandWidth = false)
        {
            var h = go.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.padding = new RectOffset(padding, padding, padding, padding);
            h.childAlignment = align;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = expandWidth;
            h.childForceExpandHeight = false;
            return h;
        }

        /// <summary>Arka planlı, içindekileri alt alta dizen kart.</summary>
        public static RectTransform MakeCard(Transform parent, Color? color = null, int padding = Theme.CardPadding,
            float spacing = 18f)
        {
            var img = MakePanel(parent, color ?? Theme.Surface, Theme.CardRadius, "Card");
            VStack(img.gameObject, spacing, padding);
            return img.rectTransform;
        }

        /// <summary>Arka plansız yatay satır.</summary>
        public static RectTransform MakeRow(Transform parent, float spacing = 16f, bool expandWidth = false,
            TextAnchor align = TextAnchor.MiddleLeft)
        {
            var rt = MakeRect("Row", parent);
            HStack(rt.gameObject, spacing, 0, align, expandWidth);
            return rt;
        }

        /// <summary>Arka plansız dikey sütun.</summary>
        public static RectTransform MakeColumn(Transform parent, float spacing = 8f, float flexibleWidth = 1f)
        {
            var rt = MakeRect("Column", parent);
            VStack(rt.gameObject, spacing);
            SetLayout(rt.gameObject, flexibleWidth: flexibleWidth);
            return rt;
        }

        public static RectTransform MakeSpacer(Transform parent, float height = -1f, float flexibleWidth = -1f)
        {
            var rt = MakeRect("Spacer", parent);
            SetLayout(rt.gameObject, minHeight: height >= 0f ? height : -1f, preferredHeight: height,
                flexibleWidth: flexibleWidth);
            return rt;
        }

        /// <summary>Renkli küçük etiket (ör. saat sınıfı "Premium").</summary>
        public static RectTransform MakeChip(Transform parent, string text, Color background, Color? textColor = null,
            int fontSize = Theme.FontTiny)
        {
            var img = MakePanel(parent, background, 22f, "Chip");
            var h = HStack(img.gameObject, 0f, 0, TextAnchor.MiddleCenter);
            h.padding = new RectOffset(22, 22, 8, 8);
            var label = MakeLabel(img.transform, text, fontSize, textColor ?? Theme.OnAccent, TextAnchor.MiddleCenter, FontStyle.Bold);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            SetLayout(img.gameObject, flexibleWidth: 0f);
            return img.rectTransform;
        }

        /// <summary>Solda açıklama, sağda değer olan bilgi satırı.</summary>
        public static Text MakeInfoRow(Transform parent, string label, string value, Color? valueColor = null,
            int fontSize = Theme.FontBody)
        {
            var row = MakeRow(parent, 12f);
            var left = MakeLabel(row, label, fontSize, Theme.TextMuted);
            SetLayout(left.gameObject, flexibleWidth: 1f);
            var right = MakeLabel(row, value, fontSize, valueColor ?? Theme.Text, TextAnchor.MiddleRight, FontStyle.Bold);
            SetLayout(right.gameObject, flexibleWidth: 0f);
            return right;
        }

        public static Image MakeDivider(Transform parent)
        {
            var img = MakePanel(parent, new Color(1f, 1f, 1f, 0.08f), 0f, "Divider");
            SetLayout(img.gameObject, minHeight: 3f, preferredHeight: 3f);
            return img;
        }

        /// <summary>
        /// Dikey kaydırılabilir liste. Dönen "list" nesnesine eklenen her şey alt alta dizilir.
        /// </summary>
        public static ScrollRect MakeScroll(Transform parent, out RectTransform list, float spacing = Theme.Gap,
            int padding = 32)
        {
            var root = MakeRect("Scroll", parent);
            Stretch(root);

            var viewport = MakeRect("Viewport", root);
            Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();
            var hit = viewport.gameObject.AddComponent<Image>(); // boş alanlardan da sürüklenebilsin
            hit.color = new Color(0f, 0f, 0f, 0f);

            list = MakeRect("List", viewport);
            list.anchorMin = new Vector2(0f, 1f);
            list.anchorMax = new Vector2(1f, 1f);
            list.pivot = new Vector2(0.5f, 1f);
            list.anchoredPosition = Vector2.zero;
            list.sizeDelta = Vector2.zero;
            var v = VStack(list.gameObject, spacing, padding);
            v.padding = new RectOffset(padding, padding, padding, padding + 40);
            var fitter = list.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

            var scroll = root.gameObject.AddComponent<ScrollRect>();
            scroll.content = list;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 60f;
            scroll.inertia = true;
            return scroll;
        }

        /// <summary>
        /// Türkçe büyük harf: "Ekonomik" -> "EKONOMİK", "ılık" -> "ILIK".
        /// (Cihaz diline bağlı kalmamak için kültür nesnesi kullanılmaz.)
        /// </summary>
        public static string UpperTr(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            return text.Replace('i', 'İ').Replace('ı', 'I').ToUpperInvariant();
        }

        /// <summary>Bir nesnenin tüm çocuklarını siler (yeniden çizimden önce).</summary>
        public static void Clear(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.GetChild(i).gameObject;
                child.SetActive(false); // layout hesabına girmesin
                UnityEngine.Object.Destroy(child);
            }
        }
    }
}
