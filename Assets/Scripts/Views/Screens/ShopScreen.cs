using System;
using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;
using Security = SaatOyunu.Core.Security;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Ana ekran: dükkânın içi. Müşteri tezgâhta, saat yastığın üstünde, fiyat kaydırma çubuğuyla pazarlık.
    /// Sabah: kapalı tabela ve gün bilgileri. Akşam: gün sonu fişi.
    ///
    /// Sahne, alt kenara göre kurulur (ölçüler 1080 genişlikteki tasarım taslağından):
    ///   0..530    alt panel (pazarlık / bilgiler)
    ///   530..790  tezgâh
    ///   790+      müşteri, balon ve tezgâhtaki saat (kısa ekranlarda orantılı küçülür)
    /// </summary>
    public sealed partial class ShopScreen : ScreenView
    {
        private static readonly string[] Tips =
        {
            "Satıcıların ilk fiyatı genelde yüksektir. Karşı teklif ver ama sabırlarına dikkat et!",
            "Tezgâhın camına dokun: vitrin dolabında etiket fiyatlarını ayarlarsın. Çok pahalı saat satılmaz, çok ucuz saat kâr getirmez.",
            "Vitrin dolunca müşteriden saat alamazsın. Haritadaki mobilyacıdan vitrin dolabını büyüt.",
            "Adil fiyata alış yaptıkça ve satış yaptıkça itibarın artar. Sabrı tükenen müşteri itibarını düşürür.",
            "Haritadaki toptancı her sabah yeni saatler getirir. Sıfır saat pahalıdır ama vitrinin boş kalmaz.",
            "Pahalı semtlerde zengin müşteriler var ama kira da yüksek.",
            "Mobilyacıdaki tablolar alıcıları cömertleştirir, dış vitrin ve tabela müşteri getirir.",
            "Hafta sonları çarşı kalabalık olur. Sabah panelinde günün olayına göz at!",
            "Müşteri az mı? Sabah haritadaki reklam ajansından o güne kampanya yaptırabilirsin.",
            "Premium, Lüks ve Ultra Lüks saat müşterileri ancak güvenlikli dükkâna gelir. Güvenlik şirketi haritada.",
            "Başka semtte dükkân açınca eski dükkânın şube olur: kendi vitrini vardır, tezgâhtar tutarsan alıp satar, tamir eder.",
            "Her dükkânın kendi saatleri var. Saati başka dükkâna taşımak için vitrindeki KURYE'yi kullan.",
            "Aradığını bulamayan alıcının bütçesine bak: vitrinine ne koyman gerektiğini söyler.",
            "Kirli saati ucuza al, vitrinde BAKIM'a basıp temizle: değeri artar!",
            "Polisaj, kayış değişimi ve tamir için atölye aleti gerekir. İtibarın yükseldikçe aletler satışa çıkar.",
            "Pahalı markalı saat çok ucuza mı geliyor? İNCELE'ye bas: kadran yazısı, saniyenin hareketi, seri numarası.",
            "Otomatik saatin saniyesi akıcı süzülür. Tik tak atlıyorsa içinde ucuz pilli makine var: taklit olabilir!",
            "Fark etmeden aldığın taklidi alıcı yakalar ve itibarın düşer. Şüphelendiğin saati vitrinde ekspertize gönder.",
            "Telefondaki Saatgram'da her gün bir saatini paylaş. Takipçilerin müşteri olarak dükkânına gelir.",
            "Canlı Mezat'ta her gün açık artırma var. Rakipler pes edene kadar teklif ver, süre bitince saat senin.",
            "Para mı lazım? Telefondaki Zaman Bank'tan kredi çekebilirsin; ama borca her gün %1 faiz işler.",
            "Bozuk saati alıcılar almaz. Tamire değmiyorsa Canlı Mezat'ta satıp elden çıkar.",
        };

        // Sahne ölçüleri
        private const float PanelHeight = 530f;
        private const float CounterHeight = CounterArtHeight;
        private const float CounterTop = PanelHeight + CounterHeight; // tezgâhın üst kenarı (alttan)
        private const float StageHeight = 730f;                       // tezgâh üstünden balonun tepesine
        private const float CustomerWidth = 690f;

        // Kaydırma çubuğunun yolu (panel içinde, soldan)
        private const float TrackLeft = 110f;
        private const float TrackRight = 970f;
        private const float TrackTop = 222f;

        private static readonly Color SayColor = Theme.Hex(0x3D3833);
        private static readonly Color AskColor = Theme.Hex(0x1F1A16);
        private static readonly Color UnitColor = Theme.Hex(0xE8D6A8);
        private static readonly Color PipOn = Theme.Hex(0x5BC27A);
        private static readonly Color PipOff = Theme.Hex(0x3A3F47);

        private long _lastCustomerKey = -1;

        public ShopScreen(GameUI ui) : base(ui)
        {
        }

        public override string StateKey => Game.Phase + "|" + Game.State.day + "|" + Game.State.customerIndex + "|" +
                                           (Game.IncomingCall != null ? Game.IncomingCall.id : 0) + "|" + Game.ActiveShop.dirt + "|" +
                                           (Game.PendingChase != null) + "|" + Game.PowerCutToday + "|" + KnockKey;

        public override void Build(ScreenHost host)
        {
            switch (Game.Phase)
            {
                case DayPhase.Morning:
                    BuildMorning(host);
                    if (Game.NeedsShopName)
                    {
                        // Yeni oyun: önce dükkânın adı (öğretici, ad verilip pencere kapanınca başlar)
                        FurnitureStoreScreen.AskShopName(Ui, Game.State.activeShop, true);
                        break;
                    }
                    OpenFootageIfPending();
                    break;
                case DayPhase.Open:
                    var n = Game.Current;
                    if (n == null) BuildNoCustomersLeft(host);
                    else if (n.IsOpen) BuildNegotiation(host, n);
                    else BuildOutcome(host, n);
                    if (n == null || !n.IsOpen) CallOverlay(host);
                    OpenChase();
                    break;
                default:
                    if (AtTheDoor) BuildKnock(host);
                    else BuildEvening(host);
                    break;
            }
        }

        /// <summary>Yankesici saatle kaçtıysa kovalamaca hemen açılır (güvenlik varsa görevli koşar).</summary>
        private void OpenChase()
        {
            var g = Game;
            if (g.PendingChase == null || ChaseMinigame.IsOpen) return;
            ChaseMinigame.Open(Ui.OverlayLayer, g.PendingChase, g.GuardChases, g.ChaseSpeedBonus,
                caught =>
                {
                    var r = g.FinishChase(caught);
                    Ui.Report(r);
                    return r;
                }, null);
        }

        // ------------------------------------------------------------------
        //  Sahne parçaları
        // ------------------------------------------------------------------

        /// <summary>Arka plan, tezgâh ve tezgâhın arkası/önü için iki grup (müşteri arkada, saat önde).</summary>
        private void Scene(ScreenHost host, out RectTransform back, out RectTransform front, Negotiation n = null)
        {
            var room = Room();
            ShopRoom.Live(host.Root, room);
            DirtOverlay(host.Root, Game.ActiveShop);
            bool dark = Game.PowerCutToday;
            if (dark) DarkRoom(host.Root);
            // Uzun telefonda sahnenin üstünde duvar kalır: konuşma balonu üst çiplere kadar uzayabilir.
            float above = host.Root.rect.height - CounterTop - host.MiniRowBottom - 40f;
            _bubbleTop = Mathf.Clamp(above, StageHeight + 6f, StageHeight + 260f);
            back = StageGroup(host, "StageBack");

            // Tezgâhın camlı bölmesinde vitrindeki saatlerimiz (yastıktaki saat hariç), üstünde cam.
            int hiddenId = n == null ? 0
                : n.Customer.Watch != null ? n.Customer.Watch.id
                : n.Browsing && n.Browse.LastShown >= 0 ? n.Browse.LastShown : 0;
            int wantedId = n != null && n.IsOpen && n.Customer.Wants != null ? n.Customer.Wants.id : 0; // takasta tezgâhın üstünde
            CounterWithStock(host.Root, Game.State.inventory, PanelHeight, hiddenId, wantedId, Looks.Current(Game.ActiveShop, LookPart.Counter).Art);
            var glass = CounterGlass(host.Root, Game.ActiveShop, PanelHeight);
            // Cama dokununca vitrin dolabı açılır (etiket fiyatları).
            Tutorial.Tag(UIKit.AddButton(glass, () => Ui.GoTo(GameUI.Place.Cabinet)), "shop.cabinet");

            ShopRoom.CounterGoods(host.Root, room.Layouts, CounterTop, dark || wantedId != 0);
            if (dark) DarkCounter(host.Root);
            front = StageGroup(host, "StageFront");
            if (dark) LanternOnCounter(front);
        }

        private MiniInterior _room;
        private string _roomKey;

        /// <summary>Dükkânın canlı içi. Ekran yeniden kurulsa da kaldığı yerden sürer; eşya ya da duvar değişince yeniden kurulur.</summary>
        private MiniInterior Room()
        {
            var g = Game;
            string key = MiniInterior.KeyOf(g.ActiveShop, g.State.trophies.Count);
            bool fresh = _room == null || _roomKey != key;
            if (fresh)
            {
                _room = new MiniInterior(g.ActiveShop, g.State.trophies, Environment.TickCount);
                _roomKey = key;
            }
            _room.Weather = g.TodayWeather;
            _room.PowerCut = g.PowerCutToday;
            float hour = ShopRoom.HourOf(g);
            _room.Hour = (int)hour;
            _room.Minute = (hour - (int)hour) * 60f;
            _room.Dusk = ShopRoom.DuskOf(g);
            if (fresh || g.Phase == DayPhase.Morning) _room.Snap();
            return _room;
        }

        private static RectTransform StageGroup(ScreenHost host, string name)
        {
            var group = UIKit.MakeRect(name, host.Root);
            UIKit.PlaceBottom(group, 0f, CounterTop, 1080f, StageHeight);
            FitScale.Attach(group, StageHeight, CounterTop, host.MiniRowBottom + 16f);
            return group;
        }

        private void DistrictChips(ScreenHost host, Negotiation n)
        {
            if (n != null)
            {
                MiniChip(host, false, "map", Game.ActiveDistrict.Name, Theme.Gold);
                MiniChip(host, true, "people", (n.Customer.Index + 1) + "/" + Game.State.customersToday, Theme.TextSoft);
                return;
            }
            var row = MiniRowLeft(host);
            UIKit.MakeChip(row, "map", Game.ActiveDistrict.Name, GameUI.MiniChipHeight, 32, Theme.Gold, null, true);
            // Dükkânı döşe: eşyaların yerini, duvarı ve zemini değiştir
            var decorate = UIKit.MakeChip(row, "sofa", "Döşe", GameUI.MiniChipHeight, 32, Theme.Gold, null, true);
            Tutorial.Tag(UIKit.AddButton(decorate.GetComponent<Image>(), () => RoomScreen.Open(Ui)), "shop.decorate");
            // Vitrin dolabına kısayol (tezgâhın camına dokunmakla aynı)
            var cabinet = MiniChip(host, true, "cabinet", "Vitrin " + Game.StockCount + "/" + Game.DisplayCapacity, Theme.Gold);
            Tutorial.Tag(UIKit.AddButton(cabinet.GetComponent<Image>(), () => Ui.GoTo(GameUI.Place.Cabinet)), "shop.cabinet");
        }

        private CustomerAvatar PlaceCustomer(RectTransform back, Customer customer, Expression expression)
        {
            var avatar = CustomerAvatar.Create(back, customer, CustomerWidth, expression);
            var rt = (RectTransform)avatar.transform;
            UIKit.PlaceBottom(rt, -105f, -74f, CustomerWidth, CustomerAvatar.HeightFor(CustomerWidth));

            if (Game.PowerCutToday) Lantern.Tint(rt);

            // Yeni gelen müşteri kapıdan girer gibi soldan kayarak gelsin.
            long key = Game.State.day * 1000L + customer.Index;
            if (key != _lastCustomerKey)
            {
                _lastCustomerKey = key;
                _room.Enter();
                SlideIn.Play(rt, new Vector2(-280f, 0f), 0.35f);
            }
            return avatar;
        }

        private static int MoodLevel(Negotiation n)
        {
            if (n.MaxPatience <= 0 || n.Patience >= n.MaxPatience) return 3;
            if (n.Patience * 2 > n.MaxPatience) return 2;
            if (n.Patience > 1) return 1;
            return 0;
        }

        private static Expression MoodExpression(int level)
        {
            switch (level)
            {
                case 3: return Expression.Happy;
                case 2: return Expression.Neutral;
                case 1: return Expression.Annoyed;
                default: return Expression.Angry;
            }
        }

        private static Expression OutcomeExpression(DealState state)
        {
            switch (state)
            {
                case DealState.Deal: return Expression.BigSmile;
                case DealState.Left: return Expression.Angry;
                default: return Expression.Annoyed;
            }
        }

        /// <summary>Müşterinin ruh hâli: yüz ifadesi ve sabır noktaları.</summary>
        private static void MoodChip(RectTransform back, Negotiation n)
        {
            var chip = UIKit.MakePanel(back, Theme.ChipFill, 43f, "Mood");
            UIKit.MakeOutline(chip.transform, Theme.ChipBorder, 43f);
            UIKit.PlaceBottom(chip.rectTransform, ChipLeft, 698f, 0f, 86f, new Vector2(0f, 1f));
            float pip = PipSize(n.MaxPatience);
            var h = UIKit.HStack(chip.gameObject, pip * 0.4f, 0, TextAnchor.MiddleLeft);
            h.padding = new RectOffset(8, 24, 0, 0);
            h.childControlHeight = false;
            UIKit.FitContent(chip.gameObject, true, false);

            UIKit.MakeIcon(chip.transform, "mood" + MoodLevel(n), 70f);
            for (int i = 0; i < n.MaxPatience; i++)
            {
                var dot = UIKit.MakeCircle(chip.transform, i < n.Patience ? PipOn : PipOff, "Patience");
                UIKit.FixedSize(dot.gameObject, pip, pip);
            }
        }

        // Sabır / bakış çipi müşterinin başının üstünde başlar ve konuşma balonuna (BubbleLeft) varmadan biter.
        private const float ChipLeft = -330f;

        /// <summary>Çok sabırlı müşteride noktalar küçülür: çip balonun altına girmez.</summary>
        private static float PipSize(int count)
        {
            const float room = BubbleLeft - ChipLeft - 8f - 70f - 24f - 20f;
            return Mathf.Clamp(room / (Mathf.Max(1, count) * 1.4f), 12f, 30f);
        }

        /// <summary>Son söylenen fiyatlar: "Sen 900 · O 1.300 · Sen 1.000 · O 1.200".</summary>
        private static string HistoryText(Negotiation n)
        {
            var h = n.History;
            if (h.Count < 2) return null;
            var sb = new System.Text.StringBuilder();
            int from = Math.Max(0, h.Count - 5);
            for (int i = from; i < h.Count - 1; i++) // sonuncusu balonda büyük yazılı
            {
                if (sb.Length > 0) sb.Append("  ›  ");
                sb.Append(h[i].ByPlayer ? "<color=#3E7C4A>Sen " : "<color=#8A5A2B>O ");
                sb.Append(Money.Digits(h[i].Price)).Append("</color>");
            }
            return sb.ToString();
        }

        // Balon tezgâhtaki saatin (ve 3D düğmesinin) hemen üstünden başlar, yukarı doğru büyür: uzun konuşma saati
        // kapatmaz. Üstte yer varsa oraya uzar (_bubbleTop, tabelanın altına kadar); yine sığmazsa yazı küçülür.
        private const float BubbleBottom = 408f;
        private static float _bubbleTop = StageHeight + 6f;
        private const float BubbleLeft = 60f;
        private const float BubbleWidth = 464f;
        private const int BubblePadTop = 42;
        private const int BubblePadBottom = 26;
        private const int BubblePadSide = 32;
        private const float BubbleSpacing = 4f;
        private const int BubbleMinFont = 24;

        /// <summary>Konuşma balonu: üstte isim etiketi, müşterinin sözü ve (varsa) büyük fiyat.</summary>
        private static void SpeechBubble(RectTransform back, string name, string line, long price, string history = null,
            string subtitle = null)
        {
            var tail = UIKit.MakeArt(back, "UI/bubble_tail", "BubbleTail");
            tail.color = Theme.Bubble;
            UIKit.PlaceBottom(tail.rectTransform, 10f, BubbleBottom + 12f, 110f, 160f, new Vector2(0f, 0f));

            var bubble = UIKit.MakePanel(back, Theme.Bubble, 42f, "Bubble");
            UIKit.AddShadow(bubble, new Color(0f, 0f, 0f, 0.3f), 8f);
            UIKit.PlaceBottom(bubble.rectTransform, BubbleLeft, BubbleBottom, BubbleWidth, 0f, new Vector2(0f, 0f));
            var v = UIKit.VStack(bubble.gameObject, BubbleSpacing, 0, TextAnchor.UpperLeft);
            v.padding = new RectOffset(BubblePadSide, BubblePadSide, BubblePadTop, BubblePadBottom);
            UIKit.FitContent(bubble.gameObject, false, true);

            float textWidth = BubbleWidth - BubblePadSide * 2;
            float room = _bubbleTop - BubbleBottom - BubblePadTop - BubblePadBottom;
            if (!string.IsNullOrEmpty(subtitle))
            {
                // İsmin altında müşterinin tipi ve hikâyesi: "Emekli öğretmen · Torununa hediye"
                var who2 = UIKit.MakeLabel(bubble.transform, subtitle, 26, Theme.InkMuted, TextAnchor.MiddleLeft, FontStyle.Italic);
                room -= TextHeight(who2, textWidth) + BubbleSpacing;
            }
            var say = UIKit.MakeLabel(bubble.transform, line ?? "", Theme.FontBody, SayColor);
            if (price > 0)
            {
                var ask = UIKit.MakeLabel(bubble.transform, UIKit.BigMoney(price, 40, Theme.InkMuted), 66, AskColor,
                    TextAnchor.MiddleLeft, FontStyle.Bold);
                ask.horizontalOverflow = HorizontalWrapMode.Overflow;
                room -= TextHeight(ask, textWidth) + BubbleSpacing;
            }
            if (!string.IsNullOrEmpty(history))
            {
                var trail = UIKit.MakeLabel(bubble.transform, history, 26, Theme.InkMuted, TextAnchor.MiddleLeft, FontStyle.Bold);
                trail.supportRichText = true;
                room -= TextHeight(trail, textWidth) + BubbleSpacing;
            }
            // Uzun konuşma: balon sahneden taşmasın diye yazı küçülür.
            while (say.fontSize > BubbleMinFont && TextHeight(say, textWidth) > room) say.fontSize -= 2;

            var who = UIKit.MakeTag(bubble.transform, name, Theme.NameTag, Theme.Text, 30, 56f);
            UIKit.PinNameTag(who, BubbleWidth, 28f);
        }

        /// <summary>Yazının verilen genişlikte kaplayacağı yükseklik (yerleşim hesaplanmadan önce).</summary>
        private static float TextHeight(Text text, float width)
        {
            text.rectTransform.sizeDelta = new Vector2(width, text.rectTransform.sizeDelta.y);
            float h = text.preferredHeight;
            return h > 0f ? h : text.fontSize * 1.25f;
        }

        /// <summary>Tezgâhın üstünde yastık ve saat.</summary>
        private void WatchOnCounter(RectTransform front, WatchItem item, Negotiation deal = null)
        {
            var model = item != null ? item.Model : null;
            var shadow = UIKit.MakeArt(front, "UI/shadow", "WatchShadow");
            shadow.color = new Color(1f, 1f, 1f, 0.75f);
            UIKit.PlaceBottom(shadow.rectTransform, 285f, -62f, 290f, 64f);
            if (model != null)
            {
                var watch = WatchIcon.Create(front, model, 290f, item.defects);
                UIKit.PlaceBottom(watch, 275f, -14f, 290f, 290f * WatchIcon.Aspect);
                // Saate dokununca (ya da 3D düğmesine) 3 boyutlu inceleme açılır.
                var img = watch.GetComponent<Image>();
                if (img != null)
                {
                    img.raycastTarget = true;
                    UIKit.AddButton(img, () => Inspect(item, deal));
                }
            }
            var pillow = UIKit.MakeArt(front, "Shop/pillow", "Pillow");
            UIKit.PlaceBottom(pillow.rectTransform, 277f, -42f, 272f, 88f);
            if (model != null)
            {
                // Taklidi yapılmayan (markasız, ucuz) saatte sahtelik incelemesi yok: düğme doğrudan 3D açar.
                bool selling = deal != null && deal.IsOpen && deal.PlayerBuys && Fakes.CanBeFaked(model);
                var inspect = UIKit.MakeButton(front, selling ? "İNCELE" : "3D", ButtonStyle.Gold, () => Inspect(item, deal),
                    selling ? "search" : "watch", 64f, 26);
                if (selling) Tutorial.Tag(inspect, "shop.inspect");
                UIKit.PlaceBottom((RectTransform)inspect.transform, selling ? 385f : 400f, 300f, selling ? 170f : 124f, 64f);
            }
        }

        /// <summary>Satıcının getirdiği saat: sahte mi diye incele (büyüteç, kapak, seri no). Diğerleri: 3D bak.</summary>
        private void Inspect(WatchItem item, Negotiation deal)
        {
            if (deal != null && deal.IsOpen && deal.PlayerBuys && Fakes.CanBeFaked(item.Model)) FakeInspector.OpenForDeal(Ui);
            else Watch3DViewer.Open(Ui.OverlayLayer, item);
        }

        /// <summary>Tezgâhta duran küçük kâğıt kart: marka, model, durum yıldızları (ve etiket fiyatı).</summary>
        private static void InfoCard(RectTransform front, WatchItem watch, long listPrice, int trendPercent = 0, string note = null,
            string noteIcon = null, Color? noteColor = null)
        {
            var model = watch.Model;
            var card = UIKit.MakePanel(front, Theme.Cream, 14f, "InfoCard");
            UIKit.MakeOutline(card.transform, Theme.CreamBorder, 14f);
            UIKit.AddShadow(card, new Color(0f, 0f, 0f, 0.45f), 8f);
            UIKit.PlaceBottom(card.rectTransform, 12f, -58f, 252f, 0f);
            card.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -5f);
            var v = UIKit.VStack(card.gameObject, 2f, 0, TextAnchor.UpperLeft);
            v.padding = new RectOffset(20, 20, 14, 16);
            UIKit.FitContent(card.gameObject, false, true);

            UIKit.MakeLabel(card.transform, BrandText(model), 25, Theme.TierColor(model.Tier), TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.MakeLabel(card.transform, model.Name, 34, Theme.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            string cats = Trends.CategoryText(model);
            if (cats.Length > 0)
            {
                var c = UIKit.MakeLabel(card.transform, cats, 22, Theme.InkMuted, TextAnchor.MiddleLeft, FontStyle.Italic);
                c.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
            UIKit.MakeStars(card.transform, Stars(watch.Condition), 5, 30f);
            if (watch.defects != 0)
            {
                var row = UIKit.MakeRow(card.transform, 6f);
                UIKit.MakeIcon(row, "wrench", 26f, Theme.Hex(0xB23A2E));
                var t = UIKit.MakeLabel(row, Repairs.Names(watch.defects), 24, Theme.Hex(0xB23A2E), TextAnchor.MiddleLeft,
                    FontStyle.Bold);
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
            if (FullSet.Applies(model))
            {
                // Kutu ve garanti belgesi: varsa yeşil, yoksa soluk ve üstü çizili.
                var row = UIKit.MakeRow(card.transform, 6f);
                FullSetMark(row, "box", "kutu", watch.box);
                FullSetMark(row, "doc", "belge", watch.papers);
            }
            if (listPrice > 0)
            {
                var row = UIKit.MakeRow(card.transform, 8f);
                UIKit.MakeIcon(row, "tag", 30f, Theme.InkMuted);
                UIKit.MakeBold(row, Money.Format(listPrice), 28, Theme.Ink);
            }
            if (trendPercent > 0)
            {
                var row = UIKit.MakeRow(card.transform, 6f);
                UIKit.MakeIcon(row, "arrowup", 26f, Theme.Hex(0x2E7D46));
                UIKit.MakeBold(row, "TREND +%" + trendPercent, 24, Theme.Hex(0x2E7D46));
            }
            if (!string.IsNullOrEmpty(note))
            {
                var color = noteColor ?? Theme.InkMuted;
                var row = UIKit.MakeRow(card.transform, 6f);
                if (!string.IsNullOrEmpty(noteIcon)) UIKit.MakeIcon(row, noteIcon, 26f, color);
                var t = UIKit.MakeBold(row, note, 24, color);
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
        }

        private static readonly Color FxInk = Theme.Hex(0x2F5F8F);

        /// <summary>Kur etkisi belirginse kâğıt kartta "FRANK +%8" satırı.</summary>
        private void FxNote(WatchItem watch, out string note, out string icon)
        {
            note = null;
            icon = null;
            if (watch == null || watch.KnownFake || !Game.FxNotable(watch.Model)) return;
            double p = Game.FxPercent(watch.Model);
            note = UIKit.UpperTr(Fx.Label(watch.Model)) + " " + Fx.PercentText(p);
            icon = p > 0 ? "arrowup" : "arrowdown";
        }

        /// <summary>Kâğıt karttaki küçük kutu / belge işareti.</summary>
        private static void FullSetMark(Transform row, string icon, string label, bool has)
        {
            var color = has ? Theme.Hex(0x2E7D46) : Theme.WithAlpha(Theme.InkMuted, 0.55f);
            UIKit.MakeIcon(row, has ? icon : "x", 24f, color);
            var t = UIKit.MakeBold(row, label, 22, color);
            UIKit.FitTextHeight(t, 22);
        }

        // ------------------------------------------------------------------
        //  Pazarlık
        // ------------------------------------------------------------------

        private void BuildNegotiation(ScreenHost host, Negotiation n)
        {
            if (n.IsPickup)
            {
                BuildPickup(host, n);
                return;
            }
            if (n.IsVisit)
            {
                BuildVisit(host, n);
                return;
            }
            if (n.TryOn)
            {
                BuildTryOn(host, n);
                return;
            }
            if (n.Browsing)
            {
                BuildBrowsing(host, n);
                return;
            }
            var customer = n.Customer;
            RectTransform back, front;
            Scene(host, out back, out front, n);

            int mood = MoodLevel(n);
            PlaceCustomer(back, customer, MoodExpression(mood));
            MoodChip(back, n);
            IdentityTags(back, n, 600f);
            SpeechBubble(back, customer.Name, n.Line, n.Offer, HistoryText(n), customer.Subtitle);

            WatchOnCounter(front, customer.Watch, n);
            string note, noteIcon;
            Color? noteColor = FxInk;
            if (n.IsService)
            {
                note = "Teslim " + Services.DueText(Game.State.day + Math.Max(1, n.Service.DueDays), Game.State.day);
                noteIcon = "calendar";
                noteColor = null;
            }
            else FxNote(customer.Watch, out note, out noteIcon);
            InfoCard(front, customer.Watch, n.PlayerBuys || n.IsService ? 0 : n.ListPrice,
                customer.Watch.KnownFake || n.IsService ? 0 : Mathf.RoundToInt((float)(Game.TrendMultiplier(customer.Watch.Model) - 1) * 100f),
                note, noteIcon, noteColor);
            if (n.IsTrade) WantedWatch(front, n);

            DistrictChips(host, n);
            NegotiationPanel(host.Root, n);
        }

        // ------------------------------------------------------------------
        //  Kararsız müşteri: vitrinden saat göster, ikna et
        // ------------------------------------------------------------------

        private static readonly Color BrowseLike = Theme.Hex(0x3FA35F);
        private static readonly Color BrowseMeh = Theme.Hex(0xD59A2E);
        private static readonly Color BrowseDislike = Theme.Hex(0xB8433A);

        /// <summary>Ne alacağını bilmeyen müşteri: tezgâhta en son gösterdiğin saat, altta vitrindeki saatler.</summary>
        private void BuildBrowsing(ScreenHost host, Negotiation n)
        {
            var g = Game;
            var customer = n.Customer;
            var b = n.Browse;
            RectTransform back, front;
            Scene(host, out back, out front, n);

            var last = b.LastShown >= 0 ? g.FindWatch(b.LastShown) : null;
            var reaction = last != null ? b.ReactionTo(last.id) : null;
            var face = reaction == Taste.Dislike ? Expression.Annoyed
                : reaction == Taste.Meh ? Expression.Neutral
                : Expression.Happy;
            PlaceCustomer(back, customer, face);
            LooksChip(back, b);
            IdentityTags(back, n, 600f);
            SpeechBubble(back, customer.Name, n.Line, 0, null, customer.Subtitle);

            WatchOnCounter(front, last);
            if (last != null && reaction.HasValue) ReactionBadge(front, reaction.Value, 150f, 360f, 88f);

            DistrictChips(host, n);
            BrowsePanel(host.Root, n);
        }

        /// <summary>Müşterinin kaç saate daha bakacağı: büyüteç ve noktalar (dolu nokta: kalan bakış).</summary>
        private static void LooksChip(RectTransform back, BrowseState b)
        {
            var chip = UIKit.MakePanel(back, Theme.ChipFill, 43f, "Looks");
            UIKit.MakeOutline(chip.transform, Theme.ChipBorder, 43f);
            UIKit.PlaceBottom(chip.rectTransform, ChipLeft, 698f, 0f, 86f, new Vector2(0f, 1f));
            float size = PipSize(b.MaxLeft);
            var h = UIKit.HStack(chip.gameObject, size * 0.4f, 0, TextAnchor.MiddleLeft);
            h.padding = new RectOffset(18, 24, 0, 0);
            h.childControlHeight = false;
            UIKit.FitContent(chip.gameObject, true, false);

            UIKit.MakeIcon(chip.transform, "search", 54f, Theme.GoldLight);
            for (int i = 0; i < b.MaxLeft; i++)
            {
                var pip = UIKit.MakeCircle(chip.transform, i < b.Left ? PipOn : PipOff, "Look");
                UIKit.FixedSize(pip.gameObject, size, size);
            }
        }

        /// <summary>Gösterilen saate tepki: kalp (beğendi), kararsız yüz, çarpı (beğenmedi).</summary>
        private static void ReactionBadge(RectTransform parent, Taste taste, float x, float y, float size)
        {
            var color = taste == Taste.Like ? BrowseLike : taste == Taste.Meh ? BrowseMeh : BrowseDislike;
            string icon = taste == Taste.Like ? "heart" : taste == Taste.Meh ? "mood2" : "x";
            var badge = UIKit.MakeCircle(parent, color, "Reaction");
            UIKit.PlaceBottom(badge.rectTransform, x, y, size, size, new Vector2(0.5f, 0.5f));
            UIKit.AddShadow(badge, new Color(0f, 0f, 0f, 0.4f), 4f);
            UIKit.MakeOutline(badge.transform, new Color(1f, 1f, 1f, 0.6f), size * 0.5f);
            var img = UIKit.MakeIcon(badge.transform, icon, size * 0.62f, Theme.Text);
            UIKit.Place(img.rectTransform, size * 0.62f, size * 0.62f);
        }

        private const float BrowseCardWidth = 184f;
        private const float BrowseCardHeight = 228f;

        /// <summary>Alt panel: vitrindeki saatler (dokun: göster), ikna et ve uğurla düğmeleri.</summary>
        private void BrowsePanel(RectTransform root, Negotiation n)
        {
            var g = Game;
            var b = n.Browse;
            var panel = UIKit.MakeBottomPanel(root, PanelHeight);

            var title = UIKit.MakeBold(panel, "Bir saat göster", 40, Theme.TextWarm, TextAnchor.MiddleLeft);
            UIKit.PlaceTL(title.rectTransform, 40f, 18f, 500f, 56f);
            UIKit.AddShadow(title);
            var budget = UIKit.MakeBold(panel, "bütçesi ~" + Money.Format(Money.RoundNice(n.Customer.Budget)), 34, Theme.GoldLight,
                TextAnchor.MiddleRight);
            UIKit.PlaceTL(budget.rectTransform, 540f, 20f, 500f, 52f);
            var hint = UIKit.MakeLabel(panel, "Beğenirse pazarlık başlar. Kararsız kalırsa bir kez ikna etmeyi dene.",
                27, Theme.TextSoft, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.PlaceTL(hint.rectTransform, 40f, 72f, 1000f, 36f);

            // Yatay kaydırılan saat şeridi: gösterilmemişler önde, gösterilenler soluk ve tepkili.
            var items = new List<WatchItem>(g.State.inventory);
            items.Sort((x, y) => b.WasShown(x.id).CompareTo(b.WasShown(y.id)));
            _tagBrowseCard = true;
            var strip = HorizontalStrip(panel, 0f, 118f, 1080f, BrowseCardHeight + 12f);
            foreach (var item in items) BrowseCard(strip, n, item);

            // Uğurla · İKNA ET
            var bye = UIKit.MakeButton(panel, "Uğurla", ButtonStyle.Red, Act(g.Reject), "x", 132f, 42);
            UIKit.PlaceTL((RectTransform)bye.transform, 36f, 376f, 300f, 132f);

            WatchItem undecided = b.CanPitch ? g.FindWatch(b.LastShown) : null;
            string sub = undecided != null ? "şansın: " + PitchOdds(g.PitchChance(n, undecided)) : "kararsız kaldığı saat için";
            var pitch = UIKit.MakeButton(panel, "İKNA ET", ButtonStyle.Gold, Act(g.Pitch), "chat", 132f, 50, sub);
            UIKit.PlaceTL((RectTransform)pitch.transform, 354f, 376f, 690f, 132f);
            UIKit.SetInteractable(pitch, undecided != null);
            Tutorial.Tag(pitch, "browse.pitch");
            Tutorial.Offer("browse",
                TutorialStep.Tap("browse.card", "Ona bir saat göster"),
                TutorialStep.Tap("browse.pitch", "Kararsız: ikna etmeyi dene", true));
        }

        private bool _tagBrowseCard;

        /// <summary>İkna şansı kabaca söylenir: müşterinin ne kadar zor beğendiği tam belli olmasın.</summary>
        private static string PitchOdds(double chance)
        {
            if (chance >= 0.6) return "yüksek";
            if (chance >= 0.35) return "orta";
            if (chance >= 0.15) return "düşük";
            return "çok düşük";
        }

        /// <summary>Alt panelde yatay kaydırılan şerit; içine eklenenler yan yana dizilir.</summary>
        private static RectTransform HorizontalStrip(RectTransform parent, float x, float y, float width, float height)
        {
            var rootRt = UIKit.MakeRect("Strip", parent);
            UIKit.PlaceTL(rootRt, x, y, width, height);
            var viewport = UIKit.MakeRect("Viewport", rootRt);
            UIKit.Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();
            var hit = viewport.gameObject.AddComponent<Image>(); // boş yerden de kaydırılsın
            hit.color = new Color(0f, 0f, 0f, 0f);

            var list = UIKit.MakeRect("List", viewport);
            list.anchorMin = new Vector2(0f, 0f);
            list.anchorMax = new Vector2(0f, 1f);
            list.pivot = new Vector2(0f, 0.5f);
            list.anchoredPosition = Vector2.zero;
            list.sizeDelta = Vector2.zero;
            var h = UIKit.HStack(list.gameObject, 14f, 0, TextAnchor.MiddleLeft);
            h.padding = new RectOffset(36, 36, 0, 0);
            h.childControlHeight = false;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = false;
            UIKit.FitContent(list.gameObject, true, false);

            var scroll = rootRt.gameObject.AddComponent<ScrollRect>();
            scroll.content = list;
            scroll.viewport = viewport;
            scroll.horizontal = true;
            scroll.vertical = false;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 60f;
            scroll.inertia = true;
            return list;
        }

        /// <summary>Şeritteki saat kartı: resim, etiket fiyatı; gösterildiyse soluk ve müşterinin tepkisiyle.</summary>
        private void BrowseCard(RectTransform strip, Negotiation n, WatchItem item)
        {
            var g = Game;
            var b = n.Browse;
            bool shown = b.WasShown(item.id);
            var card = UIKit.MakePanel(strip, shown ? Theme.Well : Theme.Shade, 24f, "BrowseCard");
            UIKit.MakeOutline(card.transform, shown ? new Color(1f, 1f, 1f, 0.06f) : Theme.ShadeBorder, 24f);
            UIKit.FixedSize(card.gameObject, BrowseCardWidth, BrowseCardHeight);

            if (item.Model != null)
            {
                var icon = WatchIcon.Create(card.transform, item.Model, 120f, item.defects);
                UIKit.PlaceTop(icon, 0f, 8f, 120f, 120f * WatchIcon.Aspect);
                if (shown)
                    foreach (var img in icon.GetComponentsInChildren<Image>())
                        img.color = new Color(img.color.r, img.color.g, img.color.b, img.color.a * 0.45f);
            }
            var price = UIKit.MakeBold(card.transform, Money.Format(item.listPrice), 26, shown ? Theme.TextDim : Theme.GoldLight,
                TextAnchor.MiddleCenter);
            UIKit.PlaceBottom(price.rectTransform, 0f, 10f, BrowseCardWidth - 12f, 36f);
            price.resizeTextForBestFit = true;
            price.resizeTextMinSize = 18;
            price.resizeTextMaxSize = 26;

            // Müşterinin hemen geri çevireceği saatler için küçük uyarı
            string warn = item.KnownFake ? "TAKLİT" : item.IsBroken ? "BOZUK" : g.OverBudget(n, item) ? "PAHALI" : null;
            if (warn != null)
            {
                var tag = UIKit.MakeTag(card.transform, warn, BrowseDislike, Theme.Text, 22, 36f);
                UIKit.FitContent(tag.gameObject, true, false);
                tag.anchorMin = tag.anchorMax = new Vector2(0f, 1f);
                tag.pivot = new Vector2(0f, 1f);
                tag.anchoredPosition = new Vector2(8f, -8f);
            }

            if (shown)
            {
                var taste = b.ReactionTo(item.id);
                if (taste.HasValue)
                {
                    var badge = UIKit.MakeCircle(card.transform, taste.Value == Taste.Like ? BrowseLike
                        : taste.Value == Taste.Meh ? BrowseMeh : BrowseDislike, "Reaction");
                    var rt = badge.rectTransform;
                    rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
                    rt.pivot = new Vector2(1f, 1f);
                    rt.sizeDelta = new Vector2(52f, 52f);
                    rt.anchoredPosition = new Vector2(-8f, -8f);
                    var ic = UIKit.MakeIcon(badge.transform, taste.Value == Taste.Like ? "heart" : taste.Value == Taste.Meh ? "mood2" : "x",
                        34f, Theme.Text);
                    UIKit.Place(ic.rectTransform, 34f, 34f);
                }
                return;
            }

            card.raycastTarget = true;
            int id = item.id;
            var show = UIKit.AddButton(card, Act(() => g.ShowWatch(id)));
            if (_tagBrowseCard)
            {
                _tagBrowseCard = false;
                Tutorial.Tag(show, "browse.card");
            }
        }

        /// <summary>Takas: müşterinin vitrinden istediği saat tezgâhın solunda, etiket fiyatıyla.</summary>
        private void WantedWatch(RectTransform front, Negotiation n)
        {
            var item = n.Customer.Wants;
            if (item == null || item.Model == null) return;
            var shadow = UIKit.MakeArt(front, "UI/shadow", "WantedShadow");
            shadow.color = new Color(1f, 1f, 1f, 0.6f);
            UIKit.PlaceBottom(shadow.rectTransform, -340f, -40f, 220f, 50f);
            var watch = WatchIcon.Create(front, item.Model, 210f, item.defects);
            UIKit.PlaceBottom(watch, -340f, -20f, 210f, 210f * WatchIcon.Aspect);
            var img = watch.GetComponent<Image>();
            if (img != null)
            {
                img.raycastTarget = true;
                UIKit.AddButton(img, () => Watch3DViewer.Open(Ui.OverlayLayer, item));
            }

            // Takas işareti ve "senin saatin" etiketi
            var tag = UIKit.MakeTag(front, "SENİN  ·  " + Money.Format(n.TradeLabel), Theme.Hex(0x2F6F8F), Theme.Text, 26, 58f, "tag");
            UIKit.FitContent(tag.gameObject, true, false);
            tag.anchorMin = tag.anchorMax = new Vector2(0.5f, 0f);
            tag.pivot = new Vector2(0.5f, 0.5f);
            tag.anchoredPosition = new Vector2(-340f, -60f);
            UIKit.AddShadow(tag.GetComponent<Image>(), new Color(0f, 0f, 0f, 0.4f), 4f);

            var swap = UIKit.MakeCircle(front, Theme.Hex(0x2F6F8F), "Swap");
            UIKit.PlaceBottom(swap.rectTransform, -172f, 128f, 92f, 92f, new Vector2(0.5f, 0.5f)); // iki saatin arasında, yüzün altında
            UIKit.AddShadow(swap, new Color(0f, 0f, 0f, 0.4f), 5f);
            var icon = UIKit.MakeIcon(swap.transform, "swap", 60f, Theme.Text);
            UIKit.Place(icon.rectTransform, 60f, 60f);
        }

        /// <summary>Kaydırmayla seçilebilecek karşı teklifler (alırken kasanın ve vitrinin yettikleri).</summary>
        private List<long> AllowedPrices(Negotiation n)
        {
            var prices = new List<long>(n.CounterPrices());
            if (n.PlayerBuys) prices.RemoveAll(p => !Game.CanAfford(n, p).Ok);
            return prices;
        }

        private void NegotiationPanel(RectTransform root, Negotiation n)
        {
            var g = Game;
            var customer = n.Customer;
            bool buying = n.PlayerBuys;
            var panel = UIKit.MakeBottomPanel(root, PanelHeight);

            var value = UIKit.MakeBold(panel, "", Theme.FontHuge, Theme.Text, TextAnchor.MiddleCenter);
            UIKit.PlaceTL(value.rectTransform, 0f, 20f, 1080f, 120f);
            UIKit.AddShadow(value);
            var sub = UIKit.MakeBold(panel, "", 31, Theme.TextMuted, TextAnchor.MiddleCenter);
            UIKit.PlaceTL(sub.rectTransform, 30f, 140f, 1020f, 48f);
            // Uzun satır (alış fiyatı ve kâr, takas) tek satıra sığmazsa yazı biraz küçülür
            sub.horizontalOverflow = HorizontalWrapMode.Wrap;
            sub.verticalOverflow = VerticalWrapMode.Truncate;
            sub.resizeTextForBestFit = true;
            sub.resizeTextMinSize = 22;
            sub.resizeTextMaxSize = 31;

            // Butonlar: Reddet · TEKLİF VER · Kabul
            var reject = UIKit.MakeButton(panel, "Reddet", ButtonStyle.Red, Act(g.Reject), "x", 132f, 42);
            UIKit.PlaceTL((RectTransform)reject.transform, 36f, 376f, 236f, 132f);
            var offer = UIKit.MakeButton(panel, "TEKLİF VER", ButtonStyle.Gold, null, "chat", 132f, 50, " ");
            var offerTexts = offer.GetComponentsInChildren<Text>();
            var risk = offerTexts[offerTexts.Length - 1];
            Tutorial.Tag(offer, "neg.offer");
            UIKit.PlaceTL((RectTransform)offer.transform, 290f, 376f, 500f, 132f);
            var accept = UIKit.MakeButton(panel, n.IsTrade ? "Takas" : "Kabul", ButtonStyle.Green, Act(g.AcceptOffer),
                n.IsTrade ? "swap" : "check", 132f, 42, n.IsTrade ? CashShort(n.TradeCash(n.Offer)) : Money.Digits(n.Offer));
            UIKit.PlaceTL((RectTransform)accept.transform, 808f, 376f, 236f, 132f);
            Tutorial.Tag(accept, "neg.accept");

            var canAccept = g.CanAfford(n, n.Offer);
            UIKit.SetInteractable(accept, canAccept.Ok);

            var prices = AllowedPrices(n);
            if (prices.Count == 0)
            {
                value.text = UIKit.BigMoney(n.Offer, 50, UnitColor);
                UIKit.SetInteractable(offer, false);
                string info;
                Color infoColor = Theme.TextSoft;
                if (!canAccept.Ok)
                {
                    info = canAccept.Message;
                    infoColor = Theme.Warning;
                }
                else if (buying && n.CounterPrices().Count > 0)
                {
                    info = "Kasan bu kadar düşük bir teklif için bile yetmiyor.";
                    infoColor = Theme.Warning;
                }
                else
                {
                    info = n.IsTrade ? "Saatine bundan azını saydırmıyor: takas et ya da reddet."
                        : buying ? "Son fiyatını söyledi: kabul et ya da reddet." : "Bundan fazlasını vermiyor: kabul et ya da reddet.";
                }
                sub.text = n.IsTrade ? TradeText(n, n.Offer, sub) : buying ? MarketText(customer, n.Offer)
                    : n.IsService ? ServiceText(n, n.Offer, sub) : ProfitText(customer, n.Offer, sub);
                bool full = buying && !n.IsTrade && !canAccept.Ok && g.InventoryFull;
                var note = UIKit.MakeLabel(panel, full ? "Vitrinde yer yok." : info, Theme.FontBody, infoColor, TextAnchor.MiddleCenter, FontStyle.Bold);
                UIKit.PlaceTL(note.rectTransform, 60f, full ? 190f : 200f, 960f, full ? 50f : 150f);
                if (full)
                {
                    // Müşteri tezgâhtayken çözülebilsin: vitrini hemen büyüt ya da eski bir saati elden çıkar.
                    var grow = GrowCabinetButton(panel, 104f, 36);
                    UIKit.PlaceTL((RectTransform)grow.transform, 36f, 250f, 590f, 104f);
                    var look = UIKit.MakeButton(panel, "VİTRİNE BAK", ButtonStyle.Dark, () => Ui.GoTo(GameUI.Place.Cabinet), "cabinet", 104f, 32);
                    UIKit.PlaceTL((RectTransform)look.transform, 644f, 250f, 400f, 104f);
                }
                return;
            }

            // Kaydırma çubuğu: başlangıçta önerilen karşı teklif
            long suggested = n.SuggestedCounter();
            int start = NearestIndex(prices, suggested > 0 ? suggested : prices[prices.Count / 2]);
            var slider = BuildSlider(panel, prices.Count, start);

            Action<int> show = i =>
            {
                long p = prices[Mathf.Clamp(i, 0, prices.Count - 1)];
                value.text = UIKit.BigMoney(p, 50, UnitColor);
                if (n.IsTrade)
                {
                    sub.text = TradeText(n, p, sub);
                }
                else if (buying)
                {
                    sub.text = MarketText(customer, p);
                    sub.color = Theme.TextMuted;
                }
                else
                {
                    sub.text = n.IsService ? ServiceText(n, p, sub) : ProfitText(customer, p, sub);
                }
                // Fazla uç teklif sabrı iki kat harcar: oyuncu bunu teklif etmeden görsün.
                risk.text = ShopGame.RisksInsult(n, p) ? buying ? "çok düşük: gücenebilir!" : "çok yüksek: gücenebilir!" : "makul bir teklif";
            };
            show(start);
            slider.onValueChanged.AddListener(v => show(Mathf.RoundToInt(v)));
            offer.onClick.AddListener(() => Ui.Report(g.Counter(prices[Mathf.Clamp(Mathf.RoundToInt(slider.value), 0, prices.Count - 1)])));

            var minus = UIKit.MakeRoundButton(panel, "minus", () => slider.value = Mathf.Max(slider.minValue, slider.value - 1f));
            UIKit.PlaceTL((RectTransform)minus.transform, 64f, 36f, 108f, 108f);
            var plus = UIKit.MakeRoundButton(panel, "plus", () => slider.value = Mathf.Min(slider.maxValue, slider.value + 1f));
            UIKit.PlaceTL((RectTransform)plus.transform, 908f, 36f, 108f, 108f);

            SliderMarkers(panel, n, prices);

            Tutorial.Tag(slider, "neg.slider");
            Tutorial.Tag(slider.handleRect, "neg.knob");
            OfferNegotiationTutorial(n);
        }

        /// <summary>Vitrini olduğun yerden bir saatlik büyüten düğme (bedeli altında yazar; mobilyacıya gitmeden).</summary>
        private Button GrowCabinetButton(Transform parent, float height, int fontSize)
        {
            var g = Game;
            bool max = g.IsMaxed(UpgradeType.Vitrin);
            long cost = g.UpgradeCost(UpgradeType.Vitrin);
            var b = UIKit.MakeButton(parent, "VİTRİNİ BÜYÜT", ButtonStyle.Gold, () => Ui.Report(g.BuyUpgrade(UpgradeType.Vitrin)), "cabinet",
                height, fontSize, max ? "en büyük boyda" : "+1 yer  ·  " + Money.Format(cost));
            UIKit.SetInteractable(b, !max && g.State.money >= cost);
            return b;
        }

        /// <summary>İlk satış ve ilk alışta el pazarlığı gösterir: kaydırıcı, TEKLİF VER, Kabul.</summary>
        private static void OfferNegotiationTutorial(Negotiation n)
        {
            if (n.IsTrade || n.IsService) return;
            if (n.PlayerBuys)
            {
                Tutorial.Offer("buy_inspect", TutorialStep.Tap("shop.inspect",
                    "Sahte olabilir, önce incele"));
                Tutorial.Offer("buy",
                    new TutorialStep
                    {
                        // Az çeksin: fazla düşük teklif satıcıyı gücendirir (InsultRatio)
                        Target = "neg.knob", Or = "neg.slider", Gesture = TutGesture.Drag, DragBy = new Vector2(-80f, 0f),
                        Caption = "Biraz sola: daha ucuza",
                    },
                    TutorialStep.Tap("neg.offer", "Teklif ver"),
                    new TutorialStep
                    {
                        Target = "neg.accept", Or = "neg.offer", Optional = true,
                        Caption = "Uygunsa kabul et",
                    });
                return;
            }
            Tutorial.Offer("sell",
                new TutorialStep
                {
                    Target = "neg.knob", Or = "neg.slider", Gesture = TutGesture.Drag, DragBy = new Vector2(80f, 0f),
                    Caption = "Biraz sağa: daha pahalıya",
                },
                TutorialStep.Tap("neg.offer", "Teklif ver"),
                new TutorialStep
                {
                    Target = "neg.accept", Or = "neg.offer", Optional = true,
                    Caption = "Uygunsa kabul et",
                });
        }

        /// <summary>Takas: onun saatine saydığın para (piyasaya göre) ve aradaki para.</summary>
        private static string TradeText(Negotiation n, long credit, Text target)
        {
            long cash = n.TradeCash(credit);
            target.color = cash >= 0 ? Theme.PositiveText : Theme.Warning;
            string market = MarketText(n.Customer, credit);
            return (market.Length > 0 ? "saatine " + market + "  ·  " : "") + Trades.CashText(cash);
        }

        /// <summary>Takas düğmesinin altı: "+3.000 TL" (müşteri öder) ya da "-2.000 TL" (sen eklersin).</summary>
        private static string CashShort(long cash) => cash == 0 ? "başa baş" : Money.FormatSigned(cash);

        private static string MarketText(Customer customer, long price)
        {
            if (customer.MarketValue <= 0) return "";
            int pct = (int)Math.Round(100.0 * price / customer.MarketValue);
            return "piyasa değerinin " + Money.PercentPossessive(pct);
        }

        /// <summary>Satarken fiyatın altı: "160 TL'ye aldın · bu fiyata kârın: +50 TL" (alış krem rengi, kâr yeşil, zarar kırmızı).</summary>
        private static string ProfitText(Customer customer, long price, Text target)
        {
            long cost = customer.Watch != null ? customer.Watch.purchasePrice : 0;
            long profit = price - cost;
            target.color = Theme.SignColor(profit);
            string result = (profit >= 0 ? "bu fiyata kârın: " : "bu fiyata zararın: ") + Money.FormatSigned(profit);
            if (cost <= 0) return result;
            return "<color=#" + Theme.ToHtml(Theme.TextSoft) + ">" + Money.Format(cost) + "'ye aldın</color>" +
                   "<color=#" + Theme.ToHtml(Theme.TextDim) + ">  ·  </color>" + result;
        }

        /// <summary>Servis ücretinin altı: "kendin yaparsan kârın +90 TL · ustaya verirsen +40 TL".</summary>
        private static string ServiceText(Negotiation n, long price, Text target)
        {
            var v = n.Service;
            long self = price - v.SelfCost;
            long master = price - v.MasterCost;
            target.color = Theme.SignColor(self);
            return "kendin yaparsan kârın " + Money.FormatSigned(self) + "<color=#" + Theme.ToHtml(Theme.TextDim) + ">  ·  </color>" +
                   "<color=#" + Theme.ToHtml(master >= 0 ? Theme.TextSoft : Theme.NegativeText) + ">ustaya verirsen " +
                   Money.FormatSigned(master) + "</color>";
        }

        private static int NearestIndex(List<long> prices, long target)
        {
            int best = 0;
            for (int i = 1; i < prices.Count; i++)
                if (Math.Abs(prices[i] - target) < Math.Abs(prices[best] - target)) best = i;
            return best;
        }

        private static Slider BuildSlider(RectTransform panel, int count, int start)
        {
            const float trackHeight = 34f;
            var root = UIKit.MakeRect("Slider", panel);
            UIKit.PlaceTL(root, TrackLeft, TrackTop + trackHeight * 0.5f - 57f, TrackRight - TrackLeft, 114f);

            // Geniş dokunma alanı (yolun uçlarından biraz taşar)
            var hit = UIKit.MakeImage(root, null, new Color(0f, 0f, 0f, 0f), "Hit");
            hit.raycastTarget = true;
            UIKit.Stretch(hit.rectTransform, -56f, -56f, 0f, 0f);

            var track = UIKit.MakePanel(root, Theme.Well, trackHeight * 0.5f, "Track");
            SetMiddleStrip(track.rectTransform, trackHeight, 0f);
            var groove = UIKit.MakePanel(track.transform, new Color(1f, 1f, 1f, 0.06f), trackHeight * 0.5f, "Edge");
            UIKit.Stretch(groove.rectTransform, 0f, 0f, trackHeight - 4f, 0f);

            var fillArea = UIKit.MakeRect("FillArea", root);
            SetMiddleStrip(fillArea, trackHeight, trackHeight * 0.5f);
            var fill = UIKit.MakePanel(fillArea, Theme.Gold, trackHeight * 0.5f, "Fill");
            var fillRt = fill.rectTransform;
            fillRt.anchorMin = new Vector2(0f, 0f);
            fillRt.anchorMax = new Vector2(0f, 1f);
            fillRt.pivot = new Vector2(0.5f, 0.5f);
            fillRt.sizeDelta = new Vector2(trackHeight, 0f);
            fillRt.anchoredPosition = Vector2.zero;
            var shine = UIKit.MakePanel(fill.transform, new Color(1f, 1f, 1f, 0.35f), 6f, "Shine");
            UIKit.Stretch(shine.rectTransform, 10f, 10f, 5f, trackHeight - 12f);

            // Topuzun yolu dolguyla aynı genişlikte ve topuz boyunda: Slider topuzu bu alanda dikeyde gerer
            // (çapa y: 0..1), yatayda değere göre kaydırır. Böylece topuzun ortası hep dolgunun ucundadır.
            const float knobSize = 104f;
            var handleArea = UIKit.MakeRect("HandleArea", root);
            SetMiddleStrip(handleArea, knobSize, trackHeight * 0.5f);
            var knob = UIKit.MakeArt(handleArea, "UI/knob", "Knob");
            knob.raycastTarget = true;
            var knobRt = knob.rectTransform;
            knobRt.anchorMin = new Vector2(0f, 0f);
            knobRt.anchorMax = new Vector2(0f, 1f);
            knobRt.pivot = new Vector2(0.5f, 0.5f);
            knobRt.sizeDelta = new Vector2(knobSize, 0f);
            knobRt.anchoredPosition = Vector2.zero;

            var slider = root.gameObject.AddComponent<Slider>();
            slider.fillRect = fillRt;
            slider.handleRect = knobRt;
            slider.targetGraphic = knob;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = Mathf.Max(0, count - 1);
            slider.wholeNumbers = true;
            var colors = slider.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.88f, 0.88f, 0.88f, 1f);
            slider.colors = colors;
            slider.value = start;
            return slider;
        }

        /// <summary>Ebeveyninin dikey ortasında, tam genişlikte (inset kadar içeride) ince şerit.</summary>
        private static void SetMiddleStrip(RectTransform rt, float height, float inset)
        {
            rt.anchorMin = new Vector2(0f, 0.5f);
            rt.anchorMax = new Vector2(1f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(-2f * inset, height);
            rt.anchoredPosition = Vector2.zero;
        }

        /// <summary>Kaydırma yolunun altındaki işaretler: müşterinin teklifi, piyasa değeri, etiket.</summary>
        private static void SliderMarkers(RectTransform panel, Negotiation n, List<long> prices)
        {
            long lo = prices[0], hi = prices[prices.Count - 1];
            var placed = new List<float>();

            Action<float, string, string, Color> mark = (x, icon, text, color) =>
            {
                foreach (float other in placed)
                    if (Mathf.Abs(other - x) < 190f) return; // üst üste binmesin
                placed.Add(x);
                var col = UIKit.MakeRect("Marker", panel);
                UIKit.PlaceTL(col, x - 110f, TrackTop + 46f, 220f, 86f);
                var tick = UIKit.MakePanel(col, color, 3f, "Tick");
                UIKit.PlaceTop(tick.rectTransform, 0f, 0f, 6f, 24f);
                var row = UIKit.MakeRect("Label", col);
                UIKit.PlaceTop(row, 0f, 30f, 220f, 44f);
                var h = UIKit.HStack(row.gameObject, 6f, 0, TextAnchor.MiddleCenter);
                h.childControlHeight = false;
                if (!string.IsNullOrEmpty(icon)) UIKit.MakeIcon(row, icon, 40f, color);
                var label = UIKit.MakeBold(row, text, 28, color, TextAnchor.MiddleCenter);
                UIKit.FitTextHeight(label, 28);
            };

            Func<long, float> xOf = p => hi > lo
                ? Mathf.Lerp(TrackLeft, TrackRight, Mathf.Clamp01((float)(p - lo) / (hi - lo)))
                : TrackLeft;

            long market = n.Customer.MarketValue;
            if (n.PlayerBuys)
            {
                mark(TrackRight, "chat", Money.Digits(n.Offer), Theme.TextSoft);
                mark(TrackLeft, null, Money.Digits(lo), Theme.TextDim);
                if (n.IsTrade && n.TradeLabel > lo && n.TradeLabel < hi) mark(xOf(n.TradeLabel), "swap", "başa baş", Theme.TextSoft);
                if (market >= lo && market <= hi) mark(xOf(market), "search", Money.Digits(market), Theme.TextSoft);
            }
            else
            {
                mark(TrackLeft, "chat", Money.Digits(n.Offer), Theme.TextSoft);
                if (hi == n.ListPrice) mark(TrackRight, "tag", Money.Digits(hi), Theme.TextSoft);
                else mark(TrackRight, null, Money.Digits(hi), Theme.TextDim);
                if (market > lo && market < hi) mark(xOf(market), "search", Money.Digits(market), Theme.TextSoft);
            }
        }

        // ------------------------------------------------------------------
        //  Sonuç
        // ------------------------------------------------------------------

        private void BuildOutcome(ScreenHost host, Negotiation n)
        {
            var g = Game;
            var customer = n.Customer;
            RectTransform back, front;
            Scene(host, out back, out front, n);

            PlaceCustomer(back, customer, n.ThiefRevealed ? Expression.Annoyed : n.IsVisit && n.OddAnswer >= 0
                ? Face(n.Odd.Replies[n.OddAnswer].Mood) : OutcomeExpression(n.State));
            IdentityTags(back, n, 698f);
            if (!string.IsNullOrEmpty(n.Line)) SpeechBubble(back, customer.Name, n.Line, 0, null, SubtitleOf(n));

            bool stolen = n.ThiefRevealed && customer.Watch != null && g.FindWatch(customer.Watch.id) == null;
            if (customer.Watch != null && !stolen)
            {
                WatchOnCounter(front, customer.Watch);
                InfoCard(front, customer.Watch, 0);
                if (n.State == DealState.Deal)
                    Stamp(front, n.Wrapped ? "PAKETLENDİ" : n.IsTrade ? "TAKAS" : n.IsPickup ? "TESLİM" : n.IsService ? "SERVİSTE"
                        : n.PlayerBuys ? "ALINDI" : "SATILDI");
            }
            else
            {
                WatchOnCounter(front, null);
            }
            DistrictChips(host, n);

            string status, icon;
            Color color;
            switch (n.State)
            {
                case DealState.Deal:
                    status = "ANLAŞTINIZ!";
                    icon = "check";
                    color = Theme.Positive;
                    break;
                case DealState.Left:
                    status = "MÜŞTERİ KIZIP GİTTİ";
                    icon = "x";
                    color = Theme.Negative;
                    break;
                case DealState.NoMatch:
                    status = "ELİ BOŞ GİTTİ";
                    icon = "search";
                    color = Theme.Warning;
                    break;
                case DealState.Visited:
                    status = "GELDİĞİ GİBİ GİTTİ";
                    icon = "chat";
                    color = Theme.Gold;
                    break;
                default:
                    status = "MÜŞTERİ AYRILDI";
                    icon = "info";
                    color = Theme.PanelBorder;
                    break;
            }
            if (n.IsPickup)
            {
                switch (n.State)
                {
                    case DealState.Deal:
                        status = "SAATİNİ TESLİM ETTİN";
                        icon = "check";
                        color = Theme.Positive;
                        break;
                    case DealState.Rejected:
                        status = "YARINA KALDI";
                        icon = "calendar";
                        color = Theme.Warning;
                        break;
                    case DealState.Left:
                        status = "SAATİNİ BİTMEDEN ALDI";
                        icon = "x";
                        color = Theme.Negative;
                        break;
                }
            }
            else if (n.IsService && n.State == DealState.Deal)
            {
                status = "SERVİSE ALINDI";
                icon = "wrench";
            }
            if (n.ThiefRevealed)
            {
                status = stolen ? "YANKESİCİ KAÇTI!" : "YANKESİCİ ATLATILDI";
                icon = "mask";
                color = stolen ? Theme.Negative : Theme.Positive;
            }

            var panel = UIKit.MakeBottomPanel(host.Root, 0f, 420f);
            var banner = UIKit.MakeRow(panel, 18f);
            var badge = UIKit.MakeCircle(banner, color, "Badge");
            UIKit.FixedSize(badge.gameObject, 84f, 84f);
            var badgeIcon = UIKit.MakeIcon(badge.transform, icon, 52f, Theme.Text);
            UIKit.Place(badgeIcon.rectTransform, 52f, 52f);
            var title = UIKit.MakeLabel(banner, status, Theme.FontTitle, Theme.TextWarm, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.AddShadow(title);
            UIKit.SetLayout(title.gameObject, flexibleWidth: 1f);

            if (!string.IsNullOrEmpty(n.ResultText))
                UIKit.MakeLabel(panel, n.ResultText, 36, Theme.TextSoft, TextAnchor.MiddleLeft, FontStyle.Bold);
            if (n.State == DealState.NoMatch && n.Browse != null)
            {
                UIKit.MakeLabel(panel, "Gösterdiğin saat: " + n.Browse.Shown.Count + "  ·  Bütçesi: ~" +
                                       Money.Format(Money.RoundNice(customer.Budget)), Theme.FontSmall, Theme.TextMuted);
            }
            else if (n.State == DealState.NoMatch && !n.IsTrade)
            {
                string wanted = customer.StoryModel != null ? customer.StoryModel.FullName + " ya da benzeri"
                    : Catalog.TierName(customer.Tier) + " saat";
                UIKit.MakeLabel(panel, "Aradığı: " + wanted + "  ·  Bütçesi: ~" +
                                       Money.Format(customer.Budget), Theme.FontSmall, Theme.TextMuted);
            }

            if (g.LastGarnish > 0)
                UIKit.MakeWarning(panel, "Haciz kesintisi: bu satıştan " + Money.Format(g.LastGarnish) + " bankaya gitti. Kalan borç " +
                                         Money.Format(g.State.bankDebt) + ".", Theme.NegativeText, "bank");
            if (g.CanGiftWrap) GiftWrapRow(panel, n);

            bool more = g.HasMoreCustomers;
            var next = UIKit.MakeButton(panel, more ? "SONRAKİ MÜŞTERİ" : "GÜNÜ BİTİR", ButtonStyle.Gold, Act(g.NextCustomer),
                more ? "people" : "moon", Theme.ButtonHeight, 48);
            if (more)
            {
                Tutorial.Tag(next, "shop.next");
                Tutorial.Offer("next_customer", TutorialStep.Tap("shop.next", "Sıradakini çağır"));
            }
        }

        /// <summary>Hediye arayan müşteriye satış sonrası: kurdeleli paket (kutu gerekir).</summary>
        private void GiftWrapRow(RectTransform panel, Negotiation n)
        {
            var g = Game;
            long bonus = ShopGame.GiftWrapBonus(n.FinalPrice);
            var row = UIKit.MakeRow(panel, 14f, true);
            if (g.State.giftBoxes <= 0)
            {
                var buy = UIKit.MakeButton(row, "KUTU AL (" + ShopGame.GiftBoxPack + ")", ButtonStyle.Dark, Act(g.BuyGiftBoxes), "box", 104f, 30,
                    Money.Format(ShopGame.GiftBoxPackCost));
                UIKit.SetLayout(buy.gameObject, flexibleWidth: 1f);
                UIKit.SetInteractable(buy, g.State.money >= ShopGame.GiftBoxPackCost);
            }
            var wrap = UIKit.MakeButton(row, "HEDİYE PAKETİ", ButtonStyle.Green, Act(g.GiftWrap), "gift", 104f, 34,
                "+" + Money.Format(bonus) + "  ·  kutu: " + g.State.giftBoxes);
            UIKit.SetLayout(wrap.gameObject, flexibleWidth: 2f);
            UIKit.SetInteractable(wrap, g.State.giftBoxes > 0);
        }

        private const float TagsLeft = -520f;

        /// <summary>Müşterinin üstündeki etiketler: ünlü, tanıdık, hediye arıyor.</summary>
        private static void IdentityTags(RectTransform back, Negotiation n, float top)
        {
            var c = n.Customer;
            var tags = new List<KeyValuePair<string, string>>();
            var colors = new List<Color>();
            if (c.Celebrity != null)
            {
                tags.Add(new KeyValuePair<string, string>("crown", "ÜNLÜ  ·  " + UIKit.UpperTr(c.Celebrity.Title)));
                colors.Add(Theme.Hex(0x7A3FA0));
            }
            else if (c.IsRegular)
            {
                tags.Add(new KeyValuePair<string, string>(c.HatesYou ? "mood0" : c.LikesYou ? "heart" : "people",
                    c.HatesYou ? "TANIDIK  ·  KÜS" : c.LikesYou ? "TANIDIK  ·  MEMNUN" : "TANIDIK"));
                colors.Add(c.HatesYou ? Theme.Hex(0x8A2E2E) : Theme.Hex(0x2E6B4A));
            }
            if (n.IsVisit && n.IsOpen)
            {
                tags.Add(new KeyValuePair<string, string>("chat", "BİR ŞEY SORACAK"));
                colors.Add(Theme.Hex(0x6B4A8A));
            }
            if (n.Browsing)
            {
                tags.Add(new KeyValuePair<string, string>("search", "KARARSIZ"));
                colors.Add(Theme.Hex(0x8A6A2E));
            }
            else if (c.Story != null && c.StoryModel != null)
            {
                tags.Add(new KeyValuePair<string, string>("search",
                    c.StoryModel.IsBranded ? UIKit.UpperTr(c.StoryModel.Brand) + " ARIYOR" : "BELLİ BİR SAAT ARIYOR"));
                colors.Add(Theme.Hex(0x8A6A2E));
            }
            if (n.IsTrade)
            {
                tags.Add(new KeyValuePair<string, string>("swap", "TAKAS İSTİYOR"));
                colors.Add(Theme.Hex(0x2F6F8F));
            }
            if (n.IsService)
            {
                tags.Add(new KeyValuePair<string, string>("wrench", n.IsPickup ? "SAATİNİ ALMAYA GELDİ" : "SERVİS İSTİYOR"));
                colors.Add(Theme.Hex(0x56702F));
            }
            if (c.Gift && !n.PlayerBuys)
            {
                tags.Add(new KeyValuePair<string, string>("gift", "HEDİYE ARIYOR"));
                colors.Add(Theme.Hex(0xB2456E));
            }
            if (tags.Count == 0) return;

            // Etiketler soldan başlar ve balona varmadan biter; sığmayan etiket bir üst satıra geçer.
            RectTransform row = null;
            float used = 0f, y = top;
            for (int i = 0; i < tags.Count; i++)
            {
                float w = tags[i].Value.Length * 17f + 84f;
                if (row == null || used + w > BubbleLeft - TagsLeft - 16f)
                {
                    if (row != null) y = Mathf.Max(y, 698f) + 64f;
                    row = UIKit.MakeRect("IdentityTags", back);
                    var h = UIKit.HStack(row.gameObject, 10f, 0, TextAnchor.MiddleLeft);
                    h.childControlHeight = false;
                    h.childForceExpandWidth = false;
                    UIKit.FitContent(row.gameObject, true, false);
                    UIKit.PlaceBottom(row, TagsLeft, y, 0f, 54f, new Vector2(0f, 1f));
                    used = 0f;
                }
                used += w + 10f;
                var tag = UIKit.MakeTag(row, tags[i].Value, colors[i], Theme.Text, 24, 54f, tags[i].Key);
                UIKit.FitContent(tag.gameObject, true, false);
                UIKit.AddShadow(tag.GetComponent<Image>(), new Color(0f, 0f, 0f, 0.35f), 4f);
            }
        }

        // ------------------------------------------------------------------
        //  Servis: saatini almaya gelen müşteri
        // ------------------------------------------------------------------

        private void BuildPickup(ScreenHost host, Negotiation n)
        {
            var g = Game;
            var customer = n.Customer;
            var v = n.Service;
            var job = v.Job;
            RectTransform back, front;
            Scene(host, out back, out front, n);
            var face = v.Delivered || job.Ready ? Expression.Happy : job.delays > 0 ? Expression.Annoyed : Expression.Neutral;
            PlaceCustomer(back, customer, face);
            IdentityTags(back, n, 698f);
            SpeechBubble(back, customer.Name, n.Line, 0, null, customer.Subtitle);
            WatchOnCounter(front, job.watch);
            InfoCard(front, job.watch, 0, 0, "Ücret " + Money.Format(v.Delivered ? v.Paid : job.fee), "coin", Theme.Hex(0x2E7D46));
            if (v.Delivered) Stamp(front, "TESLİM");
            DistrictChips(host, n);

            var panel = UIKit.MakeBottomPanel(host.Root, 0f, PanelHeight, 36, 16);
            var title = UIKit.MakeRow(panel, 16f);
            UIKit.MakeIcon(title, v.Delivered ? "check" : "wrench", 60f, Theme.GoldLight);
            var t = UIKit.MakeLabel(title, v.Delivered ? "Saatini teslim ettin" : "Saatini almaya geldi", Theme.FontTitle, Theme.TextWarm,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.AddShadow(t);

            if (!v.Delivered)
            {
                UIKit.MakeWarning(panel, job.Ready
                        ? "Hazır: " + Services.WorkText(job.work) + " bitti."
                        : "Bitmedi! Kalan iş: " + Repairs.Names(job.Remaining).ToLowerInvariant() + ".",
                    job.Ready ? Theme.PositiveText : Theme.Warning, job.Ready ? "check" : "wrench");
                var info = UIKit.MakeLabel(panel, "Ücret " + Money.Format(job.fee) +
                                                  (job.delays > 0 ? "  ·  " + job.delays + " kez ertelendi" : "") +
                                                  (job.watch.craft >= Services.TipCraft ? "  ·  iyi işe bahşiş verir" : ""), 26, Theme.TextMuted);
                info.horizontalOverflow = HorizontalWrapMode.Wrap;

                var buttons = UIKit.MakeRow(panel, 16f, true);
                if (job.Ready)
                {
                    var give = UIKit.MakeButton(buttons, "TESLİM ET", ButtonStyle.Green, Act(g.DeliverService), "check", 120f, 44,
                        "ücreti al: " + Money.Format(job.fee));
                    UIKit.SetLayout(give.gameObject, flexibleWidth: 1f);
                    return;
                }
                int id = job.watch.id;
                var fix = UIKit.MakeButton(buttons, "HEMEN YAP", ButtonStyle.Gold, () => RepairWorkshop.Open(Ui, id, GameUI.Place.Shop),
                    "wrench", 120f, 34, "müşteri bekler");
                UIKit.SetLayout(fix.gameObject, flexibleWidth: 1f);
                var later = UIKit.MakeButton(buttons, "YARINA KALSIN", ButtonStyle.Dark, Act(g.PostponeService), "calendar", 120f, 30,
                    "ücret -%" + Mathf.RoundToInt((float)Services.LateDiscount * 100f) + " · itibar -" + Services.LateReputation);
                UIKit.SetLayout(later.gameObject, flexibleWidth: 1f);
                UIKit.SetInteractable(later, g.CanPostponeService);
                var asIs = UIKit.MakeButton(buttons, "OLDUĞU GİBİ VER", ButtonStyle.Red, Act(g.ReturnServiceUnfinished), "x", 120f, 28,
                    "ücret yok · itibar -" + Services.ReturnReputation);
                UIKit.SetLayout(asIs.gameObject, flexibleWidth: 1f);
                return;
            }

            if (!string.IsNullOrEmpty(n.ResultText))
            {
                var r = UIKit.MakeLabel(panel, n.ResultText, 28, Theme.TextSoft, TextAnchor.MiddleLeft, FontStyle.Bold);
                r.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
            if (g.LastGarnish > 0)
                UIKit.MakeWarning(panel, "Haciz kesintisi: bu ücretten " + Money.Format(g.LastGarnish) + " bankaya gitti.", Theme.NegativeText, "bank");
            var row = UIKit.MakeRow(panel, 16f, true);
            if (g.CanOfferNewWatch)
            {
                int pct = Mathf.RoundToInt((float)g.UpsellChance * 100f);
                var offer = UIKit.MakeButton(row, "YENİSİNE BAKAR MISINIZ?", ButtonStyle.Gold, Act(g.OfferNewWatch), "watch", 120f, 30,
                    "saati eskimiş · ikna şansı ~%" + pct);
                UIKit.SetLayout(offer.gameObject, flexibleWidth: 1.5f);
            }
            var bye = UIKit.MakeButton(row, "UĞURLA", ButtonStyle.Green, Act(g.SeeOffService), "check", 120f, 40, "güle güle kullansın");
            UIKit.SetLayout(bye.gameObject, flexibleWidth: 1f);
        }

        /// <summary>Toptancıdan malzeme alıp dönünce bakım penceresi yeniden açılır.</summary>
        public override void AfterLayout(ScreenHost host)
        {
            RepairWorkshop.ResumeOn(Ui, GameUI.Place.Shop);
        }

        // ------------------------------------------------------------------
        //  "Bir takıp bakabilir miyim?"
        // ------------------------------------------------------------------

        private void BuildTryOn(ScreenHost host, Negotiation n)
        {
            var g = Game;
            var customer = n.Customer;
            RectTransform back, front;
            Scene(host, out back, out front, n);
            PlaceCustomer(back, customer, Expression.Happy);
            IdentityTags(back, n, 698f);
            SpeechBubble(back, customer.Name, n.Line, 0, null, customer.Subtitle);
            WatchOnCounter(front, customer.Watch);
            InfoCard(front, customer.Watch, n.ListPrice);
            DistrictChips(host, n);

            var panel = UIKit.MakeBottomPanel(host.Root, 0f, PanelHeight, 36, 16);
            var title = UIKit.MakeRow(panel, 16f);
            UIKit.MakeIcon(title, "watch", 60f, Theme.GoldLight);
            var t = UIKit.MakeLabel(title, "Saati takıp denemek istiyor", Theme.FontTitle, Theme.TextWarm, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.AddShadow(t);
            UIKit.MakeLabel(panel, n.Tells.Count > 0 ? "Gözüne çarpanlar:" : "Gözüne bir tuhaflık çarpmadı.", 28, Theme.TextMuted);
            foreach (int i in n.Tells)
                if (i >= 0 && i < Security.Tells.Length)
                    UIKit.MakeWarning(panel, Security.Tells[i], Theme.Warning, "search");
            var hint = UIKit.MakeLabel(panel, "Yankesici saati takınca kaçar. Şüphelenirsen geri iste. Dürüst müşteri denerse memnun olur." +
                                              (g.SecurityLevel > 0 ? " Alarmın kaçanı yakalayabilir." : ""), 28, Theme.TextSoft);
            hint.horizontalOverflow = HorizontalWrapMode.Wrap;

            var buttons = UIKit.MakeRow(panel, 16f, true);
            var back2 = UIKit.MakeButton(buttons, "BİR BAKAYIM", ButtonStyle.Red, Act(g.TakeBackWatch), "x", 120f, 38, "saati geri al");
            UIKit.SetLayout(back2.gameObject, flexibleWidth: 1f);
            var ok = UIKit.MakeButton(buttons, "DENESİN", ButtonStyle.Green, Act(g.LetTryOn), "check", 120f, 40, "bileğine taksın");
            UIKit.SetLayout(ok.gameObject, flexibleWidth: 1f);
        }

        /// <summary>Saatin üstüne yamuk basılmış damga ("SATILDI" / "ALINDI").</summary>
        private static void Stamp(RectTransform front, string text)
        {
            var color = Theme.Hex(0x2E9E55);
            var stamp = UIKit.MakePanel(front, new Color(1f, 1f, 1f, 0.12f), 18f, "Stamp");
            UIKit.MakeOutline(stamp.transform, color, 18f);
            var inner = UIKit.MakeOutline(stamp.transform, color, 14f, "Inner");
            UIKit.Stretch(inner.rectTransform, 8f, 8f, 8f, 8f);
            UIKit.PlaceBottom(stamp.rectTransform, 270f, 150f, 300f, 104f, new Vector2(0.5f, 0.5f));
            stamp.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 12f);
            var label = UIKit.MakeBold(stamp.transform, text, 52, color, TextAnchor.MiddleCenter);
            UIKit.Stretch(label.rectTransform);
        }

        private void BuildNoCustomersLeft(ScreenHost host)
        {
            RectTransform back, front;
            Scene(host, out back, out front);
            WatchOnCounter(front, null);
            DistrictChips(host, null);

            var panel = UIKit.MakeBottomPanel(host.Root, 0f, 420f);
            var t = UIKit.MakeLabel(panel, "Bugünkü müşteriler bitti", Theme.FontTitle, Theme.TextWarm, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.AddShadow(t);
            UIKit.MakeLabel(panel, "Dükkânı kapatıp günün hesabını görelim.", Theme.FontBody, Theme.TextMuted);
            UIKit.MakeButton(panel, "GÜNÜ BİTİR", ButtonStyle.Gold, Act(Game.CloseDay), "moon", Theme.ButtonHeight, 48);
        }

        // ------------------------------------------------------------------
        //  Sabah
        // ------------------------------------------------------------------

        private void BuildMorning(ScreenHost host)
        {
            var g = Game;
            var district = g.ActiveDistrict;
            RectTransform back, front;
            Scene(host, out back, out front);
            DistrictChips(host, null);

            // Kapalı tabelası ve ipucu notu (koleksiyoner ya da usta geldiyse o konuşur)
            bool bank = g.CollectorVisitToday || g.SeizureToday; // bankanın tahsilat görevlisi her şeyden önce konuşur
            var offer = bank ? null : g.OfferedOrder;
            bool master = !bank && offer == null && g.MasterVisitToday;
            var guest = bank || offer != null || master ? Guest.None : MorningGuest(g);
            if (bank)
            {
                CollectorScene(back, front, g);
            }
            else if (offer != null)
            {
                var collector = new Customer { Index = -1, Name = offer.name, Female = offer.female, Look = offer.look, Tier = offer.MinTier };
                PlaceCustomer(back, collector, Expression.Happy);
                SpeechBubble(back, offer.name + "  ·  Koleksiyoner", Orders.Request(offer), 0);
            }
            else if (master)
            {
                PlaceCustomer(back, Contests.Master(), Expression.Happy);
                SpeechBubble(back, Contests.MasterName + "  ·  Usta", "Evlat, çayı koydum, tezgâhım boş. Bir saat var, derdini sen bul bakalım!", 0);
            }
            else if (guest != Guest.None) GuestScene(back, guest);
            else
            {
                var sign = UIKit.MakeArt(back, "Shop/sign_closed", "Sign");
                UIKit.PlaceBottom(sign.rectTransform, -300f, 372f, 320f, 253f);
                MorningNote(back, g);
            }
            WatchOnCounter(front, null);

            var panel = UIKit.MakeBottomPanel(host.Root, 0f, PanelHeight, 36, 20);

            var header = UIKit.MakeRow(panel, 20f);
            var weather = g.TodayWeather;
            UIKit.MakeIcon(header, Calendar.WeatherIcon(weather), 72f, WeatherColor(weather));
            var col = UIKit.MakeColumn(header, 0f);
            UIKit.MakeBold(col, "GÜN " + g.State.day + "  ·  " + UIKit.UpperTr(Calendar.DateText(g.State.day)) + " " +
                                UIKit.UpperTr(g.WeekdayName) + "  ·  " + UIKit.UpperTr(Calendar.WeatherName(weather)), 28, Theme.Gold);
            var name = UIKit.MakeLabel(col, district.Name, 48, Theme.TextWarm, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.AddShadow(name);

            if (bank)
            {
                CollectorPanel(panel, g);
                return;
            }
            if (offer != null)
            {
                OrderOffer(panel, offer);
                Tutorial.Tag(UIKit.MakeButton(panel, "DÜKKÂNI AÇ", ButtonStyle.Dark, Act(g.StartDay), "shop", 100f, 40,
                    "cevap vermezsen koleksiyoner gider"), "shop.open");
                return;
            }
            if (master)
            {
                ExamOffer(panel);
                Tutorial.Tag(UIKit.MakeButton(panel, "DÜKKÂNI AÇ", ButtonStyle.Dark, Act(g.StartDay), "shop", 100f, 40, "cevap vermezsen usta gider"), "shop.open");
                return;
            }
            if (guest != Guest.None)
            {
                GuestPanel(panel, guest);
                return;
            }
            if (g.CompetitionToday || g.CompetitionRunning)
            {
                CompetitionOffer(panel);
                Tutorial.Tag(UIKit.MakeButton(panel, "DÜKKÂNI AÇ", ButtonStyle.Dark, Act(g.StartDay), "shop", 100f, 40,
                    g.CompetitionRunning ? "kupayı bitirmeden açarsan derece alamazsın" : "kupa yalnız bu sabah"), "shop.open");
                return;
            }
            if (g.ShowToday || g.ShowRunning || g.BrandToday || g.BrandRunning)
            {
                ShowOffer(panel, g.BrandToday || g.BrandRunning);
                Tutorial.Tag(UIKit.MakeButton(panel, "DÜKKÂNI AÇ", ButtonStyle.Dark, Act(g.StartDay), "shop", 100f, 40,
                    g.ShowRunning || g.BrandRunning ? "yayını bitirmeden açarsan ödül yok" : "yayın yalnız bu sabah"), "shop.open");
                return;
            }
            TodayLine(panel, g);
            var robbery = g.TodayRobbery;
            if (robbery != null)
                UIKit.MakeButton(panel, "KAMERA KAYDINI İZLE", ButtonStyle.Dark, () => OpenFootage(robbery), "camera", 96f, 34,
                    robbery.EmptyHanded ? "gece hırsız girdi, eli boş gitti" : "gece hırsız girdi: " + robbery.taken.Count + " saat gitti");
            LoanWarning(panel, g);
            if (g.ShortTonight)
                UIKit.MakeWarning(panel, "Bu akşam " + Money.Format(g.DueTonight) + " ödenecek (kira, maaş); kasan ve hesabın yetmiyor! " +
                                         "Gün bitmeden saat sat ya da bankadan kredi çek, yoksa İFLAS edersin.", Theme.NegativeText);

            var tiles = UIKit.MakeRow(panel, 14f, true);
            UIKit.MakeTile(tiles, "cabinet", Theme.TextSoft, g.StockCount + "/" + g.DisplayCapacity, "vitrindeki saat",
                124f, 40, g.InventoryFull ? Theme.Warning : Theme.Text);
            string range = g.TodayCustomersMin == g.TodayCustomersMax
                ? g.TodayCustomersMin.ToString()
                : g.TodayCustomersMin + "-" + g.TodayCustomersMax;
            UIKit.MakeTile(tiles, "people", Theme.TextSoft, range, "beklenen müşteri");
            UIKit.MakeTile(tiles, "coin", null, "-" + Money.Digits(g.RentDueThisWeek),
                g.DaysToRent == 0 ? "kira bu akşam" : "kira " + g.DaysToRent + " gün sonra", 124f, 40, Theme.NegativeText);
            if (g.State.shops.Count > 1)
                UIKit.MakeTile(tiles, "arrowup", Theme.PositiveText, "+" + Money.Digits(g.TotalBranchIncome), "şube geliri",
                    124f, 40, Theme.PositiveText);
            if (g.State.employees.Count > 0)
                UIKit.MakeTile(tiles, "people", Theme.NegativeText, "-" + Money.Digits(g.TotalWages), "maaşlar",
                    124f, 40, Theme.NegativeText);
            DirtRow(panel, g);
            CityLines(panel);

            var last = g.State.lastReport;
            if (last != null && last.day > 0)
            {
                long change = last.moneyEnd - last.moneyStart;
                var y = UIKit.MakeRow(panel, 10f);
                UIKit.MakeLabel(y, "Dün kasa:", Theme.FontSmall, Theme.TextMuted);
                UIKit.MakeBold(y, Money.FormatSigned(change), Theme.FontSmall, Theme.SignColor(change));
            }

            if (g.ServiceDueNotReady.Count > 0)
                UIKit.MakeWarningAction(panel, g.ServiceDueNotReady.Count + " müşteri saati bugün teslim, bakımı bitmedi!", "wrench", Theme.Warning,
                    "BAKIMA GİT", "cabinet", ButtonStyle.Gold, () => Ui.GoTo(GameUI.Place.Cabinet));
            if (g.SecurityLimitsCustomers)
                UIKit.MakeWarningAction(panel, "Güvenlik yetersiz: pahalı saat müşterileri gelmiyor.", "shield", Theme.Warning,
                    "GÜVENLİK", "shield", ButtonStyle.Dark, () => Ui.GoTo(GameUI.Place.Security));
            if (g.InventoryFull)
            {
                bool canGrow = !g.IsMaxed(UpgradeType.Vitrin) && g.State.money >= g.UpgradeCost(UpgradeType.Vitrin);
                UIKit.MakeWarningAction(panel, "Vitrin dolu: müşterilerden saat alamazsın.", "warning", Theme.Warning,
                    canGrow ? "BÜYÜT" : "ETİKETLER", canGrow ? "cabinet" : "tag", canGrow ? ButtonStyle.Gold : ButtonStyle.Dark, () =>
                    {
                        if (canGrow) Ui.Report(g.BuyUpgrade(UpgradeType.Vitrin));
                        else Ui.GoTo(GameUI.Place.Cabinet);
                    }, canGrow ? "+1 yer · " + Money.Format(g.UpgradeCost(UpgradeType.Vitrin)) : "ucuzlat, satılsın");
            }
            if (g.StockCount == 0)
                UIKit.MakeWarningAction(panel, "Vitrin boş: alıcılar eli boş döner.", "warning", Theme.Warning,
                    "TOPTANCI", "truck", ButtonStyle.Gold, () => SupplierScreen.OpenWatches(Ui));

            Tutorial.Tag(UIKit.MakeButton(panel, "DÜKKÂNI AÇ", ButtonStyle.Gold, Act(g.StartDay), "shop", Theme.ButtonHeight, 52), "shop.open");
        }

        /// <summary>
        /// Duvardaki not: günün olayı varsa onu (yağmur, maaş günü, turist kafilesi, hafta sonu kalabalığı...),
        /// yoksa bir ipucu yazar.
        /// </summary>
        /// <summary>Koleksiyonerin teklifi: şartlar, ödül, süre ve KABUL ET / İSTEMEM.</summary>
        // ------------------------------------------------------------------
        //  Bankanın tahsilat görevlisi (kredi vadesi geçince)
        // ------------------------------------------------------------------

        /// <summary>Takım elbiseli görevli tezgâhın arkasında, çantası tezgâhın üstünde; ne dediği balonda.</summary>
        private void CollectorScene(RectTransform back, RectTransform front, ShopGame g)
        {
            var s = g.State;
            var man = new Customer { Index = -3, Name = Bank.CollectorName, Female = false, Look = Bank.CollectorLook, Tier = WatchTier.Premium };
            bool seized = g.SeizureToday;
            PlaceCustomer(back, man, seized ? Expression.Annoyed : Expression.Neutral);
            string line;
            if (!seized)
            {
                line = "İyi günler, " + Bank.AppName + "'tan geliyorum. Kredinizin " + Bank.LoanDays + " günlük vadesi doldu, borcunuz " +
                       Money.Format(s.bankDebt) + ". Borcunuzu ödemeniz lazım: size " + Bank.CollectorGraceDays +
                       " gün süre veriyorum. Ödemezseniz borç kadar saatinize el koymak zorunda kalırım.";
            }
            else
            {
                string taken = s.seizedWatches.Count == 0 ? "Vitrinde alacak saat bile yok."
                    : s.seizedWatches.Count <= 3 ? string.Join(", ", s.seizedWatches) + " saatlerini borca karşılık alıyorum."
                    : s.seizedWatches.Count + " saatinizi borca karşılık alıyorum.";
                line = "Size süre vermiştim. " + taken + (s.bankDebt > 0
                    ? " Kalan " + Money.Format(s.bankDebt) + " için borç bitene kadar her satışınızın yarısını keseceğiz."
                    : " Borcunuz kapandı. İyi günler.");
            }
            SpeechBubble(back, Bank.CollectorName + "  ·  " + Bank.AppName, line, 0);

            var bag = UIKit.MakeArt(front, "Shop/briefcase", "Briefcase");
            bag.raycastTarget = false;
            UIKit.PlaceBottom(bag.rectTransform, -260f, -36f, 270f, 207f);
        }

        /// <summary>Görevli geldiği sabah alt panel: borç, süre ve hemen ödeme düğmesi.</summary>
        private void CollectorPanel(RectTransform panel, ShopGame g)
        {
            var s = g.State;
            var title = UIKit.MakeRow(panel, 14f);
            UIKit.MakeIcon(title, "bank", 56f, Theme.NegativeText);
            UIKit.MakeBold(title, g.SeizureToday ? "HACİZ" : "TAHSİLAT  ·  " + Bank.CollectorGraceDays + " GÜN SÜRE", 30, Theme.NegativeText);
            var tiles = UIKit.MakeRow(panel, 14f, true);
            UIKit.MakeTile(tiles, "warning", Theme.NegativeText, Money.Format(s.bankDebt), "kalan borç", 112f, 38, Theme.NegativeText);
            if (g.SeizureToday)
                UIKit.MakeTile(tiles, "cabinet", Theme.TextSoft, s.seizedWatches.Count + " saat", "el konuldu (" + Money.Format(s.today.seized) + ")", 112f, 38);
            else
                UIKit.MakeTile(tiles, "calendar", Theme.TextSoft, "Gün " + g.CollectorDeadline, "son ödeme", 112f, 38);
            UIKit.MakeTile(tiles, "coin", null, Money.Format(s.money), "kasan", 112f, 38);

            if (s.bankDebt > 0)
            {
                var pay = UIKit.MakeButton(panel, "BORCU ÖDE", ButtonStyle.Gold, Act(() => g.Repay(s.bankDebt)), "bank", 100f, 40,
                    s.money >= s.bankDebt ? Money.Format(s.bankDebt) : "kasan yetmiyor: saat sat, sonra telefondan öde");
                UIKit.SetInteractable(pay, s.money >= s.bankDebt);
            }
            Tutorial.Tag(UIKit.MakeButton(panel, "DÜKKÂNI AÇ", ButtonStyle.Dark, Act(g.StartDay), "shop", 100f, 40,
                s.bankDebt > 0 && !g.SeizureToday ? "ödemezsen gün " + (g.CollectorDeadline + 1) + " sabahı haciz" : null), "shop.open");
        }

        /// <summary>Sabah panelinde kredi uyarısı: vade yaklaşıyor, görevlinin süresi işliyor ya da kesinti sürüyor.</summary>
        private static void LoanWarning(RectTransform panel, ShopGame g)
        {
            var s = g.State;
            if (s.bankDebt <= 0) return;
            string text = null;
            if (s.garnish)
                text = "Haciz sürüyor: kalan borç " + Money.Format(s.bankDebt) + ". Bitene kadar her satışının %" +
                       (int)(Bank.GarnishRatio * 100) + "'sini banka kesiyor.";
            else if (s.collectorDay > 0)
                text = Bank.CollectorName + "'e söz verdin: borç " + Money.Format(s.bankDebt) + ", son gün " +
                       (g.CollectorDeadline == s.day ? "BUGÜN" : "yarın") + ". Ödemezsen saatlerine el konacak!";
            else if (g.LoanDaysLeft <= 3)
                text = "Kredinin vadesine " + (g.LoanDaysLeft <= 0 ? "bugün son gün" : g.LoanDaysLeft + " gün") + ": " +
                       Money.Format(s.bankDebt) + " borcu kapat, yoksa bankanın tahsilat görevlisi gelir.";
            if (text != null) UIKit.MakeWarning(panel, text, Theme.NegativeText, "bank");
        }

        private void OrderOffer(RectTransform panel, CollectorOrder o)
        {
            var g = Game;
            var title = UIKit.MakeRow(panel, 14f);
            UIKit.MakeIcon(title, "star", 56f, Theme.GoldLight);
            var what = UIKit.MakeLabel(title, "ÖZEL SİPARİŞ  ·  " + Orders.Summary(o), 28, Theme.GoldLight, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.SetLayout(what.gameObject, flexibleWidth: 1f);
            var tiles = UIKit.MakeRow(panel, 14f, true);
            UIKit.MakeTile(tiles, "coin", null, Money.Format(o.reward), "ödül", 112f, 38, Theme.PositiveText);
            UIKit.MakeTile(tiles, "calendar", Theme.TextSoft, o.days + " gün", "süre", 112f, 38);
            UIKit.MakeTile(tiles, "star", null, "+" + o.reputation, "itibar", 112f, 38);
            int have = 0;
            foreach (var w in g.State.inventory) if (Orders.Fits(o, w)) have++;
            UIKit.MakeLabel(panel, have > 0 ? "Vitrininde uyan " + have + " saat var: kabul edip hemen vitrinden teslim edebilirsin!"
                : g.OrderHint(o) + " Süre dolarsa itibar -" + Orders.FailReputation + ".", 28,
                have > 0 ? Theme.PositiveText : Theme.TextSoft);
            var buttons = UIKit.MakeRow(panel, 16f, true);
            var no = UIKit.MakeButton(buttons, "İSTEMEM", ButtonStyle.Red, Act(g.DeclineOrder), "x", 110f, 36);
            UIKit.SetLayout(no.gameObject, flexibleWidth: 1f);
            var yes = UIKit.MakeButton(buttons, "KABUL ET", ButtonStyle.Green, Act(g.AcceptOrder), "check", 110f, 40);
            UIKit.SetLayout(yes.gameObject, flexibleWidth: 2f);
        }

        private static Color WeatherColor(Weather w)
        {
            switch (w)
            {
                case Weather.Gunesli: return Theme.Gold;
                case Weather.Yagmurlu: return Theme.Hex(0x8FB4FF);
                case Weather.Karli: return Theme.Hex(0xEAF4FF);
                default: return Theme.TextSoft;
            }
        }

        /// <summary>Sabah panelinde günün tek satırlık özeti: kötü hava, özel gün, fuar, bit pazarı.</summary>
        private static void TodayLine(RectTransform panel, ShopGame g)
        {
            int left = 0;
            var special = g.TodaySpecial;
            SpecialDay season = null;
            if (special == null) season = g.UpcomingGiftDay(out left);
            var weather = g.TodayWeather;
            if (g.PowerCutToday)
                UIKit.MakeWarning(panel, "Elektrik yok: saatlere fenerle bakacaksın. Karanlıkta sahteye dikkat!", Theme.Warning, "bulb");
            else if (special != null)
                UIKit.MakeWarning(panel, "Bugün " + special.Name + "! " + (special.Gift ? "Hediye arayan çok: paket yapmayı unutma (kutu: " +
                                                                           g.State.giftBoxes + ")." : special.Description), Theme.PositiveText, special.Icon);
            else if (season != null)
                UIKit.MakeWarning(panel, season.Name + "'ne " + left + " gün: hediye arayan müşteri çok. Hediye kutun: " + g.State.giftBoxes + ".",
                    Theme.PositiveText, "gift");
            else if (Calendar.IsBad(weather))
                UIKit.MakeWarning(panel, Calendar.WeatherNote(weather), WeatherColor(weather), Calendar.WeatherIcon(weather));
            else if (g.FairOpen)
                UIKit.MakeWarning(panel, "Saat fuarı açık! Haritadan fuara gidip stant stant gez.", Theme.PositiveText, "tent");
            else if (g.FleaOpen)
                UIKit.MakeWarning(panel, "Bit pazarı kuruldu! Haritadan git, belki bir hazine bulursun.", Theme.PositiveText, "search");
            // Vasıtalar: dünkü yat partisi, Cenevre günü
            if (g.PartyToday)
                UIKit.MakeWarning(panel, "Dünkü yat partisi dilden dile: bugün +" + Vehicles.PartyExtraCustomers +
                                         " müşteri, daha çok zengin müşteri ve bir ünlü gelecek.", Theme.PositiveText, "music");
            else if (g.GenevaToday && !g.AtGeneva)
                UIKit.MakeWarning(panel, "Cumartesi: helikopterle Cenevre fuarına uçabilirsin (Sarı Site › Vasıta).", Theme.PositiveText, "tent");
        }

        /// <summary>Usta-çırak sınavı teklifi: ustanın tezgâhına götürür.</summary>
        private void ExamOffer(RectTransform panel)
        {
            var g = Game;
            var reward = g.NextExamReward;
            Faces.Banner(panel, "usta", "USTANIN TEZGÂHI", "Defterin: " + Contests.RankName(g.State.examsPassed) + ", " + g.State.examsPassed + " mühür", 230f, 0.15f);
            UIKit.MakeWarning(panel, "Önce teşhis, sonra tamir. 3 yıldıza mühür ve hediye: " + reward.Name + ".", Theme.TextSoft, reward.Icon);
            var buttons = UIKit.MakeRow(panel, 16f, true);
            var no = UIKit.MakeButton(buttons, "İSTEMEM", ButtonStyle.Red, Act(g.DeclineExam), "x", 110f, 34);
            UIKit.SetLayout(no.gameObject, preferredWidth: 0f, flexibleWidth: 1f);
            var yes = UIKit.MakeButton(buttons, "TEZGÂHA GEÇ", ButtonStyle.Green, () => Ui.GoTo(GameUI.Place.Master), "wrench", 110f, 40);
            UIKit.SetLayout(yes.gameObject, preferredWidth: 0f, flexibleWidth: 1.8f);
        }

        /// <summary>Tamirciler Kupası: salona götürür.</summary>
        private void CompetitionOffer(RectTransform panel)
        {
            var g = Game;
            var last = g.LastChampion;
            Faces.Banner(panel, "yarisma", "TAMİRCİLER KUPASI BUGÜN", last == null ? "Son şampiyon sensin, kupanı koru!" : "Son şampiyon: " + last.FullName);
            var tiles = UIKit.MakeRow(panel, 14f, true);
            UIKit.MakeTile(tiles, "trophy", Theme.GoldLight, Money.Format(g.CompetitionFee * Contests.PrizeMultiplier[0]), "birincinin ödülü", 112f, 34, Theme.GoldLight);
            UIKit.MakeTile(tiles, "coin", null, Money.Format(g.CompetitionFee), g.CompetitionRunning ? "ödendi" : "katılım", 112f, 34,
                g.CompetitionRunning || g.State.money >= g.CompetitionFee ? Theme.Text : Theme.NegativeText);
            UIKit.MakeButton(panel, g.CompetitionRunning ? "KUPAYA DEVAM ET" : "SALONA GİT", ButtonStyle.Green, () => Ui.GoTo(GameUI.Place.Contest), "trophy", 110f, 40,
                g.CompetitionRunning ? Bracket.RoundNames[g.CupRound] + " seni bekliyor" : "sekiz usta, eleme ağacı, tek kupa");
        }

        /// <summary>"Kaç Para Eder?" ya da "Hangi Marka?" yayını: stüdyoya götürür.</summary>
        private void ShowOffer(RectTransform panel, bool brand)
        {
            var g = Game;
            Faces.Banner(panel, brand ? "marka" : "yayin", brand ? BrandShow.Title : PriceShow.Title, PriceShow.Channel + " bu sabah seni canlı yayına çağırıyor");
            var tiles = UIKit.MakeRow(panel, 14f, true);
            UIKit.MakeTile(tiles, "coin", null, Money.Format(g.ShowPrize), "birincinin ödülü", 112f, 34, Theme.GoldLight);
            UIKit.MakeTile(tiles, "people", Theme.PositiveText, "+" + PriceShow.FameCustomers + " müşteri", PriceShow.FameDays + " gün boyunca", 112f, 32);
            UIKit.MakeButton(panel, g.ShowRunning || g.BrandRunning ? "YAYINA DÖN" : "STÜDYOYA GİT", ButtonStyle.Green,
                () => Ui.GoTo(brand ? GameUI.Place.Brand : GameUI.Place.Show), "play", 110f, 40,
                brand ? "markası saklanan beş saati tanı, ücretsiz" : "beş saatin fiyatını tahmin et, ücretsiz");
        }

        private static void MorningNote(RectTransform back, ShopGame g)
        {
            // (Bugün teslim edilecek ama bitmemiş servis işini alt paneldeki "BAKIMA GİT" satırı hatırlatır.)
            int pickups = g.ServiceDueNotReady.Count > 0 ? 0 : g.ServicePickupsToday;
            var news = g.TodayNews;
            if (news.Count > 0)
            {
                var item = news[0];
                Note(back, item.title, item.body + (news.Count > 1 ? " (+" + (news.Count - 1) + " haber telefonda)" : ""),
                    item.bad ? Theme.Hex(0xB23A2E) : Theme.Hex(0x2E7D46));
                return;
            }
            if (pickups > 0)
            {
                Note(back, "SERVİS: " + pickups + " TESLİM", "Bugün " + pickups + " müşteri bakımdaki saatini almaya gelecek. Hepsi hazır!",
                    Theme.Hex(0x2E7D46));
                return;
            }
            var failed = g.FailedToday;
            if (failed != null)
            {
                Note(back, "SİPARİŞ KAÇTI", failed.name + " beklemekten sıkıldı, başka dükkândan aldı. İtibar -" + Orders.FailReputation + ".",
                    Theme.Hex(0xB23A2E));
                return;
            }
            var order = g.ActiveOrder;
            if (order != null)
            {
                int left = order.DaysLeft(g.State.day);
                Note(back, left <= 1 ? "SİPARİŞ: SON GÜN!" : "SİPARİŞ: " + left + " GÜN KALDI",
                    order.name + " bekliyor: " + Orders.Summary(order) + ". " + (g.OrderMatches().Count > 0
                        ? "Uyan saatin var, vitrinden teslim et!" : g.OrderHint(order)),
                    left <= 1 ? Theme.Hex(0xB23A2E) : Theme.Hex(0x8A5A2B));
                return;
            }
            var special = g.TodaySpecial;
            if (special != null)
            {
                Note(back, "BUGÜN: " + UIKit.UpperTr(special.Name), special.Description, Theme.Hex(0x2E7D46));
                return;
            }
            int daysLeft;
            var season = g.UpcomingGiftDay(out daysLeft);
            if (season != null && season.Gift)
            {
                Note(back, UIKit.UpperTr(season.Name) + ": " + daysLeft + " GÜN", "Hediye arayan müşteri çok. Satıştan sonra hediye paketi yap, " +
                                                                           "fazladan para alırsın. Kutular toptancının atölye bölümünde.",
                    Theme.Hex(0xB2456E));
                return;
            }
            if (g.FairOpen)
            {
                Note(back, "SAAT FUARI AÇIK", "Bu hafta sonu fuar var! Haritadan git: İsviçre, Japon, vintage stantları ve ucuz malzeme.",
                    Theme.Hex(0x2E7D46));
                return;
            }
            if (g.FleaOpen)
            {
                Note(back, "BİT PAZARI KURULDU", "Pazar sabahı bit pazarı var. Yakından bakma hakkın sınırlı: hurdayla hazineyi ayırt et!",
                    Theme.Hex(0x8A5A2B));
                return;
            }
            var trends = g.VisibleTrends;
            if (trends.Count > 0)
            {
                var t = trends[0];
                bool rumor = t.Rumor(g.State.day);
                Note(back, rumor ? "SÖYLENTİ: YARIN TREND!" : "GÜNDEM: " + UIKit.UpperTr(Trends.Name(t.Category)),
                    Trends.Headline(t) + (rumor ? " Yarın +%" + t.percent + "!" : " Bugün +%" + t.percent + "!"),
                    Theme.Hex(0x2E7D46));
                return;
            }
            var e = g.TodayEvent;
            bool weekend = DayEvents.IsWeekend(g.State.day);
            var weather = g.TodayWeather;
            if (e.IsQuiet && Calendar.IsBad(weather))
            {
                Note(back, "HAVA: " + UIKit.UpperTr(Calendar.WeatherName(weather)), Calendar.WeatherNote(weather), Theme.Hex(0x3A5A8A));
                return;
            }
            if (e.IsQuiet && !weekend)
            {
                Note(back, "İPUCU", Tips[(Mathf.Max(1, g.State.day) - 1) % Tips.Length], Theme.Hex(0xB23A2E));
                return;
            }

            string title = e.IsQuiet ? "HAFTA SONU" : UIKit.UpperTr(e.Name);
            string text = e.IsQuiet ? "Çarşı kalabalık, bugün daha çok müşteri gelir." : e.Description;
            if (!e.IsQuiet && weekend) text += " Hafta sonu kalabalığı da var.";
            Note(back, "BUGÜN: " + title, text, e.IsQuiet || e.Good ? Theme.Hex(0x2E7D46) : Theme.Hex(0xB23A2E));
        }

        /// <summary>Duvara iğnelenmiş ipucu notu.</summary>
        private static void Note(RectTransform back, string title, string body, Color titleColor)
        {
            const float width = 540f, height = 400f, textWidth = width - 94f, textHeight = height - 112f;
            var note = UIKit.MakeArt(back, "Shop/note", "Note");
            UIKit.PlaceBottom(note.rectTransform, 292f, 262f, width, height);
            note.rectTransform.localScale = new Vector3(0.88f, 0.88f, 1f); // arkadaki dükkân da görünsün
            note.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 3f);

            var text = UIKit.MakeRect("Text", note.transform);
            UIKit.Stretch(text, 50f, 44f, 82f, 30f);
            var v = UIKit.VStack(text.gameObject, 6f, 0, TextAnchor.UpperLeft);
            v.childForceExpandHeight = false;
            // Uzun başlık kâğıdın dışına taşmaz, ikinci satıra geçer; metin kâğıda sığana kadar küçülür.
            var head = UIKit.MakeLabel(text, title, 31, titleColor, TextAnchor.MiddleLeft, FontStyle.Bold);
            var say = UIKit.MakeLabel(text, body, 33, Theme.Ink);
            float room = textHeight - TextHeight(head, textWidth) - 6f;
            while (say.fontSize > 23 && TextHeight(say, textWidth) > room) say.fontSize -= 1;
        }

        // ------------------------------------------------------------------
        //  Akşam (gün sonu fişi)
        // ------------------------------------------------------------------

        private void BuildEvening(ScreenHost host)
        {
            var g = Game;
            var r = g.State.today;
            ShopRoom.Behind(host.Root, Game, 0.62f);

            bool prizes = !g.Bankrupt && g.UnclaimedAchievements > 0;
            var list = host.MakeScroll(host.HudBottom + 30f, prizes ? 500f : 380f, 20f, 70);
            var paper = UIKit.MakePaper(list, 40, 8);
            var zigzag = UIKit.MakeArt(paper, "UI/zigzag", "Zigzag");
            zigzag.color = Theme.Cream;
            zigzag.type = Image.Type.Tiled;
            UIKit.IgnoreLayout(zigzag.gameObject);
            var z = zigzag.rectTransform;
            z.anchorMin = new Vector2(0f, 0f);
            z.anchorMax = new Vector2(1f, 0f);
            z.pivot = new Vector2(0.5f, 1f);
            z.sizeDelta = new Vector2(0f, 20f);
            z.anchoredPosition = new Vector2(0f, 2f);

            var title = UIKit.MakeLabel(paper, "GÜN " + r.day + "  ·  GÜN SONU", 42, Theme.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.SetLayout(title.gameObject, minHeight: 56f);
            UIKit.MakeLabel(paper, string.IsNullOrEmpty(g.ActiveShop.name) ? g.ActiveDistrict.Name + " dükkânı" : ShopNames.Label(g.ActiveShop), Theme.FontSmall, Theme.InkMuted, TextAnchor.MiddleCenter);
            UIKit.MakeDivider(paper, new Color(0f, 0f, 0f, 0.18f), 3f);

            Row(paper, "Gelen müşteri", r.customers.ToString(), 0);
            Row(paper, "Satılan saat", r.sold + " adet", 0);
            Row(paper, "Satış cirosu", "+" + Money.Format(r.revenue), r.revenue);
            Row(paper, "Satışlardan kâr", Money.FormatSigned(r.profit), r.profit);
            Row(paper, "Alınan saat", r.bought + " adet", 0);
            if (r.trades > 0) Row(paper, "Takas (alış + satış)", r.trades + " adet", 0);
            if (r.serviceIn > 0 || r.serviceOut > 0)
                Row(paper, "Servis: " + r.serviceIn + " iş alındı, " + r.serviceOut + " teslim", r.service > 0 ? "+" + Money.Format(r.service) : "-",
                    r.service);
            if (r.spent > 0) Row(paper, r.craftCost > 0 ? "Saat ve parça alımları" : "Saat alımları", "-" + Money.Format(r.spent), -1);
            if (r.crafted > 0 || r.craftCost > 0)
                Row(paper, "Atölye / fabrika: " + r.crafted + " saat yapıldı", r.craftCost > 0 ? "-" + Money.Format(r.craftCost) + " iş" : "-", -1);
            if (r.invested > 0) Row(paper, "Yatırım (geliştirme, dükkân)", "-" + Money.Format(r.invested), -1);
            if (r.rent > 0) Row(paper, "Haftalık kira", "-" + Money.Format(r.rent), -1);
            if (r.branchIncome != 0) Row(paper, "Şubelerden (alış-satış, tamir)", Money.FormatSigned(r.branchIncome), r.branchIncome);
            foreach (var shop in g.State.shops)
            {
                if (shop == g.ActiveShop || shop.branchDay != r.day || g.TellerOf(shop) == null) continue;
                Row(paper, "   " + shop.District.Name + ": " + shop.branchSold + " satış, " + shop.branchBought + " alış",
                    Money.FormatSigned(shop.branchProfit) + " kâr", shop.branchProfit);
            }
            if (r.wages > 0) Row(paper, "Eleman maaşları", "-" + Money.Format(r.wages), -1);
            if (r.repairs > 0) Row(paper, "Bakım, tamir ve kutu", "-" + Money.Format(r.repairs), -1);
            if (r.collection > 0) Row(paper, "Koleksiyon ziyaretçileri", "+" + Money.Format(r.collection), 1);
            long bank = r.bank - r.rescued + r.garnished;
            if (r.garnished > 0) Row(paper, "Haciz: satışlardan kesinti", "-" + Money.Format(r.garnished), -1);
            if (r.seized > 0) Row(paper, "Haciz: el konan saatler", Money.Format(r.seized) + " borç", -1);
            if (bank != 0) Row(paper, "Banka (kredi, hesap)", Money.FormatSigned(bank), bank);
            if (r.rescued > 0) Row(paper, "Kasa eksiye düştü: hesaptan", "+" + Money.Format(r.rescued), 1);
            if (r.interestPaid > 0) Row(paper, "Krediye işleyen faiz", "+" + Money.Format(r.interestPaid) + " borç", -1);
            if (r.interestEarned > 0) Row(paper, "Hesaba işleyen faiz", "+" + Money.Format(r.interestEarned), 1);
            if (r.other != 0) Row(paper, "Diğer (işçilik, sigorta, ödül, ceza)", Money.FormatSigned(r.other), r.other);
            if (r.stolen > 0) Row(paper, "Çalınan saatlerin değeri", "-" + Money.Format(r.stolen), -1);
            int repChange = r.reputationEnd - r.reputationStart;
            Row(paper, "İtibar", (repChange > 0 ? "+" : "") + repChange, repChange);
            if (r.missedBuyers > 0) Row(paper, "Aradığını bulamayan alıcı", r.missedBuyers.ToString(), 0);
            if (r.walkouts > 0) Row(paper, "Sabrı tükenip giden", r.walkouts.ToString(), -1);

            UIKit.MakeDivider(paper, new Color(0f, 0f, 0f, 0.18f), 3f);
            long change = r.moneyEnd - r.moneyStart;
            var total = UIKit.MakeInfoRow(paper, "KASA DEĞİŞİMİ", Money.FormatSigned(change), Theme.SignColorOnPaper(change),
                40, Theme.Ink);
            total.fontStyle = FontStyle.Bold;

            if (g.Bankrupt) Bankruptcy(list, g);
            else MasterTip(list, DayTips.For(g));

            // Alt panel: kasa, bekleyen rozet ödülü ve yeni gün
            var panel = UIKit.MakeBottomPanel(host.Root, 0f, 0f, 36, 18);
            var row = UIKit.MakeRow(panel, 16f);
            UIKit.MakeIcon(row, "coin", 64f);
            var col = UIKit.MakeColumn(row, 0f);
            UIKit.MakeBold(col, "KASA", 26, Theme.TextMuted);
            UIKit.MakeBold(col, Money.Format(g.State.money), 48, g.State.money < 0 ? Theme.NegativeText : Theme.Text);
            var delta = UIKit.MakeBold(row, Money.FormatSigned(change), 44, Theme.SignColor(change), TextAnchor.MiddleRight);
            UIKit.AddShadow(delta);
            if (!g.Bankrupt && g.UnclaimedAchievements > 0)
            {
                long prize = g.UnclaimedAchievementMoney;
                UIKit.MakeButton(panel, g.UnclaimedAchievements == 1 ? "ROZET ÖDÜLÜNÜ AL" : g.UnclaimedAchievements + " ROZETİN ÖDÜLÜNÜ AL",
                    ButtonStyle.Green, () => Ui.Report(g.ClaimAllAchievements()), "trophy", 100f, 38, prize > 0 ? "+" + Money.Format(prize) : "itibar");
            }
            if (g.Bankrupt)
                UIKit.MakeButton(panel, "YENİ OYUNA BAŞLA", ButtonStyle.Red, NewGameAfterBankruptcy, "play", Theme.ButtonHeight, 48);
            else
                UIKit.MakeButton(panel, "YENİ GÜNE BAŞLA", ButtonStyle.Gold, Act(g.AdvanceToNextDay), "sun", Theme.ButtonHeight, 48);
        }

        /// <summary>Fişin üstünde ustanın tavsiyesi: günün en pahalı hatası ve çaresi (bkz. DayTips).</summary>
        private static void MasterTip(RectTransform list, string tip)
        {
            if (string.IsNullOrEmpty(tip)) return;
            var card = UIKit.MakeCard(list, Theme.PanelLight, 28, 6);
            card.SetAsFirstSibling();
            var row = UIKit.MakeRow(card, 20f);
            UIKit.MakeIcon(row, "info", 60f, Theme.GoldLight);
            var col = UIKit.MakeColumn(row, 2f);
            UIKit.MakeBold(col, "USTANIN TAVSİYESİ", 26, Theme.GoldLight);
            UIKit.MakeLabel(col, tip, 31, Theme.Text).horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        /// <summary>İflas: fişin üstünde kırmızı kart. Oyun biter; sadece yeni oyun başlatılabilir.</summary>
        private static void Bankruptcy(RectTransform list, ShopGame g)
        {
            var card = UIKit.MakeCard(list, Theme.Hex(0x5A1E1A), 34, 12);
            card.SetAsFirstSibling();
            var title = UIKit.MakeLabel(card, "İFLAS ETTİN", 60, Theme.NegativeText, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.SetLayout(title.gameObject, minHeight: 76f);
            var s = g.State;
            var r = s.today;
            string what = r.rent > 0 && r.wages > 0 ? "kirayı ve maaşları" : r.rent > 0 ? "kirayı" : r.wages > 0 ? "maaşları" : "borçlarını";
            UIKit.MakeLabel(card, s.day + ". günün akşamı " + what + " ödeyemedin: kasa " + Money.Format(s.money) +
                                  " eksiye düştü ve bankadaki hesabın da yetmedi. Ev sahibi dükkânı mühürledi.",
                30, Theme.Text, TextAnchor.MiddleCenter);
            UIKit.MakeLabel(card, s.day + " gün dayandın · " + s.stats.watchesSold + " saat sattın · itibar " + s.reputation,
                26, Theme.TextMuted, TextAnchor.MiddleCenter);
        }

        private void NewGameAfterBankruptcy()
        {
            Modal.Confirm(Ui.OverlayLayer, "Yeni oyun",
                "Her şey sıfırdan başlar: yeni bir mahalle dükkânı ve başlangıç parası. Ayarların kalır.",
                "Yeni oyun", ButtonStyle.Red, () =>
                {
                    Ui.Controller.StartNewGame();
                    Ui.ShowMessage("Yeni oyun başladı. Bu sefer kirayı unutma!", true);
                }, "warning");
        }

        /// <summary>Fiş satırı: solda açıklama, sağda değer (sign: değerin rengi için işaret).</summary>
        private static void Row(Transform paper, string label, string value, long sign)
        {
            UIKit.MakeInfoRow(paper, label, value, sign == 0 ? Theme.Ink : Theme.SignColorOnPaper(sign), 32, Theme.InkMuted);
        }
    }
}
