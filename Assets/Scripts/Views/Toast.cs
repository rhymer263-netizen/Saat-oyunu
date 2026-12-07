using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>Üst bilgi çubuğunun hemen altında birkaç saniye görünüp kaybolan kısa bildirim.</summary>
    public sealed class Toast : MonoBehaviour
    {
        private const float Width = 920f;
        private const float Duration = 2.6f;
        private const float FadeTime = 0.35f;
        private const float DropTime = 0.18f;
        private const float DropDistance = 36f;

        private static readonly Color Fill = new Color(0.07f, 0.055f, 0.045f, 0.95f);

        private RectTransform _rt;
        private CanvasGroup _group;
        private Image _border;
        private Image _badge;
        private Image _icon;
        private Text _text;
        private float _top = 230f;
        private float _timeLeft;
        private float _age;

        public static Toast Create(Transform parent)
        {
            var bg = UIKit.MakePanel(parent, Fill, 44f, "Toast");
            var toast = bg.gameObject.AddComponent<Toast>();
            toast._rt = bg.rectTransform;
            toast._rt.anchorMin = toast._rt.anchorMax = new Vector2(0.5f, 1f);
            toast._rt.pivot = new Vector2(0.5f, 1f);
            toast._rt.sizeDelta = new Vector2(Width, 0f);
            toast._border = UIKit.MakeOutline(bg.transform, Theme.ChipBorder, 44f);

            var row = UIKit.HStack(bg.gameObject, 20f, 0, TextAnchor.MiddleLeft);
            row.padding = new RectOffset(18, 36, 18, 18);
            UIKit.FitContent(bg.gameObject, false, true);

            toast._badge = UIKit.MakeCircle(bg.transform, Theme.Positive, "Badge");
            UIKit.FixedSize(toast._badge.gameObject, 72f, 72f);
            toast._icon = UIKit.MakeIcon(toast._badge.transform, "check", 44f, Theme.Text);
            UIKit.Place(toast._icon.rectTransform, 44f, 44f);

            toast._text = UIKit.MakeLabel(bg.transform, "", Theme.FontBody, Theme.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.SetLayout(toast._text.gameObject, flexibleWidth: 1f);
            UIKit.AddShadow(toast._text, null, 2f);

            toast._group = bg.gameObject.AddComponent<CanvasGroup>();
            toast._group.blocksRaycasts = false;
            toast._group.interactable = false;
            bg.gameObject.SetActive(false);
            return toast;
        }

        /// <summary>Bildirimin üst kenarı (tuvalin tepesinden; üst bilgi çubuğunun altı).</summary>
        public void SetTop(float y)
        {
            _top = y;
            if (_rt != null) Apply();
        }

        public void Show(string message, bool success)
        {
            if (string.IsNullOrEmpty(message)) return;
            _text.text = message;
            var accent = success ? Theme.Positive : Theme.Negative;
            _badge.color = accent;
            _border.color = Theme.WithAlpha(accent, 0.75f);
            _icon.sprite = Art.Icon(success ? "check" : "warning");
            _icon.enabled = _icon.sprite != null;
            _timeLeft = Duration;
            _age = 0f;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            Apply();
        }

        private void Update()
        {
            if (_timeLeft <= 0f) return;
            float dt = Time.unscaledDeltaTime;
            _timeLeft -= dt;
            _age += dt;
            Apply();
            if (_timeLeft <= 0f) gameObject.SetActive(false);
        }

        private void Apply()
        {
            // Yukarıdan hafifçe düşerek gelir, sonunda solarak kaybolur.
            float drop = Mathf.Clamp01(_age / DropTime);
            drop = 1f - (1f - drop) * (1f - drop);
            _rt.anchoredPosition = new Vector2(0f, -_top + DropDistance * (1f - drop));
            if (_group != null) _group.alpha = Mathf.Min(drop, Mathf.Clamp01(_timeLeft / FadeTime));
        }
    }
}
