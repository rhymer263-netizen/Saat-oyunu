using System;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Sürprizler: alışverişe gelmemiş deli müşteri, elektrik kesikken fener ışığındaki dükkân ve
    /// dükkân kapandıktan sonra kapıyı çalan gölge.
    /// </summary>
    public sealed partial class ShopScreen
    {
        // ------------------------------------------------------------------
        //  Deli müşteri
        // ------------------------------------------------------------------

        private static Expression Face(string mood)
        {
            switch (mood)
            {
                case "bigsmile": return Expression.BigSmile;
                case "neutral": return Expression.Neutral;
                case "annoyed": return Expression.Annoyed;
                case "angry": return Expression.Angry;
                default: return Expression.Happy;
            }
        }

        /// <summary>İsminin altındaki kısa tanım: deli müşterininki kendi unvanıdır.</summary>
        private static string SubtitleOf(Negotiation n) => n.IsVisit ? n.Odd.Title : n.Customer.Subtitle;

        /// <summary>Bir şey sorup gidecek müşteri: iki cevap düğmesi, pazarlık yok.</summary>
        private void BuildVisit(ScreenHost host, Negotiation n)
        {
            var g = Game;
            RectTransform back, front;
            Scene(host, out back, out front, n);
            PlaceCustomer(back, n.Customer, Face(n.Odd.Mood));
            IdentityTags(back, n, 698f);
            SpeechBubble(back, n.Customer.Name, n.Line, 0, null, SubtitleOf(n));
            WatchOnCounter(front, null);
            DistrictChips(host, n);

            var panel = UIKit.MakeBottomPanel(host.Root, 0f, 420f, 36, 18);
            var title = UIKit.MakeRow(panel, 16f);
            UIKit.MakeIcon(title, "chat", 60f, Theme.GoldLight);
            var col = UIKit.MakeColumn(title, 0f);
            var t = UIKit.MakeLabel(col, "Bu alışverişe gelmemiş", Theme.FontTitle, Theme.TextWarm, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.AddShadow(t);
            UIKit.MakeLabel(col, "Cevabını ver, yoluna gitsin.", 28, Theme.TextMuted);
            var buttons = UIKit.MakeRow(panel, 16f, true);
            for (int i = 0; i < n.Odd.Replies.Length; i++)
            {
                int reply = i;
                string label = n.Odd.Replies[i].Label;
                var b = UIKit.MakeButton(buttons, label, i == 0 ? ButtonStyle.Green : ButtonStyle.Gold, Act(() => g.AnswerVisitor(reply)), null, 130f,
                    label.Length > 14 ? 32 : 38);
                UIKit.SetLayout(b.gameObject, preferredWidth: 0f, flexibleWidth: 1f);
            }
        }

        // ------------------------------------------------------------------
        //  Elektrik kesintisi: dükkân fener ışığında
        // ------------------------------------------------------------------

        private const float LanternX = -418f;

        /// <summary>Duvarı ve eşyaları karartır (müşteri ve balon bunun önünde kalır).</summary>
        private void DarkRoom(RectTransform root)
        {
            Lantern.Create(root, new Vector2(LanternX + 130f, CounterTop + 210f), 860f, 0.93f, false, 0.2f, true);
        }

        /// <summary>Tezgâhı karartır ve üstüne feneri koyar.</summary>
        private void DarkCounter(RectTransform root)
        {
            var clip = UIKit.MakeRect("DarkCounter", root);
            UIKit.PlaceBottom(clip, 0f, PanelHeight - 40f, 1080f, CounterTop - PanelHeight + 40f);
            clip.anchorMin = new Vector2(0f, 0f);
            clip.anchorMax = new Vector2(1f, 0f);
            clip.sizeDelta = new Vector2(0f, clip.sizeDelta.y);
            clip.gameObject.AddComponent<RectMask2D>();
            Lantern.Create(clip, new Vector2(LanternX + 200f, clip.sizeDelta.y / 2f), 760f, 0.88f, false, 0.12f);
        }

        private static void LanternOnCounter(RectTransform front)
        {
            var clip = UIKit.MakeRect("LanternGlow", front);
            UIKit.PlaceBottom(clip, 0f, -110f, 1080f, 440f);
            clip.gameObject.AddComponent<RectMask2D>();
            var glow = UIKit.MakeArt(clip, "UI/glow", "Glow");
            glow.color = new Color(1f, 0.74f, 0.36f, 0.55f);
            glow.raycastTarget = false;
            UIKit.PlaceBottom(glow.rectTransform, LanternX, 220f, 420f, 420f, new Vector2(0.5f, 0.5f));
            var lantern = UIKit.MakeArt(front, "Shop/lantern", "LanternArt");
            lantern.raycastTarget = false;
            UIKit.PlaceBottom(lantern.rectTransform, LanternX, -46f, 160f, 264f);
        }

        // ------------------------------------------------------------------
        //  Gece kapı çalıyor
        // ------------------------------------------------------------------

        private MiniKnock _knock;
        private KnockState _knockState;

        /// <summary>Kapıdakiyle iş sürüyor mu ya da sonucu ekranda mı? (Kayıttan bitmiş hâliyle dönerse doğrudan fiş gösterilir.)</summary>
        private bool AtTheDoor
        {
            get
            {
                var k = Game.TonightKnock;
                return k != null && (Game.KnockPending || _knock != null && _knockState == k);
            }
        }

        private string KnockKey
        {
            get
            {
                var k = Game.TonightKnock;
                return k == null ? "" : k.stage + "/" + k.asked + "/" + k.price + "/" + (k.haggled ? 1 : 0) + "/" + (AtTheDoor ? 1 : 0);
            }
        }

        private void BuildKnock(ScreenHost host)
        {
            var g = Game;
            var k = g.TonightKnock;
            if (_knock == null || _knockState != k)
            {
                _knockState = k;
                _knock = new MiniKnock(k, g.TodayWeather, g.SecurityLevel > 0, g.State.seed + k.day);
            }
            _knock.Update();
            _knock.Top = host.MiniRowBottom / 1.059f + 24f;

            float panelHeight = k.Stage == KnockStage.Waiting ? 540f : 440f;
            var wall = UIKit.MakeImage(host.Root, null, Theme.Hex(0x1A1216), "Night");
            UIKit.Stretch(wall.rectTransform);
            var area = UIKit.MakeRect("Door", host.Root);
            UIKit.Stretch(area, 0f, 0f, 0f, panelHeight - 24f);
            MiniHost.Create(area, _knock, MiniPlay.AreaWidth, 760f, 1900f, false);

            MiniChip(host, false, "moon", "Gece 23.50", Theme.Gold);
            MiniChip(host, true, "lock", "Dükkân kapalı", Theme.TextSoft);

            var panel = UIKit.MakeBottomPanel(host.Root, 0f, panelHeight, 34, 14);
            switch (k.Stage)
            {
                case KnockStage.Waiting:
                    KnockWaiting(panel, k);
                    break;
                case KnockStage.Offer:
                    KnockOffer(panel, k);
                    break;
                default:
                    KnockDone(panel, k);
                    break;
            }
        }

        private static void KnockTitle(RectTransform panel, string icon, string title, string sub, Color? color = null)
        {
            var row = UIKit.MakeRow(panel, 16f);
            UIKit.MakeIcon(row, icon, 62f, color ?? Theme.GoldLight);
            var col = UIKit.MakeColumn(row, 0f);
            var t = UIKit.MakeLabel(col, title, 44, color ?? Theme.TextWarm, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.AddShadow(t);
            if (!string.IsNullOrEmpty(sub)) UIKit.MakeLabel(col, sub, 27, Theme.TextSoft).horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        private void KnockWaiting(RectTransform panel, KnockState k)
        {
            var g = Game;
            KnockTitle(panel, "moon", "Gece kapı çalıyor", "Yüzünü göremiyorsun: sesi, gölgesi ve elindeki saat var.");
            foreach (string sign in NightKnocks.SignTexts(k)) UIKit.MakeWarning(panel, sign, Theme.Warning, "search");

            if (k.asked == 2) KnockLoupe(panel, k);
            else if (k.asked == 0)
            {
                var ask = UIKit.MakeRow(panel, 16f, true);
                var who = UIKit.MakeButton(ask, "\"KİMSİN?\"", ButtonStyle.Dark, Act(() => g.AskKnock(1)), "chat", 100f, 32, "tek soru hakkın var");
                UIKit.SetLayout(who.gameObject, preferredWidth: 0f, flexibleWidth: 1f);
                var show = UIKit.MakeButton(ask, "\"SAATİ GÖSTER\"", ButtonStyle.Dark, Act(() => g.AskKnock(2)), "watch", 100f, 30, "cama tutsun, bak");
                UIKit.SetLayout(show.gameObject, preferredWidth: 0f, flexibleWidth: 1f);
            }
            else UIKit.MakeWarning(panel, "Sorunu sordun, sabırsızlanıyor. Karar senin.", Theme.TextSoft, "info");

            var buttons = UIKit.MakeRow(panel, 16f, true);
            var no = UIKit.MakeButton(buttons, "AÇMA", ButtonStyle.Red, Act(g.IgnoreKnock), "x", 124f, 40, "yatmaya git");
            UIKit.SetLayout(no.gameObject, preferredWidth: 0f, flexibleWidth: 1f);
            var yes = UIKit.MakeButton(buttons, "KAPIYI AÇ", ButtonStyle.Gold, Act(g.OpenKnock), "key", 124f, 44, "ya fırsat ya bela");
            UIKit.SetLayout(yes.gameObject, preferredWidth: 0f, flexibleWidth: 1.4f);
        }

        /// <summary>Cama tutulan saat: kadranında ne yazıyor, saniyesi nasıl yürüyor.</summary>
        private static void KnockLoupe(RectTransform panel, KnockState k)
        {
            var row = UIKit.MakeRow(panel, 18f);
            var dial = UIKit.MakeCircle(row, Theme.Hex(0xE9E2CF), "Dial");
            UIKit.FixedSize(dial.gameObject, 100f, 100f);
            for (int i = 0; i < 12; i++)
            {
                var tick = UIKit.MakePanel(dial.transform, Theme.Hex(0x3A3026), 2f, "Tick");
                tick.rectTransform.sizeDelta = new Vector2(4f, i % 3 == 0 ? 12f : 7f);
                tick.rectTransform.anchoredPosition = (Vector2)(Quaternion.Euler(0f, 0f, -i * 30f) * new Vector2(0f, 40f));
                tick.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -i * 30f);
            }
            var hand = UIKit.MakePanel(dial.transform, Theme.Hex(0xD9503F), 2f, "Second").rectTransform;
            hand.pivot = new Vector2(0.5f, 0.15f);
            hand.sizeDelta = new Vector2(5f, 46f);
            hand.anchoredPosition = Vector2.zero;
            bool sweep = Fakes.Sweeps(k.watch);
            hand.gameObject.AddComponent<FrameTicker>().Tick = () =>
            {
                float s = Time.unscaledTime;
                hand.localRotation = Quaternion.Euler(0f, 0f, -(sweep ? s : Mathf.Floor(s)) * 6f);
            };
            var col = UIKit.MakeColumn(row, 2f);
            UIKit.MakeLabel(col, "Kadranında yazan:", 26, Theme.TextSoft);
            UIKit.MakeBold(col, Fakes.DialText(k.watch), 40, Theme.Text);
            UIKit.MakeLabel(col, k.watch.Model.FullName + " diyor. Aslının makinesi: " + Fakes.MovementName(k.watch.Model), 24, Theme.TextSoft).horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        private static RectTransform KnockWatch(RectTransform row, WatchModel model, int defects, float width)
        {
            var holder = UIKit.MakeRect("Watch", row);
            UIKit.SetLayout(holder.gameObject, minWidth: width, preferredWidth: width, minHeight: width * WatchIcon.Aspect, preferredHeight: width * WatchIcon.Aspect);
            UIKit.Stretch(WatchIcon.Create(holder, model, width, defects));
            return holder;
        }

        private void KnockOffer(RectTransform panel, KnockState k)
        {
            var g = Game;
            var w = k.watch;
            var row = UIKit.MakeRow(panel, 22f);
            KnockWatch(row, w.Model, w.defects, 128f);
            var col = UIKit.MakeColumn(row, 4f);
            UIKit.MakeLabel(col, k.name + " satıyor:", 26, Theme.TextSoft);
            UIKit.MakeBold(col, w.Model.FullName, 38, Theme.Text).horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.MakeLabel(col, Catalog.ConditionName(w.Condition) + (w.box ? w.papers ? " · kutulu, belgeli" : " · kutulu" : "") + " · gerçekse piyasası " +
                                 Money.Format(w.MarketValue), 27, Theme.TextSoft).horizontalOverflow = HorizontalWrapMode.Wrap;
            var price = UIKit.MakeBold(col, "İstediği: " + Money.Format(k.price), 38, Theme.GoldLight);
            UIKit.AddShadow(price);
            if (g.State.money < k.price) UIKit.MakeWarning(panel, "Kasanda bu kadar para yok.", Theme.NegativeText, "coin");

            var buttons = UIKit.MakeRow(panel, 14f, true);
            var no = UIKit.MakeButton(buttons, "İSTEMEM", ButtonStyle.Red, Act(g.DeclineKnock), "x", 124f, 32, "güle güle");
            UIKit.SetLayout(no.gameObject, preferredWidth: 0f, flexibleWidth: 1f);
            if (!k.haggled)
            {
                var less = UIKit.MakeButton(buttons, "PAZARLIK ET", ButtonStyle.Dark, Act(g.HaggleKnock), "chat", 124f, 30, Money.Format(ShopGame.HagglePrice(k)) + " de");
                UIKit.SetLayout(less.gameObject, preferredWidth: 0f, flexibleWidth: 1.25f);
            }
            var buy = UIKit.MakeButton(buttons, "AL", ButtonStyle.Green, Act(g.BuyKnock), "check", 124f, 42, Money.Format(k.price));
            UIKit.SetLayout(buy.gameObject, preferredWidth: 0f, flexibleWidth: 1.1f);
            UIKit.SetInteractable(buy, g.State.money >= k.price);
        }

        private void KnockDone(RectTransform panel, KnockState k)
        {
            string title, icon;
            var color = Theme.TextWarm;
            switch (k.End)
            {
                case KnockEnd.Bought:
                    title = "SAAT SENİN";
                    icon = "check";
                    color = Theme.PositiveText;
                    break;
                case KnockEnd.Robbed:
                    title = "HIRSIZMIŞ!";
                    icon = "mask";
                    color = Theme.NegativeText;
                    break;
                case KnockEnd.Saved:
                    title = "HIRSIZ KAÇTI!";
                    icon = "shield";
                    color = Theme.PositiveText;
                    break;
                case KnockEnd.Friendly:
                    title = k.Kind == KnockKind.Riza ? "RIZA'YMIŞ" : "İYİ BİR KOMŞU";
                    icon = "heart";
                    color = Theme.PositiveText;
                    break;
                case KnockEnd.Ignored:
                    title = "KAPIYI AÇMADIN";
                    icon = "lock";
                    break;
                case KnockEnd.WalkedOff:
                    title = "KIRILDI, GİTTİ";
                    icon = "x";
                    break;
                default:
                    title = "GECE SESSİZ";
                    icon = "moon";
                    break;
            }
            KnockTitle(panel, icon, title, null, color);
            var lost = string.IsNullOrEmpty(k.lostModel) ? null : Catalog.Get(k.lostModel);
            bool got = k.End == KnockEnd.Bought || k.Kind == KnockKind.Finder && k.End == KnockEnd.Friendly;
            var model = lost ?? (got ? k.watch.Model : null);
            var row = UIKit.MakeRow(panel, 22f);
            if (model != null) KnockWatch(row, model, 0, 116f);
            var text = UIKit.MakeLabel(row, k.result, 32, Theme.TextSoft, TextAnchor.MiddleLeft, FontStyle.Bold);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.SetLayout(text.gameObject, flexibleWidth: 1f, minHeight: 120f);
            UIKit.MakeButton(panel, "HESABI KAPAT", ButtonStyle.Gold, () =>
            {
                _knock = null;
                _knockState = null;
                Ui.RefreshNow();
            }, "moon", 116f, 42, "gün sonu fişine geç");
        }
    }
}
