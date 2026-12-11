using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Saat fuarı (ayda bir hafta sonu): stant stant gezilir. Her standın satıcısı ve tarzı farklıdır; parça standında
    /// atölye malzemesi indirimlidir. Fuar sadece fuar günlerinde haritada görünür.
    /// </summary>
    public sealed class FairScreen : VenueScreen
    {
        private static readonly string[] ShortNames = { "İsviçre", "Japon", "Vintage", "Koleksiyon", "Parça" };

        private int _stand;

        public FairScreen(GameUI ui) : base(ui)
        {
        }

        public override string StateKey => base.StateKey + "|" + _stand;

        public override void OnShow()
        {
            _stand = 0;
        }

        private FairStand Stand => Markets.Stands[Mathf.Clamp(_stand, 0, Markets.Stands.Count - 1)];

        /// <summary>Rüştü Bey'in standı (Koleksiyoner Masası): dedenin saati burada sorulur.</summary>
        private static int CollectorStand
        {
            get
            {
                for (int i = 0; i < Markets.Stands.Count; i++)
                    if (Markets.Stands[i].Vendor == Heirloom.FairName) return i;
                return -1;
            }
        }

        protected override string VenueId => "fuar";
        protected override string Title => "Saat Fuarı";
        protected override string Icon => "tent";
        protected override string VendorName => Stand.Vendor + "  ·  " + Stand.Name;

        protected override Customer Vendor =>
            new Customer { Female = Stand.Female, Look = Stand.Look, Tier = _stand == 0 ? WatchTier.Luks : WatchTier.OrtaSegment };

        protected override string Greeting()
        {
            if (!Game.FairOpen) return "Fuar kapandı, stantlar toplanıyor. Gelecek ay yine bekleriz!";
            if (_stand == CollectorStand && Game.HeirloomStage == HeirloomStep.Fair)
                return "Hoş geldin evlat. Yüzün birine benziyor... Bir şey mi soracaktın?";
            return Stand.Greeting;
        }

        protected override void BuildList(RectTransform list)
        {
            var g = Game;
            var tabs = UIKit.MakeRow(list, 10f, true);
            for (int i = 0; i < Markets.Stands.Count; i++)
            {
                int index = i;
                var b = UIKit.MakeButton(tabs, ShortNames[i], i == _stand ? ButtonStyle.Gold : ButtonStyle.Dark, () =>
                {
                    if (_stand == index) return;
                    _stand = index;
                    Ui.RefreshNow();
                }, null, 80f, 24);
                UIKit.EqualWidth(b);
            }

            if (!g.FairOpen)
            {
                var card = UIKit.MakeCard(list, null, 30, 8);
                int month = Calendar.MonthNumber(g.State.day);
                int next = Calendar.FairStart(g.State.seed, month);
                if (next + 1 < g.State.day) next = Calendar.FairStart(g.State.seed, month + 1);
                UIKit.MakeWarning(card, "Fuar bugün yok. Sıradaki fuar: " + Calendar.DateText(next) + ". Tarihi telefondaki takvimde.",
                    Theme.TextSoft, "calendar");
                return;
            }

            var tiles = UIKit.MakeRow(list, 14f, true);
            UIKit.MakeTile(tiles, "cabinet", Theme.TextSoft, g.StockCount + " / " + g.DisplayCapacity, "vitrindeki saat", 112f, 38,
                g.InventoryFull ? Theme.Warning : Theme.Text);
            UIKit.MakeTile(tiles, "coin", null, Money.Format(g.State.money), "kasan", 112f, 38,
                g.State.money < 0 ? Theme.NegativeText : Theme.Text);

            if (g.HeirloomStage == HeirloomStep.Fair && CollectorStand >= 0)
            {
                if (_stand == CollectorStand)
                    HeirloomClue.Card(Ui, list, Heirloom.FairName, Heirloom.FairRole, Heirloom.FairPrompt, g.CanAskAtFair, g.AskAtFair);
                else
                    UIKit.MakeButton(list, "Rüştü Bey'e dedenin saatini sor", ButtonStyle.Dark, () =>
                    {
                        _stand = CollectorStand;
                        Ui.RefreshNow();
                    }, "doc", 96f, 28, "Koleksiyoner Masası'na git");
            }

            if (_stand == Markets.PartsStand)
            {
                BuildParts(list);
                return;
            }
            var indices = g.FairOfferIndices(_stand);
            foreach (int i in indices) OfferCard(list, g.State.fairOffers[i], i);
        }

        private void OfferCard(RectTransform list, FairOffer offer, int index)
        {
            var g = Game;
            var model = offer.Model;
            if (model == null) return;
            var card = UIKit.MakeCard(list, null, 26, 14);
            var row = UIKit.MakeRow(card, 22f);
            row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperLeft;
            var frame = UIKit.MakePanel(row, Theme.Shade, 24f, "Frame");
            UIKit.FixedSize(frame.gameObject, 190f, 230f);
            var watch = WatchIcon.Create(frame.transform, model, 160f, offer.defects);
            UIKit.Place(watch, 160f, 160f * WatchIcon.Aspect);
            if (offer.sold)
            {
                var dim = UIKit.MakePanel(frame.transform, new Color(0f, 0f, 0f, 0.55f), 24f, "Sold");
                UIKit.Stretch(dim.rectTransform);
            }

            var col = UIKit.MakeColumn(row, 4f);
            var brand = UIKit.MakeRow(col, 10f);
            UIKit.MakeBold(brand, BrandText(model), 24, Theme.TierColor(model.Tier));
            TierTag(brand, model.Tier, 22, 40f);
            UIKit.MakeBold(col, model.Name, 36, Theme.Text);
            CategoryRow(col, model, 20, 36f);
            var cond = UIKit.MakeRow(col, 10f);
            UIKit.MakeStars(cond, Stars((WatchCondition)offer.condition), 5, 28f);
            UIKit.MakeLabel(cond, Catalog.ConditionName((WatchCondition)offer.condition), 24, Theme.TextMuted);
            if (offer.defects != 0)
            {
                var d = UIKit.MakeRow(col, 8f);
                UIKit.MakeIcon(d, "wrench", 28f, Theme.Warning);
                UIKit.MakeBold(d, Repairs.Names(offer.defects), 24, Theme.Warning);
            }
            long value = Money.RoundNice(offer.MarketValue * g.FxMultiplier(model)); // bugünkü kurla
            int pct = value > 0 ? Mathf.RoundToInt(100f * offer.price / value) : 100;
            UIKit.MakeLabel(col, "Piyasa değeri " + Money.Format(value) + "  ·  fuar fiyatı %" + pct, 24, Theme.TextSoft);

            if (offer.sold)
            {
                var sold = UIKit.MakeButton(card, "SATIN ALINDI", ButtonStyle.Dark, null, "check", 100f, 34);
                UIKit.SetInteractable(sold, false);
                return;
            }
            var can = g.CanBuyWatch(offer.price);
            var buy = UIKit.MakeButton(card, "SATIN AL  ·  " + Money.Format(offer.price), ButtonStyle.Gold,
                Act(() => g.BuyFairOffer(index)), "coin", 104f, 36);
            UIKit.SetInteractable(buy, can.Ok);
        }

        private void BuildParts(RectTransform list)
        {
            var g = Game;
            UIKit.MakeWarning(list, "Fuar boyunca bütün atölye malzemeleri toptancıdan %" +
                                    Mathf.RoundToInt((float)(1 - Markets.PartsDiscount) * 100f) + " ucuz. Stok yap!", Theme.PositiveText, "tag");
            foreach (var r in Repairs.All)
            {
                var defect = r.Defect;
                var card = UIKit.MakeCard(list, null, 24, 10);
                var head = UIKit.MakeRow(card, 16f);
                UIKit.MakeIcon(head, r.Icon, 56f, Theme.GoldLight);
                UIKit.MakeBold(head, Repairs.SupplyName(defect), 34, Theme.Text);
                for (int grade = 0; grade < Repairs.SupplyGrades; grade++)
                {
                    int gr = grade;
                    long price = ShopGame.FairSupplyPrice(defect, grade);
                    long normal = Repairs.SupplyPrice(defect, grade);
                    var row = UIKit.MakeRow(card, 12f, true);
                    var info = UIKit.MakeColumn(row, 0f, 1f);
                    UIKit.MakeBold(info, Repairs.SupplyGradeName(grade) + "  ·  stok " + g.SupplyCount(defect, grade), 28, Theme.Text);
                    UIKit.MakeLabel(info, Money.Format(price) + " / adet  (toptancıda " + Money.Format(normal) + ")", 22, Theme.PositiveText);
                    foreach (int pack in new[] { 1, 5 })
                    {
                        int n = pack;
                        var b = UIKit.MakeButton(row, "+" + n, ButtonStyle.Gold, Act(() => g.BuyFairSupply(defect, gr, n)), null, 72f, 28,
                            Money.Format(price * n));
                        UIKit.SetLayout(b.gameObject, minWidth: 190f, preferredWidth: 190f);
                        UIKit.SetInteractable(b, g.State.money >= price * n);
                    }
                }
            }
        }
    }

    /// <summary>
    /// Bit pazarı (ayın ilk ve son pazarı): üç tezgâh, her birinde beş eski saat. Uzaktan hepsi birbirine benzer;
    /// yakından bakma hakkın sınırlıdır. Çoğu hurdadır, arada taklit vardır, nadiren değerli bir saat çıkar.
    /// </summary>
    public sealed class FleaScreen : VenueScreen
    {
        private int _stall;

        public FleaScreen(GameUI ui) : base(ui)
        {
        }

        public override string StateKey => base.StateKey + "|" + _stall;

        public override void OnShow()
        {
            _stall = 0;
        }

        private int Stall => Mathf.Clamp(_stall, 0, Markets.FleaStalls - 1);

        protected override string VenueId => "bitpazari";
        protected override string Title => "Bit Pazarı";
        protected override string Icon => "search";
        protected override string VendorName => Markets.StallNames[Stall];

        protected override Customer Vendor =>
            new Customer { Female = Markets.StallFemale[Stall], Look = Markets.StallLooks[Stall], Tier = WatchTier.Markasiz };

        protected override string Greeting()
        {
            if (!Game.FleaOpen) return "Pazar bitti, tezgâhları topluyoruz. Ayın ilk ve son pazarı yine buradayız!";
            switch (Stall)
            {
                case 0: return "Gel abi gel! Hepsi çalışır, garantisi benden. Ne bakıyorsun, al gitsin!";
                case 1: return "Rahmetli kocamın koleksiyonundan... Değerini bilen alsın.";
                default: return "Kiloyla da veririm! Pazarlık yok ama fiyatlar zaten yerde.";
            }
        }

        protected override void BuildList(RectTransform list)
        {
            var g = Game;
            var tabs = UIKit.MakeRow(list, 10f, true);
            for (int i = 0; i < Markets.FleaStalls; i++)
            {
                int index = i;
                var b = UIKit.MakeButton(tabs, Markets.StallNames[i], i == Stall ? ButtonStyle.Gold : ButtonStyle.Dark, () =>
                {
                    if (_stall == index) return;
                    _stall = index;
                    Ui.RefreshNow();
                }, null, 80f, 24);
                UIKit.EqualWidth(b);
            }

            if (!g.FleaOpen)
            {
                var card = UIKit.MakeCard(list, null, 30, 8);
                UIKit.MakeWarning(card, "Bit pazarı bugün kurulmadı. Ayın 7'si ve 28'i (pazar) gel.", Theme.TextSoft, "calendar");
                return;
            }

            var tiles = UIKit.MakeRow(list, 14f, true);
            UIKit.MakeTile(tiles, "search", Theme.GoldLight, g.FleaLooksLeft + " / " + g.FleaLooksMax, "yakından bakma hakkı", 112f, 38,
                g.FleaLooksLeft > 0 ? Theme.Text : Theme.Warning);
            UIKit.MakeTile(tiles, "coin", null, Money.Format(g.State.money), "kasan", 112f, 38,
                g.State.money < 0 ? Theme.NegativeText : Theme.Text);
            if (g.HeirloomStage == HeirloomStep.Flea)
                HeirloomClue.Card(Ui, list, Heirloom.FleaName, Heirloom.FleaRole, Heirloom.FleaPrompt, g.CanAskAtFlea, g.AskAtFlea);
            UIKit.MakeWarning(list, "Uzaktan bakınca saatler birbirine benzer. Yakından bakınca markası, hâli ve taklit olup olmadığı anlaşılır. " +
                                    "Pazarlık yok; ucuz görünen her şey kelepir değildir!", Theme.TextSoft, "info");

            var items = g.FleaItems;
            for (int i = 0; i < items.Count; i++)
                if (items[i].stall == Stall) ItemCard(list, items[i], i);
        }

        private void ItemCard(RectTransform list, FleaItem item, int index)
        {
            var g = Game;
            var model = item.Model;
            var card = UIKit.MakeCard(list, null, 24, 12);
            var row = UIKit.MakeRow(card, 20f);
            row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperLeft;
            var frame = UIKit.MakePanel(row, Theme.Shade, 22f, "Frame");
            UIKit.FixedSize(frame.gameObject, 170f, 200f);
            if (item.looked && model != null)
            {
                var watch = WatchIcon.Create(frame.transform, model, 140f, item.defects);
                UIKit.Place(watch, 140f, 140f * WatchIcon.Aspect);
            }
            else
            {
                var ic = UIKit.MakeIcon(frame.transform, "watch", 110f, new Color(0.75f, 0.68f, 0.58f, 0.9f));
                UIKit.Place(ic.rectTransform, 110f, 110f);
                var q = UIKit.MakeBold(frame.transform, "?", 60, Theme.GoldLight, TextAnchor.MiddleCenter);
                UIKit.Place(q.rectTransform, 60f, 70f, 52f, -58f);
            }
            if (item.sold)
            {
                var dim = UIKit.MakePanel(frame.transform, new Color(0f, 0f, 0f, 0.55f), 22f, "Sold");
                UIKit.Stretch(dim.rectTransform);
            }

            var col = UIKit.MakeColumn(row, 4f);
            if (item.looked)
            {
                if (item.fake)
                    UIKit.MakeTag(col, "TAKLİT", Theme.Negative, Theme.Text, 22, 42f, "warning");
                else if (model != null)
                {
                    var brand = UIKit.MakeRow(col, 10f);
                    UIKit.MakeBold(brand, BrandText(model), 24, Theme.TierColor(model.Tier));
                    TierTag(brand, model.Tier, 22, 40f);
                    CategoryRow(col, model, 20, 36f);
                }
                var t = UIKit.MakeLabel(col, Markets.LookText(item), 26, item.fake ? Theme.NegativeText : Theme.Text, TextAnchor.MiddleLeft,
                    FontStyle.Bold);
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
                if (!item.fake)
                    UIKit.MakeLabel(col, "Tahmini değer " + Money.Format(item.TrueValue), 24, Theme.TextSoft);
            }
            else
            {
                var t = UIKit.MakeLabel(col, Markets.VagueName(item), 30, Theme.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
                UIKit.MakeLabel(col, "Ne olduğunu anlamak için yakından bak.", 22, Theme.TextMuted);
            }
            UIKit.MakeBold(col, "Fiyat: " + Money.Format(item.price), 30, Theme.GoldLight);

            if (item.sold)
            {
                var sold = UIKit.MakeButton(card, "SATILDI", ButtonStyle.Dark, null, "check", 96f, 32);
                UIKit.SetInteractable(sold, false);
                return;
            }
            var buttons = UIKit.MakeRow(card, 14f, true);
            if (!item.looked)
            {
                var look = UIKit.MakeButton(buttons, "YAKINDAN BAK", ButtonStyle.Dark, Act(() => g.LookAtFlea(index)), "search", 96f, 28,
                    "kalan hak: " + g.FleaLooksLeft);
                UIKit.SetLayout(look.gameObject, flexibleWidth: 1f);
                UIKit.SetInteractable(look, g.FleaLooksLeft > 0);
            }
            var buy = UIKit.MakeButton(buttons, "AL  ·  " + Money.Format(item.price), ButtonStyle.Gold, Act(() => g.BuyFlea(index)), "coin", 96f,
                30);
            UIKit.SetLayout(buy.gameObject, flexibleWidth: 1f);
            UIKit.SetInteractable(buy, g.CanBuyWatch(item.price).Ok);
        }
    }
}
