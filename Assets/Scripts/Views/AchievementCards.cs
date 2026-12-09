using System;
using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Rozet listesi (telefondaki Rozetler uygulaması ve ana menüdeki Başarımlar sayfası aynı listeyi çizer): üstte
    /// özet, sonra alınmamış ödüller, açılanlar ve kilitliler. Kilitli rozette ilerleme çubuğu ("7 / 25") görünür.
    /// </summary>
    public static class AchievementCards
    {
        private static readonly Color Locked = Theme.Hex(0x3A3540);

        /// <param name="card">Bir kart üretir (padding, spacing): ekranın kendi kart stili.</param>
        public static void Build(RectTransform list, GameUI ui, Func<RectTransform, int, float, RectTransform> card)
        {
            var g = ui.Game;
            var s = g.State;
            int unlocked = s.achievements.Count;
            int total = Achievements.All.Count;

            var top = card(list, 28, 10f);
            var row = UIKit.MakeRow(top, 18f);
            UIKit.MakeIcon(row, "trophy", 84f, Theme.GoldLight);
            var col = UIKit.MakeColumn(row, 0f, 1f);
            UIKit.MakeBold(col, unlocked + " / " + total + " rozet", 40, Theme.Text);
            int waiting = g.UnclaimedAchievements;
            UIKit.MakeLabel(col, waiting > 0 ? waiting + " rozetin ödülü seni bekliyor!" : "Rozet açılınca ödülünü buradan al.", 24,
                waiting > 0 ? Theme.PositiveText : Theme.TextMuted, TextAnchor.MiddleLeft, waiting > 0 ? FontStyle.Bold : FontStyle.Normal);
            Bar(top, unlocked / (float)Mathf.Max(1, total), Theme.Gold, 18f);

            // Önce alınmamış ödüller, sonra açılanlar, en sonda kilitliler (hedefe en yakın olan önce)
            var order = new List<AchievementDef>();
            foreach (var a in Achievements.All)
                if (s.achievements.Contains(a.Id) && !g.IsClaimed(a.Id)) order.Add(a);
            foreach (var a in Achievements.All)
                if (s.achievements.Contains(a.Id) && g.IsClaimed(a.Id)) order.Add(a);
            var locked = new List<AchievementDef>();
            foreach (var a in Achievements.All)
                if (!s.achievements.Contains(a.Id)) locked.Add(a);
            locked.Sort((x, y) => Closeness(y, s).CompareTo(Closeness(x, s)));
            order.AddRange(locked);

            foreach (var a in order)
            {
                bool open = s.achievements.Contains(a.Id);
                bool claimed = g.IsClaimed(a.Id);
                var c = card(list, 22, 10f);
                var r = UIKit.MakeRow(c, 18f);
                var badge = UIKit.MakeCircle(r, open ? Theme.Gold : Locked, "Badge");
                UIKit.FixedSize(badge.gameObject, 96f, 96f);
                var ic = UIKit.MakeIcon(badge.transform, open ? a.Icon : "lock", 56f, open ? Theme.OnGold : Theme.TextDim);
                UIKit.Place(ic.rectTransform, 56f, 56f);
                var info = UIKit.MakeColumn(r, 2f, 1f);
                UIKit.MakeBold(info, a.Name, 30, open ? Theme.Text : Theme.TextMuted);
                var d = UIKit.MakeLabel(info, a.Description, 22, Theme.TextMuted);
                d.horizontalOverflow = HorizontalWrapMode.Wrap;
                if (!string.IsNullOrEmpty(a.RewardText))
                    UIKit.MakeBold(info, "Ödül: " + a.RewardText, 22, open && !claimed ? Theme.PositiveText : Theme.TextDim);
                if (!open && !a.IsSingleStep)
                {
                    var p = UIKit.MakeRow(info, 12f);
                    var track = Bar(p, a.Progress(s) / (float)a.Target, Theme.Gold, 14f);
                    UIKit.SetLayout(track.gameObject, preferredWidth: 0f, flexibleWidth: 1f);
                    UIKit.MakeBold(p, a.ProgressText(s), 22, Theme.TextSoft, TextAnchor.MiddleRight);
                }
                if (open && !claimed)
                {
                    string id = a.Id;
                    UIKit.MakeButton(c, "ÖDÜLÜ AL", ButtonStyle.Green, () => ui.Report(g.ClaimAchievement(id)), "gift", 88f, 30);
                }
            }
        }

        /// <summary>Kilitli rozetin hedefe yakınlığı (0..1).</summary>
        private static float Closeness(AchievementDef a, GameState s) => a.Progress(s) / (float)a.Target;

        private static RectTransform Bar(Transform parent, float value, Color color, float height)
        {
            var track = UIKit.MakePanel(parent, Theme.Well, height * 0.5f, "Progress");
            UIKit.SetLayout(track.gameObject, minHeight: height, preferredHeight: height);
            var fill = UIKit.MakePanel(track.transform, color, height * 0.5f, "Fill");
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp(value, 0.04f, 1f), 1f);
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
            return track.rectTransform;
        }
    }
}
