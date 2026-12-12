using SaatOyunu.Core;
using UnityEngine;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Toptancı (haritadaki depo): her sabah yenilenen sıfır, kutulu saat teklifleri (pazarlıksız), yetkili bayi kataloğu
    /// ve atölye malzemesi.
    /// </summary>
    public sealed partial class SupplierScreen : VenueScreen
    {
        public enum Tab
        {
            Watches = 0,
            Dealer = 1,
            Workshop = 2,
        }

        private static readonly Color Velvet = Theme.Hex(0x3A1424);

        /// <summary>Açık sekme. Bakım penceresinden gelince Atölye açılır.</summary>
        public static Tab CurrentTab = Tab.Watches;

        public SupplierScreen(GameUI ui) : base(ui)
        {
        }

        public override string StateKey => base.StateKey + "|" + CurrentTab;

        protected override string VenueId => "toptanci";
        protected override string Title => "Toptancı";
        protected override string Icon => "truck";
        protected override string VendorName => "Rıza Usta";
        protected override Customer Vendor => new Customer { Female = false, Look = 1907, Tier = WatchTier.Markasiz };

        protected override string Greeting()
        {
            var g = Game;
            if (CurrentTab == Tab.Workshop) return WorkshopGreeting();
            if (CurrentTab == Tab.Dealer) return DealerGreeting();
            if (g.ReadyDealerOrders > 0) return "Bayiden siparişin geldi, arkada bekliyor! BAYİ sekmesinden teslim al.";
            bool any = false;
            foreach (var o in g.State.supplierOffers)
                if (!o.sold && o.Model != null) any = true;
            if (!any) return "Bugünlük mal bitti evlat. Yarın sabah kamyon yine gelir!";
            if (g.InventoryFull) return "Vitrinin tıka basa dolu! Önce biraz sat, sonra gel.";
            return "Hoş geldin! Sıfır saatler kutusunda (garanti belgesi bayide olur). Pazarlık yok ama fiyatım piyasanın altında.";
        }

        protected override void BuildList(RectTransform list)
        {
            var tabs = UIKit.MakeRow(list, 12f, true);
            TabButton(tabs, Tab.Watches, "SAATLER", "watch", null);
            int ready = Game.ReadyDealerOrders;
            TabButton(tabs, Tab.Dealer, "BAYİ", "truck", ready > 0 ? ready + " sipariş geldi" : "katalog");
            TabButton(tabs, Tab.Workshop, "ATÖLYE", "wrench", "malzeme");

            switch (CurrentTab)
            {
                case Tab.Workshop:
                    BuildWorkshop(list);
                    break;
                case Tab.Dealer:
                    BuildDealer(list);
                    break;
                default:
                    BuildWatches(list);
                    break;
            }
        }

        private void TabButton(RectTransform row, Tab tab, string label, string icon, string sub)
        {
            var b = UIKit.MakeButton(row, label, CurrentTab == tab ? ButtonStyle.Gold : ButtonStyle.Dark, () =>
            {
                if (CurrentTab == tab) return;
                CurrentTab = tab;
                Ui.RefreshNow();
            }, icon, 96f, 30, sub);
            UIKit.EqualWidth(b);
        }

        // ------------------------------------------------------------------
        //  Saatler
        // ------------------------------------------------------------------

        private void BuildWatches(RectTransform list)
        {
            var g = Game;
            var tiles = UIKit.MakeRow(list, 14f, true);
            UIKit.MakeTile(tiles, "cabinet", Theme.TextSoft, g.StockCount + " / " + g.DisplayCapacity, "vitrindeki saat",
                112f, 38, g.InventoryFull ? Theme.Warning : Theme.Text);
            UIKit.MakeTile(tiles, "coin", null, Money.Format(g.State.money), "kasan", 112f, 38,
                g.State.money < 0 ? Theme.NegativeText : Theme.Text);
            if (g.InventoryFull)
                UIKit.MakeWarning(list, "Vitrin dolu: yeni saat almak için önce satış yap ya da mobilyacıdan vitrin dolabını büyüt.");

            var offers = g.State.supplierOffers;
            int shown = 0;
            _tagBuy = true;
            for (int i = 0; i < offers.Count; i++)
            {
                var offer = offers[i];
                if (offer.Model == null) continue;
                OfferCard(list, offer, i);
                shown++;
            }
            if (shown == 0)
            {
                var empty = UIKit.MakeCard(list, null, 30, 8);
                UIKit.MakeWarning(empty, "Bugün toptancıda saat kalmadı. Yarın sabah yeni teklifler gelir.", Theme.TextSoft, "info");
            }
            else if (!_tagBuy)
                Tutorial.Offer("supplier", TutorialStep.Tap("sup.buy",
                    "Toptancıdan sıfır saat alırsın. Beğendiğin saatin SATIN AL düğmesine bas: saat vitrinine gelir, sonra kârla satarsın."));
        }

        private bool _tagBuy;

        private void OfferCard(RectTransform list, SupplierOffer offer, int index)
        {
            var g = Game;
            var model = offer.Model;
            bool boxed = FullSet.Applies(model); // toptancı malı kutulu gelir, garanti belgesi yoktur
            long value = FullSet.Value(model, WatchCondition.Sifir, 0, boxed, false);

            var card = UIKit.MakeCard(list, null, 28, 20);
            var row = UIKit.MakeRow(card, 26f);
            row.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperLeft;

            // Kadife zeminli küçük vitrin kutusu içinde saat
            var display = UIKit.MakePanel(row, Velvet, 24f, "Display");
            UIKit.FixedSize(display.gameObject, 220f, 300f);
            var spot = UIKit.MakeArt(display.transform, "Cabinet/spot", "Spot");
            UIKit.Stretch(spot.rectTransform, 0f, 0f, 0f, 30f);
            var watch = WatchIcon.Create(display.transform, model, 180f);
            UIKit.Place(watch, 180f, 180f * WatchIcon.Aspect, 0f, 10f);
            if (offer.sold)
            {
                var dim = UIKit.MakePanel(display.transform, new Color(0f, 0f, 0f, 0.55f), 24f, "Sold");
                UIKit.Stretch(dim.rectTransform);
            }

            var info = UIKit.MakeColumn(row, 8f, 1f, TextAnchor.UpperLeft);
            var brandRow = UIKit.MakeRow(info, 12f);
            UIKit.MakeBold(brandRow, BrandText(model), 26, Theme.TierColor(model.Tier));
            TierTag(brandRow, model.Tier, 24, 44f);
            var name = UIKit.MakeLabel(info, model.Name, 46, Theme.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.AddShadow(name);
            CategoryRow(info, model, 22, 40f);
            var stars = UIKit.MakeRow(info, 10f);
            UIKit.MakeStars(stars, Stars(WatchCondition.Sifir), 5, 34f);
            UIKit.MakeBold(stars, Catalog.ConditionName(WatchCondition.Sifir) + (boxed ? "  ·  kutulu, belgesiz" : ""), 26, Theme.TextMuted);
            UIKit.MakeSpacer(info, 6f);
            double fx = g.FxMultiplier(model); // ithal saatin fiyatı bugünkü kurla oynar
            InfoLine(info, "search", "Piyasa değeri", Money.Format(Money.RoundNice(value * fx)));
            InfoLine(info, "tag", "Önerilen etiket", Money.Format(Money.RoundNice(value * fx * ShopGame.DefaultMarkup)));
            if (g.FxNotable(model))
            {
                var fxColor = fx > 1.0 ? Theme.FxUp : Theme.FxDown;
                var fxRow = UIKit.MakeRow(info, 10f);
                UIKit.MakeIcon(fxRow, fx > 1.0 ? "arrowup" : "arrowdown", 34f, fxColor);
                UIKit.MakeBold(fxRow, "Kur: " + Fx.EffectText(model, fx), 26, fxColor);
            }

            if (offer.sold)
            {
                var sold = UIKit.MakeButton(card, "SATIN ALINDI", ButtonStyle.Dark, null, "check", 116f, 40);
                UIKit.SetInteractable(sold, false);
                return;
            }

            var can = g.CanBuyWatch(offer.price);
            var buy = UIKit.MakeButton(card, "SATIN AL  ·  " + Money.Format(offer.price), ButtonStyle.Gold,
                Act(() => g.BuySupplierOffer(index)), "coin", 116f, 42);
            UIKit.SetInteractable(buy, can.Ok);
            if (_tagBuy && can.Ok)
            {
                _tagBuy = false;
                Tutorial.Tag(buy, "sup.buy");
            }
            if (!can.Ok && !g.InventoryFull && !string.IsNullOrEmpty(can.Message))
                UIKit.MakeWarning(card, can.Message, Theme.TextMuted, "info");
        }

        private static void InfoLine(Transform parent, string icon, string label, string value)
        {
            var row = UIKit.MakeRow(parent, 10f);
            UIKit.MakeIcon(row, icon, 34f, Theme.TextMuted);
            UIKit.MakeBold(row, label + ":", 28, Theme.TextMuted);
            UIKit.MakeBold(row, value, 30, Theme.TextWarm);
        }
    }
}
