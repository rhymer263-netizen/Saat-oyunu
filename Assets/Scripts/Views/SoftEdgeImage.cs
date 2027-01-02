using UnityEngine;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>Kenarları yumuşakça kaybolan RawImage: yakınlaştırılan 3D saatin kayışı çerçevede bıçak gibi kesilmez.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SoftEdgeImage : RawImage
    {
        private const float Edge = 0.09f;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            for (int y = 0; y < 4; y++)
                for (int x = 0; x < 4; x++)
                {
                    float u = Stop(x), v = Stop(y);
                    Color c = color;
                    if (x == 0 || x == 3 || y == 0 || y == 3) c.a = 0f;
                    vh.AddVert(new Vector3(r.x + r.width * u, r.y + r.height * v), c, new Vector2(u, v));
                }
            for (int y = 0; y < 3; y++)
                for (int x = 0; x < 3; x++)
                {
                    int a = y * 4 + x;
                    // Köşe karelerinde köşegen dışarıdan içeriye uzanır: iki kenarın sönmesi köşede gönye gibi birleşir
                    if (x == y) { vh.AddTriangle(a, a + 4, a + 5); vh.AddTriangle(a + 5, a + 1, a); }
                    else { vh.AddTriangle(a, a + 4, a + 1); vh.AddTriangle(a + 4, a + 5, a + 1); }
                }
        }

        private static float Stop(int i) => i == 0 ? 0f : i == 1 ? Edge : i == 2 ? 1f - Edge : 1f;
    }
}
