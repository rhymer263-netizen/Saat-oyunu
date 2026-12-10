using System;
using System.Collections.Generic;
using System.Linq;

namespace SaatOyunu.Core
{
    /// <summary>Unity'siz 3 boyutlu vektör (3D saat geometrisi testlerde de kurulabilsin diye).</summary>
    public struct Vec3
    {
        public float X, Y, Z;

        public Vec3(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public static Vec3 operator +(Vec3 a, Vec3 b) => new Vec3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static Vec3 operator -(Vec3 a, Vec3 b) => new Vec3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static Vec3 operator -(Vec3 a) => new Vec3(-a.X, -a.Y, -a.Z);
        public static Vec3 operator *(Vec3 a, float k) => new Vec3(a.X * k, a.Y * k, a.Z * k);
        public static float Dot(Vec3 a, Vec3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
        public static Vec3 Cross(Vec3 a, Vec3 b) => new Vec3(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
        public float Length => (float)Math.Sqrt(X * X + Y * Y + Z * Z);

        public Vec3 Normalized
        {
            get
            {
                float l = Length;
                return l > 1e-8f ? new Vec3(X / l, Y / l, Z / l) : new Vec3(0f, 1f, 0f);
            }
        }

        public static readonly Vec3 Up = new Vec3(0f, 1f, 0f);

        /// <summary>Y ekseni etrafında (saat 12'den saat yönünde, yukarıdan bakınca) döndürür.</summary>
        public Vec3 Yaw(float deg)
        {
            double a = deg * Math.PI / 180.0;
            float s = (float)Math.Sin(a), c = (float)Math.Cos(a);
            return new Vec3(X * c + Z * s, Y, -X * s + Z * c);
        }

        /// <summary>X ekseni etrafında döndürür (+ açı: +Z yönü aşağı eğilir).</summary>
        public Vec3 Pitch(float deg)
        {
            double a = deg * Math.PI / 180.0;
            float s = (float)Math.Sin(a), c = (float)Math.Cos(a);
            return new Vec3(X, Y * c - Z * s, Y * s + Z * c);
        }

        public override string ToString() => "(" + X.ToString("0.###") + ", " + Y.ToString("0.###") + ", " + Z.ToString("0.###") + ")";
    }

    public enum ShapeTexture
    {
        None,
        Face,
        Hands,
        Strap,
        FxDirt,
        FxScratch,
        FxCrack,
    }

    public enum ShapeBlend
    {
        Opaque,
        Cutout,
        Fade,
    }

    public sealed class ShapeMaterial
    {
        public string Key;
        public uint Color = 0xFFFFFF;
        public float Alpha = 1f;
        public float Metallic;
        public float Smoothness = 0.5f;
        public ShapeTexture Texture;
        public ShapeBlend Blend;
    }

    /// <summary>Tek malzemeli üçgen ağı. Pivot boş değilse ağ o milin (akrep, yelkovan...) yerel koordinatındadır.</summary>
    public sealed class ShapeMesh
    {
        public string Name;
        public string Material;
        public string Pivot = "";
        public bool CastShadows = true;
        public readonly List<Vec3> Positions = new List<Vec3>();
        public readonly List<Vec3> Normals = new List<Vec3>();
        /// <summary>u, v çiftleri.</summary>
        public readonly List<float> Uv = new List<float>();
        public readonly List<int> Triangles = new List<int>();

        public int VertexCount => Positions.Count;

        public int Add(Vec3 p, Vec3 n, float u, float v)
        {
            Positions.Add(p);
            Normals.Add(n.Normalized);
            Uv.Add(u);
            Uv.Add(v);
            return Positions.Count - 1;
        }

        /// <summary>
        /// Üçgeni, ön yüzü 'facing' yönüne bakacak sırayla ekler (Unity'de ön yüz: kameradan bakınca saat yönünde,
        /// yani Cross(b - a, c - a) yüzün dışına bakar).
        /// </summary>
        public void Tri(int a, int b, int c, Vec3 facing)
        {
            var cross = Vec3.Cross(Positions[b] - Positions[a], Positions[c] - Positions[a]);
            if (Vec3.Dot(cross, facing) < 0f)
            {
                int t = b;
                b = c;
                c = t;
            }
            Triangles.Add(a);
            Triangles.Add(b);
            Triangles.Add(c);
        }
    }

    public enum ShapeLabelKind
    {
        Brand,
        Date,
        Lcd,
        Engraving,
    }

    /// <summary>Saatin üstündeki yazı. Back: arka kapakta, aşağı bakar. Yazının üstü saat 12 (+Z) yönündedir.</summary>
    public sealed class ShapeLabel
    {
        public ShapeLabelKind Kind;
        public string Text;
        public Vec3 Position;
        public float Height;
        public uint Color;
        public bool Bold, Italic, Back;
    }

    public sealed class ShapePivot
    {
        public string Name;
        public Vec3 Position;
    }

    /// <summary>
    /// Saatin 3 boyutlu şekli: kasa, çerçeve, kadran, akrep-yelkovan, kurma kolları, kulplar, kayış, cam ve kusurlar.
    /// Unity'den bağımsız kurulur (testler ve önizleme aracı da kullanır); Views/Watch3D bunu Unity nesnelerine çevirir.
    /// Ölçüler modelin çiziminden gelir (WatchFaces): üstten görünüş dokusu (kadran, çerçeve yazıları), akrep-yelkovan
    /// dokusu ve kayış deseni de aynı çizimden üretildiği için 3D model resimle birebir aynı karakteri taşır.
    /// Koordinatlar: +Y kadranın baktığı yön, +Z saat 12, +X saat 3; 1 birim = yuvarlak kasanın yarıçapı.
    /// </summary>
    public sealed class WatchShape
    {
        public const float K = 1f / WatchFace.Unit;
        /// <summary>Üstten görünüş dokusunun kapsadığı kare (SVG): (40,120) - (360,440).</summary>
        public const float FaceTexHalf = 160f;

        public const string HourPivot = "hour", MinutePivot = "minute", SecondPivot = "second", GmtPivot = "gmt", TourbillonPivot = "tourbillon";

        public readonly List<ShapeMesh> Meshes = new List<ShapeMesh>();
        public readonly Dictionary<string, ShapeMaterial> Materials = new Dictionary<string, ShapeMaterial>();
        public readonly List<ShapeLabel> Labels = new List<ShapeLabel>();
        public readonly List<ShapePivot> Pivots = new List<ShapePivot>();

        /// <summary>Resources yolları (uzantısız). Çizimi olmayan modelde null.</summary>
        public string FaceTexture, HandsTexture, StrapTexture;
        public const string DirtTexture = "Art/Watches/fx_dirt", ScratchTexture = "Art/Watches/fx_scratch", CrackTexture = "Art/Watches/fx_crack";

        public WatchFace Face { get; private set; }
        public float DialY { get; private set; }
        public float TopY { get; private set; }
        public float CrystalY { get; private set; }
        /// <summary>Kayışın uç noktaları dahil, saatin kapladığı alanın kabaca yarı boyu (kamera için).</summary>
        public float Extent { get; private set; }

        private WatchModel _model;
        private int _n;
        private float[] _sin, _cos;
        private readonly Dictionary<string, ShapeMesh> _byMaterial = new Dictionary<string, ShapeMesh>();
        private Random _rng;

        private const float CaseBottom = -0.27f;
        private const float CaseTop = 0.15f;
        private const float DialLevel = 0.10f;

        // ------------------------------------------------------------------
        //  Kurulum
        // ------------------------------------------------------------------

        /// <summary>
        /// dialText: kadrandaki marka yazısı (taklitte harf hatası olabilir; boşsa model markası),
        /// serial: arka kapaktaki seri numarası, automatic: arka kapakta OTOMATİK mi yazsın.
        /// </summary>
        public static WatchShape Build(WatchModel model, int defects, int seed, string dialText = null, string serial = null, bool? automatic = null)
        {
            var s = new WatchShape();
            s.Create(model, defects, seed, dialText, serial, automatic ?? Fakes.IsAutomatic(model));
            return s;
        }

        private void Create(WatchModel model, int defects, int seed, string dialText, string serial, bool automatic)
        {
            _model = model;
            _rng = new Random(seed);
            var face = WatchFaces.Get(model.Id);
            bool drawn = face != null;
            if (!drawn) face = DefaultFace(model);
            Face = face;
            if (drawn)
            {
                FaceTexture = "Art/Watch3D/" + model.Id + "_face";
                if (face.Hands) HandsTexture = "Art/Watch3D/" + model.Id + "_hands";
                StrapTexture = "Art/Watch3D/" + model.Id + "_strap";
            }

            _n = face.CaseR.Length;
            _sin = new float[_n + 1];
            _cos = new float[_n + 1];
            for (int k = 0; k <= _n; k++)
            {
                double a = k * 2.0 * Math.PI / _n;
                _sin[k] = (float)Math.Sin(a);
                _cos[k] = (float)Math.Cos(a);
            }

            bool dirty = Repairs.Has(defects, WatchDefect.Kirli);
            bool scratched = Repairs.Has(defects, WatchDefect.Cizik);
            bool wornStrap = Repairs.Has(defects, WatchDefect.KayisEski);
            bool broken = Repairs.Has(defects, WatchDefect.Bozuk);

            DefineMaterials(model, face, dirty, scratched, wornStrap, drawn);

            float h = face.BezelHeight;
            DialY = DialLevel;
            TopY = CaseTop + h;
            bool raised = h > 0.025f;
            CrystalY = Math.Max(raised ? TopY - 0.015f : TopY + 0.012f, DialLevel + 0.085f);

            BuildCase(face);
            BuildBlocks(face);
            BuildCrowns(face);
            BuildStraps(face, wornStrap);
            if (face.Hands) BuildHands(face);
            if (face.Tourbillon != null) BuildTourbillon(face);
            BuildCrystal(face);
            if (dirty) Overlay("Dirt", "fxDirt", 0.002f);
            if (scratched) Overlay("Scratches", "fxScratch", 0.004f);
            if (broken) Overlay("Cracks", "fxCrack", 0.006f);
            BuildLabels(model, face, dialText, serial, automatic);
        }

        /// <summary>Çizimi üretilmemiş model için basit yuvarlak ölçüler.</summary>
        private static WatchFace DefaultFace(WatchModel model)
        {
            const int n = 120;
            float[] Fill(float v)
            {
                var a = new float[n];
                for (int i = 0; i < n; i++) a[i] = v;
                return a;
            }
            return new WatchFace
            {
                Id = model.Id,
                Digital = model.Style.Digital,
                CaseR = Fill(142f),
                BezelR = Fill(128f),
                DialR = Fill(114f),
                BezelHeight = 0.05f,
                Blocks = new[]
                {
                    new WatchFaceBlock(WatchFaceBlockKind.Lug, 134f, 116f, 24f, 58f), new WatchFaceBlock(WatchFaceBlockKind.Lug, 242f, 116f, 24f, 58f),
                    new WatchFaceBlock(WatchFaceBlockKind.Lug, 134f, 386f, 24f, 58f), new WatchFaceBlock(WatchFaceBlockKind.Lug, 242f, 386f, 24f, 58f),
                },
                Crowns = new[] { new WatchFaceCrown(WatchFaceCrownKind.Crown, 90f, 1f, 1f) },
                Strap = new WatchFaceStrap(WatchFaceStrapKind.Leather, 150f, 250f, 0f, 96f),
                Brand = string.IsNullOrEmpty(model.Brand) ? null : new WatchFaceLabel(200f, 220f, 19f, 0xEDEDE6, true, false, false, model.Brand),
                Hands = !model.Style.Digital,
                SecondHand = !model.Style.Digital,
            };
        }

        // ------------------------------------------------------------------
        //  Malzemeler
        // ------------------------------------------------------------------

        private void DefineMaterials(WatchModel model, WatchFace face, bool dirty, bool scratched, bool worn, bool textured)
        {
            var st = model.Style;
            string feat = "," + (st.Features ?? "") + ",";
            bool plastic = st.Digital && !feat.Contains(",vintage,");
            uint caseColor = st.CaseColor;
            float tintK = dirty ? 0.3f : 0f;
            if (dirty) caseColor = Mix(caseColor, 0x594733, 0.3f);
            float gloss = (plastic ? 0.45f : 0.8f) * (dirty ? 0.55f : 1f) * (scratched ? 0.75f : 1f);
            float metal = plastic ? 0.05f : 0.85f;
            uint faceTint = dirty ? Mix(0xFFFFFF, 0x8A7552, tintK) : 0xFFFFFFu;

            Mat("case", caseColor, metal, gloss);
            Mat("back", Mix(caseColor, 0xFFFFFF, 0.12f), metal, gloss * 0.9f);
            if (textured)
            {
                Mat("top", faceTint, plastic ? 0.02f : 0.6f, plastic ? 0.4f : gloss * 0.9f, ShapeTexture.Face);
                Mat("dial", faceTint, 0.05f, st.Digital ? 0.25f : 0.55f * (dirty ? 0.6f : 1f), ShapeTexture.Face);
            }
            else
            {
                Mat("top", caseColor, metal, gloss);
                Mat("dial", st.DialColor, 0.05f, 0.55f);
            }
            Mat("hands", 0xFFFFFF, 0.35f, 0.7f, ShapeTexture.Hands, ShapeBlend.Cutout);

            var strap = face.Strap;
            bool bracelet = strap.Kind == WatchFaceStrapKind.Bracelet || strap.Kind == WatchFaceStrapKind.Mesh;
            float strapMetal = bracelet ? 0.75f : 0f;
            float strapGloss = bracelet ? 0.72f : strap.Kind == WatchFaceStrapKind.Rubber ? 0.45f : strap.Kind == WatchFaceStrapKind.Nato ? 0.12f : 0.3f;
            if (worn)
            {
                strapGloss *= 0.3f;
            }
            uint strapTint = worn ? 0xB0A08A : 0xFFFFFFu;
            uint strapColor = st.StrapColor;
            if (worn) strapColor = Mix(strapColor, 0x73664F, 0.45f);
            if (textured && StrapTexture != null) Mat("strapTop", strapTint, strapMetal, strapGloss, ShapeTexture.Strap);
            else Mat("strapTop", strapColor, strapMetal, strapGloss);
            Mat("strapSide", Mix(strapColor, 0x000000, 0.3f), strapMetal, strapGloss * 0.8f);
            Mat("buckle", 0xC9CCD1, 0.9f, 0.8f);
            Mat("hole", 0x0D0B09, 0f, 0.1f);
            Mat("glass", 0xFFFFFF, 0f, 0.96f, ShapeTexture.None, ShapeBlend.Fade, 0.1f);
            Mat("lens", 0xFFFFFF, 0f, 0.98f, ShapeTexture.None, ShapeBlend.Fade, 0.22f);
            Mat("gold", 0xE2B84E, 0.9f, 0.82f);
            Mat("gem", 0x2A4FBF, 0.25f, 0.95f);
            Mat("fxDirt", 0xFFFFFF, 0f, 0.1f, ShapeTexture.FxDirt, ShapeBlend.Fade);
            Mat("fxScratch", 0xFFFFFF, 0f, 0.6f, ShapeTexture.FxScratch, ShapeBlend.Fade);
            Mat("fxCrack", 0xFFFFFF, 0f, 0.9f, ShapeTexture.FxCrack, ShapeBlend.Fade);
        }

        private void Mat(string key, uint color, float metallic, float smoothness, ShapeTexture tex = ShapeTexture.None,
            ShapeBlend blend = ShapeBlend.Opaque, float alpha = 1f)
        {
            Materials[key] = new ShapeMaterial
            {
                Key = key,
                Color = color,
                Metallic = metallic,
                Smoothness = Clamp01(smoothness),
                Texture = tex,
                Blend = blend,
                Alpha = alpha,
            };
        }

        // ------------------------------------------------------------------
        //  Kasa, çerçeve ve kadran: hatların arasında döndürülmüş yüzeyler
        // ------------------------------------------------------------------

        /// <summary>Bir halka: her açıdaki yarıçap (dünya birimi) ve yükseklik.</summary>
        private struct Ring
        {
            public float[] R;
            public float Y;
        }

        private float[] Table(float[] svg, float scale = 1f, float offsetSvg = 0f)
        {
            var r = new float[_n];
            for (int k = 0; k < _n; k++) r[k] = Math.Max(0f, (svg[k % svg.Length] * scale + offsetSvg) * K);
            return r;
        }

        private static float[] Min(float[] a, float[] b, float bScale = 1f, float bOffset = 0f)
        {
            var r = new float[a.Length];
            for (int k = 0; k < a.Length; k++) r[k] = Math.Min(a[k], b[k] * bScale + bOffset);
            return r;
        }

        private static float[] Lerp(float[] a, float[] b, float t)
        {
            var r = new float[a.Length];
            for (int k = 0; k < a.Length; k++) r[k] = a[k] + (b[k] - a[k]) * t;
            return r;
        }

        private static float[] Offset(float[] a, float d)
        {
            var r = new float[a.Length];
            for (int k = 0; k < a.Length; k++) r[k] = Math.Max(0f, a[k] + d);
            return r;
        }

        private static Ring At(float[] r, float y) => new Ring { R = r, Y = y };

        private void BuildCase(WatchFace face)
        {
            var c = Table(face.CaseR);
            var zero = new float[_n];
            // Çerçeve kasanın içinde, kadran çerçevenin içinde kalsın
            var bez = Min(Table(face.BezelR), c, 0.96f, -0.004f);
            var dial = Min(Table(face.DialR), bez, 1f, -0.02f);
            float h = face.BezelHeight;

            // Arka kapak ve kasa yanları (düz metal)
            Band("back", At(zero, CaseBottom), At(Scale(c, 0.68f), CaseBottom));
            var shell = new[]
            {
                At(Scale(c, 0.68f), CaseBottom), At(Scale(c, 0.84f), -0.245f), At(Scale(c, 0.955f), -0.17f), At(Scale(c, 0.995f), -0.08f),
                At(c, 0.02f), At(Scale(c, 0.99f), 0.10f), At(Scale(c, 0.966f), 0.138f), At(Scale(c, 0.94f), CaseTop),
            };
            for (int i = 0; i < shell.Length - 1; i++) Band("case", shell[i], shell[i + 1]);

            // Kasanın üstü (çizimden doku)
            var top = At(Scale(c, 0.94f), CaseTop);
            var bezelFoot = At(bez, CaseTop);
            Band("top", top, bezelFoot);

            Ring last;
            if (h > 0.025f)
            {
                // Yükseltilmiş çerçeve: dış duvar, yuvarlatılmış kenar, düz üst, içe inen duvar
                var wallTop = At(bez, CaseTop + h * 0.55f);
                var edge = At(Offset(bez, -0.012f), CaseTop + h);
                var flat = At(Lerp(dial, bez, 0.12f), CaseTop + h);
                var lip = At(Offset(dial, 0.012f), CaseTop + h - 0.02f);
                var inner = At(Offset(dial, 0.004f), DialLevel + 0.015f);
                Band("case", bezelFoot, wallTop);
                Band("top", wallTop, edge);
                Band("top", edge, flat);
                Band("top", flat, lip);
                Band("top", lip, inner);
                last = inner;
            }
            else
            {
                var edge = At(Offset(bez, -0.006f), CaseTop + h);
                var flat = At(Offset(dial, 0.008f), CaseTop + h);
                var inner = At(Offset(dial, 0.003f), DialLevel + 0.01f);
                Band("top", bezelFoot, edge);
                Band("top", edge, flat);
                Band("top", flat, inner);
                last = inner;
            }
            var dialEdge = At(dial, DialLevel);
            Band("top", last, dialEdge);
            Band("dial", dialEdge, At(zero, DialLevel));
        }

        private static float[] Scale(float[] a, float k)
        {
            var r = new float[a.Length];
            for (int i = 0; i < a.Length; i++) r[i] = a[i] * k;
            return r;
        }

        private Vec3 PointAt(Ring ring, int k) => new Vec3(_sin[k] * ring.R[k % _n], ring.Y, _cos[k] * ring.R[k % _n]);

        /// <summary>a halkasından b halkasına, kasanın çevresinde dönen yüzey (profil a→b, dışı 'dışarı/yukarı').</summary>
        private void Band(string material, Ring a, Ring b)
        {
            var mesh = MeshFor(material);
            int baseA = mesh.VertexCount;
            for (int pass = 0; pass < 2; pass++)
            {
                var ring = pass == 0 ? a : b;
                for (int k = 0; k <= _n; k++)
                {
                    var p = PointAt(ring, k);
                    var expect = Expected(a, b, k);
                    var tTheta = PointAt(ring, (k + 1) % _n) - PointAt(ring, (k + _n - 1) % _n);
                    var tProfile = PointAt(b, k) - PointAt(a, k);
                    var n = Vec3.Cross(tProfile, tTheta);
                    n = n.Length < 1e-7f ? expect : n.Normalized;
                    if (Vec3.Dot(n, expect) < 0f) n = -n;
                    mesh.Add(p, n, FaceU(p.X), FaceV(p.Z));
                }
            }
            int stride = _n + 1;
            for (int k = 0; k < _n; k++)
            {
                int a0 = baseA + k, a1 = baseA + k + 1, b0 = baseA + stride + k, b1 = baseA + stride + k + 1;
                var facing = Expected(a, b, k);
                mesh.Tri(a0, b0, a1, facing);
                mesh.Tri(a1, b0, b1, facing);
            }
        }

        /// <summary>Profil doğrultusundan beklenen yüz yönü: (dy, -dr) — profil dışarı/yukarı/içeri ilerler.</summary>
        private Vec3 Expected(Ring a, Ring b, int k)
        {
            int i = k % _n;
            float dr = b.R[i] - a.R[i], dy = b.Y - a.Y;
            var radial = new Vec3(_sin[k], 0f, _cos[k]);
            var e = radial * dy + Vec3.Up * (-dr);
            return e.Length < 1e-8f ? Vec3.Up : e.Normalized;
        }

        public static float FaceU(float x) => 0.5f + x * WatchFace.Unit / (2f * FaceTexHalf);
        public static float FaceV(float z) => 0.5f + z * WatchFace.Unit / (2f * FaceTexHalf);

        /// <summary>SVG noktasından dünya konumu (y ayrıca verilir).</summary>
        public static Vec3 FromSvg(float sx, float sy, float y) => new Vec3((sx - WatchFace.CenterX) * K, y, (WatchFace.CenterY - sy) * K);

        private ShapeMesh MeshFor(string material, string pivot = "", bool shadows = true)
        {
            string key = material + "|" + pivot;
            ShapeMesh m;
            if (_byMaterial.TryGetValue(key, out m)) return m;
            m = new ShapeMesh { Name = material + (pivot.Length > 0 ? "_" + pivot : ""), Material = material, Pivot = pivot, CastShadows = shadows };
            _byMaterial[key] = m;
            Meshes.Add(m);
            return m;
        }

        // ------------------------------------------------------------------
        //  Kulplar, kulaklar, dijital düğmeler
        // ------------------------------------------------------------------

        private void BuildBlocks(WatchFace face)
        {
            if (face.Blocks == null) return;
            foreach (var b in face.Blocks)
            {
                float cx = b.X + b.W / 2f, cy = b.Y + b.H / 2f;
                var center = FromSvg(cx, cy, 0f);
                switch (b.Kind)
                {
                    case WatchFaceBlockKind.Lug:
                    {
                        // Kasadan kayışa uzanan kulp: kasaya biraz gömülür, ucu aşağı eğik
                        float sz = center.Z >= 0f ? 1f : -1f;
                        float len = b.H * K + 0.1f;
                        var c = new Vec3(center.X, -0.03f, center.Z - sz * 0.05f);
                        Box("case", c, new Vec3(b.W * K, 0.15f, len), 0f, sz * 9f);
                        break;
                    }
                    case WatchFaceBlockKind.Ear:
                        Box("case", new Vec3(center.X, -0.02f, center.Z), new Vec3(b.W * K + 0.04f, 0.2f, b.H * K), 0f, 0f);
                        break;
                    default:
                    {
                        float sx = center.X >= 0f ? 1f : -1f;
                        Box("buckle", new Vec3(center.X - sx * 0.03f, -0.04f, center.Z), new Vec3(b.W * K + 0.06f, 0.11f, b.H * K), 0f, 0f);
                        break;
                    }
                }
            }
        }

        // ------------------------------------------------------------------
        //  Kurma kolu, kronograf düğmeleri, siper
        // ------------------------------------------------------------------

        private void BuildCrowns(WatchFace face)
        {
            if (face.Crowns == null) return;
            foreach (var c in face.Crowns)
            {
                float edge = WatchFace.RadiusAt(face.CaseR, c.Deg) * K;
                var dir = new Vec3(0f, 0f, 1f).Yaw(c.Deg);
                const float y = -0.03f;
                switch (c.Kind)
                {
                    case WatchFaceCrownKind.Guard:
                    {
                        var center = dir * (edge + 0.035f) + new Vec3(0f, y, 0f);
                        Box("case", center, new Vec3(0.36f * c.Size, 0.19f, 0.13f), c.Deg, 0f);
                        break;
                    }
                    case WatchFaceCrownKind.Pusher:
                    case WatchFaceCrownKind.Screwpush:
                    {
                        float r = 16f * c.Size * K, len = (30f * c.Len - 8f) * K + 0.05f;
                        var start = dir * (edge - 0.05f) + new Vec3(0f, y, 0f);
                        Cylinder("case", start, dir, r * 0.55f, 0.06f, 12);
                        Cylinder("case", start + dir * 0.05f, dir, r, len - 0.05f, 16);
                        if (c.Kind == WatchFaceCrownKind.Screwpush) Cylinder("case", start + dir * 0.04f, dir, r * 1.18f, 0.05f, 16);
                        break;
                    }
                    default:
                    {
                        // Boyun + tırtıklı kurma kolu (+ mavi taş)
                        float r = 15f * c.Size * K, len = (30f * c.Size - 8f) * K;
                        var start = dir * (edge - 0.04f) + new Vec3(0f, y, 0f);
                        Cylinder("case", start, dir, r * 0.5f, 0.07f, 12);
                        var crownStart = start + dir * 0.06f;
                        Cylinder("case", crownStart, dir, r, len, 24, ribs: c.Kind == WatchFaceCrownKind.Crown);
                        if (c.Kind == WatchFaceCrownKind.Cabochon)
                            Sphere("gem", crownStart + dir * (len + 0.02f), 0.055f, 12);
                        break;
                    }
                }
            }
        }

        // ------------------------------------------------------------------
        //  Kayış / bilezik: kasadan çıkıp bileğe doğru kıvrılan şerit
        // ------------------------------------------------------------------

        private void BuildStraps(WatchFace face, bool worn)
        {
            var s = face.Strap;
            float lugEnd = 0f, lugBottom = 0f;
            if (face.Blocks != null)
                foreach (var b in face.Blocks)
                {
                    if (b.Kind != WatchFaceBlockKind.Lug) continue;
                    lugEnd = Math.Max(lugEnd, (WatchFace.CenterY - b.Y) * K);
                    lugBottom = Math.Max(lugBottom, (b.Y + b.H - WatchFace.CenterY) * K);
                }
            for (int side = 0; side < 2; side++)
            {
                bool top = side == 0;
                float sz = top ? 1f : -1f;
                float start = (top ? lugEnd : lugBottom);
                if (start <= 0f)
                    start = Math.Min(WatchFace.RadiusAt(face.CaseR, top ? 0f : 180f) * 0.9f, CaseCover(face.CaseR, s, top)) * K;
                else start -= 0.05f;
                Strap(face, s, sz, start, worn && !top ? 3 : 0, !top);
            }
        }

        /// <summary>
        /// Kayış genişliği boyunca kasa hattının merkeze en yakın olduğu mesafe (SVG birimi): kenarı eğik kasada
        /// (ör. üçgen Ventura) kayış kasanın altından başlasın, kenarla kayış arasında boşluk kalmasın.
        /// </summary>
        private static float CaseCover(float[] caseR, WatchFaceStrap s, bool top)
        {
            if (caseR == null || caseR.Length == 0) return float.MaxValue;
            int n = caseR.Length;
            float best = float.MaxValue;
            for (int k = 0; k <= 8; k++)
            {
                float x = s.X0 + (s.X1 - s.X0) * k / 8f - WatchFace.CenterX, reach = 0f;
                for (int i = 0; i < n; i++)
                {
                    // Kutupsal tablo: 0 = saat 12, saat yönünde; burada x sağa, y yukarı
                    double a0 = 2 * Math.PI * i / n, a1 = 2 * Math.PI * (i + 1) / n;
                    float r0 = caseR[i], r1 = caseR[(i + 1) % n];
                    float x0 = r0 * (float)Math.Sin(a0), y0 = r0 * (float)Math.Cos(a0);
                    float x1 = r1 * (float)Math.Sin(a1), y1 = r1 * (float)Math.Cos(a1);
                    if ((x0 - x) * (x1 - x) > 0f || x0 == x1) continue;
                    float y = y0 + (y1 - y0) * (x - x0) / (x1 - x0);
                    reach = Math.Max(reach, top ? y : -y);
                }
                if (reach > 0f) best = Math.Min(best, reach);
            }
            return best;
        }

        private void Strap(WatchFace face, WatchFaceStrap s, float sz, float startZ, int missing, bool holes)
        {
            float x0 = (s.X0 - WatchFace.CenterX) * K, x1 = (s.X1 - WatchFace.CenterX) * K;
            float tile = Math.Max(0.05f, (s.Y1 - s.Y0) * K);
            float thick = s.Kind == WatchFaceStrapKind.Bracelet ? 0.085f : s.Kind == WatchFaceStrapKind.Nato ? 0.04f : s.Kind == WatchFaceStrapKind.Mesh ? 0.05f : 0.065f;
            bool taper = s.Kind == WatchFaceStrapKind.Leather || s.Kind == WatchFaceStrapKind.Rubber;
            const int segments = 15;
            const float segLen = 0.19f;
            const int sub = 3; // her parçayı yumuşak eğri için böl
            int count = (segments - missing) * sub;

            var center = new List<Vec3>();
            var ups = new List<Vec3>();
            var dists = new List<float>();
            var widths = new List<float>();
            var p = new Vec3(0f, -0.06f, sz * startZ);
            float angle = 0f, dist = 0f;
            for (int i = 0; i <= count; i++)
            {
                float a = angle * (float)Math.PI / 180f;
                center.Add(p);
                ups.Add(new Vec3(0f, (float)Math.Cos(a), sz * (float)Math.Sin(a)));
                dists.Add(dist);
                float seg = i / (float)sub;
                widths.Add((x1 - x0) - (taper ? Math.Max(0f, seg - 8f) * 0.022f : 0f));
                var dir = new Vec3(0f, -(float)Math.Sin(a), sz * (float)Math.Cos(a));
                float l = segLen / sub;
                p = p + dir * l;
                dist += l;
                angle += (seg < 2f ? 3.5f : 11.5f) / sub;
            }
            float xc = (x0 + x1) / 2f;

            var topMesh = MeshFor("strapTop");
            var sideMesh = MeshFor("strapSide");
            int baseTop = topMesh.VertexCount;
            for (int i = 0; i <= count; i++)
            {
                var up = ups[i];
                float hw = widths[i] / 2f;
                var q = center[i] + up * (thick / 2f);
                float v = dists[i] / tile;
                topMesh.Add(new Vec3(xc - hw, q.Y, q.Z), up, 0f, v);
                topMesh.Add(new Vec3(xc + hw, q.Y, q.Z), up, 1f, v);
            }
            for (int i = 0; i < count; i++)
            {
                int a = baseTop + i * 2;
                topMesh.Tri(a, a + 1, a + 2, ups[i]);
                topMesh.Tri(a + 1, a + 3, a + 2, ups[i]);
            }

            // Alt yüz ve yanlar (düz renk)
            for (int face2 = 0; face2 < 3; face2++)
            {
                int b0 = sideMesh.VertexCount;
                for (int i = 0; i <= count; i++)
                {
                    var up = ups[i];
                    float hw = widths[i] / 2f;
                    var cTop = center[i] + up * (thick / 2f);
                    var cBot = center[i] - up * (thick / 2f);
                    if (face2 == 0)
                    {
                        sideMesh.Add(new Vec3(xc - hw, cBot.Y, cBot.Z), -up, 0f, 0f);
                        sideMesh.Add(new Vec3(xc + hw, cBot.Y, cBot.Z), -up, 0f, 0f);
                    }
                    else
                    {
                        float sx = face2 == 1 ? -1f : 1f;
                        var n = new Vec3(sx, 0f, 0f);
                        sideMesh.Add(new Vec3(xc + sx * hw, cBot.Y, cBot.Z), n, 0f, 0f);
                        sideMesh.Add(new Vec3(xc + sx * hw, cTop.Y, cTop.Z), n, 0f, 0f);
                    }
                }
                for (int i = 0; i < count; i++)
                {
                    int a = b0 + i * 2;
                    var n = face2 == 0 ? -ups[i] : new Vec3(face2 == 1 ? -1f : 1f, 0f, 0f);
                    sideMesh.Tri(a, a + 1, a + 2, n);
                    sideMesh.Tri(a + 1, a + 3, a + 2, n);
                }
            }
            // Uç kapağı
            {
                int last = count;
                var up = ups[last];
                float hw = widths[last] / 2f;
                var dirEnd = Vec3.Cross(up, new Vec3(1f, 0f, 0f)) * -sz;
                var cTop = center[last] + up * (thick / 2f);
                var cBot = center[last] - up * (thick / 2f);
                int e = sideMesh.VertexCount;
                sideMesh.Add(new Vec3(xc - hw, cBot.Y, cBot.Z), dirEnd, 0f, 0f);
                sideMesh.Add(new Vec3(xc + hw, cBot.Y, cBot.Z), dirEnd, 0f, 0f);
                sideMesh.Add(new Vec3(xc - hw, cTop.Y, cTop.Z), dirEnd, 0f, 0f);
                sideMesh.Add(new Vec3(xc + hw, cTop.Y, cTop.Z), dirEnd, 0f, 0f);
                var outward = center[last] - center[last - 1];
                sideMesh.Tri(e, e + 1, e + 2, outward);
                sideMesh.Tri(e + 1, e + 3, e + 2, outward);
            }

            // Kemer delikleri (alt kayış) ve toka (üst kayışın ucu)
            bool strapLike = s.Kind == WatchFaceStrapKind.Leather || s.Kind == WatchFaceStrapKind.Rubber || s.Kind == WatchFaceStrapKind.Nato;
            if (holes && strapLike)
            {
                for (int seg = 5; seg <= 11 && seg * sub < count; seg += 2)
                {
                    int i = seg * sub;
                    var up = ups[i];
                    Disc("hole", center[i] + up * (thick / 2f + 0.003f), up, 0.026f, 12);
                }
            }
            if (!holes && strapLike)
            {
                int i = Math.Max(1, count - sub);
                var up = ups[i];
                float a = (float)(Math.Atan2(up.Z * sz, up.Y) * 180.0 / Math.PI);
                var c = center[i];
                Box("buckle", c + up * (thick / 2f + 0.012f), new Vec3(widths[i] + 0.1f, 0.03f, 0.045f), 0f, sz * a);
                Box("buckle", c - up * (thick / 2f + 0.012f), new Vec3(widths[i] + 0.1f, 0.03f, 0.045f), 0f, sz * a);
            }
            float extent = Math.Abs(center[count / 2].Z) + 0.3f;
            if (extent > Extent) Extent = extent;
        }

        // ------------------------------------------------------------------
        //  Akrep, yelkovan, saniye, GMT: çizimden alınan dokulu ince plakalar
        // ------------------------------------------------------------------

        private void BuildHands(WatchFace face)
        {
            AddHand(HourPivot, 0, DialLevel + 0.022f);
            AddHand(MinutePivot, 1, DialLevel + 0.034f);
            if (face.GmtHand) AddHand(GmtPivot, 3, DialLevel + 0.044f);
            if (face.SecondHand) AddHand(SecondPivot, 2, DialLevel + 0.054f);
            // Göbek
            float capTop = DialLevel + (face.SecondHand ? 0.066f : 0.05f);
            Cylinder("case", new Vec3(0f, DialLevel + 0.015f, 0f), Vec3.Up, 8f * K, capTop - DialLevel - 0.015f, 20, cap: true);
        }

        private void AddHand(string pivot, int cell, float y)
        {
            Pivots.Add(new ShapePivot { Name = pivot, Position = new Vec3(0f, y, 0f) });
            var mesh = MeshFor("hands", pivot);
            // Hücre: 40 x 160 SVG; mil (20, 130). Yerel: x [-20, 20], z [-30, 130] (12 yönü +Z)
            float l = -20f * K, r = 20f * K, b = -30f * K, t = 130f * K;
            float u0 = cell / 4f, u1 = (cell + 1) / 4f;
            int i0 = mesh.Add(new Vec3(l, 0f, b), Vec3.Up, u0, 0f);
            int i1 = mesh.Add(new Vec3(r, 0f, b), Vec3.Up, u1, 0f);
            int i2 = mesh.Add(new Vec3(l, 0f, t), Vec3.Up, u0, 1f);
            int i3 = mesh.Add(new Vec3(r, 0f, t), Vec3.Up, u1, 1f);
            mesh.Tri(i0, i1, i2, Vec3.Up);
            mesh.Tri(i1, i3, i2, Vec3.Up);
        }

        private void BuildTourbillon(WatchFace face)
        {
            var t = face.Tourbillon;
            var c = FromSvg(t[0], t[1], DialLevel + 0.012f);
            Pivots.Add(new ShapePivot { Name = TourbillonPivot, Position = c });
            float r = t[2] * K;
            for (int i = 0; i < 3; i++)
                Box("gold", new Vec3(0f, 0f, 0f), new Vec3(r * 2f, 0.012f, 0.022f), i * 60f, 0f, TourbillonPivot);
            Cylinder("gold", new Vec3(0f, -0.004f, 0f), Vec3.Up, r * 0.32f, 0.016f, 16, cap: true, pivot: TourbillonPivot);
            Cylinder("gem", new Vec3(0f, 0.008f, 0f), Vec3.Up, r * 0.12f, 0.01f, 10, cap: true, pivot: TourbillonPivot);
        }

        // ------------------------------------------------------------------
        //  Cam, büyüteç ve cam üstündeki kusurlar
        // ------------------------------------------------------------------

        private float[] GlassRadius()
        {
            var bez = Min(Table(Face.BezelR), Table(Face.CaseR), 0.96f, -0.004f);
            var dial = Min(Table(Face.DialR), bez, 1f, -0.02f);
            return Offset(dial, 0.012f);
        }

        private void BuildCrystal(WatchFace face)
        {
            DiscMesh(MeshFor("glass", "", false), GlassRadius(), CrystalY, false);
            if (face.Cyclops != null)
            {
                var c = face.Cyclops;
                var center = FromSvg(c[0] + c[2] / 2f, c[1] + c[3] / 2f, CrystalY + 0.012f);
                Box("lens", center, new Vec3(c[2] * K, 0.024f, c[3] * K), 0f, 0f, "", false);
            }
        }

        private void Overlay(string name, string material, float lift)
        {
            DiscMesh(MeshFor(material, "", false), GlassRadius(), CrystalY + lift, true);
        }

        /// <summary>Hattın içini dolduran yatay disk. svgUv: 400x560'lık önden çizimin koordinatıyla eşle (kusur katmanları).</summary>
        private void DiscMesh(ShapeMesh mesh, float[] radius, float y, bool svgUv)
        {
            int c = mesh.Add(new Vec3(0f, y, 0f), Vec3.Up, svgUv ? 0.5f : FaceU(0f), svgUv ? 0.5f : FaceV(0f));
            int first = mesh.VertexCount;
            for (int k = 0; k <= _n; k++)
            {
                var p = new Vec3(_sin[k] * radius[k % _n], y, _cos[k] * radius[k % _n]);
                float u, v;
                if (svgUv)
                {
                    u = (WatchFace.CenterX + p.X * WatchFace.Unit) / 400f;
                    v = 1f - (WatchFace.CenterY - p.Z * WatchFace.Unit) / 560f;
                }
                else
                {
                    u = FaceU(p.X);
                    v = FaceV(p.Z);
                }
                mesh.Add(p, Vec3.Up, u, v);
            }
            for (int k = 0; k < _n; k++) mesh.Tri(c, first + k, first + k + 1, Vec3.Up);
        }

        // ------------------------------------------------------------------
        //  Yazılar
        // ------------------------------------------------------------------

        private void BuildLabels(WatchModel model, WatchFace face, string dialText, string serial, bool automatic)
        {
            string genuine = UpperTr(model.Brand ?? "");
            if (dialText == null) dialText = genuine;
            if (face.Brand != null && !string.IsNullOrEmpty(dialText))
            {
                string text = dialText == genuine ? face.Brand.Text : StyleLike(dialText, face.Brand.Text, genuine);
                Labels.Add(FaceLabel(ShapeLabelKind.Brand, text, face.Brand));
            }
            if (face.Date != null) Labels.Add(FaceLabel(ShapeLabelKind.Date, "17", face.Date));
            if (face.Lcd != null) Labels.Add(FaceLabel(ShapeLabelKind.Lcd, "10:08", face.Lcd));

            // Arka kapak: marka, seri numarası, makine (saat çevrilince okunur)
            uint engrave = Mix(model.Style.CaseColor, 0x000000, 0.55f);
            float by = CaseBottom - 0.003f;
            if (!string.IsNullOrEmpty(dialText)) Labels.Add(Back(dialText, new Vec3(0f, by, 0.22f), 0.07f, engrave, true));
            if (!string.IsNullOrEmpty(serial)) Labels.Add(Back("SN " + serial, new Vec3(0f, by, -0.04f), 0.05f, engrave, false));
            Labels.Add(Back(automatic ? "OTOMATİK" : "QUARTZ", new Vec3(0f, by, -0.26f), 0.042f, engrave, false));
        }

        private ShapeLabel FaceLabel(ShapeLabelKind kind, string text, WatchFaceLabel l)
        {
            // Yazının dikey ortası: taban çizgisinin ~0.36 em üstü
            float cy = l.Y - l.Size * 0.36f;
            float dx = l.X - WatchFace.CenterX, dy = l.Y - WatchFace.CenterY;
            float deg = (float)(Math.Atan2(dx, -dy) * 180.0 / Math.PI);
            float r = (float)Math.Sqrt(dx * dx + dy * dy);
            bool onDial = r <= WatchFace.RadiusAt(Face.DialR, deg) + 2f;
            float y = onDial ? DialLevel + 0.002f : TopY + 0.002f;
            return new ShapeLabel
            {
                Kind = kind,
                Text = text,
                Position = FromSvg(l.X, cy, y),
                Height = l.Size * K,
                Color = l.Color,
                Bold = l.Bold,
                Italic = l.Italic,
            };
        }

        private static ShapeLabel Back(string text, Vec3 pos, float height, uint color, bool bold) =>
            new ShapeLabel { Kind = ShapeLabelKind.Engraving, Text = text, Position = pos, Height = height, Color = color, Bold = bold, Back = true };

        // ------------------------------------------------------------------
        //  Basit parçalar
        // ------------------------------------------------------------------

        /// <summary>Kutu: önce X ekseni etrafında 'pitch', sonra Y ekseni etrafında 'yaw' derece döndürülür.</summary>
        private void Box(string material, Vec3 center, Vec3 size, float yaw, float pitch, string pivot = "", bool shadows = true)
        {
            var mesh = MeshFor(material, pivot, shadows);
            Vec3 Tr(Vec3 v) => v.Pitch(pitch).Yaw(yaw) + center;
            float hx = size.X / 2f, hy = size.Y / 2f, hz = size.Z / 2f;
            var normals = new[] { new Vec3(1, 0, 0), new Vec3(-1, 0, 0), new Vec3(0, 1, 0), new Vec3(0, -1, 0), new Vec3(0, 0, 1), new Vec3(0, 0, -1) };
            foreach (var n in normals)
            {
                // Yüzün iki kenar yönü
                Vec3 a = Math.Abs(n.X) > 0.5f ? new Vec3(0, 1, 0) : new Vec3(1, 0, 0);
                Vec3 b = Vec3.Cross(n, a);
                var c = new Vec3(n.X * hx, n.Y * hy, n.Z * hz);
                Vec3 ea = new Vec3(a.X * hx, a.Y * hy, a.Z * hz), eb = new Vec3(b.X * hx, b.Y * hy, b.Z * hz);
                var wn = n.Pitch(pitch).Yaw(yaw);
                int i0 = mesh.Add(Tr(c - ea - eb), wn, FaceU(center.X), FaceV(center.Z));
                int i1 = mesh.Add(Tr(c + ea - eb), wn, FaceU(center.X), FaceV(center.Z));
                int i2 = mesh.Add(Tr(c - ea + eb), wn, FaceU(center.X), FaceV(center.Z));
                int i3 = mesh.Add(Tr(c + ea + eb), wn, FaceU(center.X), FaceV(center.Z));
                mesh.Tri(i0, i1, i2, wn);
                mesh.Tri(i1, i3, i2, wn);
            }
        }

        /// <summary>start noktasından 'dir' yönünde silindir. ribs: kurma kolu tırtıkları, cap: iki ucu kapalı.</summary>
        private void Cylinder(string material, Vec3 start, Vec3 dir, float radius, float length, int seg, bool ribs = false, bool cap = true, string pivot = "")
        {
            var mesh = MeshFor(material, pivot);
            dir = dir.Normalized;
            var side = Math.Abs(dir.Y) > 0.9f ? new Vec3(1f, 0f, 0f) : Vec3.Up;
            var e1 = Vec3.Cross(dir, side).Normalized;
            var e2 = Vec3.Cross(dir, e1).Normalized;
            var end = start + dir * length;
            int b0 = mesh.VertexCount;
            for (int i = 0; i <= seg; i++)
            {
                double a = i * 2.0 * Math.PI / seg;
                float rr = radius * (ribs && i % 2 == 1 ? 0.9f : 1f);
                var n = e1 * (float)Math.Cos(a) + e2 * (float)Math.Sin(a);
                mesh.Add(start + n * rr, n, 0f, 0f);
                mesh.Add(end + n * rr, n, 0f, 0f);
            }
            for (int i = 0; i < seg; i++)
            {
                int a = b0 + i * 2;
                var n = mesh.Normals[a];
                mesh.Tri(a, a + 1, a + 2, n);
                mesh.Tri(a + 1, a + 3, a + 2, n);
            }
            if (!cap) return;
            Disc(material, end, dir, radius, seg, pivot);
            Disc(material, start, -dir, radius, seg, pivot);
        }

        private void Disc(string material, Vec3 center, Vec3 normal, float radius, int seg, string pivot = "")
        {
            var mesh = MeshFor(material, pivot);
            normal = normal.Normalized;
            var side = Math.Abs(normal.Y) > 0.9f ? new Vec3(1f, 0f, 0f) : Vec3.Up;
            var e1 = Vec3.Cross(normal, side).Normalized;
            var e2 = Vec3.Cross(normal, e1).Normalized;
            int c = mesh.Add(center, normal, 0f, 0f);
            int first = mesh.VertexCount;
            for (int i = 0; i <= seg; i++)
            {
                double a = i * 2.0 * Math.PI / seg;
                mesh.Add(center + (e1 * (float)Math.Cos(a) + e2 * (float)Math.Sin(a)) * radius, normal, 0f, 0f);
            }
            for (int i = 0; i < seg; i++) mesh.Tri(c, first + i, first + i + 1, normal);
        }

        private void Sphere(string material, Vec3 center, float radius, int seg)
        {
            var mesh = MeshFor(material);
            int rings = seg / 2;
            int b0 = mesh.VertexCount;
            for (int j = 0; j <= rings; j++)
            {
                double phi = Math.PI * j / rings;
                for (int i = 0; i <= seg; i++)
                {
                    double th = 2.0 * Math.PI * i / seg;
                    var n = new Vec3((float)(Math.Sin(phi) * Math.Cos(th)), (float)Math.Cos(phi), (float)(Math.Sin(phi) * Math.Sin(th)));
                    mesh.Add(center + n * radius, n, 0f, 0f);
                }
            }
            for (int j = 0; j < rings; j++)
                for (int i = 0; i < seg; i++)
                {
                    int a = b0 + j * (seg + 1) + i, b = a + seg + 1;
                    var n = mesh.Normals[a];
                    mesh.Tri(a, b, a + 1, n);
                    mesh.Tri(a + 1, b, b + 1, n);
                }
        }

        // ------------------------------------------------------------------
        //  Yardımcılar
        // ------------------------------------------------------------------

        public static uint Mix(uint a, uint b, float t)
        {
            int Ch(uint c, int s) => (int)((c >> s) & 0xFF);
            uint r = (uint)Math.Round(Ch(a, 16) + (Ch(b, 16) - Ch(a, 16)) * t);
            uint g = (uint)Math.Round(Ch(a, 8) + (Ch(b, 8) - Ch(a, 8)) * t);
            uint bl = (uint)Math.Round(Ch(a, 0) + (Ch(b, 0) - Ch(a, 0)) * t);
            return (r << 16) | (g << 8) | bl;
        }

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;

        /// <summary>Türkçe büyük harf (i → İ, ı → I), Fakes'teki ile aynı.</summary>
        /// <summary>
        /// Taklitteki hatalı marka yazısını kadrandaki yazım biçimine uydurur: kadranda "Cartir" yazıyorsa taklit de
        /// küçük harfle, "DIZEL" gibi noktasız yazılıyorsa taklit de noktasız yazılır (yalnızca harf hatası ele verir).
        /// </summary>
        public static string StyleLike(string text, string styled, string plain)
        {
            if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(styled) || styled == plain) return text;
            if (plain.IndexOf('İ') >= 0 && styled.IndexOf('İ') < 0 && styled.IndexOf('i') < 0) text = text.Replace('İ', 'I');
            bool title = styled.Length > 1 && char.IsUpper(styled[0]) && styled.Substring(1).Any(char.IsLower);
            if (title) text = text.Substring(0, 1) + text.Substring(1).Replace('I', 'ı').Replace('İ', 'i').ToLowerInvariant();
            return text;
        }

        public static string UpperTr(string s) => (s ?? "").Replace('i', 'İ').Replace('ı', 'I').ToUpperInvariant();
    }
}
