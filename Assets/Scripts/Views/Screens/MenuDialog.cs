using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>Üst çubuktaki menü: istatistikler, yeni oyun ve (sadece geliştirmede) hile tuşları.</summary>
    public static class MenuDialog
    {
        public static void Open(GameUI ui)
        {
            var g = ui.Game;
            var stats = g.State.stats;
            var modal = Modal.Open(ui.OverlayLayer, "Menü", "menu");

            var row = UIKit.MakeRow(modal.Body, 16f, true);
            Stat(row, "calendar", null, g.State.day.ToString(), "gün");
            Stat(row, "shop", Theme.TextSoft, g.State.shops.Count.ToString(), "dükkân");
            row = UIKit.MakeRow(modal.Body, 16f, true);
            Stat(row, "people", Theme.TextSoft, stats.customersServed.ToString(), "ağırlanan müşteri");
            Stat(row, "tag", Theme.TextSoft, stats.watchesSold.ToString(), "satılan saat");
            row = UIKit.MakeRow(modal.Body, 16f, true);
            Stat(row, "box", Theme.TextSoft, stats.watchesBought.ToString(), "alınan saat");
            Stat(row, "star", null, Money.Format(stats.bestSale), "en pahalı satış");
            row = UIKit.MakeRow(modal.Body, 16f, true);
            Stat(row, "coin", null, Money.FormatSigned(stats.totalProfit), "satışlardan toplam kâr",
                Theme.SignColor(stats.totalProfit));

            UIKit.MakeSpacer(modal.Body, 4f);
            Button sound = null;
            sound = UIKit.MakeButton(modal.Body, Sfx.Muted ? "SES: KAPALI" : "SES: AÇIK", ButtonStyle.Blue, () =>
            {
                Sfx.Muted = !Sfx.Muted;
                var label = sound.GetComponentInChildren<Text>();
                if (label != null) label.text = Sfx.Muted ? "SES: KAPALI" : "SES: AÇIK";
                Sfx.Play(Sfx.Kind.Pop);
            }, "megaphone", 96f, 34);
            UIKit.MakeButton(modal.Body, "YENİ OYUN", ButtonStyle.Red, () =>
            {
                modal.Close();
                Modal.Confirm(ui.OverlayLayer, "Yeni oyun", "Tüm ilerleme silinecek. Emin misin?", "Sil ve başla",
                    ButtonStyle.Red, () =>
                    {
                        ui.Controller.StartNewGame();
                        ui.ShowMessage("Yeni oyun başladı. Bol kazançlar!", true);
                    }, "warning");
            }, "flag", 120f, 42);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            UIKit.MakeLabel(modal.Body, "GELİŞTİRİCİ (sadece test sürümünde görünür)", Theme.FontTiny, Theme.TextMuted,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            var debug = UIKit.MakeRow(modal.Body, 12f, true);
            DebugButton(debug, "+10 bin TL", () => g.DebugAddMoney(10_000));
            DebugButton(debug, "+1 milyon", () => g.DebugAddMoney(1_000_000));
            DebugButton(debug, "+100 itibar", () => g.DebugAddReputation(100));
#endif

            UIKit.MakeButton(modal.Body, "KAPAT", ButtonStyle.Dark, modal.Close, "x", 120f, 42);
        }

        private static void Stat(Transform row, string icon, Color? iconColor, string value, string caption,
            Color? valueColor = null)
        {
            var tile = UIKit.MakeTile(row, icon, iconColor, value, caption, 112f, 38, valueColor);
            UIKit.EqualWidth(tile);
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private static void DebugButton(Transform row, string label, System.Action action)
        {
            var button = UIKit.MakeButton(row, label, ButtonStyle.Blue, action, null, 96f, Theme.FontSmall);
            UIKit.EqualWidth(button);
        }
#endif
    }
}
