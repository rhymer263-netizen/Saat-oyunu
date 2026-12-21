using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// İlk günler rehberinin şeridi: sekmelerin hemen üstünde şimdiki küçük görev ve harçlığı. Dokununca el yolu
    /// gösterir. Görev yapılınca yeşile döner, harçlık kasaya girer, sıradaki görev gelir. Her sabah o günün
    /// görevlerini gösteren küçük bir kart açılır.
    /// </summary>
    public sealed class GuideStrip : MonoBehaviour
    {
        public const float Height = 104f;
        private const float ClaimDelay = 1.3f; // "TAMAM!" bu kadar görünür
        private const float LookAround = 4f;   // yeni yere girince el hemen başka yere çağırmasın

        private GameUI _ui;
        private Image _bg;
        private Image _badge;
        private Image _icon;
        private Text _title;
        private Text _why;
        private Text _reward;
        private string _shown;     // ekrandaki görev
        private bool _ready;
        private float _readyT;
        private float _quiet;      // bu süre boyunca el çıkmaz
        private bool _asked;       // oyuncu şeride dokundu: pazarlık sürerken bile göster

        public static GuideStrip Create(Transform parent, GameUI ui)
        {
            var bg = UIKit.MakeImage(parent, null, Theme.Hex(0x3A2A1C), "GuideStrip");
            bg.raycastTarget = true;
            var s = bg.gameObject.AddComponent<GuideStrip>();
            s._ui = ui;
            s._bg = bg;
            var line = UIKit.MakeImage(bg.transform, null, Theme.Brass, "Line");
            UIKit.DockTop(line.rectTransform, 4f);

            s._badge = UIKit.MakeCircle(bg.transform, Theme.Gold, "Badge");
            Left(s._badge.rectTransform, 26f, 72f, 72f);
            s._icon = UIKit.MakeIcon(s._badge.transform, "shop", 46f, Theme.OnGold);
            UIKit.Place(s._icon.rectTransform, 46f, 46f);

            s._title = UIKit.MakeBold(bg.transform, "", 36, Theme.TextWarm, TextAnchor.MiddleLeft);
            Left(s._title.rectTransform, 118f, 660f, 46f, 18f);
            s._why = UIKit.MakeLabel(bg.transform, "", 26, Theme.TextMuted);
            Left(s._why.rectTransform, 118f, 660f, 36f, -22f);

            var coin = UIKit.MakeIcon(bg.transform, "coin", 50f, Color.white);
            Right(coin.rectTransform, 212f, 50f, 50f);
            s._reward = UIKit.MakeBold(bg.transform, "", 34, Theme.GoldLight, TextAnchor.MiddleLeft);
            Right(s._reward.rectTransform, 20f, 184f, 50f);

            UIKit.AddButton(bg, s.Tapped);
            bg.gameObject.SetActive(false);
            return s;
        }

        private static void Left(RectTransform rt, float x, float w, float h, float y = 0f)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(x, y);
        }

        private static void Right(RectTransform rt, float x, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(-x, 0f);
        }

        /// <summary>Şimdiki göreve göre çizer; şerit görünüyorsa true.</summary>
        public bool Refresh()
        {
            var g = _ui.Game;
            var q = _ui.CurrentPlace == GameUI.Place.Menu || g.NeedsShopName ? null : g.CurrentGuide;
            gameObject.SetActive(q != null);
            if (q == null)
            {
                _shown = null;
                _ready = false;
                Tutorial.SetLead(null, null);
                return false;
            }
            bool ready = g.GuideReady;
            if (q.Id != _shown)
            {
                _shown = q.Id;
                _readyT = 0f;
                _asked = false;
                SlideIn.Play((RectTransform)_title.transform, new Vector2(80f, 0f), 0.3f);
            }
            if (ready && !_ready)
            {
                _readyT = 0f;
                Sfx.Play(Sfx.Kind.Star, 0.6f, 1.1f);
            }
            _ready = ready;
            _bg.color = ready ? Theme.Hex(0x23633A) : Theme.Hex(0x3A2A1C);
            _badge.color = ready ? Theme.Positive : Theme.Gold;
            _icon.sprite = Art.Icon(ready ? "check" : q.Icon);
            _title.text = q.Title;
            _why.text = ready ? "Tamamdır!" : q.Why;
            _reward.text = "+" + Money.Format(q.Reward);
            return true;
        }

        private void Tapped()
        {
            if (_ready)
            {
                Claim();
                return;
            }
            _asked = true;
            _quiet = 0f;
        }

        private void Claim()
        {
            var g = _ui.Game;
            if (!g.ClaimGuide().Ok) return;
            Sfx.Play(Sfx.Kind.Ding, 0.8f);
            _quiet = LookAround;
            if (!g.GuideOn) _ui.ShowMessage("Dükkânı artık tanıyorsun. Bundan sonrası sende usta!", true);
            else if (g.CurrentGuide == null) _ui.ShowMessage("Bugünlük bu kadar. Yarın yeni görevler var.", true);
        }

        /// <summary>GameUI her karede çağırır (şerit gizliyken de: sabah kartı).</summary>
        public void Tick(bool overlayBusy)
        {
            var g = _ui.Game;
            if (!g.GuideOn) return;
            if (!overlayBusy && !Tutorial.Busy) MorningCard();
            if (!gameObject.activeSelf || _shown == null) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (_quiet > 0f && !overlayBusy) _quiet -= dt;
            if (_ready)
            {
                Tutorial.SetLead(null, null);
                if (overlayBusy) return; // pencere / mini oyun kapanınca
                _readyT += dt;
                if (_readyT >= ClaimDelay) Claim();
                return;
            }
            var q = Onboarding.Get(_shown);
            // Müşteri tezgâhtayken el araya girmez (şeride dokunduysa gösterir)
            bool bargaining = _ui.CurrentPlace == GameUI.Place.Shop && g.Phase == DayPhase.Open && g.Current != null && g.Current.IsOpen;
            bool show = q != null && _quiet <= 0f && (_asked || !bargaining);
            Tutorial.SetLead(show ? q.Path : null, _ui.AtTab);
        }

        /// <summary>Rehber sürerken her sabah: bugün ne yapacağız (iki üç satır).</summary>
        private void MorningCard()
        {
            var g = _ui.Game;
            int day = g.State.day;
            if (day > Onboarding.Days || g.Phase != DayPhase.Morning || g.NeedsShopName || _ui.CurrentPlace != GameUI.Place.Shop) return;
            string mark = "gun" + day;
            if (g.GuideMarked(mark)) return;
            g.GuideVisit(mark);
            var modal = Modal.Open(_ui.OverlayLayer, day + ". GÜN", "sun", false);
            UIKit.MakeLabel(modal.Body, day == 1 ? "Hayırlı olsun! Bugün seninle:" : "Bugün seninle:", 34, Theme.TextSoft, TextAnchor.MiddleCenter);
            foreach (var q in Onboarding.All)
            {
                if (q.Day != day || g.State.guideDone.Contains(q.Id) || !q.Can(g)) continue;
                var row = UIKit.MakeRow(modal.Body, 22f);
                UIKit.MakeIcon(row, q.Icon, 64f, Theme.GoldLight);
                UIKit.MakeBold(row, q.Title, 40, Theme.TextWarm);
            }
            UIKit.MakeButton(modal.Body, "HADİ BAKALIM", ButtonStyle.Green, modal.Close, "check", 120f, 42);
        }
    }
}
