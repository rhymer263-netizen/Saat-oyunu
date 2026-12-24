using System;
using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Saat incelemesi (sahte mi?): üç kontrol.
    ///   Büyüteç     : kadrandaki marka yazısı (taklitte harf hatası olabilir: ROLLER, R0LER...).
    ///   Arka kapak  : makinenin saniyesi. Otomatikte akıcı süzülür, pilli (quartz) makinede tik tak atlar.
    ///   Seri no     : arka kapaktaki numara marka kayıtlarında var mı?
    /// Pazarlıkta: arka kapağı açmak ve seri sorgulamak satıcıyı biraz sabırsızlandırır; sonunda "SAHTE!" diyebilirsin.
    /// Vitrinde: kontroller serbest; emin olamazsan saati ücretli ekspertize gönderebilirsin.
    /// </summary>
    public static class FakeInspector
    {
        // Vitrindeki saatlerde yapılan kontroller (saat kimliği → FakeCheck bitleri); oyun açıkken hatırlanır.
        private static readonly Dictionary<int, int> OwnedChecks = new Dictionary<int, int>();

        private static readonly string[] CheckNames = { "Büyüteç: kadran yazısı", "Arka kapak: makine", "Seri numarası" };
        private static readonly string[] CheckIcons = { "search", "clock", "key" };
        private static readonly string[] CheckHints =
        {
            "Kadrandaki markayı büyüteçle oku. Harf hatası var mı?",
            "Kapağı aç, saniyeye bak: akıcı mı süzülüyor, tik tak mı atlıyor?",
            "Arka kapaktaki numarayı markanın kayıtlarında sorgula.",
        };

        /// <summary>Pazarlıktaki (satıcının getirdiği) saati incele.</summary>
        public static void OpenForDeal(GameUI ui)
        {
            var g = ui.Game;
            var n = g.Current;
            if (n == null || !n.IsOpen || n.Customer.Watch == null) return;
            Open(ui, n.Customer.Watch, n);
        }

        /// <summary>Vitrindeki kendi saatini incele.</summary>
        public static void OpenOwned(GameUI ui, int watchId)
        {
            var watch = ui.Game.FindWatch(watchId);
            if (watch != null) Open(ui, watch, null);
        }

        private static void Open(GameUI ui, WatchItem watch, Negotiation deal)
        {
            var g = ui.Game;
            var model = watch.Model;
            if (!Fakes.CanBeFaked(model))
            {
                // Markasız ve çok ucuz saatin taklidi olmaz: sahtelik kontrolü yerine doğrudan 3 boyutlu inceleme.
                Watch3DViewer.Open(ui.OverlayLayer, watch);
                return;
            }
            var modal = Modal.Open(ui.OverlayLayer, "Saat İncelemesi", "search");

            var head = UIKit.MakeRow(modal.Body, 20f);
            var icon = WatchIcon.Create(head, model, 100f, watch.defects);
            UIKit.FixedSize(icon.gameObject, 100f, 100f * WatchIcon.Aspect);
            var col = UIKit.MakeColumn(head, 2f);
            UIKit.MakeBold(col, model.FullName, 32, Theme.Text);
            UIKit.MakeLabel(col, "Bu modelin makinesi: " + Fakes.MovementName(model), 26, Theme.TextSoft);
            if (watch.KnownFake) UIKit.MakeBold(col, "SAHTE olduğu ortaya çıktı.", 26, Theme.NegativeText);
            else if (watch.verified) UIKit.MakeBold(col, "Ekspertizden orijinal belgeli.", 26, Theme.PositiveText);

            bool tagged = false;
            for (int i = 0; i < 3; i++)
            {
                var check = (FakeCheck)i;
                bool done = deal != null ? deal.Checked(check) : OwnedDone(watch.id, check);
                var card = UIKit.MakeCard(modal.Body, Theme.Shade, 18, 8);
                var row = UIKit.MakeRow(card, 14f);
                UIKit.MakeIcon(row, CheckIcons[i], 46f, Theme.GoldLight);
                var c = UIKit.MakeColumn(row, 0f);
                UIKit.MakeBold(c, CheckNames[i], 30, Theme.Text);
                if (!done)
                {
                    var hint = UIKit.MakeLabel(c, CheckHints[i] + (deal != null && i > 0 ? " (Satıcı biraz sabırsızlanır.)" : ""), 27,
                        Theme.TextSoft);
                    hint.horizontalOverflow = HorizontalWrapMode.Wrap;
                    var b = UIKit.MakeButton(row, "BAK", ButtonStyle.Gold, () =>
                    {
                        modal.Close();
                        if (deal != null)
                        {
                            var r = g.InspectCurrent(check);
                            if (!r.Ok)
                            {
                                ui.Report(r);
                                return;
                            }
                        }
                        else MarkOwned(watch.id, check);
                        Open(ui, watch, deal);
                    }, null, 76f, 30);
                    UIKit.SetLayout(b.gameObject, minWidth: 150f, preferredWidth: 150f, minHeight: 76f, preferredHeight: 76f);
                    if (!tagged)
                    {
                        tagged = true;
                        Tutorial.Tag(b, "insp.look");
                    }
                    continue;
                }
                Result(card, watch, check);
            }

            UIKit.MakeButton(modal.Body, "3 BOYUTLU İNCELE", ButtonStyle.Dark, () => Watch3DViewer.Open(ui.OverlayLayer, watch), "watch", 84f, 30);

            if (deal != null)
            {
                var row = UIKit.MakeRow(modal.Body, 16f, true);
                var close = UIKit.MakeButton(row, "Kapat", ButtonStyle.Dark, modal.Close, "x", 104f, 34);
                UIKit.EqualWidth(close);
                Tutorial.Tag(close, "insp.close");
                var accuse = UIKit.MakeButton(row, "SAHTE!", ButtonStyle.Red, () =>
                {
                    modal.Close();
                    ui.Report(g.AccuseFake());
                }, "warning", 104f, 38, "satıcıyı yakala");
                UIKit.EqualWidth(accuse);
                Tutorial.Tag(accuse, "insp.fake");
                UIKit.MakeLabel(modal.Body, "Haklıysan itibar +" + Fakes.CatchReputation + ". Orijinale sahte dersen itibar -" +
                                            Fakes.FalseAccuseReputation + " ve satıcı gider.", 26, Theme.TextSoft, TextAnchor.MiddleCenter);
            }
            else
            {
                if (!watch.KnownFake && !watch.verified)
                {
                    long fee = Fakes.AppraisalCost(watch);
                    var ap = UIKit.MakeButton(modal.Body, "EKSPERTİZ  ·  " + Money.Format(fee), ButtonStyle.Gold, () =>
                    {
                        modal.Close();
                        ui.Report(g.Appraise(watch.id));
                    }, "shield", 96f, 32, "kesin sonuç: sahte mi, orijinal mi?");
                    UIKit.SetInteractable(ap, g.State.money >= fee && g.Phase != DayPhase.Evening);
                }
                Tutorial.Tag(UIKit.MakeButton(modal.Body, "Kapat", ButtonStyle.Dark, modal.Close, "x", 96f, 34), "insp.close");
            }

            if (tagged)
                Tutorial.Offer("inspect",
                    TutorialStep.Tap("insp.look", "Dokun, saati kontrol et"),
                    new TutorialStep
                    {
                        Target = "insp.close", Or = "insp.fake", Optional = true,
                        Caption = deal != null
                            ? "Temizse kapat, sahteyse söyle"
                            : "Bitince kapat",
                    });
        }

        private static bool OwnedDone(int id, FakeCheck check)
        {
            int bits;
            return OwnedChecks.TryGetValue(id, out bits) && (bits & (1 << (int)check)) != 0;
        }

        private static void MarkOwned(int id, FakeCheck check)
        {
            int bits;
            OwnedChecks.TryGetValue(id, out bits);
            OwnedChecks[id] = bits | (1 << (int)check);
        }

        // ------------------------------------------------------------------
        //  Sonuçlar
        // ------------------------------------------------------------------

        private static void Result(RectTransform card, WatchItem watch, FakeCheck check)
        {
            switch (check)
            {
                case FakeCheck.Dial:
                    DialResult(card, watch);
                    break;
                case FakeCheck.Movement:
                    MovementResult(card, watch);
                    break;
                default:
                    SerialResult(card, watch);
                    break;
            }
        }

        /// <summary>Büyüteç: krem kadranın üstünde büyük harflerle marka yazısı.</summary>
        private static void DialResult(RectTransform card, WatchItem watch)
        {
            var holder = UIKit.MakeRect("Loupe", card);
            UIKit.SetLayout(holder.gameObject, minHeight: 250f, preferredHeight: 250f);
            var rim = UIKit.MakeCircle(holder, Theme.Hex(0x2B2B30), "Rim");
            UIKit.Place(rim.rectTransform, 250f, 250f, -180f, 0f);
            var lens = UIKit.MakeCircle(rim.transform, Theme.Hex(watch.Model.Style.DialColor), "Lens");
            UIKit.Stretch(lens.rectTransform, 12f, 12f, 12f, 12f);
            var dial = lens.color;
            bool light = dial.r * 0.299f + dial.g * 0.587f + dial.b * 0.114f > 0.5f;
            var ink = light ? Theme.Hex(0x1A1A1E) : Theme.Hex(0xF2EFE6);
            string text = Fakes.DialText(watch);
            var t = UIKit.MakeBold(lens.transform, string.IsNullOrEmpty(text) ? "—" : text, text.Length > 7 ? 34 : 42, ink, TextAnchor.MiddleCenter);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIKit.Place(t.rectTransform, 220f, 60f, 0f, 20f);
            var small = UIKit.MakeLabel(lens.transform, Fakes.MovementMark(watch.Model), 20, Theme.WithAlpha(ink, 0.8f), TextAnchor.MiddleCenter);
            UIKit.Place(small.rectTransform, 200f, 26f, 0f, -26f);
            bool dark = Lantern.On; // elektrik yok: yazıyı feneri gezdirerek okursun
            var handle = UIKit.MakePanel(holder, Theme.Hex(0x2B2B30), 10f, "Handle");
            UIKit.Place(handle.rectTransform, 30f, 110f, -60f, -110f);
            handle.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 40f);

            if (dark) Torch(holder, -180f, 290f, 254f, 96f, new Vector2(80f, -80f));
            var note = UIKit.MakeLabel(holder, (dark ? "Karanlık! Feneri parmağınla gezdir, yazıyı oku." : "Kadranda yazan:\n<b>" + (string.IsNullOrEmpty(text) ? "—" : text) + "</b>") +
                                               "\n\nMarka (kartta):\n<b>" +
                                               (string.IsNullOrEmpty(watch.Model.Brand) ? "—" : watch.Model.Brand) + "</b>", 28, Theme.TextSoft,
                TextAnchor.MiddleLeft);
            note.supportRichText = true;
            note.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.Place(note.rectTransform, 380f, 240f, 190f, 0f);
        }

        /// <summary>Elektrik kesikken büyüteç ve arka kapak karanlıktadır; ışık parmağın altında gezer.</summary>
        private static void Torch(RectTransform holder, float x, float width, float height, float radius, Vector2 at)
        {
            var clip = UIKit.MakePanel(holder, Color.white, 24f, "Torch");
            UIKit.Place(clip.rectTransform, width, height, x, 0f);
            clip.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            Lantern.Create(clip.rectTransform, at, radius, 0.97f, true, 0.2f);
            var edge = UIKit.MakeOutline(holder, Theme.ShadeBorder, 24f, "TorchEdge");
            edge.raycastTarget = false;
            UIKit.Place(edge.rectTransform, width, height, x, 0f);
        }

        /// <summary>Arka kapak: dönen saniye (akıcı ya da tik tak). Hangisi olması gerektiğini oyuncu bilmeli.</summary>
        private static void MovementResult(RectTransform card, WatchItem watch)
        {
            var holder = UIKit.MakeRect("Movement", card);
            UIKit.SetLayout(holder.gameObject, minHeight: 230f, preferredHeight: 230f);
            var plate = UIKit.MakeCircle(holder, Theme.Hex(0x8C8F96), "Plate");
            UIKit.Place(plate.rectTransform, 220f, 220f, -190f, 0f);
            var inner = UIKit.MakeCircle(plate.transform, Theme.Hex(0x6C7078), "Inner");
            UIKit.Stretch(inner.rectTransform, 16f, 16f, 16f, 16f);
            for (int i = 0; i < 12; i++)
            {
                var tick = UIKit.MakePanel(inner.transform, Theme.Hex(0xD8DBE0), 2f, "Tick");
                var tr = tick.rectTransform;
                float a = i * 30f;
                tr.sizeDelta = new Vector2(5f, i % 3 == 0 ? 18f : 10f);
                tr.anchoredPosition = (Vector2)(Quaternion.Euler(0f, 0f, -a) * new Vector2(0f, 78f));
                tr.localRotation = Quaternion.Euler(0f, 0f, -a);
            }
            var hand = UIKit.MakePanel(inner.transform, Theme.Hex(0xD9503F), 2f, "Second");
            var hr = hand.rectTransform;
            hr.pivot = new Vector2(0.5f, 0.1f);
            hr.sizeDelta = new Vector2(6f, 92f);
            hr.anchoredPosition = Vector2.zero;
            var cap = UIKit.MakeCircle(inner.transform, Theme.GoldLight, "Cap");
            UIKit.Place(cap.rectTransform, 20f, 20f);
            // Rotor (otomatikte yarım ay şeklinde ağırlık) yerine sade bir göbek; saniye hareketi asıl ipucu.
            bool sweep = Fakes.Sweeps(watch);
            var ticker = hand.gameObject.AddComponent<FrameTicker>();
            float t0 = Time.unscaledTime;
            ticker.Tick = () =>
            {
                if (hr == null) return;
                float s = Time.unscaledTime - t0;
                float sec = sweep ? s : Mathf.Floor(s);
                hr.localRotation = Quaternion.Euler(0f, 0f, -sec * 6f);
            };

            if (Lantern.On) Torch(holder, -190f, 270f, 234f, 88f, new Vector2(-84f, -72f));
            var note = UIKit.MakeLabel(holder, (Lantern.On ? "Feneri gezdir, saniyeyi izle.\n" : "Saniyeyi izle.\n") + "Mekanikte akıcı süzülür, pillide saniyede bir atlar.\n\nBu model: <b>" +
                                               Fakes.MovementName(watch.Model) + "</b>", 28, Theme.TextSoft, TextAnchor.MiddleLeft);
            note.supportRichText = true;
            note.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.Place(note.rectTransform, 400f, 220f, 180f, 0f);
        }

        private static void SerialResult(RectTransform card, WatchItem watch)
        {
            var plate = UIKit.MakePanel(card, Theme.Hex(0x9A9EA6), 16f, "Engraving");
            UIKit.SetLayout(plate.gameObject, minHeight: 70f, preferredHeight: 70f);
            var t = UIKit.MakeBold(plate.transform, "SN  " + Fakes.SerialOf(watch), 34, Theme.Hex(0x2E3036), TextAnchor.MiddleCenter);
            UIKit.Stretch(t.rectTransform);
            bool ok = Fakes.SerialRegistered(watch);
            UIKit.MakeWarning(card, Fakes.RegistryText(watch), ok ? Theme.PositiveText : Theme.NegativeText, ok ? "check" : "warning");
            if (ok)
                UIKit.MakeLabel(card, "(İyi taklitler gerçek bir saatin numarasını kopyalayabilir.)", 26, Theme.TextMuted);
        }
    }
}
