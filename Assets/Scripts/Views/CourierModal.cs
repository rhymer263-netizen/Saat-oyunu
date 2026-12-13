using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Kurye: her dükkânın kendi vitrini var. Şubenin vitrinindeki saati bugünkü dükkâna getirir ya da tezgâhtaki
    /// saati şubeye gönderir. Bir saate dokunmak yeter.
    /// </summary>
    public static class CourierModal
    {
        private const int Columns = 5;
        private static readonly Color TileColor = Theme.Hex(0x2A2330);

        public static void Open(GameUI ui, int shopIndex, bool bring = true)
        {
            var g = ui.Game;
            if (shopIndex < 0 || shopIndex >= g.State.shops.Count || shopIndex == g.State.activeShop) return;
            var shop = g.State.shops[shopIndex];
            var here = g.ActiveShop;
            var branchStock = g.StockOf(shop);
            var modal = Modal.Open(ui.OverlayLayer, "Kurye", "truck");

            UIKit.MakeLabel(modal.Body, "Bugün " + here.District.Name + " dükkânındasın. Şube: " + shop.District.Name + ".", 30,
                Theme.TextSoft, TextAnchor.MiddleCenter);

            var tabs = UIKit.MakeRow(modal.Body, 14f, true);
            var getTab = UIKit.MakeButton(tabs, "Getir", bring ? ButtonStyle.Gold : ButtonStyle.Dark, () =>
            {
                modal.Close();
                Open(ui, shopIndex, true);
            }, "arrowdown", 88f, 28, shop.District.Name + " vitrini " + branchStock.Count + "/" + g.CapacityOf(shop));
            UIKit.EqualWidth(getTab);
            var sendTab = UIKit.MakeButton(tabs, "Gönder", bring ? ButtonStyle.Dark : ButtonStyle.Gold, () =>
            {
                modal.Close();
                Open(ui, shopIndex, false);
            }, "arrowup", 88f, 28, "tezgâhın " + g.State.inventory.Count + "/" + g.DisplayCapacity);
            UIKit.EqualWidth(sendTab);

            var source = new List<WatchItem>(bring ? branchStock : g.State.inventory);
            source.Sort((a, b) => b.MarketValue.CompareTo(a.MarketValue));
            if (source.Count == 0)
            {
                UIKit.MakeLabel(modal.Body, bring ? shop.District.Name + " vitrininde saat yok." : "Tezgâhında saat yok.", 30,
                    Theme.TextMuted, TextAnchor.MiddleCenter);
            }
            else
            {
                UIKit.MakeLabel(modal.Body, bring
                        ? "Getirmek istediğin saate dokun: tezgâhına gelir."
                        : "Göndermek istediğin saate dokun: " + shop.District.Name + " vitrinine gider.", 26,
                    Theme.TextMuted, TextAnchor.MiddleCenter);
                Grid(modal.Body, source, w =>
                {
                    var r = bring ? g.BringFromShop(shopIndex, w.id) : g.SendToShop(w.id, shopIndex);
                    ui.Report(r);
                    modal.Close();
                    ui.RefreshNow();
                    if (r.Ok) Open(ui, shopIndex, bring);
                });
                Tutorial.Offer("courier", TutorialStep.Tap("courier.tile", bring
                    ? "Kurye: şubedeki bir saate dokun, bugünkü dükkânının tezgâhına gelir."
                    : "Kurye: tezgâhındaki bir saate dokun, şubenin vitrinine gider. Üstteki sekmeden yönü değiştirirsin."));
            }

            if (g.TellerOf(shop) == null)
                UIKit.MakeWarning(modal.Body, shop.District.Name + " şubesinde tezgâhtar yok: oradaki saatler satılmaz, öylece bekler.",
                    Theme.Warning);
            else if (!bring)
                UIKit.MakeLabel(modal.Body, "Tezgâhtar " + g.TellerOf(shop).name + " şubede satar; ama limitini (" +
                                            Money.Format((long)(g.TellerLimit(shop, g.TellerOf(shop)) * Branches.SellLimit)) +
                                            ") aşan saat için seni arar.", 24, Theme.TextMuted, TextAnchor.MiddleCenter);
            UIKit.MakeButton(modal.Body, "Kapat", ButtonStyle.Dark, modal.Close, "x", 96f, 34);
        }

        internal static void Grid(RectTransform parent, List<WatchItem> watches, System.Action<WatchItem> action)
        {
            RectTransform row = null;
            for (int i = 0; i < watches.Count; i++)
            {
                if (i % Columns == 0)
                {
                    row = UIKit.MakeRow(parent, 12f, true);
                    UIKit.SetLayout(row.gameObject, minHeight: 200f, preferredHeight: 200f);
                    row.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = true;
                }
                var w = watches[i];
                var tile = UIKit.MakePanel(row, TileColor, 22f, "Tile");
                tile.raycastTarget = true;
                UIKit.SetLayout(tile.gameObject, preferredWidth: 0f, flexibleWidth: 1f, minHeight: 200f);
                var pic = WatchIcon.Create(tile.transform, w.Model, 96f, w.defects);
                UIKit.Set(pic, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(96f, 96f * WatchIcon.Aspect));
                string label = w.KnownFake ? "<color=#FF8E84>SAHTE</color>"
                    : w.IsBroken ? "<color=#FFC46B>bozuk</color>"
                    : Money.Digits(w.MarketValue);
                var price = UIKit.MakeBold(tile.transform, label, 24, Theme.GoldLight, TextAnchor.MiddleCenter);
                price.supportRichText = true;
                var prt = price.rectTransform;
                prt.anchorMin = new Vector2(0f, 0f);
                prt.anchorMax = new Vector2(1f, 0f);
                prt.pivot = new Vector2(0.5f, 0f);
                prt.sizeDelta = new Vector2(0f, 34f);
                prt.anchoredPosition = new Vector2(0f, 10f);
                var item = w;
                var pick = UIKit.AddButton(tile, () => action(item));
                if (i == 0) Tutorial.Tag(pick, "courier.tile");
            }
            if (row != null)
                for (int i = watches.Count % Columns; i != 0 && i < Columns; i++)
                {
                    var spacer = UIKit.MakeRect("Empty", row);
                    UIKit.SetLayout(spacer.gameObject, preferredWidth: 0f, flexibleWidth: 1f);
                }
        }
    }
}
