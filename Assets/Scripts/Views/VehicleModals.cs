using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Vasıta pencereleri: arabayı bir dükkânın kapısına park etmek, yattaki vitrine saat koymak/indirmek ve
    /// helikopterle uçulan Cenevre fuarının stantları.
    /// </summary>
    public static class VehicleModals
    {
        // ------------------------------------------------------------------
        //  Park
        // ------------------------------------------------------------------

        public static void OpenPark(GameUI ui, CarDef car)
        {
            var g = ui.Game;
            var modal = Modal.Open(ui.OverlayLayer, "Kapıya park et", "car");
            UIKit.MakeLabel(modal.Body, car.Name + " hangi dükkânın önünde dursun? O dükkâna zengin müşteri şansı +%" +
                                        (Vehicles.ParkRichChance(car) * 100).ToString("0.#") + " gelir, müşteriler de arabayı konuşur.",
                30, Theme.TextSoft, TextAnchor.MiddleCenter);
            int at = g.ParkedShopOf(car.Id);
            for (int i = 0; i < g.State.shops.Count; i++)
            {
                var shop = g.State.shops[i];
                var other = ShopGame.ParkedCarAt(shop);
                string sub = i == at ? "araba şu an burada"
                    : other != null ? "önünde " + other.Name + " var (garaja çekilir)"
                    : i == g.State.activeShop ? "bugün buradasın" : "kapı boş";
                int index = i;
                var b = UIKit.MakeButton(modal.Body, shop.District.Name, i == at ? ButtonStyle.Gold : ButtonStyle.Blue, () =>
                {
                    modal.Close();
                    ui.Report(g.ParkCar(car.Id, index));
                    ui.RefreshNow();
                }, i == at ? "check" : "map", 96f, 30, sub);
                UIKit.SetInteractable(b, i != at);
            }
            if (at >= 0)
                UIKit.MakeButton(modal.Body, "Garaja çek", ButtonStyle.Dark, () =>
                {
                    modal.Close();
                    ui.Report(g.UnparkCar(car.Id));
                    ui.RefreshNow();
                }, "home", 96f, 30);
            UIKit.MakeButton(modal.Body, "Kapat", ButtonStyle.Dark, modal.Close, "x", 96f, 34);
        }

        // ------------------------------------------------------------------
        //  Yattaki vitrin
        // ------------------------------------------------------------------

        public static void OpenYacht(GameUI ui, bool bring)
        {
            var g = ui.Game;
            var modal = Modal.Open(ui.OverlayLayer, "Yattaki vitrin", "watch");
            UIKit.MakeLabel(modal.Body, g.BodrumSeason
                    ? "Bodrum sezonu açık: yattaki saatler her akşam turistlere piyasanın %10-30 üstüne satılabilir."
                    : "Sezon kapalı: yattaki saatler Haziran'dan Eylül sonuna kadar Bodrum'da turistlere satılır.",
                28, Theme.TextSoft, TextAnchor.MiddleCenter);

            var tabs = UIKit.MakeRow(modal.Body, 14f, true);
            var getTab = UIKit.MakeButton(tabs, "İndir", bring ? ButtonStyle.Gold : ButtonStyle.Dark, () =>
            {
                modal.Close();
                OpenYacht(ui, true);
            }, "arrowdown", 88f, 28, "yatta " + g.State.yachtStock.Count + "/" + Vehicles.YachtCapacity);
            UIKit.EqualWidth(getTab);
            var sendTab = UIKit.MakeButton(tabs, "Yata koy", bring ? ButtonStyle.Dark : ButtonStyle.Gold, () =>
            {
                modal.Close();
                OpenYacht(ui, false);
            }, "arrowup", 88f, 28, "tezgâhın " + g.State.inventory.Count + "/" + g.DisplayCapacity);
            UIKit.EqualWidth(sendTab);

            var source = new List<WatchItem>(bring ? g.State.yachtStock : g.State.inventory);
            source.Sort((a, b) => b.MarketValue.CompareTo(a.MarketValue));
            if (source.Count == 0)
                UIKit.MakeLabel(modal.Body, bring ? "Yatta saat yok." : "Tezgâhında saat yok.", 30, Theme.TextMuted, TextAnchor.MiddleCenter);
            else
            {
                UIKit.MakeLabel(modal.Body, bring ? "İndirmek istediğin saate dokun: tezgâhına gelir."
                    : "Yata koymak istediğin saate dokun.", 26, Theme.TextMuted, TextAnchor.MiddleCenter);
                CourierModal.Grid(modal.Body, source, w =>
                {
                    var r = bring ? g.BringFromYacht(w.id) : g.SendToYacht(w.id);
                    ui.Report(r);
                    modal.Close();
                    ui.RefreshNow();
                    if (r.Ok) OpenYacht(ui, bring);
                });
            }
            UIKit.MakeButton(modal.Body, "Kapat", ButtonStyle.Dark, modal.Close, "x", 96f, 34);
        }

        // ------------------------------------------------------------------
        //  Cenevre fuarı
        // ------------------------------------------------------------------

        public static void OpenGeneva(GameUI ui)
        {
            var g = ui.Game;
            var modal = Modal.Open(ui.OverlayLayer, "Cenevre Fuarı", "tent");
            UIKit.MakeLabel(modal.Body, "Helikopterle geldiğin uluslararası fuar: lüks ve ultra lüks saatler, piyasanın altında.",
                28, Theme.TextSoft, TextAnchor.MiddleCenter);
            var offers = g.State.genevaOffers;
            for (int i = 0; i < offers.Count; i++)
            {
                var o = offers[i];
                var row = UIKit.MakeRow(modal.Body, 16f, true);
                UIKit.SetLayout(row.gameObject, minHeight: 150f, preferredHeight: 150f);
                var pic = WatchIcon.Create(row, o.Model, 100f, 0);
                UIKit.SetLayout(pic.gameObject, 100f, 100f * WatchIcon.Aspect, 100f, 100f * WatchIcon.Aspect);
                var col = UIKit.MakeColumn(row, 2f);
                UIKit.MakeBold(col, o.Model.FullName, 30, Theme.Text).horizontalOverflow = HorizontalWrapMode.Wrap;
                UIKit.MakeLabel(col, Catalog.ConditionName((WatchCondition)o.condition) + " · piyasa " + Money.Format(o.MarketValue), 24,
                    Theme.TextMuted);
                int index = i;
                var buy = UIKit.MakeButton(row, o.sold ? "Satıldı" : Money.Format(o.price), o.sold ? ButtonStyle.Dark : ButtonStyle.Gold, () =>
                {
                    var r = g.BuyGenevaOffer(index);
                    ui.Report(r);
                    modal.Close();
                    ui.RefreshNow();
                    if (r.Ok) OpenGeneva(ui);
                }, o.sold ? "check" : "coin", 90f, 26);
                UIKit.SetLayout(buy.gameObject, preferredWidth: 300f, minWidth: 300f);
                UIKit.SetInteractable(buy, !o.sold && g.State.money >= o.price);
            }
            UIKit.MakeButton(modal.Body, "Kapat", ButtonStyle.Dark, modal.Close, "x", 96f, 34);
        }
    }
}
