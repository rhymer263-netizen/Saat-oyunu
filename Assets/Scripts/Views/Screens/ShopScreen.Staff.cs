using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    // Dükkân ekranı: kir görünümü, temizlik düğmesi ve şubeden gelen telefon araması.
    public sealed partial class ShopScreen
    {
        /// <summary>Kirli dükkânda duvarda, tezgâhta ve camda lekeler.</summary>
        private void DirtOverlay(RectTransform root, ShopState shop)
        {
            int dirt = shop.dirt;
            if (dirt < 15) return;
            var layer = UIKit.MakeRect("Dirt", root);
            UIKit.Stretch(layer);
            // Toz perdesi
            var haze = UIKit.MakeImage(layer, null, new Color(0.45f, 0.36f, 0.22f, Mathf.Clamp01(dirt / 100f) * 0.18f), "Haze");
            haze.raycastTarget = false;
            UIKit.Stretch(haze.rectTransform);
            int count = dirt / 6;
            var rnd = new System.Random(Game.State.day * 31 + Game.State.activeShop);
            for (int i = 0; i < count; i++)
            {
                float r = 18f + (float)rnd.NextDouble() * (dirt >= Property.DirtyLevel ? 46f : 26f);
                float x = 40f + (float)rnd.NextDouble() * 1000f;
                float y = PanelHeight + (float)rnd.NextDouble() * (CounterHeight + 500f);
                var spot = UIKit.MakeCircle(layer, new Color(0.30f, 0.22f, 0.13f, 0.18f + (float)rnd.NextDouble() * 0.22f), "Spot");
                spot.raycastTarget = false;
                var rt = spot.rectTransform;
                rt.anchorMin = rt.anchorMax = Vector2.zero;
                rt.sizeDelta = new Vector2(r * 2f, r * (1.1f + (float)rnd.NextDouble() * 0.8f));
                rt.anchoredPosition = new Vector2(x, y);
                rt.localRotation = Quaternion.Euler(0f, 0f, (float)rnd.NextDouble() * 180f);
            }
        }

        /// <summary>Sabah panelinde temizlik satırı.</summary>
        private void DirtRow(RectTransform panel, ShopGame g)
        {
            var shop = g.ActiveShop;
            var cleaner = g.CleanerOf(shop);
            int dirt = shop.dirt;
            if (dirt <= 0 && cleaner == null) return;
            var row = UIKit.MakeRow(panel, 12f);
            Color c = dirt >= Property.FilthyLevel ? Theme.NegativeText : dirt >= Property.DirtyLevel ? Theme.Warning : Theme.TextSoft;
            UIKit.MakeIcon(row, "sparkle", 40f, c);
            string text = cleaner != null
                ? "Temizlikçi " + cleaner.name + " her akşam temizliyor."
                : "Dükkân " + Property.DirtName(dirt).ToLowerInvariant() + " (%" + dirt + ")" +
                  (dirt >= Property.FilthyLevel ? ": müşteriler kaçıyor, şikâyet ediyorlar!"
                      : dirt >= Property.DirtyLevel ? ": müşteriler rahatsız, sabırları az." : "");
            var label = UIKit.MakeLabel(row, text, Theme.FontSmall, c);
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.SetLayout(label.gameObject, flexibleWidth: 1f);
            if (dirt > 0)
            {
                var b = UIKit.MakeButton(row, "Temizle", ButtonStyle.Blue, OpenCleaning, "sparkle", 72f, 26);
                UIKit.SetLayout(b.gameObject, minWidth: 230f, preferredWidth: 230f);
                Tutorial.Tag(b, "shop.clean");
                if (dirt >= Property.DirtyLevel)
                    Tutorial.Offer("clean_button", TutorialStep.Tap("shop.clean",
                        "Dükkân kirlendi: müşteriler rahatsız olur, sabırları azalır. Temizle'ye bas, nasıl yapılacağını göstereyim."));
            }
        }

        private void OpenCleaning()
        {
            var g = Game;
            CleaningMinigame.Open(Ui.OverlayLayer, g.ActiveShop.dirt, g.State.inventory, score =>
            {
                var r = g.Clean(score);
                Ui.Report(r);
                return r;
            }, null);
        }

        // ------------------------------------------------------------------
        //  Şubeden telefon

        /// <summary>Çalan telefon: tezgâhtar büyük bir iş için soruyor.</summary>
        private void CallOverlay(ScreenHost host)
        {
            var g = Game;
            var c = g.IncomingCall;
            if (c == null) return;
            var e = g.CallerOf(c);
            var shop = g.State.shops.Find(s => s.districtId == c.shop);
            if (e == null || shop == null) return;

            var dim = UIKit.MakeImage(host.Root, null, new Color(0f, 0f, 0f, 0.78f), "CallDim");
            dim.raycastTarget = true;
            UIKit.Stretch(dim.rectTransform);

            var card = UIKit.MakePanel(dim.transform, Theme.Hex(0x17141C), 56f, "Call");
            card.raycastTarget = true;
            UIKit.Place(card.rectTransform, 940f, 1500f);
            UIKit.AddShadow(card, new Color(0f, 0f, 0f, 0.6f), 8f);
            var v = UIKit.VStack(card.gameObject, 18f, 0, TextAnchor.UpperCenter);
            v.padding = new RectOffset(44, 44, 50, 44);
            v.childControlHeight = true;
            v.childForceExpandHeight = false;

            var ring = UIKit.MakeBold(card.transform, "GELEN ARAMA", 30, Theme.PositiveText, TextAnchor.MiddleCenter);
            Pulse.Attach(ring, 0.1f, 0.9f);
            var faceBox = UIKit.MakeRect("FaceBox", card.transform);
            UIKit.SetLayout(faceBox.gameObject, minHeight: 260f, preferredHeight: 260f);
            var face = UIKit.MakeCircle(faceBox, Theme.Hex(0x3A3445), "Face");
            UIKit.Place(face.rectTransform, 250f, 250f);
            face.gameObject.AddComponent<Mask>();
            var cust = new Customer { Name = e.name, Female = e.female, Look = e.look, Tier = WatchTier.OrtaSegment };
            var avatar = CustomerAvatar.Create(face.transform, cust, 250f, Expression.Happy);
            var art = (RectTransform)avatar.transform;
            art.anchorMin = art.anchorMax = new Vector2(0.5f, 1f);
            art.pivot = new Vector2(0.5f, 1f);
            art.anchoredPosition = new Vector2(0f, 10f);

            UIKit.MakeBold(card.transform, e.name, 46, Theme.Text, TextAnchor.MiddleCenter);
            UIKit.MakeLabel(card.transform, shop.District.Name + " tezgâhtarı  " + Property.StarText(e.stars), 28, Theme.GoldLight,
                TextAnchor.MiddleCenter);

            var watchBox = UIKit.MakeRect("Watch", card.transform);
            UIKit.SetLayout(watchBox.gameObject, minHeight: 230f, preferredHeight: 230f);
            var w = WatchIcon.Create(watchBox, c.Model, 200f, c.defects);
            w.anchorMin = w.anchorMax = new Vector2(0.5f, 0.5f);
            w.anchoredPosition = Vector2.zero;

            string msg;
            if (c.Kind == CallKind.Buy)
                msg = "\"Alo patron! Bir müşteri " + c.Model.FullName + " getirdi" +
                      (c.defects != 0 ? " (" + Repairs.Names(c.defects).ToLowerInvariant() + ")" : "") + ", " + Money.Format(c.price) +
                      " istiyor. Bence değeri " + Money.Format(c.estimate) + " civarı." +
                      (c.suspicious ? " Ama içime bir şey sinmedi, sahte olabilir..." : "") +
                      " Bu kadar büyük parayı sana sormadan veremem. Alayım mı? Alırsam bizim vitrine koyarım.\"";
            else
                msg = "\"Alo patron! Bizim vitrindeki " + c.Model.FullName + " için bir müşteri " + Money.Format(c.price) + " veriyor. " +
                      "Bence değeri " + Money.Format(c.estimate) + " civarı" +
                      (c.cost > 0 ? ", biz " + Money.Format(c.cost) + "'ye almıştık" : "") + ". Satayım mı?\"";
            var text = UIKit.MakeLabel(card.transform, msg, 32, Theme.TextSoft, TextAnchor.MiddleCenter);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            if (c.Kind == CallKind.Sell && c.price > c.estimate * 1.35)
                UIKit.MakeWarning(card.transform, "Çok yüksek fiyat: müşteri kazıklandığını anlarsa adın kötüye çıkar.", Theme.Warning);

            var row = UIKit.MakeRow(card.transform, 16f, true);
            var yes = UIKit.MakeButton(row, c.Kind == CallKind.Buy ? "Al" : "Sat", ButtonStyle.Green,
                Act(() => g.AnswerCall(c.id, true)), "check", 110f, 36);
            UIKit.EqualWidth(yes);
            if (c.Kind == CallKind.Buy && g.State.money < c.price)
            {
                UIKit.SetInteractable(yes, false);
                UIKit.MakeWarning(card.transform, "Kasanda " + Money.Format(c.price) + " yok.", Theme.NegativeText);
            }
            var no = UIKit.MakeButton(row, "Reddet", ButtonStyle.Red, Act(() => g.AnswerCall(c.id, false)), "x", 110f, 36);
            UIKit.EqualWidth(no);
            UIKit.MakeButton(card.transform, "Sen karar ver", ButtonStyle.Dark, Act(() => g.DelegateCall(c.id)), "phone", 96f, 30,
                "telefonu kapat, " + e.name + " bilir");
            Sfx.Play(Sfx.Kind.Ding, 0.7f, 1.4f);
        }
    }
}
