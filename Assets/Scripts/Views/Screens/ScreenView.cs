using System;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>Sekmelerdeki ekranların ortak tabanı ve paylaşılan çizim parçaları.</summary>
    public abstract class ScreenView
    {
        protected readonly GameUI Ui;

        protected ScreenView(GameUI ui)
        {
            Ui = ui;
        }

        protected ShopGame Game => Ui.Game;

        /// <summary>
        /// Bu değer değişmediği sürece yeniden çizimde kaydırma konumu korunur.
        /// (Ör. yeni müşteri gelince değişir ve ekran en üste döner.)
        /// </summary>
        public virtual string StateKey => "";

        /// <summary>Ekranı verilen dikey listenin içine çizer.</summary>
        public abstract void Build(RectTransform list);

        // ------------------------------------------------------------------

        /// <summary>Bir eylemi çalıştırıp sonucunu bildirim olarak gösterir.</summary>
        protected Action Act(Func<ActionResult> action)
        {
            return () => Ui.Report(action());
        }

        protected static Text Title(Transform parent, string text)
        {
            return UIKit.MakeLabel(parent, text, Theme.FontTitle, Theme.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
        }

        protected static Text Hint(Transform parent, string text)
        {
            return UIKit.MakeLabel(parent, text, Theme.FontSmall, Theme.TextMuted);
        }

        protected static Text Warning(Transform parent, string text)
        {
            return UIKit.MakeLabel(parent, text, Theme.FontSmall, Theme.Warning, TextAnchor.MiddleLeft, FontStyle.Bold);
        }

        protected static RectTransform TierChip(Transform parent, WatchTier tier)
        {
            return UIKit.MakeChip(parent, UIKit.UpperTr(Catalog.TierName(tier)), Theme.TierColor(tier));
        }

        /// <summary>
        /// Saat ikonu + adı + sınıf/durum satırı. Sağ tarafa ek bilgi eklemek için dönen sütunu kullan.
        /// </summary>
        protected static RectTransform WatchHeader(Transform parent, WatchModel model, WatchCondition condition,
            float iconSize = 170f)
        {
            var row = UIKit.MakeRow(parent, 28f);
            WatchIcon.Create(row, model, iconSize);
            var info = UIKit.MakeColumn(row, 10f);
            UIKit.MakeLabel(info, model.FullName, Theme.FontLarge, Theme.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
            var chips = UIKit.MakeRow(info, 12f);
            TierChip(chips, model.Tier);
            UIKit.MakeChip(chips, Catalog.ConditionName(condition), Theme.SurfaceAlt, Theme.Text);
            return info;
        }

        /// <summary>"Markasız %60 · Ekonomik %40" biçiminde müşteri profili.</summary>
        protected static string TierMix(District district, int maxTier = Catalog.TierCount - 1)
        {
            var sb = new System.Text.StringBuilder();
            for (int t = 0; t < Catalog.TierCount; t++)
            {
                int pct = district.TierPercent(t);
                if (pct <= 0) continue;
                if (sb.Length > 0) sb.Append("  ·  ");
                bool blocked = t > maxTier;
                if (blocked) sb.Append("<color=#" + Theme.ToHtml(Theme.TextMuted) + ">");
                sb.Append(Catalog.TierName((WatchTier)t)).Append(" %").Append(pct);
                if (blocked) sb.Append(" (kilitli)</color>");
            }
            return sb.ToString();
        }
    }
}
