using System;
using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>Atölye ve fabrikanın canlı işleri: tasarım masası, elle toplama, elle söküm ve söküm makinesi.</summary>
    public abstract partial class CraftScreen
    {
        // ------------------------------------------------------------------
        //  Tasarım masası
        // ------------------------------------------------------------------

        /// <summary>Başlangıç taslağı: son tasarım, yoksa kutudaki / en ucuz parçalar.</summary>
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

        /// <summary>Bir parçanın seçenekleri: önce kutudakiler, sonra sipariş edilebilenler; ucuzdan pahalıya.</summary>
        private List<MiniDesigner.Option> OptionsOf(int k)
        {
            var g = Game;
            var kind = (PartKind)k;
            var donors = new List<WatchModel>();
            foreach (var id in WatchParts.Donors)
            {
                var m = Catalog.Get(id);
                if (m != null && (id == _draft[k] || g.PartsInStock(kind, id) > 0 || g.CanBuyPart(m))) donors.Add(m);
            }
            donors.Sort((a, b) =>
            {
                int sa = g.PartsInStock(kind, a.Id) > 0 ? 0 : 1, sb = g.PartsInStock(kind, b.Id) > 0 ? 0 : 1;
                return sa != sb ? sa.CompareTo(sb) : a.BasePrice.CompareTo(b.BasePrice);
            });
            var list = new List<MiniDesigner.Option>();
            foreach (var m in donors)
            {
                int have = g.PartsInStock(kind, m.Id);
                bool buy = g.CanBuyPart(m);
                list.Add(new MiniDesigner.Option
                {
                    Id = m.Id, Name = m.Name, Tier = (int)m.Tier, InStock = have > 0, Missing = have == 0 && !buy,
                    Note = have > 0 ? have + " tane var" : buy ? Money.Format(g.PartPrice(m, kind)) : "bulunmuyor",
                });
            }
            return list;
        }

        private void OpenDesigner(string[] parts)
        {
            var g = Game;
            var ui = Ui;
            if (parts != null) _draft = (string[])parts.Clone();
            if (_draft == null || !Crafting.ValidParts(_draft)) _draft = DefaultDraft();
            if (!Crafting.ValidParts(_draft))
            {
                ui.Report(ActionResult.Fail("Henüz parçası olan bir saat yok."));
                return;
            }
            int max = g.MaxOrderCount(Site);
            _count = Mathf.Clamp(_count, 1, Mathf.Max(1, Site == CraftSite.Fabrika ? max : 1));

            var modal = Modal.Open(ui.OverlayLayer, "Tasarım Masası");
            var options = new List<MiniDesigner.Option>[Crafting.PartCount];
            for (int k = 0; k < options.Length; k++) options[k] = OptionsOf(k);
            var scene = new MiniDesigner(_draft, options, p => g.PreviewModel(Site, p), Environment.TickCount);
            var area = UIKit.MakeRect("Designer", modal.Body);
            UIKit.SetLayout(area.gameObject, minHeight: 900f, preferredHeight: 900f, flexibleWidth: 1f);

            // Adet (fabrikada)
            Text countText = null;
            Action refresh = null;
            if (Site == CraftSite.Fabrika && max > 1)
            {
                var row = UIKit.MakeRow(modal.Body, 16f, true);
                UIKit.MakeBold(row, "Adet", 34, Theme.TextWarm);
                foreach (int step in new[] { -5, -1, 1, 5 })
                {
                    int d = step;
                    UIKit.EqualWidth(UIKit.MakeButton(row, (d > 0 ? "+" : "") + d, ButtonStyle.Dark, () =>
                    {
                        _count = Mathf.Clamp(_count + d, 1, max);
                        refresh();
                    }, null, 80f, 30));
                }
                countText = UIKit.MakeBold(row, _count.ToString(), 44, Theme.Gold, TextAnchor.MiddleCenter);
                UIKit.SetLayout(countText.gameObject, preferredWidth: 110f);
            }

            var problem = UIKit.MakeLabel(modal.Body, " ", 27, Theme.Warning, TextAnchor.MiddleCenter, FontStyle.Bold);
            problem.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.SetLayout(problem.gameObject, minHeight: 72f, preferredHeight: 72f);

            var self = UIKit.MakeButton(modal.Body, Site == CraftSite.Atolye ? "KENDİN TOPLA" : "NUMUNEYİ KENDİN TOPLA", ButtonStyle.Gold, () =>
            {
                modal.Close();
                Assemble((string[])_draft.Clone(), _count);
            }, "hammer", 116f, 40, Site == CraftSite.Atolye ? "hemen hazır · iyi iş +%6 değer" : "bant senin eline göre çalışır · iyi iş +%6 değer");
            Tutorial.Tag(self, "craft.go");
            var buttons = UIKit.MakeRow(modal.Body, 20f, true);
            UIKit.EqualWidth(UIKit.MakeButton(buttons, "Kapat", ButtonStyle.Dark, modal.Close, "x", 100f, 32));
            var go = UIKit.MakeButton(buttons, Site == CraftSite.Atolye ? "USTAYA BIRAK" : "ÜRETİME VER", ButtonStyle.Green, () =>
            {
                var r = g.OrderCraft(Site, _draft, _count);
                modal.Close();
                ui.Report(r);
                ui.RefreshNow();
            }, "check", 100f, 32, "gece yapılır");
            UIKit.EqualWidth(go);

            refresh = () =>
            {
                var preview = g.PreviewModel(Site, _draft);
                var q = g.Quote(Site, _draft, _count, Site == CraftSite.Atolye);
                if (preview != null)
                {
                    scene.Title = preview.Name;
                    scene.Sub = UIKit.UpperTr(preview.Brand) + "  ·  " + Catalog.TierName(preview.Tier);
                    scene.SubColor = Rgb(Color.Lerp(Theme.TierColor(preview.Tier), Color.black, 0.35f));
                    scene.Value = "~" + Money.Format(FullSet.Value(preview, WatchCondition.Sifir, 0, true, true));
                }
                scene.Cost = Money.Format(q.Cash);
                if (countText != null) countText.text = _count.ToString();
                var hand = Site == CraftSite.Atolye ? g.CanAssemble(_draft) : q.Ok ? ActionResult.Success() : ActionResult.Fail(q.Problem);
                bool night = q.Ok && max > 0;
                UIKit.SetInteractable(self, hand.Ok);
                UIKit.SetInteractable(go, night);
                problem.text = !q.Ok ? q.Problem : !hand.Ok ? hand.Message : max <= 0 ? "Ustanın sırası dolu ama kendin toplayabilirsin."
                    : q.StockCost > 0 ? "Kutudaki parçalar kullanılacak, eksikler sipariş edilecek." : "Parçalar sipariş edilecek.";
                problem.color = q.Ok && hand.Ok ? Theme.TextMuted : Theme.Warning;
            };
            scene.Changed = refresh;
            refresh();
            MiniHost.Create(area, scene, MiniPlay.AreaWidth, 1020f, 1080f, true, true);
        }

        private static int Rgb(Color c) =>
            (Mathf.RoundToInt(c.r * 255f) << 16) | (Mathf.RoundToInt(c.g * 255f) << 8) | Mathf.RoundToInt(c.b * 255f);

        /// <summary>Seçilen parçaları elle topla: atölyede saat hemen biter; fabrikada numunedir, kalanı bant yapar.</summary>
        private void Assemble(string[] parts, int count)
        {
            var g = Game;
            var ui = Ui;
            var watch = MiniWatch.Parted(g.PreviewModel(Site, parts));
            if (watch == null) return;
            SceneGame.OpenScored(ui.OverlayLayer, Site == CraftSite.Atolye ? "Saatini Topla" : "Numuneyi Topla", new MiniAssemble(watch, Environment.TickCount),
                score =>
                {
                    if (Site == CraftSite.Atolye) return g.AssembleCraft(parts, score);
                    int bonus = Crafting.HandBonus(score);
                    var r = g.OrderCraft(Site, parts, count, false, bonus);
                    return r.Ok && bonus > 0 ? ActionResult.Success(r.Message + "\nNumune iyi oldu: bu partinin değeri +%" + bonus + ".") : r;
                },
                ui.RefreshNow);
        }

        // ------------------------------------------------------------------
        //  Söküm
        // ------------------------------------------------------------------

        private void AskDismantle(int id, string name)
        {
            var g = Game;
            var ui = Ui;
            var check = g.CanDismantle(g.FindWatch(id));
            if (!check.Ok)
            {
                ui.Report(check);
                return;
            }
            Modal.Confirm(ui.OverlayLayer, "Saat sökülsün mü?", name + " parçalarına ayrılacak; saat vitrinden çıkar. " +
                "Yıpranmış saatte bazı parçalar kırılabilir, özenli sökersen daha az kırılır.", "Sök", ButtonStyle.Red, () =>
                {
                    var w = g.FindWatch(id);
                    var parted = w != null ? MiniWatch.Parted(w.Model) : null;
                    if (parted == null) Act(() => g.Dismantle(id))();
                    else SceneGame.OpenScored(ui.OverlayLayer, "Parçalarına Ayır", new MiniTakeApart(parted, Environment.TickCount),
                        score => g.Dismantle(id, score), ui.RefreshNow);
                }, "hammer");
        }

        /// <summary>Söküm makinesi: yoksa satın alma kartı, varsa saat atma.</summary>
        private void MachineCard(RectTransform list)
        {
            var g = Game;
            var card = UIKit.MakeCard(list, Theme.Hex(0x3B1A12), 24, 10);
            UIKit.MakeOutline(card, Theme.WithAlpha(Theme.Gold, 0.55f), Theme.CardRadius);
            var row = UIKit.MakeRow(card, 20f);
            var pic = UIKit.MakeImage(row, Art.Get("Mini/sokmatik"), Color.white, "Machine");
            pic.preserveAspect = true;
            UIKit.FixedSize(pic.gameObject, 190f, 209f);
            var col = UIKit.MakeColumn(row, 6f, 1f);
            UIKit.MakeBold(col, Crafting.MachineName, 38, Theme.GoldLight);
            UIKit.MakeLabel(col, "Saatleri kendi söker: günde " + Crafting.MachinePerDay + " saat. Sen seç, huniye at.", 27, Theme.TextSoft)
                .horizontalOverflow = HorizontalWrapMode.Wrap;
            if (!g.HasDismantler)
            {
                UIKit.MakeLabel(col, "Elle özenli sökersen parça daha az kırılır; makine hızlıdır.", 24, Theme.TextMuted).horizontalOverflow = HorizontalWrapMode.Wrap;
                var buy = UIKit.MakeButton(card, "MAKİNEYİ AL  ·  " + Money.Format(Crafting.MachineCost), ButtonStyle.Gold, Act(g.BuyDismantler), "coin", 104f, 36);
                UIKit.SetInteractable(buy, g.State.money >= Crafting.MachineCost);
                return;
            }
            int left = g.DismantlerLeft;
            UIKit.MakeBold(col, left > 0 ? "Bugün " + left + " saat daha söker" : "Bugünlük doldu, yarın çalışır", 27, left > 0 ? Theme.PositiveText : Theme.Warning);
            var use = UIKit.MakeButton(card, "SAAT AT", ButtonStyle.Red, OpenMachine, "gear", 104f, 38);
            UIKit.SetInteractable(use, left > 0 && Feed().Count > 0);
        }

        /// <summary>Makineye atılabilecek saatler (vitrinden).</summary>
        private List<WatchItem> Feed()
        {
            var g = Game;
            return g.State.inventory.FindAll(w => Crafting.CanDonate(w.Model) && !w.KnownFake && g.CanDismantle(w).Ok);
        }

        private void OpenMachine()
        {
            var g = Game;
            var ui = Ui;
            var modal = Modal.Open(ui.OverlayLayer, "Hangi saatler sökülsün?", "gear");
            var holder = UIKit.MakeRect("Feed", modal.Body);
            UIKit.SetLayout(holder.gameObject, minHeight: 1000f, preferredHeight: 1000f);
            UIKit.MakeScroll(holder, out var list, 6f, 10f, 12f, 0);
            var picked = new List<int>();
            int left = g.DismantlerLeft;
            Button go = null;
            Text goText = null;
            void Refresh()
            {
                UIKit.SetInteractable(go, picked.Count > 0);
                goText.text = "MAKİNEYE AT  (" + picked.Count + "/" + left + ")";
            }
            foreach (var w in Feed())
            {
                var card = UIKit.MakePanel(list, Theme.PanelLight, 22f, "Feed");
                card.raycastTarget = true;
                var h = UIKit.HStack(card.gameObject, 16f, 0, TextAnchor.MiddleLeft);
                h.padding = new RectOffset(16, 22, 10, 10);
                h.childForceExpandWidth = false;
                UIKit.FitContent(card.gameObject, false, true);
                WatchIcon.Create(card.transform, w.Model, 80f, w.defects);
                var col = UIKit.MakeColumn(card.transform, 2f, 1f);
                UIKit.MakeBold(col, w.Model.FullName, 30, Theme.TextWarm);
                UIKit.MakeLabel(col, Catalog.ConditionName(w.Condition) + " · aldığın " + Money.Format(w.purchasePrice), 24, Theme.TextMuted);
                var mark = UIKit.MakeIcon(card.transform, "check", 54f, Theme.WithAlpha(Theme.Text, 0.15f));
                int id = w.id;
                UIKit.AddButton(card, () =>
                {
                    if (!picked.Remove(id))
                    {
                        if (picked.Count >= left)
                        {
                            ui.Report(ActionResult.Fail("Makine bugün en fazla " + left + " saat daha söker."));
                            return;
                        }
                        picked.Add(id);
                    }
                    bool on = picked.Contains(id);
                    card.color = on ? Theme.Hex(0x5A4418) : Theme.PanelLight;
                    mark.color = on ? Theme.GoldLight : Theme.WithAlpha(Theme.Text, 0.15f);
                    Refresh();
                });
            }
            var buttons = UIKit.MakeRow(modal.Body, 20f, true);
            UIKit.EqualWidth(UIKit.MakeButton(buttons, "Kapat", ButtonStyle.Dark, modal.Close, "x", 110f, 34));
            go = UIKit.MakeButton(buttons, "MAKİNEYE AT", ButtonStyle.Red, () =>
            {
                var results = new List<ShopGame.MachineResult>();
                var r = g.RunDismantler(picked, results);
                modal.Close();
                if (!r.Ok)
                {
                    ui.Report(r);
                    return;
                }
                SceneGame.Open(ui.OverlayLayer, Crafting.MachineName, new MiniDismantler(results, Environment.TickCount), () => ui.Report(r), true);
            }, "gear", 110f, 34);
            UIKit.EqualWidth(go);
            goText = go.GetComponentInChildren<Text>();
            Refresh();
        }
    }
}
