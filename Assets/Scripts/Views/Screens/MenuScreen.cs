using System;
using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Ana menü, oyunun giriş ekranı: oyun açılınca ilk bu ekran gelir; oyunda üst çubuktaki menü düğmesi ve geri tuşu
    /// da buraya getirir. Arkada oyuncunun kendi dükkânı (duvar rengi, mobilyalar, kupalar), üstte oyunun adı
    /// (Menu/title), en altta tezgâh: camında vitrindeki saatler, ortasında yastıkta en değerli saat. Düğmeler ortada,
    /// saatlere asılan kâğıt fiyat etiketleri gibi (Menu/tag_big, Menu/tag_small; Tools/ArtGen/title-art.js): büyük
    /// etiket Dükkâna gir, altında küçük etiketler Başarımlar, Koleksiyon, Ayarlar. Başarımlar ve Ayarlar aşağıdan
    /// açılan bir pencerede gösterilir (MenuScreen.Pages.cs). Menüdeyken üst bilgi çubuğu ve sekmeler gizlenir.
    /// </summary>
    public sealed partial class MenuScreen : ScreenView
    {
        private enum Sheet
        {
            None,
            Achievements,
            Settings,
        }

        // Renkler: krem başlık, etiketlerde mürekkep rengi yazı
        private static readonly Color Cream = new Color32(0xEC, 0xE3, 0xCF, 0xFF);     // title-art.js'teki başlık rengi
        private static readonly Color Muted = Theme.TextMuted;
        private static readonly Color TopShade = new Color32(0x0A, 0x08, 0x06, 0xD0);  // başlığın arkasındaki karartma
        private static readonly Color PlayRed = new Color32(0x8A, 0x2E, 0x22, 0xFF);
        private static readonly Color TagIcon = new Color32(0x7A, 0x5A, 0x20, 0xFF);
        private static readonly Color BadgeRed = Theme.Negative;

        private const float TitleWidth = 1000f;  // Menu/title çiziminin ekrandaki boyu
        private const float TitleHeight = 240f;
        private const float TitleTop = 36f;      // başlığın güvenli alanın üstünden uzaklığı
        private const float TitleBlock = 300f;   // başlığın kapladığı yükseklik (etiketler bunun altında başlar)

        // Etiket çizimleri: gövde boyutu ve çevresindeki gölge payı (title-art.js'teki PAD_X/PAD_Y ile aynı)
        private const float TagPadX = 24f;
        private const float TagPadY = 40f;
        private const float BigTagWidth = 800f;
        private const float BigTagHeight = 160f;
        private const float SmallTagWidth = 276f;
        private const float SmallTagHeight = 104f;
        private const float SmallTagStep = 292f;
        private const float TagGap = 34f;
        private const float TagsHeight = BigTagHeight + TagGap + SmallTagHeight;

        // Tezgâh en altta; yastıktaki saat tezgâhın üstünde durur.
        private const float CounterBottom = 0f;
        private const float HeroWidth = 340f;
        private const float HeroTop = 722f;      // saatin tepesinin alttan yüksekliği (etiketler bunun üstünde kalır)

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

            var g = Game;
            // Çok uzun ekranda arka plan resminin üstünde kalan boşluk koyu görünsün (üstteki karartmayla birleşir).
            var ground = UIKit.MakeImage(root, null, Theme.Background, "Ground");
            UIKit.Stretch(ground.rectTransform);
            ShopBackdrop(root, g.ActiveShop, 1f, g.State.trophies, false);
            BuildCounter(root);
            BuildTitle(root, host.TopInset);
            BuildTags(root, host.TopInset);

            if (_sheet != Sheet.None) BuildSheet(host);

            if (now - _launchedAt < LaunchFade)
            {
                var fade = UIKit.MakeImage(root, null, Color.black, "LaunchFade");
                UIKit.Stretch(fade.rectTransform);
                FadeAway.Play(fade, _launchedAt, LaunchFade);
            }
        }

        // ------------------------------------------------------------------
        //  Sahne: tezgâh ve yastıktaki saat
        // ------------------------------------------------------------------

        /// <summary>En altta tezgâh (camında vitrindeki saatler) ve ortasında yastıkta en değerli saatimiz.</summary>
        private void BuildCounter(RectTransform root)
        {
            var g = Game;
            var hero = MostValuable(g.State.inventory);
            CounterWithStock(root, g.State.inventory, CounterBottom, hero != null ? hero.id : 0);
            CounterGlass(root, g.ActiveShop, CounterBottom);
            if (hero == null) return;

            float top = CounterBottom + CounterArtHeight; // tezgâhın üst kenarı
            var stand = UIKit.MakeRect("Hero", root);
            UIKit.Stretch(stand);

            var shadow = UIKit.MakeArt(stand, "UI/shadow", "HeroShadow");
            shadow.color = new Color(1f, 1f, 1f, 0.75f);
            shadow.raycastTarget = false;
            UIKit.PlaceBottom(shadow.rectTransform, 0f, top - 62f, 300f, 64f);

            float height = HeroWidth * WatchIcon.Aspect;
            var watch = WatchIcon.Create(stand, hero.Model, HeroWidth, hero.defects);
            UIKit.PlaceBottom(watch, 0f, top - 14f, HeroWidth, height);
            // Saate dokununca 3 boyutlu inceleme açılır.
            var img = watch.GetComponent<Image>();
            if (img != null)
            {
                img.raycastTarget = true;
                UIKit.AddButton(img, () => Watch3DViewer.Open(Ui.OverlayLayer, hero));
            }

            var pillow = UIKit.MakeArt(stand, "Shop/pillow", "Pillow");
            pillow.raycastTarget = false;
            UIKit.PlaceBottom(pillow.rectTransform, 0f, top - 42f, 282f, 88f);

            Appear(stand, 0.1f, 0.7f);
        }

        /// <summary>Vitrindeki en değerli saat (vitrin boşsa null).</summary>
        private static WatchItem MostValuable(List<WatchItem> inventory)
        {
            WatchItem best = null;
            foreach (var w in inventory)
            {
                if (w == null || w.Model == null) continue;
                if (best == null || w.MarketValue > best.MarketValue) best = w;
            }
            return best;
        }

        // ------------------------------------------------------------------
        //  Başlık
        // ------------------------------------------------------------------

        /// <summary>Üstte koyulaşan bir geçişin üstünde oyunun adı.</summary>
        private void BuildTitle(RectTransform root, float topInset)
        {
            var shade = UIKit.MakeImage(root, Sprites.FadeTop, TopShade, "TopShade");
            shade.raycastTarget = false;
            UIKit.DockTop(shade.rectTransform, topInset + 560f);

            var title = UIKit.MakeArt(root, "Menu/title", "Title");
            title.raycastTarget = false;
            UIKit.PlaceTop(title.rectTransform, 0f, topInset + TitleTop, TitleWidth, TitleHeight);
            if (title.sprite == null)
            {
                // Çizim yoksa (üretilmemişse) düz yazı
                title.enabled = false;
                var plain = UIKit.MakeLabel(title.transform, GameInfo.Title, 120, Cream, TextAnchor.MiddleCenter);
                UIKit.Stretch(plain.rectTransform);
            }
            else UIKit.AddShadow(title, new Color(0f, 0f, 0f, 0.6f), 4f);

            Appear(title.rectTransform, 0f, 0.8f);
        }

        // ------------------------------------------------------------------
        //  Etiket düğmeler
        // ------------------------------------------------------------------

        /// <summary>
        /// Başlıkla yastıktaki saatin arasında kalan alanın ortasında etiketler: büyük Dükkâna gir, altında üç küçük
        /// etiket. Etiketler hafif yamuk asılıdır.
        /// </summary>
        private void BuildTags(RectTransform root, float topInset)
        {
            var area = UIKit.MakeRect("Tags", root);
            UIKit.Stretch(area, 0f, 0f, topInset + TitleBlock, HeroTop);
            var group = UIKit.MakeRect("Group", area);
            UIKit.Place(group, 1080f, TagsHeight);

            var s = Game.State;
            bool fresh = s.day <= 1 && s.stats.customersServed == 0;
            string info = (fresh ? "İlk gün" : s.day + ". gün") + "  ·  " + Game.ActiveShop.District.Name;
            var big = Tag(group, true, 0f, TagsHeight * 0.5f - BigTagHeight * 0.5f, 2f, EnterShop);
            BigTagContent(big, info);
            Appear(big, 0.15f, 0.6f);

            float y = TagsHeight * 0.5f - BigTagHeight - TagGap - SmallTagHeight * 0.5f;
            var achievements = Tag(group, false, -SmallTagStep, y, -2f, () => OpenSheet(Sheet.Achievements));
            SmallTagContent(achievements, "trophy", "Başarımlar", Game.UnclaimedAchievements);
            var collection = Tag(group, false, 0f, y, 1.5f, OpenCollection);
            SmallTagContent(collection, "museum", "Koleksiyon", 0);
            var settings = Tag(group, false, SmallTagStep, y, -1.5f, () => OpenSheet(Sheet.Settings));
            SmallTagContent(settings, "gear", "Ayarlar", 0);
            Appear(achievements, 0.25f, 0.55f);
            Appear(collection, 0.3f, 0.55f);
            Appear(settings, 0.35f, 0.55f);
        }

        /// <summary>
        /// Bir etiket: gövdesi (dokunulan yer) x, y'de, rotation derece döndürülmüş; çizimi gövdenin çevresine gölge
        /// payıyla taşar. Basınca çizim koyulaşır.
        /// </summary>
        private static RectTransform Tag(RectTransform parent, bool big, float x, float y, float rotation, Action onClick)
        {
            float w = big ? BigTagWidth : SmallTagWidth;
            float h = big ? BigTagHeight : SmallTagHeight;
            var hit = UIKit.MakeImage(parent, null, Color.clear, big ? "BigTag" : "Tag");
            var rt = hit.rectTransform;
            UIKit.Place(rt, w, h, x, y);
            rt.localRotation = Quaternion.Euler(0f, 0f, rotation);

            var art = UIKit.MakeArt(rt, big ? "Menu/tag_big" : "Menu/tag_small", "Paper");
            art.raycastTarget = false;
            UIKit.Stretch(art.rectTransform, -TagPadX, -TagPadX, -TagPadY, -TagPadY);
            if (art.sprite == null) art.color = new Color32(0xF3, 0xEA, 0xD4, 0xFF); // çizim yoksa düz krem kutu

            var button = UIKit.AddButton(hit, () =>
            {
                Sfx.Play(Sfx.Kind.Click, 0.7f);
                onClick();
            });
            button.targetGraphic = art;

            // Yazının durduğu yer: sivri uçtaki delikten sonrası
            var content = UIKit.MakeRect("Content", rt);
            UIKit.Stretch(content, Mathf.Round(h * 0.32f) + 6f, 14f, 0f, 0f);
            return rt;
        }

        private static void BigTagContent(RectTransform tag, string info)
        {
            var content = (RectTransform)tag.Find("Content");
            var row = UIKit.HStack(content.gameObject, 18f, 0, TextAnchor.MiddleCenter);
            row.childControlHeight = false;
            UIKit.MakeIcon(content, "play", 48f, PlayRed);

            var col = UIKit.MakeRect("Labels", content);
            var v = UIKit.VStack(col.gameObject, -2f, 0, TextAnchor.MiddleCenter);
            v.childForceExpandWidth = false;
            UIKit.MakeBold(col, "DÜKKÂNA GİR", 52, Theme.Ink, TextAnchor.MiddleCenter);
            UIKit.MakeBold(col, info, 28, Theme.InkMuted, TextAnchor.MiddleCenter);
            col.sizeDelta = new Vector2(0f, 52f * 1.2f + 28f * 1.2f);
        }

        private static void SmallTagContent(RectTransform tag, string icon, string label, int badge)
        {
            var content = (RectTransform)tag.Find("Content");
            var row = UIKit.HStack(content.gameObject, 10f, 0, TextAnchor.MiddleCenter);
            row.childControlHeight = false;
            UIKit.MakeIcon(content, icon, 38f, TagIcon);
            var text = UIKit.MakeBold(content, label, 28, Theme.Ink, TextAnchor.MiddleCenter);
            UIKit.FitTextHeight(text, 28);

            if (badge <= 0) return;
            // Sağ üst köşede kırmızı sayı (alınmamış ödüller)
            var ring = UIKit.MakeCircle(tag, Theme.TextWarm, "Count");
            ring.raycastTarget = false;
            UIKit.Set(ring.rectTransform, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-12f, -8f), new Vector2(52f, 52f));
            var dot = UIKit.MakeCircle(ring.transform, BadgeRed, "Dot");
            dot.raycastTarget = false;
            UIKit.Stretch(dot.rectTransform, 3f, 3f, 3f, 3f);
            var n = UIKit.MakeBold(dot.transform, badge > 9 ? "9+" : badge.ToString(), 26, Color.white, TextAnchor.MiddleCenter);
            UIKit.Stretch(n.rectTransform);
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
            Ui.GoTo(GameUI.Place.Shop);
        }

        private void OpenCollection()
        {
            CollectionScreen.BackToMenu = true;
            Ui.GoTo(GameUI.Place.Collection);
        }
    }
}
