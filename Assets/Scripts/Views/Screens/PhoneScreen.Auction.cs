using System;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    // Canlı Mezat'ın listeleri: bugünün lotları ve mezata koyabileceğin saatler. Her lot kendi sahnesinde durur
    // (Art/Phone/mezat_*). Süren mezat ve satış canlandırması PhoneScreen.cs'te.
    public sealed partial class PhoneScreen
    {
        private const float StageAspect = 660f / 800f;   // Art/Phone/mezat_*.jpg
        private const float PedestalTop = 0.2f;          // kürsünün üstü (resmin yüksekliğine oranı)
        private const float LotWidth = 318f;
        private const float SellWidth = 236f;
        private static readonly string[] StageColors = { "bordo", "lacivert", "yesil" };
        private static readonly Color AuctionSoft = Theme.Hex(0xFFC9C4);

        private void BuildAuction(ScreenHost host, RectTransform area)
        {
            var g = Game;
            if (g.Auction != null && !g.Auction.Hall)
            {
                BuildLive(host, area, g.Auction);
                return;
            }
            if (_sale != null)
            {
                BuildSale(host, area, _sale);
                return;
            }

            RectTransform tabs;
            var page = TabBar(area, AppShade(App.Auction), out tabs);
            AuctionTab(tabs, false, "Saat al", "gavel");
            AuctionTab(tabs, true, "Saatini sat", "tag");
            var list = host.MakeScrollIn(page, 22f, 40f, 22f, 26);
            if (_sellTab) BuildSellList(list);
            else BuildLotList(list);
        }

        private void AuctionTab(RectTransform tabs, bool sell, string label, string icon)
        {
            TabButton(tabs, _sellTab == sell, label, icon, AuctionSoft, Color.white, Theme.Hex(0x9A1D34), false, () =>
            {
                _sellTab = sell;
                Ui.RefreshNow();
            });
        }

        // ------------------------------------------------------------------
        //  Sahneli kart
        // ------------------------------------------------------------------

        /// <summary>Solunda sahne, sağında bilgi sütunu olan kart. Dönen kartın altına fiyat ve düğme eklenir.</summary>
        private static RectTransform LotCard(RectTransform list, string color, float width, out RectTransform col, Action<RectTransform> show)
        {
            var card = Card(list, 20, 16f);
            var row = UIKit.MakeRow(card, 22f, false, TextAnchor.UpperLeft);
            var stage = UIKit.MakePanel(row, Theme.Hex(0x2A1420), 26f, "Stage");
            UIKit.FixedSize(stage.gameObject, width, width / StageAspect);
            stage.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            UIKit.Stretch(UIKit.MakeArt(stage.transform, "Phone/mezat_" + color, "Art").rectTransform);
            show(stage.rectTransform);
            col = UIKit.MakeColumn(row, 8f, 1f, TextAnchor.UpperLeft);
            return card;
        }

        /// <summary>Kürsünün üstünde duran saat.</summary>
        private static void StageWatch(RectTransform stage, WatchModel model, int defects, float width)
        {
            float w = width * 0.5f, h = w * WatchIcon.Aspect;
            OnPedestal(stage, WatchIcon.Create(stage, model, w, defects), width, w, h);
        }

        private static void OnPedestal(RectTransform stage, RectTransform item, float width, float w, float h)
        {
            float top = width / StageAspect * PedestalTop;
            var shade = UIKit.MakeCircle(stage, new Color(0f, 0f, 0f, 0.35f), "Shadow");
            var bottom = new Vector2(0.5f, 0f);
            UIKit.Set(shade.rectTransform, bottom, new Vector2(0.5f, 0.5f), new Vector2(0f, top + 4f), new Vector2(w * 0.8f, w * 0.14f));
            item.SetAsLastSibling();
            UIKit.Set(item, bottom, bottom, new Vector2(0f, top), new Vector2(w, h));
        }

        private static void StageTag(RectTransform stage, string text, Color back)
        {
            var tag = UIKit.MakeTag(stage, text, back, Color.white, 21, 40f);
            UIKit.FitContent(tag.gameObject, true, false);
            UIKit.Set(tag, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(0f, 40f));
        }

        // ------------------------------------------------------------------
        //  Saat al
        // ------------------------------------------------------------------

        private void BuildLotList(RectTransform list)
        {
            var g = Game;
            int open = 0, boxes = 0;
            foreach (var lot in g.AuctionLots)
            {
                if (lot.Done) continue;
                open++;
                if (lot.IsBox) boxes++;
            }
            var stats = AdStats(list);
            AdStat(stats, "gavel", open.ToString(), "açık lot", open > 0 ? Theme.Text : Theme.TextDim);
            AdStat(stats, "box", boxes.ToString(), "gizemli kutu", boxes > 0 ? Theme.Text : Theme.TextDim);
            AdStat(stats, "coin", Money.Format(g.State.money), "kasandaki para", g.State.money > 0 ? Theme.PositiveText : Theme.NegativeText);
            if (g.Phase == DayPhase.Evening) AdStrip(list, "Bugünün mezatı kapandı. Yarın sabah yeni saatler gelecek.", Theme.Hex(0x3A3F66), "moon");
            else AdNote(list, "Rakiplerden yüksek teklif ver, süre bitince saat senin! Çoğu bakım ister.");
            if (g.HeirloomStage == HeirloomStep.Buyer) HeirloomBuyerCard(list);

            bool tagged = false;
            for (int i = 0; i < g.AuctionLots.Count; i++) LotRow(list, g.AuctionLots[i], i, ref tagged);
        }

        private void LotRow(RectTransform list, AuctionLot lot, int index, ref bool tagged)
        {
            var g = Game;
            var model = lot.Model;
            RectTransform col;
            var card = LotCard(list, lot.heirloom || lot.stolenId > 0 ? "bordo" : StageColors[(index + g.State.day) % StageColors.Length], LotWidth, out col, stage =>
            {
                if (lot.IsBox)
                {
                    float w = LotWidth * 0.52f;
                    OnPedestal(stage, BoxArt(stage, lot.box, w, false), LotWidth, w, w);
                }
                else StageWatch(stage, model, lot.defects, LotWidth);
                StageTag(stage, "LOT " + (index + 1), new Color(0f, 0f, 0f, 0.5f));
            });

            if (lot.IsBox)
            {
                UIKit.MakeTag(col, "İÇİ GÖRÜNMEZ", Theme.Hex(0x6B3FA0), Theme.Text, 22, 40f, "lock");
                UIKit.MakeBold(col, MysteryBoxes.Name(lot.box), 36, Theme.Text).horizontalOverflow = HorizontalWrapMode.Wrap;
                RiskRow(col, MysteryBoxes.Risk(lot.box));
                Wrapped(col, MysteryBoxes.Description(lot.box), 24, Theme.TextMuted);
                Wrapped(col, "İçinde: " + MysteryBoxes.ContentsHint(lot.box), 24, Theme.TextSoft);
            }
            else
            {
                var brand = UIKit.MakeRow(col, 10f);
                UIKit.MakeBold(brand, BrandText(model), 26, Theme.TierColor(model.Tier));
                TierTag(brand, model.Tier, 22, 40f);
                UIKit.MakeBold(col, model.Name, 38, Theme.Text).horizontalOverflow = HorizontalWrapMode.Wrap;
                CategoryRow(col, model, 20, 36f);
                var cond = UIKit.MakeRow(col, 10f);
                UIKit.MakeStars(cond, Stars(lot.Condition), 5, 30f);
                UIKit.MakeLabel(cond, Catalog.ConditionName(lot.Condition), 25, Theme.TextMuted);
                if (lot.defects != 0) DefectLine(col, lot.defects);
            }
            UIKit.MakeLabel(col, "Satıcı: @" + Auctions.Nicknames[Mathf.Clamp(lot.seller, 0, Auctions.Nicknames.Length - 1)], 23, Theme.TextDim);
            if (!lot.IsBox) AdPair(col, "Tahmini değer", Money.Format(lot.MarketValue), Theme.Text, "Açılış fiyatı", Money.Format(lot.startPrice), Theme.GoldLight);

            if (lot.heirloom)
                AdStrip(card, "DEDENİN SAATİ! Seri no " + Heirloom.Serial + ". Kazanırsan atölyene gelir; kaçırırsan alan kişi pahalıya satar.", Theme.Hex(0x9A7420), "clock");
            if (lot.stolenId > 0)
                AdStrip(card, "SENDEN ÇALINAN SAAT! Seri numarası aynı, satıcı ucuza elden çıkarıyor.", Live, "mask");

            if (lot.IsBox)
            {
                MysteryBoxes.TypicalRange(lot.box, lot.boxTier, out long low, out long high);
                AdPair(card, "İçerik genelde", Money.Format(low) + " – " + Money.Format(high), Theme.Text, "Açılış fiyatı", Money.Format(lot.startPrice), Theme.GoldLight);
            }

            if (lot.Done)
            {
                bool mine = lot.result == 1;
                var done = UIKit.MakeButton(card, mine ? "SENİN OLDU  ·  " + Money.Format(lot.finalPrice)
                        : "@" + lot.winner + " aldı  ·  " + Money.Format(lot.finalPrice),
                    mine ? ButtonStyle.Green : ButtonStyle.Dark, null, mine ? "check" : "x", 96f, 30);
                UIKit.SetInteractable(done, false);
                return;
            }
            if (lot.IsBox && g.InventoryFull)
                UIKit.MakeWarning(card, "Vitrin dolu: kutuya teklif vermek için önce bir saat sat (kutudan saat çıkacak).", Theme.Warning, "info");
            var b = UIKit.MakeButton(card, "MEZATA KATIL", ButtonStyle.Red, () => JoinAuction(index), "gavel", 108f, 36);
            UIKit.SetInteractable(b, g.Phase != DayPhase.Evening);
            if (g.Phase == DayPhase.Evening || tagged) return;
            tagged = true;
            Tutorial.Tag(b, "auc.join");
            Tutorial.Offer("auction_join", TutorialStep.Tap("auc.join", "Buradan katıl"));
        }

        /// <summary>Dedenin saatini mezatta kaçırdın: alan kişi saati daha pahalıya geri vermeye razı.</summary>
        private void HeirloomBuyerCard(RectTransform list)
        {
            var g = Game;
            RectTransform col;
            var card = LotCard(list, "bordo", LotWidth, out col, stage => StageWatch(stage, Heirloom.Model, Heirloom.Defects, LotWidth));
            UIKit.MakeOutline(card, Theme.WithAlpha(Theme.Gold, 0.6f), Theme.CardRadius);
            UIKit.MakeTag(col, "DEDENİN SAATİ", Theme.Gold, Theme.OnGold, 22, 42f, "clock");
            UIKit.MakeBold(col, Heirloom.Model.Name, 32, Theme.Text);
            UIKit.MakeLabel(col, "Mezatta @" + g.HeirloomBuyer + " aldı. Hikâyeyi duyunca yumuşadı: \"Dedenin hatırına sana veririm.\"",
                22, Theme.TextSoft).horizontalOverflow = HorizontalWrapMode.Wrap;
            long price = g.HeirloomOffer;
            var b = UIKit.MakeButton(card, "GERİ SATIN AL  ·  " + Money.Format(price), ButtonStyle.Gold, Act(g.BuyHeirloomFromBuyer), "coin",
                104f, 32);
            UIKit.SetInteractable(b, g.State.money >= price && g.Phase != DayPhase.Evening);
            if (g.State.money < price)
                UIKit.MakeLabel(card, "Kasada " + Money.Format(price) + " olunca alabilirsin; teklif bekliyor.", 22, Theme.TextMuted);
        }

        private void JoinAuction(int index)
        {
            var result = Game.StartAuction(index);
            if (!result.Ok)
            {
                Ui.Report(result);
                return;
            }
            Ui.RefreshNow();
        }

        // ------------------------------------------------------------------
        //  Saatini sat
        // ------------------------------------------------------------------

        private void BuildSellList(RectTransform list)
        {
            var g = Game;
            var stats = AdStats(list);
            AdStat(stats, "calendar", "1 saat", "günde en çok");
            AdStat(stats, "arrowup", "En yüksek", "teklife satılır");
            AdStat(stats, "gavel", "%" + Mathf.RoundToInt((float)(Auctions.CommissionRate * 100)), "komisyon");
            if (g.SoldAtAuctionToday)
            {
                AdStrip(list, "Bugün mezatta saat sattın. Yarın yine gel.", Theme.Hex(0x2E7D5B), "check");
                return;
            }
            if (g.State.inventory.Count == 0)
            {
                IconLine(Card(list), "watch", Theme.GoldLight, "Vitrinde satacak saatin yok", "Önce bir saat al, sonra mezata koyabilirsin.");
                return;
            }
            if (g.Phase == DayPhase.Evening) AdStrip(list, "Mezat kapandı. Yarın sabah saatini satabilirsin.", Theme.Hex(0x3A3F66), "moon");
            int i = 0;
            foreach (var w in g.State.inventory) SellRow(list, w, StageColors[i++ % StageColors.Length]);
        }

        private void SellRow(RectTransform list, WatchItem w, string color)
        {
            var g = Game;
            var model = w.Model;
            bool trend = g.IsTrending(w);
            RectTransform col;
            var card = LotCard(list, color, SellWidth, out col, stage =>
            {
                StageWatch(stage, model, w.defects, SellWidth);
                if (trend) StageTag(stage, "TREND", Theme.Positive);
            });
            UIKit.MakeBold(col, BrandText(model), 25, Theme.TierColor(model.Tier));
            UIKit.MakeBold(col, model.Name, 34, Theme.Text).horizontalOverflow = HorizontalWrapMode.Wrap;
            if (w.defects != 0) DefectLine(col, w.defects);
            long min, max;
            g.AuctionSaleRangeToday(w, out min, out max);
            UIKit.MakeLabel(col, "Tahmini teklif", 23, Theme.TextMuted);
            UIKit.MakeBold(col, Money.Format(min) + " – " + Money.Format(max), 32, w.purchasePrice > 0 && min > w.purchasePrice ? Theme.PositiveText : Theme.Text);
            UIKit.MakeLabel(col, "Alış: " + Money.Format(w.purchasePrice), 24, Theme.TextDim);

            int id = w.id;
            var current = g.Current;
            bool busy = current != null && current.IsOpen && current.Customer.Watch != null && current.Customer.Watch.id == w.id;
            bool broken = w.IsBroken;
            if (broken) UIKit.MakeBold(card, "Bozuk saat mezata konamaz, önce tamir ettir.", 24, Theme.NegativeText);
            var b = UIKit.MakeButton(card, broken ? "BOZUK: MEZAT ALMAZ" : busy ? "MÜŞTERİ BAKIYOR" : "MEZATA KOY", ButtonStyle.Red,
                () => SellAtAuction(id), "gavel", 96f, 32);
            UIKit.SetInteractable(b, !broken && !busy && g.Phase != DayPhase.Evening);
        }

        private void SellAtAuction(int watchId)
        {
            AuctionSale sale;
            var result = Game.SellAtAuction(watchId, out sale);
            if (!result.Ok || sale == null)
            {
                Ui.Report(result);
                return;
            }
            _sale = sale;
            _saleStart = Time.unscaledTime;
            Ui.RefreshNow();
        }
    }
}
