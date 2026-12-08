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
            var audioRow = UIKit.MakeRow(modal.Body, 16f, true);
            Button sound = null;
            sound = UIKit.MakeButton(audioRow, Sfx.Muted ? "SES: KAPALI" : "SES: AÇIK", ButtonStyle.Blue, () =>
            {
                Sfx.Muted = !Sfx.Muted;
                var label = sound.GetComponentInChildren<Text>();
                if (label != null) label.text = Sfx.Muted ? "SES: KAPALI" : "SES: AÇIK";
                Sfx.Play(Sfx.Kind.Pop);
            }, "megaphone", 96f, 32);
            UIKit.EqualWidth(sound);
            Button music = null;
            music = UIKit.MakeButton(audioRow, Music.Muted ? "MÜZİK: KAPALI" : "MÜZİK: AÇIK", ButtonStyle.Blue, () =>
            {
                Music.Muted = !Music.Muted;
                var label = music.GetComponentInChildren<Text>();
                if (label != null) label.text = Music.Muted ? "MÜZİK: KAPALI" : "MÜZİK: AÇIK";
                Sfx.Play(Sfx.Kind.Pop);
            }, "music", 96f, 32);
            UIKit.EqualWidth(music);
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

            UIKit.MakeButton(modal.Body, "MİNİ OYUN TESTİ", ButtonStyle.Blue, () =>
            {
                modal.Close();
                OpenMinigameTests(ui);
            }, "flag", 88f, 30);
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
        /// <summary>Mini oyunları beklemeden denemek için ayrı pencere.</summary>
        private static void OpenMinigameTests(GameUI ui)
        {
            var g = ui.Game;
            var modal = Modal.Open(ui.OverlayLayer, "Mini oyun testi", "flag");
            var info = UIKit.MakeLabel(modal.Body, "Antrenman hiçbir şeyi değiştirmez, sonunda TEKRAR ile yeniden oynarsın. " +
                                                   "Bilgisayarda ok tuşları / WASD / boşluk da çalışır.",
                Theme.FontSmall, Theme.TextSoft, TextAnchor.MiddleCenter);
            info.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.MakeButton(modal.Body, "KAPKAÇ: SEN KOŞ", ButtonStyle.Gold, () => { modal.Close(); PracticeChase(ui, false); },
                "mask", 104f, 32, "Antrenman · yankesicinin peşinden sen koşarsın");
            UIKit.MakeButton(modal.Body, "KAPKAÇ: GÜVENLİK KOŞSUN", ButtonStyle.Gold, () => { modal.Close(); PracticeChase(ui, true); },
                "shield", 104f, 32, "Antrenman · görevliyi sen yönetirsin, daha hızlı koşar");
            UIKit.MakeButton(modal.Body, "TEMİZLİK", ButtonStyle.Gold, () => { modal.Close(); PracticeCleaning(ui); },
                "sparkle", 104f, 32, "Antrenman · önce tezgâh camı, sonra yer");
            UIKit.MakeButton(modal.Body, "GERÇEK KAPKAÇ", ButtonStyle.Red, () => { modal.Close(); RealChase(ui); },
                "warning", 104f, 32, "Vitrindeki en ucuz saat kaçırılır; yakalarsan geri gelir");
            UIKit.MakeButton(modal.Body, "DÜKKÂNI KİRLET (%80)", ButtonStyle.Blue, () =>
            {
                g.DebugSetDirt(80);
                modal.Close();
                ui.ShowMessage("Dükkân %80 kirlendi. Sabah panelindeki Temizle düğmesiyle gerçek temizliği dene.", true);
            }, "warning", 104f, 32, "Kir görünümünü ve gerçek Temizle düğmesini denemek için");
            UIKit.MakeButton(modal.Body, "KAPAT", ButtonStyle.Dark, modal.Close, "x", 96f, 36);
        }

        /// <summary>Kovalamaca antrenmanı: vitrinden bir saat gösterilir ama hiçbir şey değişmez.</summary>
        private static void PracticeChase(GameUI ui, bool guard)
        {
            var g = ui.Game;
            var inv = g.State.inventory;
            var watch = inv.Count > 0 ? inv[UnityEngine.Random.Range(0, inv.Count)] : null;
            double bonus = guard ? SaatOyunu.Core.Security.ChaseSpeedBonus(System.Math.Max(1, g.SecurityLevel)) : 0.0;
            ChaseMinigame.Open(ui.OverlayLayer, watch, guard, bonus,
                caught => caught ? ActionResult.Success("Antrenman: yakaladın!") : ActionResult.Fail("Antrenman: kaçtı."),
                null, true);
        }

        /// <summary>Gerçek kapkaç: en ucuz saat kaçırılır, sonuç oyuna işlenir.</summary>
        private static void RealChase(GameUI ui)
        {
            var g = ui.Game;
            var r = g.DebugStartChase();
            if (!r.Ok)
            {
                ui.Report(r);
                return;
            }
            ChaseMinigame.Open(ui.OverlayLayer, g.PendingChase, g.GuardChases, g.ChaseSpeedBonus, caught =>
            {
                var res = g.FinishChase(caught);
                ui.Report(res);
                return res;
            }, null);
        }

        /// <summary>Temizlik antrenmanı: %80 kirli dükkân gibi oynanır, kir değişmez.</summary>
        private static void PracticeCleaning(GameUI ui)
        {
            CleaningMinigame.Open(ui.OverlayLayer, 80, ui.Game.State.inventory,
                score => ActionResult.Success("Antrenman puanı: %" + UnityEngine.Mathf.RoundToInt((float)score * 100f)), null);
        }

        private static void DebugButton(Transform row, string label, System.Action action)
        {
            var button = UIKit.MakeButton(row, label, ButtonStyle.Blue, action, null, 96f, Theme.FontSmall);
            UIKit.EqualWidth(button);
        }
#endif
    }
}
