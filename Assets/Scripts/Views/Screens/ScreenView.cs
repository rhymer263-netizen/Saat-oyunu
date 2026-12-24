using System;
using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Bir ekranın çizildiği alan: sütunun tepesinden (çentiğin altı dahil) sekme çubuğuna kadar.
    /// Sahne gibi ekranlar Root'a mutlak konumla çizer; liste ekranları MakeScroll ile kaydırılabilir liste ister.
    /// </summary>
    public sealed class ScreenHost
    {
        public ScreenHost(RectTransform root, float topInset)
        {
            Root = root;
            TopInset = topInset;
        }

        public RectTransform Root { get; }

        /// <summary>Çentik / durum çubuğu payı (Root'un tepesinden).</summary>
        public float TopInset { get; }

        /// <summary>Üst çiplerin alt kenarı (Root'un tepesinden).</summary>
        public float HudBottom => TopInset + GameUI.HudTop + GameUI.HudChipHeight;

        /// <summary>İkinci satır küçük çiplerin üst kenarı (Root'un tepesinden).</summary>
        public float MiniRowTop => TopInset + GameUI.MiniRowTop;

        /// <summary>İkinci satır küçük çiplerin alt kenarı.</summary>
        public float MiniRowBottom => MiniRowTop + GameUI.MiniChipHeight;

        /// <summary>Bu ekranın kaydırılabilir listesi (yoksa null).</summary>
        public ScrollRect Scroll { get; private set; }

        /// <summary>Root'u kaplayan dikey liste kurar; eklenenler alt alta dizilir.</summary>
        public RectTransform MakeScroll(float top, float bottom = 48f, float spacing = Theme.Gap, int side = 32)
        {
            RectTransform list;
            Scroll = UIKit.MakeScroll(Root, out list, top, bottom, spacing, side);
            return list;
        }

        /// <summary>Verilen alanın içinde kayan liste (ör. telefonun ekranı).</summary>
        public RectTransform MakeScrollIn(Transform parent, float top, float bottom = 48f, float spacing = Theme.Gap, int side = 32)
        {
            RectTransform list;
            Scroll = UIKit.MakeScroll(parent, out list, top, bottom, spacing, side);
            return list;
        }
    }

    /// <summary>Sekmelerdeki ekranların ortak tabanı ve paylaşılan çizim parçaları.</summary>
    public abstract class ScreenView
    {
        protected readonly GameUI Ui;

        protected ScreenView(GameUI ui)
        {
            Ui = ui;
        }

        protected ShopGame Game => Ui.Game;

        /// <summary>
        /// Bu değer değişmediği sürece yeniden çizimde kaydırma konumu korunur.
        /// (Ör. yeni müşteri gelince değişir ve ekran en üste döner.)
        /// </summary>
        public virtual string StateKey => "";

        /// <summary>Sekmeye her geçildiğinde (ve yeni oyunda) çağrılır: geçici seçimleri sıfırla.</summary>
        public virtual void OnShow()
        {
        }

        /// <summary>Başka bir yere geçilirken çağrılır (süren bir işi bitirmek için).</summary>
        public virtual void OnHide()
        {
        }

        /// <summary>Çizilmiş ekran silinmeden hemen önce çağrılır (yaşamaya devam edecek sahneyi kenara almak için).</summary>
        public virtual void BeforeClear()
        {
        }

        /// <summary>Ekranı çizer.</summary>
        public abstract void Build(ScreenHost host);

        /// <summary>Çizim ve kaydırma konumu yerleştikten sonra çağrılır (seçili öğeyi görünür yapmak gibi).</summary>
        public virtual void AfterLayout(ScreenHost host)
        {
        }

        // ------------------------------------------------------------------

        /// <summary>Bir eylemi çalıştırıp sonucunu bildirim olarak gösterir.</summary>
        protected Action Act(Func<ActionResult> action)
        {
            return () => Ui.Report(action());
        }

        /// <summary>Dükkânı kapatma onayı (kiralıksa kapat, tapuluysa sat): geri gelecek parayı ve elemanları söyler.</summary>
        protected void AskCloseShop(ShopState shop)
        {
            var g = Game;
            string text = (shop.owned
                              ? "Dükkânı satarsın: ilan fiyatının %85'i"
                              : "Haftalık " + Money.Format(shop.weeklyRent) + " kirası biter. Depozito") +
                          " ve eşyaların %40'ı geri gelir: kasaya " + Money.Format(g.CloseRefund(shop)) + " girer.\n" +
                          "Bu dükkândaki geliştirmeler de gider." + StaffNote(shop, g.ActiveShop);
            Modal.Confirm(Ui.OverlayLayer, shop.District.Name + (shop.owned ? " dükkânını sat?" : " dükkânını kapat?"), text,
                shop.owned ? "Sat" : "Kapat", ButtonStyle.Red, Act(() => g.LeaveShop(g.State.shops.IndexOf(shop))), "x");
        }

        /// <summary>
        /// Başka dükkânına geç. Şu an çalıştığın dükkânda tezgâhtar yoksa sen gidince boş kalır (kirası da işler):
        /// o zaman "taşın, eskisi kapansın" ya da "açık kalsın" diye sorar.
        /// </summary>
        protected void AskSwitchShop(ShopState target)
        {
            var g = Game;
            var current = g.ActiveShop;
            if (current == null || current == target || g.TellerOf(current) != null)
            {
                Ui.Report(g.SwitchActiveShop(g.State.shops.IndexOf(target)));
                return;
            }
            var modal = Modal.Open(Ui.OverlayLayer, target.District.Name + " dükkânına geç", "shop");
            string why = current.District.Name + " dükkânında tezgâhtar yok: sen gidince kapalı kalır" +
                         (current.owned ? " (tapulu, kira yok)." : " ama haftalık " + Money.Format(current.weeklyRent) + " kirası işlemeye devam eder.") +
                         (g.State.inventory.Count > 0
                             ? " Tezgâhtaki " + g.State.inventory.Count + " saat orada kalır (taşınırsan seninle gelir)."
                             : "");
            var label = UIKit.MakeLabel(modal.Body, why, 32, Theme.TextSoft, TextAnchor.MiddleCenter);
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.MakeSpacer(modal.Body, 6f);
            UIKit.MakeButton(modal.Body, "Taşın, eskisi " + (current.owned ? "satılsın" : "kapansın"), ButtonStyle.Green, () =>
            {
                modal.Close();
                Ui.Report(g.MoveToShop(g.State.shops.IndexOf(target)));
            }, "key", 124f, 34, current.District.Name + (current.owned ? " satılır" : " kapanır") + ", kasaya +" +
                                 Money.Format(g.CloseRefund(current)) + " gelir");
            UIKit.MakeButton(modal.Body, "Açık kalsın, sadece geç", ButtonStyle.Blue, () =>
            {
                modal.Close();
                Ui.Report(g.SwitchActiveShop(g.State.shops.IndexOf(target)));
            }, "flag", 124f, 34, "şube olarak durur: saatleri vitrininde bekler, tezgâhtar tutarsan alıp satar");
            UIKit.MakeButton(modal.Body, "Vazgeç", ButtonStyle.Dark, modal.Close, "x", 100f, 32);
        }

        /// <summary>Dükkân kapanınca elemanlarına ne olacağı (temizlikçi, temizlikçisi olmayan dükkânına geçer).</summary>
        private string StaffNote(ShopState closing, ShopState stay)
        {
            var g = Game;
            string note = "";
            var teller = g.TellerOf(closing);
            var cleaner = g.CleanerOf(closing);
            if (teller != null) note += "\nTezgâhtar " + teller.name + " boşta kalır (maaşı sürer).";
            if (cleaner != null)
                note += stay != null && stay != closing && g.CleanerOf(stay) == null
                    ? "\nTemizlikçi " + cleaner.name + " " + stay.District.Name + " dükkânına geçer."
                    : "\nTemizlikçi " + cleaner.name + " boşta kalır (maaşı sürer).";
            return note;
        }

        /// <summary>
        /// Eşyaların dükkân içindeki yeri: x, y (sahnenin tepesinden), genişlik, yükseklik. Sahne, arka planın
        /// alttaki 1240 piksellik kısmıdır. Tools/ArtGen/art.js içindeki FURNITURE_SLOTS ile aynı olmalı.
        /// Her semtin eşyaları kendi aralarında birbirini kapatmayacak yerlere oturur.
        /// </summary>
        private static readonly Dictionary<string, Rect> FurnitureSlots = new Dictionary<string, Rect>
        {
            // Mahalle Arası
            { "guguklu", new Rect(25f, -330f, 190f, 420f) },
            { "kanarya", new Rect(470f, -700f, 180f, 340f) },
            { "bitki", new Rect(10f, 180f, 160f, 250f) },
            { "kasa", new Rect(215f, 270f, 150f, 160f) },
            { "kedi", new Rect(400f, 268f, 210f, 160f) },
            { "semaver", new Rect(620f, 130f, 150f, 300f) },
            { "tavla", new Rect(770f, 170f, 300f, 260f) },
            // Kapalıçarşı
            { "cini", new Rect(175f, -610f, 250f, 300f) },
            { "fener", new Rect(640f, -720f, 260f, 340f) },
            { "bakir_tabela", new Rect(900f, -640f, 170f, 320f) },
            { "hali", new Rect(490f, -340f, 320f, 230f) },
            { "sandik", new Rect(15f, 250f, 230f, 180f) },
            { "ekspertiz", new Rect(395f, 150f, 240f, 280f) },
            { "sedef_sehpa", new Rect(760f, 200f, 300f, 230f) },
            // Kadıköy
            { "tuval", new Rect(240f, -610f, 320f, 240f) },
            { "vapur", new Rect(590f, -560f, 300f, 190f) },
            { "tabela", new Rect(890f, -650f, 170f, 330f) },
            { "sifreli_kasa", new Rect(850f, -10f, 180f, 220f) },
            { "boga", new Rect(0f, 130f, 195f, 300f) },
            { "gramofon", new Rect(200f, 90f, 190f, 340f) },
            { "espresso", new Rect(610f, 140f, 200f, 290f) },
            // Bağdat Caddesi
            { "manzara", new Rect(250f, -580f, 300f, 210f) },
            { "sertifika", new Rect(250f, -320f, 220f, 150f) },
            { "dis_vitrin", new Rect(0f, -330f, 230f, 520f) },
            { "akvaryum", new Rect(545f, -230f, 240f, 660f) },
            { "parmak_kasa", new Rect(228f, 262f, 150f, 168f) },
            { "makaron", new Rect(360f, 180f, 180f, 250f) },
            { "koltuk", new Rect(770f, 150f, 310f, 280f) },
            // Nişantaşı
            { "avize", new Rect(600f, -700f, 220f, 300f) },
            { "kurma_dolabi", new Rect(250f, -610f, 320f, 250f) },
            { "portre", new Rect(830f, -280f, 210f, 260f) },
            { "buyuk_kasa", new Rect(845f, -5f, 180f, 230f) },
            { "bust", new Rect(25f, -230f, 190f, 660f) },
            { "piyano", new Rect(225f, 90f, 430f, 340f) },
            { "kordon", new Rect(650f, 240f, 200f, 190f) },
        };

        /// <summary>Duvara gömülü olanlar: önlerindeki eşyalardan önce çizilir.</summary>
        private static readonly string[] InWall = { "buyuk_kasa", "sifreli_kasa" };

        private const float BackdropHeight = 2340f;
        private const float SceneTop = BackdropHeight - 1240f; // sahnenin arka plan resmindeki üst kenarı

        private static void PlaceFurniture(Image bg, string id, Rect slot)
        {
            if (Art.Get("Furniture/" + id) == null) return;
            var item = UIKit.MakeArt(bg.transform, "Furniture/" + id, id);
            UIKit.Set(item.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(slot.x, -(SceneTop + slot.y)), slot.size);
        }

        /// <summary>İki eşyanın yeri belirgin biçimde çakışıyor mu (kenarlardaki küçük taşmalar sayılmaz)?</summary>
        private static bool Crowds(Rect a, Rect b)
        {
            float w = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin);
            float h = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            if (w <= 0f || h <= 0f) return false;
            float smaller = Mathf.Min(a.width * a.height, b.width * b.height);
            return w * h > smaller * 0.12f;
        }

        /// <summary>
        /// Dükkândaki eşyaları sahneye diz: önce semtin kendi eşyaları (önce duvara gömülüler, sonra listedeki sıra),
        /// sonra eski kayıtlardan kalan başka semt eşyaları (sadece semtin eşyalarıyla çakışmıyorsa).
        /// </summary>
        private static void PlaceAllFurniture(Image bg, ShopState shop)
        {
            var placed = new List<Rect>();
            for (int pass = 0; pass < 2; pass++)
            {
                bool own = pass == 0;
                foreach (var id in InWall) Place(bg, shop, id, own, placed);
                foreach (var def in Furniture.All)
                    if (System.Array.IndexOf(InWall, def.Id) < 0) Place(bg, shop, def.Id, own, placed);
            }
        }

        private static void Place(Image bg, ShopState shop, string id, bool own, List<Rect> placed)
        {
            Rect slot;
            if (!shop.HasFurniture(id) || !FurnitureSlots.TryGetValue(id, out slot)) return;
            if (Furniture.SoldIn(Furniture.Get(id), shop.districtId) != own) return;
            if (!own)
                foreach (var r in placed)
                    if (Crowds(r, slot)) return;
            PlaceFurniture(bg, id, slot);
            placed.Add(slot);
        }

        /// <summary>Eşyanın çizim boyutu (mağaza kartlarında oranı korumak için).</summary>
        protected static Vector2 FurnitureSize(string id)
        {
            Rect r;
            return FurnitureSlots.TryGetValue(id, out r) ? r.size : new Vector2(200f, 200f);
        }

        /// <summary>Eşyanın dükkân sahnesindeki yeri: x soldan, y sahnenin (arka planın alttan 1240 biriminin) tepesinden.</summary>
        protected static Rect FurnitureSlot(string id)
        {
            Rect r;
            return FurnitureSlots.TryGetValue(id, out r) ? r : new Rect(440f, 100f, 200f, 200f);
        }

        /// <summary>
        /// Dükkânın içi: semte göre duvar ve dükkâna alınmış eşyalar. Alttan hizalanır; uzun ekranlarda üstte
        /// daha çok duvar görünür. brightness &lt; 1 ise karartılır (vitrin, listeler). sign: tabela duvarın tepesine
        /// çizilsin mi (sadece kamera kaydı; dükkân ekranı tabelayı HangSign ile üst çubuğun altına asar).
        /// </summary>
        protected static Image ShopBackdrop(RectTransform root, ShopState shop, float brightness = 1f, List<Trophy> trophies = null,
            bool sign = false)
        {
            string districtId = shop != null ? shop.districtId : Districts.StartId;
            string path = "Shop/background_" + districtId;
            if (Art.Get(path) == null) path = "Shop/background_" + Districts.StartId;
            var bg = UIKit.MakeArt(root, path, "Backdrop");
            UIKit.PlaceBottom(bg.rectTransform, 0f, -30f, 1080f, BackdropHeight);

            if (shop != null)
            {
                WallPaint(bg.rectTransform, shop);
                if (sign) ShopSign(bg.rectTransform, shop, 252f);
            }
            if (trophies != null && trophies.Count > 0) TrophyShelf(bg.rectTransform, trophies);

            if (shop != null && shop.furniture != null)
            {
                // Sabit sırayla çiz ki üst üste binmeler hep aynı olsun.
                PlaceAllFurniture(bg, shop);
            }

            if (brightness < 1f)
            {
                var dim = UIKit.MakeImage(root, null, new Color(0f, 0f, 0f, 1f - brightness), "Dim");
                UIKit.Stretch(dim.rectTransform);
            }
            return bg;
        }

        // Arka plan resminde duvarın (lambrinin üstü) alt kenarı
        private const float WallBottom = 1290f;

        /// <summary>Mobilyacıdan seçilen duvar rengi: duvarın üstüne yarı saydam boya.</summary>
        private static void WallPaint(RectTransform bg, ShopState shop)
        {
            if (shop.wall <= 0) return;
            var look = Looks.Current(shop, LookPart.Wall);
            var paint = UIKit.MakeImage(bg, null, Theme.WithAlpha(Theme.Hex((uint)look.Color), look.Quality >= 2 ? 0.5f : 0.55f), "WallPaint");
            paint.raycastTarget = false;
            UIKit.Set(paint.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(1080f, WallBottom));
            if (look.Quality >= 2)
            {
                // Altın varak: duvarda hafif parıltılar
                for (int i = 0; i < 14; i++)
                {
                    float x = 60f + (i * 377f) % 960f, y = 420f + (i * 211f) % 820f;
                    var dot = UIKit.MakeIcon(bg, "sparkle", 26f + (i % 3) * 8f, new Color(1f, 0.93f, 0.7f, 0.35f));
                    dot.raycastTarget = false;
                    UIKit.Set(dot.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(x, -y), dot.rectTransform.sizeDelta);
                }
            }
        }

        protected const float SignHeight = 92f;
        private const float SignFont = 50f;

        /// <summary>
        /// Dükkânın tabelası, ikinci çip satırının hemen altında: ekran ne kadar uzun olursa olsun üst çubuğun arkasında
        /// kalmaz. Sahneye yer yoksa (kısa ekran) asılmaz. Kapladığı alt kenarı döndürür (tepeden).
        /// </summary>
        protected static float HangSign(ScreenHost host, ShopState shop, float stageTop)
        {
            float h = host.Root.rect.height;
            float bottom = host.MiniRowBottom + 14f + SignHeight;
            if (h > 1000f && h - stageTop < bottom - 30f) return host.MiniRowBottom;
            ShopSign(host.Root, shop, host.MiniRowBottom + 14f);
            return bottom;
        }

        /// <summary>Tabela (mobilyacıdan seçilen): adı tek satırda, levha adın uzunluğuna göre genişler.</summary>
        private static void ShopSign(RectTransform bg, ShopState shop, float top)
        {
            var look = Looks.Current(shop, LookPart.Sign);
            Color plate = Theme.Hex((uint)look.Color), text = look.Quality == 0 ? Theme.Hex(0xF1E6CF) : look.Quality == 1
                ? Theme.Hex(0x3A2A12) : Theme.Hex(0xE8C46A);
            var sign = UIKit.MakePanel(bg, plate, 18f, "ShopSign");
            sign.raycastTarget = false;
            string name = UIKit.UpperTr(ShopNames.Title(shop));
            float width = Mathf.Clamp(name.Length * SignFont * 0.74f + 84f, 340f, 860f);
            UIKit.Set(sign.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -top), new Vector2(width, SignHeight));
            UIKit.AddShadow(sign, new Color(0f, 0f, 0f, 0.45f), 6f);
            if (look.Quality >= 1)
            {
                var rim = UIKit.MakeOutline(sign.transform, look.Quality == 1 ? Theme.Hex(0xE6C27A) : Theme.Hex(0xC9A24A), 18f);
                rim.raycastTarget = false;
            }
            var label = UIKit.MakeBold(sign.transform, name, Mathf.RoundToInt(Mathf.Min(SignFont, (width - 60f) / (name.Length * 0.74f))),
                text, TextAnchor.MiddleCenter);
            UIKit.Stretch(label.rectTransform, 18f, 18f, 6f, 6f);
            label.raycastTarget = false;
            if (look.Quality >= 2) UIKit.AddShadow(label, new Color(0f, 0f, 0f, 0.6f), 3f);
        }

        /// <summary>Tamirci yarışmasında kazanılan kupalar ve madalyalar: duvardaki küçük raf.</summary>
        private static void TrophyShelf(RectTransform bg, List<Trophy> trophies)
        {
            const int max = 4;
            var shelf = UIKit.MakePanel(bg, Theme.Hex(0x5A3A22), 6f, "TrophyShelf");
            shelf.raycastTarget = false;
            UIKit.Set(shelf.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -742f), new Vector2(226f, 16f));
            UIKit.AddShadow(shelf, new Color(0f, 0f, 0f, 0.5f), 5f);
            // En iyi dereceler önde
            var shown = new List<Trophy>(trophies);
            shown.Sort((a, b) => a.place != b.place ? a.place.CompareTo(b.place) : b.day.CompareTo(a.day));
            int count = Mathf.Min(max, shown.Count);
            for (int i = 0; i < count; i++)
            {
                var t = shown[i];
                var color = t.place == 1 ? Theme.Hex(0xF2C14E) : t.place == 2 ? Theme.Hex(0xC9D1D9) : Theme.Hex(0xC07A43);
                float size = t.place == 1 ? 78f : 60f;
                var cup = UIKit.MakeIcon(bg, "trophy", size, color);
                cup.raycastTarget = false;
                UIKit.Set(cup.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 0f), new Vector2(46f + i * 52f, -742f),
                    new Vector2(size, size));
            }
            if (shown.Count > max)
            {
                var more = UIKit.MakeBold(bg, "+" + (shown.Count - max), 26, Theme.GoldLight, TextAnchor.MiddleCenter);
                UIKit.Set(more.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(130f, -760f), new Vector2(120f, 34f));
            }
        }

        /// <summary>Tezgâh camının rengi (mobilyacıdan seçilen cam).</summary>
        // Tezgâh çiziminin (Shop/counter, 1080 x 260) camlı bölmesi: x 36..1044, üstten 74..224
        protected const float CounterArtHeight = 260f;
        protected const float GlassLeft = 36f;
        protected const float GlassWidth = 1008f;
        protected const float GlassFromTop = 224f;
        protected const float GlassHeight = 150f;
        protected const int GlassSlots = 8;

        /// <summary>
        /// Tezgâh (camı hariç) ve camlı bölmesinde vitrindeki saatlerimizden en çok sekizi (hiddenId'ler hariç).
        /// counterBottom tezgâhın alt kenarının alttan yüksekliği. Saatlerin üstüne cam için ayrıca CounterGlass çağrılır.
        /// </summary>
        protected static void CounterWithStock(RectTransform root, IList<WatchItem> inventory, float counterBottom,
            int hiddenId = 0, int hiddenId2 = 0)
        {
            var counter = UIKit.MakeArt(root, "Shop/counter", "Counter");
            UIKit.PlaceBottom(counter.rectTransform, 0f, counterBottom, 1080f, CounterArtHeight);

            var shown = new List<WatchItem>();
            foreach (var w in inventory)
            {
                if (w.id == hiddenId || w.id == hiddenId2 || w.Model == null) continue;
                shown.Add(w);
                if (shown.Count >= GlassSlots) break;
            }
            if (shown.Count == 0) return;

            const float width = 86f;
            float glassBottom = counterBottom + CounterArtHeight - GlassFromTop;
            float step = GlassWidth / GlassSlots;
            // Saatler ortadan dağılsın: az saat varken tezgâhın ortasında dursun.
            float start = GlassLeft + (GlassWidth - step * shown.Count) / 2f;
            for (int i = 0; i < shown.Count; i++)
            {
                float cx = start + step * (i + 0.5f);
                var shadow = UIKit.MakeArt(root, "UI/shadow", "DisplayShadow");
                shadow.color = new Color(1f, 1f, 1f, 0.6f);
                shadow.raycastTarget = false;
                UIKit.PlaceBottom(shadow.rectTransform, cx - 540f, glassBottom + 2f, width + 24f, 26f);

                var watch = WatchIcon.Create(root, shown[i].Model, width, shown[i].defects);
                UIKit.PlaceBottom(watch, cx - 540f, glassBottom + (GlassHeight - width * WatchIcon.Aspect) / 2f + 2f,
                    width, width * WatchIcon.Aspect);
                watch.localRotation = Quaternion.Euler(0f, 0f, i % 2 == 0 ? -6f : 6f);
                foreach (var g in watch.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            }
        }

        /// <summary>Tezgâhın camı (vitrindeki saatlerin üstüne), dükkânın cam görünüşünün renginde.</summary>
        protected static Image CounterGlass(RectTransform root, ShopState shop, float counterBottom)
        {
            var glass = UIKit.MakeArt(root, "Shop/counter_glass", "CounterGlass");
            glass.color = GlassTint(shop);
            UIKit.PlaceBottom(glass.rectTransform, 0f, counterBottom, 1080f, CounterArtHeight);
            return glass;
        }

        private static Color GlassTint(ShopState shop)
        {
            if (shop == null || shop.glass <= 0) return Color.white;
            var c = Theme.Hex((uint)Looks.Current(shop, LookPart.Glass).Color);
            return Color.Lerp(Color.white, c, 0.6f);
        }

        /// <summary>İkinci satırın sol köşesine, yan yana küçük çipler dizilen bir satır.</summary>
        protected static RectTransform MiniRowLeft(ScreenHost host)
        {
            var row = UIKit.MakeRect("MiniRow", host.Root);
            var h = UIKit.HStack(row.gameObject, 12f, 0, TextAnchor.MiddleLeft);
            h.childControlHeight = false;
            h.childForceExpandWidth = false;
            UIKit.FitContent(row.gameObject, true, false);
            row.anchorMin = row.anchorMax = new Vector2(0f, 1f);
            row.pivot = new Vector2(0f, 1f);
            row.sizeDelta = new Vector2(0f, GameUI.MiniChipHeight);
            row.anchoredPosition = new Vector2(26f, -host.MiniRowTop);
            return row;
        }

        /// <summary>Geri dönüş çipi: ok + yer adı (ör. "Harita").</summary>
        protected static void BackChip(Transform row, string label, Action onClick)
        {
            var chip = UIKit.MakeChip(row, "arrowleft", label, GameUI.MiniChipHeight, 32, Theme.Gold, null, true);
            UIKit.AddButton(chip.GetComponent<Image>(), onClick);
        }

        /// <summary>İkinci satırdaki küçük çip (sol ya da sağ köşe).</summary>
        protected static RectTransform MiniChip(ScreenHost host, bool right, string icon, string text, Color? iconColor = null)
        {
            var chip = UIKit.MakeChip(host.Root, icon, text, GameUI.MiniChipHeight, 32, iconColor, null, true);
            chip.anchorMin = chip.anchorMax = new Vector2(right ? 1f : 0f, 1f);
            chip.pivot = new Vector2(right ? 1f : 0f, 1f);
            chip.anchoredPosition = new Vector2(right ? -26f : 26f, -host.MiniRowTop);
            return chip;
        }

        /// <summary>Saatin marka adı (büyük harf, sınıf renginde gösterilir).</summary>
        protected static string BrandText(WatchModel model)
        {
            return UIKit.UpperTr(model.BrandLabel);
        }

        protected static RectTransform TierTag(Transform parent, WatchTier tier, int fontSize = 26, float height = 48f)
        {
            return UIKit.MakeTag(parent, Catalog.TierName(tier), Theme.TierColor(tier), Theme.Text, fontSize, height);
        }

        /// <summary>Saatin kategorileri tek çipte: "Kronograf · Çelik bilezik" (hiçbiri yoksa null).</summary>
        protected static RectTransform CategoryTag(Transform parent, WatchModel model, int fontSize = 22, float height = 40f,
            int max = int.MaxValue)
        {
            var cats = Trends.CategoriesOf(model);
            if (cats.Count == 0) return null;
            return UIKit.MakeTag(parent, Trends.CategoryText(model, max), new Color(1f, 1f, 1f, 0.12f), Theme.TextSoft, fontSize, height,
                Trends.Icon(cats[0]));
        }

        /// <summary>Kategori çipini kendi satırında ekler (sütun düzenli kartlar için).</summary>
        protected static void CategoryRow(Transform column, WatchModel model, int fontSize = 22, float height = 40f,
            TextAnchor align = TextAnchor.MiddleLeft)
        {
            if (Trends.CategoriesOf(model).Count == 0) return;
            var row = UIKit.MakeRow(column, 8f);
            row.GetComponent<HorizontalLayoutGroup>().childAlignment = align;
            CategoryTag(row, model, fontSize, height);
        }

        /// <summary>Saatin durumu kaç yıldız: Hasarlı 1 ... Sıfır 5.</summary>
        protected static int Stars(WatchCondition condition)
        {
            return Mathf.Clamp((int)condition + 1, 1, 5);
        }

        /// <summary>Liste ekranlarının başlık kartı: ikon rozeti + başlık + açıklama.</summary>
        protected static RectTransform HeaderCard(Transform list, string icon, string title, string description)
        {
            var card = UIKit.MakeCard(list, null, 32, 16);
            var row = UIKit.MakeRow(card, 24f);
            var badge = UIKit.MakeCircle(row, Theme.Gold, "Badge");
            UIKit.FixedSize(badge.gameObject, 96f, 96f);
            var ic = UIKit.MakeIcon(badge.transform, icon, 58f, Theme.OnGold);
            UIKit.Place(ic.rectTransform, 58f, 58f);
            var col = UIKit.MakeColumn(row, 4f);
            var t = UIKit.MakeLabel(col, title, Theme.FontTitle, Theme.TextWarm, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.AddShadow(t);
            if (!string.IsNullOrEmpty(description))
                UIKit.MakeLabel(col, description, Theme.FontSmall, Theme.TextMuted);
            return card;
        }
    }
}
