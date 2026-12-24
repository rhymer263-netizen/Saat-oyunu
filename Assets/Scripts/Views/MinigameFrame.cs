using System;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Mini oyun penceresi: üstte başlık, tarif ve süre çubuğu (üç yıldız sınırı çubuğun üstünde işaretli), ortada oyun
    /// alanı, altta ilerleme, durum satırı ve bırakma düğmesi. Sonuç kartı ve yıldızların yanışı da burada.
    /// </summary>
    public sealed class MinigameFrame
    {
        public readonly GameObject Root;
        public readonly RectTransform Card;
        /// <summary>Oyun alanı; dokunmalar bu nesneye gelir.</summary>
        public readonly RectTransform Area;

        private const float BarWidth = 880f;

        private readonly Text _hint;
        private readonly Text _status;
        private readonly Image _time;
        private readonly Image _progress;
        private readonly RectTransform _mark;
        private readonly GameObject _timeBar, _clock;
        private readonly Image[] _stars = new Image[3];
        private bool _starsLit = true;
        private Image _mine, _theirs;
        private Text _rivalText;
        private readonly GameObject _progressBar;

        public MinigameFrame(Transform layer, string name, string title, string quitLabel, Action quit)
        {
            var root = UIKit.MakeRect(name, layer);
            UIKit.Stretch(root);
            root.SetAsLastSibling();
            Root = root.gameObject;
            var dim = UIKit.MakeImage(root, null, new Color(0f, 0f, 0f, 0.84f), "Dim");
            dim.raycastTarget = true;
            UIKit.Stretch(dim.rectTransform);

            var card = UIKit.MakePanel(root, Theme.Brass, 44f, "Card");
            card.raycastTarget = true;
            UIKit.StretchColumn(card.rectTransform, 24f, 90f, 90f);
            var inner = UIKit.MakePanel(card.transform, Theme.Panel, 38f, "Inner");
            UIKit.Stretch(inner.rectTransform, 6f, 6f, 6f, 6f);
            Card = inner.rectTransform;

            var area = UIKit.MakeImage(Card, null, new Color(0f, 0f, 0f, 0.001f), "Area");
            area.raycastTarget = true;
            Area = area.rectTransform;
            UIKit.Stretch(Area, 0f, 0f, 250f, 190f);

            var head = UIKit.MakeLabel(Card, title, 54, Theme.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.AddShadow(head);
            UIKit.PlaceTop(head.rectTransform, 0f, 30f, 960f, 66f);
            _hint = UIKit.MakeLabel(Card, "", 28, Theme.TextSoft, TextAnchor.MiddleCenter);
            _hint.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.PlaceTop(_hint.rectTransform, 0f, 98f, 940f, 76f);

            // Süre çubuğu ve üç yıldız sınırı
            const float barX = 26f;
            var bar = UIKit.MakePanel(Card, Theme.Well, 14f, "TimeBar");
            UIKit.PlaceTop(bar.rectTransform, barX, 184f, BarWidth, 28f);
            _time = Fill(bar.transform, Theme.Gold);
            var clock = UIKit.MakeIcon(Card, "clock", 44f);
            UIKit.PlaceTop(clock.rectTransform, barX - BarWidth / 2f - 40f, 176f, 44f, 44f);
            _timeBar = bar.gameObject;
            _clock = clock.gameObject;
            _mark = UIKit.MakeRect("StarMark", bar.transform);
            _mark.anchorMin = _mark.anchorMax = new Vector2(0f, 0.5f);
            _mark.sizeDelta = Vector2.zero;
            var line = UIKit.MakeImage(_mark, null, Theme.Panel, "Line");
            line.raycastTarget = false;
            UIKit.Place(line.rectTransform, 6f, 36f);
            for (int i = 0; i < 3; i++)
            {
                _stars[i] = UIKit.MakeIcon(_mark, "star", 28f);
                UIKit.Place(_stars[i].rectTransform, 28f, 28f, 26f + i * 30f, -34f);
            }

            var pbar = UIKit.MakePanel(Card, Theme.Well, 11f, "ProgressBar");
            UIKit.PlaceBottom(pbar.rectTransform, 0f, 150f, 900f, 22f);
            _progress = Fill(pbar.transform, Theme.Positive);
            _progressBar = pbar.gameObject;
            _status = UIKit.MakeBold(Card, "", 31, Theme.TextWarm, TextAnchor.MiddleCenter);
            UIKit.PlaceBottom(_status.rectTransform, 0f, 100f, 960f, 44f);

            var button = UIKit.MakeButton(Card, quitLabel, ButtonStyle.Dark, quit, "x", 80f, 30);
            UIKit.PlaceBottom((RectTransform)button.transform, 0f, 14f, 400f, 80f);
            SlideIn.Play(card.rectTransform, new Vector2(0f, -40f), 0.22f);
        }

        /// <summary>Süresi olmayan oyunlar (döküm, makine kurma): süre çubuğu gizlenir, oyun alanı büyür.</summary>
        public void HideTime()
        {
            _timeBar.SetActive(false);
            _clock.SetActive(false);
            UIKit.Stretch(Area, 0f, 0f, 190f, 190f);
        }

        /// <summary>
        /// Kupada karşılaşma şeridi: solda sen, sağda rakip; ikinizin çubuğu ortaya doğru dolar. Alttaki ilerleme çubuğu
        /// yerine geçer.
        /// </summary>
        public void Versus(Rival rival)
        {
            const float top = 258f, face = 92f, width = 330f;
            UIKit.Stretch(Area, 0f, 0f, 366f, 160f);
            _progressBar.SetActive(false);
            UIKit.PlaceBottom(_status.rectTransform, 0f, 106f, 960f, 44f);
            var me = Faces.Round(Card, Faces.Player, face, Faces.PlayerBack, Expression.Happy);
            UIKit.PlaceTop(me, -424f, top, face, face);
            var other = Faces.Round(Card, rival.AsCustomer(), face, Faces.RivalBack, Expression.Happy);
            UIKit.PlaceTop(other, 424f, top, face, face);
            _mine = Side("SEN", -197f, TextAnchor.MiddleLeft, Theme.Positive);
            _theirs = Side(rival.Name, 197f, TextAnchor.MiddleRight, Theme.Hex(0xE0564A));
            var t = _theirs.rectTransform;
            t.anchorMin = new Vector2(1f, 0f);
            _rivalText = _sideText;
            var vs = UIKit.MakeBold(Card, "VS", 30, Theme.GoldLight, TextAnchor.MiddleCenter);
            UIKit.AddShadow(vs);
            UIKit.PlaceTop(vs.rectTransform, 0f, top + 42f, 60f, 40f);

            Image Side(string name, float x, TextAnchor align, Color color)
            {
                _sideText = UIKit.MakeBold(Card, name, 28, Theme.TextWarm, align);
                UIKit.PlaceTop(_sideText.rectTransform, x, top + 2f, width - 8f, 36f);
                var bar = UIKit.MakePanel(Card, Theme.Well, 14f, "SideBar");
                UIKit.PlaceTop(bar.rectTransform, x, top + 46f, width, 32f);
                return Fill(bar.transform, color);
            }
        }

        private Text _sideText;

        /// <summary>Şeritteki iki çubuk (0-1) ve rakibin üstündeki yazı.</summary>
        public void ShowVersus(float mine, float theirs, string rival)
        {
            if (_mine == null) return;
            _mine.rectTransform.anchorMax = new Vector2(Mathf.Clamp(mine, 0.04f, 1f), 1f);
            _theirs.rectTransform.anchorMin = new Vector2(1f - Mathf.Clamp(theirs, 0.04f, 1f), 0f);
            if (_rivalText.text != rival) _rivalText.text = rival;
        }

        private static Image Fill(Transform bar, Color color)
        {
            var fill = UIKit.MakePanel(bar, color, 11f, "Fill");
            fill.raycastTarget = false;
            var r = fill.rectTransform;
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
            return fill;
        }

        /// <summary>Her karede: tarif, durum, süre (üç yıldız için fast saniyeden önce bitmeli) ve ilerleme.</summary>
        public void Show(string hint, string status, float time, float limit, float fast, float progress)
        {
            if (_hint.text != hint) _hint.text = hint;
            if (_status.text != status) _status.text = status;
            float left = Mathf.Clamp01(1f - time / limit);
            _time.rectTransform.anchorMax = new Vector2(left, 1f);
            _time.color = left > 0.3f ? Theme.Gold : Theme.Negative;
            _progress.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(progress), 1f);
            _mark.anchoredPosition = new Vector2(BarWidth * Mathf.Clamp01(1f - fast / limit), 0f);
            bool lit = time < fast;
            if (lit == _starsLit) return;
            _starsLit = lit;
            foreach (var s in _stars) s.color = new Color(1f, 1f, 1f, lit ? 1f : 0.22f);
        }

        // ------------------------------------------------------------------
        //  Sonuç

        public struct Choice
        {
            public string Label;
            public string Icon;
            public ButtonStyle Style;
            public Action Do;

            public Choice(string label, string icon, ButtonStyle style, Action act)
            {
                Label = label;
                Icon = icon;
                Style = style;
                Do = act;
            }
        }

        /// <summary>Sonuç kartı: yıldızlar sırayla yanar, altında ne olduğu ve düğmeler.</summary>
        public static void Result(RectTransform parent, int stars, string title, Color color, string text, params Choice[] choices)
        {
            var shade = UIKit.MakeImage(parent, Sprites.Rounded, new Color(0f, 0f, 0f, 0.72f), "ResultShade");
            shade.type = Image.Type.Sliced;
            shade.raycastTarget = true;
            UIKit.Stretch(shade.rectTransform);

            var box = UIKit.MakePanel(parent, Theme.Brass, 40f, "Result");
            box.raycastTarget = true;
            UIKit.Place(box.rectTransform, 880f, 640f);
            var inner = UIKit.MakePanel(box.transform, Theme.Panel, 34f, "Inner");
            UIKit.Stretch(inner.rectTransform, 6f, 6f, 6f, 6f);
            StarReveal(inner.rectTransform, stars);

            var head = UIKit.MakeLabel(inner.transform, title, 56, color, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.AddShadow(head);
            UIKit.PlaceTop(head.rectTransform, 0f, 180f, 820f, 70f);
            var msg = UIKit.MakeLabel(inner.transform, text, 30, Theme.TextSoft, TextAnchor.UpperCenter);
            msg.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.PlaceTop(msg.rectTransform, 0f, 266f, 800f, 220f);

            float width = choices.Length > 1 ? 380f : 420f, step = width + 20f;
            for (int i = 0; i < choices.Length; i++)
            {
                var c = choices[i];
                var b = UIKit.MakeButton(inner.transform, c.Label, c.Style, c.Do, c.Icon, 96f, 36);
                UIKit.PlaceBottom((RectTransform)b.transform, (i - (choices.Length - 1) / 2f) * step, 36f, width, 96f);
            }
            SlideIn.Play(box.rectTransform, new Vector2(0f, -50f), 0.25f);
        }

        /// <summary>Puanın yıldızı (Repairs.Grade ile aynı eşikler).</summary>
        public static int StarsOf(double score) => score >= 0.9 ? 3 : score >= 0.7 ? 2 : score >= 0.4 ? 1 : 0;

        /// <summary>Yıldızlar sırayla, sesle ve parıltıyla yanar; 3 yıldızda konfeti.</summary>
        private static void StarReveal(RectTransform inner, int stars)
        {
            var fx = MinigameFx.Create(inner);
            var icons = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var icon = UIKit.MakeIcon(inner, "star", 120f, new Color(0f, 0f, 0f, 0.4f));
                UIKit.PlaceTop(icon.rectTransform, (i - 1) * 150f, i == 1 ? 34f : 60f, 120f, 120f);
                icons[i] = icon;
            }
            fx.BringToFront();
            float t = 0f;
            int lit = 0;
            var ticker = inner.gameObject.AddComponent<FrameTicker>();
            ticker.Tick = () =>
            {
                t += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                if (lit < stars && t >= 0.35f + lit * 0.35f)
                {
                    var icon = icons[lit];
                    icon.color = Theme.GoldLight;
                    icon.rectTransform.localScale = Vector3.one * 1.7f;
                    fx.Burst(icon.rectTransform.anchoredPosition, Theme.GoldLight, 16, 420f, 14f, -500f);
                    Sfx.Play(Sfx.Kind.Star, 0.9f, 1f + 0.14f * lit);
                    lit++;
                    if (lit == 3)
                    {
                        fx.Confetti();
                        Sfx.Play(Sfx.Kind.Fanfare, 0.8f);
                    }
                }
                foreach (var icon in icons)
                {
                    float sc = icon.rectTransform.localScale.x;
                    if (sc > 1f) icon.rectTransform.localScale = Vector3.one * Mathf.Max(1f, sc - Time.unscaledDeltaTime * 4f);
                }
            };
            if (stars == 0) Sfx.Play(Sfx.Kind.Buzz, 0.8f);
        }
    }
}
