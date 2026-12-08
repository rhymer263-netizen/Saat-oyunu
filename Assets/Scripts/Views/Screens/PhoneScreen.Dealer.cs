using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    // Telefon: Bayi — yetkili bayiden sıfır, kutulu ve garanti belgeli saat siparişi.
    public sealed partial class PhoneScreen
    {
        private static readonly Color DealerBlue = Theme.Hex(0x1F3A8A);
        private static readonly Color DealerGold = Theme.Hex(0xE8C15A);

        private string DealerAlert()
        {
            var g = Game;
            int ready = g.ReadyDealerOrders;
            if (ready > 0) return ready + " siparişin geldi, bayinin deposunda bekliyor. Vitrinde yer açıp teslim al!";
            var open = g.OpenDealerOrders;
            if (open.Count > 0)
            {
                var o = open[0];
                return o.Model.FullName + " yolda: " + Dealer.ArrivalText(o.arriveDay, g.State.day) + ".";
            }
            int models = g.DealerModels.Count;
            return models > 0
                ? models + " modeli bayiden sipariş edebilirsin: sıfır, kutulu, belgeli."
                : "Bir modeli satınca bayi o modeli sana da gönderir.";
        }

        private void BuildDealer(ScreenHost host, RectTransform area)
        {
            var g = Game;
            var list = host.MakeScrollIn(area, 26f, 40f, 20f, 26);
            bool closed = g.Phase == DayPhase.Evening;

            var head = UIKit.MakeCard(list, DealerBlue, 28, 10f, false);
            var row = UIKit.MakeRow(head, 18f);
            UIKit.MakeIcon(row, "watch", 64f, DealerGold);
            var col = UIKit.MakeColumn(row, 2f, 1f);
            UIKit.MakeBold(col, "YETKİLİ BAYİ", 34, DealerGold);
            var d = UIKit.MakeLabel(col, "Sıfır, kutulu ve garanti belgeli saat. Sadece daha önce SATTIĞIN modeller açık. Fiyat piyasaya " +
                                         "yakın: kâr payı düşük ama saat garantili ve tam takım.", 24, Theme.TextSoft);
            d.horizontalOverflow = HorizontalWrapMode.Wrap;
            var tiles = UIKit.MakeRow(head, 12f, true);
            UIKit.MakeTile(tiles, "coin", null, Money.Format(g.State.money), "kasan", 100f, 30);
            UIKit.MakeTile(tiles, "truck", DealerGold, g.OpenDealerOrders.Count + " / " + Dealer.MaxOpenOrders, "açık sipariş", 100f, 30);
            if (closed) UIKit.MakeWarning(head, "Mesai bitti. Bayi yarın sabah sipariş alır.", Theme.TextSoft, "moon");

            // Siparişlerim: açıklar ve son teslim alınanlar
            var orders = new List<DealerOrder>(g.State.dealerOrders);
            orders.Reverse();
            orders = orders.FindAll(o => o.Open || o.doneDay >= g.State.day - 2);
            if (orders.Count > 0)
            {
                Section(list, "Siparişlerim");
                foreach (var o in orders) OrderRow(list, o, closed);
            }

            // Sipariş verilebilen modeller
            var models = g.DealerModels;
            Section(list, "Sipariş ver (" + models.Count + " model)");
            if (models.Count == 0)
            {
                var empty = Card(list);
                var t = UIKit.MakeLabel(empty, "Henüz açık model yok. Bayi bir modeli ancak onu satmış dükkâna verir: müşterilerden, " +
                                               "toptancıdan ya da mezattan aldığın bir saati sat, o model burada açılsın.", 26, Theme.TextMuted);
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
            foreach (var m in models) ModelRow(list, m, closed);

            // Kilitli modeller: markaya göre
            Section(list, "Kilitli modeller");
            var locked = Card(list, 24, 8f);
            UIKit.MakeLabel(locked, "Bu modellerden birini sattığında bayide açılır.", 24, Theme.TextMuted);
            var brands = new List<string>();
            foreach (var m in Catalog.Models)
                if (Dealer.Sells(m) && !g.HasSold(m.Id) && !brands.Contains(m.Brand)) brands.Add(m.Brand);
            if (brands.Count == 0) UIKit.MakeBold(locked, "Hepsi açık! Bütün modelleri en az bir kez sattın.", 26, Theme.PositiveText);
            foreach (string b in brands)
            {
                var names = new List<string>();
                WatchTier tier = WatchTier.Ekonomik;
                foreach (var m in Catalog.Models)
                    if (m.Brand == b && !g.HasSold(m.Id))
                    {
                        names.Add(m.Name);
                        tier = m.Tier;
                    }
                var line = UIKit.MakeRow(locked, 10f);
                line.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperLeft;
                UIKit.MakeIcon(line, "lock", 30f, Theme.TextDim);
                var text = UIKit.MakeLabel(line, "<b>" + UIKit.UpperTr(b) + "</b>  " + string.Join(", ", names), 24, Theme.TextSoft);
                text.supportRichText = true;
                text.horizontalOverflow = HorizontalWrapMode.Wrap;
                UIKit.SetLayout(text.gameObject, flexibleWidth: 1f);
                text.color = Color.Lerp(Theme.TextSoft, Theme.TierColor(tier), 0.35f);
            }
        }

        private void OrderRow(RectTransform list, DealerOrder o, bool closed)
        {
            var g = Game;
            var card = Card(list, 22, 8f);
            var row = UIKit.MakeRow(card, 16f);
            var icon = WatchIcon.Create(row, o.Model, 80f);
            UIKit.FixedSize(icon.gameObject, 80f, 80f * WatchIcon.Aspect);
            var col = UIKit.MakeColumn(row, 2f, 1f);
            UIKit.MakeBold(col, o.Model.FullName, 28, Theme.Text);
            var status = o.Status == DealerOrderStatus.Ready ? Theme.Warning
                : o.Status == DealerOrderStatus.Delivered ? Theme.PositiveText
                : o.Status == DealerOrderStatus.Cancelled ? Theme.TextDim : Theme.TextSoft;
            UIKit.MakeBold(col, Dealer.StatusText(o, g.State.day), 24, status);
            UIKit.MakeLabel(col, "Ödenen " + Money.Format(o.price), 22, Theme.TextMuted);

            int id = o.id;
            if (o.Status == DealerOrderStatus.Ready)
            {
                var b = UIKit.MakeButton(card, "TESLİM AL", ButtonStyle.Green, Act(() => g.ClaimDealerOrder(id)), "check", 80f, 28,
                    g.InventoryFull ? "önce vitrinde yer aç" : "vitrine koy");
                UIKit.SetInteractable(b, !closed && !g.InventoryFull);
            }
            else if (o.Status == DealerOrderStatus.OnTheWay)
            {
                long refund = Dealer.CancelRefund(o);
                var b = UIKit.MakeButton(card, "İPTAL ET", ButtonStyle.Dark, Act(() => g.CancelDealerOrder(id)), "x", 72f, 24,
                    Money.Format(refund) + " iade · %" + Mathf.RoundToInt((float)Dealer.CancelFee * 100f) + " kesinti");
                UIKit.SetInteractable(b, !closed);
            }
        }

        private void ModelRow(RectTransform list, WatchModel m, bool closed)
        {
            var g = Game;
            long price = g.DealerPrice(m);
            long value = Dealer.NewValue(m);
            int days = g.DealerDays(m);
            int loyalty = g.DealerLoyalty(m.Brand);
            int margin = price > 0 ? Mathf.RoundToInt((value - price) * 100f / price) : 0;

            var card = Card(list, 22, 8f);
            var row = UIKit.MakeRow(card, 16f);
            var icon = WatchIcon.Create(row, m, 90f);
            UIKit.FixedSize(icon.gameObject, 90f, 90f * WatchIcon.Aspect);
            var col = UIKit.MakeColumn(row, 2f, 1f);
            UIKit.MakeBold(col, UIKit.UpperTr(m.Brand) + "  ·  " + Catalog.TierName(m.Tier), 22, Theme.TierColor(m.Tier));
            UIKit.MakeBold(col, m.Name, 30, Theme.Text);
            UIKit.MakeLabel(col, "Piyasa " + Money.Format(value) + "  ·  kâr payı ~%" + margin, 22, Theme.TextMuted);
            string when = Dealer.OnWaitlist(m) ? "Bekleme listesi: " + days + " gün" : days == 1 ? "Yarın sabah teslim" : days + " günde teslim";
            UIKit.MakeLabel(col, when + (loyalty > 0 ? "  ·  sadakat " + loyalty + "/" + Dealer.MaxLoyalty : ""), 22,
                Dealer.OnWaitlist(m) ? Theme.Warning : Theme.TextSoft);

            string id = m.Id;
            var buy = UIKit.MakeButton(card, "SİPARİŞ VER  ·  " + Money.Format(price), ButtonStyle.Blue, Act(() => g.OrderFromDealer(id)),
                "truck", 76f, 26);
            UIKit.SetInteractable(buy, !closed && g.CanOrderFromDealer(m).Ok);
        }
    }
}
