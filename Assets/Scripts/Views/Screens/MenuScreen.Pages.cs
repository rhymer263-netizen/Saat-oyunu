using System;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Ana menünün penceresi: Başarımlar ya da Ayarlar, karartılmış sahnenin üstünde aşağıdan açılır. Boş alana, X'e
    /// ya da geri tuşuna basınca kapanır. Ayarlar: müzik ve efektler (aç/kapa, 10 basamaklı seviye), ekran kararmasın,
    /// yeni oyun, kısa bilgi; test sürümünde geliştirici tuşları.
    /// </summary>
    public sealed partial class MenuScreen
    {
        private const float SheetSide = 18f;
        private const float SheetTop = 96f;      // pencerenin güvenli alanın tepesinden uzaklığı (logonun üstü görünür)
        private const float SheetRadius = 46f;
        private const float SheetHeader = 168f;
        private static readonly Color SheetColor = new Color(0.085f, 0.06f, 0.045f, 0.985f);
        private static readonly Color SheetDim = new Color(0.02f, 0.01f, 0.04f, 0.68f);

        private void OpenSheet(Sheet sheet)
        {
            _sheet = sheet;
            _sheetOpenedAt = Time.unscaledTime;
            Sfx.Play(Sfx.Kind.Click, 0.7f);
            Ui.RefreshNow();
        }

        private void CloseSheet()
        {
            if (_sheet == Sheet.None) return;
            _sheet = Sheet.None;
            Sfx.Play(Sfx.Kind.Click, 0.6f);
            Ui.RefreshNow();
        }

        private void BuildSheet(ScreenHost host)
        {
            var root = host.Root;
            bool achievements = _sheet == Sheet.Achievements;

            // Karartma (dokununca kapanır) ve pirinç kenarlı pencere; pencerenin alt köşeleri ekranın dışında kalır.
            var dim = UIKit.MakeImage(root, null, SheetDim, "SheetDim");
            UIKit.Stretch(dim.rectTransform);
            UIKit.AddButton(dim, CloseSheet);

            var rim = UIKit.MakePanel(root, Theme.Brass, SheetRadius, "Sheet");
            rim.raycastTarget = true; // pencereye dokunmak onu kapatmasın
            UIKit.Stretch(rim.rectTransform, SheetSide, SheetSide, host.TopInset + SheetTop, -SheetRadius);
            var lift = rim.gameObject.AddComponent<Shadow>();
            lift.effectColor = new Color(0f, 0f, 0f, 0.55f);
            lift.effectDistance = new Vector2(0f, 14f);
            var body = UIKit.MakePanel(rim.transform, SheetColor, SheetRadius - 6f, "Body");
            UIKit.Stretch(body.rectTransform, 6f, 6f, 6f, 0f);

            // Başlık: altın daire içinde ikon, ad, kapat düğmesi; altında ince çizgi
            var badge = UIKit.MakeCircle(body.transform, Theme.Gold, "Badge");
            UIKit.PlaceTL(badge.rectTransform, 36f, 36f, 96f, 96f);
            UIKit.AddShadow(badge, new Color(0f, 0f, 0f, 0.4f), 4f);
            var ic = UIKit.MakeIcon(badge.transform, achievements ? "trophy" : "gear", 58f, Theme.OnGold);
            UIKit.Place(ic.rectTransform, 58f, 58f);
            var title = UIKit.MakeBold(body.transform, achievements ? "Başarımlar" : "Ayarlar", 52, Theme.Gold);
            UIKit.PlaceTL(title.rectTransform, 156f, 36f, 560f, 96f);
            UIKit.AddShadow(title, null, 3f);
            var close = UIKit.MakeRoundButton(body.transform, "x", CloseSheet, 92f);
            UIKit.Set((RectTransform)close.transform, Vector2.one, Vector2.one, new Vector2(-30f, -38f), new Vector2(92f, 92f));
            var line = UIKit.MakeImage(body.transform, null, Theme.WithAlpha(Theme.Brass, 0.4f), "Line");
            UIKit.DockTop(line.rectTransform, 3f, SheetHeader - 4f);
            line.rectTransform.sizeDelta = new Vector2(-72f, 3f);

            // Kayan liste başlığın altında kalır (başlığın ve X düğmesinin üstüne çıkmasın).
            var area = UIKit.MakeRect("Content", body.transform);
            UIKit.Stretch(area, 0f, 0f, SheetHeader, 0f);
            var list = host.MakeScrollIn(area, 10f, SheetRadius + Ui.BottomInset + 24f, 18f, 30);
            if (achievements)
                AchievementCards.Build(list, Ui, (parent, padding, spacing) => UIKit.MakeCard(parent, null, padding, spacing));
            else
                BuildSettings(list);

            // Açılırken aşağıdan kayar (açıldıktan sonraki yeniden çizimlerde değil)
            float elapsed = Time.unscaledTime - _sheetOpenedAt;
            if (elapsed < 0.3f)
            {
                SlideIn.Play(rim.rectTransform, new Vector2(0f, -340f), 0.3f, -elapsed);
                SlideIn.Play(dim.rectTransform, Vector2.zero, 0.22f, -elapsed);
            }
        }

        // ------------------------------------------------------------------
        //  Ayarlar
        // ------------------------------------------------------------------

        private void BuildSettings(RectTransform list)
        {
            var s = Game.State;

            Section(list, "Ses");
            AudioCard(list, "music", "Müzik", "Gündüz Kapalıçarşı, akşam vapur: makamlı dükkân parçaları",
                !Music.Muted, Music.Level, on => Music.Muted = !on, v => Music.Level = v, false);
            AudioCard(list, "megaphone", "Efektler", "Tıkırtılar, kapı zili, kasa ve mini oyun sesleri",
                !Sfx.Muted, Sfx.Level, on => Sfx.Muted = !on, v => Sfx.Level = v, true);

            Section(list, "Ekran");
            var screen = Card(list);
            SwitchRow(screen, "phone", "Ekran kararmasın",
                "Oyun açıkken telefonun ekranı kendiliğinden kapanmaz (pil biraz daha çabuk biter).",
                Prefs.KeepAwake, on => Prefs.KeepAwake = on);

            Section(list, "Oyun");
            var game = Card(list);
            UIKit.MakeInfoRow(game, "Gün", s.day.ToString(), null, 30);
            UIKit.MakeInfoRow(game, "Dükkân", s.shops.Count.ToString(), null, 30);
            UIKit.MakeInfoRow(game, "Kasa", Money.Format(s.money), s.money < 0 ? Theme.NegativeText : (Color?)null, 30);
            UIKit.MakeButton(game, "YENİ OYUN", ButtonStyle.Red, ConfirmNewGame, "flag", 112f, 38,
                "Bütün ilerleme silinir");

            var about = UIKit.MakeLabel(list, GameInfo.Title + " · sürüm " + Application.version +
                                              "\nOyun her adımda kendiliğinden kaydedilir. Markalar ve modeller oyun içi isimlerdir.",
                24, Theme.TextMuted, TextAnchor.MiddleCenter);
            about.horizontalOverflow = HorizontalWrapMode.Wrap;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            BuildDeveloper(list);
#endif
        }

        /// <summary>Ses kartı: aç/kapa düğmesi ve 10 basamaklı seviye (basamağa dokunmak da seviyeyi seçer).</summary>
        private void AudioCard(Transform list, string icon, string title, string desc, bool on, float level,
            Action<bool> setOn, Action<float> setLevel, bool preview)
        {
            var card = Card(list);
            SwitchRow(card, icon, title, desc, on, setOn);

            int steps = Mathf.RoundToInt(Mathf.Clamp01(level) * 10f);
            var row = UIKit.MakeRow(card, 14f);
            UIKit.MakeRoundButton(row, "minus", () => SetLevel(steps - 1), 80f);
            var bars = UIKit.MakeRow(row, 6f, true, TextAnchor.LowerCenter);
            UIKit.SetLayout(bars.gameObject, minHeight: 46f, preferredHeight: 46f, preferredWidth: 0f, flexibleWidth: 1f);
            for (int i = 0; i < 10; i++)
            {
                int target = i + 1;
                var color = i < steps ? (on ? Theme.Gold : Theme.TextDim) : Theme.Well;
                var bar = UIKit.MakePanel(bars, color, 7f, "Step");
                float h = 20f + i * 2.6f;
                UIKit.SetLayout(bar.gameObject, minHeight: h, preferredHeight: h, preferredWidth: 0f, flexibleWidth: 1f);
                UIKit.AddButton(bar, () => SetLevel(target));
            }
            UIKit.MakeRoundButton(row, "plus", () => SetLevel(steps + 1), 80f);
            var pct = UIKit.MakeBold(row, "%" + steps * 10, 30, on ? Theme.Text : Theme.TextDim, TextAnchor.MiddleRight);
            UIKit.SetLayout(pct.gameObject, minWidth: 92f, preferredWidth: 92f);

            void SetLevel(int value)
            {
                value = Mathf.Clamp(value, 0, 10);
                setLevel(value / 10f);
                if (value > 0 && !on) setOn(true); // seviyeyi açan sesi de açar
                if (preview) Sfx.Play(Sfx.Kind.Pop);
                else Sfx.Play(Sfx.Kind.Click, 0.7f);
                Ui.RefreshNow();
            }
        }

        /// <summary>Solda ikon, başlık, açıklama; sağda aç/kapa anahtarı.</summary>
        private void SwitchRow(Transform card, string icon, string title, string desc, bool on, Action<bool> set)
        {
            var row = UIKit.MakeRow(card, 18f);
            UIKit.MakeIcon(row, icon, 58f, on ? Theme.Gold : Theme.TextDim);
            var col = UIKit.MakeColumn(row, 2f, 1f);
            UIKit.MakeBold(col, title, 34, on ? Theme.Text : Theme.TextMuted);
            if (!string.IsNullOrEmpty(desc))
            {
                var d = UIKit.MakeLabel(col, desc, 24, Theme.TextMuted);
                d.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
            var track = UIKit.MakePanel(row, on ? Theme.Positive : Theme.Well, 32f, "Switch");
            UIKit.MakeOutline(track.transform, on ? Theme.WithAlpha(Theme.PositiveText, 0.7f) : Theme.ChipBorder, 32f);
            UIKit.FixedSize(track.gameObject, 124f, 64f);
            var knob = UIKit.MakeCircle(track.transform, on ? Theme.Text : Theme.TextMuted, "Knob");
            UIKit.Place(knob.rectTransform, 50f, 50f, on ? 30f : -30f);
            UIKit.AddShadow(knob, new Color(0f, 0f, 0f, 0.35f), 3f);
            UIKit.AddButton(track, () =>
            {
                set(!on);
                Sfx.Play(Sfx.Kind.Click, 0.8f);
                Ui.RefreshNow();
            });
        }

        private void ConfirmNewGame()
        {
            Modal.Confirm(Ui.OverlayLayer, "Yeni oyun",
                "Para, dükkânlar, saatler ve rozetler dahil bütün ilerleme silinecek. Ayarların kalır. Emin misin?",
                "Sil ve başla", ButtonStyle.Red, () =>
                {
                    Ui.Controller.StartNewGame();
                    Ui.ShowMessage("Yeni oyun başladı. Bol kazançlar!", true);
                }, "warning");
        }

        // ------------------------------------------------------------------
        //  Ortak parçalar
        // ------------------------------------------------------------------

        private static RectTransform Card(Transform list) => UIKit.MakeCard(list, null, 30, 16f);

        private static void Section(Transform list, string text)
        {
            var t = UIKit.MakeBold(list, UIKit.UpperTr(text), 26, Theme.Gold);
            UIKit.AddShadow(t, null, 2f);
            UIKit.SetLayout(t.gameObject, minHeight: 52f, preferredHeight: 52f);
        }

        // ------------------------------------------------------------------
        //  Geliştirici tuşları (sadece Editör ve Development Build)
        // ------------------------------------------------------------------

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void BuildDeveloper(Transform list)
        {
            var g = Game;
            Section(list, "Geliştirici (sadece test sürümünde)");
            var card = Card(list);
            var debug = UIKit.MakeRow(card, 12f, true);
            DebugButton(debug, "+10 bin TL", () => g.DebugAddMoney(10_000));
            DebugButton(debug, "+1 milyon", () => g.DebugAddMoney(1_000_000));
            DebugButton(debug, "+100 itibar", () => g.DebugAddReputation(100));
            UIKit.MakeButton(card, "MİNİ OYUN TESTİ", ButtonStyle.Blue, () => OpenMinigameTests(Ui), "flag", 96f, 30);
        }

        private static void DebugButton(Transform row, string label, Action action)
        {
            var button = UIKit.MakeButton(row, label, ButtonStyle.Blue, action, null, 96f, Theme.FontSmall);
            UIKit.EqualWidth(button);
        }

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
            double bonus = guard ? SaatOyunu.Core.Security.ChaseSpeedBonus(Math.Max(1, g.SecurityLevel)) : 0.0;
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
                score => ActionResult.Success("Antrenman puanı: %" + Mathf.RoundToInt((float)score * 100f)), null);
        }
#endif
    }
}
