using System;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Ana menü: oyun açılınca ilk bu ekran gelir; oyun sırasında üst çubuktaki menü düğmesi (ya da telefonun geri
    /// tuşu) da buraya getirir. Ana sayfada canlı bir cep saati, DÜKKÂNA GİR, Başarımlar, Koleksiyon, Esnaf Defteri
    /// (istatistikler), Nasıl Oynanır, Ayarlar ve her gün değişen bir esnaf sözü (altında bir ipucu) var.
    /// Alt sayfalar aynı ekranda açılır (MenuScreen.Pages.cs). Menüdeyken üst bilgi çubuğu ve sekmeler gizlenir.
    /// </summary>
    public sealed partial class MenuScreen : ScreenView
    {
        public enum Page
        {
            Home,
            Achievements,
            Stats,
            HowTo,
            Settings,
        }

        private const float ClockSize = 380f;
        private const float TopRowY = 30f;    // üstteki geri/müzik çiplerinin güvenli alanın tepesinden uzaklığı
        private const int Side = 56;          // sayfaların yan boşluğu

        /// <summary>Esnaf sözü ve altındaki ipucu (gerçek atasözleri; ipucu oyundan).</summary>
        private static readonly string[][] Sayings =
        {
            new[] { "Vakit nakittir.", "Sabah panelinde bugün kaç müşteri beklendiği yazar: vitrini ona göre doldur." },
            new[] { "Her parlayan şey altın değildir.", "Ucuza gelen pahalı saati almadan İNCELE: kadran yazısı, arka kapak, seri numarası." },
            new[] { "Tatlı dil yılanı deliğinden çıkarır.", "Müşterinin fiyatından çok uzak teklif onu kızdırır; adım adım yaklaş." },
            new[] { "Sabreden derviş muradına ermiş.", "Mezattaki rakiplerin gizli bir üst sınırı var: acele etme." },
            new[] { "Damlaya damlaya göl olur.", "Zaman Bank'taki vadeli hesap her gece faiz işletir." },
            new[] { "Ak akçe kara gün içindir.", "Kira her pazar akşamı ödenir; kasayı dibine kadar harcama." },
            new[] { "Ayağını yorganına göre uzat.", "Yeni semtte dükkân açmadan önce oranın saatlerini alacak sermayen olsun." },
            new[] { "Ucuz etin yahnisi yavan olur.", "Kusurlu saat ucuzdur ama bakımsız değerlenmez: bakım bedelini hesaba kat." },
            new[] { "İşleyen demir ışıldar.", "Yaptığın her bakım tecrübe kazandırır; atölyede yeni aletler açılır." },
            new[] { "Bin bilsen de bir bilene danış.", "Emin olamadığın saati vitrinde İNCELE > EKSPERTİZ ile kontrol ettir." },
            new[] { "Erken kalkan yol alır.", "Toptancının teklifleri her sabah yenilenir; dükkânı açmadan bir uğra." },
            new[] { "Söz gümüşse sükût altındır.", "Satıcı saatin kusurunu ve kutusunu pazarlıkta söyler: dikkatle oku." },
            new[] { "Keskin sirke küpüne zarar.", "Sabrı tükenip kızarak giden müşteri itibarını düşürür." },
            new[] { "Ne ekersen onu biçersin.", "Adil fiyata alıp sattıkça itibarın artar; itibar yeni semtleri açar." },
            new[] { "Mal canın yongasıdır.", "Değerli saatini Zaman Bank'tan sigortalat: çalınırsa değerinin %70'i geri gelir." },
        };

        private Page _page = Page.Home;
        private int _sayingShift;

        public MenuScreen(GameUI ui) : base(ui)
        {
        }

        public override string StateKey => "menu|" + _page;

        public override void OnShow()
        {
            _page = Page.Home;
        }

        /// <summary>Alt sayfadaysa ana sayfaya döner (geri tuşu). Ana sayfadaysa false.</summary>
        public bool Back()
        {
            if (_page == Page.Home) return false;
            Show(Page.Home);
            return true;
        }

        private void Show(Page page)
        {
            _page = page;
            if (page == Page.HowTo) Prefs.SeenHowTo = true;
            Sfx.Play(Sfx.Kind.Click, 0.7f);
            Ui.RefreshNow();
        }

        public override void Build(ScreenHost host)
        {
            var root = host.Root;
            ShopBackdrop(root, Game.ActiveShop, 0.45f, Game.State.trophies);
            UIKit.MakeShadeOverlay(root, new Color(0.05f, 0.035f, 0.025f, 0.92f), true);
            UIKit.MakeShadeOverlay(root, new Color(0.05f, 0.035f, 0.025f, 0.55f), false);

            switch (_page)
            {
                case Page.Achievements: BuildAchievements(host); break;
                case Page.Stats: BuildStats(host); break;
                case Page.HowTo: BuildHowTo(host); break;
                case Page.Settings: BuildSettings(host); break;
                default: BuildHome(host); break;
            }
        }

        /// <summary>Ana sayfa ekrandan kısaysa dikeyde ortalanır.</summary>
        public override void AfterLayout(ScreenHost host)
        {
            if (_page != Page.Home || host.Scroll == null) return;
            var list = host.Scroll.content;
            float spare = host.Scroll.viewport.rect.height - list.rect.height;
            if (spare <= 2f) return;
            var v = list.GetComponent<VerticalLayoutGroup>();
            var p = v.padding;
            v.padding = new RectOffset(p.left, p.right, p.top + Mathf.RoundToInt(spare * 0.45f), p.bottom);
            LayoutRebuilder.ForceRebuildLayoutImmediate(list);
        }

        // ------------------------------------------------------------------
        //  Ana sayfa
        // ------------------------------------------------------------------

        private void BuildHome(ScreenHost host)
        {
            var g = Game;
            var s = g.State;
            var list = PageList(host, 26f);

            TopRow(host, Ui.MenuReturn.HasValue ? PlaceName(Ui.MenuReturn.Value) : null, Ui.LeaveMenu);

            // Tabela
            var plaque = UIKit.MakePanel(list, new Color(0.11f, 0.075f, 0.05f, 0.94f), 34f, "Plaque");
            UIKit.MakeOutline(plaque.transform, Theme.WithAlpha(Theme.Brass, 0.85f), 34f, "Border", true);
            var pv = UIKit.VStack(plaque.gameObject, 0f, 0, TextAnchor.MiddleCenter);
            pv.padding = new RectOffset(40, 40, 26, 30);
            var title = UIKit.MakeBold(plaque.transform, UIKit.UpperTr(GameInfo.Title), 86, Theme.GoldLight, TextAnchor.MiddleCenter);
            UIKit.AddShadow(title, new Color(0f, 0f, 0f, 0.65f), 5f);
            var tagline = UIKit.MakeLabel(plaque.transform, GameInfo.Tagline, 28, Theme.TextSoft, TextAnchor.MiddleCenter,
                FontStyle.Italic);
            tagline.horizontalOverflow = HorizontalWrapMode.Wrap;
            foreach (var corner in new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) })
                Screw(plaque.transform, corner);

            // Canlı cep saati
            var clock = UIKit.MakeRect("Clock", list);
            UIKit.SetLayout(clock.gameObject, minHeight: LiveClock.HeightFor(ClockSize), preferredHeight: LiveClock.HeightFor(ClockSize));
            LiveClock.Create(clock, ClockSize);

            // Dükkâna gir
            var shop = g.ActiveShop;
            bool fresh = s.day <= 1 && s.stats.customersServed == 0;
            string sub = (fresh ? "İlk gün" : "Gün " + s.day) + " · " + shop.District.Name + " · " + Money.Format(s.money);
            var enter = UIKit.MakeButton(list, "DÜKKÂNA GİR", ButtonStyle.Gold, () =>
            {
                Sfx.Play(Sfx.Kind.Ding, 0.6f);
                Ui.GoTo(GameUI.Place.Shop);
            }, "play", 160f, 52, sub);
            Pulse.Attach(enter, 0.018f, 2.4f);

            // 2 x 2 kutular
            int unlocked = s.achievements.Count;
            int waiting = g.UnclaimedAchievements;
            var row = UIKit.MakeRow(list, 20f, true);
            Tile(row, "trophy", "BAŞARIMLAR", unlocked + " / " + Achievements.All.Count + " rozet",
                () => Show(Page.Achievements), waiting, null);
            int sets = Collection.CompleteSets(s.collection).Count;
            Tile(row, "museum", "KOLEKSİYON",
                s.collection.Count == 0 ? "Müze duvarın boş" : s.collection.Count + " saat · " + sets + " set", () =>
                {
                    Sfx.Play(Sfx.Kind.Click, 0.7f);
                    CollectionScreen.BackToMenu = true;
                    Ui.GoTo(GameUI.Place.Collection);
                }, 0, null);
            row = UIKit.MakeRow(list, 20f, true);
            Tile(row, "book", "ESNAF DEFTERİ", s.stats.watchesSold + " saat satıldı", () => Show(Page.Stats), 0, null);
            Tile(row, "question", "NASIL OYNANIR", HowToCards.Length + " kısa ders", () => Show(Page.HowTo), 0,
                Prefs.SeenHowTo ? null : "YENİ");

            UIKit.MakeButton(list, "AYARLAR", ButtonStyle.Dark, () => Show(Page.Settings), "gear", 112f, 38,
                "Ses, müzik, ekran, yeni oyun");

            SayingNote(list, s.day);

            var foot = UIKit.MakeLabel(list, "Sürüm " + Application.version + " · Oyun her adımda kendiliğinden kaydedilir",
                Theme.FontTiny, Theme.WithAlpha(Theme.TextMuted, 0.8f), TextAnchor.MiddleCenter);
            foot.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        /// <summary>Kutu: altın daire içinde ikon, başlık ve küçük açıklama; sağ üstte sayı rozeti ya da etiket.</summary>
        private static void Tile(Transform row, string icon, string title, string sub, Action onClick, int badge, string tag)
        {
            var bg = UIKit.MakePanel(row, new Color(0.13f, 0.09f, 0.065f, 0.94f), 30f, "Tile");
            UIKit.MakeOutline(bg.transform, Theme.WithAlpha(Theme.Brass, 0.55f), 30f);
            UIKit.SetLayout(bg.gameObject, minHeight: 214f, preferredHeight: 214f, preferredWidth: 0f, flexibleWidth: 1f);
            var v = UIKit.VStack(bg.gameObject, 6f, 0, TextAnchor.MiddleCenter);
            v.padding = new RectOffset(14, 14, 18, 18);
            v.childForceExpandWidth = false;

            var circle = UIKit.MakeCircle(bg.transform, Theme.Gold, "Badge");
            UIKit.FixedSize(circle.gameObject, 92f, 92f);
            UIKit.AddShadow(circle, new Color(0f, 0f, 0f, 0.35f), 4f);
            var ic = UIKit.MakeIcon(circle.transform, icon, 56f, Theme.OnGold);
            UIKit.Place(ic.rectTransform, 56f, 56f);
            var t = UIKit.MakeBold(bg.transform, title, 32, Theme.TextWarm, TextAnchor.MiddleCenter);
            UIKit.AddShadow(t, null, 2f);
            UIKit.MakeBold(bg.transform, sub, 24, Theme.TextMuted, TextAnchor.MiddleCenter);

            if (badge > 0)
            {
                var dot = UIKit.MakeCircle(bg.transform, Theme.Negative, "Count");
                UIKit.IgnoreLayout(dot.gameObject);
                UIKit.Set(dot.rectTransform, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(-30f, -30f), new Vector2(56f, 56f));
                UIKit.MakeOutline(dot.transform, Theme.Text, 28f);
                var n = UIKit.MakeBold(dot.transform, badge > 9 ? "9+" : badge.ToString(), 28, Theme.Text, TextAnchor.MiddleCenter);
                UIKit.Stretch(n.rectTransform);
                Pulse.Attach(dot, 0.1f, 1.2f);
            }
            else if (!string.IsNullOrEmpty(tag))
            {
                var label = UIKit.MakeTag(bg.transform, tag, Theme.Negative, Theme.Text, 22, 40f);
                UIKit.IgnoreLayout(label.gameObject);
                UIKit.FitContent(label.gameObject, true, false);
                label.anchorMin = label.anchorMax = Vector2.one;
                label.pivot = Vector2.one;
                label.anchoredPosition = new Vector2(-14f, -14f);
            }

            UIKit.AddButton(bg, onClick);
        }

        /// <summary>Tabelanın köşesindeki pirinç vida.</summary>
        private static void Screw(Transform parent, Vector2 corner)
        {
            var screw = UIKit.MakeCircle(parent, Theme.Brass, "Screw");
            UIKit.IgnoreLayout(screw.gameObject);
            var offset = new Vector2(corner.x > 0.5f ? -22f : 22f, corner.y > 0.5f ? -22f : 22f);
            UIKit.Set(screw.rectTransform, corner, new Vector2(0.5f, 0.5f), offset, new Vector2(16f, 16f));
            var slot = UIKit.MakePanel(screw.transform, Theme.WithAlpha(Theme.OnGold, 0.8f), 0f, "Slot");
            UIKit.Place(slot.rectTransform, 11f, 2.5f);
            slot.rectTransform.localRotation = Quaternion.Euler(0f, 0f, corner.x > 0.5f == corner.y > 0.5f ? 40f : -35f);
        }

        /// <summary>Kâğıda yazılmış esnaf sözü; dokununca bir sonrakine geçer.</summary>
        private void SayingNote(Transform list, int day)
        {
            int n = Sayings.Length;
            int index = ((day - 1 + _sayingShift) % n + n) % n;
            var paper = UIKit.MakePaper(list, 30, 8f);
            paper.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(36, 36, 26, 28);
            var head = UIKit.MakeRow(paper, 10f);
            UIKit.MakeIcon(head, "chat", 34f, Theme.InkMuted);
            var h = UIKit.MakeBold(head, "ESNAF SÖZÜ", 24, Theme.InkMuted);
            UIKit.SetLayout(h.gameObject, flexibleWidth: 1f);
            UIKit.MakeBold(head, "dokun: başka söz", 20, Theme.WithAlpha(Theme.InkMuted, 0.75f), TextAnchor.MiddleRight);
            var saying = UIKit.MakeLabel(paper, "“" + Sayings[index][0] + "”", 40, Theme.Ink, TextAnchor.MiddleLeft,
                FontStyle.BoldAndItalic);
            saying.horizontalOverflow = HorizontalWrapMode.Wrap;
            var tip = UIKit.MakeLabel(paper, Sayings[index][1], 26, Theme.InkMuted);
            tip.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.AddButton(paper.GetComponent<Image>(), () =>
            {
                _sayingShift++;
                Sfx.Play(Sfx.Kind.Scrub, 0.5f);
                Ui.RefreshNow();
            });
        }

        // ------------------------------------------------------------------
        //  Ortak parçalar
        // ------------------------------------------------------------------

        /// <summary>Sayfanın kayan listesi: üstte geri çipi, altta güvenli alan payı bırakır.</summary>
        private RectTransform PageList(ScreenHost host, float spacing)
        {
            float top = host.TopInset + TopRowY + GameUI.MiniChipHeight + 28f;
            return host.MakeScroll(top, Ui.BottomInset + 48f, spacing, Side);
        }

        /// <summary>
        /// Üst satır: solda geri çipi (back null ise yok), sağda müzik aç/kapa çipi.
        /// </summary>
        private void TopRow(ScreenHost host, string back, Action onBack)
        {
            if (back != null)
            {
                var row = UIKit.MakeRect("TopRow", host.Root);
                var h = UIKit.HStack(row.gameObject, 12f, 0, TextAnchor.MiddleLeft);
                h.childControlHeight = false;
                h.childForceExpandWidth = false;
                UIKit.FitContent(row.gameObject, true, false);
                row.anchorMin = row.anchorMax = new Vector2(0f, 1f);
                row.pivot = new Vector2(0f, 1f);
                row.sizeDelta = new Vector2(0f, GameUI.MiniChipHeight);
                row.anchoredPosition = new Vector2(26f, -(host.TopInset + TopRowY));
                BackChip(row, back, () =>
                {
                    Sfx.Play(Sfx.Kind.Click, 0.7f);
                    onBack();
                });
            }

            bool muted = Music.Muted;
            var chip = UIKit.MakeChip(host.Root, "music", muted ? "Müzik kapalı" : "Müzik açık", GameUI.MiniChipHeight, 28,
                muted ? Theme.TextDim : Theme.Gold, null, true, muted ? Theme.TextMuted : Theme.Text);
            chip.anchorMin = chip.anchorMax = Vector2.one;
            chip.pivot = Vector2.one;
            chip.anchoredPosition = new Vector2(-26f, -(host.TopInset + TopRowY));
            UIKit.AddButton(chip.GetComponent<Image>(), () =>
            {
                Music.Muted = !Music.Muted;
                Sfx.Play(Sfx.Kind.Click, 0.7f);
                Ui.RefreshNow();
            });
        }

        /// <summary>Menüye nereden gelindiyse geri çipinde o yerin adı yazar.</summary>
        private static string PlaceName(GameUI.Place place)
        {
            switch (place)
            {
                case GameUI.Place.Shop: return "Dükkân";
                case GameUI.Place.Cabinet: return "Vitrin";
                case GameUI.Place.Map: return "Harita";
                case GameUI.Place.Supplier: return "Toptancı";
                case GameUI.Place.Furniture: return "Mobilyacı";
                case GameUI.Place.Ads: return "Reklam Ajansı";
                case GameUI.Place.Security: return "Güvenlik";
                case GameUI.Place.Phone: return "Telefon";
                case GameUI.Place.Fair: return "Saat Fuarı";
                case GameUI.Place.Flea: return "Bit Pazarı";
                case GameUI.Place.Collection: return "Koleksiyon";
                default: return "Geri";
            }
        }

        /// <summary>Alt sayfaların başlığı: solda geri (ana menüye), altın daire içinde ikon, başlık.</summary>
        private void SubPageTop(ScreenHost host)
        {
            TopRow(host, "Menü", () => Show(Page.Home));
        }
    }

    /// <summary>
    /// Ana menüdeki cep saati: pirinç kasa, kulp ve kurma kolu, krem kadran, Romen rakamları, Breguet akrep-yelkovan,
    /// 6'da küçük saniye kadranı. Gerçek saati gösterir (mekanik saat gibi saniyede 5 vuruş). Kulpundan asılı gibi
    /// hafifçe sallanır; dokununca sarkaç gibi salınır.
    /// </summary>
    public sealed class LiveClock : MonoBehaviour
    {
        private static readonly string[] Numerals = { "XII", "I", "II", "III", "IIII", "V", "", "VII", "VIII", "IX", "X", "XI" };
        private static readonly Color CaseDark = Theme.Hex(0x8E6B24);
        private static readonly Color CaseMid = Theme.Hex(0xA88634);
        private static readonly Color SubDial = Theme.Hex(0xEDE2C6);
        private const float Design = 340f; // saat bu boyda çizilir, sonra ölçeklenir

        private RectTransform _body;
        private RectTransform _hour;
        private RectTransform _minute;
        private RectTransform _second;
        private float _swing;      // dokununca eklenen salınım (derece)
        private float _phase;

        /// <summary>Kulp ve kurma kolu dahil toplam yükseklik.</summary>
        public static float HeightFor(float size) => (Design + 120f) * size / Design;

        /// <param name="size">Kasanın çapı.</param>
        public static LiveClock Create(RectTransform holder, float size)
        {
            var clock = holder.gameObject.AddComponent<LiveClock>();
            clock.Build(holder, Design);
            float k = size / Design;
            clock._body.localScale = new Vector3(k, k, 1f);
            clock.Update();
            return clock;
        }

        private void Build(RectTransform holder, float s)
        {
            float bodyHeight = s + 110f;
            _body = UIKit.MakeRect("Watch", holder);
            UIKit.Set(_body, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(s, bodyHeight));
            float cy = -bodyHeight * 0.5f + s * 0.5f; // kasanın merkezi (gövdenin ortasına göre)
            float caseTop = cy + s * 0.5f;

            // Gölge
            var shadow = UIKit.MakeCircle(_body, new Color(0f, 0f, 0f, 0.45f), "Shadow");
            UIKit.Place(shadow.rectTransform, s * 1.02f, s * 1.02f, 0f, cy - 12f);

            // Kulp (üç tonlu halka) ve kurma kolu
            float bowY = caseTop + 62f;
            Ring(_body, Theme.Brass, 98f, bowY);
            Ring(_body, Theme.GoldLight, 90f, bowY);
            Ring(_body, CaseDark, 82f, bowY);
            var neck = UIKit.MakePanel(_body, CaseDark, 8f, "Pendant");
            UIKit.Place(neck.rectTransform, 40f, 30f, 0f, caseTop + 6f);
            var crown = UIKit.MakePanel(_body, Theme.Brass, 14f, "Crown");
            UIKit.Place(crown.rectTransform, 70f, 50f, 0f, caseTop + 26f);
            for (int i = -2; i <= 2; i++)
            {
                var groove = UIKit.MakePanel(crown.transform, CaseDark, 0f, "Groove");
                UIKit.Place(groove.rectTransform, 4f, 38f, i * 12f);
            }
            var crownTop = UIKit.MakePanel(crown.transform, Theme.GoldLight, 6f, "Shine");
            UIKit.Place(crownTop.rectTransform, 58f, 7f, 0f, 17f);

            // Kasa: pirinç kenar, açık sırt, koyu oluk, bezel
            var caseImage = Disc(_body, Theme.Brass, s, cy, "Case");
            Disc(_body, Theme.GoldLight, s * 0.965f, cy, "Rim");
            Disc(_body, CaseDark, s * 0.93f, cy, "Groove");
            Disc(_body, Theme.Brass, s * 0.905f, cy, "Bezel");
            Disc(_body, CaseMid, s * 0.87f, cy, "Edge");

            // Kadran (maske: parlama ve akrep-yelkovan kadranın dışına taşmaz)
            float f = s * 0.84f, r = f * 0.5f;
            var face = Disc(_body, Theme.Cream, f, cy, "Face");
            face.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var dial = face.transform;

            // Dakika çizgileri
            for (int i = 0; i < 60; i++)
            {
                bool hour = i % 5 == 0;
                float len = hour ? 18f : 9f, width = hour ? 5.5f : 2.5f;
                var tick = UIKit.MakePanel(dial, hour ? Theme.Ink : Theme.InkMuted, 0f, "Tick");
                var rt = tick.rectTransform;
                float a = i * 6f * Mathf.Deg2Rad;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.sizeDelta = new Vector2(width, len);
                rt.anchoredPosition = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * (r - 8f);
                rt.localRotation = Quaternion.Euler(0f, 0f, -i * 6f);
            }

            // Romen rakamları (6'nın yerinde küçük saniye kadranı var)
            for (int i = 0; i < 12; i++)
            {
                if (string.IsNullOrEmpty(Numerals[i])) continue;
                float a = i * 30f * Mathf.Deg2Rad;
                var n = UIKit.MakeBold(dial, Numerals[i], 28, Theme.Ink, TextAnchor.MiddleCenter);
                UIKit.Place(n.rectTransform, 80f, 36f, Mathf.Sin(a) * (r - 40f), Mathf.Cos(a) * (r - 40f));
            }

            var brand = UIKit.MakeBold(dial, UIKit.UpperTr(GameInfo.Title), 16, Theme.InkMuted, TextAnchor.MiddleCenter);
            UIKit.Place(brand.rectTransform, 220f, 24f, 0f, r * 0.42f);
            var city = UIKit.MakeLabel(dial, "İstanbul", 14, Theme.WithAlpha(Theme.InkMuted, 0.8f), TextAnchor.MiddleCenter,
                FontStyle.Italic);
            UIKit.Place(city.rectTransform, 220f, 20f, 0f, r * 0.42f - 20f);

            // Küçük saniye kadranı
            float subY = -r * 0.45f;
            var sub = UIKit.MakeCircle(dial, SubDial, "SubDial");
            UIKit.Place(sub.rectTransform, 62f, 62f, 0f, subY);
            var subRing = UIKit.MakeImage(dial, Sprites.Ring, Theme.WithAlpha(Theme.InkMuted, 0.6f), "SubRing");
            UIKit.Place(subRing.rectTransform, 62f, 62f, 0f, subY);
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30f * Mathf.Deg2Rad;
                var dot = UIKit.MakePanel(dial, Theme.InkMuted, 0f, "SubTick");
                UIKit.Place(dot.rectTransform, 2f, i % 3 == 0 ? 7f : 4f, Mathf.Sin(a) * 24f, subY + Mathf.Cos(a) * 24f);
                dot.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -i * 30f);
            }
            _second = Hand(dial, Theme.Negative, 3f, 30f, 0.2f, 0f, subY, 0f, 0f);
            var subCap = UIKit.MakeCircle(dial, Theme.Ink, "SubCap");
            UIKit.Place(subCap.rectTransform, 8f, 8f, 0f, subY);

            // Akrep ve yelkovan (Breguet: ucuna yakın içi boş daire)
            _hour = Hand(dial, Theme.Ink, 11f, 78f, 0.12f, 0f, 0f, 26f, 0.62f);
            _minute = Hand(dial, Theme.Ink, 7f, 120f, 0.1f, 0f, 0f, 20f, 0.68f);
            var cap = UIKit.MakeCircle(dial, Theme.Brass, "Cap");
            UIKit.Place(cap.rectTransform, 20f, 20f);
            var capDot = UIKit.MakeCircle(dial, Theme.Ink, "CapDot");
            UIKit.Place(capDot.rectTransform, 7f, 7f);

            // Camın parlaması
            var glare = UIKit.MakeImage(dial, Sprites.FadeTop, new Color(1f, 1f, 1f, 0.2f), "Glare");
            UIKit.Place(glare.rectTransform, f * 1.3f, f * 0.55f, -r * 0.1f, r * 0.62f);
            glare.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 16f);

            UIKit.AddButton(caseImage, Poke);
        }

        private static Image Disc(Transform parent, Color color, float size, float y, string name)
        {
            var d = UIKit.MakeCircle(parent, color, name);
            UIKit.Place(d.rectTransform, size, size, 0f, y);
            return d;
        }

        private static void Ring(Transform parent, Color color, float size, float y)
        {
            var ring = UIKit.MakeImage(parent, Sprites.Ring, color, "Bow");
            UIKit.Place(ring.rectTransform, size, size, 0f, y);
        }

        /// <summary>Dönen ibre: pivot ibrenin altına yakın (kısa bir kuyruk kalır). apple &gt; 0 ise Breguet dairesi.</summary>
        private static RectTransform Hand(Transform parent, Color color, float width, float length, float tail,
            float x, float y, float apple, float applePos)
        {
            var hand = UIKit.MakePanel(parent, color, width * 0.5f, "Hand");
            var rt = hand.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, tail);
            rt.sizeDelta = new Vector2(width, length);
            rt.anchoredPosition = new Vector2(x, y);
            if (apple > 0f)
            {
                float at = length * tail + length * (1f - tail) * applePos;
                var outer = UIKit.MakeCircle(hand.transform, color, "Apple");
                UIKit.Set(outer.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, at),
                    new Vector2(apple, apple));
                var inner = UIKit.MakeCircle(hand.transform, Theme.Cream, "Hole");
                UIKit.Set(inner.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, at),
                    new Vector2(apple * 0.52f, apple * 0.52f));
            }
            return rt;
        }

        /// <summary>Dokununca sarkaç gibi salınır.</summary>
        private void Poke()
        {
            _swing = Mathf.Min(14f, _swing + 9f);
            Sfx.Play(Sfx.Kind.Tick, 0.8f, 1.15f);
        }

        private void Update()
        {
            if (_hour == null) return;
            var now = DateTime.Now;
            float sec = now.Second + Mathf.Floor(now.Millisecond / 200f) / 5f; // saniyede 5 vuruş (18.000 titreşim)
            float min = now.Minute + sec / 60f;
            float hour = now.Hour % 12 + min / 60f;
            _second.localRotation = Quaternion.Euler(0f, 0f, -sec * 6f);
            _minute.localRotation = Quaternion.Euler(0f, 0f, -min * 6f);
            _hour.localRotation = Quaternion.Euler(0f, 0f, -hour * 30f);

            // Kulpundan asılı: hafif sürekli salınım + dokununca sönümlenen sarkaç
            float dt = Mathf.Min(0.1f, Time.unscaledDeltaTime);
            _phase += dt * 2f * Mathf.PI / 1.25f;
            _swing = Mathf.Max(0f, _swing - dt * _swing * 0.9f - dt * 0.2f);
            float angle = Mathf.Sin(_phase) * (1.1f + _swing);
            _body.localRotation = Quaternion.Euler(0f, 0f, angle);
        }
    }
}
