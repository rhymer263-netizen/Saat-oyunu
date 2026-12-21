using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Haritadaki bir mekân (toptancı, mobilyacı, reklam ajansı, güvenlik şirketi): üstte mekânın içi, tezgâhın
    /// arkasında satıcı ve konuşma balonu, altta satılanların kaydırılabilir listesi. Alınanlar o gün çalıştığın
    /// dükkâna gider.
    /// </summary>
    public abstract class VenueScreen : ScreenView
    {
        // Ölçüler, içerik alanının tepesinden (çentiğin altından) aşağı doğru
        private const float BackdropTop = -100f;   // 1080x1300 mekân resmi
        private const float VendorTop = 236f;
        private const float VendorWidth = 560f;
        private const float CounterTop = 600f;     // 1080x300 tezgâh resmi (yüzeyi +80'de)
        private const float BubbleTop = 250f;
        private const float ListTop = 880f;

        private static readonly Color SegmentOff = new Color(0f, 0f, 0f, 0.35f);

        protected VenueScreen(GameUI ui) : base(ui)
        {
        }

        /// <summary>Çizim kimliği: Venues/&lt;id&gt;, Venues/&lt;id&gt;_counter.</summary>
        protected abstract string VenueId { get; }

        protected abstract string Title { get; }

        protected abstract string Icon { get; }

        protected abstract string VendorName { get; }

        /// <summary>Satıcının görünüşü (her açılışta aynı kişi).</summary>
        protected abstract Customer Vendor { get; }

        /// <summary>Satıcının söylediği (oyunun durumuna göre değişebilir).</summary>
        protected abstract string Greeting();

        protected abstract void BuildList(RectTransform list);

        public override string StateKey => VenueId + "|" + Game.State.activeShop + "|" + Game.State.day;

        public override void Build(ScreenHost host)
        {
            var root = host.Root;
            float top = host.TopInset;

            var wall = UIKit.MakeImage(root, null, Theme.Background, "Wall");
            UIKit.Stretch(wall.rectTransform);
            var bg = UIKit.MakeArt(root, "Venues/" + VenueId, "VenueBackdrop");
            UIKit.PlaceTop(bg.rectTransform, 0f, top + BackdropTop, 1080f, 1300f);

            var avatar = CustomerAvatar.Create(root, Vendor, VendorWidth, Expression.Happy);
            UIKit.PlaceTop((RectTransform)avatar.transform, -200f, top + VendorTop, VendorWidth,
                CustomerAvatar.HeightFor(VendorWidth));

            var counter = UIKit.MakeArt(root, "Venues/" + VenueId + "_counter", "VenueCounter");
            UIKit.PlaceTop(counter.rectTransform, 0f, top + CounterTop, 1080f, 300f);

            Bubble(root, top + BubbleTop, VendorName, Greeting());

            // Liste paneli
            var panel = UIKit.MakeImage(root, null, Theme.Brass, "ListPanel");
            UIKit.Stretch(panel.rectTransform, 0f, 0f, top + ListTop - 20f, 0f);
            var body = UIKit.MakeImage(panel.transform, null, Theme.Panel, "Body");
            UIKit.Stretch(body.rectTransform, 0f, 0f, 6f, 0f);
            UIKit.MakeShadeOverlay(body.transform, new Color(0f, 0f, 0f, 0.42f));

            // Liste sadece alttaki panelin içinde kayar (sahnenin ve üstteki çiplerin üstüne çıkmaz).
            var list = host.MakeScroll(28f);
            UIKit.Stretch((RectTransform)host.Scroll.transform, 0f, 0f, top + ListTop - 14f, 0f);
            ForShopLine(list);
            BuildList(list);

            // Çipler en son: dokunmaları başka bir katman yutmasın.
            var row = MiniRowLeft(host);
            BackChip(row, "Harita", () => Ui.GoTo(GameUI.Place.Map));
            MiniChip(host, true, Icon, Title, Theme.Gold);
        }

        /// <summary>Alınanların hangi dükkâna gideceği.</summary>
        private void ForShopLine(RectTransform list)
        {
            var r = UIKit.MakeRow(list, 12f);
            UIKit.MakeIcon(r, "flag", 36f, Theme.Gold);
            UIKit.MakeBold(r, Game.ActiveDistrict.Name + " dükkânın için", 28, Theme.TextSoft);
        }

        private static void Bubble(RectTransform root, float y, string name, string line)
        {
            var bubble = UIKit.MakePanel(root, Theme.Bubble, 42f, "Bubble");
            UIKit.AddShadow(bubble, new Color(0f, 0f, 0f, 0.3f), 8f);
            UIKit.PlaceTop(bubble.rectTransform, 300f, y, 440f, 0f, new Vector2(0.5f, 1f));
            var v = UIKit.VStack(bubble.gameObject, 4f, 0, TextAnchor.UpperLeft);
            v.padding = new RectOffset(32, 32, 44, 28);
            UIKit.FitContent(bubble.gameObject, false, true);
            UIKit.MakeLabel(bubble.transform, line ?? "", 32, Theme.Hex(0x3D3833));

            var tail = UIKit.MakePanel(bubble.transform, Theme.Bubble, 6f, "Tail");
            UIKit.IgnoreLayout(tail.gameObject);
            tail.rectTransform.anchorMin = tail.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            tail.rectTransform.sizeDelta = new Vector2(44f, 44f);
            tail.rectTransform.anchoredPosition = new Vector2(2f, -10f);
            tail.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            tail.transform.SetAsFirstSibling();

            var who = UIKit.MakeTag(bubble.transform, name, Theme.NameTag, Theme.Text, 28, 54f);
            UIKit.IgnoreLayout(who.gameObject);
            UIKit.FitContent(who.gameObject, true, false);
            who.anchorMin = who.anchorMax = new Vector2(0f, 1f);
            who.pivot = new Vector2(0f, 0.5f);
            who.anchoredPosition = new Vector2(26f, 0f);
            UIKit.AddShadow(who.GetComponent<Image>(), new Color(0f, 0f, 0f, 0.35f), 4f);
        }

        // ------------------------------------------------------------------
        //  Ortak kartlar
        // ------------------------------------------------------------------

        /// <summary>Liste içinde küçük bölüm başlığı.</summary>
        protected static void Section(RectTransform list, string text)
        {
            var t = UIKit.MakeBold(list, UIKit.UpperTr(text), 28, Theme.Gold);
            UIKit.AddShadow(t, null, 2f);
            UIKit.SetLayout(t.gameObject, minHeight: 56f, preferredHeight: 56f);
        }

        /// <summary>Seviyeli bir geliştirme kartı (vitrin dolabı, kalıcı reklam, güvenlik).</summary>
        protected void UpgradeCard(RectTransform list, UpgradeType type, string icon)
        {
            var g = Game;
            var def = Upgrades.Get(type);
            int level = g.ActiveShop.Level(type);
            bool maxed = level >= def.MaxLevel;

            var card = UIKit.MakeCard(list, null, 30, 16);

            var head = UIKit.MakeRow(card, 22f);
            var badge = UIKit.MakeCircle(head, maxed ? Theme.Positive : Theme.Brass, "Badge");
            UIKit.FixedSize(badge.gameObject, 104f, 104f);
            var inner = UIKit.MakeCircle(badge.transform, maxed ? Theme.Hex(0x2E8B4E) : Theme.PanelLight, "Inner");
            UIKit.Stretch(inner.rectTransform, 6f, 6f, 6f, 6f);
            var ic = UIKit.MakeIcon(badge.transform, icon, 60f, maxed ? Theme.Text : Theme.GoldLight);
            UIKit.Place(ic.rectTransform, 60f, 60f);

            var col = UIKit.MakeColumn(head, 4f);
            var name = UIKit.MakeLabel(col, def.Name, Theme.FontLarge, Theme.TextWarm, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.AddShadow(name);
            UIKit.MakeBold(col, "Seviye " + level + " / " + def.MaxLevel, 28, maxed ? Theme.PositiveText : Theme.TextMuted);

            LevelBar(card, level, def.MaxLevel);
            UIKit.MakeLabel(card, def.Description, Theme.FontSmall, Theme.TextMuted);

            var effects = UIKit.MakeRow(card, 14f, true);
            UIKit.SetLayout(effects.gameObject, minHeight: 112f);
            effects.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = true;
            Effect(effects, "Şu an", Upgrades.EffectText(type, level), Theme.Text, Theme.Shade);
            if (!maxed)
            {
                var arrow = UIKit.MakeIcon(effects, "arrowup", 44f, Theme.PositiveText);
                arrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -90f);
                Effect(effects, "Sonraki", Upgrades.EffectText(type, level + 1), Theme.PositiveText,
                    Theme.WithAlpha(Theme.Positive, 0.16f));
            }

            if (maxed)
            {
                var done = UIKit.MakeButton(card, "EN ÜST SEVİYE", ButtonStyle.Dark, null, "check", 110f, 38);
                UIKit.SetInteractable(done, false);
                return;
            }

            long cost = g.UpgradeCost(type);
            var buy = UIKit.MakeButton(card, "SATIN AL  ·  " + Money.Format(cost), ButtonStyle.Gold,
                Act(() => g.BuyUpgrade(type)), "coin", 110f, 38);
            UIKit.SetInteractable(buy, g.State.money >= cost);
        }

        protected static void Effect(Transform row, string caption, string text, Color color, Color background)
        {
            var box = UIKit.MakePanel(row, background, 22f, "Effect");
            UIKit.SetLayout(box.gameObject, preferredWidth: 0f, flexibleWidth: 1f);
            var v = UIKit.VStack(box.gameObject, 2f, 0, TextAnchor.MiddleLeft);
            v.padding = new RectOffset(22, 18, 14, 14);
            UIKit.MakeBold(box.transform, UIKit.UpperTr(caption), 22, Theme.TextDim);
            UIKit.MakeLabel(box.transform, text, 28, color, TextAnchor.MiddleLeft, FontStyle.Bold);
        }

        protected static void LevelBar(Transform parent, int level, int max)
        {
            var row = UIKit.MakeRow(parent, 8f, true);
            UIKit.SetLayout(row.gameObject, minHeight: 22f, preferredHeight: 22f);
            for (int i = 0; i < max; i++)
            {
                var seg = UIKit.MakePanel(row, i < level ? Theme.Gold : SegmentOff, 11f, "Level");
                UIKit.SetLayout(seg.gameObject, minHeight: 22f, preferredHeight: 22f, preferredWidth: 0f, flexibleWidth: 1f);
                if (i < level) UIKit.AddShadow(seg, new Color(0f, 0f, 0f, 0.35f), 2f);
            }
        }

        /// <summary>Resimli ürün kartı: solda resim (ya da ikon), sağda ad, etki etiketi, açıklama; altta buton.</summary>
        protected RectTransform ProductCard(RectTransform list, string artPath, Vector2 artSize, string icon, string name,
            string effect, string description)
        {
            var card = UIKit.MakeCard(list, null, 28, 14);
            var head = UIKit.MakeRow(card, 24f);
            var frame = UIKit.MakePanel(head, Theme.Shade, 24f, "Picture");
            UIKit.FixedSize(frame.gameObject, 180f, 180f);
            if (artPath != null)
            {
                float k = 156f / Mathf.Max(artSize.x, artSize.y);
                var pic = UIKit.MakeArt(frame.transform, artPath, "Art");
                pic.preserveAspect = true;
                UIKit.Place(pic.rectTransform, artSize.x * k, artSize.y * k);
            }
            else
            {
                var ic = UIKit.MakeIcon(frame.transform, icon, 100f, Theme.GoldLight);
                UIKit.Place(ic.rectTransform, 100f, 100f);
            }

            var col = UIKit.MakeColumn(head, 6f);
            var title = UIKit.MakeLabel(col, name, Theme.FontLarge, Theme.TextWarm, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.AddShadow(title);
            if (!string.IsNullOrEmpty(effect))
            {
                var tagRow = UIKit.MakeRow(col, 0f);
                UIKit.MakeTag(tagRow, effect, Theme.WithAlpha(Theme.Positive, 0.22f), Theme.PositiveText, 26, 50f);
            }
            var desc = UIKit.MakeLabel(col, description, Theme.FontTiny, Theme.TextMuted);
            desc.horizontalOverflow = HorizontalWrapMode.Wrap;
            return card;
        }

        /// <summary>Ürün kartının altındaki satın alma (ya da "alındı") butonu.</summary>
        protected void BuyButton(RectTransform card, bool done, string doneLabel, long cost, bool enabled,
            System.Func<ActionResult> action, string disabledReason = null, string tag = null)
        {
            if (done)
            {
                var b = UIKit.MakeButton(card, doneLabel, ButtonStyle.Green, null, "check", 104f, 36);
                UIKit.SetInteractable(b, false);
                return;
            }
            var buy = UIKit.MakeButton(card, "SATIN AL  ·  " + Money.Format(cost), ButtonStyle.Gold, Act(action), "coin",
                104f, 36, enabled ? null : disabledReason);
            UIKit.SetInteractable(buy, enabled && Game.State.money >= cost);
            if (tag != null) Tutorial.Tag(buy, tag);
        }
    }
}
