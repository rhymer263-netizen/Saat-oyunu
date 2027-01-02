// 3 boyutlu inceleme penceresi için taklit: sahne çizilmez; saatin yerine dışarıda (Tools/ArtGen/preview3d/show.js --bare 1)
// çizilmiş saydam resim konur. Böylece pencerenin düğmeleri ve yazıları gerçek kodla görülür.
using SaatOyunu.Core;
using SkiaSharp;

namespace UnityEngine.Rendering
{
    public enum AmbientMode { Flat }
    public enum ReflectionProbeMode { Baked, Realtime, Custom }
}

namespace UnityEngine
{
    public enum RenderTextureFormat { ARGB32 }
    public enum LightType { Directional }
    public enum LightShadows { None, Soft }
    public enum ColorSpace { Gamma, Linear }
    public enum CubemapFace { PositiveX, NegativeX, PositiveY, NegativeY, PositiveZ, NegativeZ }
    public static class QualitySettings { public static ColorSpace activeColorSpace => ColorSpace.Gamma; }

    public class RenderTexture : Texture
    {
        public static SKImage Shown;
        public int antiAliasing { get; set; }
        public RenderTexture(int w, int h, int depth, RenderTextureFormat f) { width = w; height = h; Picture = Shown; }
        public void Release() { }
        /// <summary>Sonraki karelerde saatin yerine bu resim çizilir.</summary>
        public static void Show(string png)
        {
            Shown = SKImage.FromEncodedData(png);
            foreach (var r in Lite.Behaviours) if (r is UI.RawImage raw && raw.texture is RenderTexture t) { t.Picture = Shown; t.width = Shown.Width; t.height = Shown.Height; }
        }
    }

    public class Cubemap : Texture
    {
        public Cubemap(int size, TextureFormat f, bool mip) { width = height = size; }
        public void SetPixels(Color[] c, CubemapFace f) { }
        public void Apply(bool mip, bool done) { }
    }

    public class Light : Behaviour
    {
        public LightType type { get; set; }
        public Color color { get; set; }
        public float intensity { get; set; }
        public int cullingMask { get; set; }
        public LightShadows shadows { get; set; }
        public float shadowStrength { get; set; }
    }

    public class ReflectionProbe : Behaviour
    {
        public Rendering.ReflectionProbeMode mode { get; set; }
        public Texture customBakedTexture { get; set; }
        public Vector3 size { get; set; }
        public bool boxProjection { get; set; }
        public int importance { get; set; }
        public float intensity { get; set; }
        public float blendDistance { get; set; }
    }

    public static class RenderSettings
    {
        public static Rendering.AmbientMode ambientMode { get; set; }
        public static Color ambientLight { get; set; }
    }
}

namespace SaatOyunu.Views
{
    /// <summary>Saatin kendisi kurulmaz; yalnız pencerenin çağırdıkları var.</summary>
    public sealed class Watch3D
    {
        public UnityEngine.GameObject Root { get; private set; }
        public static ShowPose Pose;
        public static Watch3D Build(WatchModel model, int defects, int seed, UnityEngine.Transform parent, int layer, string dialText = null, bool? sweep = null, string serial = null)
        {
            var w = new Watch3D { Root = new UnityEngine.GameObject("Watch3D") };
            w.Root.transform.SetParent(parent, false);
            Pose = null;
            return w;
        }
        public void UpdateTime(float dt) { }
        public void Shake(float degrees) { }
        public void ApplyShow(ShowPose pose) => Pose = pose;
        public void Destroy() { }
    }
}
