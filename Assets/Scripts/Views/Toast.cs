using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>Ekranın üstünde birkaç saniye görünüp kaybolan kısa bildirim.</summary>
    public sealed class Toast : MonoBehaviour
    {
        private const float Duration = 2.6f;
        private const float FadeTime = 0.35f;

        private CanvasGroup _group;
        private Image _background;
        private Text _text;
        private float _timeLeft;

        public static Toast Create(Transform parent)
        {
            var bg = UIKit.MakePanel(parent, Theme.SurfaceAlt, 30f, "Toast");
            var rt = bg.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(40f, 0f);
            rt.offsetMax = new Vector2(-40f, 0f);
            rt.anchoredPosition = new Vector2(0f, -230f);

            var layout = UIKit.VStack(bg.gameObject, 0f, 30);
            layout.childAlignment = TextAnchor.MiddleCenter;
            var fitter = bg.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var toast = bg.gameObject.AddComponent<Toast>();
            toast._background = bg;
            toast._group = bg.gameObject.AddComponent<CanvasGroup>();
            toast._group.blocksRaycasts = false;
            toast._group.interactable = false;
            toast._text = UIKit.MakeLabel(bg.transform, "", Theme.FontBody, Theme.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            bg.gameObject.SetActive(false);
            return toast;
        }

        public void Show(string message, bool success)
        {
            if (string.IsNullOrEmpty(message)) return;
            _text.text = message;
            _background.color = success ? Color.Lerp(Theme.Positive, Theme.Surface, 0.25f) : Color.Lerp(Theme.Negative, Theme.Surface, 0.2f);
            _timeLeft = Duration;
            _group.alpha = 1f;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
        }

        private void Update()
        {
            if (_timeLeft <= 0f) return;
            _timeLeft -= Time.unscaledDeltaTime;
            _group.alpha = Mathf.Clamp01(_timeLeft / FadeTime);
            if (_timeLeft <= 0f) gameObject.SetActive(false);
        }
    }
}
