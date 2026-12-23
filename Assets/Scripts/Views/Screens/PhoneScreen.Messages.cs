using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Saatgram mesajları: paylaştığın saate talip olanlar ve senin yazdığın satıcılar. Pazarlık yazışarak yapılır; karşı
    /// taraf cevabını "yazıyor…" ile bekletir, istersen kadranın yakın fotoğrafını ve seri numarasını yollar.
    /// </summary>
    public sealed partial class PhoneScreen
    {
        private const float TypingSeconds = 1.05f;
        private const float BubbleMaxWidth = 610f;

        private bool _inbox;          // mesaj kutusu açık
        private int _chatId;          // açık konuşma (0: yok)
        private int _chatShown;       // ekranda görünen mesaj sayısı
        private float _typingUntil;   // karşı taraf bu ana kadar yazıyor
        private bool _chatMoved;      // yeni mesaj geldi: liste sona kaysın
        private ActionResult? _chatResult; // yazışma bitince gösterilecek bildirim

        private string ChatKey => _inbox + ":" + _chatId;

        /// <summary>Dışarıdan (dükkândaki hatırlatma) mesajlara geç.</summary>
        public void OpenMessages()
        {
            Open(App.Social);
            _inbox = true;
            Ui.RefreshNow();
        }

        private void CloseChat()
        {
            FlushChat();
            _chatId = 0;
            _inbox = false;
        }

        /// <summary>Başlıktaki geri oku: konuşmadan kutuya, kutudan akışa.</summary>
        private bool ChatBack()
        {
            if (_chatId != 0)
            {
                FlushChat();
                _chatId = 0;
                _inbox = true;
            }
            else if (_inbox) _inbox = false;
            else return false;
            Ui.RefreshNow();
            return true;
        }

        private void OpenChat(SocialDeal d)
        {
            FlushChat();
            _chatId = d.id;
            _chatShown = d.messages.Count;
            _typingUntil = 0f;
            _chatMoved = true;
            Game.MarkSocialSeen(d);
            Ui.RefreshNow();
        }

        private void FlushChat()
        {
            if (_chatResult.HasValue) Ui.Report(_chatResult.Value);
            _chatResult = null;
        }

        /// <summary>Bir mesaj yolla: seninki hemen görünür, cevap biraz sonra gelir. Bildirim cevaptan sonra çıkar.</summary>
        private void Chat(System.Func<ActionResult> action)
        {
            var result = action();
            if (!result.Ok) Ui.Report(result);
            else if (!string.IsNullOrEmpty(result.Message)) _chatResult = result;
            Ui.RefreshNow();
        }

        // ------------------------------------------------------------------
        //  Akıştaki giriş ve satılık gönderi
        // ------------------------------------------------------------------

        /// <summary>Akışın tepesindeki "Mesajlar" satırı.</summary>
        private void MessagesRow(RectTransform list)
        {
            var g = Game;
            int unread = g.SocialUnread;
            var inbox = g.SocialInbox;
            var card = UIKit.MakePanel(list, unread > 0 ? Theme.WithAlpha(AppColors[(int)App.Social], 0.9f) : CardDark, 30f, "Messages");
            var h = UIKit.HStack(card.gameObject, 18f, 0, TextAnchor.MiddleLeft);
            h.padding = new RectOffset(24, 24, 18, 18);
            UIKit.MakeIcon(card.transform, "chat", 56f, Theme.Text);
            var col = UIKit.MakeColumn(card.transform, 2f);
            UIKit.MakeBold(col, "Mesajlar", 32, Theme.Text);
            var last = inbox.Count > 0 ? inbox[0] : null;
            UIKit.MakeLabel(col, last == null ? "Paylaştığın saate talip çıkarsa buradan yazar." : "@" + last.who + ": " + Snippet(last), 24, unread > 0 ? Theme.Text : Theme.TextMuted);
            if (unread > 0) UIKit.MakeTag(card.transform, unread + " YENİ", Live, Theme.Text, 24, 46f);
            card.raycastTarget = true;
            UIKit.AddButton(card, () =>
            {
                _inbox = true;
                Ui.RefreshNow();
            });
        }

        private static string Snippet(SocialDeal d)
        {
            var m = d.Last;
            string text = m == null ? "" : (m.mine ? "Sen: " : "") + m.text;
            return text.Length > 44 ? text.Substring(0, 42) + "…" : text;
        }

        /// <summary>Akıştaki satılık gönderi: fotoğrafa ve yazıya bak, beğendiysen mesaj at.</summary>
        private void ListingPost(RectTransform list)
        {
            var g = Game;
            var d = g.SocialListing;
            if (d == null || d.Model == null) return;
            var body = PostCard(list, new PostView
            {
                Author = d.who,
                When = Ago(g.State.day - d.day),
                Caption = d.caption,
                Likes = 12 + d.look % 70 + " beğeni",
                Scene = PostScenes.IsValid(d.scene) ? (PostScene)d.scene : PostScene.Vitrin,
                Model = d.Model,
                Defects = SocialTrade.PhotoDefects(d),
                Look = d.look,
                Sale = true,
            }, PostPhotoHeight);
            if (body == null) return;
            var b = UIKit.MakeButton(body, "MESAJ AT", ButtonStyle.Gold, () =>
            {
                var r = g.MessageSeller(d.id);
                if (!r.Ok)
                {
                    Ui.Report(r);
                    return;
                }
                FlushChat();
                _chatId = d.id;
                _chatShown = 1; // senin mesajın; cevap birazdan
                _typingUntil = 0f;
                Ui.RefreshNow();
            }, "chat", 104f, 36, d.day == g.State.day ? "yarın kalkabilir" : "bugün son gün");
            UIKit.SetInteractable(b, g.Phase != DayPhase.Evening);
        }

        // ------------------------------------------------------------------
        //  Mesaj kutusu
        // ------------------------------------------------------------------

        private void BuildInbox(ScreenHost host, RectTransform area)
        {
            var g = Game;
            var list = host.MakeScrollIn(area, 26f, 40f, 16f, 26);
            var inbox = g.SocialInbox;
            if (inbox.Count == 0)
            {
                var note = Card(list);
                UIKit.MakeWarning(note, "Henüz mesaj yok. Bir saat paylaşınca birkaç gün içinde talip çıkabilir. Akışta SATILIK bir saat görürsen sen de yazabilirsin.", Theme.TextSoft, "chat");
                return;
            }
            foreach (var d in inbox)
            {
                var deal = d;
                var card = UIKit.MakePanel(list, d.seen ? CardDark : Theme.Hex(0x3A2A48), 30f, "Thread");
                var h = UIKit.HStack(card.gameObject, 18f, 0, TextAnchor.MiddleLeft);
                h.padding = new RectOffset(20, 20, 16, 16);
                LetterAvatar(card.transform, d, 84f);
                var col = UIKit.MakeColumn(card.transform, 4f);
                var top = UIKit.MakeRow(col, 10f);
                UIKit.MakeBold(top, "@" + d.who, 30, Theme.Text);
                StatusTag(top, d);
                UIKit.MakeLabel(col, Snippet(d), 25, d.seen ? Theme.TextMuted : Theme.Text, TextAnchor.MiddleLeft, d.seen ? FontStyle.Normal : FontStyle.Bold);
                UIKit.MakeLabel(col, d.Model.FullName, 22, Theme.TextDim);
                var frame = UIKit.MakePanel(card.transform, Theme.Hex(0x3A2230), 18f, "Watch");
                UIKit.FixedSize(frame.gameObject, 96f, 124f);
                UIKit.Place(WatchIcon.Create(frame.transform, d.Model, 80f), 80f, 80f * WatchIcon.Aspect);
                card.raycastTarget = true;
                UIKit.AddButton(card, () => OpenChat(deal));
            }
        }

        private static void StatusTag(Transform row, SocialDeal d)
        {
            switch (d.Status)
            {
                case SocialDealStatus.Open:
                    UIKit.MakeTag(row, d.IsBuy ? "ALIYORSUN" : "ALICI", d.IsBuy ? Theme.Info : Theme.Positive, Theme.Text, 18, 34f);
                    break;
                case SocialDealStatus.Shipping:
                    UIKit.MakeTag(row, "KURYEDE", Theme.Warning, Theme.Text, 18, 34f, "truck");
                    break;
                case SocialDealStatus.Done:
                    UIKit.MakeTag(row, d.IsBuy ? "ALINDI" : "SATILDI", Theme.WithAlpha(Theme.Positive, 0.3f), Theme.PositiveText, 18, 34f, "check");
                    break;
                default:
                    UIKit.MakeTag(row, "BİTTİ", Theme.Shade, Theme.TextMuted, 18, 34f);
                    break;
            }
        }

        private static void LetterAvatar(Transform row, SocialDeal d, float size)
        {
            var av = UIKit.MakeCircle(row, AvatarColors[(d.look & 0x7fffffff) % AvatarColors.Length], "Avatar");
            UIKit.FixedSize(av.gameObject, size, size);
            var letter = UIKit.MakeBold(av.transform, UIKit.UpperTr(d.who.Substring(0, 1)), Mathf.RoundToInt(size * 0.46f), Theme.Text, TextAnchor.MiddleCenter);
            UIKit.Stretch(letter.rectTransform);
        }

        // ------------------------------------------------------------------
        //  Konuşma
        // ------------------------------------------------------------------

        private void BuildChat(ScreenHost host, RectTransform area, SocialDeal d)
        {
            var g = Game;
            bool typing = Reveal(d);

            // Üstte konuşulan saat
            const float topHeight = 150f;
            var top = UIKit.MakeImage(area, null, CardDark, "Topic");
            UIKit.DockTop(top.rectTransform, topHeight);
            var h = UIKit.HStack(top.gameObject, 16f, 0, TextAnchor.MiddleLeft);
            h.padding = new RectOffset(22, 22, 0, 0);
            var frame = UIKit.MakePanel(top.transform, Theme.Hex(0x3A2230), 18f, "Watch");
            UIKit.FixedSize(frame.gameObject, 92f, 122f);
            UIKit.Place(WatchIcon.Create(frame.transform, d.Model, 78f, d.IsBuy ? SocialTrade.PhotoDefects(d) : 0), 78f, 78f * WatchIcon.Aspect);
            var col = UIKit.MakeColumn(top.transform, 2f);
            UIKit.MakeBold(col, BrandText(d.Model), 22, Theme.TierColor(d.Model.Tier));
            UIKit.MakeBold(col, d.Model.Name, 30, Theme.Text);
            var watch = g.SocialWatch(d);
            string info = d.IsBuy
                ? "Satıcının dediği: " + Catalog.ConditionName((WatchCondition)d.claimed)
                : watch != null ? "Değeri " + Money.Format(g.ValueToday(watch)) + "  ·  alışın " + Money.Format(watch.purchasePrice) : "Satılan saat";
            UIKit.MakeLabel(col, info, 24, Theme.TextSoft);
            StatusTag(top.transform, d);

            // Altta ne yazacağın
            float actions = ChatActions(area, d, typing);

            var middle = UIKit.MakeRect("Messages", area);
            UIKit.Stretch(middle, 0f, 0f, topHeight, actions);
            var list = host.MakeScrollIn(middle, 22f, 22f, 14f, 24);
            int count = Mathf.Min(_chatShown, d.messages.Count);
            for (int i = 0; i < count; i++) MessageBubble(list, d, d.messages[i]);
            if (typing) TypingBubble(list, d);
        }

        /// <summary>Sırası gelen mesajları açar; karşı tarafın cevabı bekletiliyorsa true.</summary>
        private bool Reveal(SocialDeal d)
        {
            var list = d.messages;
            if (_chatShown > list.Count) _chatShown = list.Count;
            while (_chatShown < list.Count && list[_chatShown].mine)
            {
                _chatShown++;
                _chatMoved = true;
            }
            if (_chatShown >= list.Count)
            {
                _typingUntil = 0f;
                return false;
            }
            if (_typingUntil <= 0f)
            {
                _typingUntil = Time.unscaledTime + TypingSeconds;
                _chatMoved = true;
            }
            return true;
        }

        private void TypingTick()
        {
            if (_typingUntil <= 0f || Time.unscaledTime < _typingUntil) return;
            _typingUntil = 0f;
            _chatShown++;
            _chatMoved = true;
            Sfx.Play(Sfx.Kind.Click, 0.5f);
            var d = Game.FindSocialDeal(_chatId);
            if (d == null || _chatShown >= d.messages.Count) FlushChat();
            Ui.RefreshNow();
        }

        private static RectTransform BubbleRow(RectTransform list, bool mine)
        {
            var row = UIKit.MakeRow(list, 12f, false, mine ? TextAnchor.LowerRight : TextAnchor.LowerLeft);
            return row;
        }

        private static RectTransform BubblePanel(RectTransform row, bool mine)
        {
            var bubble = UIKit.MakePanel(row, mine ? AppColors[(int)App.Social] : Theme.Hex(0x35303D), 30f, "Bubble");
            var v = UIKit.VStack(bubble.gameObject, 8f, 0);
            v.padding = new RectOffset(24, 24, 16, 16);
            return bubble.rectTransform;
        }

        private static void MessageBubble(RectTransform list, SocialDeal d, SocialMessage m)
        {
            var row = BubbleRow(list, m.mine);
            if (!m.mine) LetterAvatar(row, d, 56f);
            var bubble = BubblePanel(row, m.mine);
            var label = UIKit.MakeLabel(bubble, m.text, 29, Theme.Text);
            float width = Mathf.Min(BubbleMaxWidth, label.preferredWidth + 50f);
            if (!string.IsNullOrEmpty(m.photo)) width = BubbleMaxWidth;
            UIKit.SetLayout(bubble.gameObject, minWidth: width, preferredWidth: width, flexibleWidth: 0f);
            if (m.photo == "kadran") DialPhoto(bubble, d, m.note);
            else if (m.photo == "seri") SerialCard(bubble, m.note);
            else
            {
                // Yuvarlak köşeli resmin kendi en küçük boyu tek satırlık mesajı boş gösterir; boyu yazı belirler
                label.rectTransform.sizeDelta = new Vector2(width - 48f, 0f);
                float height = Mathf.Max(66f, label.preferredHeight + 32f);
                UIKit.SetLayout(bubble.gameObject, minHeight: height, preferredHeight: height);
            }
        }

        /// <summary>Kadranın yakın fotoğrafı: marka yazısını harf harf okumak oyuncuya kalır.</summary>
        private static void DialPhoto(RectTransform bubble, SocialDeal d, string dialText)
        {
            const float height = 330f, zoom = 640f;
            var photo = UIKit.MakePanel(bubble, Theme.Hex(0x1C1418), 22f, "DialPhoto");
            photo.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            UIKit.SetLayout(photo.gameObject, minHeight: height, preferredHeight: height);
            var dial = UIKit.MakeCircle(photo.transform, Theme.Hex(d.Model.Style.DialColor), "Dial");
            UIKit.Place(dial.rectTransform, zoom, zoom, 0f, -110f);
            var c = dial.color;
            bool light = c.r * 0.299f + c.g * 0.587f + c.b * 0.114f > 0.5f;
            var ink = light ? Theme.Hex(0x1A1A1E) : Theme.Hex(0xF2EFE6);
            for (int i = -2; i <= 2; i++)
            {
                // Kadranın üst yayındaki saat çubukları
                float a = i * 30f;
                var bar = UIKit.MakePanel(dial.transform, ink, 4f, "Index");
                bar.rectTransform.sizeDelta = new Vector2(i == 0 ? 22f : 14f, 58f);
                bar.rectTransform.anchoredPosition = (Vector2)(Quaternion.Euler(0f, 0f, -a) * new Vector2(0f, zoom * 0.5f - 56f));
                bar.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -a);
            }
            var text = UIKit.MakeBold(dial.transform, dialText, dialText.Length > 9 ? 46 : 60, ink, TextAnchor.MiddleCenter);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIKit.Place(text.rectTransform, 520f, 80f, 0f, 118f);
            var sub = UIKit.MakeLabel(dial.transform, Fakes.MovementMark(d.Model), 26, Theme.WithAlpha(ink, 0.75f), TextAnchor.MiddleCenter);
            UIKit.Place(sub.rectTransform, 420f, 36f, 0f, 62f);
            var glare = UIKit.MakePanel(photo.transform, new Color(1f, 1f, 1f, 0.1f), 30f, "Glare");
            UIKit.Place(glare.rectTransform, 90f, 620f, 190f, 0f);
            glare.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -28f);
            if (!string.IsNullOrEmpty(d.Model.Brand)) UIKit.MakeLabel(bubble, "Markanın adı: " + d.Model.Brand, 23, Theme.TextSoft);
        }

        /// <summary>Seri numarasını kayıtlarda arattın: çıkan sonuç.</summary>
        private static void SerialCard(RectTransform bubble, string note)
        {
            bool bad = note != null && note.StartsWith("Kayıt bulunamadı", System.StringComparison.Ordinal);
            var card = UIKit.MakePanel(bubble, Theme.Well, 20f, "Serial");
            var h = UIKit.HStack(card.gameObject, 14f, 0, TextAnchor.MiddleLeft);
            h.padding = new RectOffset(18, 18, 14, 14);
            UIKit.MakeIcon(card.transform, bad ? "warning" : "search", 44f, bad ? Theme.NegativeText : Theme.PositiveText);
            var t = UIKit.MakeLabel(card.transform, "Kayıt sorgusu: " + note, 25, bad ? Theme.NegativeText : Theme.TextSoft);
            UIKit.SetLayout(t.gameObject, flexibleWidth: 1f);
        }

        /// <summary>"Yazıyor…": üç nokta sırayla parlar.</summary>
        private void TypingBubble(RectTransform list, SocialDeal d)
        {
            var row = BubbleRow(list, false);
            LetterAvatar(row, d, 56f);
            var bubble = UIKit.MakePanel(row, Theme.Hex(0x35303D), 30f, "Typing");
            UIKit.FixedSize(bubble.gameObject, 130f, 64f);
            var dots = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                dots[i] = UIKit.MakeCircle(bubble.transform, Theme.TextSoft, "Dot");
                UIKit.Place(dots[i].rectTransform, 16f, 16f, (i - 1) * 28f, 0f);
            }
            bubble.gameObject.AddComponent<FrameTicker>().Tick = () =>
            {
                for (int i = 0; i < 3; i++)
                {
                    float a = 0.35f + 0.65f * Mathf.Max(0f, Mathf.Sin(Time.unscaledTime * 7f - i * 0.9f));
                    dots[i].color = Theme.WithAlpha(Theme.TextSoft, a);
                }
                TypingTick();
            };
        }

        /// <summary>Alttaki seçenekler; yüksekliğini döndürür.</summary>
        private float ChatActions(RectTransform area, SocialDeal d, bool typing)
        {
            var g = Game;
            bool night = g.Phase == DayPhase.Evening;
            bool talk = d.Talking && !night;
            var prices = talk ? g.SocialPrices(d) : new List<long>();
            float height = !talk ? 120f : d.IsBuy ? 470f : 350f;

            var bar = UIKit.MakeImage(area, null, Theme.Hex(0x1F1B25), "Actions");
            bar.raycastTarget = true;
            var rt = bar.rectTransform;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(0f, height);
            rt.anchoredPosition = Vector2.zero;
            var v = UIKit.VStack(bar.gameObject, 12f, 0, TextAnchor.MiddleCenter);
            v.padding = new RectOffset(22, 22, 16, 16);

            if (!talk)
            {
                string text = typing ? "@" + d.who + " yazıyor…"
                    : d.Talking ? "Gece oldu. @" + d.who + " cevabını yarın bekliyor."
                    : d.Status == SocialDealStatus.Shipping && d.IsBuy ? "Kurye yolda: saat yarın sabah vitrininde."
                    : d.Status == SocialDealStatus.Dead ? "Bu konuşma bitti." : d.IsBuy ? "Saat geldi, vitrininde." : "Saat satıldı, kuryeyle gitti.";
                UIKit.MakeLabel(bar.transform, text, 27, Theme.TextMuted, TextAnchor.MiddleCenter);
                return height;
            }

            int id = d.id;
            if (d.IsBuy)
            {
                UIKit.MakeLabel(bar.transform, "Sor (ikiden fazlası satıcıyı sıkar)", 23, Theme.TextMuted);
                var asks = UIKit.MakeRow(bar.transform, 10f, true);
                for (int i = 0; i < SocialTrade.AskLabels.Length; i++)
                {
                    var ask = (SocialAsk)i;
                    bool asked = d.Asked(ask);
                    var b = UIKit.MakeButton(asks, SocialTrade.AskLabels[i], ButtonStyle.Dark, () => Chat(() => g.AskSeller(id, ask)), null, 82f, 23);
                    UIKit.SetLayout(b.gameObject, preferredWidth: 0f, flexibleWidth: 1f);
                    UIKit.SetInteractable(b, !asked && !typing);
                }
            }
            UIKit.MakeLabel(bar.transform, d.IsBuy ? "Fiyat öner" : "Daha fazlasını iste", 23, Theme.TextMuted);
            var row = UIKit.MakeRow(bar.transform, 10f, true);
            foreach (long price in prices)
            {
                long p = price;
                var b = UIKit.MakeButton(row, Money.Format(p), ButtonStyle.Blue, () => Chat(() => g.CounterSocial(id, p)), null, 88f, 27);
                UIKit.SetLayout(b.gameObject, preferredWidth: 0f, flexibleWidth: 1f);
                UIKit.SetInteractable(b, !typing);
            }
            var end = UIKit.MakeRow(bar.transform, 12f, true);
            var no = UIKit.MakeButton(end, "VAZGEÇ", ButtonStyle.Red, () => Chat(() => g.DeclineSocial(id)), "x", 104f, 30);
            UIKit.SetLayout(no.gameObject, preferredWidth: 0f, flexibleWidth: 1f);
            UIKit.SetInteractable(no, !typing);
            var yes = UIKit.MakeButton(end, (d.IsBuy ? "AL" : "SAT") + "  ·  " + Money.Format(d.price), ButtonStyle.Green, () => Chat(() => g.AcceptSocial(id)), "check", 104f, 36);
            UIKit.SetLayout(yes.gameObject, preferredWidth: 0f, flexibleWidth: 1.8f);
            UIKit.SetInteractable(yes, !typing && (!d.IsBuy || g.State.money >= d.price));
            return height;
        }

        /// <summary>Yeni mesajda liste en alta iner.</summary>
        private void ChatScroll(ScreenHost host)
        {
            if (_app != App.Social || _chatId == 0 || host.Scroll == null || !_chatMoved) return;
            _chatMoved = false;
            var list = host.Scroll.content;
            list.anchoredPosition = new Vector2(0f, Mathf.Max(0f, list.rect.height - host.Scroll.viewport.rect.height));
        }
    }
}
