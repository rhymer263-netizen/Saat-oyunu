using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    // Rozetler: ödülü bekleyen madalyalar, az kalanlar ve madalya dolabı. Madalyanın madeni ödülün büyüklüğüne göre
    // (AchievementDef.Metal); resimler Art/Phone/madalya_*. Ana menüdeki Başarımlar listesi ayrıdır (AchievementCards).
    public sealed partial class PhoneScreen
    {
        private const int MedalColumns = 3;
        private const float MedalAspect = 400f / 320f;
        private static readonly string[] MetalNames = { "Bronz", "Gümüş", "Altın", "Elmas" };
        private static readonly string[] MetalArt = { "bronz", "gumus", "altin", "elmas" };
        private static readonly Color[] MetalColors = { Theme.Hex(0xE0A070), Theme.Hex(0xD5DCE4), Theme.Hex(0xF6C945), Theme.Hex(0x8FE3EE) };
        private static readonly Color[] MetalInk = { Theme.Hex(0x4A2510), Theme.Hex(0x39424E), Theme.Hex(0x5A3A08), Theme.Hex(0x0F4256) };

        private void BuildBadges(ScreenHost host, RectTransform area)
        {
            var g = Game;
            var s = g.State;
            var list = host.MakeScrollIn(area, 24f, 40f, 20f, 26);
            var earned = new List<AchievementDef>();
            var waiting = new List<AchievementDef>();
            var locked = new List<AchievementDef>();
            foreach (var a in Achievements.All)
            {
                if (!s.achievements.Contains(a.Id)) locked.Add(a);
                else
                {
                    earned.Add(a);
                    if (!g.IsClaimed(a.Id)) waiting.Add(a);
                }
            }
            locked.Sort((x, y) => Part(y).CompareTo(Part(x)));

            MedalSummary(list, earned);

            if (waiting.Count > 0)
            {
                AdHeading(list, "Ödülün hazır");
                if (waiting.Count > 1)
                    UIKit.MakeButton(list, "HEPSİNİ AL  ·  " + waiting.Count + " ödül", ButtonStyle.Green, Act(g.ClaimAllAchievements), "gift", 104f, 34);
                foreach (var a in waiting) WaitingCard(list, a);
            }

            var close = locked.FindAll(a => !a.IsSingleStep && a.Progress(s) > 0);
            if (close.Count > 0)
            {
                AdHeading(list, "Az kaldı");
                var card = Card(list, 24, 22f);
                for (int i = 0; i < close.Count && i < 3; i++) CloseRow(card, close[i]);
            }

            AdHeading(list, "Madalya dolabın");
            var all = new List<AchievementDef>(earned);
            all.AddRange(locked);
            RectTransform shelf = null;
            for (int i = 0; i < all.Count; i++)
            {
                if (i % MedalColumns == 0) shelf = Shelf(list);
                MedalCell(shelf, all[i]);
            }
            for (int i = all.Count; i % MedalColumns != 0; i++) UIKit.EqualWidth(UIKit.MakeRect("Empty", shelf));
        }

        /// <summary>Hedefin ne kadarı tamam (0..1).</summary>
        private float Part(AchievementDef a) => a.Progress(Game.State) / (float)a.Target;

        /// <summary>Halka gösterge, kaç rozetin olduğu ve hangi madenden kaç madalya aldığın.</summary>
        private void MedalSummary(RectTransform list, List<AchievementDef> earned)
        {
            int total = Achievements.All.Count;
            var card = Card(list, 26, 20f);
            var row = UIKit.MakeRow(card, 28f);
            Ring(row, earned.Count / (float)total, Theme.GoldLight, "trophy", 176f);
            var col = BigNumber(row, "Kazandığın rozetler", earned.Count + " / " + total, Color.white, 58);
            Wrapped(col, earned.Count == total ? "Dolap tamam: çarşının efsanesisin!" : "Her rozetin bir para ödülü var, kiminin itibarı da.", 25, Theme.TextSoft);
            var counts = new int[MetalNames.Length];
            foreach (var a in earned) counts[(int)a.Metal]++;
            var metals = UIKit.MakeRow(card, 12f, true);
            for (int i = 0; i < counts.Length; i++)
            {
                var box = UIKit.MakePanel(metals, AdInner, 20f, "Metal");
                UIKit.EqualWidth(box);
                UIKit.VStack(box.gameObject, 0f, 0, TextAnchor.MiddleCenter).padding = new RectOffset(4, 4, 12, 12);
                UIKit.MakeBold(box.transform, counts[i].ToString(), 38, counts[i] > 0 ? MetalColors[i] : Theme.TextDim, TextAnchor.MiddleCenter);
                UIKit.MakeLabel(box.transform, MetalNames[i], 24, Theme.TextMuted, TextAnchor.MiddleCenter);
            }
        }

        private void WaitingCard(RectTransform list, AchievementDef a)
        {
            var card = Card(list, 20, 0f);
            var row = UIKit.MakeRow(card, 20f);
            var medal = Medal(row, a, true, 116f);
            UIKit.FixedSize(medal.gameObject, 116f, 116f * MedalAspect);
            var col = UIKit.MakeColumn(row, 4f);
            UIKit.MakeBold(col, a.Name, 32, Color.white).horizontalOverflow = HorizontalWrapMode.Wrap;
            Wrapped(col, a.Description, 24, Theme.TextMuted);
            UIKit.MakeBold(col, a.RewardText, 27, Theme.PositiveText);
            string id = a.Id;
            var b = UIKit.MakeButton(row, "AL", ButtonStyle.Green, () => Ui.Report(Game.ClaimAchievement(id)), "gift", 104f, 34);
            UIKit.FixedSize(b.gameObject, 178f, 104f);
        }

        private void CloseRow(RectTransform card, AchievementDef a)
        {
            var row = UIKit.MakeRow(card, 20f);
            var medal = Medal(row, a, false, 92f);
            UIKit.FixedSize(medal.gameObject, 92f, 92f * MedalAspect);
            var col = UIKit.MakeColumn(row, 6f);
            var top = UIKit.MakeRow(col, 12f);
            var name = UIKit.MakeBold(top, a.Name, 29, Color.white);
            UIKit.SetLayout(name.gameObject, flexibleWidth: 1f);
            UIKit.MakeBold(top, a.ProgressText(Game.State), 25, Theme.GoldLight, TextAnchor.MiddleRight);
            Progress(col, Part(a), Theme.GoldLight);
            Wrapped(col, a.Description + " Ödül: " + a.RewardText, 24, Theme.TextMuted);
        }

        /// <summary>Dolabın bir rafı: kadife arka, altında ahşap.</summary>
        private static RectTransform Shelf(RectTransform list)
        {
            var back = UIKit.MakePanel(list, Theme.Hex(0x3A1826), 26f, "Shelf");
            back.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            UIKit.VStack(back.gameObject, 0f);
            var row = UIKit.MakeRow(back.transform, 0f, true, TextAnchor.UpperCenter);
            row.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(8, 8, 0, 14);
            var wood = UIKit.MakeImage(back.transform, null, Theme.Hex(0xA8703E), "Wood");
            UIKit.SetLayout(wood.gameObject, minHeight: 16f, preferredHeight: 16f);
            var edge = UIKit.MakeImage(back.transform, null, Theme.Hex(0x6E4426), "WoodEdge");
            UIKit.SetLayout(edge.gameObject, minHeight: 10f, preferredHeight: 10f);
            return row;
        }

        private void MedalCell(RectTransform shelf, AchievementDef a)
        {
            bool open = Game.State.achievements.Contains(a.Id);
            var cell = UIKit.MakeImage(shelf, null, new Color(0f, 0f, 0f, 0f), "Medal");
            UIKit.EqualWidth(cell);
            UIKit.VStack(cell.gameObject, 4f, 0, TextAnchor.UpperCenter);
            var box = UIKit.MakeRect("Picture", cell.transform);
            UIKit.SetLayout(box.gameObject, minHeight: 172f * MedalAspect, preferredHeight: 172f * MedalAspect);
            UIKit.Place(Medal(box, a, open, 172f), 172f, 172f * MedalAspect);
            var name = UIKit.MakeBold(cell.transform, a.Name, 24, open ? Color.white : Theme.Hex(0xA58C94), TextAnchor.UpperCenter);
            name.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.SetLayout(name.gameObject, minHeight: 62f, preferredHeight: 62f);
            UIKit.AddButton(cell, () => ShowMedal(a));
        }

        /// <summary>Madalya: madenin resmi, ortasında başarımın simgesi; kazanılmamışsa kararmış.</summary>
        private static RectTransform Medal(Transform parent, AchievementDef a, bool open, float width)
        {
            var art = UIKit.MakeArt(parent, "Phone/madalya_" + (open ? MetalArt[(int)a.Metal] : "kilit"), "Medal");
            float icon = width * 0.33f;
            var ic = UIKit.MakeIcon(art.transform, a.Icon, icon, open ? MetalInk[(int)a.Metal] : Theme.Hex(0x6A606F));
            UIKit.Set(ic.rectTransform, new Vector2(0.5f, 1f - 246f / 400f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(icon, icon));
            return art.rectTransform;
        }

        private void ShowMedal(AchievementDef a)
        {
            var g = Game;
            bool open = g.State.achievements.Contains(a.Id), claimed = g.IsClaimed(a.Id);
            var modal = Modal.Open(Ui.OverlayLayer, a.Name);
            var box = UIKit.MakeRect("Picture", modal.Body);
            UIKit.SetLayout(box.gameObject, minHeight: 300f * MedalAspect, preferredHeight: 300f * MedalAspect);
            UIKit.Place(Medal(box, a, open, 300f), 300f, 300f * MedalAspect);
            var about = UIKit.MakeLabel(modal.Body, a.Description, 32, Theme.Text, TextAnchor.MiddleCenter);
            about.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.MakeBold(modal.Body, MetalNames[(int)a.Metal] + " madalya  ·  Ödül: " + a.RewardText, 27, open && !claimed ? Theme.PositiveText : Theme.TextSoft,
                TextAnchor.MiddleCenter).horizontalOverflow = HorizontalWrapMode.Wrap;
            if (!open && !a.IsSingleStep)
            {
                Progress(modal.Body, Part(a), Theme.GoldLight);
                UIKit.MakeBold(modal.Body, a.ProgressText(g.State), 28, Theme.GoldLight, TextAnchor.MiddleCenter);
            }
            else if (open)
                UIKit.MakeLabel(modal.Body, claimed ? "Kazandın, ödülünü de aldın." : "Kazandın! Ödülün seni bekliyor.", 26, Theme.PositiveText, TextAnchor.MiddleCenter);
            if (open && !claimed)
                UIKit.MakeButton(modal.Body, "ÖDÜLÜ AL", ButtonStyle.Green, () =>
                {
                    modal.Close();
                    Ui.Report(g.ClaimAchievement(a.Id));
                }, "gift", 104f, 34);
            UIKit.MakeButton(modal.Body, "Kapat", ButtonStyle.Dark, modal.Close, null, 96f, 32);
        }
    }
}
