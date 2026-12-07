using System;
using System.Collections.Generic;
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

        /// <summary>Verilen alanın içinde kayan liste (ör. telefonun ekranı).</summary>
        public RectTransform MakeScrollIn(Transform parent, float top, float bottom = 48f, float spacing = Theme.Gap, int side = 32)
        {
            RectTransform list;
            Scroll = UIKit.MakeScroll(parent, out list, top, bottom, spacing, side);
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

        /// <summary>Başka bir yere geçilirken çağrılır (süren bir işi bitirmek için).</summary>
        public virtual void OnHide()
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
        /// Eşyaların dükkân içindeki yeri: x, y (sahnenin tepesinden), genişlik, yükseklik. Sahne, arka planın
        /// alttaki 1240 piksellik kısmıdır. Tools/ArtGen/art.js içindeki FURNITURE_SLOTS ile aynı olmalı.
        /// </summary>
        private static readonly Dictionary<string, Rect> FurnitureSlots = new Dictionary<string, Rect>
        {
            { "dis_vitrin", new Rect(0f, -330f, 230f, 520f) },
            { "tabela", new Rect(890f, -650f, 170f, 330f) },
            { "avize", new Rect(600f, -700f, 220f, 300f) },
            { "manzara", new Rect(250f, -580f, 300f, 210f) },
            { "sertifika", new Rect(250f, -320f, 220f, 150f) },
            { "hali", new Rect(490f, -340f, 320f, 230f) },
            { "portre", new Rect(830f, -280f, 210f, 260f) },
            { "gramofon", new Rect(200f, 90f, 190f, 340f) },
            { "ekspertiz", new Rect(395f, 150f, 240f, 280f) },
            { "semaver", new Rect(620f, 130f, 150f, 300f) },
            { "koltuk", new Rect(770f, 150f, 310f, 280f) },
            { "bitki", new Rect(10f, 180f, 160f, 250f) },
        };

        private const float BackdropHeight = 2340f;
        private const float SceneTop = BackdropHeight - 1240f; // sahnenin arka plan resmindeki üst kenarı

        /// <summary>Eşyanın çizim boyutu (mağaza kartlarında oranı korumak için).</summary>
        protected static Vector2 FurnitureSize(string id)
        {
            Rect r;
            return FurnitureSlots.TryGetValue(id, out r) ? r.size : new Vector2(200f, 200f);
        }

        /// <summary>
        /// Dükkânın içi: semte göre duvar ve dükkâna alınmış eşyalar. Alttan hizalanır; uzun ekranlarda üstte
        /// daha çok duvar görünür. brightness &lt; 1 ise karartılır (vitrin, listeler).
        /// </summary>
        protected static Image ShopBackdrop(RectTransform root, ShopState shop, float brightness = 1f)
        {
            string districtId = shop != null ? shop.districtId : Districts.StartId;
            string path = "Shop/background_" + districtId;
            if (Art.Get(path) == null) path = "Shop/background_" + Districts.StartId;
            var bg = UIKit.MakeArt(root, path, "Backdrop");
            UIKit.PlaceBottom(bg.rectTransform, 0f, -30f, 1080f, BackdropHeight);

            if (shop != null && shop.furniture != null)
            {
                // Sabit sırayla çiz (önce duvardakiler, sonra yerdekiler) ki üst üste binmeler hep aynı olsun.
                foreach (var def in Furniture.All)
                {
                    Rect slot;
                    if (!shop.HasFurniture(def.Id) || !FurnitureSlots.TryGetValue(def.Id, out slot)) continue;
                    if (Art.Get("Furniture/" + def.Id) == null) continue;
                    var item = UIKit.MakeArt(bg.transform, "Furniture/" + def.Id, def.Id);
                    UIKit.Set(item.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                        new Vector2(slot.x, -(SceneTop + slot.y)), slot.size);
                }
            }

            if (brightness < 1f)
            {
                var dim = UIKit.MakeImage(root, null, new Color(0f, 0f, 0f, 1f - brightness), "Dim");
                UIKit.Stretch(dim.rectTransform);
            }
            return bg;
        }

        /// <summary>İkinci satırın sol köşesine, yan yana küçük çipler dizilen bir satır.</summary>
        protected static RectTransform MiniRowLeft(ScreenHost host)
        {
            var row = UIKit.MakeRect("MiniRow", host.Root);
            var h = UIKit.HStack(row.gameObject, 12f, 0, TextAnchor.MiddleLeft);
            h.childControlHeight = false;
            h.childForceExpandWidth = false;
            UIKit.FitContent(row.gameObject, true, false);
            row.anchorMin = row.anchorMax = new Vector2(0f, 1f);
            row.pivot = new Vector2(0f, 1f);
            row.sizeDelta = new Vector2(0f, GameUI.MiniChipHeight);
            row.anchoredPosition = new Vector2(26f, -host.MiniRowTop);
            return row;
        }

        /// <summary>Geri dönüş çipi: ok + yer adı (ör. "Harita").</summary>
        protected static void BackChip(Transform row, string label, Action onClick)
        {
            var chip = UIKit.MakeChip(row, "arrowleft", label, GameUI.MiniChipHeight, 32, Theme.Gold, null, true);
            UIKit.AddButton(chip.GetComponent<Image>(), onClick);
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
