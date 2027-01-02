using System;
using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Dükkânını döşe: ekranın tamamı dükkân sahnesi (Core/Mini/MiniRoom). Dükkân ekranındaki "Döşe" çipinden ya da
    /// Mobilyacı'dan ("dükkânda gör", duvar ve zemin) gelinir; geri çipi gelinen yere döner.
    /// </summary>
    public sealed class RoomScreen : ScreenView
    {
        private const float PanelTopGap = 24f;

        // Açılırken istenenler (bir kez kullanılır)
        private static bool _toStore;
        private static int _tab = -1;
        private static string _item;
        private static int _color;

        private MiniRoom _room;
        private bool _fromStore;

        public RoomScreen(GameUI ui) : base(ui)
        {
        }

        /// <summary>Dükkândan gelindi.</summary>
        public static void Open(GameUI ui)
        {
            _toStore = false;
            _tab = -1;
            _item = null;
            ui.GoTo(GameUI.Place.Room);
        }

        /// <summary>Mobilyacıdan gelindi: verilen raf açılır (item varsa odaya konup denenir).</summary>
        public static void OpenFromStore(GameUI ui, int tab, string item = null, int color = 0)
        {
            _toStore = true;
            _tab = tab;
            _item = item;
            _color = color;
            ui.GoTo(GameUI.Place.Room);
        }

        public override string StateKey => "oda|" + Game.State.activeShop;

        public override void OnShow()
        {
            _room = null;
            _fromStore = _toStore;
        }

        public override void OnHide()
        {
            _room = null;
        }

        public override void Build(ScreenHost host)
        {
            var g = Game;
            if (_room == null)
            {
                _room = Make(g);
                if (_item != null) _room.Show(_item, _color);
                else if (_tab >= 0) _room.Open(_tab);
                _toStore = false;
                _tab = -1;
                _item = null;
            }
            _room.Top = host.MiniRowBottom / StoreScreen.ScreenUnit + PanelTopGap;

            var ground = UIKit.MakeImage(host.Root, null, Theme.Hex(0x2A1E16), "Ground");
            UIKit.Stretch(ground.rectTransform);
            var area = UIKit.MakeRect("Room", host.Root);
            UIKit.Stretch(area);
            MiniHost.Create(area, _room, MiniPlay.AreaWidth, 1300f, 2900f, true, true);

            var row = MiniRowLeft(host);
            BackChip(row, _fromStore ? "Mobilyacı" : "Dükkân", () => Ui.GoTo(_fromStore ? GameUI.Place.Furniture : GameUI.Place.Shop));
            if (g.State.shops.Count > 1) UIKit.MakeChip(row, "flag", g.ActiveDistrict.Name, GameUI.MiniChipHeight, 28, Theme.Gold, null, true);
            if (!_fromStore)
            {
                var store = MiniChip(host, true, "sofa", "Mobilyacı", Theme.Gold);
                UIKit.AddButton(store.GetComponent<Image>(), () => Ui.GoTo(GameUI.Place.Furniture));
            }
        }

        private MiniRoom Make(ShopGame g)
        {
            var watches = new List<WatchModel>();
            foreach (var w in g.State.inventory) if (w.Model != null) watches.Add(w.Model);
            var room = new MiniRoom(g.ActiveShop, g.State.trophies, watches, Environment.TickCount)
            {
                Weather = g.TodayWeather, PowerCut = g.PowerCutToday, Closed = g.Phase != DayPhase.Open, Hour = 10f, Minute = 9f,
                Price = g.GoodCost, LookPrice = g.LookCost, Money = () => g.State.money, Changed = g.SetRoom,
                Rename = () => FurnitureStoreScreen.AskShopName(Ui, g.State.activeShop),
            };
            room.Buy = (good, color) =>
            {
                var r = g.BuyGood(good.Id, color, false);
                Ui.Report(r);
                return r.Ok;
            };
            room.TakeLook = (part, index) =>
            {
                long cost = g.LookCost(part, index);
                var r = g.BuyLook(part, index);
                if (cost > 0 || !r.Ok) Ui.Report(r);
                return r.Ok;
            };
            return room;
        }
    }
}
