using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Haritadaki bir mekân (toptancı, mobilyacı, reklam ajansı, güvenlik şirketi): üstte mekânın içi, tezgâhın
    /// arkasında satıcı ve konuşma balonu, altta satılanların kaydırılabilir listesi. Alınanlar o gün çalıştığın
    /// dükkâna gider.
    /// </summary>
    public abstract class VenueScreen : ScreenView
    {
        // Ölçüler, içerik alanının tepesinden (çentiğin altından) aşağı doğru
        private const float BackdropTop = -100f;   // 1080x1300 mekân resmi
        private const float VendorTop = 236f;
        private const float VendorWidth = 560f;
        private const float CounterTop = 600f;     // 1080x300 tezgâh resmi (yüzeyi +80'de)
        private const float BubbleTop = 250f;
        private const float ListTop = 880f;

        private static readonly Color SegmentOff = new Color(0f, 0f, 0f, 0.35f);

        protected VenueScreen(GameUI ui) : base(ui)
        {
        }

        /// <summary>Çizim kimliği: Venues/&lt;id&gt;, Venues/&lt;id&gt;_counter.</summary>
        protected abstract string VenueId { get; }

        protected abstract string Title { get; }

        protected abstract string Icon { get; }

        protected abstract string VendorName { get; }

        /// <summary>Satıcının görünüşü (her açılışta aynı kişi).</summary>
        protected abstract Customer Vendor { get; }

        /// <summary>Satıcının söylediği (oyunun durumuna göre değişebilir).</summary>
        protected abstract string Greeting();

        protected abstract void BuildList(RectTransform list);

        public override string StateKey => VenueId + "|" + Game.State.activeShop + "|" + Game.State.day;

        public override void Build(ScreenHost host)
        {
            var root = host.Root;
            float top = host.TopInset;

            var wall = UIKit.MakeImage(root, null, Theme.Background, "Wall");
            UIKit.Stretch(wall.rectTransform);
            var bg = UIKit.MakeArt(root, "Venues/" + VenueId, "VenueBackdrop");
            UIKit.PlaceTop(bg.rectTransform, 0f, top + BackdropTop, 1080f, 1300f);

            var avatar = CustomerAvatar.Create(root, Vendor, VendorWidth, Expression.Happy);
            UIKit.PlaceTop((RectTransform)avatar.transform, -200f, top + VendorTop, VendorWidth,
                CustomerAvatar.HeightFor(VendorWidth));

            var counter = UIKit.MakeArt(root, "Venues/" + VenueId + "_counter", "VenueCounter");
            UIKit.PlaceTop(counter.rectTransform, 0f, top + CounterTop, 1080f, 300f);

            Bubble(root, top + BubbleTop, VendorName, Greeting());

            // Liste paneli
            var panel = UIKit.MakeImage(root, null, Theme.Brass, "ListPanel");
            UIKit.Stretch(panel.rectTransform, 0f, 0f, top + ListTop - 20f, 0f);
            var body = UIKit.MakeImage(panel.transform, null, Theme.Panel, "Body");
            UIKit.Stretch(body.rectTransform, 0f, 0f, 6f, 0f);
            UIKit.MakeShadeOverlay(body.transform, new Color(0f, 0f, 0f, 0.42f));

            // Liste sadece alttaki panelin içinde kayar (sahnenin ve üstteki çiplerin üstüne çıkmaz).
            var list = host.MakeScroll(28f);
            UIKit.Stretch((RectTransform)host.Scroll.transform, 0f, 0f, top + ListTop - 14f, 0f);
            ForShopLine(list);
            BuildList(list);

            // Çipler en son: dokunmaları başka bir katman yutmasın.
            var row = MiniRowLeft(host);
            BackChip(row, "Harita", () => Ui.GoTo(GameUI.Place.Map));
            MiniChip(host, true, Icon, Title, Theme.Gold);
        }

        /// <summary>Alınanların hangi dükkâna gideceği.</summary>
        private void ForShopLine(RectTransform list)
        {
            var r = UIKit.MakeRow(list, 12f);
            UIKit.MakeIcon(r, "flag", 36f, Theme.Gold);
            UIKit.MakeBold(r, Game.ActiveDistrict.Name + " dükkânın için", 28, Theme.TextSoft);
        }

        private static void Bubble(RectTransform root, float y, string name, string line)
        {
            var bubble = UIKit.MakePanel(root, Theme.Bubble, 42f, "Bubble");
            UIKit.AddShadow(bubble, new Color(0f, 0f, 0f, 0.3f), 8f);
            UIKit.PlaceTop(bubble.rectTransform, 300f, y, 440f, 0f, new Vector2(0.5f, 1f));
            var v = UIKit.VStack(bubble.gameObject, 4f, 0, TextAnchor.UpperLeft);
            v.padding = new RectOffset(32, 32, 44, 28);
            UIKit.FitContent(bubble.gameObject, false, true);
            UIKit.MakeLabel(bubble.transform, line ?? "", 32, Theme.Hex(0x3D3833));

            var tail = UIKit.MakePanel(bubble.transform, Theme.Bubble, 6f, "Tail");
            UIKit.IgnoreLayout(tail.gameObject);
            tail.rectTransform.anchorMin = tail.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            tail.rectTransform.sizeDelta = new Vector2(44f, 44f);
            tail.rectTransform.anchoredPosition = new Vector2(2f, -10f);
            tail.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            tail.transform.SetAsFirstSibling();

            var who = UIKit.MakeTag(bubble.transform, name, Theme.NameTag, Theme.Text, 28, 54f);
            UIKit.PinNameTag(who, 440f, 26f);
        }

        // ------------------------------------------------------------------
        //  Ortak kartlar
        // ------------------------------------------------------------------

        /// <summary>Liste içinde küçük bölüm başlığı.</summary>
        protected static void Section(RectTransform list, string text)
        {
            var t = UIKit.MakeBold(list, UIKit.UpperTr(text), 28, Theme.Gold);
            UIKit.AddShadow(t, null, 2f);
            UIKit.SetLayout(t.gameObject, minHeight: 56f, preferredHeight: 56f);
        }

        protected static void Effect(Transform row, string caption, string text, Color color, Color background)
        {
            var box = UIKit.MakePanel(row, background, 22f, "Effect");
            UIKit.SetLayout(box.gameObject, preferredWidth: 0f, flexibleWidth: 1f);
            var v = UIKit.VStack(box.gameObject, 2f, 0, TextAnchor.MiddleLeft);
            v.padding = new RectOffset(22, 18, 14, 14);
            UIKit.MakeBold(box.transform, UIKit.UpperTr(caption), 22, Theme.TextDim);
            UIKit.MakeLabel(box.transform, text, 28, color, TextAnchor.MiddleLeft, FontStyle.Bold);
        }

        protected static void LevelBar(Transform parent, int level, int max)
        {
            var row = UIKit.MakeRow(parent, 8f, true);
            UIKit.SetLayout(row.gameObject, minHeight: 22f, preferredHeight: 22f);
            for (int i = 0; i < max; i++)
            {
                var seg = UIKit.MakePanel(row, i < level ? Theme.Gold : SegmentOff, 11f, "Level");
                UIKit.SetLayout(seg.gameObject, minHeight: 22f, preferredHeight: 22f, preferredWidth: 0f, flexibleWidth: 1f);
                if (i < level) UIKit.AddShadow(seg, new Color(0f, 0f, 0f, 0.35f), 2f);
            }
        }
    }
}
