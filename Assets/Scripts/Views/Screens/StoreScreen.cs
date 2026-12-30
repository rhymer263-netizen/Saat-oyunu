using System;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Haritadaki dükkânların canlı hâli (mobilyacı, toptancı, reklam ajansı, güvenlik): üstte gezilen/dokunulan sahne
    /// (Core/Mini), altta sabit panelde reyon sekmeleri, seçilen ürün ve satın alma. Alınanlar o gün çalıştığın dükkâna gider.
    /// </summary>
    public abstract class StoreScreen : VenueScreen
    {
        public const float ScreenUnit = 1.059f; // sahne birimi: 1020 birim = 1080 piksel

        protected StoreScreen(GameUI ui) : base(ui)
        {
        }

        /// <summary>Alttaki panelin yüksekliği (sahne bunun üstünde kalır).</summary>
        protected virtual float PanelHeight => 540f;

        /// <summary>Sahne parmakla kaydırılıyor mu?</summary>
        protected virtual bool Drags => false;

        /// <summary>Üstteki sahne; ekran yeniden kurulunca aynı sahne kaldığı yerden sürer.</summary>
        protected abstract MiniVenue Stage();

        protected abstract void BuildPanel(RectTransform panel);

        protected override string Greeting() => "";

        protected override void BuildList(RectTransform list)
        {
        }

        public override void Build(ScreenHost host)
        {
            var wall = UIKit.MakeImage(host.Root, null, Theme.Hex(0x241A14), "Wall");
            UIKit.Stretch(wall.rectTransform);
            var area = UIKit.MakeRect("Store", host.Root);
            UIKit.Stretch(area, 0f, 0f, 0f, PanelHeight - 24f);
            BuildStage(host, area);

            var panel = UIKit.MakeBottomPanel(host.Root, 0f, PanelHeight, 32, 14f);
            BuildPanel(panel);

            var row = MiniRowLeft(host);
            BackChip(row, "Harita", () => Ui.GoTo(GameUI.Place.Map));
            if (Game.State.shops.Count > 1) UIKit.MakeChip(row, "flag", Game.ActiveDistrict.Name, GameUI.MiniChipHeight, 28, Theme.Gold, null, true);
            MiniChip(host, true, Icon, Title, Theme.Gold);
        }

        protected virtual void BuildStage(ScreenHost host, RectTransform area)
        {
            var scene = Stage();
            scene.Top = host.MiniRowBottom / ScreenUnit + 24f;
            MiniHost.Create(area, scene, MiniPlay.AreaWidth, 900f, 1900f, true, Drags);
        }

        // ------------------------------------------------------------------
        //  Panel parçaları

        /// <summary>Reyon sekmeleri: eşit genişlikte küçük butonlar.</summary>
        protected static void Tabs(RectTransform panel, int current, Action<int> pick, params (string label, string icon)[] tabs)
        {
            var row = UIKit.MakeRow(panel, 8f, true);
            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i;
                bool on = i == current;
                var bg = UIKit.MakePanel(row, on ? Theme.Gold : Theme.Shade, 22f, "Tab");
                UIKit.MakeOutline(bg.transform, on ? Theme.GoldLight : Theme.ShadeBorder, 22f);
                UIKit.SetLayout(bg.gameObject, minHeight: 84f, preferredHeight: 84f, preferredWidth: 0f, flexibleWidth: 1f);
                var color = on ? Theme.OnGold : Theme.TextSoft;
                if (tabs.Length > 5)
                {
                    // Dar sekme: ikon üstte, yazı altta
                    var icon = UIKit.MakeIcon(bg.transform, tabs[i].icon, 38f, color);
                    UIKit.PlaceTop(icon.rectTransform, 0f, 8f, 38f, 38f);
                    var under = UIKit.MakeBold(bg.transform, tabs[i].label, 20, color, TextAnchor.MiddleCenter);
                    UIKit.DockBottom(under.rectTransform, 28f, 7f);
                    under.horizontalOverflow = HorizontalWrapMode.Overflow;
                }
                else
                {
                    var h = UIKit.HStack(bg.gameObject, 8f, 0, TextAnchor.MiddleCenter);
                    h.padding = new RectOffset(6, 8, 0, 0);
                    h.childControlHeight = false;
                    UIKit.MakeIcon(bg.transform, tabs[i].icon, 38f, color);
                    var label = UIKit.MakeBold(bg.transform, tabs[i].label, tabs.Length > 4 ? 23 : 27, color, TextAnchor.MiddleCenter);
                    UIKit.FitTextHeight(label, 27);
                }
                UIKit.AddButton(bg, () =>
                {
                    if (!on) pick(index);
                });
            }
        }

        /// <summary>Solda ikon rozeti, yanında başlık ve açıklama.</summary>
        protected static RectTransform Head(RectTransform panel, string icon, string title, string text, Color? color = null)
        {
            var row = UIKit.MakeRow(panel, 16f);
            UIKit.MakeIcon(row, icon, 60f, color ?? Theme.GoldLight);
            var col = UIKit.MakeColumn(row, 0f);
            var name = UIKit.MakeBold(col, title, 36, color ?? Theme.GoldLight);
            UIKit.AddShadow(name);
            UIKit.MakeLabel(col, text, 26, Theme.TextSoft).horizontalOverflow = HorizontalWrapMode.Wrap;
            return row;
        }

        /// <summary>Seviyeli geliştirme (vitrin dolabı, kalıcı reklam, güvenlik): seviye çubuğu, şu an ve sonraki, satın al.</summary>
        protected void UpgradePanel(RectTransform panel, UpgradeType type, string icon, string text, string now, string next, Action bought)
        {
            var g = Game;
            var def = Upgrades.Get(type);
            int level = g.ActiveShop.Level(type);
            bool maxed = level >= def.MaxLevel;

            var row = Head(panel, icon, UIKit.UpperTr(def.Name), text);
            UIKit.MakeTag(row, "Sv. " + level + " / " + def.MaxLevel, maxed ? Theme.Positive : Theme.Shade, maxed ? Theme.Text : Theme.GoldLight, 28, 54f);
            LevelBar(panel, level, def.MaxLevel);

            var effects = UIKit.MakeRow(panel, 14f);
            UIKit.SetLayout(effects.gameObject, minHeight: 100f);
            effects.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = true;
            Effect(effects, "Şu an", now, Theme.Text, Theme.Shade);
            if (!maxed)
            {
                var arrow = UIKit.MakeIcon(effects, "arrowup", 40f, Theme.PositiveText);
                arrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -90f);
                Effect(effects, "Sonraki", next, Theme.PositiveText, Theme.WithAlpha(Theme.Positive, 0.16f));
            }
            if (maxed)
            {
                var done = UIKit.MakeButton(panel, "EN ÜST SEVİYE", ButtonStyle.Dark, null, "check", 108f, 38);
                UIKit.SetInteractable(done, false);
                return;
            }
            long cost = g.UpgradeCost(type);
            var buy = UIKit.MakeButton(panel, "SATIN AL  ·  " + Money.Format(cost), ButtonStyle.Gold, () =>
            {
                var r = g.BuyUpgrade(type);
                Ui.Report(r);
                if (r.Ok) bought();
            }, "coin", 108f, 38, g.State.money >= cost ? null : "kasada yeterli para yok");
            UIKit.SetInteractable(buy, g.State.money >= cost);
        }
    }
}
