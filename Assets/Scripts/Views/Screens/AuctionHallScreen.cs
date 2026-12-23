using System;
using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Mezat salonu (haritada). Hafta içi kapalıdır; pazar günleri beş parça satışa çıkar, salona geçip pankart kaldırırsın.
    /// İtibarın yeterse aynı salonda kendi müzayedeni düzenlersin: kürsüde sen durursun, tokmak sende.
    /// </summary>
    public sealed class AuctionHallScreen : VenueScreen
    {
        private const float LivePanel = 470f;
        private const float BeatSeconds = 1.25f;

        private readonly AuctionLive _live;
        private bool _picking;
        private readonly List<int> _picked = new List<int>();

        // Kendi müzayeden
        private MiniAuction _stage;
        private RectTransform _stageArea;
        private OwnAuction _stageOf;
        private int _stageLot = -1;
        private float _beatAt;
        private Text _mood;

        public AuctionHallScreen(GameUI ui) : base(ui)
        {
            _live = new AuctionLive(ui, MiniAuction.Stage.Hall);
        }

        protected override string VenueId => "mezat";
        protected override string Title => AuctionHall.Name;
        protected override string Icon => "gavel";
        protected override string VendorName => AuctionHall.HostName + "  ·  Mezatçı";

        protected override Customer Vendor =>
            new Customer { Female = true, Look = AuctionHall.HostLook, Tier = WatchTier.Luks, Persona = Persona.IsInsani };

        public override string StateKey =>
            base.StateKey + "|" + _picking + "|" + (Hall != null) + "|" + (Game.OwnAuction != null) + "|" + (Game.OwnAuction != null ? Game.OwnAuction.Index : 0);

        /// <summary>Salonda süren mezat (telefondaki değil).</summary>
        private AuctionSession Hall
        {
            get
            {
                var a = Game.Auction;
                return a != null && a.Hall ? a : null;
            }
        }

        public override void OnShow()
        {
            _picking = false;
            _picked.Clear();
        }

        public override void OnHide()
        {
            _live.FinishNow();
            LeaveOwn();
        }

        public override void BeforeClear()
        {
            _live.Park();
            if (_stageArea == null) return;
            _stageArea.SetParent(Ui.transform, false);
            _stageArea.SetAsFirstSibling();
        }

        protected override string Greeting()
        {
            var g = Game;
            if (_picking) return "Hangi saatleri kürsüye çıkaralım? Üç ile altı arası seç. Ucuzdan başlarız, en iyisi sona kalsın.";
            if (!Property.IsSunday(g.State.day)) return "Salon pazar günleri açılır usta. Mezat günü en ön sırada yerin hazır!";
            if (g.Phase == DayPhase.Evening) return "Bugünlük tokmağı bıraktık. Haftaya pazar yine bekleriz.";
            return g.HallLotsLeft > 0 ? "Hoş geldin! Bugün hepsi ekspertizli, seçme parçalar. Pankartını al, yerine geç."
                : "Bugünün parçaları bitti, hepsi yeni sahibini buldu. Haftaya görüşürüz!";
        }

        public override void Build(ScreenHost host)
        {
            var own = Game.OwnAuction;
            if (own != null)
            {
                BuildOwn(host, own);
                return;
            }
            var a = Hall;
            if (a != null)
            {
                BuildLive(host, a);
                return;
            }
            base.Build(host);
        }

        // ------------------------------------------------------------------
        //  Salonun girişi
        // ------------------------------------------------------------------

        protected override void BuildList(RectTransform list)
        {
            if (_picking)
            {
                BuildPicker(list);
                return;
            }
            var g = Game;
            var tiles = UIKit.MakeRow(list, 14f, true);
            UIKit.MakeTile(tiles, "gavel", Theme.GoldLight, g.HallOpen ? g.HallLotsLeft + " parça" : Calendar.DateText(g.NextHallDay),
                g.HallOpen ? "satılmayı bekliyor" : "sıradaki mezat", 112f, 34);
            UIKit.MakeTile(tiles, "coin", null, Money.Format(g.State.money), "kasan", 112f, 34, g.State.money < 0 ? Theme.NegativeText : Theme.Text);

            if (g.HallLots.Count > 0)
            {
                Section(list, "Bugünün parçaları");
                for (int i = 0; i < g.HallLots.Count; i++) LotCard(list, g.HallLots[i], i);
            }
            else
            {
                var card = UIKit.MakeCard(list, null, 30, 10);
                int days = g.NextHallDay - g.State.day;
                UIKit.MakeWarning(card, "Mezat " + (days <= 0 ? "bugün" : days == 1 ? "yarın" : days + " gün sonra") + ". Her pazar beş ekspertizli saat satılır; " +
                                        "sonuncusu mutlaka hikâyesi olan bir parçadır.", Theme.TextSoft, "calendar");
            }
            OwnCard(list);
        }

        private void LotCard(RectTransform list, AuctionLot lot, int index)
        {
            var g = Game;
            var model = lot.Model;
            if (model == null) return;
            bool star = lot.fame > 0;
            var card = UIKit.MakeCard(list, star ? Theme.Hex(0x4A3416) : (Color?)null, 26, 14);
            if (star) UIKit.MakeOutline(card, Theme.WithAlpha(Theme.Gold, 0.7f), Theme.CardRadius);
            var row = UIKit.MakeRow(card, 22f);
            row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperLeft;
            var frame = UIKit.MakePanel(row, Theme.Hex(0x4A0F1A), 24f, "Frame");
            UIKit.FixedSize(frame.gameObject, 190f, 236f);
            var watch = WatchIcon.Create(frame.transform, model, 160f, lot.defects);
            UIKit.Place(watch, 160f, 160f * WatchIcon.Aspect);

            var col = UIKit.MakeColumn(row, 5f);
            if (star) UIKit.MakeTag(UIKit.MakeRow(col, 0f), "GÜNÜN YILDIZI", Theme.Gold, Theme.OnGold, 22, 42f, "star");
            var brand = UIKit.MakeRow(col, 10f);
            UIKit.MakeBold(brand, BrandText(model), 24, Theme.TierColor(model.Tier));
            TierTag(brand, model.Tier, 22, 40f);
            UIKit.MakeBold(col, model.Name, 34, Theme.Text);
            var cond = UIKit.MakeRow(col, 10f);
            UIKit.MakeStars(cond, Stars(lot.Condition), 5, 26f);
            UIKit.MakeLabel(cond, Catalog.ConditionName(lot.Condition), 24, Theme.TextMuted);
            var tags = UIKit.MakeRow(col, 8f);
            UIKit.MakeTag(tags, "EKSPERTİZLİ", Theme.WithAlpha(Theme.Positive, 0.25f), Theme.PositiveText, 20, 38f, "check");
            if (lot.fullBox) UIKit.MakeTag(tags, "KUTULU", Theme.Shade, Theme.TextSoft, 20, 38f, "box");
            if (lot.papers) UIKit.MakeTag(tags, "BELGELİ", Theme.Shade, Theme.TextSoft, 20, 38f, "doc");
            if (star && !string.IsNullOrEmpty(lot.story))
                UIKit.MakeLabel(col, lot.story + " Değeri %" + lot.fame + " fazla.", 24, Theme.GoldLight).horizontalOverflow = HorizontalWrapMode.Wrap;

            var prices = UIKit.MakeRow(card, 12f, true);
            UIKit.MakeTile(prices, "search", Theme.TextSoft, Money.Format(Money.RoundNice(lot.MarketValue * g.FxMultiplier(model))), "tahmini değer", 96f, 30);
            UIKit.MakeTile(prices, "gavel", Theme.GoldLight, Money.Format(lot.startPrice), "açılış fiyatı", 96f, 30);
            if (lot.Done)
            {
                bool mine = lot.result == 1;
                var done = UIKit.MakeButton(card, mine ? "SENİN OLDU  ·  " + Money.Format(lot.finalPrice) : lot.winner + " aldı  ·  " + Money.Format(lot.finalPrice),
                    mine ? ButtonStyle.Green : ButtonStyle.Dark, null, mine ? "check" : "x", 96f, 30);
                UIKit.SetInteractable(done, false);
                return;
            }
            var b = UIKit.MakeButton(card, "SALONA GEÇ", ButtonStyle.Red, () =>
            {
                var r = g.StartHallAuction(index);
                if (!r.Ok) Ui.Report(r);
                else Ui.RefreshNow();
            }, "gavel", 104f, 36);
            UIKit.SetInteractable(b, g.HallOpen);
        }

        /// <summary>Kendi müzayeden: koşullar ve düğme.</summary>
        private void OwnCard(RectTransform list)
        {
            var g = Game;
            Section(list, "Kendi müzayeden");
            var card = UIKit.MakeCard(list, null, 28, 14);
            var head = UIKit.MakeRow(card, 18f);
            UIKit.MakeIcon(head, "crown", 72f, Theme.GoldLight);
            var col = UIKit.MakeColumn(head, 4f);
            UIKit.MakeBold(col, "Kürsüye sen çık", 36, Theme.TextWarm);
            UIKit.MakeLabel(col, "Vitrininden " + AuctionHall.OwnMin + "-" + AuctionHall.OwnMax + " saati sırayla satarsın, tokmak sende. Salon satışın %" +
                                 Mathf.RoundToInt((float)(AuctionHall.HallShare * 100)) + "'sini alır.", 26, Theme.TextMuted).horizontalOverflow = HorizontalWrapMode.Wrap;
            var tiles = UIKit.MakeRow(card, 12f, true);
            bool known = g.State.reputation >= AuctionHall.OwnReputation;
            UIKit.MakeTile(tiles, "star", null, g.State.reputation + " / " + AuctionHall.OwnReputation, "itibarın", 100f, 30, known ? Theme.PositiveText : Theme.Warning);
            UIKit.MakeTile(tiles, "calendar", Theme.TextSoft, g.OwnAuctionWait > 0 ? g.OwnAuctionWait + " gün" : "uygun", "salonun sırası", 100f, 30,
                g.OwnAuctionWait > 0 ? Theme.Warning : Theme.PositiveText);
            var can = g.CanHoldAuction();
            var b = UIKit.MakeButton(card, "MÜZAYEDE DÜZENLE", ButtonStyle.Gold, () =>
            {
                _picking = true;
                _picked.Clear();
                Ui.RefreshNow();
            }, "gavel", 112f, 36);
            UIKit.SetInteractable(b, can.Ok);
            if (!can.Ok) UIKit.MakeWarning(card, can.Message, Theme.TextSoft, "info");
        }

        private void BuildPicker(RectTransform list)
        {
            var g = Game;
            var stock = g.OwnAuctionStock();
            _picked.RemoveAll(id => !stock.Exists(w => w.id == id));
            long total = 0;
            foreach (var w in stock) if (_picked.Contains(w.id)) total += g.ValueToday(w);

            var buttons = UIKit.MakeRow(list, 14f, true);
            var back = UIKit.MakeButton(buttons, "Vazgeç", ButtonStyle.Dark, () =>
            {
                _picking = false;
                Ui.RefreshNow();
            }, "x", 112f, 32);
            UIKit.SetLayout(back.gameObject, preferredWidth: 0f, flexibleWidth: 1f);
            bool enough = _picked.Count >= AuctionHall.OwnMin;
            var go = UIKit.MakeButton(buttons, "BAŞLAT  ·  " + _picked.Count + " SAAT", ButtonStyle.Gold, () =>
            {
                var r = g.StartOwnAuction(new List<int>(_picked));
                if (!r.Ok)
                {
                    Ui.Report(r);
                    return;
                }
                _picking = false;
                Ui.RefreshNow();
            }, "gavel", 112f, 36, enough ? "toplam değer " + Money.Format(total) : "en az " + AuctionHall.OwnMin + " saat seç");
            UIKit.SetLayout(go.gameObject, preferredWidth: 0f, flexibleWidth: 2f);
            UIKit.SetInteractable(go, enough);

            foreach (var w in stock)
            {
                var model = w.Model;
                int id = w.id;
                bool on = _picked.Contains(id);
                var card = UIKit.MakePanel(list, on ? Theme.WithAlpha(Theme.Gold, 0.2f) : Theme.Shade, 28f, "Pick");
                UIKit.MakeOutline(card.transform, on ? Theme.Gold : Theme.ShadeBorder, 28f, "Border", on);
                var h = UIKit.HStack(card.gameObject, 18f, 0, TextAnchor.MiddleLeft);
                h.padding = new RectOffset(18, 22, 12, 12);
                h.childForceExpandWidth = false;
                var frame = UIKit.MakePanel(card.transform, Theme.Hex(0x4A0F1A), 20f, "Frame");
                UIKit.FixedSize(frame.gameObject, 120f, 146f);
                var icon = WatchIcon.Create(frame.transform, model, 98f, w.defects);
                UIKit.Place(icon, 98f, 98f * WatchIcon.Aspect);
                var col = UIKit.MakeColumn(card.transform, 2f);
                UIKit.MakeBold(col, BrandText(model), 22, Theme.TierColor(model.Tier));
                UIKit.MakeBold(col, model.Name, 30, Theme.Text);
                UIKit.MakeLabel(col, "Değeri " + Money.Format(g.ValueToday(w)) + "  ·  alış " + Money.Format(w.purchasePrice), 24, Theme.TextMuted);
                if (w.fame > 0) UIKit.MakeBold(col, "Ünlü saat: %" + w.fame + " değerli", 22, Theme.GoldLight);
                UIKit.MakeIcon(card.transform, on ? "check" : "plus", 56f, on ? Theme.GoldLight : Theme.TextDim);
                card.raycastTarget = true;
                UIKit.AddButton(card, () =>
                {
                    if (on) _picked.Remove(id);
                    else if (_picked.Count < AuctionHall.OwnMax) _picked.Add(id);
                    else Ui.ShowMessage("En fazla " + AuctionHall.OwnMax + " saat seçebilirsin.", false);
                    Ui.RefreshNow();
                });
            }
        }

        // ------------------------------------------------------------------
        //  Salonda alıcı olarak
        // ------------------------------------------------------------------

        private void BuildLive(ScreenHost host, AuctionSession a)
        {
            var g = Game;
            var lot = a.Lot;
            var wall = UIKit.MakeImage(host.Root, null, Theme.Hex(0x3A1520), "Wall");
            UIKit.Stretch(wall.rectTransform);
            _live.Place(host.Root, a, a.LotIndex + 1, g.HallLots.Count, area => UIKit.Stretch(area, 0f, 0f, host.HudBottom + 16f, LivePanel - 24f));

            var panel = UIKit.MakeBottomPanel(host.Root, 0f, LivePanel, 30, 14f);
            var head = UIKit.MakeRow(panel, 14f);
            var col = UIKit.MakeColumn(head, 2f);
            UIKit.MakeBold(col, lot.Title, 34, Theme.TextWarm);
            var cond = UIKit.MakeRow(col, 10f);
            UIKit.MakeStars(cond, Stars(lot.Condition), 5, 26f);
            UIKit.MakeLabel(cond, "değeri ~" + Money.Format(Money.RoundNice(lot.MarketValue * g.FxMultiplier(lot.Model))) + (lot.fullBox && lot.papers ? "  ·  kutulu, belgeli" : ""), 26, Theme.TextMuted);
            if (lot.fame > 0) UIKit.MakeLabel(panel, lot.story, 26, Theme.GoldLight).horizontalOverflow = HorizontalWrapMode.Wrap;

            if (a.Finished)
            {
                UIKit.MakeWarning(panel, a.ResultText, a.PlayerWon ? Theme.PositiveText : Theme.TextSoft, a.PlayerWon ? "check" : "info");
                int next = -1;
                for (int i = 0; i < g.HallLots.Count && next < 0; i++) if (!g.HallLots[i].Done) next = i;
                var row = UIKit.MakeRow(panel, 14f, true);
                var leave = UIKit.MakeButton(row, "Salondan çık", ButtonStyle.Dark, () =>
                {
                    g.AuctionDismiss();
                    _live.Drop();
                    Ui.RefreshNow();
                }, "arrowleft", 112f, 30);
                UIKit.EqualWidth(leave);
                if (next < 0) return;
                int index = next;
                var more = UIKit.MakeButton(row, "SIRADAKİ PARÇA", ButtonStyle.Gold, () =>
                {
                    g.AuctionDismiss();
                    _live.Drop();
                    var r = g.StartHallAuction(index);
                    if (!r.Ok) Ui.Report(r);
                    Ui.RefreshNow();
                }, "gavel", 112f, 32, g.HallLots[index].Model != null ? g.HallLots[index].Model.Name : null);
                UIKit.EqualWidth(more);
                return;
            }

            long nextBid = a.NextBid;
            var canBid = g.CanBidOn(lot, nextBid);
            bool can = !a.PlayerLeads && canBid.Ok;
            var buttons = UIKit.MakeRow(panel, 14f, true);
            var bid = UIKit.MakeButton(buttons, "PANKART KALDIR  ·  " + Money.Format(nextBid), ButtonStyle.Red, _live.PlayerBid, "gavel", 136f, 34,
                a.PlayerLeads ? "teklif sende, salonu bekle" : canBid.Ok ? "+" + Money.Format(a.Step) : canBid.Message);
            UIKit.SetLayout(bid.gameObject, preferredWidth: 0f, flexibleWidth: 3f);
            UIKit.SetInteractable(bid, can);
            var quit = UIKit.MakeButton(buttons, "Çekil", ButtonStyle.Dark, () =>
            {
                _live.FinishNow();
                Ui.RefreshNow();
            }, "x", 136f, 30);
            UIKit.SetLayout(quit.gameObject, preferredWidth: 0f, flexibleWidth: 1f);
            UIKit.MakeLabel(panel, "Kasan: " + Money.Format(g.State.money) + (a.PlayerLeads ? "" : "  ·  önde: " + a.Leader), 26, Theme.TextMuted, TextAnchor.MiddleCenter);
        }

        // ------------------------------------------------------------------
        //  Kürsüde sen
        // ------------------------------------------------------------------

        private void BuildOwn(ScreenHost host, OwnAuction o)
        {
            var wall = UIKit.MakeImage(host.Root, null, Theme.Hex(0x3A1520), "Wall");
            UIKit.Stretch(wall.rectTransform);
            if (o.Finished)
            {
                DropStage();
                OwnSummary(host, o);
                return;
            }
            var lot = o.Current;
            PlaceStage(host, o, lot);

            var panel = UIKit.MakeBottomPanel(host.Root, 0f, LivePanel, 30, 14f);
            var g = Game;
            var head = UIKit.MakeRow(panel, 14f);
            var col = UIKit.MakeColumn(head, 2f);
            UIKit.MakeBold(col, "PARÇA " + (o.Index + 1) + "/" + o.Lots.Count + "  ·  " + lot.Watch.Model.FullName, 32, Theme.TextWarm);
            UIKit.MakeLabel(col, "değeri ~" + Money.Format(lot.Value) + "  ·  alışın " + Money.Format(lot.Watch.purchasePrice), 26, Theme.TextMuted);

            if (lot.Done)
            {
                UIKit.MakeWarning(panel, lot.Sold ? lot.Leader + " " + Money.Format(lot.Price) + " verdi. Salonun payı düşünce kasana " + Money.Format(lot.Net) + " girdi."
                    : "Saati geri çektin, vitrininde kalıyor.", lot.Sold ? Theme.PositiveText : Theme.TextSoft, lot.Sold ? "check" : "info");
                bool last = o.Index >= o.Lots.Count - 1;
                UIKit.MakeButton(panel, last ? "MÜZAYEDEYİ KAPAT" : "SIRADAKİ SAAT", ButtonStyle.Gold, () =>
                {
                    g.OwnAuctionNext();
                    Ui.RefreshNow();
                }, last ? "check" : "gavel", 116f, 38);
                return;
            }

            _mood = UIKit.MakeBold(panel, MoodText(lot), 28, Theme.GoldLight, TextAnchor.MiddleCenter);
            _mood.horizontalOverflow = HorizontalWrapMode.Wrap;
            var row = UIKit.MakeRow(panel, 14f, true);
            var story = UIKit.MakeButton(row, "Hikâyesini anlat", ButtonStyle.Blue, () =>
            {
                var r = g.OwnAuctionStory();
                if (!r.Ok)
                {
                    Ui.Report(r);
                    return;
                }
                _stage?.Excite();
                _beatAt = Time.unscaledTime + BeatSeconds * 0.8f;
                Ui.RefreshNow();
            }, "chat", 104f, 28, lot.StoryTold ? "anlattın" : "salonu ısıtır, bir kez");
            UIKit.EqualWidth(story);
            UIKit.SetInteractable(story, !lot.StoryTold);
            var pass = UIKit.MakeButton(row, "Geri çek", ButtonStyle.Dark, () =>
            {
                g.OwnAuctionPass();
                _stage?.Passed();
                Ui.RefreshNow();
            }, "x", 104f, 28, "satma, sende kalsın");
            UIKit.EqualWidth(pass);
            var hit = UIKit.MakeButton(panel, lot.Bids.Count > 0 ? "SAT!  ·  " + Money.Format(lot.Price) : "TEKLİF BEKLENİYOR", ButtonStyle.Red, Hammer, "gavel", 124f, 42,
                lot.Bids.Count > 0 ? "tokmağa da dokunabilirsin" : null);
            UIKit.SetInteractable(hit, lot.Bids.Count > 0);
        }

        private static string MoodText(OwnLot lot)
        {
            if (lot.Bids.Count == 0) return "Açılış " + Money.Format(lot.OpenPrice) + ". Salon saate bakıyor...";
            if (lot.Silence >= AuctionHall.SilenceRisk) return lot.Leader + " kararsız görünüyor, vazgeçebilir! Tokmağı indir.";
            if (lot.Silence > 0) return "Salon sustu. Satayım mı, biraz daha mı bekleyeyim?";
            return "Artırıyorlar! Önde " + lot.Leader + ".";
        }

        private void PlaceStage(ScreenHost host, OwnAuction o, OwnLot lot)
        {
            var root = host.Root;
            if (_stageOf != o || _stageArea == null)
            {
                DropStage();
                _stageOf = o;
                _stage = new MiniAuction(MiniAuction.Stage.Own, Game.State.day, o.Crowd) { GavelTapped = Hammer, Struck = () => Sfx.Play(Sfx.Kind.Gavel) };
                _stageArea = UIKit.MakeRect("OwnStage", root);
                UIKit.Stretch(_stageArea, 0f, 0f, host.HudBottom + 16f, LivePanel - 24f);
                MiniHost.Create(_stageArea, _stage, MiniPlay.AreaWidth, 1000f, 1600f).Tick = OwnTick;
            }
            else _stageArea.SetParent(root, false);
            if (_stageLot == o.Index) return;
            _stageLot = o.Index;
            _stage.SetPrice(0, "", false);
            _stage.SetLot(lot.Watch.Model, false, lot.Watch.Model.FullName, o.Index + 1, o.Lots.Count, lot.Watch.fame > 0);
            _beatAt = Time.unscaledTime + 1.8f;
        }

        private void DropStage()
        {
            if (_stageArea != null) UnityEngine.Object.Destroy(_stageArea.gameObject);
            _stageArea = null;
            _stage = null;
            _stageOf = null;
            _stageLot = -1;
        }

        private void LeaveOwn()
        {
            DropStage();
            var o = Game.OwnAuction;
            if (o == null) return;
            if (!o.Finished) Ui.ShowMessage("Müzayede yarıda kaldı: satılmayan saatler vitrinine döndü.", false);
            Game.OwnAuctionDismiss();
        }

        /// <summary>Salonun nabzı: her turda biri artırır, susar ya da öndeki vazgeçer.</summary>
        private void OwnTick()
        {
            var o = Game.OwnAuction;
            if (o == null || o != _stageOf || o.Finished || o.Current == null || o.Current.Done || o.Index != _stageLot) return;
            float now = Time.unscaledTime;
            if (now < _beatAt) return;
            var lot = o.Current;
            string leader = lot.Leader;
            _beatAt = now + BeatSeconds * UnityEngine.Random.Range(0.75f, 1.3f);
            switch (Game.OwnAuctionBeat())
            {
                case OwnBeat.Bid:
                {
                    var b = lot.Bids[lot.Bids.Count - 1];
                    _stage.Bid(b.Name, b.Amount, false, b.Jump);
                    break;
                }
                case OwnBeat.Withdraw:
                    _stage.Withdraw(leader, lot.Price, lot.Leader);
                    Ui.ShowMessage(leader + " teklifini geri çekti!", false);
                    break;
                default:
                    _stage.Silence(lot.Silence);
                    break;
            }
            Ui.RefreshNow();
        }

        private void Hammer()
        {
            var lot = Game.OwnAuction?.Current;
            if (lot == null || lot.Done || lot.Bids.Count == 0) return;
            string who = lot.Leader;
            long price = lot.Price;
            var r = Game.OwnAuctionHammer();
            if (!r.Ok)
            {
                Ui.Report(r);
                return;
            }
            _stage?.Sold(who, price, false);
            Sfx.Play(Sfx.Kind.Applause, 0.8f);
            Ui.RefreshNow();
        }

        private void OwnSummary(ScreenHost host, OwnAuction o)
        {
            var g = Game;
            var list = host.MakeScroll(host.HudBottom + 40f);
            var card = UIKit.MakeCard(list, null, 34, 16);
            var title = UIKit.MakeBold(card, "MÜZAYEDE BİTTİ", 52, Theme.GoldLight, TextAnchor.MiddleCenter);
            UIKit.AddShadow(title);
            UIKit.MakeLabel(card, o.SoldCount == 0 ? "Bugün satış olmadı. Saatlerin vitrininde." : o.Lots.Count + " saatten " + o.SoldCount + " tanesi satıldı. Salon ayakta alkışladı!", 30,
                Theme.TextSoft, TextAnchor.MiddleCenter).horizontalOverflow = HorizontalWrapMode.Wrap;
            foreach (var l in o.Lots)
            {
                var row = UIKit.MakePanel(card, Theme.Shade, 24f, "Lot");
                var h = UIKit.HStack(row.gameObject, 16f, 0, TextAnchor.MiddleLeft);
                h.padding = new RectOffset(16, 22, 10, 10);
                h.childForceExpandWidth = false;
                var icon = UIKit.MakeRect("Icon", row.transform);
                UIKit.FixedSize(icon.gameObject, 84f, 112f);
                UIKit.Place(WatchIcon.Create(icon, l.Watch.Model, 78f, l.Watch.defects), 78f, 78f * WatchIcon.Aspect);
                var col = UIKit.MakeColumn(row.transform, 2f);
                UIKit.MakeBold(col, l.Watch.Model.Name, 28, Theme.Text);
                UIKit.MakeLabel(col, l.Sold ? l.Leader + "  ·  değeri " + Money.Format(l.Value) : "satılmadı", 23, Theme.TextMuted);
                UIKit.MakeBold(row.transform, l.Sold ? Money.Format(l.Price) : "—", 30, l.Sold ? l.Price >= l.Value ? Theme.PositiveText : Theme.Text : Theme.TextDim, TextAnchor.MiddleRight);
            }
            UIKit.MakeDivider(card);
            UIKit.MakeInfoRow(card, "Toplam satış", Money.Format(o.Total));
            UIKit.MakeInfoRow(card, "Salonun payı (%" + Mathf.RoundToInt((float)(AuctionHall.HallShare * 100)) + ")", "-" + Money.Format(o.Total - o.Net), Theme.NegativeText);
            UIKit.MakeInfoRow(card, "Kasana giren", Money.Format(o.Net), Theme.PositiveText, 38);
            UIKit.MakeInfoRow(card, "Kâr", Money.FormatSigned(o.Profit), Theme.SignColor(o.Profit));
            if (o.Reputation > 0) UIKit.MakeInfoRow(card, "İtibar", "+" + o.Reputation, Theme.PositiveText);
            UIKit.MakeButton(card, "TAMAM", ButtonStyle.Gold, () =>
            {
                g.OwnAuctionDismiss();
                Ui.RefreshNow();
            }, "check", 120f, 42);
        }
    }
}
