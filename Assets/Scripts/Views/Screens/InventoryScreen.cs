using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;

namespace SaatOyunu.Views
{
    /// <summary>Vitrin: eldeki saatler ve etiket fiyatları.</summary>
    public sealed class InventoryScreen : ScreenView
    {
        private static readonly double[] QuickMarkups = { 1.0, 1.15, 1.3, 1.5 };
        private static readonly string[] QuickLabels = { "Piyasa", "+%15", "+%30", "+%50" };

        public InventoryScreen(GameUI ui) : base(ui)
        {
        }

        public override string StateKey => "vitrin";

        public override void Build(RectTransform list)
        {
            var g = Game;

            var header = UIKit.MakeCard(list);
            Title(header, "Vitrin");
            UIKit.MakeInfoRow(header, "Doluluk", g.StockCount + " / " + g.DisplayCapacity,
                g.InventoryFull ? Theme.Warning : Theme.Text);
            UIKit.MakeInfoRow(header, "Saatlerin toplam piyasa değeri", Money.Format(g.StockMarketValue));
            if (g.StockCount > g.DisplayCapacity)
                Warning(header, "Bu dükkanın vitrini küçük: önce saat satmalısın, yoksa yeni saat alamazsın.");

            if (g.StockCount == 0)
            {
                var empty = UIKit.MakeCard(list, Theme.SurfaceDeep);
                Hint(empty, "Vitrinin boş. Müşterilerden saat alabilir ya da Toptancı'dan sıfır saat getirebilirsin.");
                return;
            }

            Hint(header, "Tüm etiketleri piyasa değerine göre ayarla:");
            var quick = UIKit.MakeRow(header, 12f, true);
            for (int i = 0; i < QuickMarkups.Length; i++)
            {
                double markup = QuickMarkups[i];
                UIKit.MakeButton(quick, QuickLabels[i], Theme.Neutral, Act(() => g.SetAllListPrices(markup)),
                    Theme.FontSmall, null, 96f, 24f);
            }

            var watches = new List<WatchItem>(g.State.inventory);
            watches.Sort((a, b) =>
            {
                int byTier = ((int)b.Model.Tier).CompareTo((int)a.Model.Tier);
                return byTier != 0 ? byTier : b.MarketValue.CompareTo(a.MarketValue);
            });

            foreach (var watch in watches) BuildWatchCard(list, watch);
        }

        private void BuildWatchCard(RectTransform list, WatchItem watch)
        {
            var g = Game;
            var card = UIKit.MakeCard(list, null, 30, 14);
            var info = WatchHeader(card, watch.Model, watch.Condition, 150f);
            UIKit.MakeLabel(info, "Alış: " + Money.Format(watch.purchasePrice) + "   ·   Piyasa: " + Money.Format(watch.MarketValue),
                Theme.FontSmall, Theme.TextMuted);

            var priceRow = UIKit.MakeRow(card, 16f);
            int id = watch.id;
            var minus = UIKit.MakeButton(priceRow, "-", Theme.Neutral, Act(() => g.AdjustListPrice(id, -1)), Theme.FontTitle, null, 100f, 24f);
            UIKit.SetLayout(minus.gameObject, minWidth: 120f, preferredWidth: 120f, flexibleWidth: 0f);

            var center = UIKit.MakeColumn(priceRow, 0f);
            UIKit.MakeLabel(center, "ETİKET", Theme.FontTiny, Theme.TextMuted, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.MakeLabel(center, Money.Format(watch.listPrice), Theme.FontLarge, Theme.Accent, TextAnchor.MiddleCenter, FontStyle.Bold);
            long profit = watch.listPrice - watch.purchasePrice;
            UIKit.MakeLabel(center, "Etiketten satarsan: " + Money.FormatSigned(profit), Theme.FontTiny, Theme.SignColor(profit),
                TextAnchor.MiddleCenter);

            var plus = UIKit.MakeButton(priceRow, "+", Theme.Neutral, Act(() => g.AdjustListPrice(id, +1)), Theme.FontTitle, null, 100f, 24f);
            UIKit.SetLayout(plus.gameObject, minWidth: 120f, preferredWidth: 120f, flexibleWidth: 0f);
        }
    }
}
