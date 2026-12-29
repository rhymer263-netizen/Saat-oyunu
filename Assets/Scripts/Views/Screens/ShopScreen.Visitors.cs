using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Sabahın seyrek misafirleri: film setinden gelen (saat kiralar), şirket temsilcisi (toplu sipariş) ve belediye
    /// başkanı (saat kulesi). Aynı sabah en fazla biri gelir. Süren toplu siparişin kartı da burada.
    /// </summary>
    public sealed partial class ShopScreen
    {
        private enum Guest
        {
            None,
            Film,
            Bulk,
            Mayor,
        }

        private static Guest MorningGuest(ShopGame g) =>
            g.MayorVisitToday ? Guest.Mayor : g.BulkOffer != null ? Guest.Bulk : g.FilmOffer != null ? Guest.Film : Guest.None;

        /// <summary>Misafir tezgâhın arkasında, ne istediği balonda.</summary>
        private void GuestScene(RectTransform back, Guest guest)
        {
            var g = Game;
            switch (guest)
            {
                case Guest.Mayor:
                {
                    var man = new Customer { Index = -4, Name = ClockTower.MayorName, Look = ClockTower.MayorLook, Tier = WatchTier.Luks, Persona = Persona.Emekli };
                    PlaceCustomer(back, man, g.Tower.Stage == TowerStage.Opening ? Expression.BigSmile : Expression.Happy);
                    SpeechBubble(back, ClockTower.MayorName + "  ·  " + ClockTower.MayorTitle, g.MayorLine, 0);
                    break;
                }
                case Guest.Bulk:
                {
                    var o = g.BulkOffer;
                    var who = new Customer { Index = -5, Name = o.contact, Female = o.female, Look = o.look, Tier = WatchTier.Premium, Persona = Persona.IsInsani };
                    PlaceCustomer(back, who, Expression.Happy);
                    SpeechBubble(back, o.contact + "  ·  " + o.company, BulkOrders.Ask(o), 0);
                    break;
                }
                case Guest.Film:
                {
                    var j = g.FilmOffer;
                    var who = new Customer { Index = -6, Name = j.who, Female = j.female, Look = j.look, Tier = WatchTier.Premium, Persona = Persona.Sanatci };
                    PlaceCustomer(back, who, Expression.Happy);
                    SpeechBubble(back, j.who + "  ·  Set sorumlusu", FilmSets.Ask(j), 0);
                    break;
                }
            }
        }

        private void GuestPanel(RectTransform panel, Guest guest)
        {
            string leaves;
            switch (guest)
            {
                case Guest.Mayor:
                    MayorPanel(panel);
                    leaves = Game.Tower.Stage == TowerStage.Opening ? "açılışı sonra da yapabilirsin" : "cevap vermezsen başkan sonra yine gelir";
                    break;
                case Guest.Bulk:
                    BulkOfferPanel(panel);
                    leaves = "cevap vermezsen temsilci gider";
                    break;
                default:
                    FilmPanel(panel);
                    leaves = "cevap vermezsen set başka saatçiye gider";
                    break;
            }
            Tutorial.Tag(UIKit.MakeButton(panel, "DÜKKÂNI AÇ", ButtonStyle.Dark, Act(Game.StartDay), "shop", 100f, 40, leaves), "shop.open");
        }

        private static void GuestTitle(RectTransform panel, string icon, string text)
        {
            var title = UIKit.MakeRow(panel, 14f);
            UIKit.MakeIcon(title, icon, 56f, Theme.GoldLight);
            var what = UIKit.MakeLabel(title, text, 28, Theme.GoldLight, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.SetLayout(what.gameObject, flexibleWidth: 1f);
        }

        // ------------------------------------------------------------------
        //  Film seti
        // ------------------------------------------------------------------

        /// <summary>Sete verilebilecek saatler yan yana: dokununca kirası sorulur, onaylanınca saat gider.</summary>
        private void FilmPanel(RectTransform panel)
        {
            var g = Game;
            var j = g.FilmOffer;
            GuestTitle(panel, "camera", UIKit.UpperTr("\"" + j.title + "\"") + "  ·  " + j.days + " GÜN KİRALIK");
            UIKit.MakeLabel(panel, "Kira peşin. En çok " + UIKit.UpperTr(Trends.Name(j.Category)) + " tarzı işlerine yarar. Yapım tutarsa saatin de ünlenir, değeri kalıcı artar.",
                26, Theme.TextSoft).horizontalOverflow = HorizontalWrapMode.Wrap;

            var candidates = g.FilmCandidates(j);
            if (candidates.Count == 0)
                UIKit.MakeWarning(panel, "Vitrininde kameraya çıkacak saat yok (çalışan, en az " + Catalog.TierName(j.MinTier) + " sınıfı).", Theme.TextSoft, "info");
            else
            {
                const float height = 226f;
                var holder = UIKit.MakeRect("Films", panel);
                UIKit.SetLayout(holder.gameObject, minHeight: height, preferredHeight: height);
                // Aradıkları saatler başta, sonra kirası yüksek olanlar. Üç kart ekrana tam sığar, fazlası kaydırılır.
                candidates = new List<WatchItem>(candidates);
                candidates.Sort((a, b) =>
                {
                    int fit = FilmSets.Fits(j, b).CompareTo(FilmSets.Fits(j, a));
                    return fit != 0 ? fit : g.FilmFee(j, b).CompareTo(g.FilmFee(j, a));
                });
                var strip = HorizontalStrip(holder, -36f, 0f, 1080f, height);
                foreach (var w in candidates) FilmCard(strip, j, w, height - 6f);
            }
        }

        private void FilmCard(RectTransform strip, FilmJob j, WatchItem w, float height)
        {
            var g = Game;
            bool fits = FilmSets.Fits(j, w);
            var card = UIKit.MakePanel(strip, Theme.Shade, 24f, "FilmWatch");
            UIKit.MakeOutline(card.transform, fits ? Theme.WithAlpha(Theme.Gold, 0.8f) : Theme.ShadeBorder, 24f, "Border", fits);
            UIKit.FixedSize(card.gameObject, 326f, height);
            var icon = WatchIcon.Create(card.transform, w.Model, 104f, w.defects);
            UIKit.PlaceTL(icon, 14f, 16f, 104f, 104f * WatchIcon.Aspect);
            long fee = g.FilmFee(j, w);
            var money = UIKit.MakeBold(card.transform, "+" + Money.Format(fee), 34, Theme.PositiveText);
            money.resizeTextForBestFit = true; // milyonluk kira da sığsın
            money.resizeTextMinSize = 20;
            money.resizeTextMaxSize = 34;
            UIKit.PlaceTL(money.rectTransform, 130f, 22f, 186f, 44f);
            var sub = UIKit.MakeLabel(card.transform, "peşin kira", 22, Theme.TextMuted);
            UIKit.PlaceTL(sub.rectTransform, 130f, 64f, 186f, 30f);
            if (fits)
            {
                var tag = UIKit.MakeTag(card.transform, "TAM ARADIKLARI", Theme.Gold, Theme.OnGold, 18, 34f);
                UIKit.IgnoreLayout(tag.gameObject);
                UIKit.PlaceTL(tag, 130f, 102f, 186f, 34f);
            }
            var name = UIKit.MakeBold(card.transform, w.Model.FullName, 23, Theme.Text, TextAnchor.MiddleCenter);
            name.horizontalOverflow = HorizontalWrapMode.Wrap;
            name.verticalOverflow = VerticalWrapMode.Truncate;
            UIKit.PlaceTL(name.rectTransform, 8f, height - 62f, 310f, 58f);
            card.raycastTarget = true;
            int id = w.id;
            UIKit.AddButton(card, () => Modal.Confirm(Ui.OverlayLayer, "Sete gönderilsin mi?",
                w.Model.FullName + " " + j.days + " gün sette kalacak. Kirası " + Money.Format(fee) + ", şimdi ödenir. Çizilirse tazminatını, kaybolursa bedelinden fazlasını öderler.",
                "KİRAYA VER", ButtonStyle.Green, Act(() => g.RentToFilm(id)), "camera"));
        }

        // ------------------------------------------------------------------
        //  Toplu sipariş
        // ------------------------------------------------------------------

        private void BulkOfferPanel(RectTransform panel)
        {
            var g = Game;
            var o = g.BulkOffer;
            GuestTitle(panel, "box", "TOPLU SİPARİŞ  ·  " + o.count + " ADET \"" + UIKit.UpperTr(o.design) + "\"");
            var row = UIKit.MakeRow(panel, 14f);
            var frame = UIKit.MakePanel(row, Theme.Shade, 24f, "Frame");
            UIKit.FixedSize(frame.gameObject, 104f, 128f);
            var model = g.BulkModel(o);
            if (model != null) UIKit.Place(WatchIcon.Create(frame.transform, model, 86f), 86f, 86f * WatchIcon.Aspect);
            var tiles = UIKit.MakeRow(row, 12f, true);
            UIKit.SetLayout(tiles.gameObject, flexibleWidth: 1f);
            UIKit.MakeTile(tiles, null, null, Money.Format(o.Total), "toplam, tanesi " + Money.Format(o.unitPrice), 128f, 34, Theme.PositiveText);
            UIKit.MakeTile(tiles, null, null, Money.Format(o.deposit), "kapora, hemen", 128f, 34);
            UIKit.MakeTile(tiles, null, null, o.days + " gün", "itibar +" + o.reputation, 128f, 34);
            int perDay = 0;
            foreach (var s in g.State.craftSites)
                if (s.open && (model == null || Crafting.CanMakeAt(s.Site, model.Tier))) perDay += g.SiteCapacity(s.Site);
            var q = g.Quote(g.BulkSite(o), o.parts, o.count, true);
            UIKit.MakeLabel(panel, "Bir saatin maliyeti ~" + Money.Format(q.UnitCost) + ". Günde " + perDay + " saat yapabiliyorsun. Yetişmezse kapora geri gider, itibar -" +
                                   BulkOrders.FailReputation + ".", 26, Theme.TextSoft).horizontalOverflow = HorizontalWrapMode.Wrap;
            var buttons = UIKit.MakeRow(panel, 16f, true);
            var no = UIKit.MakeButton(buttons, "YETİŞMEZ", ButtonStyle.Red, Act(g.DeclineBulk), "x", 110f, 36);
            UIKit.SetLayout(no.gameObject, flexibleWidth: 1f);
            var yes = UIKit.MakeButton(buttons, "KABUL ET", ButtonStyle.Green, Act(g.AcceptBulk), "check", 110f, 40);
            UIKit.SetLayout(yes.gameObject, flexibleWidth: 2f);
        }

        // ------------------------------------------------------------------
        //  Belediye başkanı
        // ------------------------------------------------------------------

        private void MayorPanel(RectTransform panel)
        {
            var g = Game;
            if (g.Tower.Stage == TowerStage.Opening)
            {
                GuestTitle(panel, "clock", UIKit.UpperTr(g.TowerName) + "  ·  AÇILIŞ GÜNÜ");
                UIKit.MakeLabel(panel, "Kule bitti, üstü örtülü. İpi çekip örtüyü sen indireceksin.", 28, Theme.TextSoft).horizontalOverflow =
                    HorizontalWrapMode.Wrap;
                UIKit.MakeButton(panel, "MEYDANA GİT", ButtonStyle.Gold, () => Ui.GoTo(GameUI.Place.Tower), "flag", 124f, 44);
                return;
            }
            GuestTitle(panel, "clock", "GÖREV  ·  ŞEHRİN SAAT KULESİ");
            var steps = UIKit.MakeRow(panel, 12f, true);
            UIKit.MakeTile(steps, "wrench", Theme.GoldLight, "Tasarla", "çatısından figürüne", 118f, 30);
            UIKit.MakeTile(steps, "gear", Theme.GoldLight, "Yap", "çan, kadran, vinç, makine", 118f, 30);
            UIKit.MakeTile(steps, "flag", Theme.GoldLight, "Aç", "örtü ve havai fişek", 118f, 30);
            UIKit.MakeLabel(panel, "Masrafın yarısı belediyeden, acelesi yok. Biten kule haritada çalışır: günde +" + ClockTower.ExtraCustomers + " müşteri, her pazar itibar.", 26,
                Theme.TextSoft).horizontalOverflow = HorizontalWrapMode.Wrap;
            var buttons = UIKit.MakeRow(panel, 16f, true);
            var no = UIKit.MakeButton(buttons, "SONRA", ButtonStyle.Dark, Act(g.PostponeTower), "clock", 110f, 36);
            UIKit.SetLayout(no.gameObject, flexibleWidth: 1f);
            var yes = UIKit.MakeButton(buttons, "BEN YAPARIM", ButtonStyle.Green, Act(g.AcceptTower), "check", 110f, 40);
            UIKit.SetLayout(yes.gameObject, flexibleWidth: 2f);
        }

        // ------------------------------------------------------------------
        //  Sabah panelindeki tek satırlar
        // ------------------------------------------------------------------

        /// <summary>Kule, toplu sipariş, mezat salonu ve Saatgram mesajları için kısa hatırlatma (en fazla iki satır).</summary>
        private void CityLines(RectTransform panel)
        {
            var g = Game;
            int lines = 0;
            var t = g.Tower;
            if (t.Stage == TowerStage.Opening)
            {
                UIKit.MakeWarningAction(panel, "Kule bitti, meydan açılışı bekliyor.", "clock", Theme.PositiveText, "MEYDANA GİT", "flag", ButtonStyle.Gold,
                    () => Ui.GoTo(GameUI.Place.Tower));
                lines++;
            }
            else if (g.TowerWork)
            {
                UIKit.MakeWarningAction(panel, t.Stage == TowerStage.Casting ? "Kulenin atölye işleri seni bekliyor." : g.TowerJobReady(TowerJob.Insaat) ? "Vinç meydanda: kuleyi diz." : "Kulenin makinesi kurulacak.", "gear", Theme.PositiveText, "MEYDANA GİT", "gear", ButtonStyle.Gold,
                    () => Ui.GoTo(GameUI.Place.Tower));
                lines++;
            }
            var o = g.ActiveBulk;
            if (o != null)
            {
                int ready = g.BulkReady(o), left = o.DaysLeft(g.State.day), missing = g.BulkMissing(o);
                bool done = ready >= o.count;
                if (done || missing > 0 || left <= 2)
                {
                    UIKit.MakeWarningAction(panel, done ? o.company + " siparişi hazır, teslim et." : o.company + ": " + ready + "/" + o.count + " hazır, " + (left <= 1 ? "SON GÜN!" : left + " gün kaldı."),
                        "box", done ? Theme.PositiveText : Theme.Warning, "SİPARİŞE GİT", "box", ButtonStyle.Dark, () => Ui.GoTo(BulkPlace(g, o)));
                    lines++;
                }
            }
            if (lines < 2 && g.SocialUnread > 0)
            {
                UIKit.MakeWarningAction(panel, "Saatgram'da yeni mesaj var.", "chat", Theme.PositiveText, "OKU", "chat", ButtonStyle.Dark, () =>
                {
                    Ui.GoTo(GameUI.Place.Phone);
                    Ui.Phone.OpenMessages();
                });
                lines++;
            }
            if (lines < 2 && g.HallOpen && g.HallLotsLeft > 0)
                UIKit.MakeWarningAction(panel, "Bugün mezat salonunda " + g.HallLotsLeft + " seçme saat satılıyor.", "gavel", Theme.PositiveText, "SALONA GİT", "gavel", ButtonStyle.Dark,
                    () => Ui.GoTo(GameUI.Place.AuctionHall));
        }

        public static GameUI.Place BulkPlace(ShopGame g, BulkOrder o) =>
            g.BulkSite(o) == CraftSite.Fabrika ? GameUI.Place.Factory : GameUI.Place.Workshop;
    }
}
