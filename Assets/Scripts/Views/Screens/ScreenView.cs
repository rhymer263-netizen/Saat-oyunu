using System;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Bir ekranın çizildiği alan: sütunun tepesinden (çentiğin altı dahil) sekme çubuğuna kadar.
    /// Sahne gibi ekranlar Root'a mutlak konumla çizer; liste ekranları MakeScroll ile kaydırılabilir liste ister.
    /// </summary>
    public sealed class ScreenHost
    {
        public ScreenHost(RectTransform root, float topInset)
        {
            Root = root;
            TopInset = topInset;
        }

        public RectTransform Root { get; }

        /// <summary>Çentik / durum çubuğu payı (Root'un tepesinden).</summary>
        public float TopInset { get; }

        /// <summary>Üst çiplerin alt kenarı (Root'un tepesinden).</summary>
        public float HudBottom => TopInset + GameUI.HudTop + GameUI.HudChipHeight;

        /// <summary>İkinci satır küçük çiplerin üst kenarı (Root'un tepesinden).</summary>
        public float MiniRowTop => TopInset + GameUI.MiniRowTop;

        /// <summary>İkinci satır küçük çiplerin alt kenarı.</summary>
        public float MiniRowBottom => MiniRowTop + GameUI.MiniChipHeight;

        /// <summary>Bu ekranın kaydırılabilir listesi (yoksa null).</summary>
        public ScrollRect Scroll { get; private set; }

        /// <summary>Root'u kaplayan dikey liste kurar; eklenenler alt alta dizilir.</summary>
        public RectTransform MakeScroll(float top, float bottom = 48f, float spacing = Theme.Gap, int side = 32)
        {
            RectTransform list;
            Scroll = UIKit.MakeScroll(Root, out list, top, bottom, spacing, side);
            return list;
        }
    }

    /// <summary>Sekmelerdeki ekranların ortak tabanı ve paylaşılan çizim parçaları.</summary>
    public abstract class ScreenView
    {
        protected readonly GameUI Ui;

        protected ScreenView(GameUI ui)
        {
            Ui = ui;
        }

        protected ShopGame Game => Ui.Game;

        /// <summary>
        /// Bu değer değişmediği sürece yeniden çizimde kaydırma konumu korunur.
        /// (Ör. yeni müşteri gelince değişir ve ekran en üste döner.)
        /// </summary>
        public virtual string StateKey => "";

        /// <summary>Sekmeye her geçildiğinde (ve yeni oyunda) çağrılır: geçici seçimleri sıfırla.</summary>
        public virtual void OnShow()
        {
        }

        /// <summary>Ekranı çizer.</summary>
        public abstract void Build(ScreenHost host);

        /// <summary>Çizim ve kaydırma konumu yerleştikten sonra çağrılır (seçili öğeyi görünür yapmak gibi).</summary>
        public virtual void AfterLayout(ScreenHost host)
        {
        }

        // ------------------------------------------------------------------

        /// <summary>Bir eylemi çalıştırıp sonucunu bildirim olarak gösterir.</summary>
        protected Action Act(Func<ActionResult> action)
        {
            return () => Ui.Report(action());
        }

        /// <summary>
        /// Dükkânın içi (duvar, lambalar, saatler). Alttan hizalanır; uzun ekranlarda üstte daha çok duvar görünür.
        /// brightness &lt; 1 ise karartılır (vitrin, listeler).
        /// </summary>
        protected static Image ShopBackdrop(RectTransform root, float brightness = 1f)
        {
            var bg = UIKit.MakeArt(root, "Shop/background", "Backdrop");
            UIKit.PlaceBottom(bg.rectTransform, 0f, -30f, 1080f, 2340f);
            if (brightness < 1f)
            {
                var dim = UIKit.MakeImage(root, null, new Color(0f, 0f, 0f, 1f - brightness), "Dim");
                UIKit.Stretch(dim.rectTransform);
            }
            return bg;
        }

        /// <summary>İkinci satırdaki küçük çip (sol ya da sağ köşe).</summary>
        protected static RectTransform MiniChip(ScreenHost host, bool right, string icon, string text, Color? iconColor = null)
        {
            var chip = UIKit.MakeChip(host.Root, icon, text, GameUI.MiniChipHeight, 32, iconColor, null, true);
            chip.anchorMin = chip.anchorMax = new Vector2(right ? 1f : 0f, 1f);
            chip.pivot = new Vector2(right ? 1f : 0f, 1f);
            chip.anchoredPosition = new Vector2(right ? -26f : 26f, -host.MiniRowTop);
            return chip;
        }

        /// <summary>Saatin marka adı (büyük harf, sınıf renginde gösterilir).</summary>
        protected static string BrandText(WatchModel model)
        {
            return UIKit.UpperTr(model.BrandLabel);
        }

        protected static RectTransform TierTag(Transform parent, WatchTier tier, int fontSize = 26, float height = 48f)
        {
            return UIKit.MakeTag(parent, Catalog.TierName(tier), Theme.TierColor(tier), Theme.Text, fontSize, height);
        }

        /// <summary>Saatin durumu kaç yıldız: Hasarlı 1 ... Sıfır 5.</summary>
        protected static int Stars(WatchCondition condition)
        {
            return Mathf.Clamp((int)condition + 1, 1, 5);
        }

        /// <summary>Liste ekranlarının başlık kartı: ikon rozeti + başlık + açıklama.</summary>
        protected static RectTransform HeaderCard(Transform list, string icon, string title, string description)
        {
            var card = UIKit.MakeCard(list, null, 32, 16);
            var row = UIKit.MakeRow(card, 24f);
            var badge = UIKit.MakeCircle(row, Theme.Gold, "Badge");
            UIKit.FixedSize(badge.gameObject, 96f, 96f);
            var ic = UIKit.MakeIcon(badge.transform, icon, 58f, Theme.OnGold);
            UIKit.Place(ic.rectTransform, 58f, 58f);
            var col = UIKit.MakeColumn(row, 4f);
            var t = UIKit.MakeLabel(col, title, Theme.FontTitle, Theme.TextWarm, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.AddShadow(t);
            if (!string.IsNullOrEmpty(description))
                UIKit.MakeLabel(col, description, Theme.FontSmall, Theme.TextMuted);
            return card;
        }
    }
}
