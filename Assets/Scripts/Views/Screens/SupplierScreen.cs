using System;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Toptancı (haritadaki depo). Saatler: raftaki açık kutulardan seçilir, alınan kutu el arabasına konur (her sabah
    /// yenilenir, pazarlıksız). Atölye: raftan sepete malzeme, kasada ödeme. Bayi: yetkili bayinin basılı kataloğu.
    /// </summary>
    public sealed partial class SupplierScreen : StoreScreen
    {
        public enum Tab
        {
            Watches = 0,
            Workshop = 1,
            Dealer = 2,
        }

        /// <summary>Açık sekme. Bakım penceresinden gelince Atölye açılır.</summary>
        public static Tab CurrentTab = Tab.Watches;

        /// <summary>Boş vitrinden gelince: hangi sekmede kalındıysa kalınsın saat rafı açılır.</summary>
        public static void OpenWatches(GameUI ui)
        {
            CurrentTab = Tab.Watches;
            ui.GoTo(GameUI.Place.Supplier);
        }

        private MiniVenue _scene;
        private string _sceneKey;
        private int _offer = -1; // raftan seçilen kutu

        public SupplierScreen(GameUI ui) : base(ui)
        {
        }

        public override string StateKey => base.StateKey + "|" + CurrentTab;

        protected override string VenueId => "toptanci";
        protected override string Title => "Toptancı";
        protected override string Icon => "truck";
        protected override string VendorName => "Rıza Usta";
        protected override Customer Vendor => new Customer { Female = false, Look = 1907, Tier = WatchTier.Markasiz };
        protected override float PanelHeight => CurrentTab == Tab.Workshop ? 520f : 550f;
        protected override bool AsList => CurrentTab == Tab.Dealer;

        protected override string Greeting() => DealerGreeting();

        public override void OnShow()
        {
            _scene = null;
            _sceneKey = null;
            _offer = -1;
            Array.Clear(_basket, 0, _basket.Length);
            _supply = -1;
            if (_openSupply < 0) return;
            _supply = _openSupply;
            int missing = 0;
            foreach (var n in Game.MissingSupplies())
                if (Repairs.SupplySlot(n.Defect, n.Grade) == _supply) missing = n.Count;
            _basket[_supply] = Math.Max(1, missing);
            _openSupply = -1;
        }

        public override void OnHide()
        {
            _openSupply = -1;
            _returnWatchId = 0;
        }

        // ------------------------------------------------------------------
        //  Sahne

        protected override MiniVenue Stage()
        {
            var g = Game;
            string key = CurrentTab + "|" + g.State.day;
            if (CurrentTab == Tab.Watches)
                foreach (var o in g.State.supplierOffers) key += "|" + o.modelId;
            if (_scene == null || key != _sceneKey)
            {
                _sceneKey = key;
                _scene = CurrentTab == Tab.Workshop ? Shelves() : Depot();
            }
            var supply = _scene as MiniSupply;
            if (supply != null) supply.Update(g);
            return _scene;
        }

        private MiniVenue Depot()
        {
            var g = Game;
            var offers = g.State.supplierOffers;
            var depot = new MiniDepot(Vendor, offers, Environment.TickCount);
            depot.Picked = i =>
            {
                _offer = i;
                var o = offers[i];
                depot.Say(o.sold ? "Onu aldın ya evlat, arabanda duruyor." : BoxPitch(o, i));
                Ui.RefreshNow();
            };
            bool any = offers.Exists(o => !o.sold && o.Model != null);
            depot.Say(g.ReadyDealerOrders > 0 ? "Bayiden siparişin geldi! BAYİ sekmesinden teslim al."
                : !any ? "Bugünlük mal bitti evlat. Yarın sabah kamyon yine gelir!"
                : g.InventoryFull ? "Vitrinin tıka basa dolu! Önce biraz sat, sonra gel."
                : "Hoş geldin! Beğendiğin kutuya dokun, raftan indireyim.");
            return depot;
        }

        private static string BoxPitch(SupplierOffer o, int i)
        {
            if (o.Model.Tier >= WatchTier.Luks) return "Aman dikkat, o kutu dükkân parası!";
            switch (i % 3)
            {
                case 0: return "Güzel parça. Sıfır, jelatini üstünde.";
                case 1: return "Bundan bir tane kaldı, sonra demedi deme.";
                default: return "Pazarlık yok ama fiyatım piyasanın altında!";
            }
        }

        // ------------------------------------------------------------------
        //  Panel

        private static readonly (string, string)[] Sections = { ("SAATLER", "watch"), ("ATÖLYE", "wrench"), ("BAYİ", "doc") };

        private void Sekmeler(RectTransform parent) => Tabs(parent, (int)CurrentTab, i =>
        {
            CurrentTab = (Tab)i;
            Ui.RefreshNow();
        }, Sections);

        protected override void BuildList(RectTransform list)
        {
            Sekmeler(list);
            BuildDealer(list);
        }

        protected override void BuildPanel(RectTransform panel)
        {
            Sekmeler(panel);
            if (CurrentTab == Tab.Workshop) SupplyPanel(panel);
            else WatchPanel(panel);
        }

        private void WatchPanel(RectTransform panel)
        {
            var g = Game;
            var offers = g.State.supplierOffers;
            if (_offer < 0 || _offer >= offers.Count || offers[_offer].Model == null)
            {
                _offer = offers.FindIndex(o => !o.sold && o.Model != null);
                if (_offer < 0) _offer = offers.FindIndex(o => o.Model != null);
            }
            (_scene as MiniDepot)?.Select(_offer);
            if (_offer < 0)
            {
                Head(panel, "truck", "RAFLAR BOŞ", "Bugün toptancıda saat kalmadı. Yarın sabah yeni teklifler gelir.");
                return;
            }
            var offer = offers[_offer];
            int index = _offer;
            var model = offer.Model;
            bool boxed = FullSet.Applies(model); // toptancı malı kutulu gelir, garanti belgesi yoktur
            long value = FullSet.Value(model, WatchCondition.Sifir, 0, boxed, false);
            double fx = g.FxMultiplier(model); // ithal saatin fiyatı bugünkü kurla oynar

            var row = UIKit.MakeRow(panel, 14f);
            var col = UIKit.MakeColumn(row, 2f);
            UIKit.MakeBold(col, BrandText(model), 26, Theme.TierColor(model.Tier));
            var name = UIKit.MakeBold(col, model.Name, 42, Theme.Text);
            UIKit.AddShadow(name);
            var tags = UIKit.MakeColumn(row, 8f, 0f, TextAnchor.MiddleRight);
            TierTag(tags, model.Tier, 25, 44f);
            CategoryTag(tags, model, 21, 40f, 2);

            var tiles = UIKit.MakeRow(panel, 12f, true);
            UIKit.MakeTile(tiles, "search", Theme.TextSoft, Money.Format(Money.RoundNice(value * fx)), "piyasa değeri", 100f, 31);
            UIKit.MakeTile(tiles, "tag", Theme.GoldLight, Money.Format(Money.RoundNice(value * fx * ShopGame.DefaultMarkup)), "önerilen etiket", 100f, 31, Theme.PositiveText);
            UIKit.MakeTile(tiles, "cabinet", Theme.TextSoft, g.StockCount + " / " + g.DisplayCapacity, "vitrinin", 100f, 31, g.InventoryFull ? Theme.Warning : Theme.Text);

            var note = UIKit.MakeRow(panel, 10f, false, TextAnchor.MiddleCenter);
            if (g.FxNotable(model))
            {
                var color = fx > 1.0 ? Theme.FxUp : Theme.FxDown;
                UIKit.MakeIcon(note, fx > 1.0 ? "arrowup" : "arrowdown", 32f, color);
                UIKit.MakeBold(note, "Kur: " + Fx.EffectText(model, fx), 25, color);
            }
            else UIKit.MakeLabel(note, "Sıfır saat" + (boxed ? ", kutulu ama garanti belgesiz" : "") + ". Raflar her sabah yenilenir.", 25, Theme.TextMuted);

            var buttons = UIKit.MakeRow(panel, 14f, true);
            var look = UIKit.MakeButton(buttons, "3D İNCELE", ButtonStyle.Dark, () => Watch3DViewer.Open(Ui.OverlayLayer, model, WatchCondition.Sifir, 0, g.State.day * 7 + index), "search", 112f, 32);
            UIKit.SetLayout(look.gameObject, preferredWidth: 0f, flexibleWidth: 1f);
            if (offer.sold)
            {
                var done = UIKit.MakeButton(buttons, "ARABANDA", ButtonStyle.Green, null, "check", 112f, 36);
                UIKit.SetLayout(done.gameObject, preferredWidth: 0f, flexibleWidth: 1.5f);
                UIKit.SetInteractable(done, false);
                return;
            }
            var can = g.CanBuyWatch(offer.price);
            var buy = UIKit.MakeButton(buttons, "RAFTAN AL  ·  " + Money.Format(offer.price), ButtonStyle.Gold, () =>
            {
                var r = g.BuySupplierOffer(index);
                Ui.Report(r);
                if (!r.Ok) return;
                var depot = _scene as MiniDepot;
                if (depot != null)
                {
                    depot.Take(index);
                    depot.Say(offers.Exists(o => !o.sold && o.Model != null) ? "Hayrını gör! Arabana koydum." : "Rafı boşalttın evlat, helal olsun!");
                }
                Ui.RefreshNow();
            }, "coin", 112f, 34, can.Ok ? null : g.InventoryFull ? "vitrinin dolu" : "kasada yeterli para yok");
            UIKit.SetLayout(buy.gameObject, preferredWidth: 0f, flexibleWidth: 1.5f);
            UIKit.SetInteractable(buy, can.Ok);
            if (!can.Ok) return;
            Tutorial.Tag(buy, "sup.buy");
            Tutorial.Offer("supplier", TutorialStep.Tap("sup.buy", "Raftan al, dükkânda kârla sat"));
        }
    }
}
