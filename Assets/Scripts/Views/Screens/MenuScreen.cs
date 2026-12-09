using System;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Ana menü, oyunun giriş ekranı: oyun açılınca ilk bu ekran gelir; oyunda üst çubuktaki menü düğmesi ve geri tuşu
    /// da buraya getirir. Bilerek sade: koyu yeşil düz zemin, ortada oyunun adı (Menu/title, Tools/ArtGen/title-art.js),
    /// altında ince bir çizgi ve gün/semt; aşağıda dört düğme: Dükkâna gir, Başarımlar, Koleksiyon, Ayarlar.
    /// Başarımlar ve Ayarlar aşağıdan açılan bir pencerede gösterilir (MenuScreen.Pages.cs). Menüdeyken üst bilgi
    /// çubuğu ve sekmeler gizlenir.
    /// </summary>
    public sealed partial class MenuScreen : ScreenView
    {
        private enum Sheet
        {
            None,
            Achievements,
            Settings,
        }

        // Renkler: koyu yeşil zemin, krem yazı, pirinç çizgi
        private static readonly Color Ground = new Color32(0x1F, 0x2E, 0x29, 0xFF);
        private static readonly Color Cream = new Color32(0xEC, 0xE3, 0xCF, 0xFF);     // title-art.js'teki başlık rengi
        private static readonly Color Muted = new Color32(0x93, 0xA3, 0x9A, 0xFF);
        private static readonly Color Rule = new Color32(0xB4, 0x9B, 0x68, 0xFF);
        private static readonly Color PillFill = new Color32(0x24, 0x35, 0x2F, 0xFF);
        private static readonly Color PillRing = new Color32(0x50, 0x5F, 0x57, 0xFF);
        private static readonly Color BadgeRed = new Color32(0xC9, 0x58, 0x4A, 0xFF);

        private const float TitleWidth = 1000f;  // Menu/title çiziminin ekrandaki boyu
        private const float TitleHeight = 240f;
        private const float PillWidth = 640f;
        private const float PillHeight = 120f;
        private const float PillGap = 30f;
        private const float ButtonsBottom = 110f; // en alttaki düğmenin güvenli alanın altından uzaklığı

        private const float LaunchFade = 0.8f;
        private static float _launchedAt = -1f; // oyunun açıldığı an: menü siyahtan açılır (sadece ilk sefer)

        private Sheet _sheet = Sheet.None;
        private float _shownAt = -1f;       // menünün açıldığı an: yazı ve düğmeler yavaşça belirir
        private float _sheetOpenedAt = -1f;  // pencerenin açıldığı an: aşağıdan kayarak gelir

        public MenuScreen(GameUI ui) : base(ui)
        {
        }

        public override string StateKey => "menu|" + _sheet;

        public override void OnShow()
        {
            _sheet = Sheet.None;
            _shownAt = Time.unscaledTime;
        }

        /// <summary>Açık pencere varsa kapatır (geri tuşu). Pencere yoksa false.</summary>
        public bool Back()
        {
            if (_sheet == Sheet.None) return false;
            CloseSheet();
            return true;
        }

        public override void Build(ScreenHost host)
        {
            var root = host.Root;
            float now = Time.unscaledTime;
            if (_shownAt < 0f) _shownAt = now;
            if (_launchedAt < 0f) _launchedAt = now;

            var ground = UIKit.MakeImage(root, null, Ground, "Ground");
            UIKit.Stretch(ground.rectTransform);

            float buttonsTop = BuildButtons(root);
            BuildTitle(root, host.TopInset, buttonsTop);

            if (_sheet != Sheet.None) BuildSheet(host);

            if (now - _launchedAt < LaunchFade)
            {
                var fade = UIKit.MakeImage(root, null, Color.black, "LaunchFade");
                UIKit.Stretch(fade.rectTransform);
                FadeAway.Play(fade, _launchedAt, LaunchFade);
            }
        }

        /// <summary>
        /// Oyunun adı, altında kısa bir çizgi ve gün/semt. Düğmelerin üstünde kalan alanın ortasında durur (uzun ve kısa
        /// ekranda da ortada).
        /// </summary>
        private void BuildTitle(RectTransform root, float topInset, float buttonsTop)
        {
            var area = UIKit.MakeRect("Upper", root);
            UIKit.Stretch(area, 0f, 0f, topInset, buttonsTop);

            var block = UIKit.MakeRect("Title", area);
            UIKit.Place(block, TitleWidth, 340f, 0f, 30f);

            var title = UIKit.MakeArt(block, "Menu/title", "Name");
            UIKit.PlaceTop(title.rectTransform, 0f, 0f, TitleWidth, TitleHeight);
            if (title.sprite == null)
            {
                // Çizim yoksa (üretilmemişse) düz yazı
                var plain = UIKit.MakeLabel(block, GameInfo.Title, 120, Cream, TextAnchor.MiddleCenter);
                UIKit.PlaceTop(plain.rectTransform, 0f, 0f, TitleWidth, TitleHeight);
            }

            var rule = UIKit.MakeImage(block, null, Rule, "Rule");
            UIKit.PlaceTop(rule.rectTransform, 0f, TitleHeight + 6f, 110f, 2f);

            var s = Game.State;
            bool fresh = s.day <= 1 && s.stats.customersServed == 0;
            string info = (fresh ? "İlk gün" : s.day + ". gün") + "  ·  " + Game.ActiveShop.District.Name;
            var sub = UIKit.MakeLabel(block, info, 32, Muted, TextAnchor.MiddleCenter);
            UIKit.PlaceTop(sub.rectTransform, 0f, TitleHeight + 36f, TitleWidth, 50f);

            Appear(block, 0f, 0.8f);
        }

        /// <summary>Alttaki dört düğme. Düğmelerin üst kenarının alttan yüksekliğini döndürür.</summary>
        private float BuildButtons(RectTransform root)
        {
            var g = Game;
            float y = Ui.BottomInset + ButtonsBottom;
            float step = PillHeight + PillGap;

            Pill(root, "Ayarlar", y, false, () => OpenSheet(Sheet.Settings), 0);
            Pill(root, "Koleksiyon", y + step, false, OpenCollection, 0);
            Pill(root, "Başarımlar", y + step * 2f, false, () => OpenSheet(Sheet.Achievements), g.UnclaimedAchievements);
            Pill(root, "Dükkâna gir", y + step * 3f, true, EnterShop, 0);
            return y + step * 3f + PillHeight;
        }

        /// <summary>Yuvarlak uçlu düğme: ana düğme krem dolgulu, ötekiler ince kenarlı. badge &gt; 0 ise sağda sayı.</summary>
        private void Pill(RectTransform root, string label, float y, bool primary, Action onClick, int badge)
        {
            float r = PillHeight * 0.5f;
            Image face;
            if (primary)
            {
                face = UIKit.MakePanel(root, Cream, r, label);
                UIKit.PlaceBottom(face.rectTransform, 0f, y, PillWidth, PillHeight);
            }
            else
            {
                var ring = UIKit.MakePanel(root, PillRing, r, label);
                UIKit.PlaceBottom(ring.rectTransform, 0f, y, PillWidth, PillHeight);
                face = UIKit.MakePanel(ring.transform, PillFill, r - 2f, "Face");
                UIKit.Stretch(face.rectTransform, 2f, 2f, 2f, 2f);
            }

            var text = UIKit.MakeLabel(face.transform, label, primary ? 40 : 36, primary ? Ground : Cream,
                TextAnchor.MiddleCenter, primary ? FontStyle.Bold : FontStyle.Normal);
            UIKit.Stretch(text.rectTransform);

            if (badge > 0)
            {
                var dot = UIKit.MakeCircle(face.transform, BadgeRed, "Count");
                UIKit.Set(dot.rectTransform, new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-58f, 0f), new Vector2(46f, 46f));
                var n = UIKit.MakeBold(dot.transform, badge > 9 ? "9+" : badge.ToString(), 26, Color.white, TextAnchor.MiddleCenter);
                UIKit.Stretch(n.rectTransform);
            }

            UIKit.AddButton(face, onClick);
            Appear(primary ? face.rectTransform : (RectTransform)face.transform.parent, 0.15f, 0.6f);
        }

        /// <summary>
        /// Menü açılırken yavaşça belirme (hafifçe yükselerek). Süre menünün açıldığı andan sayılır: ekran bu sırada
        /// yeniden çizilse de kaldığı yerden sürer.
        /// </summary>
        private void Appear(RectTransform rt, float delay, float duration)
        {
            float elapsed = Time.unscaledTime - _shownAt;
            if (elapsed >= delay + duration) return;
            SlideIn.Play(rt, new Vector2(0f, -14f), duration, delay - elapsed);
        }

        private void EnterShop()
        {
            Sfx.Play(Sfx.Kind.Click, 0.7f);
            Ui.GoTo(GameUI.Place.Shop);
        }

        private void OpenCollection()
        {
            Sfx.Play(Sfx.Kind.Click, 0.7f);
            CollectionScreen.BackToMenu = true;
            Ui.GoTo(GameUI.Place.Collection);
        }
    }
}
