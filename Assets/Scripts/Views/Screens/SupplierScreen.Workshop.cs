using System;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Toptancının Atölye sekmesi: raftaki malzemeye dokununca sepete düşer, kasada hepsi bir seferde ödenir. Soldaki
    /// levhalardan aletler alınır. Bakım penceresinden "MALZEME YOK" ile gelince o saatin malzemesi sepette hazır bekler ve
    /// "BAKIMA DÖN" ile aynı saatin bakımına geri dönülür.
    /// </summary>
    public sealed partial class SupplierScreen
    {
        private const int MaxQuantity = 99;

        // Bakım penceresinden gelince sepete konacak malzeme (-1: yok); dönülecek saat (0: yok)
        private static int _openSupply = -1;
        private static int _returnWatchId;
        private static GameUI.Place _returnPlace = GameUI.Place.Cabinet;

        private readonly int[] _basket = new int[Repairs.SupplySlots];
        private int _supply = -1; // seçili malzeme

        /// <summary>Bakım penceresinden: atölye rafına git, saatin kalitesinde malzeme sepete konmuş olsun.</summary>
        public static void OpenForRepair(GameUI ui, WatchDefect defect, int grade, int watchId, GameUI.Place from)
        {
            CurrentTab = Tab.Workshop;
            _openSupply = Repairs.SupplySlot(defect, Mathf.Clamp(grade, 0, Repairs.SupplyGrades - 1));
            _returnWatchId = watchId;
            _returnPlace = from;
            ui.GoTo(GameUI.Place.Supplier);
        }

        /// <summary>Bakımına dönülecek saat (hâlâ vitrinde, servis rafında ya da atölyede ve kusurluysa).</summary>
        private WatchItem ReturnWatch()
        {
            if (_returnWatchId == 0) return null;
            var w = Game.FindWorkbenchWatch(_returnWatchId);
            return w != null && w.defects != 0 ? w : null;
        }

        private void ReturnToRepair()
        {
            int id = _returnWatchId;
            _returnWatchId = 0;
            RepairWorkshop.Return(Ui, id, _returnPlace);
        }

        private static WatchDefect KindOf(int slot) => Repairs.All[slot / Repairs.SupplyGrades].Defect;

        private MiniVenue Shelves()
        {
            var g = Game;
            var shelves = new MiniSupply(Vendor, _basket, Environment.TickCount);
            shelves.Picked = slot =>
            {
                _supply = slot;
                var defect = KindOf(slot);
                if (g.CanDoRepair(defect)) Put(1);
                else
                {
                    // Aleti olmayan işin malzemesi yanlışlıkla sepete düşmesin: önce uyar, isterse + ile alır
                    shelves.Say("Bunu kullanmak için önce " + Repairs.ToolFor(defect).Name + " lazım!", "annoyed");
                    Sfx.Play(Sfx.Kind.Buzz, 0.4f);
                    Ui.RefreshNow();
                }
            };
            shelves.ToolPicked = OpenTool;
            shelves.GiftPicked = BuyGifts;
            int missing = g.MissingSupplies().Count;
            shelves.Say(ReturnWatch() != null ? "Malzemen sepette. Öde, saatin başına dön!"
                : missing > 0 ? "Vitrininde bakım bekleyen saat var. Eksiklerini işaretledim!" : "Raftan dokun, sepete at. Ustaya vereceğinin yarısına gelir!");
            return shelves;
        }

        /// <summary>Seçili malzemeden sepete ekler (ya da çıkarır).</summary>
        private void Put(int by)
        {
            int n = Mathf.Clamp(_basket[_supply] + by, 0, MaxQuantity);
            if (n == _basket[_supply]) return;
            _basket[_supply] = n;
            if (by > 0) (_scene as MiniSupply)?.Drop(_supply);
            else Sfx.Play(Sfx.Kind.Click, 0.5f);
            Ui.RefreshNow();
        }

        /// <summary>Vitrindeki bakımlara yetecek kadar malzemeyi sepete koyar.</summary>
        private void PutMissing()
        {
            foreach (var n in Game.MissingSupplies())
            {
                int slot = Repairs.SupplySlot(n.Defect, n.Grade);
                if (_basket[slot] >= n.Count) continue;
                _basket[slot] = Math.Min(MaxQuantity, n.Count);
                (_scene as MiniSupply)?.Drop(slot);
                _supply = slot;
            }
            Ui.RefreshNow();
        }

        private void Pay()
        {
            var r = Game.BuySupplies(_basket);
            Ui.Report(r);
            if (!r.Ok) return;
            Array.Clear(_basket, 0, _basket.Length);
            var shelves = _scene as MiniSupply;
            if (shelves != null)
            {
                shelves.Pay();
                shelves.Say(ReturnWatch() != null ? "Hadi saatin başına, soğutma!" : "Bereket versin! Ellerine sağlık.");
            }
            Ui.RefreshNow();
        }

        private void BuyGifts()
        {
            var g = Game;
            var modal = Modal.Open(Ui.OverlayLayer, "Hediye kutusu", "gift");
            UIKit.MakeLabel(modal.Body, "Hediye arayan müşteriye sattıktan sonra paket yap: saatin fiyatının %6'sı kadar fazladan öder " +
                                        "(en az 30 TL). Özel günlerden önce stok yap!", 30, Theme.TextSoft).horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.MakeInfoRow(modal.Body, "Stokta", g.State.giftBoxes + " kutu", Theme.TextWarm);
            var buy = UIKit.MakeButton(modal.Body, ShopGame.GiftBoxPack + " KUTU AL  ·  " + Money.Format(ShopGame.GiftBoxPackCost), ButtonStyle.Gold, () =>
            {
                var r = g.BuyGiftBoxes();
                modal.Close();
                Ui.Report(r);
                if (r.Ok) (_scene as MiniSupply)?.GiftBought();
                Ui.RefreshNow();
            }, "coin", 108f, 36);
            UIKit.SetInteractable(buy, g.State.money >= ShopGame.GiftBoxPackCost);
            UIKit.MakeButton(modal.Body, "Kapat", ButtonStyle.Dark, modal.Close, "x", 90f, 32);
        }

        // ------------------------------------------------------------------
        //  Panel

        private void SupplyPanel(RectTransform panel)
        {
            var g = Game;
            var missing = g.MissingSupplies();
            if (_supply < 0) _supply = missing.Count > 0 ? Repairs.SupplySlot(missing[0].Defect, missing[0].Grade) : 0;
            var shelves = _scene as MiniSupply;
            if (shelves != null) shelves.Selected = _supply;
            var defect = KindOf(_supply);
            int grade = _supply % Repairs.SupplyGrades;
            int stock = g.SupplyCount(defect, grade), waiting = g.WatchesNeeding(defect, grade), inBasket = _basket[_supply];
            var color = Theme.TierColor((WatchTier)grade);

            // Seçili malzeme ve adet
            var row = UIKit.MakeRow(panel, 14f);
            var frame = UIKit.MakePanel(row, Theme.WithAlpha(color, 0.18f), 22f, "Goods");
            UIKit.MakeOutline(frame.transform, color, 22f);
            UIKit.FixedSize(frame.gameObject, 108f, 108f);
            UIKit.Place(SupplyArt.Draw(frame.transform, defect, 92f, color), 92f, 92f);
            var col = UIKit.MakeColumn(row, 2f);
            var name = UIKit.MakeBold(col, Repairs.SupplyGradeName(grade) + " " + Repairs.SupplyShortName(defect), 34, Theme.TextWarm);
            UIKit.AddShadow(name);
            UIKit.MakeLabel(col, Catalog.TierName((WatchTier)grade) + " saate  ·  tanesi " + Money.Format(Repairs.SupplyPrice(defect, grade)), 24, Theme.TextSoft);
            UIKit.MakeBold(col, "Stokta " + stock + (waiting > stock ? "  ·  " + (waiting - stock) + " eksik" : waiting > 0 ? "  ·  yetiyor" : ""), 24,
                waiting > stock ? Theme.Warning : stock > 0 ? Theme.PositiveText : Theme.TextMuted);
            var minus = UIKit.MakeRoundButton(row, "minus", () => Put(-1), 88f);
            UIKit.SetInteractable(minus, inBasket > 0);
            var num = UIKit.MakeBold(row, inBasket.ToString(), 50, Theme.Text, TextAnchor.MiddleCenter);
            UIKit.SetLayout(num.gameObject, minWidth: 76f, preferredWidth: 76f);
            var plus = UIKit.MakeRoundButton(row, "plus", () => Put(1), 88f);
            UIKit.SetInteractable(plus, inBasket < MaxQuantity);

            // Kısayollar
            int count = 0, lacking = 0;
            foreach (int n in _basket) count += n;
            foreach (var n in missing) lacking += Math.Max(0, n.Count - _basket[Repairs.SupplySlot(n.Defect, n.Grade)]);
            var tools = UIKit.MakeRow(panel, 12f, true);
            Small(tools, lacking > 0 ? "EKSİKLERİ KOY (" + lacking + ")" : "EKSİK YOK", "check", lacking > 0 ? ButtonStyle.Blue : ButtonStyle.Dark, lacking > 0, PutMissing, 1.4f);
            Small(tools, "BOŞALT", "x", ButtonStyle.Dark, count > 0, () =>
            {
                Array.Clear(_basket, 0, _basket.Length);
                Ui.RefreshNow();
            }, 1f);
            Small(tools, "NADİR ALET", "star", ButtonStyle.Dark, true, OpenRareTools, 1.15f);

            // Kasa
            long total = ShopGame.BasketCost(_basket);
            var pay = UIKit.MakeRow(panel, 14f, true);
            var back = ReturnWatch();
            if (back != null)
            {
                bool ready = count == 0;
                var ret = UIKit.MakeButton(pay, "BAKIMA DÖN", ready ? ButtonStyle.Green : ButtonStyle.Dark, ReturnToRepair, "wrench", 116f, 32, back.Model.Name);
                UIKit.SetLayout(ret.gameObject, preferredWidth: 0f, flexibleWidth: 1f);
            }
            var buy = UIKit.MakeButton(pay, count > 0 ? "KASADA ÖDE  ·  " + Money.Format(total) : "SEPET BOŞ", ButtonStyle.Gold, Pay, "coin", 116f, back != null ? 30 : 38,
                count == 0 ? "raftaki malzemeye dokun" : g.State.money >= total ? count + " parça" : "kasada yeterli para yok");
            UIKit.SetLayout(buy.gameObject, preferredWidth: 0f, flexibleWidth: 1.4f);
            UIKit.SetInteractable(buy, count > 0 && g.State.money >= total);
        }

        private static void Small(RectTransform row, string label, string icon, ButtonStyle style, bool on, Action act, float weight)
        {
            var b = UIKit.MakeButton(row, label, style, act, icon, 82f, 26);
            UIKit.SetLayout(b.gameObject, preferredWidth: 0f, flexibleWidth: weight);
            UIKit.SetInteractable(b, on);
        }

        // ------------------------------------------------------------------
        //  Aletler

        private void OpenTool(ToolDef tool)
        {
            var g = Game;
            bool owned = g.HasTool(tool.Id);
            bool unlocked = owned || g.ToolUnlocked(tool);
            var modal = Modal.Open(Ui.OverlayLayer, tool.Name, unlocked ? tool.Icon : "lock");
            UIKit.MakeLabel(modal.Body, tool.Description, 30, Theme.TextSoft, TextAnchor.MiddleCenter);
            var repair = Repairs.Get(tool.Defect);
            UIKit.MakeLabel(modal.Body, owned ? "Atölyende: " + repair.Name.ToLowerInvariant() + " yapabilirsin."
                    : "Açtığı bakım: " + repair.Name.ToLowerInvariant() + " (" + repair.DefectName.ToLowerInvariant() + " saatler)",
                26, owned ? Theme.PositiveText : Theme.TextMuted, TextAnchor.MiddleCenter, FontStyle.Bold);
            if (!unlocked)
            {
                UIKit.MakeWarning(modal.Body, "Tecrübe gerekli: önce " + g.ToolNeedText(tool) + " yap.", Theme.Warning, "lock");
                NeedBars(g, modal.Body, tool);
            }
            if (!owned)
            {
                var can = g.CanBuyTool(tool.Id);
                var buy = UIKit.MakeButton(modal.Body, "ALETİ AL  ·  " + Money.Format(tool.Cost), ButtonStyle.Gold, () =>
                {
                    modal.Close();
                    Ui.Report(g.BuyTool(tool.Id));
                }, "coin", 100f, 34);
                UIKit.SetInteractable(buy, can.Ok);
                if (!can.Ok && unlocked && !string.IsNullOrEmpty(can.Message))
                    UIKit.MakeWarning(modal.Body, can.Message, Theme.TextMuted, "info");
            }
            UIKit.MakeButton(modal.Body, "Kapat", ButtonStyle.Dark, modal.Close, "x", 90f, 32);
        }

        /// <summary>Aletin tecrübe şartları için ilerleme çubukları (ör. Temizlik 2/4).</summary>
        internal static void NeedBars(ShopGame g, Transform parent, ToolDef tool)
        {
            foreach (var n in tool.Needs)
            {
                int done = Mathf.Min(n.Count, g.RepairsDone(n.Defect));
                var row = UIKit.MakeRow(parent, 12f);
                UIKit.MakeIcon(row, Repairs.Get(n.Defect).Icon, 34f, done >= n.Count ? Theme.PositiveText : Theme.GoldLight);
                var name = UIKit.MakeBold(row, Repairs.Get(n.Defect).Name, 24, Theme.TextSoft);
                UIKit.SetLayout(name.gameObject, minWidth: 230f, preferredWidth: 230f);
                var track = UIKit.MakePanel(row, new Color(0f, 0f, 0f, 0.35f), 12f, "Track");
                UIKit.SetLayout(track.gameObject, minHeight: 24f, preferredHeight: 24f, preferredWidth: 0f, flexibleWidth: 1f);
                var fill = UIKit.MakePanel(track.transform, done >= n.Count ? Theme.Positive : Theme.Gold, 12f, "Fill");
                fill.rectTransform.anchorMin = Vector2.zero;
                fill.rectTransform.anchorMax = new Vector2(n.Count > 0 ? done / (float)n.Count : 1f, 1f);
                fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
                UIKit.MakeBold(row, done + " / " + n.Count, 24, done >= n.Count ? Theme.PositiveText : Theme.Text, TextAnchor.MiddleRight);
            }
        }

        /// <summary>Satılmayan, sadece Hikmet Usta'nın sınavından kazanılan aletler.</summary>
        private void OpenRareTools()
        {
            var g = Game;
            var modal = Modal.Open(Ui.OverlayLayer, "Nadir aletler", "star");
            UIKit.MakeLabel(modal.Body, "Bunlar satılmaz! Hikmet Usta ayda bir uğrar; sınavını 3 yıldızla geçersen hediye eder.", 28, Theme.TextSoft)
                .horizontalOverflow = HorizontalWrapMode.Wrap;
            foreach (var t in Contests.RareTools)
            {
                bool owned = g.State.rareTools.Contains(t.Id);
                var row = UIKit.MakeRow(modal.Body, 16f);
                UIKit.MakeIcon(row, owned ? t.Icon : "lock", 52f, owned ? Theme.Positive : Theme.TextDim);
                var col = UIKit.MakeColumn(row, 0f, 1f);
                UIKit.MakeBold(col, t.Name + (owned ? "  ·  ATÖLYENDE" : ""), 28, owned ? Theme.PositiveText : Theme.TextSoft);
                UIKit.MakeLabel(col, t.Description, 24, Theme.TextMuted).horizontalOverflow = HorizontalWrapMode.Wrap;
            }
            UIKit.MakeButton(modal.Body, "Kapat", ButtonStyle.Dark, modal.Close, "x", 90f, 32);
        }
    }

    /// <summary>
    /// Atölye malzemelerinin basit çizimleri (yuvarlak köşeli kutulardan): temizlik solüsyonu şişesi, polisaj pastası
    /// tüpü, yedek kayış ve parça kutusu. accent: kalitenin rengi (kapak, etiket, toka).
    /// </summary>
    internal static class SupplyArt
    {
        private static readonly Color Shadow = new Color(0f, 0f, 0f, 0.28f);

        /// <summary>size x size kare içinde çizer (ebeveynin ortasına; yerleştirmeyi çağıran yapar).</summary>
        public static RectTransform Draw(Transform parent, WatchDefect defect, float size, Color accent)
        {
            var root = UIKit.MakeRect("SupplyArt", parent);
            UIKit.Place(root, size, size);
            float s = size / 200f; // çizimler 200 birimlik kareye göre
            switch (defect)
            {
                case WatchDefect.Kirli:
                    Bottle(root, s, accent);
                    break;
                case WatchDefect.Cizik:
                    Tube(root, s, accent);
                    break;
                case WatchDefect.KayisEski:
                    Strap(root, s, accent);
                    break;
                default:
                    PartsBox(root, s, accent);
                    break;
            }
            return root;
        }

        private static Image Box(Transform parent, Color color, float radius, float w, float h, float x, float y, float s,
            float rotation = 0f)
        {
            var img = UIKit.MakePanel(parent, color, radius * s, "Part");
            UIKit.Place(img.rectTransform, w * s, h * s, x * s, y * s);
            if (rotation != 0f) img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, rotation);
            return img;
        }

        private static Image Dot(Transform parent, Color color, float w, float h, float x, float y, float s)
        {
            var img = UIKit.MakeCircle(parent, color, "Dot");
            UIKit.Place(img.rectTransform, w * s, h * s, x * s, y * s);
            return img;
        }

        private static RectTransform Group(Transform parent, float s, float rotation)
        {
            var g = UIKit.MakeRect("Group", parent);
            UIKit.Place(g, 200f * s, 200f * s);
            g.localRotation = Quaternion.Euler(0f, 0f, rotation);
            return g;
        }

        private static void Icon(Transform parent, string icon, float size, Color color, float x, float y, float s)
        {
            var ic = UIKit.MakeIcon(parent, icon, size * s, color);
            UIKit.Place(ic.rectTransform, size * s, size * s, x * s, y * s);
        }

        /// <summary>Püskürtmeli temizlik solüsyonu şişesi.</summary>
        private static void Bottle(RectTransform root, float s, Color accent)
        {
            var glass = new Color(0.78f, 0.9f, 0.95f, 0.55f);
            Dot(root, Shadow, 130f, 24f, 0f, -92f, s);
            Box(root, glass, 26f, 104f, 124f, 0f, -28f, s);
            Box(root, Theme.Hex(0x49A8D8), 20f, 90f, 80f, 0f, -45f, s);
            Box(root, glass, 14f, 72f, 30f, 0f, 38f, s);
            Box(root, glass, 6f, 36f, 26f, 0f, 58f, s);
            Box(root, accent, 8f, 50f, 26f, 0f, 78f, s);
            Box(root, accent, 4f, 34f, 12f, 34f, 84f, s);
            Box(root, Theme.Hex(0x3A3A3A), 4f, 12f, 34f, 14f, 58f, s, -18f);
            Box(root, Theme.Cream, 6f, 84f, 48f, 0f, -26f, s);
            Box(root, accent, 3f, 84f, 8f, 0f, -46f, s);
            Icon(root, "sparkle", 30f, accent, 0f, -22f, s);
            Box(root, new Color(1f, 1f, 1f, 0.45f), 5f, 10f, 84f, -38f, -24f, s);
        }

        /// <summary>Polisaj pastası tüpü.</summary>
        private static void Tube(RectTransform root, float s, Color accent)
        {
            Dot(root, Shadow, 160f, 22f, 0f, -72f, s);
            var g = Group(root, s, -22f);
            Box(g, Theme.Hex(0xE4E7EB), 14f, 128f, 54f, -10f, 0f, s);
            Box(g, Theme.Hex(0xB8BEC6), 7f, 128f, 14f, -10f, -20f, s);
            Box(g, Theme.Hex(0xA4ABB4), 4f, 16f, 62f, -80f, 0f, s);
            Box(g, Theme.Hex(0x8C939C), 1f, 3f, 58f, -84f, 0f, s);
            Box(g, Theme.Hex(0x8C939C), 1f, 3f, 58f, -76f, 0f, s);
            Box(g, Theme.Hex(0xC9CED5), 8f, 20f, 40f, 62f, 0f, s);
            Box(g, accent, 8f, 30f, 42f, 85f, 0f, s);
            Box(g, accent, 4f, 54f, 54f, -16f, 0f, s);
            Icon(g, "star", 26f, Color.white, -16f, 0f, s);
            Box(g, new Color(1f, 1f, 1f, 0.5f), 4f, 104f, 7f, -10f, 15f, s);
            Dot(root, Theme.Hex(0xF2EEE4), 36f, 20f, 56f, -58f, s);
        }

        /// <summary>Tokalı deri yedek kayış.</summary>
        private static void Strap(RectTransform root, float s, Color accent)
        {
            Dot(root, Shadow, 150f, 20f, 0f, -90f, s);
            var g = Group(root, s, 28f);
            var leather = Theme.Hex(0x8B5A2E);
            Box(g, leather, 24f, 54f, 192f, 0f, -6f, s);
            var stitch = UIKit.MakeRect("Stitch", g);
            UIKit.Place(stitch, 40f * s, 176f * s, 0f, -6f * s);
            UIKit.MakeOutline(stitch, new Color(0.88f, 0.75f, 0.55f, 0.75f), 18f * s);
            for (int i = 0; i < 3; i++) Dot(g, Theme.Hex(0x3B2414), 11f, 11f, 0f, -34f - i * 22f, s);
            Box(g, Theme.Hex(0x6E4422), 4f, 62f, 14f, 0f, 42f, s);
            var buckle = UIKit.MakeRect("Buckle", g);
            UIKit.Place(buckle, 76f * s, 38f * s, 0f, 72f * s);
            UIKit.MakeOutline(buckle, accent, 10f * s, "Frame", true);
            Box(g, accent, 2f, 6f, 34f, 0f, 72f, s);
            Box(g, new Color(1f, 1f, 1f, 0.18f), 4f, 8f, 150f, -16f, -10f, s);
        }

        /// <summary>Gözlü yedek parça kutusu (vidalar, dişliler, taşlar).</summary>
        private static void PartsBox(RectTransform root, float s, Color accent)
        {
            Dot(root, Shadow, 190f, 24f, 0f, -86f, s);
            Box(root, Theme.Hex(0x7C5A3A), 10f, 168f, 62f, 0f, 50f, s);
            Box(root, Theme.Hex(0x5F4229), 8f, 150f, 46f, 0f, 50f, s);
            Box(root, Theme.Hex(0x9A6B42), 12f, 178f, 114f, 0f, -26f, s);
            Box(root, Theme.Hex(0x3E2A1A), 8f, 158f, 84f, 0f, -18f, s);
            var steel = Theme.Hex(0xC7CDD4);
            var brass = Theme.Hex(0xD8B45A);
            var ruby = Theme.Hex(0xC0392B);
            for (int row = 0; row < 2; row++)
                for (int col = 0; col < 3; col++)
                {
                    float x = -52f + col * 52f, y = -2f - row * 36f;
                    Box(root, Theme.Hex(0x5A3D27), 6f, 46f, 32f, x, y, s);
                    int kind = (row * 3 + col) % 3;
                    if (kind == 0)
                    {
                        Dot(root, brass, 20f, 20f, x - 7f, y, s);
                        Dot(root, Theme.Hex(0x5A3D27), 7f, 7f, x - 7f, y, s);
                        Dot(root, steel, 12f, 12f, x + 11f, y + 3f, s);
                    }
                    else if (kind == 1)
                    {
                        Box(root, steel, 2f, 26f, 5f, x, y + 6f, s, 20f);
                        Box(root, steel, 2f, 26f, 5f, x + 2f, y - 4f, s, -10f);
                    }
                    else
                    {
                        Dot(root, ruby, 10f, 10f, x - 10f, y + 2f, s);
                        Dot(root, ruby, 10f, 10f, x + 2f, y - 4f, s);
                        Dot(root, ruby, 10f, 10f, x + 12f, y + 4f, s);
                    }
                }
            Box(root, accent, 4f, 72f, 18f, 0f, -70f, s);
            Box(root, new Color(1f, 1f, 1f, 0.15f), 6f, 160f, 8f, 0f, 28f, s);
        }
    }
}
