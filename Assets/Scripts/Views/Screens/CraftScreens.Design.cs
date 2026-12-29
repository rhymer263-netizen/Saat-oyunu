using System;
using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>Atölye ve fabrikanın canlı işleri: tasarım stüdyosu, elle toplama, elle söküm ve söküm makinesi.</summary>
    public abstract partial class CraftScreen
    {
        // ------------------------------------------------------------------
        //  Tasarım stüdyosu
        // ------------------------------------------------------------------

        /// <summary>Başlangıç taslağı: son tasarım, yoksa eldeki ve sipariş edilebilen parçalardan birbirine yakışanlar.</summary>
        private string[] DefaultDraft()
        {
            var g = Game;
            if (g.State.designs.Count > 0) return (string[])g.State.designs[0].parts.Clone();
            if (WatchParts.Donors.Count == 0) return new string[Crafting.PartCount];
            var open = new List<string>();
            foreach (var id in WatchParts.Donors)
                if (g.CanBuyPart(Catalog.Get(id))) open.Add(id);
            var pools = new List<string>[Crafting.PartCount];
            for (int k = 0; k < pools.Length; k++)
            {
                pools[k] = new List<string>(open);
                foreach (var p in g.State.parts)
                    if (p.kind == k && p.count > 0 && !pools[k].Contains(p.modelId)) pools[k].Add(p.modelId);
                if (pools[k].Count == 0) pools[k].Add(WatchParts.Donors[0]);
            }
            var rng = new System.Random(g.State.seed + g.State.day);
            string[] best = null;
            int score = 0;
            for (int n = 0; n < 24; n++)
            {
                var draft = new string[Crafting.PartCount];
                for (int k = 0; k < draft.Length; k++) draft[k] = pools[k][rng.Next(pools[k].Count)];
                int s = Harmony.Rate(draft)?.Score ?? 0;
                if (best != null && s <= score) continue;
                var m = g.PreviewModel(Site, draft);
                if (best != null && (m == null || !Crafting.CanMakeAt(Site, m.Tier))) continue;
                best = draft;
                score = s;
            }
            return best;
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

        /// <summary>Tasarım stüdyosu: bütün ekranı kaplar; altta yapma düğmeleri durur.</summary>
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
            bool factory = Site == CraftSite.Fabrika;
            int max = g.MaxOrderCount(Site);
            _count = Mathf.Clamp(_count, 1, Mathf.Max(1, factory ? max : 1));
            string name = null; // oyuncunun verdiği ad (yoksa sıradaki tasarım adı)

            var root = UIKit.MakeRect("Studio", ui.OverlayLayer);
            UIKit.Stretch(root);
            root.SetAsLastSibling();
            var bg = UIKit.MakeImage(root, null, Theme.Hex(0x0E1522), "Bg");
            bg.raycastTarget = true; // arkadaki ekrana dokunulmasın
            UIKit.Stretch(bg.rectTransform);
            void Close() => UnityEngine.Object.Destroy(root.gameObject);

            var fitter = ui.OverlayLayer.root.GetComponentInChildren<SafeAreaFitter>();
            float top = fitter != null ? fitter.TopInset : 0f, bottom = fitter != null ? fitter.BottomInset : 0f;
            bool many = factory && max > 1;
            float bar = 206f + (many ? 94f : 0f) + bottom;

            var options = new List<MiniDesigner.Option>[Crafting.PartCount];
            for (int k = 0; k < options.Length; k++) options[k] = OptionsOf(k);
            MiniHost.LoadPeople();
            var scene = new MiniDesigner(_draft, options, p => g.PreviewModel(Site, p, name), Environment.TickCount) 
            {
                TopInset = top * MiniPlay.AreaWidth / SafeAreaFitter.ReferenceWidth,
                Fits = m => Crafting.CanMakeAt(Site, m.Tier),
            };
            var area = UIKit.MakeRect("Designer", root);
            UIKit.StretchColumn(area, 0f, 0f, bar);

            var panel = UIKit.MakeRect("Buttons", root);
            UIKit.StretchColumn(panel);
            panel.anchorMax = new Vector2(0.5f, 0f);
            panel.pivot = new Vector2(0.5f, 0f);
            panel.anchoredPosition = new Vector2(0f, bottom);
            panel.sizeDelta = new Vector2(SafeAreaFitter.ReferenceWidth, bar - bottom);
            var v = UIKit.VStack(panel.gameObject, 8f, 0, TextAnchor.UpperCenter);
            v.padding = new RectOffset(30, 30, 8, 16);

            // Adet (fabrikada)
            Text countText = null;
            Action refresh = null;
            if (many)
            {
                var row = UIKit.MakeRow(panel, 16f, true);
                countText = UIKit.MakeBold(row, " ", 38, Theme.Gold, TextAnchor.MiddleCenter);
                UIKit.SetLayout(countText.gameObject, preferredWidth: 240f);
                foreach (int step in new[] { -5, -1, 1, 5 })
                {
                    int d = step;
                    UIKit.EqualWidth(UIKit.MakeButton(row, (d > 0 ? "+" : "") + d, ButtonStyle.Dark, () =>
                    {
                        _count = Mathf.Clamp(_count + d, 1, max);
                        refresh();
                    }, null, 80f, 32));
                }
            }

            var problem = UIKit.MakeLabel(panel, " ", 27, Theme.Warning, TextAnchor.MiddleCenter, FontStyle.Bold);
            problem.resizeTextForBestFit = true;
            problem.resizeTextMinSize = 18;
            problem.resizeTextMaxSize = 27;
            UIKit.SetLayout(problem.gameObject, minHeight: 40f, preferredHeight: 40f);

            var buttons = UIKit.MakeRow(panel, 20f, true);
            var go = UIKit.MakeButton(buttons, factory ? "ÜRETİME VER" : "USTAYA BIRAK", ButtonStyle.Green, () =>
            {
                var r = g.OrderCraft(Site, _draft, _count, false, 0, name);
                Close();
                ui.Report(r);
                ui.RefreshNow();
            }, "check", 126f, 34, "gece yapılır");
            UIKit.EqualWidth(go);
            var self = UIKit.MakeButton(buttons, factory ? "NUMUNEYİ TOPLA" : "KENDİN TOPLA", ButtonStyle.Gold, () =>
            {
                Close();
                Assemble((string[])_draft.Clone(), _count, name);
            }, "hammer", 126f, 34, "iyi iş: +%6 değer");
            UIKit.EqualWidth(self);
            Tutorial.Tag(self, "craft.go");

            refresh = () =>
            {
                var preview = g.PreviewModel(Site, _draft, name);
                var q = g.Quote(Site, _draft, _count, !factory);
                scene.Cost = q.Cash;
                scene.NoQuote = !q.Ok && q.Cash == 0;
                if (preview != null)
                {
                    long worth = FullSet.Value(preview, WatchCondition.Sifir, 0, true, true);
                    scene.Title = preview.Name;
                    scene.Brand = UIKit.UpperTr(preview.Brand);
                    scene.Tier = (int)preview.Tier;
                    scene.Worth = worth;
                    scene.WorthLabel = _count > 1 ? "TANESİ" : "DEĞERİ";
                    scene.Gain = (worth - q.UnitCost) * _count;
                }
                if (countText != null) countText.text = _count + " adet";
                var hand = factory ? q.Ok ? ActionResult.Success() : ActionResult.Fail(q.Problem) : g.CanAssemble(_draft);
                UIKit.SetInteractable(self, hand.Ok);
                UIKit.SetInteractable(go, q.Ok && max > 0);
                problem.text = !q.Ok ? q.Problem : !hand.Ok ? hand.Message : max <= 0 ? "Ustanın sırası dolu ama kendin toplayabilirsin."
                    : !scene.NoQuote && scene.Gain < 0 ? "Masrafı değerinden fazla: birbirine yakışan ya da kutundaki parçaları seç."
                    : q.StockCost > 0 ? "Kutudaki parçalar kullanılacak, eksikler sipariş edilecek." : "Parçalar sipariş edilecek.";
                problem.color = q.Ok && hand.Ok && scene.Gain >= 0 ? Theme.TextMuted : Theme.Warning;
            };
            scene.Changed = refresh;
            scene.Rename = () => AskDesignName(scene.Title, text =>
            {
                name = text;
                refresh();
            });
            refresh();
            MiniHost.Create(area, scene, MiniPlay.AreaWidth, 1280f, 2100f, true, true);

            var x = UIKit.MakeRoundButton(area, "x", Close, 100f);
            var rt = (RectTransform)x.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(80f, -78f - top);
        }

        /// <summary>Tasarımın adını sorar.</summary>
        private void AskDesignName(string current, Action<string> done)
        {
            var modal = Modal.Open(Ui.OverlayLayer, "Saatinin adı");
            UIKit.MakeLabel(modal.Body, "Vitrinde ve faturada bu isim yazacak.", 32, Theme.TextSoft, TextAnchor.MiddleCenter);
            var input = UIKit.MakeInput(modal.Body, current, "Örn: Boğaz Mavisi", Crafting.MaxNameLength);
            var row = UIKit.MakeRow(modal.Body, 20f, true);
            UIKit.EqualWidth(UIKit.MakeButton(row, "Vazgeç", ButtonStyle.Dark, modal.Close, null, 110f, 34));
            UIKit.EqualWidth(UIKit.MakeButton(row, "Tamam", ButtonStyle.Gold, () =>
            {
                string text = string.IsNullOrWhiteSpace(input.text) ? null : Crafting.CleanName(input.text);
                modal.Close();
                done(text);
            }, "check", 110f, 34));
        }

        /// <summary>Seçilen parçaları elle topla: atölyede saat hemen biter; fabrikada numunedir, kalanı bant yapar.</summary>
        private void Assemble(string[] parts, int count, string name)
        {
            var g = Game;
            var ui = Ui;
            var watch = MiniWatch.Parted(g.PreviewModel(Site, parts, name));
            if (watch == null) return;
            SceneGame.OpenScored(ui.OverlayLayer, Site == CraftSite.Atolye ? "Saatini Topla" : "Numuneyi Topla", new MiniAssemble(watch, Environment.TickCount),
                score =>
                {
                    if (Site == CraftSite.Atolye) return g.AssembleCraft(parts, score, name);
                    int bonus = Crafting.HandBonus(score);
                    var r = g.OrderCraft(Site, parts, count, false, bonus, name);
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
