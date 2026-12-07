using SaatOyunu.Core;
using UnityEngine;

namespace SaatOyunu.Views
{
    /// <summary>Toptancı: her sabah yenilenen sıfır saat teklifleri.</summary>
    public sealed class SupplierScreen : ScreenView
    {
        public SupplierScreen(GameUI ui) : base(ui)
        {
        }

        public override string StateKey => "toptanci|" + Game.State.day;

        public override void Build(RectTransform list)
        {
            var g = Game;

            var header = UIKit.MakeCard(list);
            Title(header, "Toptancı");
            Hint(header, "Sıfır, kutulu saatler. Fiyat pazarlıksız; teklifler her sabah yenilenir ve " +
                         "aktif dükkanının müşteri profiline göre gelir.");
            UIKit.MakeInfoRow(header, "Vitrin", g.StockCount + " / " + g.DisplayCapacity, g.InventoryFull ? Theme.Warning : Theme.Text);
            UIKit.MakeInfoRow(header, "Kasa", Money.Format(g.State.money), Theme.Accent);
            if (g.InventoryFull) Warning(header, "Vitrin dolu: yeni saat almak için önce satış yap ya da vitrini büyüt.");

            var offers = g.State.supplierOffers;
            for (int i = 0; i < offers.Count; i++)
            {
                var offer = offers[i];
                var model = offer.Model;
                if (model == null) continue;

                var card = UIKit.MakeCard(list, null, 30, 14);
                var info = WatchHeader(card, model, WatchCondition.Sifir, 150f);
                long value = Catalog.MarketValue(model, WatchCondition.Sifir);
                UIKit.MakeLabel(info, "Piyasa değeri: " + Money.Format(value), Theme.FontSmall, Theme.TextMuted);
                UIKit.MakeLabel(info, "Önerilen etiket: " + Money.Format(Money.RoundNice(value * ShopGame.DefaultMarkup)),
                    Theme.FontSmall, Theme.TextMuted);

                int index = i;
                if (offer.sold)
                {
                    var sold = UIKit.MakeButton(card, "SATIN ALINDI", Theme.Neutral, null, Theme.FontBody, Theme.TextMuted, 110f);
                    sold.interactable = false;
                }
                else
                {
                    var buy = UIKit.MakeButton(card, "SATIN AL  ·  " + Money.Format(offer.price), Theme.Accent,
                        Act(() => g.BuySupplierOffer(index)), Theme.FontBody, Theme.OnAccent, 110f);
                    buy.interactable = g.CanBuyWatch(offer.price).Ok;
                }
            }
        }
    }
}
