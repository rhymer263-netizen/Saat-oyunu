using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Ana ekran: sabah hazırlığı, müşterilerle pazarlık ve gün sonu raporu.
    /// </summary>
    public sealed class ShopScreen : ScreenView
    {
        private static readonly string[] Tips =
        {
            "Satıcıların ilk fiyatı genelde yüksektir. Karşı teklif ver ama sabırlarına dikkat et!",
            "Etiket fiyatlarını Vitrin sekmesinden ayarlayabilirsin. Çok pahalı saat satılmaz, çok ucuz saat kâr getirmez.",
            "Vitrin dolunca müşteriden saat alamazsın. Vitrini Geliştir sekmesinden büyüt.",
            "Adil fiyata alış yaptıkça ve satış yaptıkça itibarın artar. Sabrı tükenen müşteri itibarını düşürür.",
            "Toptancı her sabah yeni saatler getirir. Sıfır saat pahalıdır ama vitrinin boş kalmaz.",
            "Pahalı semtlerde zengin müşteriler var ama kira da yüksek.",
            "Premium ve Lüks saat müşterileri ancak güvenlikli dükkana gelir.",
            "Başka semtte dükkan açınca eski dükkanın şube olarak para kazandırmaya devam eder.",
            "Aradığını bulamayan alıcının bütçesine bak: vitrinine ne koyman gerektiğini söyler.",
        };

        public ShopScreen(GameUI ui) : base(ui)
        {
        }

        public override string StateKey => Game.Phase + "|" + Game.State.day + "|" + Game.State.customerIndex;

        public override void Build(RectTransform list)
        {
            switch (Game.Phase)
            {
                case DayPhase.Morning:
                    BuildMorning(list);
                    break;
                case DayPhase.Open:
                    var n = Game.Current;
                    if (n == null) BuildNoCustomersLeft(list);
                    else if (n.IsOpen) BuildNegotiation(list, n);
                    else BuildOutcome(list, n);
                    break;
                default:
                    BuildEvening(list);
                    break;
            }
        }

        // ------------------------------------------------------------------
        //  Sabah
        // ------------------------------------------------------------------

        private void BuildMorning(RectTransform list)
        {
            var g = Game;
            var district = g.ActiveDistrict;

            var card = UIKit.MakeCard(list);
            Hint(card, "GÜN " + g.State.day + "  ·  SABAH");
            Title(card, district.Name + " dükkanın açılmayı bekliyor");
            Hint(card, district.Description);
            UIKit.MakeDivider(card);
            UIKit.MakeInfoRow(card, "Vitrindeki saatler", g.StockCount + " / " + g.DisplayCapacity,
                g.InventoryFull ? Theme.Warning : Theme.Text);
            UIKit.MakeInfoRow(card, "Beklenen müşteri", "~" + g.ExpectedCustomers);
            UIKit.MakeInfoRow(card, "Günlük kira (tüm dükkanlar)", "-" + Money.Format(g.TotalDailyRent), Theme.Negative);
            if (g.State.shops.Count > 1)
                UIKit.MakeInfoRow(card, "Şubelerden gelir", "+" + Money.Format(g.TotalBranchIncome), Theme.Positive);
            var mix = UIKit.MakeLabel(card, "Müşteri profili: " + TierMix(district, g.MaxTradeTier), Theme.FontSmall, Theme.TextMuted);
            mix.supportRichText = true;

            if (g.SecurityLimitsCustomers)
                Warning(card, "Güvenlik yetersiz: pahalı saat müşterileri bu dükkana gelmiyor. Geliştir sekmesine bak.");
            if (g.InventoryFull)
                Warning(card, "Vitrin dolu: bugün müşterilerden saat alamazsın. Etiketleri düşürmeyi ya da vitrini büyütmeyi düşün.");
            if (g.StockCount == 0)
                Warning(card, "Vitrin boş! Alıcılar eli boş döner. Toptancıdan saat alabilirsin.");

            var last = g.State.lastReport;
            if (last != null && last.day > 0)
            {
                long change = last.moneyEnd - last.moneyStart;
                UIKit.MakeInfoRow(card, "Dünkü kasa değişimi", Money.FormatSigned(change), Theme.SignColor(change));
            }

            UIKit.MakeButton(list, "DÜKKANI AÇ", Theme.Accent, Act(g.StartDay), Theme.FontLarge, Theme.OnAccent, 150f);

            var tip = UIKit.MakeCard(list, Theme.SurfaceDeep, 30, 10);
            UIKit.MakeLabel(tip, "İPUCU", Theme.FontTiny, Theme.Accent, TextAnchor.MiddleLeft, FontStyle.Bold);
            Hint(tip, Tips[(g.State.day - 1) % Tips.Length]);
        }

        // ------------------------------------------------------------------
        //  Pazarlık
        // ------------------------------------------------------------------

        private void BuildNegotiation(RectTransform list, Negotiation n)
        {
            var g = Game;
            var customer = n.Customer;
            var watch = customer.Watch;
            var model = watch.Model;

            ProgressRow(list, n);
            CustomerCard(list, n, n.PlayerBuys ? "Saatini satmak istiyor" : "Saat almak istiyor",
                n.PlayerBuys ? Theme.Accent : Theme.Positive);

            // Saat kartı
            var wcard = UIKit.MakeCard(list);
            var info = WatchHeader(wcard, model, watch.Condition);
            UIKit.MakeLabel(info, "Piyasa değeri: " + Money.Format(customer.MarketValue), Theme.FontSmall, Theme.TextMuted);
            if (!n.PlayerBuys)
            {
                UIKit.MakeLabel(info, "Alış: " + Money.Format(watch.purchasePrice) + "   ·   Etiket: " + Money.Format(n.ListPrice),
                    Theme.FontSmall, Theme.TextMuted);
            }

            // Teklif
            var offerCard = UIKit.MakeCard(list, Theme.SurfaceAlt, 30, 6);
            UIKit.MakeLabel(offerCard, n.PlayerBuys ? "İSTEDİĞİ FİYAT" : "TEKLİF ETTİĞİ FİYAT", Theme.FontTiny,
                Theme.TextMuted, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.MakeLabel(offerCard, Money.Format(n.Offer), Theme.FontHuge, Theme.Accent, TextAnchor.MiddleCenter, FontStyle.Bold);
            if (n.PlayerBuys)
            {
                int pct = customer.MarketValue > 0 ? (int)System.Math.Round(100.0 * n.Offer / customer.MarketValue) : 0;
                UIKit.MakeLabel(offerCard, "Piyasa değerinin " + Money.PercentPossessive(pct), Theme.FontSmall, Theme.TextMuted,
                    TextAnchor.MiddleCenter);
            }
            else
            {
                long profit = n.Offer - watch.purchasePrice;
                UIKit.MakeLabel(offerCard, "Bu fiyata satarsan kâr: " + Money.FormatSigned(profit), Theme.FontSmall,
                    Theme.SignColor(profit), TextAnchor.MiddleCenter, FontStyle.Bold);
            }

            // Eylemler
            if (n.PlayerBuys)
            {
                var canBuy = g.CanBuyWatch(n.Offer);
                var accept = UIKit.MakeButton(list, "KABUL ET  ·  " + Money.Format(n.Offer) + " öde", Theme.Positive,
                    Act(g.AcceptOffer), Theme.FontLarge, null, 140f);
                accept.interactable = canBuy.Ok;
                if (!canBuy.Ok) Warning(list, canBuy.Message);
            }
            else
            {
                UIKit.MakeButton(list, "SAT  ·  " + Money.Format(n.Offer), Theme.Positive, Act(g.AcceptOffer),
                    Theme.FontLarge, null, 140f);
            }

            var options = n.CounterOptions();
            if (options.Count > 0)
            {
                Hint(list, n.PlayerBuys ? "Karşı teklif ver (daha az öde):" : "Karşı teklif ver (daha fazla iste):");
                var row = UIKit.MakeRow(list, 16f, true);
                foreach (long price in options)
                {
                    long p = price;
                    var b = UIKit.MakeButton(row, Money.Format(p), Theme.Neutral, Act(() => g.Counter(p)), Theme.FontSmall);
                    if (n.PlayerBuys) b.interactable = g.CanBuyWatch(p).Ok;
                }
            }

            UIKit.MakeButton(list, n.PlayerBuys ? "İstemiyorum" : "Satmıyorum", Color.Lerp(Theme.Negative, Theme.Surface, 0.35f),
                Act(g.Reject), Theme.FontBody, null, 110f);
        }

        // ------------------------------------------------------------------
        //  Sonuç
        // ------------------------------------------------------------------

        private void BuildOutcome(RectTransform list, Negotiation n)
        {
            var g = Game;
            ProgressRow(list, n);

            string status;
            Color color;
            switch (n.State)
            {
                case DealState.Deal:
                    status = "ANLAŞTINIZ!";
                    color = Theme.Positive;
                    break;
                case DealState.Left:
                    status = "MÜŞTERİ KIZIP GİTTİ";
                    color = Theme.Negative;
                    break;
                case DealState.NoMatch:
                    status = "ELİ BOŞ GİTTİ";
                    color = Theme.Warning;
                    break;
                default:
                    status = "MÜŞTERİ AYRILDI";
                    color = Theme.TextMuted;
                    break;
            }

            CustomerCard(list, n, status, color);

            var card = UIKit.MakeCard(list);
            if (n.Customer.Watch != null)
                WatchHeader(card, n.Customer.Watch.Model, n.Customer.Watch.Condition, 140f);
            if (!string.IsNullOrEmpty(n.ResultText))
                UIKit.MakeLabel(card, n.ResultText, Theme.FontBody, Theme.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
            if (n.State == DealState.NoMatch)
            {
                Hint(card, "Aradığı: " + Catalog.TierName(n.Customer.Tier) + " saat  ·  Bütçesi: ~" + Money.Format(n.Customer.Budget));
            }

            string next = g.HasMoreCustomers ? "SONRAKİ MÜŞTERİ" : "GÜNÜ BİTİR";
            UIKit.MakeButton(list, next, Theme.Accent, Act(g.NextCustomer), Theme.FontLarge, Theme.OnAccent, 150f);
        }

        private void BuildNoCustomersLeft(RectTransform list)
        {
            var card = UIKit.MakeCard(list);
            Title(card, "Bugünkü müşteriler bitti");
            Hint(card, "Dükkanı kapatıp günün hesabını görelim.");
            UIKit.MakeButton(list, "GÜNÜ BİTİR", Theme.Accent, Act(Game.CloseDay), Theme.FontLarge, Theme.OnAccent, 150f);
        }

        // ------------------------------------------------------------------
        //  Akşam (gün sonu raporu)
        // ------------------------------------------------------------------

        private void BuildEvening(RectTransform list)
        {
            var g = Game;
            var r = g.State.today;

            var card = UIKit.MakeCard(list);
            Hint(card, "GÜN " + r.day + "  ·  AKŞAM");
            Title(card, "Gün sonu raporu");
            UIKit.MakeDivider(card);
            UIKit.MakeInfoRow(card, "Gelen müşteri", r.customers.ToString());
            UIKit.MakeInfoRow(card, "Satılan saat", r.sold + " adet");
            UIKit.MakeInfoRow(card, "Satış cirosu", "+" + Money.Format(r.revenue), Theme.Positive);
            UIKit.MakeInfoRow(card, "Satışlardan kâr", Money.FormatSigned(r.profit), Theme.SignColor(r.profit));
            UIKit.MakeInfoRow(card, "Alınan saat", r.bought + " adet");
            if (r.spent > 0) UIKit.MakeInfoRow(card, "Saat alımları", "-" + Money.Format(r.spent), Theme.Negative);
            if (r.invested > 0) UIKit.MakeInfoRow(card, "Yatırım (geliştirme/dükkan)", "-" + Money.Format(r.invested), Theme.Negative);
            UIKit.MakeInfoRow(card, "Kira", "-" + Money.Format(r.rent), Theme.Negative);
            if (r.branchIncome > 0) UIKit.MakeInfoRow(card, "Şubelerden gelir", "+" + Money.Format(r.branchIncome), Theme.Positive);
            UIKit.MakeDivider(card);
            long change = r.moneyEnd - r.moneyStart;
            UIKit.MakeInfoRow(card, "Kasa değişimi", Money.FormatSigned(change), Theme.SignColor(change), Theme.FontLarge);
            int repChange = r.reputationEnd - r.reputationStart;
            UIKit.MakeInfoRow(card, "İtibar", (repChange > 0 ? "+" : "") + repChange, Theme.SignColor(repChange));
            if (r.missedBuyers > 0) UIKit.MakeInfoRow(card, "Aradığını bulamayan alıcı", r.missedBuyers.ToString(), Theme.Warning);
            if (r.walkouts > 0) UIKit.MakeInfoRow(card, "Sabrı tükenip giden", r.walkouts.ToString(), Theme.Negative);

            if (g.State.money < 0)
            {
                var warn = UIKit.MakeCard(list, Color.Lerp(Theme.Negative, Theme.Surface, 0.6f));
                UIKit.MakeLabel(warn, "Kasa eksiye düştü! Kira ödemeye devam ediyorsun; vitrindeki saatleri satarak toparlan.",
                    Theme.FontBody, Theme.Text);
            }

            UIKit.MakeButton(list, "YENİ GÜNE BAŞLA", Theme.Accent, Act(g.AdvanceToNextDay), Theme.FontLarge, Theme.OnAccent, 150f);
        }

        // ------------------------------------------------------------------
        //  Ortak parçalar
        // ------------------------------------------------------------------

        private void ProgressRow(RectTransform list, Negotiation n)
        {
            var row = UIKit.MakeRow(list, 12f);
            var label = UIKit.MakeLabel(row, "MÜŞTERİ " + (n.Customer.Index + 1) + " / " + Game.State.customersToday,
                Theme.FontSmall, Theme.TextMuted, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.SetLayout(label.gameObject, flexibleWidth: 1f);

            if (n.IsOpen && n.MaxPatience > 0)
            {
                UIKit.MakeLabel(row, "Sabır", Theme.FontSmall, Theme.TextMuted, TextAnchor.MiddleRight);
                for (int i = 0; i < n.MaxPatience; i++)
                {
                    var dot = UIKit.MakeCircle(row, i < n.Patience ? Theme.Accent : Theme.SurfaceAlt, "Patience");
                    UIKit.FixedSize(dot.gameObject, 34f, 34f);
                }
            }
        }

        private static void CustomerCard(RectTransform list, Negotiation n, string subtitle, Color subtitleColor)
        {
            var card = UIKit.MakeCard(list);
            var top = UIKit.MakeRow(card, 26f);
            CustomerAvatar.Create(top, n.Customer, 130f);
            var col = UIKit.MakeColumn(top, 6f);
            UIKit.MakeLabel(col, n.Customer.Name, Theme.FontLarge, Theme.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.MakeLabel(col, subtitle, Theme.FontBody, subtitleColor, TextAnchor.MiddleLeft, FontStyle.Bold);

            if (!string.IsNullOrEmpty(n.Line))
            {
                var bubble = UIKit.MakeCard(card, Theme.SurfaceAlt, 28, 0);
                UIKit.MakeLabel(bubble, "“" + n.Line + "”", Theme.FontBody, Theme.Text, TextAnchor.MiddleLeft, FontStyle.Italic);
            }
        }
    }
}
