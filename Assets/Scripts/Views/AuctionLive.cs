using System;
using SaatOyunu.Core;
using UnityEngine;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Süren bir açık artırmanın canlı hâli: sahne (salon ya da yayın), zamanlama, rakiplerin sırası ve "satıyorum"
    /// lambaları. Telefondaki Canlı Mezat ile pazar salonu aynı sınıfı kullanır. Ekran her teklifte baştan çizilse de
    /// sahne yaşamaya devam eder: çizimden önce kenara alınır, sonra yerine takılır.
    /// </summary>
    public sealed class AuctionLive
    {
        private const float FirstCountdown = 7f;
        private const float BidCountdown = 5f;
        private const float CallOne = 3.3f, CallTwo = 1.6f; // kalan süre bunun altına inince lambalar yanar

        private readonly GameUI _ui;
        private readonly MiniAuction.Stage _mode;
        private RectTransform _area;
        private MiniAuction _scene;
        private AuctionSession _session;
        private int _bids, _chat;
        private bool _closed;

        private float _deadline;
        private float _rivalAt = -1f;
        private bool _rivalsIdle;   // şu fiyata artıracak rakip kalmadı (oyuncu teklif verene kadar)
        private bool _snipeChecked; // bu son saniyelerde pusudaki rakibe bakıldı

        public AuctionLive(GameUI ui, MiniAuction.Stage mode)
        {
            _ui = ui;
            _mode = mode;
        }

        private ShopGame Game => _ui.Game;

        /// <summary>
        /// Sahneyi parent altına koyar (gerekirse kurar) ve yeni olanları oynatır. layout sahnenin yerini verir; sahne
        /// kurulmadan önce çağrılır ki ilk karede de doğru boyda çizilsin.
        /// </summary>
        public void Place(Transform parent, AuctionSession a, int number, int count, Action<RectTransform> layout)
        {
            if (_session != a || _area == null)
            {
                Drop();
                _session = a;
                _scene = new MiniAuction(_mode, a.Lot.modelId != null ? a.Lot.modelId.GetHashCode() ^ a.LotIndex : a.LotIndex) { Viewers = a.Viewers, Struck = Strike };
                _scene.SetLot(a.Lot.IsBox ? null : a.Lot.Model, a.Lot.IsBox, a.Lot.Title, number, count, a.Lot.fame > 0 || a.Lot.heirloom);
                _scene.SetPrice(a.Price, a.Leader, a.PlayerLeads);
                _scene.Say("Açılış " + Money.Format(a.Price) + "! Artıran?");
                _bids = a.Bids.Count;
                _chat = 0;
                _closed = false;
                if (a.Finished)
                {
                    _closed = true;
                    _scene.ShowSold(a.PlayerWon);
                }
                _area = UIKit.MakeRect("AuctionStage", parent);
                layout(_area);
                bool stream = _mode == MiniAuction.Stage.Stream;
                MiniHost.Create(_area, _scene, MiniPlay.AreaWidth, stream ? 740f : 900f, stream ? 900f : 1500f).Tick = Tick;
            }
            else
            {
                _area.SetParent(parent, false);
                layout(_area);
            }
            Sync();
        }

        /// <summary>Ekran temizlenmeden önce sahneyi kenara alır (silinmesin).</summary>
        public void Park()
        {
            if (_area == null) return;
            _area.SetParent(_ui.transform, false);
            _area.SetAsFirstSibling(); // arka planın bile arkasında: bir an bile görünmez
        }

        /// <summary>Sahneyi kaldırır (mezat ya da ekran kapandı).</summary>
        public void Drop()
        {
            if (_area != null) UnityEngine.Object.Destroy(_area.gameObject);
            _area = null;
            _scene = null;
            _session = null;
            _deadline = 0f;
            ResetClock();
        }

        private void ResetClock()
        {
            _rivalAt = -1f;
            _rivalsIdle = false;
            _snipeChecked = false;
        }

        private static void Strike() => Sfx.Play(Sfx.Kind.Gavel);

        /// <summary>Oyundaki yeni teklifleri, yorumları ve sonucu sahneye yansıtır.</summary>
        private void Sync()
        {
            var a = _session;
            if (a == null || _scene == null) return;
            while (_bids < a.Bids.Count)
            {
                var b = a.Bids[_bids++];
                _scene.Bid(b.Name, b.Amount, b.Player, b.Jump, b.Snipe);
            }
            _chat = Mathf.Max(_chat, a.Chat.Count - 3);
            while (_chat < a.Chat.Count)
            {
                var c = a.Chat[_chat++];
                _scene.Chat(c.Name, c.Text);
            }
            if (!a.Finished || _closed) return;
            _closed = true;
            _scene.Sold(a.PlayerWon ? a.Leader : a.Lot.winner ?? a.Leader, a.PlayerWon ? a.Price : a.Lot.finalPrice > 0 ? a.Lot.finalPrice : a.Price, a.PlayerWon);
            if (_mode == MiniAuction.Stage.Hall) Sfx.Play(Sfx.Kind.Applause, a.PlayerWon ? 0.9f : 0.5f);
        }

        public void PlayerBid()
        {
            var result = Game.AuctionBid();
            if (!result.Ok)
            {
                _ui.Report(result);
                return;
            }
            float now = Time.unscaledTime;
            _deadline = Mathf.Max(_deadline, now + BidCountdown);
            _rivalAt = now + UnityEngine.Random.Range(0.9f, 2.6f);
            _rivalsIdle = false;
            _snipeChecked = false;
            _ui.RefreshNow();
        }

        /// <summary>Süren mezatı o anki en yüksek teklifle bitirir (ekrandan çıkılınca ya da "Çekil").</summary>
        public void FinishNow()
        {
            var a = Game.Auction;
            if (a != null && a.Hall == (_mode == MiniAuction.Stage.Hall))
            {
                if (!a.Finished) _ui.Report(Game.AuctionClose());
                Game.AuctionDismiss();
            }
            Drop();
        }

        /// <summary>Her karede: sırası gelen rakibe teklif verdir, lambaları yak, süre bitince tokmağı indir.</summary>
        private void Tick()
        {
            var g = Game;
            var a = _session;
            if (a == null || a != g.Auction || a.Finished) return;
            float now = Time.unscaledTime;
            if (_deadline <= 0f) _deadline = now + FirstCountdown;

            // Rakipler sen teklif vermesen de kendi aralarında artırır; her teklif arası biraz düşünürler.
            if (_rivalAt < 0f && !_rivalsIdle)
                _rivalAt = now + (a.PlayerLeads ? UnityEngine.Random.Range(0.9f, 2.4f) : UnityEngine.Random.Range(0.7f, 2.0f));
            if (_rivalAt > 0f && now >= _rivalAt)
            {
                _rivalAt = -1f;
                if (g.AuctionRivalTurn()) _deadline = Mathf.Max(_deadline, now + BidCountdown);
                else _rivalsIdle = true;
            }

            // Son saniyeler: pusudaki rakip girebilir (süre uzar).
            float left = _deadline - now;
            if (left < 2.2f && !_snipeChecked)
            {
                _snipeChecked = true;
                if (g.AuctionSnipe())
                {
                    _deadline = now + BidCountdown;
                    _rivalsIdle = false;
                    _snipeChecked = false;
                    left = _deadline - now;
                }
            }

            if (left <= 0f)
            {
                _deadline = 0f;
                _ui.Report(g.AuctionClose());
                return;
            }
            _scene.Call(left < CallTwo ? 2 : left < CallOne ? 1 : 0);
        }
    }
}
