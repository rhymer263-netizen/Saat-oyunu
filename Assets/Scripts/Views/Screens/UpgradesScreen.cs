using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>Aktif dükkânın geliştirmeleri: vitrin, dekorasyon, reklam, güvenlik.</summary>
    public sealed class UpgradesScreen : ScreenView
    {
        private static readonly Color SegmentOff = new Color(0f, 0f, 0f, 0.35f);

        public UpgradesScreen(GameUI ui) : base(ui)
        {
        }

        public override string StateKey => "gelistir|" + Game.State.activeShop;

        public override void Build(ScreenHost host)
        {
            var g = Game;
            ShopBackdrop(host.Root, 0.35f);
            var list = host.MakeScroll(host.HudBottom + 26f);

            HeaderCard(list, "hammer", g.ActiveDistrict.Name + " dükkânı",
                "Geliştirmeler sadece bu dükkân için geçerlidir. Pahalı semtlerde geliştirmeler de pahalıdır.");

            foreach (var def in Upgrades.All) UpgradeCard(list, def);
        }

        private static string IconOf(UpgradeType type)
        {
            switch (type)
            {
                case UpgradeType.Vitrin: return "cabinet";
                case UpgradeType.Dekorasyon: return "sparkle";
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
