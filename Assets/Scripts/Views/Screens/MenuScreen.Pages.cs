using System;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>Ana menünün alt sayfaları: Başarımlar, Esnaf Defteri, Nasıl Oynanır, Ayarlar (ve test sürümünde geliştirici tuşları).</summary>
    public sealed partial class MenuScreen
    {
        /// <summary>Nasıl Oynanır kartları: ikon, başlık, metin.</summary>
        private static readonly string[][] HowToCards =
        {
            new[]
            {
                "sun", "Gün döngüsü",
                "Sabah dükkân kapalıdır: vitrini düzenle, toptancıdan saat al, haritada işlerini gör. Hazır olunca " +
                "DÜKKÂNI AÇ. Müşteriler tek tek gelir; gün bitince akşam fişini oku ve YENİ GÜNE BAŞLA.",
            },
            new[]
            {
                "chat", "Pazarlık",
                "Satıcıdan ucuza al, alıcıya kârla sat. Alttaki çubukla fiyatını seç, TEKLİF VER'e bas. Her müşterinin " +
                "sabrı var (yeşil noktalar); fiyatından çok uzak teklif onu kızdırır, sabrı biten müşteri kızıp gider.",
            },
            new[]
            {
                "cabinet", "Vitrin ve etiketler",
                "Aldığın saatler vitrin dolabına girer. Tezgâhın camına dokun, her saatin etiket fiyatını eksi / artı " +
                "düğmeleriyle ayarla. Alıcılar etikete göre teklif verir; aradığını vitrinde bulamayan müşteri eli boş döner.",
            },
            new[]
            {
                "wrench", "Bakım ve atölye",
                "Kirli, çizik, kayışı eski ya da bozuk saatler ucuza gelir. Vitrinde saate dokunup BAKIM'a bas, mini " +
                "oyunu oyna: saatin değeri artar. Malzemeyi toptancının ATÖLYE rafından al; bakım yaptıkça yeni aletler açılır.",
            },
            new[]
            {
                "search", "Sahte saatler",
                "Pahalı markaların taklitleri de gelir. Tezgâhta İNCELE ile kadran yazısına büyüteçle bak, arka kapağı aç, " +
                "seri numarasını sorgula. Emin olunca SAHTE! de: haklıysan itibar kazanırsın, yanılırsan kaybedersin.",
            },
            new[]
            {
                "map", "Harita ve semtler",
                "Harita sekmesinde toptancı, mobilyacı, reklam ajansı ve güvenlik var; ayda bir fuar, ayın ilk ve son " +
                "pazarı bit pazarı kurulur. Paran ve itibarın yettikçe Kapalıçarşı'dan Nişantaşı'na yeni dükkânlar aç.",
            },
            new[]
            {
                "phone", "Telefon",
                "Saatgram'da saatini paylaş, takipçi kazan. Zaman Bank'ta kredi, vadeli hesap ve saat sigortası var. " +
                "Canlı Mezat'ta saat al ya da sat; Sarı Site'den dükkân kirala, eleman tut.",
            },
            new[]
            {
                "star", "İtibar",
                "Adil fiyata alıp sattıkça itibarın artar; kızıp giden müşteri, vitrinde yakalanan sahte ve pis dükkân " +
                "düşürür. Yüksek itibar daha çok müşteri getirir ve yeni semtlerin kilidini açar.",
            },
        };

        // ------------------------------------------------------------------
        //  Başarımlar
        // ------------------------------------------------------------------

        private void BuildAchievements(ScreenHost host)
        {
            var list = PageList(host, 18f);
            SubPageTop(host);
            AchievementCards.Build(list, Ui, (parent, padding, spacing) => UIKit.MakeCard(parent, null, padding, spacing));
        }

        // ------------------------------------------------------------------
        //  Esnaf Defteri (istatistikler)
        // ------------------------------------------------------------------

        private void BuildStats(ScreenHost host)
        {
            var s = Game.State;
            var st = s.stats;
            var list = PageList(host, 18f);
            SubPageTop(host);
            HeaderCard(list, "book", "Esnaf Defteri", "Dükkânının ilk günden bugüne hesabı.");

            Section(list, "Genel");
            var grid = new StatGrid(list);
            grid.Add("calendar", null, s.day.ToString(), "gün");
            grid.Add("shop", Theme.TextSoft, s.shops.Count.ToString(), s.shops.Count == 1 ? "dükkân" : "dükkân ve şube");
            grid.Add("star", null, s.reputation.ToString(), "itibar");
            grid.Add("coin", null, Money.Format(s.money), "kasa", s.money < 0 ? Theme.NegativeText : (Color?)null);
            grid.Add("camera", Theme.TextSoft, s.followers.ToString(), "Saatgram takipçisi");
            grid.Add("museum", Theme.TextSoft, s.collection.Count.ToString(), "koleksiyondaki saat");
            grid.End();

            Section(list, "Alım satım");
            grid = new StatGrid(list);
            grid.Add("people", Theme.TextSoft, st.customersServed.ToString(), "ağırlanan müşteri");
            grid.Add("tag", Theme.TextSoft, st.watchesSold.ToString(), "satılan saat");
            grid.Add("box", Theme.TextSoft, st.watchesBought.ToString(), "alınan saat");
            grid.Add("star", Theme.GoldLight, Money.Format(st.bestSale), "en pahalı satış");
            grid.Add("coin", null, Money.Format(st.totalRevenue), "toplam ciro");
            grid.Add("coin", null, Money.FormatSigned(st.totalProfit), "satışlardan kâr", Theme.SignColor(st.totalProfit));
            grid.Add("swap", Theme.TextSoft, st.trades.ToString(), "takas");
            grid.Add("box", Theme.GoldLight, st.fullSetsSold.ToString(), "tam takım satış");
            grid.Add("doc", Theme.TextSoft, st.ordersDelivered.ToString(), "koleksiyoner siparişi");
            grid.Add("truck", Theme.TextSoft, st.dealerOrders.ToString(), "bayi siparişi");
            grid.Add("chat", Theme.TextSoft, st.regularsServed.ToString(), "tanıdık müşteriyle anlaşma");
            grid.End();

            Section(list, "Atölye");
            grid = new StatGrid(list);
            for (int i = 0; i < Repairs.All.Count && i < st.repairsDone.Length; i++)
                grid.Add(Repairs.All[i].Icon, Theme.TextSoft, st.repairsDone[i].ToString(), LowerTr(Repairs.All[i].Name));
            grid.Add("sparkle", Theme.GoldLight, st.perfectRepairs.ToString(), "kusursuz bakım");
            grid.Add("gift", Theme.TextSoft, st.giftWraps.ToString(), "hediye paketi");
            grid.Add("wrench", Theme.TextSoft, s.tools.Count.ToString(), "atölye aleti");
            grid.End();

            Section(list, "Güvenlik");
            grid = new StatGrid(list);
            grid.Add("search", Theme.PositiveText, st.fakesCaught.ToString(), "yakalanan sahteci");
            grid.Add("warning", Theme.NegativeText, st.fakesBought.ToString(), "fark etmeden alınan taklit");
            grid.Add("shield", Theme.PositiveText, st.thievesCaught.ToString(), "yakalanan hırsız");
            grid.Add("mask", Theme.NegativeText, st.robberies.ToString(), "soygun");
            grid.Add("key", Theme.TextSoft, st.policeTurnIns.ToString(), "polise teslim edilen saat");
            grid.End();

            Section(list, "Hatıralar");
            grid = new StatGrid(list);
            grid.Add("camera", Theme.TextSoft, st.celebrityPhotos.ToString(), "ünlüyle fotoğraf");
            grid.Add("sparkle", Theme.GoldLight, st.gemsFound.ToString(), "bit pazarı hazinesi");
            grid.Add("trophy", Theme.GoldLight, s.trophies.Count.ToString(), "yarışma kupası");
            grid.Add("star", Theme.GoldLight, s.examsPassed.ToString(), "3 yıldızlı usta sınavı");
            grid.Add("museum", Theme.TextSoft, st.collected.ToString(), "koleksiyona konan saat");
            grid.Add("trophy", null, s.achievements.Count + " / " + Achievements.All.Count, "rozet");
            grid.End();
        }

        /// <summary>İkişer ikişer dizilen istatistik kutucukları.</summary>
        private sealed class StatGrid
        {
            private readonly Transform _list;
            private RectTransform _row;

            public StatGrid(Transform list)
            {
                _list = list;
            }

            public void Add(string icon, Color? iconColor, string value, string caption, Color? valueColor = null)
            {
                if (_row == null || _row.childCount >= 2) _row = UIKit.MakeRow(_list, 16f, true);
                var tile = UIKit.MakeTile(_row, icon, iconColor, value, caption, 118f, 36, valueColor);
                UIKit.EqualWidth(tile);
            }

            /// <summary>Son satırda tek kutu kaldıysa yanına boşluk koyar (yarım genişlikte kalsın).</summary>
            public void End()
            {
                if (_row == null || _row.childCount != 1) return;
                var spacer = UIKit.MakeSpacer(_row);
                UIKit.EqualWidth(spacer);
            }
        }

        // ------------------------------------------------------------------
        //  Nasıl Oynanır
        // ------------------------------------------------------------------

        private void BuildHowTo(ScreenHost host)
        {
            var list = PageList(host, 18f);
            SubPageTop(host);
            HeaderCard(list, "question", "Nasıl Oynanır", "Mahalledeki küçük dükkândan Nişantaşı'na: " + HowToCards.Length +
                                                       " kısa derste saatçiliğin temeli.");
            for (int i = 0; i < HowToCards.Length; i++)
            {
                var card = Card(list);
                var row = UIKit.MakeRow(card, 22f);
                row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperLeft;
                var badge = UIKit.MakeCircle(row, Theme.Gold, "Badge");
                UIKit.FixedSize(badge.gameObject, 84f, 84f);
                var ic = UIKit.MakeIcon(badge.transform, HowToCards[i][0], 50f, Theme.OnGold);
                UIKit.Place(ic.rectTransform, 50f, 50f);
                var col = UIKit.MakeColumn(row, 6f, 1f);
                UIKit.MakeBold(col, (i + 1) + ". " + HowToCards[i][1], 34, Theme.TextWarm);
                var text = UIKit.MakeLabel(col, HowToCards[i][2], 27, Theme.TextSoft);
                text.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
            var tip = UIKit.MakeLabel(list, "Ayrıntılar oyunun içinde: düğmelerin altındaki küçük yazıları ve müşterilerin " +
                                            "söylediklerini oku. Takıldığında menüdeki esnaf sözünün altında da bir ipucu var.",
                Theme.FontSmall, Theme.TextMuted, TextAnchor.MiddleCenter);
            tip.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.MakeButton(list, "HAYDİ DÜKKÂNA!", ButtonStyle.Gold, () => Ui.GoTo(GameUI.Place.Shop), "play", 140f, 46);
        }

        // ------------------------------------------------------------------
        //  Ayarlar
        // ------------------------------------------------------------------

        private void BuildSettings(ScreenHost host)
        {
            var s = Game.State;
            var list = PageList(host, 18f);
            SubPageTop(host);
            HeaderCard(list, "gear", "Ayarlar", "Bu cihazda saklanır; yeni oyun başlatınca da kalır.");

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

            Section(list, "Hakkında");
            var about = UIKit.MakePaper(list, 32, 10f);
            UIKit.MakeBold(about, GameInfo.Title + " · sürüm " + Application.version, 32, Theme.Ink);
            AboutLine(about, GameInfo.Tagline + ".");
            AboutLine(about, "Müzik ve sesler oyunun içinde kodla üretilir; hiçbir ses dosyası yoktur.");
            AboutLine(about, "Oyundaki markalar ve modeller gerçek markalara gönderme yapan oyun içi isimlerdir.");
            AboutLine(about, "Oyun her adımda kendiliğinden kaydedilir: kapatıp açınca kaldığın yerden devam edersin.");

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            BuildDeveloper(list);
#endif
        }

        private static void AboutLine(Transform paper, string text)
        {
            var t = UIKit.MakeLabel(paper, text, 26, Theme.InkMuted);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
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

        /// <summary>Türkçe küçük harf: "Kayış Değişimi" -> "kayış değişimi" (I -> ı, İ -> i).</summary>
        private static string LowerTr(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            return text.Replace('I', 'ı').Replace('İ', 'i').ToLowerInvariant();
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
