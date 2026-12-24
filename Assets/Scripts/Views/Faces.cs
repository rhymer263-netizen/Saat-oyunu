using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>Küçük yüzler: yuvarlak portre ve isimli kart (kupadaki rakipler, yayının konukları, oyuncunun kendisi).</summary>
    public static class Faces
    {
        public static readonly Color PlayerBack = Theme.Hex(0x3E6FA3);
        public static readonly Color RivalBack = Theme.Hex(0x8A4438);

        /// <summary>Oyuncunun kendi yüzü.</summary>
        public static Customer Player => new Customer { Index = -10, Name = "Sen", Look = CustomerStyle.PlayerLook, Tier = WatchTier.Ekonomik, Persona = Persona.Esnaf };

        /// <summary>Beyaz çerçeveli yuvarlak yüz.</summary>
        public static RectTransform Round(Transform parent, Customer who, float size, Color back, Expression mood = Expression.Happy)
        {
            var ring = UIKit.MakeCircle(parent, new Color(1f, 1f, 1f, 0.9f), "Face");
            ring.raycastTarget = false;
            UIKit.FixedSize(ring.gameObject, size, size);
            var disc = UIKit.MakeCircle(ring.transform, back, "Disc");
            UIKit.Stretch(disc.rectTransform, 4f, 4f, 4f, 4f);
            disc.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var art = (RectTransform)CustomerAvatar.Create(disc.transform, who, size * 1.32f, mood).transform;
            UIKit.Set(art, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, size * 0.07f), art.sizeDelta);
            return ring.rectTransform;
        }

        /// <summary>İsimli portre kartı; bir satırın içine sabit boyda konur.</summary>
        public static RectTransform Card(Transform parent, Customer who, string name, float width, float height, Color back, Expression mood, bool gold = false)
        {
            var frame = UIKit.MakePanel(parent, gold ? Theme.Gold : Theme.Hex(0xE9DFC8), 26f, "FaceCard");
            UIKit.FixedSize(frame.gameObject, width, height);
            var body = UIKit.MakePanel(frame.transform, back, 22f, "Body");
            UIKit.Stretch(body.rectTransform, 5f, 5f, 5f, 5f);
            body.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            const float strip = 48f;
            var art = (RectTransform)CustomerAvatar.Create(body.transform, who, width * 0.98f, mood).transform;
            UIKit.PlaceBottom(art, 0f, strip - 8f, art.sizeDelta.x, art.sizeDelta.y);
            var plate = UIKit.MakeImage(body.transform, null, gold ? Theme.Gold : Theme.Hex(0x2A1C12), "Plate");
            UIKit.DockBottom(plate.rectTransform, strip);
            var label = UIKit.MakeBold(plate.transform, name, 30, gold ? Theme.OnGold : Theme.Hex(0xFFF4DC), TextAnchor.MiddleCenter);
            UIKit.Stretch(label.rectTransform);
            return frame.rectTransform;
        }

        /// <summary>Konuşma balonu: açık zemin, koyu yazı.</summary>
        public static RectTransform Quote(Transform parent, string text, float height = 92f, int size = 30)
        {
            var box = UIKit.MakePanel(parent, Theme.Bubble, 26f, "Quote");
            UIKit.SetLayout(box.gameObject, minHeight: height, preferredHeight: height, flexibleWidth: 1f);
            var label = UIKit.MakeBold(box.transform, "“" + text + "”", size, Theme.Ink, TextAnchor.MiddleCenter);
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.Stretch(label.rectTransform, 22f, 22f, 6f, 6f);
            return box.rectTransform;
        }

        /// <summary>Panelin tepesindeki çizimli afiş (Art/Calendar resmi), üstünde başlık.</summary>
        public static RectTransform Banner(Transform parent, string art, string title, string text, float height = 230f, float keep = 0.45f)
        {
            var box = UIKit.MakePanel(parent, Theme.Well, 28f, "Banner");
            UIKit.SetLayout(box.gameObject, minHeight: height, preferredHeight: height, flexibleWidth: 1f);
            box.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var img = UIKit.MakeArt(box.transform, "Calendar/" + art, "Art");
            img.raycastTarget = false;
            img.rectTransform.pivot = new Vector2(0.5f, keep);
            var fit = img.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = 2f;
            var shade = UIKit.MakeImage(box.transform, Sprites.FadeBottom, new Color(0f, 0f, 0f, 0.86f), "Shade");
            shade.raycastTarget = false;
            UIKit.DockBottom(shade.rectTransform, height * 0.72f);
            var head = UIKit.MakeBold(box.transform, title, 40, Theme.GoldLight, TextAnchor.LowerLeft);
            UIKit.AddShadow(head);
            UIKit.DockBottom(head.rectTransform, 50f, 50f);
            head.rectTransform.offsetMin += new Vector2(24f, 0f);
            var sub = UIKit.MakeBold(box.transform, text, 25, Theme.TextWarm, TextAnchor.LowerLeft);
            UIKit.AddShadow(sub, null, 2f);
            UIKit.DockBottom(sub.rectTransform, 34f, 14f);
            sub.rectTransform.offsetMin += new Vector2(24f, 0f);
            return box.rectTransform;
        }
    }
}
