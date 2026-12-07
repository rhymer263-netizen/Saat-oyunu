using System;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Ekranı karartan, ortada pirinç çerçeveli kart gösteren açılır pencere (menü, onay soruları).
    /// Karanlık alana dokunmak pencereyi kapatır (dismissable false değilse).
    /// </summary>
    public sealed class Modal
    {
        private const float Width = 960f;
        private const float Radius = 44f;
        private const float Rim = 6f;

        private readonly GameObject _root;

        /// <summary>Pencerenin içeriği buraya eklenir (alt alta dizilir).</summary>
        public RectTransform Body { get; }

        private Modal(Transform layer, string title, string icon, bool dismissable)
        {
            var root = UIKit.MakeRect("Modal", layer);
            UIKit.Stretch(root);
            _root = root.gameObject;

            // Karartma kartın kardeşidir (ebeveyni değil): karta dokunmak pencereyi kapatmasın.
            var dim = UIKit.MakeImage(root, null, Theme.Overlay, "Dim");
            dim.raycastTarget = true; // arkadaki butonlara tıklanmasın
            UIKit.Stretch(dim.rectTransform);
            if (dismissable) UIKit.AddButton(dim, Close);

            var rim = UIKit.MakePanel(root, Theme.Brass, Radius, "Dialog");
            rim.raycastTarget = true;
            UIKit.AddShadow(rim, new Color(0f, 0f, 0f, 0.5f), 14f);
            var rt = rim.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(Width, 0f);
            rt.anchoredPosition = Vector2.zero;

            var body = UIKit.MakePanel(rim.transform, Theme.Panel, Radius - Rim, "Body");
            UIKit.Stretch(body.rectTransform, Rim, Rim, Rim, Rim);
            UIKit.IgnoreLayout(body.gameObject);

            var v = UIKit.VStack(rim.gameObject, 22f, 0, TextAnchor.UpperCenter);
            v.padding = new RectOffset(50, 50, 46, 50);
            UIKit.FitContent(rim.gameObject, false, true);

            if (!string.IsNullOrEmpty(icon))
            {
                var holder = UIKit.MakeRect("Badge", rim.transform);
                UIKit.SetLayout(holder.gameObject, minHeight: 112f, preferredHeight: 112f);
                var badge = UIKit.MakeCircle(holder, Theme.Gold, "Circle");
                UIKit.Place(badge.rectTransform, 112f, 112f);
                UIKit.AddShadow(badge, new Color(0f, 0f, 0f, 0.35f), 5f);
                var ic = UIKit.MakeIcon(badge.transform, icon, 66f, Theme.OnGold);
                UIKit.Place(ic.rectTransform, 66f, 66f);
            }

            var t = UIKit.MakeLabel(rim.transform, title, 52, Theme.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.AddShadow(t);
            Body = rt;

            SlideIn.Play(rt, new Vector2(0f, -40f), 0.22f);
        }

        public static Modal Open(Transform layer, string title, string icon = null, bool dismissable = true)
        {
            var modal = new Modal(layer, title, icon, dismissable);
            modal._root.transform.SetAsLastSibling();
            return modal;
        }

        public void Close()
        {
            if (_root != null) UnityEngine.Object.Destroy(_root);
        }

        /// <summary>Evet/Hayır sorusu. Evet'e basılırsa pencere kapanır ve onYes çalışır.</summary>
        public static Modal Confirm(Transform layer, string title, string message, string yesLabel, ButtonStyle yesStyle,
            Action onYes, string icon = null)
        {
            var modal = Open(layer, title, icon);
            UIKit.MakeLabel(modal.Body, message, 36, Theme.TextSoft, TextAnchor.MiddleCenter);
            UIKit.MakeSpacer(modal.Body, 6f);
            var row = UIKit.MakeRow(modal.Body, 20f, true);
            var no = UIKit.MakeButton(row, "Vazgeç", ButtonStyle.Dark, modal.Close, "x", 120f, 40);
            UIKit.EqualWidth(no);
            var yes = UIKit.MakeButton(row, yesLabel, yesStyle, () =>
            {
                modal.Close();
                onYes?.Invoke();
            }, "check", 120f, 40);
            UIKit.EqualWidth(yes);
            return modal;
        }
    }
}
