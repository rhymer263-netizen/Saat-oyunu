using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Saat yapılan yer (atölye ya da fabrika): kurulum, logo ve marka bilinirliği, tasarım masası (parçaları seçip
    /// canlı önizleme), hazır saatler deposu, iş sırası, parça kutusu, söküm (atölyede) ve geliştirmeler.
    /// </summary>
    public abstract class CraftScreen : VenueScreen
    {
        private const float PreviewWidth = 300f;

        // Tasarım masasında seçili parçalar (ekran açık kaldıkça hatırlanır)
        private string[] _draft;
        private int _count = 1;

        protected CraftScreen(GameUI ui) : base(ui)
        {
        }

        protected abstract CraftSite Site { get; }

        public override void OnShow()
        {
            _draft = null;
            _count = 1;
        }

        public override string StateKey => base.StateKey + "|" + Game.Site(Site).open;

        protected override string Greeting()
        {
            var g = Game;
            var s = g.Site(Site);
            var d = Districts.Get(Crafting.SiteDistricts[(int)Site]);
            if (!g.SiteUnlocked(Site))
                return Site == CraftSite.Atolye
                    ? "Kendi saatini yapmak mı? " + d.Name + "'nde bir dükkânın olsun, atölyeyi beraber kuralım."
                    : "Seri üretim için " + d.Name + "'nda bir dükkân lazım. Orada kendi fabrikanı kurarsın.";
            if (!s.open)
                return Site == CraftSite.Atolye
                    ? "Tezgâh, mikroskop, cımbız... Her şey hazır. Atölyeyi kuralım, günde bir saat yaparız."
                    : "Bant hattı kurulmayı bekliyor. Fabrika açılınca günde " + Crafting.FabrikaBasePerDay + " saat çıkarırız.";
            if (s.output.Count > 0) return s.output.Count + " saat hazır, kutularında seni bekliyor. Vitrine mi alalım, şubelere mi dağıtalım?";
            if (s.madeLastNight > 0) return "Dün gece " + s.madeLastNight + " saat bitirdik.";
            if (s.queue.Count > 0) return "Sırada " + s.Queued + " saat var. Gece çalışıyoruz, sabah hazır olur.";
            return Site == CraftSite.Atolye
                ? "Bir saatin kasası, ötekinin bezeli, bir başkasının kadranı... Hadi kendi saatini tasarla!"
                : "Bant hazır. Bir tasarım ver, kaç tane yapalım?";
        }

        protected override void BuildList(RectTransform list)
        {
            var g = Game;
            var s = g.Site(Site);
            if (!g.SiteUnlocked(Site))
            {
                LockedCard(list);
                return;
            }
            if (!s.open)
            {
                OpenCard(list);
                return;
            }

            BulkCard(list);
            BrandCard(list);
            var design = UIKit.MakeButton(list, "YENİ SAAT TASARLA", ButtonStyle.Gold, () => OpenDesigner(null), "wrench", 130f, 40,
                Site == CraftSite.Atolye ? "Günde 1 saat · el işçiliği" : "Günde " + g.SiteCapacity(Site) + " saat · seri üretim");
            UIKit.SetInteractable(design, g.MaxOrderCount(Site) > 0);
            if (g.MaxOrderCount(Site) > 0)
            {
                Tutorial.Tag(design, "craft.design");
                Tutorial.Offer("craft",
                    TutorialStep.Tap("craft.design", "Kendi saatini tasarla"),
                    TutorialStep.Tap("craft.go", "Parçaları seç, üretime ver"));
            }
            OutputSection(list);
            QueueSection(list);
            DesignsSection(list);
            PartsSection(list);
            if (Site == CraftSite.Atolye) DismantleSection(list);
            Section(list, Crafting.SiteName(Site) + " geliştirmeleri");
            var defs = Crafting.UpgradesOf(Site);
            for (int i = 0; i < defs.Length; i++) CraftUpgradeCard(list, i);
        }

        // ------------------------------------------------------------------
        //  Kurulum
        // ------------------------------------------------------------------

        private void LockedCard(RectTransform list)
        {
            var d = Districts.Get(Crafting.SiteDistricts[(int)Site]);
            var card = UIKit.MakeCard(list, null, 30, 12);
            var head = UIKit.MakeRow(card, 16f);
            UIKit.MakeIcon(head, "lock", 60f, Theme.TextMuted);
            UIKit.MakeBold(head, Crafting.SiteName(Site) + " kapalı", 38, Theme.TextWarm);
            UIKit.MakeLabel(card, d.Name + "'nde dükkân açınca " + Crafting.SiteName(Site).ToLowerInvariant() + " kurulabilir.", Theme.FontSmall,
                Theme.TextMuted);
            Explain(card);
        }

        private void OpenCard(RectTransform list)
        {
            var g = Game;
            var card = UIKit.MakeCard(list, null, 30, 12);
            var head = UIKit.MakeRow(card, 16f);
            UIKit.MakeIcon(head, Site == CraftSite.Atolye ? "wrench" : "gear", 64f, Theme.GoldLight);
            UIKit.MakeBold(head, Crafting.SiteName(Site) + " kur", 40, Theme.TextWarm);
            Explain(card);
            long cost = g.SiteOpenCost(Site);
            var b = UIKit.MakeButton(card, "KUR  ·  " + Money.Format(cost), ButtonStyle.Gold, Act(() => g.OpenSite(Site)), "coin", 110f, 38);
            UIKit.SetInteractable(b, g.CanOpenSite(Site).Ok);
        }

        private void Explain(Transform card)
        {
            if (Site == CraftSite.Atolye)
            {
                UIKit.MakeLabel(card, "• Vitrindeki saatleri sök: kasası, bezeli, kadranı, akrep-yelkovanı ve kayışı parça kutusuna girer.", 28, Theme.TextSoft);
                UIKit.MakeLabel(card, "• Parçaları istediğin gibi birleştir, kadrana kendi logonu bas. Eksik parçayı sipariş et: sadece bayi kataloğunda açık saatlerin parçası satılır.", 28, Theme.TextSoft);
                UIKit.MakeLabel(card, "• Mor (Premium) ve üstü sınıf saatler atölyede yapılamaz; onlar fabrikada yapılır.", 28, Theme.TextSoft);
                UIKit.MakeLabel(card, "• Usta her gece 1 saat yapar. Kendi saatlerin satıldıkça markan tanınır, değeri artar.", 28, Theme.TextSoft);
            }
            else
            {
                UIKit.MakeLabel(card, "• Bant hattı her gece " + Crafting.FabrikaBasePerDay + " saat yapar; bant geliştirmesiyle " +
                                      Crafting.Capacity(CraftSite.Fabrika, 3) + "'a çıkar.", 28, Theme.TextSoft);
                UIKit.MakeLabel(card, "• Tasarımını ver, kaç tane istediğini söyle. Hazır saatleri vitrine ya da şubelere dağıt.", 28, Theme.TextSoft);
                UIKit.MakeLabel(card, "• Mor (Premium) ve altın (Lüks) sınıf saatler yalnızca fabrikada yapılır.", 28, Theme.TextSoft);
                UIKit.MakeLabel(card, "• Toplu parça alımı atölyenin siparişlerini de ucuzlatır.", 28, Theme.TextSoft);
            }
        }

        // ------------------------------------------------------------------
        //  Logo ve marka
        // ------------------------------------------------------------------

        private void BrandCard(RectTransform list)
        {
            var g = Game;
            var card = UIKit.MakeCard(list, null, 28, 10);
            UIKit.MakeBold(card, "KENDİ MARKAN", 24, Theme.TextDim);
            var row = UIKit.MakeRow(card, 16f);
            var logo = UIKit.MakePanel(row, Theme.Hex(0x1A1A1A), 18f, "Logo");
            UIKit.FixedSize(logo.gameObject, 360f, 96f);
            var lt = UIKit.MakeBold(logo.transform, g.CraftBrand, 40, Theme.Hex(0xEDEDE6), TextAnchor.MiddleCenter);
            UIKit.Stretch(lt.rectTransform);
            var col = UIKit.MakeColumn(row, 2f, 1f);
            UIKit.MakeBold(col, "Bilinirlik " + g.CraftFame + "/" + Crafting.MaxFame, 30, Theme.TextWarm);
            UIKit.MakeLabel(col, g.State.craftSold + " saatin satıldı", 26, Theme.TextMuted);

            var bar = UIKit.MakeRow(card, 0f, true);
            UIKit.SetLayout(bar.gameObject, minHeight: 20f, preferredHeight: 20f);
            var bg = UIKit.MakePanel(bar, Theme.Shade, 10f, "Bar");
            UIKit.SetLayout(bg.gameObject, flexibleWidth: 1f, minHeight: 20f, preferredHeight: 20f);
            var fill = UIKit.MakePanel(bg.transform, Theme.Gold, 10f, "Fill");
            UIKit.IgnoreLayout(fill.gameObject);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(Mathf.Max(0.03f, g.CraftFame / (float)Crafting.MaxFame), 1f);
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;

            UIKit.MakeLabel(card, "Burada yapılan saat, parçalarının geldiği saatlerin sıfır fiyatının %" + g.ValuePercentAt(Site) +
                                  "'i eder. Bilinirlik, " + (Site == CraftSite.Atolye ? "ustalık" : "kalite kontrol") + " ve gravür bunu artırır.",
                Theme.FontSmall, Theme.TextMuted);
            UIKit.MakeButton(card, "LOGOYU DEĞİŞTİR", ButtonStyle.Dark, AskBrand, "tag", 96f, 32);
        }

        private void AskBrand()
        {
            var g = Game;
            var ui = Ui;
            var modal = Modal.Open(ui.OverlayLayer, "Logon", "tag");
            UIKit.MakeLabel(modal.Body, "Kadrana basılacak yazı. Yeni yapılan saatlerde görünür; önce yapılanlar eski logoyla kalır.", 32,
                Theme.TextSoft, TextAnchor.MiddleCenter);
            var input = UIKit.MakeInput(modal.Body, g.State.craftBrand ?? g.CraftBrand, "Örn: ZAMAN USTASI", Crafting.MaxBrandLength);
            var row = UIKit.MakeRow(modal.Body, 20f, true);
            var cancel = UIKit.MakeButton(row, "Vazgeç", ButtonStyle.Dark, modal.Close, null, 110f, 34);
            UIKit.EqualWidth(cancel);
            var ok = UIKit.MakeButton(row, "Bas", ButtonStyle.Gold, () =>
            {
                var r = g.SetCraftBrand(input.text);
                modal.Close();
                ui.Report(r);
                ui.RefreshNow();
            }, "check", 110f, 34);
            UIKit.EqualWidth(ok);
        }

        // ------------------------------------------------------------------
        //  Depo ve iş sırası
        // ------------------------------------------------------------------

        private void OutputSection(RectTransform list)
        {
            var g = Game;
            var s = g.Site(Site);
            if (s.output.Count == 0) return;
            Section(list, "Hazır saatler (" + s.output.Count + "/" + Crafting.OutputCapacity[(int)Site] + ")");
            UIKit.MakeButton(list, "HEPSİNİ DAĞIT", ButtonStyle.Green, Act(() => g.DistributeCrafted(Site)), "truck", 110f, 36,
                "Önce bu vitrine, sonra tezgâhtarlı şubelere");
            foreach (var w in s.output.ToArray())
            {
                var card = UIKit.MakeCard(list, null, 22, 10);
                var row = UIKit.MakeRow(card, 18f);
                WatchIcon.Create(row, w.Model, 120f);
                var col = UIKit.MakeColumn(row, 4f, 1f);
                UIKit.MakeBold(col, BrandText(w.Model), 24, Theme.TierColor(w.Model.Tier));
                UIKit.MakeBold(col, w.Model.Name, 32, Theme.TextWarm);
                var tags = UIKit.MakeRow(col, 8f);
                TierTag(tags, w.Model.Tier, 22, 40f);
                CategoryTag(tags, w.Model, 20, 40f, 2);
                UIKit.MakeLabel(col, "Değeri " + Money.Format(w.MarketValue) + " · maliyet " + Money.Format(w.purchasePrice), 26, Theme.TextMuted);
                int id = w.id;
                var b = UIKit.MakeButton(card, "VİTRİNE AL", ButtonStyle.Gold, Act(() => g.TakeCrafted(Site, id)), "cabinet", 90f, 30);
                UIKit.SetInteractable(b, g.State.inventory.Count < g.DisplayCapacity);
            }
        }

        /// <summary>Süren toplu sipariş: kaçı hazır, kaçı sırada, kalan gün; eksikleri üretime ver, bitince teslim et.</summary>
        private void BulkCard(RectTransform list)
        {
            var g = Game;
            var o = g.ActiveBulk;
            if (o == null) return;
            int ready = Mathf.Min(o.count, g.BulkReady(o)), queued = g.BulkQueued(o), missing = g.BulkMissing(o), left = o.DaysLeft(g.State.day);
            var card = UIKit.MakeCard(list, Theme.Hex(0x3B2A12), 26, 12);
            UIKit.MakeOutline(card, Theme.WithAlpha(Theme.Gold, 0.55f), Theme.CardRadius);
            var head = UIKit.MakeRow(card, 16f);
            var model = g.BulkModel(o);
            if (model != null)
            {
                var icon = WatchIcon.Create(head, model, 96f);
                UIKit.FixedSize(icon.gameObject, 96f, 96f * WatchIcon.Aspect);
            }
            var col = UIKit.MakeColumn(head, 2f, 1f);
            UIKit.MakeBold(col, "TOPLU SİPARİŞ", 24, Theme.GoldLight);
            UIKit.MakeBold(col, o.company, 34, Theme.TextWarm);
            UIKit.MakeLabel(col, o.count + " adet \"" + o.design + "\" · teslimde " + Money.Format(o.Remaining), 25, Theme.TextSoft);
            UIKit.MakeTag(head, left <= 1 ? "SON GÜN" : left + " gün", left <= 1 ? Theme.Negative : Theme.Warning, Theme.Text, 24, 46f, "calendar");

            var bar = UIKit.MakeRow(card, 0f, true);
            UIKit.SetLayout(bar.gameObject, minHeight: 26f, preferredHeight: 26f);
            var bg = UIKit.MakePanel(bar, Theme.Well, 13f, "Bar");
            UIKit.SetLayout(bg.gameObject, flexibleWidth: 1f, minHeight: 26f, preferredHeight: 26f);
            BulkFill(bg.transform, (ready + queued) / (float)o.count, Theme.WithAlpha(Theme.Info, 0.8f));
            BulkFill(bg.transform, ready / (float)o.count, Theme.Positive);
            UIKit.MakeLabel(card, ready + " hazır" + (queued > 0 ? " · " + queued + " sırada" : "") + (missing > 0 ? " · " + missing + " eksik" : ""), 27, Theme.TextSoft,
                TextAnchor.MiddleLeft, FontStyle.Bold);

            if (ready >= o.count)
            {
                var give = UIKit.MakeButton(card, "TESLİM ET  ·  +" + Money.Format(o.Remaining), ButtonStyle.Green, Act(g.DeliverBulk), "truck", 116f, 38, "itibar +" + o.reputation);
                UIKit.SetInteractable(give, g.Phase != DayPhase.Evening);
                return;
            }
            if (missing <= 0)
            {
                UIKit.MakeWarning(card, "Hepsi sırada. Gece yapıldıkça koliye konur.", Theme.PositiveText, "check");
                return;
            }
            if (g.BulkSite(o) != Site)
            {
                UIKit.MakeWarning(card, g.BulkSite(o) == CraftSite.Fabrika ? "Bu iş fabrikada daha hızlı biter, oradan üretime ver." : "Bu iş atölyede yapılıyor, oradan üretime ver.", Theme.TextSoft, "info");
                return;
            }
            var q = g.BulkQuote(o);
            var b = UIKit.MakeButton(card, missing + " SAATİ ÜRET  ·  " + Money.Format(q.Cash), ButtonStyle.Gold, Act(g.OrderForBulk), "gear", 116f, 36, "sıranın başına girer");
            UIKit.SetInteractable(b, q.Ok && g.State.money >= q.Cash);
            if (!q.Ok) UIKit.MakeWarning(card, q.Problem);
        }

        private static void BulkFill(Transform bar, float value, Color color)
        {
            if (value <= 0f) return;
            var fill = UIKit.MakePanel(bar, color, 13f, "Fill");
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp(value, 0.05f, 1f), 1f);
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
        }

        private void QueueSection(RectTransform list)
        {
            var g = Game;
            var s = g.Site(Site);
            if (s.queue.Count == 0) return;
            Section(list, "İş sırası · gecede " + g.SiteCapacity(Site) + " saat");
            for (int i = 0; i < s.queue.Count; i++)
            {
                var o = s.queue[i];
                var card = UIKit.MakeCard(list, null, 22, 8);
                var row = UIKit.MakeRow(card, 18f);
                var model = Catalog.Get(Crafting.BuildId(o.parts, g.ValuePercentAt(Site), o.brand, o.name));
                if (model != null) WatchIcon.Create(row, model, 90f);
                var col = UIKit.MakeColumn(row, 2f, 1f);
                UIKit.MakeBold(col, o.name, 32, Theme.TextWarm);
                UIKit.MakeLabel(col, o.done + " / " + o.count + " yapıldı · tanesi " + Money.Format(o.unitCost), 26, Theme.TextMuted);
                int index = i;
                var cancel = UIKit.MakeButton(row, "İptal", ButtonStyle.Dark, () =>
                    Modal.Confirm(Ui.OverlayLayer, "İş iptal edilsin mi?", o.name + ": kalan " + o.Left +
                        " saatin parçaları kutuya döner, işçilik geri ödenir.", "İptal et", ButtonStyle.Red,
                        Act(() => g.CancelCraftOrder(Site, index)), "x"), "x", 80f, 26);
                UIKit.SetLayout(cancel.gameObject, preferredWidth: 170f);
            }
        }

        private void DesignsSection(RectTransform list)
        {
            var g = Game;
            if (g.State.designs.Count == 0) return;
            Section(list, "Tasarımların");
            foreach (var d in g.State.designs)
            {
                var card = UIKit.MakeCard(list, null, 22, 8);
                var row = UIKit.MakeRow(card, 18f);
                var model = g.PreviewModel(Site, d.parts, d.name);
                if (model != null) WatchIcon.Create(row, model, 90f);
                var col = UIKit.MakeColumn(row, 2f, 1f);
                UIKit.MakeBold(col, d.name, 32, Theme.TextWarm);
                var names = new List<string>();
                for (int i = 0; i < Crafting.PartCount; i++)
                {
                    var donor = Catalog.Get(d.parts[i]);
                    names.Add(Crafting.PartNames[i] + ": " + (donor != null ? donor.FullName : "?"));
                }
                UIKit.MakeLabel(col, string.Join("  ·  ", names), 22, Theme.TextMuted);
                if (d.made > 0) UIKit.MakeLabel(col, d.made + " tane yapıldı", 22, Theme.PositiveText);
                var parts = d.parts;
                var again = UIKit.MakeButton(row, "YAP", ButtonStyle.Gold, () => OpenDesigner(parts), null, 80f, 28);
                UIKit.SetLayout(again.gameObject, preferredWidth: 150f);
                UIKit.SetInteractable(again, g.MaxOrderCount(Site) > 0);
            }
        }

        // ------------------------------------------------------------------
        //  Parça kutusu ve söküm
        // ------------------------------------------------------------------

        private void PartsSection(RectTransform list)
        {
            var g = Game;
            Section(list, "Parça kutusu (" + g.TotalParts + ")");
            var card = UIKit.MakeCard(list, null, 24, 6);
            if (g.State.parts.Count == 0)
            {
                UIKit.MakeLabel(card, Site == CraftSite.Atolye
                    ? "Kutu boş. Aşağıdan vitrindeki bir saati sök ya da tasarlarken eksik parçayı sipariş et."
                    : "Kutu boş. Tasarlarken eksik parçalar bayiden sipariş edilir; bayide olmayan parçalar atölyede saat sökülerek çıkar.", 28, Theme.TextMuted);
                return;
            }
            for (int k = 0; k < Crafting.PartCount; k++)
            {
                var items = g.State.parts.FindAll(p => p.kind == k);
                if (items.Count == 0) continue;
                var head = UIKit.MakeRow(card, 10f);
                UIKit.MakeIcon(head, Crafting.PartIcons[k], 36f, Theme.GoldLight);
                UIKit.MakeBold(head, Crafting.PartNames[k], 28, Theme.TextWarm);
                foreach (var p in items)
                {
                    var m = p.Model;
                    UIKit.MakeLabel(card, "   " + p.count + " × " + (m != null ? m.FullName : "?") + "  (" + Catalog.TierName(m.Tier) + ")", 26,
                        Theme.TextSoft);
                }
            }
        }

        private void DismantleSection(RectTransform list)
        {
            var g = Game;
            Section(list, "Söküm · " + g.ActiveDistrict.Name + " vitrini");
            var any = false;
            foreach (var w in g.State.inventory.ToArray())
            {
                if (!Crafting.CanDonate(w.Model) || w.KnownFake) continue;
                any = true;
                var card = UIKit.MakeCard(list, null, 22, 6);
                var row = UIKit.MakeRow(card, 18f);
                WatchIcon.Create(row, w.Model, 80f, w.defects);
                var col = UIKit.MakeColumn(row, 2f, 1f);
                UIKit.MakeBold(col, w.Model.FullName, 30, Theme.TextWarm);
                UIKit.MakeLabel(col, Catalog.ConditionName(w.Condition) + " · aldığın " + Money.Format(w.purchasePrice), 24, Theme.TextMuted);
                int id = w.id;
                string name = w.Model.FullName;
                var b = UIKit.MakeButton(row, "SÖK", ButtonStyle.Red, () =>
                    Modal.Confirm(Ui.OverlayLayer, "Saat sökülsün mü?", name + " parçalarına ayrılacak; saat vitrinden çıkar. " +
                                  "Yıpranmış saatte bazı parçalar kırılabilir.", "Sök", ButtonStyle.Red, Act(() => g.Dismantle(id)), "hammer"),
                    "hammer", 80f, 28);
                UIKit.SetLayout(b.gameObject, preferredWidth: 170f);
            }
            if (!any)
                UIKit.MakeLabel(list, "Vitrinde sökülebilecek saat yok (dijital, kare ve özel kasalı saatler sökülmez).", 28, Theme.TextMuted);
        }

        // ------------------------------------------------------------------
        //  Geliştirmeler
        // ------------------------------------------------------------------

        private void CraftUpgradeCard(RectTransform list, int index)
        {
            var g = Game;
            var def = Crafting.UpgradesOf(Site)[index];
            int level = g.Site(Site).Level(index);
            bool maxed = level >= def.MaxLevel;
            var card = UIKit.MakeCard(list, null, 28, 12);
            var head = UIKit.MakeRow(card, 18f);
            var badge = UIKit.MakeCircle(head, maxed ? Theme.Positive : Theme.Brass, "Badge");
            UIKit.FixedSize(badge.gameObject, 90f, 90f);
            var ic = UIKit.MakeIcon(badge.transform, def.Icon, 54f, maxed ? Theme.Text : Theme.GoldLight);
            UIKit.Place(ic.rectTransform, 54f, 54f);
            var col = UIKit.MakeColumn(head, 2f);
            UIKit.MakeBold(col, def.Name, 36, Theme.TextWarm);
            UIKit.MakeBold(col, "Seviye " + level + " / " + def.MaxLevel, 26, maxed ? Theme.PositiveText : Theme.TextMuted);
            LevelBar(card, level, def.MaxLevel);
            UIKit.MakeLabel(card, def.Description, Theme.FontSmall, Theme.TextMuted);
            if (maxed) return;
            long cost = g.CraftUpgradeCost(Site, index);
            int i = index;
            var buy = UIKit.MakeButton(card, "SATIN AL  ·  " + Money.Format(cost), ButtonStyle.Gold, Act(() => g.BuyCraftUpgrade(Site, i)), "coin",
                100f, 34);
            UIKit.SetInteractable(buy, g.State.money >= cost);
        }

        // ------------------------------------------------------------------
        //  Tasarım masası
        // ------------------------------------------------------------------

        /// <summary>Başlangıç taslağı: verilen tasarım, yoksa son tasarım, yoksa kutudaki / en ucuz parçalar.</summary>
        private string[] DefaultDraft()
        {
            var g = Game;
            if (g.State.designs.Count > 0) return (string[])g.State.designs[0].parts.Clone();
            var draft = new string[Crafting.PartCount];
            for (int k = 0; k < Crafting.PartCount; k++)
            {
                var have = g.State.parts.Find(p => p.kind == k);
                string open = null;
                foreach (var id in WatchParts.Donors)
                    if (g.CanBuyPart(Catalog.Get(id))) { open = id; break; }
                draft[k] = have != null ? have.modelId : open ?? (WatchParts.Donors.Count > 0 ? WatchParts.Donors[0] : null);
            }
            return draft;
        }

        private void OpenDesigner(string[] parts)
        {
            if (parts != null) _draft = (string[])parts.Clone();
            if (_draft == null || !Crafting.ValidParts(_draft)) _draft = DefaultDraft();
            _count = Mathf.Clamp(_count, 1, Mathf.Max(1, Game.MaxOrderCount(Site)));
            ShowDesigner();
        }

        private void ShowDesigner()
        {
            var g = Game;
            var ui = Ui;
            var modal = Modal.Open(ui.OverlayLayer, "Tasarım masası", "wrench");
            var preview = g.PreviewModel(Site, _draft);

            // Önizleme: saat + adı + değeri
            var top = UIKit.MakeRow(modal.Body, 22f);
            if (preview != null) WatchIcon.Create(top, preview, PreviewWidth);
            var info = UIKit.MakeColumn(top, 6f, 1f);
            if (preview != null)
            {
                UIKit.MakeBold(info, UIKit.UpperTr(preview.Brand), 28, Theme.TierColor(preview.Tier));
                UIKit.MakeBold(info, preview.Name, 38, Theme.TextWarm);
                var tags = UIKit.MakeRow(info, 8f);
                TierTag(tags, preview.Tier, 24, 44f);
                CategoryRow(info, preview, 22, 40f);
                long value = FullSet.Value(preview, WatchCondition.Sifir, 0, true, true);
                UIKit.MakeLabel(info, "Tanesinin değeri ~" + Money.Format(value) + "\n(kutusu ve belgesiyle)", 28, Theme.PositiveText);
            }

            // Parça seçimleri
            for (int k = 0; k < Crafting.PartCount; k++) SlotRow(modal, k);

            // Adet (fabrikada)
            int max = g.MaxOrderCount(Site);
            if (Site == CraftSite.Fabrika && max > 1)
            {
                var row = UIKit.MakeRow(modal.Body, 16f, true);
                UIKit.MakeBold(row, "Adet", 34, Theme.TextWarm);
                foreach (int step in new[] { -5, -1, 1, 5 })
                {
                    int d = step;
                    var b = UIKit.MakeButton(row, (d > 0 ? "+" : "") + d, ButtonStyle.Dark, () =>
                    {
                        _count = Mathf.Clamp(_count + d, 1, max);
                        modal.Close();
                        ShowDesigner();
                    }, null, 80f, 30);
                    UIKit.EqualWidth(b);
                }
                var n = UIKit.MakeBold(row, _count.ToString(), 44, Theme.Gold, TextAnchor.MiddleCenter);
                UIKit.SetLayout(n.gameObject, preferredWidth: 110f);
            }
            else _count = 1;

            // Maliyet
            var q = g.Quote(Site, _draft, _count);
            var cost = UIKit.MakeCard(modal.Body, Theme.Shade, 22, 4);
            UIKit.MakeInfoRow(cost, "Parça siparişi", Money.Format(q.PartsCost));
            UIKit.MakeInfoRow(cost, "İşçilik", Money.Format(q.Labor));
            if (q.StockCost > 0) UIKit.MakeInfoRow(cost, "Kutudan kullanılan parça", Money.Format(q.StockCost), Theme.TextMuted);
            UIKit.MakeInfoRow(cost, "Kasadan çıkacak", Money.Format(q.Cash), Theme.GoldLight);
            if (!q.Ok) UIKit.MakeWarning(modal.Body, q.Problem);

            var buttons = UIKit.MakeRow(modal.Body, 20f, true);
            var close = UIKit.MakeButton(buttons, "Kapat", ButtonStyle.Dark, modal.Close, "x", 110f, 34);
            UIKit.EqualWidth(close);
            int count = _count;
            var parts = (string[])_draft.Clone();
            var go = UIKit.MakeButton(buttons, "ÜRETİME VER", ButtonStyle.Gold, () =>
            {
                var r = g.OrderCraft(Site, parts, count);
                modal.Close();
                ui.Report(r);
                ui.RefreshNow();
            }, "check", 110f, 34);
            UIKit.EqualWidth(go);
            UIKit.SetInteractable(go, q.Ok);
            Tutorial.Tag(go, "craft.go");
        }

        private void SlotRow(Modal modal, int k)
        {
            var g = Game;
            var donor = Catalog.Get(_draft[k]);
            var kind = (PartKind)k;
            var card = UIKit.MakeCard(modal.Body, null, 18, 4);
            var row = UIKit.MakeRow(card, 14f);
            UIKit.MakeIcon(row, Crafting.PartIcons[k], 46f, Theme.GoldLight);
            var col = UIKit.MakeColumn(row, 0f, 1f);
            UIKit.MakeBold(col, UIKit.UpperTr(Crafting.PartNames[k]), 22, Theme.TextDim);
            UIKit.MakeBold(col, donor != null ? donor.FullName : "—", 30, Theme.TextWarm);
            UIKit.MakeLabel(col, PartNote(donor, kind), 22, Theme.TextMuted);
            var change = UIKit.MakeButton(row, "Değiştir", ButtonStyle.Dark, () =>
            {
                modal.Close();
                ShowPicker(k);
            }, null, 80f, 28);
            UIKit.SetLayout(change.gameObject, preferredWidth: 200f);
        }

        private string PartNote(WatchModel donor, PartKind kind)
        {
            if (donor == null) return "";
            var g = Game;
            int have = g.PartsInStock(kind, donor.Id);
            string price = g.CanBuyPart(donor) ? "sipariş " + Money.Format(g.PartPrice(donor, kind))
                : donor.Tier >= WatchTier.Luks ? "satılmaz (lüks)"
                : !Dealer.Sells(donor) ? "satılmaz (markasız)"
                : "bayide kapalı";
            return have > 0 ? "Kutuda " + have + " tane · " + price : price;
        }

        /// <summary>Bir parçanın hangi saatten geleceğini seçme listesi: kutudakiler önce, sonra sipariş edilebilenler.</summary>
        private void ShowPicker(int k)
        {
            var g = Game;
            var kind = (PartKind)k;
            var modal = Modal.Open(Ui.OverlayLayer, Crafting.PartNames[k] + " seç", Crafting.PartIcons[k]);
            var holder = UIKit.MakeRect("PickerHolder", modal.Body);
            UIKit.SetLayout(holder.gameObject, minHeight: 1180f, preferredHeight: 1180f);
            UIKit.MakeScroll(holder, out var list, 6f, 10f, 12f, 0);

            var donors = new List<WatchModel>();
            foreach (var id in WatchParts.Donors)
            {
                var m = Catalog.Get(id);
                if (m != null && (g.PartsInStock(kind, id) > 0 || g.CanBuyPart(m))) donors.Add(m);
            }
            UIKit.MakeLabel(list, "Sadece bayi kataloğunda açık saatlerin parçası sipariş edilir (bir saati bir kez satınca açılır). " +
                                  "Diğer parçalar atölyede saat sökerek çıkar." +
                                  (Site == CraftSite.Atolye ? " Mor (Premium) ve üstü sınıf saat atölyede yapılamaz." : ""), 24, Theme.TextMuted);
            if (donors.Count == 0)
                UIKit.MakeLabel(list, "Henüz seçilebilecek parça yok: bayi kataloğunda açık saat yok ve kutu boş.", 28, Theme.TextSoft);
            donors.Sort((a, b) =>
            {
                int sa = g.PartsInStock(kind, a.Id) > 0 ? 0 : 1, sb = g.PartsInStock(kind, b.Id) > 0 ? 0 : 1;
                if (sa != sb) return sa.CompareTo(sb);
                return a.BasePrice.CompareTo(b.BasePrice);
            });

            foreach (var m in donors)
            {
                bool selected = _draft[k] == m.Id;
                var card = UIKit.MakePanel(list, selected ? Theme.WithAlpha(Theme.Gold, 0.25f) : Theme.PanelLight, 22f, "Donor");
                card.raycastTarget = true;
                var h = UIKit.HStack(card.gameObject, 16f, 0, TextAnchor.MiddleLeft);
                h.padding = new RectOffset(16, 16, 10, 10);
                h.childForceExpandWidth = false;
                UIKit.FitContent(card.gameObject, false, true);
                WatchIcon.Create(card.transform, m, 70f);
                var col = UIKit.MakeColumn(card.transform, 0f, 1f);
                UIKit.MakeBold(col, BrandText(m), 20, Theme.TierColor(m.Tier));
                UIKit.MakeBold(col, m.Name, 28, Theme.TextWarm);
                UIKit.MakeLabel(col, PartNote(m, kind), 22, g.PartsInStock(kind, m.Id) > 0 ? Theme.PositiveText : Theme.TextMuted);
                string id = m.Id;
                UIKit.AddButton(card, () =>
                {
                    _draft[k] = id;
                    modal.Close();
                    ShowDesigner();
                });
            }
            UIKit.MakeButton(modal.Body, "Geri", ButtonStyle.Dark, () =>
            {
                modal.Close();
                ShowDesigner();
            }, "arrowleft", 100f, 32);
        }
    }

    public sealed class AtolyeScreen : CraftScreen
    {
        public AtolyeScreen(GameUI ui) : base(ui)
        {
        }

        protected override CraftSite Site => CraftSite.Atolye;
        protected override string VenueId => "atolye";
        protected override string Title => "Atölye";
        protected override string Icon => "wrench";
        protected override string VendorName => "Usta Garbis";
        protected override Customer Vendor => new Customer { Female = false, Look = 7741, Tier = WatchTier.OrtaSegment };
    }

    public sealed class FabrikaScreen : CraftScreen
    {
        public FabrikaScreen(GameUI ui) : base(ui)
        {
        }

        protected override CraftSite Site => CraftSite.Fabrika;
        protected override string VenueId => "fabrika";
        protected override string Title => "Fabrika";
        protected override string Icon => "gear";
        protected override string VendorName => "Müdür Selin Hanım";
        protected override Customer Vendor => new Customer { Female = true, Look = 9127, Tier = WatchTier.Premium };
    }
}
