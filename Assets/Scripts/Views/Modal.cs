using System;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>Ekranı karartan, ortada kart gösteren açılır pencere (menü, onay soruları).</summary>
    public sealed class Modal
    {
        private readonly GameObject _root;

        /// <summary>Pencerenin içeriği buraya eklenir (alt alta dizilir).</summary>
        public RectTransform Body { get; }

        private Modal(Transform layer, string title)
        {
            var dim = UIKit.MakePanel(layer, Theme.Overlay, 0f, "Modal");
            dim.raycastTarget = true; // arkadaki butonlara tıklanmasın
            UIKit.Stretch(dim.rectTransform);
            _root = dim.gameObject;

            var card = UIKit.MakePanel(dim.transform, Theme.Surface, Theme.CardRadius, "Dialog");
            card.raycastTarget = true;
            var rt = card.rectTransform;
            rt.anchorMin = new Vector2(0f, 0.5f);
            rt.anchorMax = new Vector2(1f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(60f, 0f);
            rt.offsetMax = new Vector2(-60f, 0f);
            UIKit.VStack(card.gameObject, 22f, 44);
            var fitter = card.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            UIKit.MakeLabel(card.transform, title, Theme.FontTitle, Theme.Accent, TextAnchor.MiddleCenter, FontStyle.Bold);
            Body = card.rectTransform;
        }

        public static Modal Open(Transform layer, string title)
        {
            var modal = new Modal(layer, title);
            modal._root.transform.SetAsLastSibling();
            return modal;
        }

        public void Close()
        {
            if (_root != null) UnityEngine.Object.Destroy(_root);
        }

        /// <summary>Evet/Hayır sorusu. Evet'e basılırsa onYes çalışır.</summary>
        public static void Confirm(Transform layer, string title, string message, string yesLabel, Color yesColor, Action onYes)
        {
            var modal = Open(layer, title);
            UIKit.MakeLabel(modal.Body, message, Theme.FontBody, Theme.Text, TextAnchor.MiddleCenter);
            UIKit.MakeSpacer(modal.Body, 8f);
            var row = UIKit.MakeRow(modal.Body, 20f, true);
            UIKit.MakeButton(row, "Vazgeç", Theme.Neutral, modal.Close);
            UIKit.MakeButton(row, yesLabel, yesColor, () =>
            {
                modal.Close();
                onYes?.Invoke();
            });
        }
    }
}
