using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Saatgram fotoğrafı: sahne çizimi (Assets/Resources/Art/Saatgram/&lt;sahne&gt;.jpg, 1000x750) ve üstünde saat.
    /// Bilek çekimlerinde saat kolun üstünde durur (kayışın kol dışında kalan kısmı kırpılır), masa çekimlerinde
    /// eğik ve gölgeli yatar, makro çekimde kadran fotoğrafı doldurur, fosfor çekiminde karanlıkta parlar.
    /// Saatlerin yerleri Tools/ArtGen/saatgram-art.js içindeki SPOTS ve TRAY tablolarıyla aynıdır.
    /// Fotoğraf verilen alanı oranını bozmadan doldurur (taşan kısım kırpılır); boyutunu çağıran taraf verir.
    /// </summary>
    public static class PostPhoto
    {
        public const float SceneWidth = 1000f;
        public const float SceneHeight = 750f;

        private struct Spot
        {
            public float X, Y, W, Rot, Arm;

            public Spot(float x, float y, float w, float rot = 0f, float arm = 0f)
            {
                X = x;
                Y = y;
                W = w;
                Rot = rot;
                Arm = arm;
            }
        }

        // PostScene sırasıyla (saatgram-art.js SPOTS ile aynı). Rot: derece, saat yönünün tersine.
        private static readonly Spot[] Spots =
        {
            new Spot(500f, 405f, 220f),               // Vitrin
            new Spot(600f, 400f, 200f, 0f, 210f),     // Bilek
            new Spot(600f, 400f, 200f, 0f, 210f),     // TakimElbise
            new Spot(560f, 470f, 190f, 0f, 200f),     // Direksiyon
            new Spot(600f, 470f, 190f, 0f, 200f),     // Zirve
            new Spot(560f, 420f, 200f, 0f, 210f),     // Dalis
            new Spot(560f, 590f, 180f, -14f),         // Bogaz
            new Spot(470f, 470f, 210f, 18f),          // Kumsal
            new Spot(700f, 460f, 200f, -10f),         // CaySimit
            new Spot(420f, 440f, 210f, 12f),          // KahveGazete
            new Spot(500f, 385f, 210f),               // DuzSerim
            new Spot(500f, 375f, 640f, -8f),          // Makro
            new Spot(500f, 380f, 240f),               // Fosfor
            new Spot(400f, 475f, 160f),               // KutuAcilisi
            new Spot(500f, 215f, 150f),               // Tepsi (ilk bölme)
            new Spot(560f, 600f, 180f, -8f),          // Yagmur
            new Spot(520f, 400f, 220f, 6f),           // Tezgah
        };

        // Koleksiyon tepsisinin bölmeleri (ilki asıl saat)
        private static readonly Vector2[] Tray =
        {
            new Vector2(500f, 215f), new Vector2(230f, 215f), new Vector2(770f, 215f),
            new Vector2(230f, 535f), new Vector2(500f, 535f), new Vector2(770f, 535f),
        };

        private static readonly Color Lume = new Color(0.55f, 1f, 0.75f, 0.92f);

        /// <summary>
        /// Fotoğrafı kurar. Dönen nesnenin boyutunu çağıran verir (ör. SetLayout ile yükseklik); sahne bu alanı
        /// oranını koruyarak doldurur. extras: tepside yanındaki saatlerin model kimlikleri.
        /// </summary>
        public static RectTransform Create(Transform parent, PostScene scene, WatchModel model, int defects,
            IList<string> extras = null)
        {
            var photo = UIKit.MakeImage(parent, null, Theme.Hex(0x15121A), "Photo");
            photo.gameObject.AddComponent<RectMask2D>();

            var stage = UIKit.MakeRect("Scene", photo.transform);
            UIKit.Stretch(stage);
            var fit = stage.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = SceneWidth / SceneHeight;

            var bg = UIKit.MakeArt(stage, "Saatgram/" + PostScenes.Id(scene), "Background");
            UIKit.Stretch(bg.rectTransform);

            var spot = Spots[Mathf.Clamp((int)scene, 0, Spots.Length - 1)];
            switch (scene)
            {
                case PostScene.Tepsi:
                    int slot = 0;
                    AddWatch(stage, model, defects, Tray[slot].x, Tray[slot].y, spot.W, 0f, 0f, true, null);
                    if (extras != null)
                        foreach (var id in extras)
                        {
                            var other = Catalog.Get(id);
                            if (other == null) continue;
                            if (++slot >= Tray.Length) break;
                            AddWatch(stage, other, 0, Tray[slot].x, Tray[slot].y, spot.W, 0f, 0f, true, null);
                        }
                    break;
                case PostScene.Fosfor:
                    var holder = AddWatch(stage, model, defects, spot.X, spot.Y, spot.W, 0f, 0f, false, new Color(0.2f, 0.24f, 0.3f));
                    AddLume(holder);
                    break;
                case PostScene.Makro:
                    AddWatch(stage, model, defects, spot.X, spot.Y, spot.W, spot.Rot, 0f, false, null);
                    break;
                default:
                    Color? tint = null;
                    if (scene == PostScene.Dalis) tint = new Color(0.78f, 0.9f, 1f);
                    else if (scene == PostScene.Bogaz) tint = new Color(1f, 0.9f, 0.82f);
                    bool wrist = spot.Arm > 0f;
                    AddWatch(stage, model, defects, spot.X, spot.Y, spot.W, spot.Rot, spot.Arm, !wrist, tint);
                    break;
            }
            return photo.rectTransform;
        }

        /// <summary>
        /// Sahnede (x, y) merkezli, w genişliğinde saat. arm &gt; 0 ise saat o yükseklikte bir kola takılıdır: kayışın
        /// kolun dışında kalan kısmı görünmez. Saatin kutusunu döndürür (fosfor ışıkları için).
        /// </summary>
        private static RectTransform AddWatch(RectTransform stage, WatchModel model, int defects, float x, float y, float w,
            float rot, float arm, bool shadow, Color? tint)
        {
            float h = w * WatchIcon.Aspect;
            if (shadow)
            {
                // Yumuşak gölge: aynı çizim siyah ve yarı saydam, biraz sağ alta kaymış.
                var sh = Box(stage, x + w * 0.05f, y + w * 0.07f, w, h, "Shadow");
                sh.localRotation = Quaternion.Euler(0f, 0f, rot);
                var silhouette = WatchIcon.Create(sh, model, w * 0.5f, 0);
                UIKit.Stretch(silhouette);
                Tint(silhouette, new Color(0f, 0f, 0f, 0.38f), true);
            }

            RectTransform holder;
            if (arm > 0f)
            {
                var wristBand = Box(stage, x, y, w, arm, "Wrist");
                wristBand.localRotation = Quaternion.Euler(0f, 0f, rot);
                wristBand.gameObject.AddComponent<RectMask2D>();
                holder = UIKit.MakeRect("Watch", wristBand);
                float pad = (h / arm - 1f) * 0.5f;
                holder.anchorMin = new Vector2(0f, -pad);
                holder.anchorMax = new Vector2(1f, 1f + pad);
                holder.offsetMin = holder.offsetMax = Vector2.zero;
            }
            else
            {
                holder = Box(stage, x, y, w, h, "Watch");
                holder.localRotation = Quaternion.Euler(0f, 0f, rot);
            }
            var watch = WatchIcon.Create(holder, model, w * 0.5f, defects);
            UIKit.Stretch(watch);
            if (tint.HasValue) Tint(watch, tint.Value, false);
            return holder;
        }

        /// <summary>Karanlıkta parlayan göstergeler ve akrep-yelkovan (fosfor çekimi).</summary>
        private static void AddLume(RectTransform holder)
        {
            var glow = UIKit.MakeArt(holder, "UI/glow", "LumeGlow");
            glow.color = new Color(0.4f, 1f, 0.6f, 0.22f);
            Anchor(glow.rectTransform, 0.5f, 0.5f, 1.3f, 1.3f / WatchIcon.Aspect);

            const float radius = 0.29f;     // kadran yarıçapı / saat genişliği
            const float dot = 12f / 240f;   // gösterge noktası / saat genişliği
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * Mathf.PI * 2f;
                var d = UIKit.MakeCircle(holder, Lume, "Lume");
                float big = i % 3 == 0 ? 1.4f : 1f;
                Anchor(d.rectTransform, 0.5f + Mathf.Sin(a) * radius, 0.5f + Mathf.Cos(a) * radius / WatchIcon.Aspect,
                    dot * big, dot * big / WatchIcon.Aspect);
            }
            Hand(holder, 0.153f, 8f / 240f, 58.4f);   // akrep 10 yönünde
            Hand(holder, 0.224f, 6f / 240f, -26.6f);  // yelkovan 1 yönünde
            var pin = UIKit.MakeCircle(holder, Lume, "Pin");
            Anchor(pin.rectTransform, 0.5f, 0.5f, 0.06f, 0.06f / WatchIcon.Aspect);
        }

        private static void Hand(RectTransform holder, float length, float thickness, float angle)
        {
            var hand = UIKit.MakePanel(holder, Lume, 4f, "Hand");
            var rt = hand.rectTransform;
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchorMin = new Vector2(0.5f - thickness * 0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f + thickness * 0.5f, 0.5f + length / WatchIcon.Aspect);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            rt.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        /// <summary>Sahne koordinatlarında (1000x750, y aşağı) merkezi ve boyutu verilen, sahneyle ölçeklenen kutu.</summary>
        private static RectTransform Box(RectTransform stage, float cx, float cy, float w, float h, string name)
        {
            var rt = UIKit.MakeRect(name, stage);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchorMin = new Vector2((cx - w * 0.5f) / SceneWidth, 1f - (cy + h * 0.5f) / SceneHeight);
            rt.anchorMax = new Vector2((cx + w * 0.5f) / SceneWidth, 1f - (cy - h * 0.5f) / SceneHeight);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        /// <summary>Ebeveyne oranla yerleştirir: merkez (cx, cy) ve boyut (w, h), hepsi 0-1 arasında.</summary>
        private static void Anchor(RectTransform rt, float cx, float cy, float w, float h)
        {
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchorMin = new Vector2(cx - w * 0.5f, cy - h * 0.5f);
            rt.anchorMax = new Vector2(cx + w * 0.5f, cy + h * 0.5f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        /// <summary>Saat çiziminin bütün parçalarını boyar (replace: rengi tamamen değiştir, yoksa çarp).</summary>
        private static void Tint(RectTransform root, Color color, bool replace)
        {
            foreach (var img in root.GetComponentsInChildren<Image>(true))
            {
                var c = img.color;
                img.color = replace ? new Color(color.r, color.g, color.b, c.a * color.a)
                    : new Color(c.r * color.r, c.g * color.g, c.b * color.b, c.a * color.a);
                img.raycastTarget = false;
            }
        }
    }
}
