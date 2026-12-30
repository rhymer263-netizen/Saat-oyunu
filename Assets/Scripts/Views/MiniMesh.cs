using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>Mini oyun çizim listesinin (Core/Mini/MiniDraw) tek dokulu bir parçasını ekrana basar.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class MiniMesh : MaskableGraphic
    {
        private MiniItem _item;
        private string _art;
        private Sprite _sprite;
        private int _hash;

        public override Texture mainTexture => _sprite != null ? _sprite.texture : Texture2D.whiteTexture;

        /// <summary>Gösterilecek parça (null: boş). İçeriği değişmediyse hiçbir şey yapmaz.</summary>
        public void Set(MiniItem item)
        {
            if (item == null)
            {
                if (_item == null) return;
                _item = null;
                SetVerticesDirty();
                return;
            }
            if (item.Art != _art)
            {
                _art = item.Art;
                _sprite = _art != null ? Art.Get(_art) : null;
                SetMaterialDirty();
            }
            else if (_item == item && _hash == item.Hash) return;
            _item = item;
            _hash = item.Hash;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_item == null || (_art != null && _sprite == null)) return;
            var verts = _item.Verts;
            Color32 tint = color;
            bool plain = tint.r == 255 && tint.g == 255 && tint.b == 255 && tint.a == 255;
            for (int i = 0; i < verts.Count; i++)
            {
                var v = verts[i];
                // Çekirdekte y aşağı doğru artar, v yukarıdan aşağı okunur (her çizim kendi dokusudur, atlas yok)
                vh.AddVert(new Vector3(v.X, -v.Y, 0f), plain ? MiniStage.ToColor(v.C) : Times(MiniStage.ToColor(v.C), tint), new Vector2(v.U, 1f - v.V));
            }
            var tris = _item.Tris;
            for (int i = 0; i + 2 < tris.Count; i += 3) vh.AddTriangle(tris[i], tris[i + 1], tris[i + 2]);
        }

        /// <summary>Çizimin rengi (kamera kaydındaki gece yeşili gibi) parçanın rengiyle çarpılır.</summary>
        private static Color32 Times(Color32 a, Color32 b) =>
            new Color32((byte)(a.r * b.r / 255), (byte)(a.g * b.g / 255), (byte)(a.b * b.b / 255), (byte)(a.a * b.a / 255));
    }
}
