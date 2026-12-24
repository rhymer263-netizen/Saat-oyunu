using System;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Ana menünün penceresi: Başarımlar ya da Ayarlar, karartılmış menünün üstünde aşağıdan açılır. Boş alana, X'e
    /// ya da geri tuşuna basınca kapanır. Ayarlar: müzik ve efektler (aç/kapa, 10 basamaklı seviye), ekran kararmasın,
    /// oyun bilgisi ve yeni oyun; test sürümünde geliştirici tuşları. Dükkânın koyu ahşap renkleriyle çizilir.
    /// </summary>
    public sealed partial class MenuScreen
    {
        private const float SheetTop = 120f;     // pencerenin güvenli alanın tepesinden uzaklığı
        private const float SheetRadius = 44f;
        private const float SheetHeader = 150f;
        private static readonly Color SheetColor = new Color32(0x2A, 0x1E, 0x15, 0xFF);
        private static readonly Color CardColor = new Color32(0x3A, 0x2A, 0x1E, 0xFF);
        private static readonly Color WellColor = new Color32(0x1A, 0x12, 0x0D, 0xFF);
        private static readonly Color DangerText = new Color32(0xE8, 0x8A, 0x7C, 0xFF);
        private static readonly Color SheetDim = new Color(0f, 0f, 0f, 0.5f);

        private void OpenSheet(Sheet sheet)
        {
            _sheet = sheet;
            _sheetOpenedAt = Time.unscaledTime;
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

            // Karartma (dokununca kapanır) ve pencere; pencerenin alt köşeleri ekranın dışında kalır.
            var dim = UIKit.MakeImage(root, null, SheetDim, "SheetDim");
            UIKit.Stretch(dim.rectTransform);
            UIKit.AddButton(dim, CloseSheet);

            var sheet = UIKit.MakePanel(root, SheetColor, SheetRadius, "Sheet");
            sheet.raycastTarget = true; // pencereye dokunmak onu kapatmasın
            UIKit.Stretch(sheet.rectTransform, 0f, 0f, host.TopInset + SheetTop, -SheetRadius);

            // Başlık, kapat düğmesi ve altında ince çizgi
            var title = UIKit.MakeBold(sheet.transform, achievements ? "Başarımlar" : "Ayarlar", 46, Cream);
            UIKit.PlaceTL(title.rectTransform, 56f, 40f, 700f, 80f);
            var close = UIKit.MakeImage(sheet.transform, null, new Color(0f, 0f, 0f, 0f), "Close");
            UIKit.Set(close.rectTransform, Vector2.one, new Vector2(1f, 1f), new Vector2(-24f, -24f), new Vector2(112f, 112f));
            var x = UIKit.MakeIcon(close.transform, "x", 44f, Muted);
            UIKit.Place(x.rectTransform, 44f, 44f);
            UIKit.AddButton(close, CloseSheet);
            var line = UIKit.MakeImage(sheet.transform, null, Theme.WithAlpha(Cream, 0.1f), "Line");
            UIKit.DockTop(line.rectTransform, 2f, SheetHeader - 2f);
            line.rectTransform.sizeDelta = new Vector2(-112f, 2f);

            // Kayan liste başlığın altında kalır (başlığın ve X düğmesinin üstüne çıkmasın).
            var area = UIKit.MakeRect("Content", sheet.transform);
            UIKit.Stretch(area, 0f, 0f, SheetHeader, 0f);
            var list = host.MakeScrollIn(area, 24f, SheetRadius + Ui.BottomInset + 30f, 20f, 40);
            if (achievements)
                AchievementCards.Build(list, Ui, (parent, padding, spacing) => UIKit.MakeCard(parent, CardColor, padding, spacing, false));
            else
                BuildSettings(list);

            // Açılırken aşağıdan kayar (açıldıktan sonraki yeniden çizimlerde değil)
            float elapsed = Time.unscaledTime - _sheetOpenedAt;
            if (elapsed < 0.3f)
            {
                SlideIn.Play(sheet.rectTransform, new Vector2(0f, -300f), 0.3f, -elapsed);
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
            UIKit.MakeInfoRow(game, "Gün", s.day.ToString(), Cream, 30, Muted);
            UIKit.MakeInfoRow(game, "Dükkân", s.shops.Count.ToString(), Cream, 30, Muted);
            UIKit.MakeInfoRow(game, "Kasa", Money.Format(s.money), s.money < 0 ? Theme.NegativeText : Cream, 30, Muted);
            OutlinePill(game, "Yeni oyun", DangerText, ConfirmNewGame);

            Section(list, "Öğretici");
            var tut = Card(list);
            SwitchRow(tut, "info", "Gösteren el",
                "İlk kez yaptığın şeylerde kısa film ve yol gösteren el.",
                Tutorial.Enabled, on => Tutorial.Enabled = on);
            OutlinePill(tut, "Nasıl oynanır filmleri", Cream, OpenClips);
            var g = Ui.Game;
            if (g.GuideOn)
                SwitchRow(tut, "flag", "İlk günler rehberi", "İlk " + Onboarding.Days + " gün küçük görevlerle her yeri gezdirir.",
                    true, on => { if (!on) g.StopGuide(); });
            OutlinePill(tut, "Öğreticileri baştan göster", Cream, () =>
            {
                Tutorial.ResetAll();
                Tutorial.Enabled = true;
                Ui.ShowMessage("Tamam, filmler ve el ilk seferdeki gibi yine çıkacak.", true);
            });

            BuildCheats(list);

            var about = UIKit.MakeLabel(list, GameInfo.Title + " · sürüm " + Application.version +
                                              "\nOyun her adımda kendiliğinden kaydedilir. Markalar ve modeller oyun içi isimlerdir.",
                24, Muted, TextAnchor.MiddleCenter);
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
            RoundIcon(row, "minus", () => SetLevel(steps - 1), 80f);
            var bars = UIKit.MakeRow(row, 6f, true, TextAnchor.LowerCenter);
            UIKit.SetLayout(bars.gameObject, minHeight: 46f, preferredHeight: 46f, preferredWidth: 0f, flexibleWidth: 1f);
            for (int i = 0; i < 10; i++)
            {
                int target = i + 1;
                var color = i < steps ? (on ? Cream : Muted) : WellColor;
                var bar = UIKit.MakePanel(bars, color, 6f, "Step");
                float h = 20f + i * 2.6f;
                UIKit.SetLayout(bar.gameObject, minHeight: h, preferredHeight: h, preferredWidth: 0f, flexibleWidth: 1f);
                UIKit.AddButton(bar, () => SetLevel(target));
            }
            RoundIcon(row, "plus", () => SetLevel(steps + 1), 80f);
            var pct = UIKit.MakeBold(row, "%" + steps * 10, 30, on ? Cream : Muted, TextAnchor.MiddleRight);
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
            UIKit.MakeIcon(row, icon, 54f, on ? Cream : Muted);
            var col = UIKit.MakeColumn(row, 2f, 1f);
            UIKit.MakeBold(col, title, 34, on ? Cream : Muted);
            if (!string.IsNullOrEmpty(desc))
            {
                var d = UIKit.MakeLabel(col, desc, 24, Muted);
                d.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
            var track = UIKit.MakePanel(row, on ? Cream : WellColor, 32f, "Switch");
            UIKit.FixedSize(track.gameObject, 116f, 64f);
            var knob = UIKit.MakeCircle(track.transform, on ? SheetColor : Muted, "Knob");
            UIKit.Place(knob.rectTransform, 48f, 48f, on ? 26f : -26f);
            UIKit.AddButton(track, () =>
            {
                set(!on);
                Sfx.Play(Sfx.Kind.Click, 0.8f);
                Ui.RefreshNow();
            });
        }

        /// <summary>Kısa "nasıl oynanır" filmlerinin listesi: dokununca yeniden izlenir.</summary>
        private void OpenClips()
        {
            var modal = Modal.Open(Ui.OverlayLayer, "Nasıl oynanır", "play");
            RectTransform row = null;
            int n = 0;
            foreach (var clip in Clips.All)
            {
                if (n++ % 2 == 0) row = UIKit.MakeRow(modal.Body, 16f, true);
                string id = clip.Id;
                var b = UIKit.MakeButton(row, clip.Title, ButtonStyle.Dark, () => Tutorial.Replay(id), null, 96f, 32);
                UIKit.EqualWidth(b);
            }
            UIKit.MakeButton(modal.Body, "Kapat", ButtonStyle.Gold, modal.Close, "x", 96f, 34);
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

        private static RectTransform Card(Transform list) => UIKit.MakeCard(list, CardColor, 30, 16f, false);

        private static void Section(Transform list, string text)
        {
            var t = UIKit.MakeBold(list, UIKit.UpperTr(text), 24, Muted);
            UIKit.SetLayout(t.gameObject, minHeight: 50f, preferredHeight: 50f);
        }

        /// <summary>Daire içinde ikon düğmesi (satır içinde, sabit boyutlu).</summary>
        private static void RoundIcon(Transform row, string icon, Action onClick, float size)
        {
            var circle = UIKit.MakeCircle(row, Theme.WithAlpha(Cream, 0.09f), icon);
            UIKit.FixedSize(circle.gameObject, size, size);
            var ic = UIKit.MakeIcon(circle.transform, icon, size * 0.46f, Cream);
            UIKit.Place(ic.rectTransform, size * 0.46f, size * 0.46f);
            UIKit.AddButton(circle, onClick);
        }

        /// <summary>Liste içinde ince kenarlı, yuvarlak uçlu düğme (ör. Yeni oyun).</summary>
        private static void OutlinePill(Transform parent, string label, Color color, Action onClick)
        {
            const float height = 104f;
            var ring = UIKit.MakePanel(parent, Theme.WithAlpha(color, 0.55f), height * 0.5f, label);
            UIKit.SetLayout(ring.gameObject, minHeight: height, preferredHeight: height);
            var face = UIKit.MakePanel(ring.transform, CardColor, height * 0.5f - 2f, "Face");
            UIKit.Stretch(face.rectTransform, 2f, 2f, 2f, 2f);
            var text = UIKit.MakeLabel(face.transform, label, 34, color, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Stretch(text.rectTransform);
            UIKit.AddButton(face, onClick);
        }

        // ------------------------------------------------------------------
        //  Hileler (her sürümde)
        // ------------------------------------------------------------------

        private void BuildCheats(Transform list)
        {
            var g = Game;
            Section(list, "Hileler");
            var card = Card(list);
            var note = UIKit.MakeLabel(card, "Takıldığın yerde biraz yardım. Oyunun tadı kaçmasın diye ölçülü kullan!" +
                                             (g.State.cheatsUsed > 0 ? " (Bu oyunda " + g.State.cheatsUsed + " kez kullanıldı.)" : ""),
                24, Muted);
            note.horizontalOverflow = HorizontalWrapMode.Wrap;
            var r1 = UIKit.MakeRow(card, 12f, true);
            CheatButton(r1, "+10 bin TL", "coin", () => g.CheatMoney(10_000));
            CheatButton(r1, "+1 milyon", "coin", () => g.CheatMoney(1_000_000));
            CheatButton(r1, "+100 itibar", "star", () => g.CheatReputation(100));
            var r2 = UIKit.MakeRow(card, 12f, true);
            CheatButton(r2, "Ekonomik saat", "watch", () => g.CheatWatch(WatchTier.Ekonomik));
            CheatButton(r2, "Premium saat", "watch", () => g.CheatWatch(WatchTier.Premium));
            CheatButton(r2, "Lüks saat", "crown", () => g.CheatWatch(WatchTier.Luks));
            CheatButton(r2, "Ultra lüks", "crown", () => g.CheatWatch(WatchTier.UltraLuks));
            var r3 = UIKit.MakeRow(card, 12f, true);
            CheatButton(r3, "Hepsini tamir et", "wrench", g.CheatRepairAll);
            CheatButton(r3, "Her yeri temizle", "sparkle", g.CheatClean);
            CheatButton(r3, "Bütün aletler", "hammer", g.CheatTools);
            var r4 = UIKit.MakeRow(card, 12f, true);
            CheatButton(r4, "Krediyi sil", "bank", g.CheatPayDebt);
            CheatButton(r4, "+1000 itibar", "trophy", () => g.CheatReputation(1000));
            CheatButton(r4, "+100 milyon", "coin", () => g.CheatMoney(100_000_000));
            var r5 = UIKit.MakeRow(card, 12f, true);
            CheatButton(r5, "Elektriği kes", "bulb", g.CheatPowerCut);
            CheatButton(r5, "Gece kapı çalsın", "moon", g.CheatKnock);
            CheatButton(r5, "Deli müşteri", "chat", g.CheatOddball);
        }

        private void CheatButton(Transform row, string label, string icon, Func<ActionResult> action)
        {
            var button = UIKit.MakeButton(row, label, ButtonStyle.Blue, () =>
            {
                Ui.Report(action());
                Ui.RefreshNow();
            }, icon, 96f, Theme.FontSmall);
            UIKit.EqualWidth(button);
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
                "sparkle", 104f, 32, "Antrenman · önce vitrin camı, sonra yer");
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
