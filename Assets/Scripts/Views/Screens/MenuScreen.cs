using System;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Ana menü, oyunun giriş ekranı: oyun açılınca ilk bu ekran gelir; oyunda üst çubuktaki menü düğmesi ve geri tuşu
    /// da buraya getirir. Akşam vakti saatçi dükkânının önü (Menu/title_bg; TitleScene ile canlanır), üstte oyunun
    /// logosu, altta DÜKKÂNA GİR ile Başarımlar, Koleksiyon ve Ayarlar. Başarımlar ve Ayarlar sahnenin üstünde
    /// aşağıdan açılan bir pencerede gösterilir (MenuScreen.Pages.cs). Menüdeyken üst bilgi çubuğu ve sekmeler gizlenir.
    /// </summary>
    public sealed partial class MenuScreen : ScreenView
    {
        private enum Sheet
        {
            None,
            Achievements,
            Settings,
        }

        private const float SceneWidth = 1080f;
        private const float SceneHeight = 2340f;
        private static readonly Color SkyTop = new Color32(0x0B, 0x10, 0x30, 0xFF); // çizimin en üstündeki renk

        // Logo: 1000 x 600 çizim, ekranda LogoWidth genişliğinde. Kısa ekranlarda küçülür (FitScale) ki dükkânın
        // vitrini logoyla düğmelerin arasında görünsün: 2340 boyda tam, 1920 boyda yaklaşık dörtte üç.
        private const float LogoWidth = 900f;
        private const float LogoTop = 30f;
        private const float LogoFitHeight = 1740f;
        private const float LogoFitBottom = 600f;

        private const float RoundSize = 132f;   // alttaki yuvarlak düğmeler
        private const float RoundBlock = 186f;  // daire + altındaki yazı
        private const float RoundGap = 280f;    // düğme merkezleri arası
        private const float EnterWidth = 740f;
        private const float EnterHeight = 150f;
        private static readonly Color RoundFace = new Color(0.12f, 0.085f, 0.06f, 0.97f);

        private const float LaunchFade = 0.9f;
        private static float _launchedAt = -1f; // oyunun açıldığı an: menü siyahtan açılır (sadece ilk sefer)

        private Sheet _sheet = Sheet.None;
        private float _shownAt = -1f;       // menünün açıldığı an: logo ve düğmeler kayarak gelir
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

            // Çizimin üstünde kalan boşluk (çok uzun ekranlar) gökyüzünün rengiyle dolar.
            var sky = UIKit.MakeImage(root, null, SkyTop, "Sky");
            UIKit.Stretch(sky.rectTransform);
            var scene = UIKit.MakeArt(root, "Menu/title_bg", "Scene");
            UIKit.PlaceBottom(scene.rectTransform, 0f, 0f, SceneWidth, SceneHeight);

            RectTransform logo, shine;
            BuildLogo(root, host.TopInset, out logo, out shine);
            TitleScene.Attach(scene.rectTransform, logo, shine);
            BuildActions(root);

            if (_sheet != Sheet.None) BuildSheet(host);

            if (now - _launchedAt < LaunchFade)
            {
                var fade = UIKit.MakeImage(root, null, Color.black, "LaunchFade");
                UIKit.Stretch(fade.rectTransform);
                FadeAway.Play(fade, _launchedAt, LaunchFade);
            }
        }

        // ------------------------------------------------------------------
        //  Logo ve düğmeler
        // ------------------------------------------------------------------

        /// <summary>Logo: arkasında yumuşak bir gölge; maskesinin içinde arada bir ışık geçer (TitleScene).</summary>
        private void BuildLogo(RectTransform root, float topInset, out RectTransform logo, out RectTransform shine)
        {
            float height = LogoWidth * 0.6f;
            var holder = UIKit.MakeRect("Logo", root);
            UIKit.PlaceTop(holder, 0f, topInset + LogoTop, LogoWidth, height);
            FitScale.Attach(holder, LogoFitHeight, LogoFitBottom, 0f);

            var shade = UIKit.MakeArt(holder, "UI/glow", "Shade");
            shade.color = new Color(0.02f, 0.01f, 0.05f, 0.5f);
            UIKit.Place(shade.rectTransform, LogoWidth * 1.1f, height * 1.2f);

            var image = UIKit.MakeArt(holder, "Menu/logo", "Image");
            UIKit.Stretch(image.rectTransform);
            logo = image.rectTransform;

            shine = null;
            var face = UIKit.MakeArt(image.transform, "Menu/logo_face", "Face");
            UIKit.Stretch(face.rectTransform);
            if (face.sprite != null)
            {
                face.gameObject.AddComponent<Mask>().showMaskGraphic = false;
                var glint = UIKit.MakeArt(face.transform, "UI/glow", "Shine");
                glint.color = new Color(1f, 0.98f, 0.9f, 0.65f);
                shine = glint.rectTransform;
            }
            Intro(holder, new Vector2(0f, 70f), 0.55f, 0.05f);
        }

        /// <summary>Altta: büyük DÜKKÂNA GİR, altında Başarımlar / Koleksiyon / Ayarlar.</summary>
        private void BuildActions(RectTransform root)
        {
            var g = Game;
            var s = g.State;
            float bottom = Ui.BottomInset + 30f;

            var row = UIKit.MakeRect("Actions", root);
            UIKit.PlaceBottom(row, 0f, bottom, RoundGap * 2f + 240f, RoundBlock);
            RoundAction(row, -RoundGap, "trophy", "Başarımlar", g.UnclaimedAchievements, () => OpenSheet(Sheet.Achievements), 0.3f);
            RoundAction(row, 0f, "museum", "Koleksiyon", 0, OpenCollection, 0.38f);
            RoundAction(row, RoundGap, "gear", "Ayarlar", 0, () => OpenSheet(Sheet.Settings), 0.46f);

            var shop = g.ActiveShop;
            bool fresh = s.day <= 1 && s.stats.customersServed == 0;
            string sub = (fresh ? "İlk gün" : s.day + ". gün") + " · " + shop.District.Name;
            var enter = UIKit.MakeButton(root, "DÜKKÂNA GİR", ButtonStyle.Gold, EnterShop, "play", EnterHeight, 54, sub);
            var rt = (RectTransform)enter.transform;
            UIKit.PlaceBottom(rt, 0f, bottom + RoundBlock + 36f, EnterWidth, EnterHeight);
            UIKit.AddShadow(enter.targetGraphic, new Color(0f, 0f, 0f, 0.5f), 10f);
            Pulse.Attach(enter, 0.016f, 2.6f);
            Intro(rt, new Vector2(0f, -110f), 0.45f, 0.18f);
        }

        /// <summary>Pirinç kenarlı yuvarlak düğme, altında adı; badge &gt; 0 ise sağ üstte kırmızı sayı.</summary>
        private void RoundAction(RectTransform row, float x, string icon, string label, int badge, Action onClick, float delay)
        {
            var holder = UIKit.MakeRect(label, row);
            UIKit.PlaceBottom(holder, x, 0f, 240f, RoundBlock);

            var shadow = UIKit.MakeCircle(holder, new Color(0f, 0f, 0f, 0.5f), "Shadow");
            UIKit.PlaceTop(shadow.rectTransform, 0f, 10f, RoundSize + 8f, RoundSize + 8f);
            var rim = UIKit.MakeCircle(holder, Theme.Brass, "Rim");
            UIKit.PlaceTop(rim.rectTransform, 0f, 0f, RoundSize, RoundSize);
            var edge = UIKit.MakeImage(rim.transform, Sprites.Ring, Theme.WithAlpha(Theme.GoldLight, 0.9f), "Edge");
            UIKit.Stretch(edge.rectTransform);
            var face = UIKit.MakeCircle(rim.transform, RoundFace, "Face");
            UIKit.Stretch(face.rectTransform, 10f, 10f, 10f, 10f);
            var gloss = UIKit.MakeCircle(face.transform, new Color(1f, 1f, 1f, 0.07f), "Gloss");
            UIKit.Stretch(gloss.rectTransform, 10f, 10f, 4f, RoundSize * 0.42f);
            var bezel = UIKit.MakeImage(face.transform, Sprites.Ring, Theme.WithAlpha(Theme.Brass, 0.45f), "Bezel");
            UIKit.Stretch(bezel.rectTransform, 6f, 6f, 6f, 6f);
            var ic = UIKit.MakeIcon(rim.transform, icon, 62f, Theme.GoldLight);
            UIKit.Place(ic.rectTransform, 62f, 62f);
            UIKit.AddShadow(ic, new Color(0f, 0f, 0f, 0.55f), 3f);

            var text = UIKit.MakeBold(holder, label, 30, Theme.TextWarm, TextAnchor.MiddleCenter);
            UIKit.PlaceBottom(text.rectTransform, 0f, 0f, 240f, 42f);
            UIKit.AddShadow(text, new Color(0f, 0f, 0f, 0.9f), 3f);

            if (badge > 0)
            {
                var dot = UIKit.MakeCircle(rim.transform, Theme.Negative, "Count");
                UIKit.Set(dot.rectTransform, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(-14f, -14f), new Vector2(56f, 56f));
                var ring = UIKit.MakeImage(dot.transform, Sprites.Ring, Theme.Text, "Ring");
                UIKit.Stretch(ring.rectTransform);
                var n = UIKit.MakeBold(dot.transform, badge > 9 ? "9+" : badge.ToString(), 28, Theme.Text, TextAnchor.MiddleCenter);
                UIKit.Stretch(n.rectTransform);
                Pulse.Attach(dot, 0.1f, 1.2f);
            }

            UIKit.AddButton(rim, onClick);
            Intro(holder, new Vector2(0f, -80f), 0.4f, delay);
        }

        /// <summary>
        /// Menü açılırken kayarak gelme. Süre menünün açıldığı andan sayılır: ekran bu sırada yeniden çizilse de
        /// hareket kaldığı yerden sürer.
        /// </summary>
        private void Intro(RectTransform rt, Vector2 from, float duration, float delay)
        {
            float elapsed = Time.unscaledTime - _shownAt;
            if (elapsed >= delay + duration) return;
            SlideIn.Play(rt, from, duration, delay - elapsed);
        }

        private void EnterShop()
        {
            Sfx.Play(Sfx.Kind.Ding, 0.6f);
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
