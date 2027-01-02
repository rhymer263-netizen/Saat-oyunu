using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Gece soygununun güvenlik kamerası kaydı: sabah dükkân açılınca kendiliğinden oynar, sonra ne gittiğini,
    /// sigortanın ne ödediğini ve kasanın neyi kurtardığını özetler. Sabah panelinden tekrar izlenebilir.
    /// </summary>
    public sealed partial class ShopScreen
    {
        private const float FootageCounterBottom = 530f;   // sahnede tezgâhın alt kenarı (dükkân ekranıyla aynı)
        private const float FootageViewBottom = 530f;      // kameranın gördüğü alanın alt kenarı (tezgâhınkiyle aynı: hırsızın ayakları görünmesin)

        /// <summary>İzlenmemiş kayıt varsa oynat (sabah, dükkân ekranı kurulurken).</summary>
        private void OpenFootageIfPending()
        {
            var r = Game.PendingFootage;
            if (r == null || CctvFootage.IsOpen || ChaseMinigame.IsOpen) return;
            Game.MarkFootageSeen();
            OpenFootage(r);
        }

        private void OpenFootage(RobberyReport r)
        {
            if (r == null || CctvFootage.IsOpen) return;
            var g = Game;
            var root = UIKit.MakeRect("Footage", Ui.OverlayLayer);
            UIKit.Stretch(root);
            root.SetAsLastSibling();
            var bg = UIKit.MakeImage(root, null, Theme.Hex(0x090B0A), "Bg");
            bg.raycastTarget = true;
            UIKit.Stretch(bg.rectTransform);

            Canvas.ForceUpdateCanvases();
            var size = root.rect.size;
            if (size.x < 100f || size.y < 100f) size = new Vector2(1080f, 2160f);
            float scale = Mathf.Max(0.4f, Mathf.Min((size.x - 60f) / CctvFootage.ViewW, (size.y - 700f) / CctvFootage.ViewH));

            // Başlık
            var title = UIKit.MakeLabel(root, "GÜVENLİK KAMERASI", 52, Theme.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.PlaceTop(title.rectTransform, 0f, 70f, 1000f, 70f);
            UIKit.AddShadow(title);
            var sub = UIKit.MakeLabel(root, r.camera > 0
                    ? "Dün geceki kayıt · " + r.TimeText
                    : "Dükkânda kamera yok: görüntü karşıdaki bakkaldan · " + r.TimeText,
                30, Theme.TextMuted, TextAnchor.MiddleCenter);
            UIKit.PlaceTop(sub.rectTransform, 0f, 140f, 1000f, 44f);

            // Monitör çerçevesi ve görüntü alanı
            float monW = CctvFootage.ViewW * scale, monH = CctvFootage.ViewH * scale;
            var frame = UIKit.MakePanel(root, Theme.Hex(0x2A2D2B), 30f, "Monitor");
            UIKit.PlaceTop(frame.rectTransform, 0f, 200f, monW + 28f, monH + 28f);
            var view = UIKit.MakeRect("View", frame.transform);
            UIKit.Set(view, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(CctvFootage.ViewW, CctvFootage.ViewH));
            view.localScale = Vector3.one * scale;
            view.gameObject.AddComponent<RectMask2D>();
            var black = UIKit.MakeImage(view, null, Color.black, "Black");
            UIKit.Stretch(black.rectTransform);

            var stage = UIKit.MakeRect("Stage", view);
            UIKit.Set(stage, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, -FootageViewBottom), new Vector2(1080f, 2340f));

            var shop = g.State.shops.Find(s => s.districtId == r.shop) ?? g.ActiveShop;
            var room = new MiniInterior(shop, g.State.trophies, r.day) { Dusk = 1f, PowerCut = true, Closed = true, Hour = 3f, Minute = 20f }; // gece: lambalar kapalı
            ShopRoom.Still(stage, room);
            var thiefLayer = UIKit.MakeRect("ThiefLayer", stage);
            UIKit.Stretch(thiefLayer);
            var thief = UIKit.MakeArt(thiefLayer, "Minigame/burglar_walk1", "Thief");
            UIKit.PlaceBottom(thief.rectTransform, -820f, CctvFootage.ThiefY, CctvFootage.ThiefW, CctvFootage.ThiefH);

            var counter = UIKit.MakeArt(stage, Looks.Current(shop, LookPart.Counter).Art, "Counter");
            UIKit.PlaceBottom(counter.rectTransform, 0f, FootageCounterBottom, 1080f, CounterArtHeight);
            var taken = FootageWatches(stage, g.FootageShowcase(r), r.taken.Count);
            CounterGlass(stage, shop, FootageCounterBottom);
            ShopRoom.CounterGoods(stage, room.Layouts, FootageCounterBottom + CounterArtHeight);

            // Gece kamerası: her şey karanlık ve yeşilimsi (eklenen efektler bunun dışında kalır)
            var tint = r.camera > 0 ? new Color(0.55f, 0.72f, 0.6f) : new Color(0.42f, 0.52f, 0.46f);
            foreach (var gr in stage.GetComponentsInChildren<Graphic>(true))
            {
                if (gr == thief) continue;
                var c = gr.color;
                gr.color = new Color(c.r * tint.r, c.g * tint.g, c.b * tint.b, c.a);
            }
            // Gece kamerasında insan daha parlak görünür (kızılötesi): hırsız karanlıkta kaybolmasın.
            thief.color = r.camera > 0 ? new Color(0.9f, 1f, 0.92f) : new Color(0.68f, 0.78f, 0.7f);

            // Altyazı ve ATLA
            var caption = UIKit.MakeLabel(root, "", 38, Theme.TextWarm, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.PlaceTop(caption.rectTransform, 0f, 200f + monH + 52f, 1000f, 110f);
            UIKit.AddShadow(caption);

            CctvFootage player = null;
            var skipRow = UIKit.MakeRect("SkipRow", root);
            UIKit.PlaceBottom(skipRow, 0f, 70f, 520f, 120f);
            var skip = UIKit.MakeButton(skipRow, "ATLA", ButtonStyle.Dark, () => { if (player != null) player.Skip(); }, "play", 110f, 40);
            UIKit.Stretch((RectTransform)skip.transform);

            player = CctvFootage.Play(root.gameObject, view, stage, thief, taken, r, caption, () => FootageSummary(r));
            Sfx.Play(Sfx.Kind.Buzz, 0.5f);
        }

        /// <summary>Tezgâh camının altındaki saatler (dükkân ekranındaki yerleriyle aynı); ilk 'takenCount' tanesi çalınanlar.</summary>
        private static List<RectTransform> FootageWatches(RectTransform stage, List<WatchItem> shown, int takenCount)
        {
            var taken = new List<RectTransform>();
            int count = Mathf.Min(shown.Count, GlassSlots);
            if (count == 0) return taken;
            const float width = 86f;
            float glassBottom = FootageCounterBottom + CounterArtHeight - GlassFromTop;
            float step = GlassWidth / GlassSlots;
            float start = GlassLeft + (GlassWidth - step * count) / 2f;
            for (int i = 0; i < count; i++)
            {
                var w = shown[i];
                if (w.Model == null) continue;
                float cx = start + step * (i + 0.5f);
                var icon = WatchIcon.Create(stage, w.Model, width, w.defects);
                UIKit.PlaceBottom(icon, cx - 540f, glassBottom + (GlassHeight - width * WatchIcon.Aspect) / 2f + 2f,
                    width, width * WatchIcon.Aspect);
                if (i < takenCount) taken.Add(icon);
            }
            return taken;
        }

        /// <summary>Kayıttan sonra: ne gitti, sigorta ne ödedi, kasa neyi kurtardı, kayıtta ne görüldü.</summary>
        private void FootageSummary(RobberyReport r)
        {
            var modal = Modal.Open(Ui.OverlayLayer, r.EmptyHanded ? "HIRSIZ ELİ BOŞ GİTTİ" : "DÜKKÂNA HIRSIZ GİRDİ", "camera", false);
            var body = modal.Body;
            UIKit.MakeLabel(body, "Gece " + r.TimeText + " · " + (Districts.Get(r.shop) != null ? Districts.Get(r.shop).Name : ""),
                30, Theme.TextMuted, TextAnchor.MiddleCenter);

            foreach (var w in r.taken)
            {
                if (w.Model == null) continue;
                var row = UIKit.MakeRow(body, 18f);
                var holder = UIKit.MakeRect("Watch", row);
                UIKit.SetLayout(holder.gameObject, minWidth: 96f, preferredWidth: 96f, minHeight: 96f * WatchIcon.Aspect,
                    preferredHeight: 96f * WatchIcon.Aspect);
                var icon = WatchIcon.Create(holder, w.Model, 96f, w.defects);
                UIKit.Stretch(icon);
                var col = UIKit.MakeColumn(row, 2f);
                UIKit.MakeBold(col, w.Model.FullName, 32, Theme.Text);
                UIKit.MakeLabel(col, "Çalındı · değeri " + Money.Format(w.MarketValue) + (w.insured ? " · sigortalı" : " · sigortasız"),
                    26, w.insured ? Theme.TextMuted : Theme.NegativeText);
            }

            if (!r.EmptyHanded)
            {
                UIKit.MakeInfoRow(body, "Kayıp", "-" + Money.Format(r.value), Theme.NegativeText, 32);
                UIKit.MakeInfoRow(body, "Sigorta ödedi", r.insurance > 0 ? "+" + Money.Format(r.insurance) : "yok",
                    r.insurance > 0 ? Theme.PositiveText : Theme.TextMuted, 32);
            }
            if (r.safeSaved > 0)
                UIKit.MakeInfoRow(body, "Kasada kurtulan", r.safeSaved + " saat", Theme.PositiveText, 32);
            if (r.clue >= 0 && r.clue < Core.Security.FootageClues.Length)
                UIKit.MakeLabel(body, "Kayıtta: " + Core.Security.FootageClues[r.clue], 28, Theme.TextSoft, TextAnchor.MiddleCenter);

            string tip = r.camera <= 0
                ? "Haritadaki güvenlik şirketinden alarm ve kamera taktırırsan hırsız daha az gelir."
                : !r.EmptyHanded && r.insurance <= 0
                    ? "Değerli saatlerini Zaman Bank'ta sigortalatırsan çalınınca değerinin %70'i geri gelir."
                    : !r.EmptyHanded && r.safeSaved == 0
                        ? "Mobilyacıdan kasa alırsan en değerli saatlerin geceleri kasaya kilitlenir."
                        : null;
            if (r.EmptyHanded) tip = "Kasa işini gördü: saatlerin hepsi güvendeydi.";
            if (tip != null) UIKit.MakeWarning(body, tip, r.EmptyHanded ? Theme.PositiveText : (Color?)null, r.EmptyHanded ? "check" : "info");
            if (!r.EmptyHanded)
                UIKit.MakeLabel(body, "Çalınan saatler birkaç gün içinde Canlı Mezat'ta çıkabilir.", 26, Theme.TextMuted, TextAnchor.MiddleCenter);

            var buttons = UIKit.MakeRow(body, 20f, true);
            var again = UIKit.MakeButton(buttons, "TEKRAR İZLE", ButtonStyle.Dark, () =>
            {
                modal.Close();
                OpenFootage(r);
            }, "play", 110f, 36);
            UIKit.EqualWidth(again);
            var ok = UIKit.MakeButton(buttons, "TAMAM", ButtonStyle.Gold, modal.Close, "check", 110f, 36);
            UIKit.EqualWidth(ok);
        }
    }
}
