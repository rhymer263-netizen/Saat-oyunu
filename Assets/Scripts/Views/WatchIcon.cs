using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Saat çizimi: Assets/Resources/Art/Watches/&lt;model kimliği&gt;.png (kayışıyla birlikte dikey, en/boy 1:1,4).
    /// Çizim yoksa (ör. kataloğa yeni eklenmiş bir model) modelin renklerinden basit bir saat çizer.
    /// </summary>
    public static class WatchIcon
    {
        /// <summary>Saat çiziminin yüksekliği / genişliği.</summary>
        public const float Aspect = 1.4f;

        // Kusurların çizim katmanları (Watches/fx_*), saatin üstüne bu sırayla biner.
        private static readonly WatchDefect[] OverlayOrder =
            { WatchDefect.KayisEski, WatchDefect.Kirli, WatchDefect.Cizik, WatchDefect.Bozuk };
        private static readonly string[] OverlayArt = { "fx_strap", "fx_dirt", "fx_scratch", "fx_crack" };

        /// <summary>width genişliğinde, width*1.4 yüksekliğinde saat çizimi (kusurları varsa üstünde görünür).</summary>
        public static RectTransform Create(Transform parent, WatchModel model, float width, int defects = 0)
        {
            RectTransform result;
            var sprite = Art.Get("Watches/" + model.Id);
            if (sprite != null)
            {
                var img = UIKit.MakeImage(parent, sprite, Color.white, "Watch");
                img.preserveAspect = true;
                UIKit.FixedSize(img.gameObject, width, width * Aspect);
                result = img.rectTransform;
            }
            else
            {
                result = UIKit.MakeRect("Watch", parent);
                UIKit.FixedSize(result.gameObject, width, width * Aspect);
                var icon = CreateProcedural(result, model, width);
                UIKit.Place(icon, width, width);
            }
            if (defects != 0) AddDefects(result, defects);
            return result;
        }

        private static void AddDefects(RectTransform watch, int defects)
        {
            for (int i = 0; i < OverlayOrder.Length; i++)
            {
                if (!Repairs.Has(defects, OverlayOrder[i])) continue;
                var sprite = Art.Get("Watches/" + OverlayArt[i]);
                if (sprite == null) continue;
                var fx = UIKit.MakeImage(watch, sprite, Color.white, OverlayArt[i]);
                fx.preserveAspect = true;
                fx.raycastTarget = false;
                UIKit.IgnoreLayout(fx.gameObject);
                UIKit.Stretch(fx.rectTransform);
            }
        }

        private static RectTransform CreateProcedural(Transform parent, WatchModel model, float size)
        {
            var root = UIKit.MakeRect("WatchIcon", parent);
            UIKit.FixedSize(root.gameObject, size, size);

            var style = model.Style;
            var strapColor = Theme.Hex(style.StrapColor);
            var caseColor = Theme.Hex(style.CaseColor);
            var dialColor = Theme.Hex(style.DialColor);
            bool square = style.Shape == CaseShape.Square;

            // Arkadaki hafif hale: saatin sınıf rengi
            var halo = UIKit.MakeCircle(root, Theme.TierColor(model.Tier) * new Color(1f, 1f, 1f, 0.18f), "Halo");
            UIKit.Place(halo.rectTransform, size, size);

            // Kayış
            var strap = UIKit.MakePanel(root, strapColor, size * 0.07f, "Strap");
            UIKit.Place(strap.rectTransform, size * 0.4f, size * 0.96f);

            // Kurma kolu
            var crown = UIKit.MakePanel(root, Color.Lerp(caseColor, Color.black, 0.25f), size * 0.02f, "Crown");
            UIKit.Place(crown.rectTransform, size * 0.08f, size * 0.12f, size * 0.37f);

            // Kasa ve kadran
            Image caseImage, dialImage;
            if (square)
            {
                caseImage = UIKit.MakePanel(root, caseColor, size * 0.12f, "Case");
                UIKit.Place(caseImage.rectTransform, size * 0.66f, size * 0.74f);
                dialImage = UIKit.MakePanel(root, dialColor, size * 0.08f, "Dial");
                UIKit.Place(dialImage.rectTransform, size * 0.52f, size * 0.6f);
            }
            else
            {
                caseImage = UIKit.MakeCircle(root, caseColor, "Case");
                UIKit.Place(caseImage.rectTransform, size * 0.72f, size * 0.72f);
                dialImage = UIKit.MakeCircle(root, dialColor, "Dial");
                UIKit.Place(dialImage.rectTransform, size * 0.58f, size * 0.58f);
            }

            if (style.Digital)
            {
                var digits = UIKit.MakeLabel(root, "10:10", Mathf.Max(10, Mathf.RoundToInt(size * 0.15f)),
                    Theme.Hex(0x1B2A1B), TextAnchor.MiddleCenter, FontStyle.Bold);
                digits.horizontalOverflow = HorizontalWrapMode.Overflow;
                UIKit.Place(digits.rectTransform, size * 0.5f, size * 0.25f);
                return root;
            }

            bool darkDial = dialColor.r * 0.299f + dialColor.g * 0.587f + dialColor.b * 0.114f < 0.5f;
            var handColor = darkDial ? new Color(0.95f, 0.95f, 0.95f) : new Color(0.12f, 0.12f, 0.14f);

            // Saat çizgileri (12, 3, 6, 9)
            float tickDistance = size * 0.23f;
            for (int i = 0; i < 4; i++)
            {
                var tick = UIKit.MakePanel(root, handColor, 0f, "Tick");
                bool vertical = i % 2 == 0;
                float x = i == 1 ? tickDistance : i == 3 ? -tickDistance : 0f;
                float y = i == 0 ? tickDistance : i == 2 ? -tickDistance : 0f;
                UIKit.Place(tick.rectTransform, vertical ? size * 0.025f : size * 0.06f,
                    vertical ? size * 0.06f : size * 0.025f, x, y);
            }

            // Akrep 10'u, yelkovan 2'yi gösterir (vitrin saatlerinin klasik "10:10" duruşu)
            MakeHand(root, handColor, size * 0.04f, size * 0.15f, 60f);
            MakeHand(root, handColor, size * 0.028f, size * 0.22f, -60f);

            var pin = UIKit.MakeCircle(root, Theme.Gold, "Pin");
            UIKit.Place(pin.rectTransform, size * 0.06f, size * 0.06f);
            return root;
        }

        private static void MakeHand(Transform parent, Color color, float width, float length, float angle)
        {
            var hand = UIKit.MakePanel(parent, color, 0f, "Hand");
            var rt = hand.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(width, length);
            rt.anchoredPosition = Vector2.zero;
            rt.localRotation = Quaternion.Euler(0f, 0f, angle);
        }
    }
}
