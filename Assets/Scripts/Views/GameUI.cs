using System.Collections.Generic;
using SaatOyunu.App;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Tüm arayüzün kökü: üst bilgi çubuğu, ortadaki ekran, alttaki sekmeler, bildirimler ve pencereler.
    /// Oyun durumu her değiştiğinde (ShopGame.Changed) aktif ekran baştan çizilir; bu basit yöntem
    /// arayüz ile oyun durumunun hiç ayrışmamasını sağlar.
    /// </summary>
    public sealed class GameUI : MonoBehaviour
    {
        public enum Tab
        {
            Dukkan = 0,
            Vitrin = 1,
            Toptanci = 2,
            Gelistir = 3,
            Semtler = 4,
        }

        private static readonly string[] TabNames = { "Dükkan", "Vitrin", "Toptancı", "Geliştir", "Semtler" };

        private GameController _controller;
        private ShopGame _boundGame;
        private ScreenView[] _screens;
        private Tab _tab = Tab.Dukkan;

        private RectTransform _column;
        private RectTransform _content;
        private RectTransform _overlay;
        private ScrollRect _scroll;
        private string _lastScreenKey;
        private bool _refreshQueued;
        private Toast _toast;

        private Text _dayText;
        private Text _moneyText;
        private Text _reputationText;
        private Text _shopLine;
        private readonly List<Image> _tabBackgrounds = new List<Image>();
        private readonly List<Text> _tabLabels = new List<Text>();

        public ShopGame Game => _controller.Game;
        public GameController Controller => _controller;

        /// <summary>Açılır pencerelerin ekleneceği en üst katman.</summary>
        public Transform OverlayLayer => _overlay;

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
            scaler.referenceResolution = new Vector2(1080f, 1920f);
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

            var safeArea = UIKit.MakeRect("SafeArea", canvasRect);
            UIKit.Stretch(safeArea);
            var fitter = safeArea.gameObject.AddComponent<SafeAreaFitter>();
            fitter.Scaler = scaler;
            fitter.CanvasRect = canvasRect;
            fitter.Apply(true);

            _column = UIKit.MakeRect("Column", safeArea);
            UIKit.Stretch(_column);
            var columnLayout = UIKit.VStack(_column.gameObject, 0f);
            columnLayout.childForceExpandHeight = false;

            BuildTopBar(_column);

            _content = UIKit.MakeRect("Content", _column);
            UIKit.SetLayout(_content.gameObject, flexibleHeight: 1f, minHeight: 200f);

            BuildTabBar(_column);

            _overlay = UIKit.MakeRect("Overlay", safeArea);
            UIKit.Stretch(_overlay);
            _toast = Toast.Create(_overlay);

            _screens = new ScreenView[]
            {
                new ShopScreen(this),
                new InventoryScreen(this),
                new SupplierScreen(this),
                new UpgradesScreen(this),
                new DistrictsScreen(this),
            };

            Bind(controller.Game);
            RefreshNow();
        }

        private void BuildTopBar(Transform parent)
        {
            var bar = UIKit.MakePanel(parent, Theme.SurfaceDeep, 0f, "TopBar");
            UIKit.SetLayout(bar.gameObject, minHeight: 200f, preferredHeight: 200f, flexibleHeight: 0f);
            var v = UIKit.VStack(bar.gameObject, 4f, 0);
            v.padding = new RectOffset(32, 32, 20, 16);

            var row = UIKit.MakeRow(bar.transform, 20f);
            UIKit.SetLayout(row.gameObject, minHeight: 116f, preferredHeight: 116f);

            _dayText = StatBlock(row, "GÜN", 150f, Theme.Text);
            _moneyText = StatBlock(row, "KASA", -1f, Theme.Accent);
            _reputationText = StatBlock(row, "İTİBAR", 170f, Theme.Text);

            var menu = UIKit.MakeButton(row, "MENÜ", Theme.Neutral, OpenMenu, Theme.FontSmall, null, 96f, 26f);
            UIKit.SetLayout(menu.gameObject, minWidth: 150f, preferredWidth: 150f, flexibleWidth: 0f);

            _shopLine = UIKit.MakeLabel(bar.transform, "", Theme.FontSmall, Theme.TextMuted, TextAnchor.MiddleLeft);
        }

        private static Text StatBlock(Transform row, string caption, float width, Color valueColor)
        {
            var col = UIKit.MakeColumn(row, 0f, width < 0f ? 1f : 0f);
            if (width > 0f) UIKit.SetLayout(col.gameObject, minWidth: width, preferredWidth: width);
            UIKit.MakeLabel(col, caption, Theme.FontTiny, Theme.TextMuted, TextAnchor.LowerLeft, FontStyle.Bold);
            var value = UIKit.MakeLabel(col, "-", Theme.FontLarge, valueColor, TextAnchor.UpperLeft, FontStyle.Bold);
            value.horizontalOverflow = HorizontalWrapMode.Overflow;
            return value;
        }

        private void BuildTabBar(Transform parent)
        {
            var bar = UIKit.MakePanel(parent, Theme.SurfaceDeep, 0f, "TabBar");
            UIKit.SetLayout(bar.gameObject, minHeight: 150f, preferredHeight: 150f, flexibleHeight: 0f);
            var h = UIKit.HStack(bar.gameObject, 12f, 0, TextAnchor.MiddleCenter, true);
            h.padding = new RectOffset(16, 16, 16, 16);
            h.childForceExpandHeight = true;

            for (int i = 0; i < TabNames.Length; i++)
            {
                var tab = (Tab)i;
                var button = UIKit.MakeButton(bar.transform, TabNames[i], Theme.Surface, () => SelectTab(tab),
                    Theme.FontSmall, Theme.TextMuted, 118f, 26f);
                _tabBackgrounds.Add((Image)button.targetGraphic);
                _tabLabels.Add(button.GetComponentInChildren<Text>());
            }
        }

        // ------------------------------------------------------------------
        //  Oyun durumuna bağlanma ve yenileme
        // ------------------------------------------------------------------

        private void Bind(ShopGame game)
        {
            if (_boundGame != null) _boundGame.Changed -= OnGameChanged;
            _boundGame = game;
            if (_boundGame != null) _boundGame.Changed += OnGameChanged;
        }

        private void OnGameReplaced()
        {
            Bind(_controller.Game);
            _tab = Tab.Dukkan;
            _lastScreenKey = null;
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
        }

        private void LateUpdate()
        {
            if (!_refreshQueued) return;
            _refreshQueued = false;
            RefreshNow();
        }

        public void SelectTab(Tab tab)
        {
            if (_tab == tab) return;
            _tab = tab;
            _lastScreenKey = null; // yeni sekme en üstten başlasın
            RefreshNow();
        }

        /// <summary>Üst bilgileri ve aktif ekranı hemen yeniden çizer.</summary>
        public void RefreshNow()
        {
            _refreshQueued = false;
            RefreshTopBar();
            RefreshTabs();
            RebuildScreen();
        }

        private void RefreshTopBar()
        {
            var g = Game;
            _dayText.text = g.State.day.ToString();
            _moneyText.text = Money.Format(g.State.money);
            _moneyText.color = g.State.money < 0 ? Theme.Negative : Theme.Accent;
            _reputationText.text = g.State.reputation.ToString();

            string phase = g.Phase == DayPhase.Morning ? "Sabah · dükkan kapalı"
                : g.Phase == DayPhase.Open ? "Dükkan açık"
                : "Akşam · gün sonu";
            _shopLine.text = g.ActiveDistrict.Name + " dükkanı  ·  " + phase + "  ·  Vitrin " + g.StockCount + "/" + g.DisplayCapacity;
        }

        private void RefreshTabs()
        {
            for (int i = 0; i < _tabBackgrounds.Count; i++)
            {
                bool active = i == (int)_tab;
                _tabBackgrounds[i].color = active ? Theme.Accent : Theme.Surface;
                _tabLabels[i].color = active ? Theme.OnAccent : Theme.TextMuted;
            }
        }

        private void RebuildScreen()
        {
            var screen = _screens[(int)_tab];
            string key = _tab + "|" + screen.StateKey;
            float savedY = key == _lastScreenKey && _scroll != null ? _scroll.content.anchoredPosition.y : 0f;
            _lastScreenKey = key;

            UIKit.Clear(_content);
            RectTransform list;
            _scroll = UIKit.MakeScroll(_content, out list);
            screen.Build(list);

            // Kaydırma konumunu koru (aynı ekranda bir buton basıldıysa yerinden zıplamasın)
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(_column);
            LayoutRebuilder.ForceRebuildLayoutImmediate(list);
            float maxY = Mathf.Max(0f, list.rect.height - _scroll.viewport.rect.height);
            list.anchoredPosition = new Vector2(0f, Mathf.Clamp(savedY, 0f, maxY));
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
            MenuDialog.Open(this);
        }
    }
}
