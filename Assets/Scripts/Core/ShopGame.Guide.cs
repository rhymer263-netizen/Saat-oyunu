namespace SaatOyunu.Core
{
    /// <summary>İlk günler rehberi: sıradaki küçük görev, uğranan yerler ve harçlıklar (Onboarding).</summary>
    public sealed partial class ShopGame
    {
        /// <summary>Rehber sürüyor mu (yalnız yeni oyunda açılır; bütün görevler bitince ya da kapatılınca söner).</summary>
        public bool GuideOn => State.guideOn;

        public bool GuideMarked(string mark) => State.guideMarks.Contains(mark);

        /// <summary>
        /// Şu anki görev: günü gelmiş, bitmemiş ve şu an yapılabilen ilk görev. Yapılmış ama ödülü alınmamış görev de
        /// döner (bkz. GuideReady). Bugünlük görev kalmadıysa null.
        /// </summary>
        public GuideQuest CurrentGuide
        {
            get
            {
                if (!State.guideOn || State.bankrupt) return null;
                foreach (var q in Onboarding.All)
                {
                    if (q.Day > State.day || State.guideDone.Contains(q.Id)) continue;
                    if (q.Done(this) || q.Can(this)) return q;
                }
                return null;
            }
        }

        /// <summary>Şu anki görev yapıldı, harçlığı bekliyor.</summary>
        public bool GuideReady
        {
            get
            {
                var q = CurrentGuide;
                return q != null && q.Done(this);
            }
        }

        /// <summary>Görevin harçlığını kasaya koyar ve sıradakine geçer.</summary>
        public ActionResult ClaimGuide()
        {
            var q = CurrentGuide;
            if (q == null || !q.Done(this)) return ActionResult.Fail("Görev daha bitmedi.");
            State.guideDone.Add(q.Id);
            State.money += q.Reward;
            State.today.other += q.Reward;
            // Yapılamadığı için atlanan görevler (ör. kirli saat hiç gelmedi) rehberi açık tutmasın
            if (State.guideDone.Count >= Onboarding.All.Count || LastGuideDone) State.guideOn = false;
            NotifyChanged();
            return ActionResult.Success("+" + Money.Format(q.Reward));
        }

        private bool LastGuideDone => State.guideDone.Contains(Onboarding.All[Onboarding.All.Count - 1].Id);

        /// <summary>Oyuncu bir yere uğradı ya da bir şeyi ilk kez yaptı (ekranlar açılırken bildirir).</summary>
        public void GuideVisit(string mark)
        {
            if (MarkGuide(mark)) NotifyChanged();
        }

        private bool MarkGuide(string mark)
        {
            if (!State.guideOn || State.guideMarks.Contains(mark)) return false;
            State.guideMarks.Add(mark);
            return true;
        }

        /// <summary>Rehberi kapatır (Ayarlar ya da şeritteki çarpı).</summary>
        public void StopGuide()
        {
            if (!State.guideOn) return;
            State.guideOn = false;
            NotifyChanged();
        }
    }
}
