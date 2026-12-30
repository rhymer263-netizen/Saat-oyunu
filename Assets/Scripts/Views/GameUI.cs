using System.Collections.Generic;
using SaatOyunu.App;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Tüm arayüzün kökü: ortadaki ekran (sahne ya da liste), üstte gün/kasa/itibar çipleri,
    /// altta üç sekme (Dükkân, Harita, Telefon), bildirimler ve pencereler.
    /// Oyun ana menüyle açılır (Place.Menu); menüde üst çiplerle sekmeler gizlenir ve ekran tüm boyu kaplar.
    /// Toptancı, mobilyacı, reklam ajansı ve güvenlik şirketi haritadaki mekânlardır; vitrin dolabına
    /// dükkândaki tezgâhtan gidilir. Gidilebilen her yer bir <see cref="Place"/>'tir.
    /// Oyun durumu her değiştiğinde (ShopGame.Changed) aktif ekran baştan çizilir; bu basit yöntem
    /// arayüz ile oyun durumunun hiç ayrışmamasını sağlar.
    /// </summary>
    public sealed class GameUI : MonoBehaviour
    {
        public enum Tab
        {
            Dukkan = 0,
            Harita = 1,
            Telefon = 2,
        }

        /// <summary>Ekranda gösterilebilen yerler.</summary>
        public enum Place
        {
            Shop = 0,      // dükkânın içi (tezgâh)
            Cabinet = 1,   // vitrin dolabı: etiket fiyatları
            Map = 2,       // İstanbul haritası: semtler ve mekânlar
            Supplier = 3,  // toptancı
            Furniture = 4, // mobilyacı: vitrin dolabı + eşyalar
            Ads = 5,       // reklam ajansı
            Security = 6,  // güvenlik şirketi
            Phone = 7,     // telefon: Saatgram, Zaman Bank, Canlı Mezat, Takvim, Rozetler
            Fair = 8,      // saat fuarı (ayda bir hafta sonu)
            Flea = 9,      // bit pazarı (ayın ilk ve son pazarı)
            Collection = 10, // koleksiyon duvarı (vitrinden ya da ana menüden açılır)
            Menu = 11,     // ana menü (oyun buradan başlar; üst çubuktaki menü düğmesi ve geri tuşu da açar)
            Workshop = 12, // saat atölyesi (Bağdat Caddesi)
            Factory = 13,  // saat fabrikası (Nişantaşı)
            AuctionHall = 14, // mezat salonu (pazar günleri)
            Tower = 15,    // saat kulesi meydanı (belediye başkanının görevi)
            Contest = 16,  // Tamirciler Kupası (ayda bir sabah)
            Master = 17,   // Hikmet Usta'nın tezgâhı (ayda bir sabah)
            Show = 18,     // "Kaç Para Eder?" stüdyosu (ayda bir sabah)
            Brand = 19,    // "Hangi Marka?" stüdyosu (ayda bir sabah)
            Room = 20,     // dükkânını döşe: eşyaların yeri, duvar, zemin, tezgâh
        }

        private static readonly string[] TabNames = { "Dükkân", "Harita", "Telefon" };
        private static readonly string[] TabIcons = { "shop", "map", "phone" };

        // Ölçüler (arayüz birimi; ekran 1080 birim genişliğindedir)
        public const float TabBarHeight = 150f;
        public const float HudTop = 30f;          // üst çiplerin güvenli alanın tepesinden uzaklığı
        public const float HudChipHeight = 88f;
        public const float MiniRowTop = 140f;     // ikinci satır küçük çipler (ekranlar kendisi koyar)
        public const float MiniChipHeight = 62f;

        private GameController _controller;
        private ShopGame _boundGame;
        private ScreenView[] _screens;
        private Place _place = Place.Menu;
        private Place? _menuReturn;   // menü oyunun ortasında açıldıysa geri dönülecek yer

        private SafeAreaFitter _fitter;
        private RectTransform _column;
        private RectTransform _content;
        private RectTransform _hudShade;
        private RectTransform _hudRow;
        private RectTransform _tabBar;
        private GameObject _menuBadge;
        private Text _menuBadgeText;
        private RectTransform _overlay;
        private ScreenHost _host;
        private ScreenView _built; // şu an çizili ekran
        private string _lastScreenKey;
        private bool _refreshQueued;
        private Toast _toast;
        private GuideStrip _guide; // ilk günlerin görev şeridi
        private bool _guideShown;

        private Text _dayText;
        private Text _moneyText;
        private Text _reputationText;
        private readonly List<Image> _tabBackgrounds = new List<Image>();
        private readonly List<Image> _tabIcons = new List<Image>();
        private readonly List<Text> _tabLabels = new List<Text>();

        public ShopGame Game => _controller.Game;
        public GameController Controller => _controller;
        public Tab CurrentTab => TabOf(_place);
        public Place CurrentPlace => _place;

        public static Tab TabOf(Place place)
        {
            if (place == Place.Phone) return Tab.Telefon;
            if (place == Place.Menu) return Tab.Dukkan;
            return place == Place.Shop || place == Place.Cabinet || place == Place.Collection || place >= Place.Contest ? Tab.Dukkan : Tab.Harita;
        }

        /// <summary>Açılır pencerelerin ve bildirimlerin eklendiği en üst katman (tüm ekranı kaplar).</summary>
        public Transform OverlayLayer => _overlay;

        /// <summary>Çentik / durum çubuğu payı.</summary>
        public float TopInset => _fitter != null ? _fitter.TopInset : 0f;

        /// <summary>Alttaki güvenli alan payı (ana sayfa çubuğu); menü ekranın en altına kadar uzanır.</summary>
        public float BottomInset => _fitter != null ? _fitter.BottomInset : 0f;

        public static GameUI Create(GameController controller)
        {
            var go = new GameObject("UI", typeof(RectTransform));
            go.layer = 5;
            DontDestroyOnLoad(go);

            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(SafeAreaFitter.ReferenceWidth, SafeAreaFitter.ReferenceHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0f;
            scaler.referencePixelsPerUnit = 100f;

            go.AddComponent<GraphicRaycaster>();

            var ui = go.AddComponent<GameUI>();
            ui.Build(controller, scaler);
            return ui;
        }

        // ------------------------------------------------------------------
        //  Kurulum
        // ------------------------------------------------------------------

        private void Build(GameController controller, CanvasScaler scaler)
        {
            _controller = controller;
            _controller.GameReplaced += OnGameReplaced;

            var canvasRect = (RectTransform)transform;

            var background = UIKit.MakePanel(canvasRect, Theme.Background, 0f, "Background");
            UIKit.Stretch(background.rectTransform);

            // Telefon genişliğinde sütun: ekran (sahne/liste), üst bilgi, sekmeler.
            _column = UIKit.MakeRect("Column", canvasRect);
            UIKit.Stretch(_column);
            _fitter = _column.gameObject.AddComponent<SafeAreaFitter>();
            _fitter.Scaler = scaler;

            _content = UIKit.MakeRect("Content", _column);
            UIKit.Stretch(_content);

            BuildHud(_column);
            BuildTabBar(_column);

            _guide = GuideStrip.Create(_column, this);

            _overlay = UIKit.MakeRect("Overlay", canvasRect);
            UIKit.Stretch(_overlay);
            _toast = Toast.Create(_overlay);

            _screens = new ScreenView[]
            {
                new ShopScreen(this),          // Place.Shop
                new InventoryScreen(this),     // Place.Cabinet
                new DistrictsScreen(this),     // Place.Map
                new SupplierScreen(this),      // Place.Supplier
                new FurnitureStoreScreen(this), // Place.Furniture
                new AdAgencyScreen(this),      // Place.Ads
                new SecurityScreen(this),      // Place.Security
                new PhoneScreen(this),         // Place.Phone
                new FairScreen(this),          // Place.Fair
                new FleaScreen(this),          // Place.Flea
                new CollectionScreen(this),    // Place.Collection
                new MenuScreen(this),          // Place.Menu
                new AtolyeScreen(this),        // Place.Workshop
                new FabrikaScreen(this),       // Place.Factory
                new AuctionHallScreen(this),   // Place.AuctionHall
                new TowerScreen(this),         // Place.Tower
                new ContestScreen(this),       // Place.Contest
                new MasterScreen(this),        // Place.Master
                new ShowScreen(this),          // Place.Show
                new BrandScreen(this),         // Place.Brand
                new RoomScreen(this),          // Place.Room
            };

            // Göstererek öğreten el (her şeyin üstünde, kendi tuvali)
            Tutorial.Create(canvasRect, _overlay);

            _fitter.Changed += OnLayoutChanged;
            _fitter.Apply(true);

            Bind(controller.Game);
            _screens[(int)_place].OnShow();
            RefreshNow();
        }

        private void BuildHud(Transform parent)
        {
            var shade = UIKit.MakeImage(parent, Sprites.FadeTop, Theme.HudShade, "HudShade");
            _hudShade = shade.rectTransform;

            _hudRow = UIKit.MakeRect("Hud", parent);
            var h = UIKit.HStack(_hudRow.gameObject, 14f, 0, TextAnchor.MiddleCenter);
            h.padding = new RectOffset(26, 26, 0, 0);
            h.childControlHeight = false;

            // Menü butonu
            var menu = UIKit.MakePanel(_hudRow, Theme.ChipFill, HudChipHeight * 0.5f, "Menu");
            UIKit.MakeOutline(menu.transform, Theme.ChipBorder, HudChipHeight * 0.5f);
            UIKit.FixedSize(menu.gameObject, HudChipHeight, HudChipHeight);
            var menuIcon = UIKit.MakeIcon(menu.transform, "menu", 50f, Theme.TextWarm);
            UIKit.Place(menuIcon.rectTransform, 50f, 50f);
            UIKit.AddButton(menu, OpenMenu);

            // Ödülü alınmamış rozet varsa menü düğmesinin köşesinde kırmızı sayı
            var badge = UIKit.MakeCircle(menu.transform, Theme.Negative, "Badge");
            UIKit.Set(badge.rectTransform, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(-8f, -8f), new Vector2(40f, 40f));
            UIKit.MakeOutline(badge.transform, Theme.Text, 20f);
            _menuBadgeText = UIKit.MakeBold(badge.transform, "", 24, Theme.Text, TextAnchor.MiddleCenter);
            UIKit.Stretch(_menuBadgeText.rectTransform);
            _menuBadge = badge.gameObject;

            _dayText = ChipLabel(UIKit.MakeChip(_hudRow, "calendar", "1", HudChipHeight, 46, null, "GÜN"));
            UIKit.MakeSpacer(_hudRow, -1f, 1f);
            _moneyText = ChipLabel(UIKit.MakeChip(_hudRow, "coin", "0 TL", HudChipHeight, 46));
            UIKit.MakeSpacer(_hudRow, -1f, 1f);
            _reputationText = ChipLabel(UIKit.MakeChip(_hudRow, "star", "0", HudChipHeight, 46));
        }

        private static Text ChipLabel(RectTransform chip)
        {
            var texts = chip.GetComponentsInChildren<Text>(true);
            return texts[texts.Length - 1];
        }

        private void BuildTabBar(Transform parent)
        {
            var bar = UIKit.MakeImage(parent, null, Theme.TabBar, "TabBar");
            bar.raycastTarget = true;
            _tabBar = bar.rectTransform;

            var line = UIKit.MakeImage(bar.transform, null, Theme.TabBarLine, "Line");
            UIKit.DockTop(line.rectTransform, 3f);

            var row = UIKit.MakeRect("Tabs", bar.transform);
            UIKit.DockTop(row, TabBarHeight);
            var h = UIKit.HStack(row.gameObject, 10f, 0, TextAnchor.MiddleCenter, true);
            h.padding = new RectOffset(14, 14, 0, 0);
            h.childControlHeight = false;

            for (int i = 0; i < TabNames.Length; i++)
            {
                var tab = (Tab)i;
                var bg = UIKit.MakeImage(row, Sprites.Bevel, Color.clear, "Tab");
                bg.type = Image.Type.Sliced;
                bg.pixelsPerUnitMultiplier = Sprites.BevelRadius / 30f;
                UIKit.SetLayout(bg.gameObject, minHeight: 128f, preferredHeight: 128f, flexibleWidth: 1f);
                bg.rectTransform.sizeDelta = new Vector2(0f, 128f);
                var v = UIKit.VStack(bg.gameObject, 2f, 0, TextAnchor.MiddleCenter);
                v.childForceExpandWidth = false;
                v.childControlHeight = false;
                v.padding = new RectOffset(0, 0, 0, 8);

                var icon = UIKit.MakeIcon(bg.transform, TabIcons[i], 66f, Theme.TabIdle);
                var label = UIKit.MakeBold(bg.transform, TabNames[i], 26, Theme.TabIdle, TextAnchor.MiddleCenter);
                UIKit.FitTextHeight(label, 26);
                Tutorial.Tag(UIKit.AddButton(bg, () => SelectTab(tab)), "tab." + i);

                _tabBackgrounds.Add(bg);
                _tabIcons.Add(icon);
                _tabLabels.Add(label);
            }
        }

        private void OnLayoutChanged()
        {
            float top = _fitter.TopInset, bottom = _fitter.BottomInset;

            ApplyChrome();
            UIKit.DockTop(_hudShade, top + 260f);
            UIKit.DockTop(_hudRow, HudChipHeight, top + HudTop);
            UIKit.DockBottom(_tabBar, TabBarHeight + bottom);
            UIKit.DockBottom((RectTransform)_guide.transform, GuideStrip.Height, TabBarHeight + bottom);

            _toast.SetTop(top + MiniRowTop + MiniChipHeight + 14f); // ikinci satırın (geri düğmesi, vitrin) altında
            _refreshQueued = true; // ekranlar üst payı kullanır: yeniden çiz
        }

        /// <summary>
        /// Ekran: sütunun tepesinden (çentiğin altı dahil) sekme çubuğuna kadar. Menüde üst çipler ve sekmeler
        /// gizlenir, ekran en alta kadar uzanır.
        /// </summary>
        private void ApplyChrome()
        {
            bool menu = _place == Place.Menu;
            _hudShade.gameObject.SetActive(!menu);
            _hudRow.gameObject.SetActive(!menu);
            _tabBar.gameObject.SetActive(!menu);
            float bottom = _fitter != null ? _fitter.BottomInset : 0f;
            _content.offsetMin = new Vector2(0f, menu ? 0f : bottom + TabBarHeight + (_guideShown ? GuideStrip.Height : 0f));
            _content.offsetMax = Vector2.zero;
        }

        // ------------------------------------------------------------------
        //  Oyun durumuna bağlanma ve yenileme
        // ------------------------------------------------------------------

        private void Bind(ShopGame game)
        {
            if (_boundGame != null)
            {
                _boundGame.Changed -= OnGameChanged;
                _boundGame.AchievementUnlocked -= OnAchievement;
            }
            _boundGame = game;
            if (_boundGame != null)
            {
                _boundGame.Changed += OnGameChanged;
                _boundGame.AchievementUnlocked += OnAchievement;
            }
        }

        /// <summary>Yeni rozet: kısa bildirim (ödül gün sonu fişinden, menüdeki Başarımlar'dan ya da telefondan alınır).</summary>
        private void OnAchievement(AchievementDef a)
        {
            _toast.Show("Yeni rozet: " + a.Name + "!" + (string.IsNullOrEmpty(a.RewardText) ? ""
                : " Ödülünü akşam fişinden al: " + a.RewardText + "."), true);
            Sfx.Play(Sfx.Kind.Fanfare, 0.6f);
        }

        private void OnGameReplaced()
        {
            _screens[(int)_place].OnHide();
            Bind(_controller.Game);
            _place = Place.Shop;
            _menuReturn = null;
            _lastScreenKey = null;
            foreach (var screen in _screens) screen.OnShow();
            ApplyChrome();
            RefreshNow();
        }

        private void OnGameChanged()
        {
            _refreshQueued = true;
        }

        private void OnDestroy()
        {
            Bind(null);
            if (_controller != null) _controller.GameReplaced -= OnGameReplaced;
            if (_fitter != null) _fitter.Changed -= OnLayoutChanged;
        }

        private void Update()
        {
            if (KeyInput.Back) HandleBack();
            _guide.Tick(OverlayBusy);
            HourChime();
        }

        public PhoneScreen Phone => (PhoneScreen)_screens[(int)Place.Phone];

        private int _chimeHour = -1;

        /// <summary>Saat kulesi bittiyse gerçek saatte saat başı çalar (oyun açıkken, hafifçe).</summary>
        private void HourChime()
        {
            var now = System.DateTime.Now;
            if (now.Hour == _chimeHour) return;
            bool first = _chimeHour < 0;
            _chimeHour = now.Hour;
            if (first || now.Minute != 0 || _place == Place.Menu || !Game.Tower.Done) return;
            Sfx.Chime(Game.Tower, 0.45f);
        }

        /// <summary>Açık pencere ya da mini oyun var mı (bildirimler sayılmaz)?</summary>
        private bool OverlayBusy
        {
            get
            {
                for (int i = 0; i < _overlay.childCount; i++)
                {
                    var child = _overlay.GetChild(i);
                    if (child.gameObject.activeSelf && child != _toast.transform) return true;
                }
                return false;
            }
        }

        /// <summary>İşaret ("tab.1") zaten içinde olduğumuz sekme mi? Rehberin eli orayı göstermesin.</summary>
        public bool AtTab(string tag)
        {
            if (tag == "tab.0") return _place == Place.Shop;
            if (tag == "tab.1") return _place == Place.Map;
            return tag == "tab.2" && _place == Place.Phone && ((PhoneScreen)_screens[(int)Place.Phone]).AtHome;
        }

        /// <summary>
        /// Geri tuşu (Android) / Esc: açık pencere ya da mini oyun varsa dokunmaz. Menüde açık Başarımlar/Ayarlar
        /// penceresini kapatır, yoksa oyuna döner (oyun açılışındaysa çıkmak isteyip istemediğini sorar); oyunda menüyü açar.
        /// </summary>
        private void HandleBack()
        {
            if (OverlayBusy) return;

            if (_place != Place.Menu)
            {
                OpenMenu();
                return;
            }
            var menu = (MenuScreen)_screens[(int)Place.Menu];
            if (menu.Back()) return;
            if (_menuReturn.HasValue)
            {
                LeaveMenu();
                return;
            }
            Modal.Confirm(_overlay, "Çıkış", "Oyundan çıkmak istiyor musun? İlerlemen kayıtlı.", "Çık", ButtonStyle.Red, () =>
            {
                _controller.SaveNow();
                Application.Quit();
            }, "x");
        }

        private void LateUpdate()
        {
            if (!_refreshQueued) return;
            _refreshQueued = false;
            RefreshNow();
        }

        /// <summary>Sekmeye geçer: Dükkân sekmesi dükkânın içine, Harita sekmesi haritaya götürür.</summary>
        public void SelectTab(Tab tab)
        {
            if (tab == Tab.Telefon && _place == Place.Phone)
            {
                ((PhoneScreen)_screens[(int)Place.Phone]).Home();
                return;
            }
            GoTo(tab == Tab.Dukkan ? Place.Shop : tab == Tab.Harita ? Place.Map : Place.Phone);
        }

        /// <summary>Bir yere gider (dükkân, vitrin dolabı, harita, haritadaki bir mekân ya da ana menü).</summary>
        public void GoTo(Place place)
        {
            if (place != _place)
            {
                _screens[(int)_place].OnHide();
                if (place == Place.Menu) _menuReturn = _place;
            }
            _place = place;
            _lastScreenKey = null;
            if (place == Place.Supplier) Game.GuideVisit(Onboarding.Supplier);
            else if (place == Place.Ads) Game.GuideVisit(Onboarding.Ads);
            else if (place == Place.Security) Game.GuideVisit(Onboarding.Security);
            _screens[(int)place].OnShow();
            ApplyChrome();
            RefreshNow();
        }

        /// <summary>Menüden, menünün açıldığı yere döner (oyun açılışındaysa dükkâna).</summary>
        public void LeaveMenu()
        {
            GoTo(_menuReturn ?? Place.Shop);
        }

        /// <summary>Üst bilgileri ve aktif ekranı hemen yeniden çizer.</summary>
        public void RefreshNow()
        {
            _refreshQueued = false;
            // Her dükkânın kendi müziği var; menüde ve akşam dükkân kapanınca sakin parça çalar
            Music.Request(_place == Place.Menu || Game.Phase == DayPhase.Evening ? MusicTrack.Menu : MusicTracks.ForDistrict(Game.ActiveDistrict.Id));
            RefreshHud();
            RefreshTabs();
            _guideShown = _guide.Refresh();
            ApplyChrome();
            RebuildScreen();
        }

        private bool _wasShort; // kasa bu akşamki ödemeye yetmiyor muydu (uyarı bir kez çıksın)

        private void RefreshHud()
        {
            var g = Game;
            _dayText.text = g.State.day.ToString();
            _moneyText.text = Money.Format(g.State.money);
            bool short_ = g.ShortTonight && !g.Bankrupt;
            _moneyText.color = g.State.money < 0 || short_ ? Theme.NegativeText : Theme.Text;
            // Gün içinde kasa bu akşamki kira/maaşın altına inince bir kez uyar (sabah bunu dükkân ekranı gösterir).
            if (short_ && !_wasShort && g.Phase == DayPhase.Open)
                ShowMessage("Dikkat: bu akşam " + Money.Format(g.DueTonight) + " ödenecek (kira, maaş) ama kasan yetmiyor! " +
                            "Saat sat ya da bankadan kredi çek, yoksa iflas edersin.", false);
            _wasShort = short_;
            _reputationText.text = g.State.reputation.ToString();
            int waiting = g.UnclaimedAchievements;
            _menuBadge.SetActive(waiting > 0);
            _menuBadgeText.text = waiting > 9 ? "9+" : waiting.ToString();
        }

        private void RefreshTabs()
        {
            for (int i = 0; i < _tabBackgrounds.Count; i++)
            {
                bool active = i == (int)CurrentTab;
                _tabBackgrounds[i].color = active ? Theme.GoldLight : Color.clear;
                _tabIcons[i].color = active ? Theme.OnGold : Theme.TabIdle;
                _tabLabels[i].color = active ? Theme.OnGold : Theme.TabIdle;
            }
        }

        private void RebuildScreen()
        {
            var screen = _screens[(int)_place];
            Lantern.On = Game.PowerCutToday && (_place == Place.Shop || _place == Place.Cabinet);
            string key = _place + "|" + screen.StateKey;
            float savedY = key == _lastScreenKey && _host != null && _host.Scroll != null
                ? _host.Scroll.content.anchoredPosition.y
                : 0f;
            _lastScreenKey = key;

            if (_built != null) _built.BeforeClear();
            _built = screen;
            UIKit.Clear(_content);
            _host = new ScreenHost(_content, TopInset);
            try
            {
                screen.Build(_host);
            }
            catch (System.Exception e)
            {
                // Bir ekran kurulamazsa oyuncu boş ekranda kalmasın: dükkâna dön (dükkân ve menüde dönecek yer yok).
                if (_place == Place.Shop || _place == Place.Menu) throw;
                Debug.LogException(e);
                _built = null;
                GoTo(Place.Shop);
                ShowMessage("Bir aksilik oldu, burası açılmadı. Dükkâna döndün.", false);
                return;
            }

            // Kaydırma konumunu koru (aynı ekranda bir buton basıldıysa yerinden zıplamasın)
            if (_host.Scroll != null)
            {
                var list = _host.Scroll.content;
                Canvas.ForceUpdateCanvases();
                LayoutRebuilder.ForceRebuildLayoutImmediate(list);
                float maxY = Mathf.Max(0f, list.rect.height - _host.Scroll.viewport.rect.height);
                list.anchoredPosition = new Vector2(0f, Mathf.Clamp(savedY, 0f, maxY));
            }
            screen.AfterLayout(_host);
        }

        // ------------------------------------------------------------------
        //  Ekranların kullandığı yardımcılar
        // ------------------------------------------------------------------

        /// <summary>Bir oyun eyleminin sonucunu bildirir (mesaj varsa kısa bildirim gösterir).</summary>
        public void Report(ActionResult result)
        {
            if (!string.IsNullOrEmpty(result.Message)) _toast.Show(result.Message, result.Ok);
        }

        public void ShowMessage(string message, bool success)
        {
            _toast.Show(message, success);
        }

        private void OpenMenu()
        {
            Sfx.Play(Sfx.Kind.Click, 0.7f);
            GoTo(Place.Menu);
        }
    }
}
