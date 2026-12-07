using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Aktif dükkânı geliştirme: iki bölüm. Eşya mağazası (tablo, dış vitrin, koltuk... her biri bir etki verir ve
    /// dükkânda görünür) ve geliştirmeler (vitrin, reklam, güvenlik).
    /// </summary>
    public sealed class UpgradesScreen : ScreenView
    {
        private static readonly Color SegmentOff = new Color(0f, 0f, 0f, 0.35f);

        private bool _store = true; // true: eşya mağazası, false: geliştirmeler

        public UpgradesScreen(GameUI ui) : base(ui)
        {
        }

        public override string StateKey => "gelistir|" + Game.State.activeShop + "|" + _store;

        public override void Build(ScreenHost host)
        {
            var g = Game;
            ShopBackdrop(host.Root, Game.ActiveShop, 0.35f);
            var list = host.MakeScroll(host.HudBottom + 26f);

            Segments(list);
            if (_store)
            {
                HeaderCard(list, "sparkle", "Eşya Mağazası",
                    "Aldığın eşyalar " + g.ActiveDistrict.Name + " dükkânına yerleşir ve hemen etki eder. "
                    + "Pahalı semtlerde eşyalar da pahalıdır.");
                BonusSummary(list);
                foreach (var def in Furniture.All) FurnitureCard(list, def);
            }
            else
            {
                HeaderCard(list, "hammer", g.ActiveDistrict.Name + " dükkânı",
                    "Geliştirmeler sadece bu dükkân için geçerlidir. Pahalı semtlerde geliştirmeler de pahalıdır.");
                foreach (var def in Upgrades.All) UpgradeCard(list, def);
            }
        }

        /// <summary>Üstteki iki bölmeli seçici.</summary>
        private void Segments(RectTransform list)
        {
            var row = UIKit.MakeRow(list, 14f, true);
            SegmentButton(row, "EŞYA MAĞAZASI", "sparkle", true);
            SegmentButton(row, "GELİŞTİRMELER", "hammer", false);
        }

        private void SegmentButton(RectTransform row, string label, string icon, bool store)
        {
            bool on = _store == store;
            var b = UIKit.MakeButton(row, label, on ? ButtonStyle.Gold : ButtonStyle.Dark, () =>
            {
                if (_store == store) return;
                _store = store;
                Ui.RefreshNow();
            }, icon, 104f, 32);
            UIKit.EqualWidth(b);
        }

        /// <summary>Bu dükkândaki eşyaların toplam etkisi.</summary>
        private void BonusSummary(RectTransform list)
        {
            var shop = Game.ActiveShop;
            if (shop.furniture.Count == 0) return;

            var card = UIKit.MakeCard(list, null, 28, 10);
            UIKit.MakeBold(card, "BU DÜKKÂNDAKİ ETKİLER  ·  " + shop.furniture.Count + "/" + Furniture.All.Count + " EŞYA",
                24, Theme.TextDim);
            foreach (FurnitureEffect effect in System.Enum.GetValues(typeof(FurnitureEffect)))
            {
                double total = Furniture.Total(shop, effect);
                if (total <= 0) continue;
                var row = UIKit.MakeRow(card, 12f);
                UIKit.MakeIcon(row, "check", 34f, Theme.PositiveText);
                UIKit.MakeLabel(row, Furniture.EffectText(effect, total), 30, Theme.PositiveText, TextAnchor.MiddleLeft, FontStyle.Bold);
            }
        }

        private void FurnitureCard(RectTransform list, FurnitureDef def)
        {
            var g = Game;
            bool owned = g.ActiveShop.HasFurniture(def.Id);
            var card = UIKit.MakeCard(list, null, 28, 14);

            var head = UIKit.MakeRow(card, 24f);
            // Eşyanın resmi, oranı korunarak kutuya sığdırılır
            var frame = UIKit.MakePanel(head, Theme.Shade, 24f, "Picture");
            UIKit.FixedSize(frame.gameObject, 190f, 190f);
            var size = FurnitureSize(def.Id);
            float k = 166f / Mathf.Max(size.x, size.y);
            var pic = UIKit.MakeArt(frame.transform, "Furniture/" + def.Id, "Art");
            pic.preserveAspect = true;
            UIKit.Place(pic.rectTransform, size.x * k, size.y * k);

            var col = UIKit.MakeColumn(head, 6f);
            var name = UIKit.MakeLabel(col, def.Name, Theme.FontLarge, Theme.TextWarm, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.AddShadow(name);
            var tagRow = UIKit.MakeRow(col, 0f);
            var effect = UIKit.MakeTag(tagRow, Furniture.EffectText(def), Theme.WithAlpha(Theme.Positive, 0.22f),
                Theme.PositiveText, 26, 50f);
            var desc = UIKit.MakeLabel(col, def.Description, Theme.FontTiny, Theme.TextMuted);
            desc.horizontalOverflow = HorizontalWrapMode.Wrap;

            if (owned)
            {
                var done = UIKit.MakeButton(card, "DÜKKÂNDA", ButtonStyle.Green, null, "check", 104f, 36);
                UIKit.SetInteractable(done, false);
                return;
            }

            long cost = g.FurnitureCost(def);
            string id = def.Id;
            var buy = UIKit.MakeButton(card, "SATIN AL  ·  " + Money.Format(cost), ButtonStyle.Gold,
                Act(() => g.BuyFurniture(id)), "coin", 104f, 36);
            UIKit.SetInteractable(buy, g.State.money >= cost);
        }

        private static string IconOf(UpgradeType type)
        {
            switch (type)
            {
                case UpgradeType.Vitrin: return "cabinet";
                case UpgradeType.Reklam: return "megaphone";
                default: return "shield";
            }
        }

        private void UpgradeCard(RectTransform list, UpgradeDef def)
        {
            var g = Game;
            int level = g.ActiveShop.Level(def.Type);
            bool maxed = level >= def.MaxLevel;

            var card = UIKit.MakeCard(list, null, 30, 16);

            // Başlık: ikon rozeti, ad, seviye
            var head = UIKit.MakeRow(card, 22f);
            var badge = UIKit.MakeCircle(head, maxed ? Theme.Positive : Theme.Brass, "Badge");
            UIKit.FixedSize(badge.gameObject, 104f, 104f);
            var inner = UIKit.MakeCircle(badge.transform, maxed ? Theme.Hex(0x2E8B4E) : Theme.PanelLight, "Inner");
            UIKit.Stretch(inner.rectTransform, 6f, 6f, 6f, 6f);
            var icon = UIKit.MakeIcon(badge.transform, IconOf(def.Type), 60f, maxed ? Theme.Text : Theme.GoldLight);
            UIKit.Place(icon.rectTransform, 60f, 60f);

            var col = UIKit.MakeColumn(head, 4f);
            var name = UIKit.MakeLabel(col, def.Name, Theme.FontLarge, Theme.TextWarm, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.AddShadow(name);
            UIKit.MakeBold(col, "Seviye " + level + " / " + def.MaxLevel, 28, maxed ? Theme.PositiveText : Theme.TextMuted);

            LevelBar(card, level, def.MaxLevel);
            UIKit.MakeLabel(card, def.Description, Theme.FontSmall, Theme.TextMuted);

            // Etki: şu an → sonraki
            var effects = UIKit.MakeRow(card, 14f, true);
            UIKit.SetLayout(effects.gameObject, minHeight: 112f);
            effects.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = true; // iki kutu aynı boyda
            Effect(effects, "Şu an", Upgrades.EffectText(def.Type, level), Theme.Text, Theme.Shade);
            if (!maxed)
            {
                var arrow = UIKit.MakeIcon(effects, "arrowup", 44f, Theme.PositiveText);
                arrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -90f);
                Effect(effects, "Sonraki", Upgrades.EffectText(def.Type, level + 1), Theme.PositiveText,
                    Theme.WithAlpha(Theme.Positive, 0.16f));
            }

            if (maxed)
            {
                var done = UIKit.MakeButton(card, "EN ÜST SEVİYE", ButtonStyle.Dark, null, "check", 116f, 40);
                UIKit.SetInteractable(done, false);
                return;
            }

            long cost = g.UpgradeCost(def.Type);
            var type = def.Type;
            var buy = UIKit.MakeButton(card, "GELİŞTİR  ·  " + Money.Format(cost), ButtonStyle.Gold,
                Act(() => g.BuyUpgrade(type)), "hammer", 116f, 42);
            UIKit.SetInteractable(buy, g.State.money >= cost);
        }

        private static void Effect(Transform row, string caption, string text, Color color, Color background)
        {
            var box = UIKit.MakePanel(row, background, 22f, "Effect");
            UIKit.SetLayout(box.gameObject, preferredWidth: 0f, flexibleWidth: 1f);
            var v = UIKit.VStack(box.gameObject, 2f, 0, TextAnchor.MiddleLeft);
            v.padding = new RectOffset(22, 18, 14, 14);
            UIKit.MakeBold(box.transform, UIKit.UpperTr(caption), 22, Theme.TextDim);
            UIKit.MakeLabel(box.transform, text, 28, color, TextAnchor.MiddleLeft, FontStyle.Bold);
        }

        private static void LevelBar(Transform parent, int level, int max)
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
    }
}
