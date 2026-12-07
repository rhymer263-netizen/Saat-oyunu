using SaatOyunu.Core;
using UnityEngine;

namespace SaatOyunu.Views
{
    /// <summary>Aktif dükkanın geliştirmeleri (vitrin, dekorasyon, reklam, güvenlik).</summary>
    public sealed class UpgradesScreen : ScreenView
    {
        public UpgradesScreen(GameUI ui) : base(ui)
        {
        }

        public override string StateKey => "gelistir|" + Game.State.activeShop;

        public override void Build(RectTransform list)
        {
            var g = Game;

            var header = UIKit.MakeCard(list);
            Title(header, g.ActiveDistrict.Name + " dükkanı");
            Hint(header, "Geliştirmeler sadece bu dükkan için geçerlidir. Pahalı semtlerde geliştirmeler de pahalıdır.");
            UIKit.MakeInfoRow(header, "Kasa", Money.Format(g.State.money), Theme.Accent);

            foreach (var def in Upgrades.All)
            {
                int level = g.ActiveShop.Level(def.Type);
                bool maxed = level >= def.MaxLevel;

                var card = UIKit.MakeCard(list, null, 30, 12);
                var titleRow = UIKit.MakeRow(card, 12f);
                var name = UIKit.MakeLabel(titleRow, def.Name, Theme.FontLarge, Theme.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
                UIKit.SetLayout(name.gameObject, flexibleWidth: 1f);
                UIKit.MakeLabel(titleRow, "Seviye " + level + "/" + def.MaxLevel, Theme.FontSmall, Theme.TextMuted, TextAnchor.MiddleRight);

                LevelBar(card, level, def.MaxLevel);
                Hint(card, def.Description);
                UIKit.MakeLabel(card, "Şu an: " + Upgrades.EffectText(def.Type, level), Theme.FontSmall, Theme.Text);

                if (maxed)
                {
                    var done = UIKit.MakeButton(card, "EN ÜST SEVİYE", Theme.Neutral, null, Theme.FontBody, Theme.TextMuted, 110f);
                    done.interactable = false;
                }
                else
                {
                    UIKit.MakeLabel(card, "Sonraki: " + Upgrades.EffectText(def.Type, level + 1), Theme.FontSmall, Theme.Positive,
                        TextAnchor.MiddleLeft, FontStyle.Bold);
                    long cost = g.UpgradeCost(def.Type);
                    var type = def.Type;
                    var buy = UIKit.MakeButton(card, "GELİŞTİR  ·  " + Money.Format(cost), Theme.Accent,
                        Act(() => g.BuyUpgrade(type)), Theme.FontBody, Theme.OnAccent, 110f);
                    buy.interactable = g.State.money >= cost;
                }
            }
        }

        private static void LevelBar(Transform parent, int level, int max)
        {
            var row = UIKit.MakeRow(parent, 8f, true);
            UIKit.SetLayout(row.gameObject, minHeight: 16f, preferredHeight: 16f);
            for (int i = 0; i < max; i++)
            {
                var seg = UIKit.MakePanel(row, i < level ? Theme.Accent : Theme.SurfaceAlt, 8f, "Level");
                UIKit.SetLayout(seg.gameObject, minHeight: 16f, preferredHeight: 16f, flexibleWidth: 1f);
            }
        }
    }
}
