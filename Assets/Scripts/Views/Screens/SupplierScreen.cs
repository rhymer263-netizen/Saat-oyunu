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
            if (CurrentTab == Tab.Workshop)
                return "Kendi bakımını kendin yapana malzeme toptan! Ustaya verdiğin paranın yarısına gelir.";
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
        //  Atölye: aletler ve bakım malzemesi
        // ------------------------------------------------------------------

        private void BuildWorkshop(RectTransform list)
        {
            var g = Game;
            var tiles = UIKit.MakeRow(list, 14f, true);
            UIKit.MakeTile(tiles, "coin", null, Money.Format(g.State.money), "kasan", 112f, 38,
                g.State.money < 0 ? Theme.NegativeText : Theme.Text);
            int total = 0;
            foreach (int c in g.State.supplies) total += c;
            UIKit.MakeTile(tiles, "wrench", Theme.TextSoft, total.ToString(), "malzeme stokta", 112f, 38, Theme.Text);

            UIKit.MakeWarning(list, "Bakımı KENDİN YAP'arken saatin sınıfına uygun bir malzeme harcanır " +
                                    "(markasız saate basit, lükse lüks malzeme). Ustaya verince malzeme gerekmez ama pahalıdır.",
                Theme.TextSoft, "info");

            Section(list, "Aletler");
            foreach (var tool in Repairs.Tools) ToolCard(list, tool);

            Section(list, "Hediye paketi");
            GiftBoxCard(list);

            Section(list, "Nadir aletler");
            RareToolsCard(list);

            Section(list, "Bakım malzemesi");
            foreach (var r in Repairs.All) SupplyCard(list, r);
        }

        private void GiftBoxCard(RectTransform list)
        {
            var g = Game;
            var card = UIKit.MakeCard(list, null, 24, 10);
            var row = UIKit.MakeRow(card, 18f);
            UIKit.MakeIcon(row, "gift", 64f, Theme.Hex(0xE07AA0));
            var col = UIKit.MakeColumn(row, 2f, 1f);
            UIKit.MakeBold(col, "Kurdeleli hediye kutusu  ·  stok " + g.State.giftBoxes, 32, Theme.Text);
            var d = UIKit.MakeLabel(col, "Hediye arayan müşteriye sattıktan sonra paket yap: saatin fiyatının %6'sı kadar fazladan öder " +
                                         "(en az 30 TL). Özel günlerden önce stok yap!", 24, Theme.TextMuted);
            d.horizontalOverflow = HorizontalWrapMode.Wrap;
            var buy = UIKit.MakeButton(card, ShopGame.GiftBoxPack + " KUTU AL  ·  " + Money.Format(ShopGame.GiftBoxPackCost), ButtonStyle.Gold,
                Act(g.BuyGiftBoxes), "coin", 88f, 32);
            UIKit.SetInteractable(buy, g.State.money >= ShopGame.GiftBoxPackCost);
        }

        /// <summary>Satılmayan, sadece Hikmet Usta'nın sınavından kazanılan aletler.</summary>
        private void RareToolsCard(RectTransform list)
        {
            var g = Game;
            var card = UIKit.MakeCard(list, null, 24, 10);
            UIKit.MakeLabel(card, "Bunlar satılmaz! Hikmet Usta ayda bir uğrar; sınavını 3 yıldızla geçersen hediye eder.", 24, Theme.TextMuted)
                .horizontalOverflow = HorizontalWrapMode.Wrap;
            foreach (var t in Contests.RareTools)
            {
                bool owned = g.State.rareTools.Contains(t.Id);
                var row = UIKit.MakeRow(card, 16f);
                UIKit.MakeIcon(row, owned ? t.Icon : "lock", 52f, owned ? Theme.Positive : Theme.TextDim);
                var col = UIKit.MakeColumn(row, 0f, 1f);
                UIKit.MakeBold(col, t.Name + (owned ? "  ·  ATÖLYENDE" : ""), 28, owned ? Theme.PositiveText : Theme.TextSoft);
                var d = UIKit.MakeLabel(col, t.Description, 22, Theme.TextMuted);
                d.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
        }

        private void ToolCard(RectTransform list, ToolDef tool)
        {
            var g = Game;
            bool owned = g.HasTool(tool.Id);
            bool unlocked = g.ToolUnlocked(tool);
            var card = UIKit.MakeCard(list, null, 24, 10);
            var row = UIKit.MakeRow(card, 18f);
            UIKit.MakeIcon(row, unlocked || owned ? tool.Icon : "lock", 64f, owned ? Theme.Positive : unlocked ? Theme.GoldLight : Theme.TextDim);
            var col = UIKit.MakeColumn(row, 2f, 1f);
            UIKit.MakeBold(col, tool.Name, 34, Theme.Text);
            var d = UIKit.MakeLabel(col, owned ? "Atölyende. " + Repairs.Get(tool.Defect).Name + " yapabilirsin."
                : unlocked ? tool.Description
                : "Tecrübe gerekli: önce " + g.ToolNeedText(tool) + " yap.",
                24, unlocked || owned ? Theme.TextMuted : Theme.Warning);
            d.horizontalOverflow = HorizontalWrapMode.Wrap;
            if (owned) return;
            if (!unlocked) NeedBars(g, card, tool);
            var buy = UIKit.MakeButton(card, "ALETİ AL  ·  " + Money.Format(tool.Cost), ButtonStyle.Gold,
                Act(() => g.BuyTool(tool.Id)), "coin", 88f, 32);
            UIKit.SetInteractable(buy, g.CanBuyTool(tool.Id).Ok);
        }

        /// <summary>Aletin tecrübe şartları için ilerleme çubukları (ör. Temizlik 2/4).</summary>
        internal static void NeedBars(ShopGame g, Transform parent, ToolDef tool)
        {
            foreach (var n in tool.Needs)
            {
                int done = Mathf.Min(n.Count, g.RepairsDone(n.Defect));
                var row = UIKit.MakeRow(parent, 12f);
                UIKit.MakeIcon(row, Repairs.Get(n.Defect).Icon, 34f, done >= n.Count ? Theme.PositiveText : Theme.GoldLight);
                var name = UIKit.MakeBold(row, Repairs.Get(n.Defect).Name, 24, Theme.TextSoft);
                UIKit.SetLayout(name.gameObject, minWidth: 230f, preferredWidth: 230f);
                var track = UIKit.MakePanel(row, new Color(0f, 0f, 0f, 0.35f), 12f, "Track");
                UIKit.SetLayout(track.gameObject, minHeight: 24f, preferredHeight: 24f, preferredWidth: 0f, flexibleWidth: 1f);
                var fill = UIKit.MakePanel(track.transform, done >= n.Count ? Theme.Positive : Theme.Gold, 12f, "Fill");
                fill.rectTransform.anchorMin = Vector2.zero;
                fill.rectTransform.anchorMax = new Vector2(n.Count > 0 ? done / (float)n.Count : 1f, 1f);
                fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
                UIKit.MakeBold(row, done + " / " + n.Count, 24, done >= n.Count ? Theme.PositiveText : Theme.Text, TextAnchor.MiddleRight);
            }
        }

        private void SupplyCard(RectTransform list, RepairDef r)
        {
            var g = Game;
            var defect = r.Defect;
            var card = UIKit.MakeCard(list, null, 24, 10);
            var head = UIKit.MakeRow(card, 16f);
            UIKit.MakeIcon(head, r.Icon, 56f, Theme.GoldLight);
            var col = UIKit.MakeColumn(head, 0f, 1f);
            UIKit.MakeBold(col, Repairs.SupplyName(defect), 34, Theme.Text);
            var tool = Repairs.ToolFor(defect);
            bool usable = g.CanDoRepair(defect);
            UIKit.MakeLabel(col, usable ? r.Name + " için, her bakımda 1 adet." : "Kullanmak için " + tool.Name + " gerekir.",
                24, usable ? Theme.TextMuted : Theme.Warning);

            for (int grade = 0; grade < Repairs.SupplyGrades; grade++)
            {
                int gr = grade;
                long price = Repairs.SupplyPrice(defect, grade);
                int stock = g.SupplyCount(defect, grade);
                var row = UIKit.MakeRow(card, 12f, true);
                var info = UIKit.MakeColumn(row, 0f, 1f);
                UIKit.MakeBold(info, Repairs.SupplyGradeName(grade) + "  ·  stok " + stock, 28,
                    stock > 0 ? Theme.Text : Theme.TextMuted);
                UIKit.MakeLabel(info, Catalog.TierName((WatchTier)grade) + " saatler  ·  " + Money.Format(price) + " / adet", 22, Theme.TextMuted);
                foreach (int pack in Repairs.PackSizes)
                {
                    int n = pack;
                    var b = UIKit.MakeButton(row, "+" + n, ButtonStyle.Gold, Act(() => g.BuySupply(defect, gr, n)), null, 72f, 28,
                        Money.Format(price * n));
                    UIKit.SetLayout(b.gameObject, minWidth: 200f, preferredWidth: 200f);
                    UIKit.SetInteractable(b, g.CanBuySupply(defect, gr, n).Ok);
                }
            }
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
        }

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
            var stars = UIKit.MakeRow(info, 10f);
            UIKit.MakeStars(stars, Stars(WatchCondition.Sifir), 5, 34f);
            UIKit.MakeBold(stars, Catalog.ConditionName(WatchCondition.Sifir) + (boxed ? "  ·  kutulu, belgesiz" : ""), 26, Theme.TextMuted);
            UIKit.MakeSpacer(info, 6f);
            InfoLine(info, "search", "Piyasa değeri", Money.Format(value));
            InfoLine(info, "tag", "Önerilen etiket", Money.Format(Money.RoundNice(value * ShopGame.DefaultMarkup)));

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
