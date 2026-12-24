using System;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    // Telefon: uygulamaların ortak parçaları (üst sekmeler, seçim hapları, simgeli daireler, olay satırı).
    public sealed partial class PhoneScreen
    {
        private const float TabsHeight = 150f;

        /// <summary>Uygulamanın başlığının altındaki sekme çubuğu. Sekmeler tabs'a eklenir; sayfanın geri kalanı döner.</summary>
        private static RectTransform TabBar(RectTransform area, Color back, out RectTransform tabs)
        {
            var bar = UIKit.MakeImage(area, null, back, "Tabs");
            UIKit.DockTop(bar.rectTransform, TabsHeight);
            var h = UIKit.HStack(bar.gameObject, 10f, 0, TextAnchor.MiddleCenter, true);
            h.padding = new RectOffset(16, 16, 4, 14);
            h.childForceExpandHeight = true;
            tabs = bar.rectTransform;

            var page = UIKit.MakeRect("ListArea", area);
            UIKit.Stretch(page, 0f, 0f, TabsHeight, 0f);
            return page;
        }

        /// <summary>Başlığın alt kenarının rengi: sekme çubuğu başlıkla tek parça görünsün.</summary>
        private static Color AppShade(App app) => Color.Lerp(AppColors[(int)app], Color.black, 0.28f);

        private static Button TabButton(RectTransform tabs, bool on, string label, string icon, Color ink, Color onBack, Color onInk,
            bool dot, Action open)
        {
            var c = on ? onInk : ink;
            var b = UIKit.MakePanel(tabs, on ? onBack : new Color(0f, 0f, 0f, 0f), 22f, "Tab");
            UIKit.VStack(b.gameObject, 4f, 0, TextAnchor.MiddleCenter);
            UIKit.EqualWidth(b);
            var ic = UIKit.MakeIcon(b.transform, icon, 50f, IconTint(icon, c));
            UIKit.MakeBold(b.transform, label, 25, c, TextAnchor.MiddleCenter);
            if (dot)
            {
                var alert = UIKit.MakeCircle(ic.transform, Live, "Alert");
                UIKit.Set(alert.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(36f, -4f), new Vector2(22f, 22f));
            }
            return UIKit.AddButton(b, open);
        }

        /// <summary>Altın para simgesi boyanınca çirkinleşir: hep kendi rengiyle durur.</summary>
        private static Color IconTint(string icon, Color color) => icon == "coin" ? Color.white : color;

        /// <summary>Yan yana seçenek hapları (Hepsi / Dükkân..., %25 / %50...).</summary>
        private void Pill(RectTransform row, bool on, string label, Color onBack, Color onInk, Action pick, float height = 72f)
        {
            var b = UIKit.MakePanel(row, on ? onBack : AdInner, height * 0.42f, "Filter");
            UIKit.SetLayout(b.gameObject, flexibleWidth: 1f, minHeight: height, preferredHeight: height);
            UIKit.EqualWidth(b);
            var t = UIKit.MakeBold(b.transform, label, 27, on ? onInk : Theme.Text, TextAnchor.MiddleCenter);
            UIKit.Stretch(t.rectTransform);
            UIKit.AddButton(b, () =>
            {
                pick();
                Ui.RefreshNow();
            });
        }

        /// <summary>Soluk renkli dairenin içinde simge.</summary>
        private static void IconDisc(Transform parent, string icon, Color color, float size = 68f)
        {
            var disc = UIKit.MakeCircle(parent, Theme.WithAlpha(color, 0.2f), "Disc");
            UIKit.FixedSize(disc.gameObject, size, size);
            var ic = UIKit.MakeIcon(disc.transform, icon, size * 0.6f, IconTint(icon, color));
            UIKit.Place(ic.rectTransform, size * 0.6f, size * 0.6f);
        }

        /// <summary>Satır: solda simge, ortada başlık ve açıklama. Sağına etiket ya da düğme eklenebilir.</summary>
        private static RectTransform IconLine(Transform parent, string icon, Color color, string title, string detail)
        {
            var row = UIKit.MakeRow(parent, 18f);
            IconDisc(row, icon, color);
            var col = UIKit.MakeColumn(row, 2f);
            UIKit.MakeBold(col, title, 28, Theme.Text).horizontalOverflow = HorizontalWrapMode.Wrap;
            if (!string.IsNullOrEmpty(detail))
                UIKit.MakeLabel(col, detail, 24, Theme.TextMuted).horizontalOverflow = HorizontalWrapMode.Wrap;
            return row;
        }

        private static Text Wrapped(Transform parent, string text, int size, Color color)
        {
            var t = UIKit.MakeLabel(parent, text, size, color);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            return t;
        }
    }
}
