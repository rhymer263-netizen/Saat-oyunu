using SaatOyunu.Core;
using UnityEngine;

namespace SaatOyunu.Views
{
    /// <summary>Üst çubuktaki MENÜ: istatistikler, yeni oyun ve (sadece geliştirmede) hile tuşları.</summary>
    public static class MenuDialog
    {
        public static void Open(GameUI ui)
        {
            var g = ui.Game;
            var stats = g.State.stats;
            var modal = Modal.Open(ui.OverlayLayer, "Menü");

            UIKit.MakeInfoRow(modal.Body, "Gün", g.State.day.ToString(), null, Theme.FontSmall);
            UIKit.MakeInfoRow(modal.Body, "Dükkan sayısı", g.State.shops.Count.ToString(), null, Theme.FontSmall);
            UIKit.MakeInfoRow(modal.Body, "Satılan saat", stats.watchesSold.ToString(), null, Theme.FontSmall);
            UIKit.MakeInfoRow(modal.Body, "Alınan saat", stats.watchesBought.ToString(), null, Theme.FontSmall);
            UIKit.MakeInfoRow(modal.Body, "Toplam satış kârı", Money.FormatSigned(stats.totalProfit),
                Theme.SignColor(stats.totalProfit), Theme.FontSmall);
            UIKit.MakeInfoRow(modal.Body, "En pahalı satış", Money.Format(stats.bestSale), null, Theme.FontSmall);
            UIKit.MakeDivider(modal.Body);

            UIKit.MakeButton(modal.Body, "YENİ OYUN", Color.Lerp(Theme.Negative, Theme.Surface, 0.2f), () =>
            {
                modal.Close();
                Modal.Confirm(ui.OverlayLayer, "Yeni oyun", "Tüm ilerleme silinecek. Emin misin?", "Sil ve başla",
                    Theme.Negative, () =>
                    {
                        ui.Controller.StartNewGame();
                        ui.ShowMessage("Yeni oyun başladı. Bol kazançlar!", true);
                    });
            });

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            UIKit.MakeLabel(modal.Body, "GELİŞTİRİCİ (sadece test sürümünde görünür)", Theme.FontTiny, Theme.TextMuted,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            var row = UIKit.MakeRow(modal.Body, 12f, true);
            UIKit.MakeButton(row, "+10 bin TL", Theme.Neutral, () => g.DebugAddMoney(10_000), Theme.FontSmall, null, 100f);
            UIKit.MakeButton(row, "+1 milyon TL", Theme.Neutral, () => g.DebugAddMoney(1_000_000), Theme.FontSmall, null, 100f);
            UIKit.MakeButton(row, "+100 itibar", Theme.Neutral, () => g.DebugAddReputation(100), Theme.FontSmall, null, 100f);
#endif

            UIKit.MakeButton(modal.Body, "KAPAT", Theme.Neutral, modal.Close);
        }
    }
}
