using System;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    public enum ButtonStyle
    {
        Gold = 0,
        Green = 1,
        Red = 2,
        Dark = 3,
        Blue = 4,
    }

    /// <summary>
    /// uGUI nesnelerini koddan kurmak için kısa yardımcılar (resim, yazı, buton, çip, kart, liste...).
    /// Tüm ekranlar bu fonksiyonlarla çizilir; sahneye ya da prefab'a ihtiyaç yoktur.
    ///
    /// Konumlandırma iki türlüdür:
    ///  - Sahne gibi ekranlarda (dükkân, vitrin, harita) mutlak konum: PlaceTL / PlaceBottom / DockBottom...
    ///  - Liste gibi ekranlarda (toptancı, geliştir) yerleşim grupları: VStack / HStack / MakeRow...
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

        private static Font _serif, _serifItalic;

        /// <summary>Bayi dergisinin çentikli başlık yazısı (Playfair Display, OFL lisanslı).</summary>
        public static Font Serif => _serif != null ? _serif : _serif = LoadFont("PlayfairDisplay-Black");

        /// <summary>Bayi dergisinin eğik spot yazısı.</summary>
        public static Font SerifItalic => _serifItalic != null ? _serifItalic : _serifItalic = LoadFont("PlayfairDisplay-BoldItalic");

        private static Font LoadFont(string name)
        {
            var font = Resources.Load<Font>("Fonts/" + name);
            return font != null ? font : Font;
        }

        // ------------------------------------------------------------------
        //  Temel nesneler ve konumlandırma
        // ------------------------------------------------------------------

        public static RectTransform MakeRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = UILayer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        /// <summary>
        /// Ortada, telefon genişliğinde (1080 - yan paylar) sütun; yüksekliği ebeveyni kadar. Geniş ekranda (tablet, Unity
        /// penceresi) mini oyunlar bütün ekrana yayılıp basıklaşmasın.
        /// </summary>
        public static void StretchColumn(RectTransform rt, float side = 0f, float top = 0f, float bottom = 0f)
        {
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(SafeAreaFitter.ReferenceWidth - side * 2f, -(top + bottom));
            rt.anchoredPosition = new Vector2(0f, (bottom - top) * 0.5f);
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

        /// <summary>Ebeveynin ortasına göre sabit boyutta yerleştirir.</summary>
        public static void Place(RectTransform rt, float width, float height, float x = 0f, float y = 0f)
        {
            Set(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(width, height));
        }

        /// <summary>Sol üst köşeye göre yerleştirir: x sağa, y aşağı doğru (tasarım taslağındaki gibi).</summary>
        public static void PlaceTL(RectTransform rt, float x, float y, float width, float height)
        {
            Set(rt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -y), new Vector2(width, height));
        }

        /// <summary>
        /// Ebeveynin alt ortasına göre yerleştirir: x ortadan sağa, y alttan yukarı.
        /// pivot: nesnenin hangi noktası bu konuma gelir (varsayılan: alt orta).
        /// </summary>
        public static void PlaceBottom(RectTransform rt, float x, float y, float width, float height, Vector2? pivot = null)
        {
            Set(rt, new Vector2(0.5f, 0f), pivot ?? new Vector2(0.5f, 0f), new Vector2(x, y), new Vector2(width, height));
        }

        /// <summary>Ebeveynin üst ortasına göre yerleştirir: x ortadan sağa, y üstten aşağı.</summary>
        public static void PlaceTop(RectTransform rt, float x, float y, float width, float height, Vector2? pivot = null)
        {
            Set(rt, new Vector2(0.5f, 1f), pivot ?? new Vector2(0.5f, 1f), new Vector2(x, -y), new Vector2(width, height));
        }

        /// <summary>Tam genişlikte, alta yapışık şerit (y: alttan boşluk).</summary>
        public static void DockBottom(RectTransform rt, float height, float y = 0f)
        {
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(0f, height);
            rt.anchoredPosition = new Vector2(0f, y);
        }

        /// <summary>Tam genişlikte, üste yapışık şerit (y: üstten boşluk).</summary>
        public static void DockTop(RectTransform rt, float height, float y = 0f)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(0f, height);
            rt.anchoredPosition = new Vector2(0f, -y);
        }

        public static void Set(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.sizeDelta = size;
            rt.anchoredPosition = position;
        }

        // ------------------------------------------------------------------
        //  Resimler
        // ------------------------------------------------------------------

        public static Image MakeImage(Transform parent, Sprite sprite, Color color, string name = "Image")
        {
            var rt = MakeRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>Assets/Resources/Art altındaki bir çizim. Bulunamazsa görünmez kalır.</summary>
        public static Image MakeArt(Transform parent, string path, string name = null)
        {
            var sprite = Art.Get(path);
            var img = MakeImage(parent, sprite, Color.white, name ?? path);
            if (sprite == null) img.enabled = false;
            return img;
        }

        /// <summary>Renkli, yuvarlak köşeli bir kutu. radius 0 ise köşeler keskin olur.</summary>
        public static Image MakePanel(Transform parent, Color color, float radius = Theme.CardRadius, string name = "Panel")
        {
            var img = MakeImage(parent, null, color, name);
            if (radius > 0f)
            {
                img.sprite = Sprites.Rounded;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = Sprites.RoundedRadius / radius;
            }
            return img;
        }

        /// <summary>Ebeveyni saran yuvarlak köşeli çerçeve (yerleşime katılmaz). thick: üç kat kalın çizgi.</summary>
        public static Image MakeOutline(Transform parent, Color color, float radius, string name = "Border", bool thick = false)
        {
            var img = MakeImage(parent, thick ? Sprites.OutlineThick : Sprites.Outline, color, name);
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = Sprites.RoundedRadius / Mathf.Max(1f, radius);
            Stretch(img.rectTransform);
            IgnoreLayout(img.gameObject);
            return img;
        }

        public static Image MakeCircle(Transform parent, Color color, string name = "Circle")
        {
            return MakeImage(parent, Sprites.Circle, color, name);
        }

        /// <summary>Kare ikon (Assets/Resources/Art/Icons). color verilmezse ikonun kendi rengi (beyaz ya da renkli).</summary>
        public static Image MakeIcon(Transform parent, string icon, float size, Color? color = null)
        {
            var sprite = Art.Icon(icon);
            var img = MakeImage(parent, sprite, color ?? Color.white, "Icon");
            img.preserveAspect = true;
            if (sprite == null) img.enabled = false;
            FixedSize(img.gameObject, size, size);
            return img;
        }

        /// <summary>Alttan yukarı (ya da üstten aşağı) koyulaşan geçiş katmanı; ebeveynini kaplar.</summary>
        public static Image MakeShadeOverlay(Transform parent, Color color, bool darkAtBottom = true)
        {
            var img = MakeImage(parent, darkAtBottom ? Sprites.FadeBottom : Sprites.FadeTop, color, "Shade");
            Stretch(img.rectTransform);
            IgnoreLayout(img.gameObject);
            return img;
        }

        // ------------------------------------------------------------------
        //  Yazılar
        // ------------------------------------------------------------------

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

        /// <summary>Kalın, tek satır ve taşabilen yazı (çipler, rakamlar).</summary>
        /// <summary>Yazı kutusu (dokununca telefonun klavyesi açılır). placeholder: boşken soluk yazı.</summary>
        public static InputField MakeInput(Transform parent, string value, string placeholder, int maxLength, float height = 110f)
        {
            var bg = MakePanel(parent, Theme.Well, 24f, "Input");
            bg.raycastTarget = true;
            SetLayout(bg.gameObject, -1f, height, 1f, -1f);
            MakeOutline(bg.transform, Theme.Gold, 24f);
            var holder = MakeLabel(bg.transform, placeholder, 38, Theme.TextMuted, TextAnchor.MiddleLeft, FontStyle.Italic);
            Stretch(holder.rectTransform, 30f, 30f, 8f, 8f);
            var text = MakeLabel(bg.transform, "", 40, Theme.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
            text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            Stretch(text.rectTransform, 30f, 30f, 8f, 8f);
            var input = bg.gameObject.AddComponent<InputField>();
            input.targetGraphic = bg;
            input.textComponent = text;
            input.placeholder = holder;
            input.characterLimit = maxLength;
            input.lineType = InputField.LineType.SingleLine;
            input.contentType = InputField.ContentType.Standard;
            input.caretWidth = 4;
            input.customCaretColor = true;
            input.caretColor = Theme.Gold;
            input.selectionColor = Theme.WithAlpha(Theme.Gold, 0.35f);
            input.text = value ?? "";
            return input;
        }

        public static Text MakeBold(Transform parent, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var t = MakeLabel(parent, text, size, color, align, FontStyle.Bold);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            return t;
        }

        /// <summary>Yazıya ya da resme alt gölge ekler (CSS'teki text-shadow: 0 3px 0 gibi).</summary>
        public static Shadow AddShadow(Graphic graphic, Color? color = null, float distance = 3f)
        {
            var shadow = graphic.gameObject.AddComponent<Shadow>();
            shadow.effectColor = color ?? new Color(0f, 0f, 0f, 0.45f);
            shadow.effectDistance = new Vector2(0f, -distance);
            return shadow;
        }

        /// <summary>"68.000 TL": rakamlar büyük, "TL" küçük ve soluk (zengin metin).</summary>
        public static string BigMoney(long value, int unitSize, Color unitColor)
        {
            return Core.Money.Digits(value) + " <size=" + unitSize + "><color=#" + Theme.ToHtml(unitColor) + ">TL</color></size>";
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

        /// <summary>Yerleşim grubunun bu nesneyi görmezden gelmesini sağlar (arka plan katmanları için).</summary>
        public static void IgnoreLayout(GameObject go)
        {
            var le = go.GetComponent<LayoutElement>();
            if (le == null) le = go.AddComponent<LayoutElement>();
            le.ignoreLayout = true;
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

        /// <summary>İçeriğe göre boyutlanır (mutlak konumlu nesnelerde; yerleşim grubu içinde kullanma).</summary>
        public static ContentSizeFitter FitContent(GameObject go, bool horizontal, bool vertical)
        {
            var fitter = go.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = horizontal ? ContentSizeFitter.FitMode.PreferredSize : ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = vertical ? ContentSizeFitter.FitMode.PreferredSize : ContentSizeFitter.FitMode.Unconstrained;
            return fitter;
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
        public static RectTransform MakeColumn(Transform parent, float spacing = 8f, float flexibleWidth = 1f,
            TextAnchor align = TextAnchor.MiddleLeft)
        {
            var rt = MakeRect("Column", parent);
            VStack(rt.gameObject, spacing, 0, align);
            SetLayout(rt.gameObject, flexibleWidth: flexibleWidth);
            return rt;
        }

        /// <summary>Yatay satırdaki kardeşleriyle eşit genişlikte olsun (içeriğinin genişliğine bakmadan).</summary>
        public static void EqualWidth(Component item)
        {
            SetLayout(item.gameObject, preferredWidth: 0f, flexibleWidth: 1f);
        }

        public static RectTransform MakeSpacer(Transform parent, float height = -1f, float flexibleWidth = -1f)
        {
            var rt = MakeRect("Spacer", parent);
            SetLayout(rt.gameObject, minHeight: height >= 0f ? height : -1f, preferredHeight: height,
                flexibleWidth: flexibleWidth);
            return rt;
        }

        // ------------------------------------------------------------------
        //  Butonlar
        // ------------------------------------------------------------------

        public static Color ButtonColor(ButtonStyle style)
        {
            switch (style)
            {
                case ButtonStyle.Gold: return Theme.ButtonGold;
                case ButtonStyle.Green: return Theme.ButtonGreen;
                case ButtonStyle.Red: return Theme.ButtonRed;
                case ButtonStyle.Blue: return Theme.ButtonBlue;
                default: return Theme.ButtonDark;
            }
        }

        /// <summary>
        /// Kabartmalı büyük buton: solda ikon, ortada yazı (isteğe bağlı altında küçük ikinci satır).
        /// Yükseklik yerleşim grubu içindeyse LayoutElement ile, değilse sizeDelta ile verilir.
        /// </summary>
        public static Button MakeButton(Transform parent, string label, ButtonStyle style, Action onClick,
            string icon = null, float height = Theme.ButtonHeight, int fontSize = Theme.FontLarge, string subLabel = null)
        {
            var bg = MakeImage(parent, Sprites.Bevel, ButtonColor(style), "Button");
            bg.type = Image.Type.Sliced;
            bg.pixelsPerUnitMultiplier = Sprites.BevelRadius / Mathf.Clamp(height * 0.26f, 18f, 40f);
            bg.raycastTarget = true;
            SetLayout(bg.gameObject, minHeight: height, preferredHeight: height);
            bg.rectTransform.sizeDelta = new Vector2(bg.rectTransform.sizeDelta.x, height);

            var button = AddButton(bg, onClick);

            bool gold = style == ButtonStyle.Gold;
            var textColor = gold ? Theme.OnGold : Theme.Text;
            var shadowColor = gold ? new Color(1f, 1f, 1f, 0.4f) : new Color(0f, 0f, 0f, 0.3f);

            // İçerik, alttaki koyu kalınlığın üstünde ortalanır.
            var content = MakeRect("Content", bg.transform);
            float lip = Sprites.BevelLip / bg.pixelsPerUnitMultiplier;
            Stretch(content, 12f, 12f, 0f, lip);
            var row = HStack(content.gameObject, 14f, 0, TextAnchor.MiddleCenter);
            row.childControlHeight = false;

            if (!string.IsNullOrEmpty(icon))
                MakeIcon(content, icon, Mathf.Round(fontSize * 1.15f), textColor);

            if (string.IsNullOrEmpty(subLabel))
            {
                var text = MakeBold(content, label, fontSize, textColor, TextAnchor.MiddleCenter);
                AddShadow(text, shadowColor, gold ? 2f : 3f);
                FitTextHeight(text, fontSize);
            }
            else
            {
                var col = MakeRect("Labels", content);
                var v = VStack(col.gameObject, -2f, 0, TextAnchor.MiddleCenter);
                v.childForceExpandWidth = false;
                var main = MakeBold(col, label, fontSize, textColor, TextAnchor.MiddleCenter);
                AddShadow(main, shadowColor, gold ? 2f : 3f);
                var sub = MakeBold(col, subLabel, Mathf.RoundToInt(fontSize * 0.68f), textColor, TextAnchor.MiddleCenter);
                sub.color = new Color(textColor.r, textColor.g, textColor.b, 0.9f);
                float h = fontSize * 1.2f + fontSize * 0.8f;
                col.sizeDelta = new Vector2(0f, h);
            }
            return button;
        }

        /// <summary>
        /// Uyarı satırı ve sağında çözüme götüren küçük düğme: "Vitrin dolu…  [BÜYÜT 400 TL]". Oyuncu ne yapacağını
        /// aramadan tek dokunuşla yapar.
        /// </summary>
        public static Button MakeWarningAction(Transform parent, string text, string icon, Color color, string label, string buttonIcon,
            ButtonStyle style, Action onClick, string subLabel = null)
        {
            var row = MakeRow(parent, 14f);
            MakeIcon(row, icon, 44f, color);
            var t = MakeLabel(row, text, Theme.FontSmall, color, TextAnchor.MiddleLeft, FontStyle.Bold);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            SetLayout(t.gameObject, flexibleWidth: 1f);
            var b = MakeButton(row, label, style, onClick, buttonIcon, 84f, 28, subLabel);
            SetLayout(b.gameObject, minWidth: 290f, preferredWidth: 290f, minHeight: 84f, preferredHeight: 84f);
            return b;
        }

        /// <summary>Yerleşim grubu yüksekliği kontrol etmiyorsa yazının kutusunu tek satıra göre ayarlar.</summary>
        public static void FitTextHeight(Text text, int fontSize)
        {
            text.rectTransform.sizeDelta = new Vector2(text.rectTransform.sizeDelta.x, fontSize * 1.3f);
        }

        /// <summary>Yuvarlak, koyu ikon butonu (eksi/artı gibi).</summary>
        public static Button MakeRoundButton(Transform parent, string icon, Action onClick, float size = 108f)
        {
            var ring = MakeCircle(parent, Theme.PanelBorder, "RoundButton");
            ring.raycastTarget = true;
            FixedSize(ring.gameObject, size, size);
            var face = MakeCircle(ring.transform, Theme.PanelLight, "Face");
            Stretch(face.rectTransform, 5f, 5f, 5f, 5f);
            var shade = MakeImage(face.transform, Sprites.Circle, new Color(0f, 0f, 0f, 0.22f), "Shade");
            Stretch(shade.rectTransform, 0f, 0f, size * 0.55f, 0f);
            var shine = MakeImage(face.transform, Sprites.Circle, Theme.PanelLight, "Top");
            Stretch(shine.rectTransform, 0f, 0f, 0f, 8f);
            var ic = MakeIcon(ring.transform, icon, size * 0.56f, Theme.TextWarm);
            Place(ic.rectTransform, size * 0.56f, size * 0.56f);
            return AddButton(ring, onClick);
        }

        /// <summary>Bir resmi tıklanabilir yapar (basınca hafif koyulaşır).</summary>
        public static Button AddButton(Image target, Action onClick)
        {
            target.raycastTarget = true;
            var button = target.gameObject.AddComponent<Button>();
            button.targetGraphic = target;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
            colors.disabledColor = Color.white; // pasiflik CanvasGroup ile gösterilir (bkz. SetInteractable)
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.06f;
            button.colors = colors;
            if (onClick != null) button.onClick.AddListener(() => onClick());
            return button;
        }

        // Pasif düğme: yarı saydam olunca zemindeki yazı okunmuyordu; onun yerine gri zemin üstünde açık gri yazı.
        private static readonly Color DisabledFill = Theme.Hex(0x54504C);
        private static readonly Color DisabledText = Theme.Hex(0xC9C2B8);

        /// <summary>Butonu etkin/pasif yapar; pasifken griye döner ama yazısı okunur kalır.</summary>
        public static void SetInteractable(Button button, bool on)
        {
            button.interactable = on;
            var mark = button.GetComponent<DisabledLook>();
            if (mark == null)
            {
                if (on) return; // hiç pasif olmadı: renkleri zaten yerinde
                mark = button.gameObject.AddComponent<DisabledLook>();
            }
            mark.Apply(!on, DisabledFill, DisabledText);
        }

        // ------------------------------------------------------------------
        //  Çipler, etiketler, kutucuklar
        // ------------------------------------------------------------------

        /// <summary>
        /// Koyu yarı saydam hap: ikon + (isteğe bağlı küçük başlık) + kalın yazı.
        /// fit: true ise kendi genişliğini içeriğe göre ayarlar (mutlak konumlu kullanım);
        /// yerleşim grubu içinde false bırak.
        /// </summary>
        public static RectTransform MakeChip(Transform parent, string icon, string text, float height = 88f,
            int fontSize = 46, Color? iconColor = null, string caption = null, bool fit = false, Color? textColor = null)
        {
            var bg = MakePanel(parent, Theme.ChipFill, height * 0.5f, "Chip");
            MakeOutline(bg.transform, Theme.ChipBorder, height * 0.5f);
            var h = HStack(bg.gameObject, 12f, 0, TextAnchor.MiddleCenter);
            h.padding = new RectOffset(Mathf.RoundToInt(height * 0.14f), Mathf.RoundToInt(height * 0.34f), 0, 0);
            h.childControlHeight = false;
            SetLayout(bg.gameObject, minHeight: height, preferredHeight: height, flexibleWidth: 0f);
            bg.rectTransform.sizeDelta = new Vector2(bg.rectTransform.sizeDelta.x, height);

            if (!string.IsNullOrEmpty(icon)) MakeIcon(bg.transform, icon, height * 0.72f, iconColor);
            if (!string.IsNullOrEmpty(caption))
            {
                var cap = MakeBold(bg.transform, caption, Mathf.RoundToInt(fontSize * 0.56f), Theme.TextSoft, TextAnchor.MiddleLeft);
                FitTextHeight(cap, cap.fontSize);
            }
            var label = MakeBold(bg.transform, text, fontSize, textColor ?? Theme.Text, TextAnchor.MiddleLeft);
            AddShadow(label);
            FitTextHeight(label, fontSize);
            if (fit) FitContent(bg.gameObject, true, false);
            return bg.rectTransform;
        }

        /// <summary>Düz renkli küçük hap etiket (ör. saat sınıfı "Premium").</summary>
        public static RectTransform MakeTag(Transform parent, string text, Color background, Color? textColor = null,
            int fontSize = 26, float height = 48f, string icon = null)
        {
            var bg = MakePanel(parent, background, height * 0.5f, "Tag");
            var h = HStack(bg.gameObject, 8f, 0, TextAnchor.MiddleCenter);
            h.padding = new RectOffset(Mathf.RoundToInt(height * 0.42f), Mathf.RoundToInt(height * 0.42f), 0, 0);
            h.childControlHeight = false;
            SetLayout(bg.gameObject, minHeight: height, preferredHeight: height, flexibleWidth: 0f);
            bg.rectTransform.sizeDelta = new Vector2(bg.rectTransform.sizeDelta.x, height);
            var color = textColor ?? Theme.Text;
            if (!string.IsNullOrEmpty(icon)) MakeIcon(bg.transform, icon, height * 0.66f, color);
            var label = MakeBold(bg.transform, text, fontSize, color, TextAnchor.MiddleCenter);
            FitTextHeight(label, fontSize);
            return bg.rectTransform;
        }

        /// <summary>Saatin durumu için yıldızlar: dolu olanlar altın, boşlar soluk.</summary>
        public static RectTransform MakeStars(Transform parent, int filled, int total = 5, float size = 34f)
        {
            var row = MakeRect("Stars", parent);
            var h = HStack(row.gameObject, size * 0.08f, 0, TextAnchor.MiddleLeft);
            h.childControlHeight = false;
            for (int i = 0; i < total; i++)
            {
                var star = MakeIcon(row, "star", size);
                if (i >= filled) star.color = new Color(1f, 1f, 1f, 0.28f);
            }
            SetLayout(row.gameObject, minHeight: size, preferredHeight: size, preferredWidth: total * size * 1.08f);
            row.sizeDelta = new Vector2(total * size * 1.08f, size);
            return row;
        }

        /// <summary>Koyu kutucuk: ikon + büyük değer + altında küçük açıklama (gün başı, alt sayfa istatistikleri).</summary>
        public static RectTransform MakeTile(Transform parent, string icon, Color? iconColor, string value, string caption,
            float height = 124f, int valueSize = 40, Color? valueColor = null)
        {
            var bg = MakePanel(parent, Theme.Shade, 26f, "Tile");
            MakeOutline(bg.transform, Theme.ShadeBorder, 26f);
            var h = HStack(bg.gameObject, 14f, 0, TextAnchor.MiddleLeft);
            h.padding = new RectOffset(16, 16, 0, 0);
            h.childControlHeight = false;
            SetLayout(bg.gameObject, minHeight: height, preferredHeight: height, flexibleWidth: 1f);
            bg.rectTransform.sizeDelta = new Vector2(bg.rectTransform.sizeDelta.x, height);

            if (!string.IsNullOrEmpty(icon)) MakeIcon(bg.transform, icon, Mathf.Min(64f, height * 0.5f), iconColor);
            var col = MakeRect("Text", bg.transform);
            var v = VStack(col.gameObject, 0f, 0, TextAnchor.MiddleLeft);
            v.childForceExpandWidth = true;
            SetLayout(col.gameObject, flexibleWidth: 1f);
            col.sizeDelta = new Vector2(0f, height - 16f);
            var big = MakeBold(col, value, valueSize, valueColor ?? Theme.Text);
            AddShadow(big, null, 2f);
            var small = MakeLabel(col, caption, Theme.FontTiny, Theme.TextMuted, TextAnchor.UpperLeft, FontStyle.Bold);
            small.horizontalOverflow = HorizontalWrapMode.Wrap;
            return bg.rectTransform;
        }

        /// <summary>Uyarı satırı: turuncu ikon + yazı.</summary>
        public static RectTransform MakeWarning(Transform parent, string text, Color? color = null, string icon = "warning")
        {
            var row = MakeRow(parent, 14f);
            row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperLeft;
            var c = color ?? Theme.Warning;
            MakeIcon(row, icon, 40f, c);
            var label = MakeLabel(row, text, Theme.FontSmall, c, TextAnchor.UpperLeft, FontStyle.Bold);
            SetLayout(label.gameObject, flexibleWidth: 1f);
            return row;
        }

        /// <summary>Solda açıklama, sağda değer olan bilgi satırı.</summary>
        public static Text MakeInfoRow(Transform parent, string label, string value, Color? valueColor = null,
            int fontSize = Theme.FontBody, Color? labelColor = null)
        {
            var row = MakeRow(parent, 12f);
            var left = MakeLabel(row, label, fontSize, labelColor ?? Theme.TextMuted);
            SetLayout(left.gameObject, flexibleWidth: 1f);
            var right = MakeLabel(row, value, fontSize, valueColor ?? Theme.Text, TextAnchor.MiddleRight, FontStyle.Bold);
            SetLayout(right.gameObject, flexibleWidth: 0f);
            return right;
        }

        public static Image MakeDivider(Transform parent, Color? color = null, float thickness = 3f)
        {
            var img = MakePanel(parent, color ?? new Color(1f, 1f, 1f, 0.1f), 0f, "Divider");
            SetLayout(img.gameObject, minHeight: thickness, preferredHeight: thickness);
            return img;
        }

        // ------------------------------------------------------------------
        //  Kartlar, paneller, alt sayfalar
        // ------------------------------------------------------------------

        /// <summary>Koyu ahşap kart: içindekileri alt alta dizer. Liste ekranlarında kullanılır.</summary>
        public static RectTransform MakeCard(Transform parent, Color? color = null, int padding = Theme.CardPadding,
            float spacing = 18f, bool border = true)
        {
            var img = MakePanel(parent, color ?? Theme.Panel, Theme.CardRadius, "Card");
            if (border) MakeOutline(img.transform, new Color(1f, 1f, 1f, 0.08f), Theme.CardRadius);
            VStack(img.gameObject, spacing, padding);
            return img.rectTransform;
        }

        /// <summary>Krem kâğıt kart (fiş, not).</summary>
        public static RectTransform MakePaper(Transform parent, int padding = 36, float spacing = 10f)
        {
            var img = MakePanel(parent, Theme.Cream, 14f, "Paper");
            MakeOutline(img.transform, Theme.CreamBorder, 14f);
            VStack(img.gameObject, spacing, padding);
            return img.rectTransform;
        }

        /// <summary>
        /// Ekranın altındaki pirinç kenarlı koyu panel (dükkândaki pazarlık paneli gibi).
        /// height &gt; 0 ise sabit yükseklik; 0 ise içeriğe göre büyür (minHeight kadar en az).
        /// İçerik dönen nesneye eklenir.
        /// </summary>
        public static RectTransform MakeBottomPanel(Transform parent, float height, float minHeight = 0f, int padding = 36,
            float spacing = 22f)
        {
            var root = MakeImage(parent, null, Theme.Brass, "BottomPanel");
            var body = MakeImage(root.transform, null, Theme.Panel, "Body");
            Stretch(body.rectTransform, 0f, 0f, 6f, 0f);
            IgnoreLayout(body.gameObject);
            MakeShadeOverlay(body.transform, new Color(0f, 0f, 0f, 0.42f));
            var rt = root.rectTransform;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = Vector2.zero;
            root.raycastTarget = true; // panelin arkasındaki sahneye dokunulmasın
            if (height > 0f)
            {
                rt.sizeDelta = new Vector2(0f, height);
            }
            else
            {
                // Yeni RectTransform 100 birim geniş doğar: sıfırlanmazsa panel ekranın iki yanından 50'şer birim taşar.
                rt.sizeDelta = new Vector2(0f, minHeight);
                var v = VStack(root.gameObject, spacing, padding);
                v.padding = new RectOffset(padding, padding, padding + 6, padding);
                if (minHeight > 0f) SetLayout(root.gameObject, minHeight: minHeight);
                FitContent(root.gameObject, false, true);
            }
            return rt;
        }

        /// <summary>
        /// Alttan açılan yuvarlak köşeli sayfa (seçili saat, seçili semt). Alt kenarı sekme çubuğunun
        /// altına taşar, böylece alt köşeler görünmez. Sayfanın üst kenarı içerik alanının altından height kadar yukarıdadır.
        /// </summary>
        public static RectTransform MakeSheet(Transform parent, float height, bool handle = true)
        {
            const float radius = 48f, hidden = 60f;
            var rim = MakePanel(parent, Theme.Brass, radius, "Sheet");
            rim.raycastTarget = true;
            var rt = rim.rectTransform;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(0f, height + hidden);
            rt.anchoredPosition = new Vector2(0f, -hidden);

            var body = MakePanel(rim.transform, Theme.Panel, radius, "Body");
            Stretch(body.rectTransform, 0f, 0f, 6f, 0f);
            MakeShadeOverlay(body.transform, new Color(0f, 0f, 0f, 0.4f));

            // İçerik alanı: görünen kısım (gizli alt pay hariç), sol üstten konumlanır.
            var content = MakeRect("Content", rim.transform);
            Stretch(content, 0f, 0f, 0f, hidden);
            if (handle)
            {
                var h = MakePanel(content, new Color(1f, 1f, 1f, 0.22f), 5f, "Handle");
                PlaceTop(h.rectTransform, 0f, 18f, 120f, 10f);
            }
            return content;
        }

        /// <summary>
        /// Dikey kaydırılabilir liste. Dönen "list" nesnesine eklenen her şey alt alta dizilir.
        /// top/bottom: listenin başına ve sonuna boşluk (üst bilgi çubuğu, alt panel altında kalmasın).
        /// </summary>
        public static ScrollRect MakeScroll(Transform parent, out RectTransform list, float top = 32f, float bottom = 40f,
            float spacing = Theme.Gap, int side = 32)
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
            var v = VStack(list.gameObject, spacing, 0);
            v.padding = new RectOffset(side, side, Mathf.RoundToInt(top), Mathf.RoundToInt(bottom));
            FitContent(list.gameObject, false, true);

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

        // ------------------------------------------------------------------

        /// <summary>
        /// Türkçe büyük harf: "Ekonomik" -> "EKONOMİK", "ılık" -> "ILIK".
        /// (Cihaz diline bağlı kalmamak için kültür nesnesi kullanılmaz.)
        /// </summary>
        public static string UpperTr(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            return text.Replace('i', 'İ').Replace('ı', 'I').ToUpperInvariant();
        }

        /// <summary>Baş harfleri büyütür: "Küçük çark" -> "Küçük Çark".</summary>
        public static string TitleTr(string text)
        {
            var words = (text ?? "").Split(' ');
            for (int i = 0; i < words.Length; i++)
                if (words[i].Length > 0) words[i] = UpperTr(words[i].Substring(0, 1)) + words[i].Substring(1);
            return string.Join(" ", words);
        }

        /// <summary>
        /// Konuşma balonunun sol üst kenarına oturan isim etiketi. Uzun isimde ("Orhan Bey · Belediye Başkanı") yazı biraz
        /// küçülür, yine sığmazsa etiket sola kayar: sağ kenarı balondan (ve ekrandan) taşmaz.
        /// </summary>
        public static void PinNameTag(RectTransform tag, float bubbleWidth, float indent)
        {
            IgnoreLayout(tag.gameObject);
            FitContent(tag.gameObject, true, false);
            var label = tag.GetComponentInChildren<Text>();
            float pad = tag.sizeDelta.y * 0.84f + 2f;
            int smallest = label.fontSize - 4;
            while (label.fontSize > smallest && label.preferredWidth + pad > bubbleWidth - indent) label.fontSize--;
            tag.anchorMin = tag.anchorMax = new Vector2(0f, 1f);
            tag.pivot = new Vector2(0f, 0.5f);
            tag.anchoredPosition = new Vector2(Mathf.Min(indent, bubbleWidth - 4f - label.preferredWidth - pad), 0f);
            AddShadow(tag.GetComponent<Image>(), new Color(0f, 0f, 0f, 0.35f), 4f);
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
