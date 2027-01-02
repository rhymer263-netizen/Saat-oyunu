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
            var custom = Crafting.IsCustom(model) ? CreateCustom(parent, model, width) : null;
            var sprite = custom != null ? null : Art.Get("Watches/" + model.Id);
            if (custom != null) result = custom;
            else if (sprite != null)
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
            if (defects != 0) AddDefects(result, model, defects);
            return result;
        }

        /// <summary>
        /// Atölyede yapılan saat: parçaların katmanları (Art/WatchParts) üst üste konur. Kadran ve akrep-yelkovan
        /// bezelin açıklığına göre ölçeklenir; logo kadranın marka yerine basılır. Parça çizimi eksikse null.
        /// </summary>
        public static RectTransform CreateCustom(Transform parent, WatchModel model, float width)
        {
            var c = Crafting.Parse(model.Id);
            if (c == null) return null;
            var bezelInfo = WatchParts.Get(c.Parts[(int)PartKind.Bezel]);
            var dialInfo = WatchParts.Get(c.Parts[(int)PartKind.Kadran]);
            var handsInfo = WatchParts.Get(c.Parts[(int)PartKind.Ibre]);
            var dialModel = c.Donor(PartKind.Kadran);
            if (bezelInfo == null || dialInfo == null || handsInfo == null || dialModel == null) return null;

            var dialColor = Theme.Hex(dialModel.Style.DialColor);
            bool dark = dialColor.r * 0.299f + dialColor.g * 0.587f + dialColor.b * 0.114f < 0.5f;
            float dr = bezelInfo.DialRadius;
            // (parça, katman, ölçek)
            var layers = new[]
            {
                (PartKind.Kayis, 0, 1f), (PartKind.Kasa, 1, 1f), (PartKind.Bezel, 2, 1f),
                (PartKind.Kadran, 3, dr / dialInfo.DialRadius), (PartKind.Ibre, dark ? 5 : 4, dr / handsInfo.DialRadius),
            };
            var sprites = new Sprite[layers.Length];
            for (int i = 0; i < layers.Length; i++)
            {
                sprites[i] = Art.Get("WatchParts/" + c.Parts[(int)layers[i].Item1] + "_" + WatchParts.Layers[layers[i].Item2]);
                if (sprites[i] == null) return null;
            }

            var root = UIKit.MakeRect("CustomWatch", parent);
            UIKit.FixedSize(root.gameObject, width, width * Aspect);
            float s = width / WatchParts.CanvasWidth;
            for (int i = 0; i < layers.Length; i++)
            {
                if (i == 4) Logo(root, c.Brand, dialInfo, dr, s, dark);
                var crop = WatchParts.Crops[layers[i].Item2];
                float k = layers[i].Item3;
                float kx = i == 0 ? WatchParts.StrapScale(c.Parts[(int)PartKind.Kasa], c.Parts[(int)PartKind.Kayis]) : k;
                float x = WatchParts.CenterX + (crop[0] - WatchParts.CenterX) * kx;
                float y = WatchParts.CenterY + (crop[1] - WatchParts.CenterY) * k;
                var img = UIKit.MakeImage(root, sprites[i], Color.white, WatchParts.Layers[layers[i].Item2]);
                img.raycastTarget = false;
                UIKit.PlaceTL(img.rectTransform, x * s, y * s, crop[2] * kx * s, crop[3] * k * s);
            }
            return root;
        }

        /// <summary>Kadrana basılan logo: kadranın kendi marka yazısının yerinde, onun boyunda.</summary>
        private static void Logo(RectTransform root, string brand, WatchPartInfo dial, float dr, float s, bool dark)
        {
            float size = Mathf.Max(6f, dial.LogoSize * dr * s);
            float baseline = WatchParts.CenterY - dial.LogoY * dr;
            var t = UIKit.MakeLabel(root, brand, Mathf.RoundToInt(size), dark ? Theme.Hex(0xEDEDE6) : Theme.Hex(0x1E1E1E),
                TextAnchor.MiddleCenter, FontStyle.Bold);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            float limit = dr * s * MiniWatch.BrandWidth;
            if (t.preferredWidth > limit) t.fontSize = Mathf.Max(4, Mathf.FloorToInt(t.fontSize * limit / t.preferredWidth));
            float h = size * 1.6f;
            // Yazının dikey ortası taban çizgisinin ~0.36 em üstünde
            UIKit.PlaceTL(t.rectTransform, (WatchParts.CenterX - dr) * s, baseline * s - size * 0.36f - h * 0.5f, 2f * dr * s, h);
        }

        private static void AddDefects(RectTransform watch, WatchModel model, int defects)
        {
            for (int i = 0; i < OverlayOrder.Length; i++)
            {
                if (!Repairs.Has(defects, OverlayOrder[i])) continue;
                string art = OverlayArt[i];
                if (OverlayOrder[i] == WatchDefect.KayisEski && StrapFit.HasMetalStrap(model)) art += "_metal";
                var sprite = Art.Get("Watches/" + art);
                if (sprite == null) continue;
                var fx = UIKit.MakeImage(watch, sprite, Color.white, OverlayArt[i]);
                fx.preserveAspect = true;
                fx.raycastTarget = false;
                UIKit.IgnoreLayout(fx.gameObject);
                UIKit.Stretch(fx.rectTransform);
                // Kayış yıpranması ortak katman: bu saatin kayışının eni kadar
                var fit = OverlayOrder[i] == WatchDefect.KayisEski ? StrapFit.For(model) : null;
                if (fit != null) fx.rectTransform.localScale = new Vector3((fit.X1 - fit.X0) / StrapFit.OverlayWidth, 1f, 1f);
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
