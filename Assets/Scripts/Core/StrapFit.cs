using System;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Kayış değiştirme oyununun ölçüleri (400x560 saat çiziminin biriminde): kayış hangi modelin çizimi, kaç mm,
    /// pimin ucu kasanın neresinde. Atölyede yapılan saatte kayış ve kasa ayrı modellerden gelir.
    /// </summary>
    public sealed class StrapFit
    {
        /// <summary>Kayışın çizimi bu modelden (Art/StrapGame/&lt;kimlik&gt;_strap).</summary>
        public readonly string StrapId;
        /// <summary>Kayışın sol ve sağ kenarı.</summary>
        public readonly float X0, X1;
        /// <summary>Kayış başka saatten geliyorsa kasaya uysun diye enine ölçeği (yoksa 1).</summary>
        public readonly float Scale;
        /// <summary>Yıpranma katmanının (fx_strap) çizildiği en.</summary>
        public const float OverlayWidth = 124f;
        /// <summary>Kulp aralığı (mm), hep çift sayı.</summary>
        public readonly int Mm;
        /// <summary>Metal bilezik ya da hasır mı?</summary>
        public readonly bool Metal;

        /// <summary>İç ucu kasanın ortasına kadar giren uzun kayış mı (üçgen kasa)?</summary>
        public bool Long => StrapId == "t2_hamilten_ventura";

        /// <summary>Üst pimin yüksekliği ve sol/sağ ucu; alttaki pim aynadaki yeridir.</summary>
        public readonly float PinY, PinLeft, PinRight;
        /// <summary>Kulpların iç kenarları (kumpasın çeneleri buraya dayanır).</summary>
        public readonly float GapLeft, GapRight;

        private StrapFit(string strapId, WatchFaceStrap strap, WatchFace body, float scale)
        {
            StrapId = strapId;
            Scale = scale;
            X0 = WatchFace.CenterX + (strap.X0 - WatchFace.CenterX) * scale;
            X1 = WatchFace.CenterX + (strap.X1 - WatchFace.CenterX) * scale;
            Metal = IsMetal(strap.Kind);
            // Çizimde 124 birim = 20 mm; aynı genişlikte kasalar da birbirinden biraz farklı olur
            int sum = 0;
            foreach (char c in strapId) sum += c;
            Mm = Math.Max(16, Math.Min(26, 2 * (int)Math.Round((X1 - X0) / 12.4f) + 2 * (sum % 3 - 1)));

            WatchFaceBlock left = null, right = null;
            if (body.Blocks != null)
                foreach (var b in body.Blocks)
                {
                    if (b.Kind != WatchFaceBlockKind.Lug || b.Y > 200f) continue;
                    if (left == null || b.X < left.X) left = b;
                    if (right == null || b.X > right.X) right = b;
                }
            if (left != null && right != null && left != right)
            {
                PinY = left.Y + 12f;
                PinLeft = left.X - 3f;
                PinRight = right.X + right.W + 3f;
                GapLeft = left.X + left.W;
                GapRight = right.X;
                return;
            }
            // Kulpsuz kasa: pim, kayışın kenarının kasaya girdiği yerin hemen dışında
            PinY = 110f;
            for (float y = 100f; y < 236f; y += 2f)
            {
                PinY = y;
                if (Inside(body, X0, y + 8f) || Inside(body, X1, y + 8f)) break;
            }
            PinLeft = X0 - 5f;
            PinRight = X1 + 5f;
            GapLeft = X0;
            GapRight = X1;
        }

        private static bool Inside(WatchFace f, float x, float y)
        {
            float dx = x - WatchFace.CenterX, dy = WatchFace.CenterY - y;
            float deg = (float)(Math.Atan2(dx, dy) * 180.0 / Math.PI);
            return Math.Sqrt(dx * dx + dy * dy) < WatchFace.RadiusAt(f.CaseR, deg);
        }

        public static bool IsMetal(WatchFaceStrapKind kind) =>
            kind == WatchFaceStrapKind.Bracelet || kind == WatchFaceStrapKind.Mesh;

        /// <summary>Kayışı metal mi (bilinmeyen modelde hayır)?</summary>
        public static bool HasMetalStrap(WatchModel model)
        {
            var fit = For(model);
            return fit != null && fit.Metal;
        }

        /// <summary>Saatin kayış ölçüleri; çizimi üretilmemiş model için null.</summary>
        public static StrapFit For(WatchModel model)
        {
            if (model == null) return null;
            string strap = model.Id, body = model.Id;
            var made = Crafting.IsCustom(model) ? Crafting.Parse(model.Id) : null;
            if (made != null)
            {
                strap = made.Parts[(int)PartKind.Kayis];
                body = made.Parts[(int)PartKind.Kasa];
            }
            var s = WatchFaces.Get(strap);
            var b = WatchFaces.Get(body);
            return s == null || s.Strap == null || b == null ? null : new StrapFit(strap, s.Strap, b, made != null ? WatchParts.StrapScale(body, strap) : 1f);
        }
    }
}
