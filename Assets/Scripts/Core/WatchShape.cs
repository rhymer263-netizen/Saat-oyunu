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
        Marks,
        CalPlate,
        CalBridge,
        CalBalance,
        CalRotor,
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
        /// <summary>Doluysa yazı bir yay üstündedir: her harf ayrı yerde ve ayrı açıda (arka kapağın halkası).</summary>
        public List<ShapeGlyph> Glyphs;
    }

    /// <summary>Yay üstündeki tek harf. Deg: arkadan bakınca saat yönünde dönüş.</summary>
    public struct ShapeGlyph
    {
        public string Text;
        public Vec3 Position;
        public float Deg;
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

        public const string HourPivot = "hour", MinutePivot = "minute", SecondPivot = "second", GmtPivot = "gmt", TourbillonPivot = "tourbillon",
            BalancePivot = "balance", RotorPivot = "rotor";

        public readonly List<ShapeMesh> Meshes = new List<ShapeMesh>();
        public readonly Dictionary<string, ShapeMaterial> Materials = new Dictionary<string, ShapeMaterial>();
        public readonly List<ShapeLabel> Labels = new List<ShapeLabel>();
        public readonly List<ShapePivot> Pivots = new List<ShapePivot>();

        /// <summary>Resources yolları (uzantısız). Çizimi olmayan modelde null.</summary>
        public string FaceTexture, HandsTexture, StrapTexture, MarksTexture;
        /// <summary>Cam arka kapaktan görünen makinenin dokuları (ör. Art/Watch3D/cal_altin); kapağı kapalı saatte null.</summary>
        public string CaliberTexture;
        /// <summary>İçindeki makine mekanik mi, pilli mi? Yalnızca mekanik olan camdan görünür.</summary>
        public bool Mechanical;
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

        private const float CaseBottom = -0.30f;
        private const float CaseTop = 0.15f;
        private const float DialLevel = 0.10f;
        private const int Segments = 240;

        // ------------------------------------------------------------------
        //  Kurulum
        // ------------------------------------------------------------------

        /// <summary>
        /// dialText: kadrandaki marka yazısı (taklitte harf hatası olabilir; boşsa model markası),
        /// serial: arka kapaktaki seri numarası, automatic: arka kapakta OTOMATİK mi yazsın, mechanical: içinde
        /// gerçekten mekanik makine mi var (pilli taklidin kapağında OTOMATİK yazar ama kapağı kapalıdır).
        /// </summary>
        public static WatchShape Build(WatchModel model, int defects, int seed, string dialText = null, string serial = null, bool? automatic = null,
            bool? mechanical = null)
        {
            var s = new WatchShape();
            bool auto = automatic ?? Fakes.IsAutomatic(model);
            s.Mechanical = !model.Style.Digital && (mechanical ?? auto);
            s.Create(model, defects, seed, dialText, serial, auto);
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
                if (face.Marks) MarksTexture = "Art/Watch3D/" + model.Id + "_marks";
            }
            if (!face.Digital && HasGlassBack(model, Mechanical)) CaliberTexture = "Art/Watch3D/cal_" + CaliberName(model);

            _n = Segments;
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
            BuildBack(face);
            BuildBlocks(face);
            BuildCrowns(face);
            BuildStraps(face, wornStrap);
            if (MarksTexture != null) BuildMarks();
            if (face.Hands) BuildHands(face);
            if (face.Tourbillon != null) BuildTourbillon(face);
            BuildCrystal(face);
            if (dirty) Overlay("Dirt", "fxDirt", 0.002f);
            if (scratched) Overlay("Scratches", "fxScratch", 0.004f);
            if (broken) Overlay("Cracks", "fxCrack", 0.006f);
            BuildLabels(model, face, dialText, serial, automatic);
        }

        /// <summary>
        /// Arkası cam mı? Yalnızca mekanik makine camdan görünür: pilli saatin kapağı düz çeliktir, dalgıç saatininki de
        /// suya dayansın diye vidalı ve kapalıdır.
        /// </summary>
        public static bool HasGlassBack(WatchModel model, bool mechanical)
            => mechanical && !model.Style.Digital && !IsDiver(model);

        private static bool IsDiver(WatchModel model) => ("," + (model.Style.Features ?? "") + ",").Contains(",diver,");

        /// <summary>Makinenin görünüşü: sınıf yükseldikçe süslenir.</summary>
        private static string CaliberName(WatchModel model)
        {
            if (model.Tier >= WatchTier.UltraLuks) return "siyah";
            return model.Tier >= WatchTier.Premium ? "altin" : "celik";
        }

        private bool Has(string feature) => ("," + (_model.Style.Features ?? "") + ",").Contains("," + feature + ",");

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
            Mat("brushed", Mix(caseColor, 0x000000, 0.04f), metal, gloss * 0.72f);
            Mat("dark", Mix(caseColor, 0x000000, 0.7f), metal * 0.6f, gloss * 0.5f);
            Mat("back", Mix(caseColor, 0xFFFFFF, 0.12f), metal, gloss * 0.9f);
            if (textured)
            {
                Mat("top", faceTint, plastic ? 0.02f : 0.6f, plastic ? 0.4f : gloss * 0.9f, ShapeTexture.Face);
                Mat("dial", faceTint, 0.05f, st.Digital ? 0.25f : 0.42f * (dirty ? 0.6f : 1f), ShapeTexture.Face);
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
            uint linkColor = worn ? Mix(st.CaseColor, 0x8A7A5C, 0.35f) : dirty ? Mix(st.CaseColor, 0x594733, 0.2f) : st.CaseColor;
            Mat("link", Mix(linkColor, 0x000000, 0.05f), metal, worn ? 0.35f : 0.62f);
            Mat("linkShine", Mix(linkColor, 0xFFFFFF, 0.06f), metal, worn ? 0.45f : 0.86f);
            Mat("marks", 0xFFFFFF, 0.45f, 0.75f, ShapeTexture.Marks, ShapeBlend.Cutout);
            Mat("engraving", Mix(st.CaseColor, 0x000000, 0.72f), 0.2f, 0.3f);
            Mat("screw", CaliberTexture != null && model.Tier >= WatchTier.Premium ? 0x2F4FA8u : 0xB9BEC5u, 0.85f, 0.85f);
            if (CaliberTexture != null)
            {
                Mat("calPlate", 0xFFFFFF, 0.45f, 0.6f, ShapeTexture.CalPlate);
                Mat("calBridge", 0xFFFFFF, 0.55f, 0.7f, ShapeTexture.CalBridge, ShapeBlend.Cutout);
                Mat("calBalance", 0xFFFFFF, 0.6f, 0.75f, ShapeTexture.CalBalance, ShapeBlend.Cutout);
                Mat("calRotor", 0xFFFFFF, 0.6f, 0.78f, ShapeTexture.CalRotor, ShapeBlend.Cutout);
            }
            Mat("glass", 0xFFFFFF, 0f, 0.96f, ShapeTexture.None, ShapeBlend.Fade, 0.045f);
            Mat("lens", 0xFFFFFF, 0f, 0.98f, ShapeTexture.None, ShapeBlend.Fade, 0.12f);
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
            for (int k = 0; k < _n; k++) r[k] = Math.Max(0f, (WatchFace.RadiusAt(svg, k * 360f / _n) * scale + offsetSvg) * K);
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

            // Kasa yanları: altta ve üstte parlak pah, arada fırçalı yan yüz (arka kapak: BuildBack)
            Band("case", At(Scale(c, 0.86f), BackLevel), At(Scale(c, 0.945f), -0.245f));
            Band("case", At(Scale(c, 0.945f), -0.245f), At(Scale(c, 0.985f), -0.195f));
            Band("case", At(Scale(c, 0.985f), -0.195f), At(Scale(c, 0.998f), -0.15f));
            Band("brushed", At(Scale(c, 0.998f), -0.15f), At(Scale(c, 1.002f), -0.05f));
            Band("brushed", At(Scale(c, 1.002f), -0.05f), At(Scale(c, 0.998f), 0.065f));
            Band("case", At(Scale(c, 0.998f), 0.065f), At(Scale(c, 0.972f), 0.125f));
            Band("case", At(Scale(c, 0.972f), 0.125f), At(Scale(c, 0.94f), CaseTop));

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
                if (Has("fluted"))
                {
                    // Tırtıklı çerçeve: gerçek yivler ışığı ayrı ayrı yakalar
                    Flutes(bezelFoot.R, At(Lerp(dial, bez, 0.12f), CaseTop + h), CaseTop, 72);
                }
                else
                {
                    Band("case", bezelFoot, wallTop);
                    Band("top", wallTop, edge);
                    Band("top", edge, flat);
                }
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

        /// <summary>Dıştan içe yükselen yivli halka: her yiv iki eğik düz yüzden oluşur.</summary>
        private void Flutes(float[] outer, Ring inner, float footY, int count)
        {
            var mesh = MeshFor("case");
            for (int i = 0; i < count * 2; i++)
            {
                float d0 = i * 180f / count, d1 = (i + 1) * 180f / count;
                float l0 = i % 2 == 0 ? 0f : 0.022f, l1 = i % 2 == 0 ? 0.022f : 0f;
                Vec3 P(float deg, float[] r, float y) => new Vec3(0f, 0f, r[(int)Math.Round(deg / 360f * _n) % _n]).Yaw(deg) + Vec3.Up * y;
                Vec3 a0 = P(d0, outer, footY), a1 = P(d1, outer, footY);
                Vec3 b0 = P(d0, Offset(outer, -0.004f), footY + 0.045f + l0), b1 = P(d1, Offset(outer, -0.004f), footY + 0.045f + l1);
                Vec3 c0 = P(d0, inner.R, inner.Y - 0.012f + l0), c1 = P(d1, inner.R, inner.Y - 0.012f + l1);
                var side = new Vec3(0f, 0f, 1f).Yaw((d0 + d1) / 2f);
                Quad(mesh, a0, a1, b0, b1, side);
                Quad(mesh, b0, b1, c0, c1, Vec3.Up);
            }
        }

        /// <summary>Düz yüzlü dörtgen (a-b alt kenar, c-d üst kenar); dışı 'facing' yönüne bakar.</summary>
        private static void Quad(ShapeMesh mesh, Vec3 a, Vec3 b, Vec3 c, Vec3 d, Vec3 facing)
        {
            var n = Vec3.Cross(b - a, c - a);
            if (n.Length < 1e-9f) n = Vec3.Cross(d - b, c - b);
            n = n.Length < 1e-9f ? facing.Normalized : n.Normalized;
            if (Vec3.Dot(n, facing) < 0f) n = -n;
            int i = mesh.Add(a, n, 0f, 0f);
            mesh.Add(b, n, 1f, 0f);
            mesh.Add(c, n, 0f, 1f);
            mesh.Add(d, n, 1f, 1f);
            mesh.Tri(i, i + 1, i + 2, n);
            mesh.Tri(i + 1, i + 3, i + 2, n);
        }

        // ------------------------------------------------------------------
        //  Arka kapak: vidalı halka, safir cam ve arkasında çalışan makine (pilli ve dalgıçta kapalı)
        // ------------------------------------------------------------------

        private const float BackLevel = -0.272f;
        /// <summary>Kapağın kabarık halkasının iç (cam) ve dış yarıçapı.</summary>
        private float _windowR, _ringR;

        private void BuildBack(WatchFace face)
        {
            var c = Table(face.CaseR);
            float min = float.MaxValue;
            foreach (float r in c) min = Math.Min(min, r);
            _ringR = min * 0.83f;
            _windowR = Math.Max(_ringR * 0.6f, _ringR - 0.17f);
            float w = _windowR;
            Band("back", At(Flat(_ringR + 0.008f), BackLevel), At(Scale(c, 0.86f), BackLevel));
            Band("case", At(Flat(_ringR - 0.012f), CaseBottom), At(Flat(_ringR + 0.008f), BackLevel));
            if (CaliberTexture == null)
            {
                BuildClosedBack(w);
            }
            else
            {
                Band("back", At(Flat(w + 0.014f), CaseBottom), At(Flat(_ringR - 0.012f), CaseBottom));
                Band("case", At(Flat(w), CaseBottom + 0.014f), At(Flat(w + 0.014f), CaseBottom));
                Band("dark", At(Flat(w), PlateLevel), At(Flat(w), CaseBottom + 0.014f));
                BuildCaliber(w);
                BackPlate("glass", "", w, CaseBottom + 0.012f, 1, 0f, true);
            }
            if (IsDiver(_model))
            {
                // Dalgıçta kapak vida gibi çevrilerek kapanır: çevresinde anahtar yuvaları
                foreach (float deg in new[] { 50f, 77f, 103f, 130f, 230f, 257f, 283f, 310f })
                    Box("dark", new Vec3(0f, CaseBottom + 0.004f, _ringR - 0.012f).Yaw(deg), new Vec3(0.075f, 0.012f, 0.036f), deg, 0f);
                return;
            }
            // Kapağın vidaları
            float mid = (_ringR + w) / 2f;
            foreach (float deg in new[] { 62f, 90f, 118f, 242f, 270f, 298f })
            {
                var at = new Vec3(0f, CaseBottom + 0.004f, mid).Yaw(deg);
                Cylinder("dark", at, -Vec3.Up, 0.034f, 0.0055f, 16);
                Cylinder("screw", at, -Vec3.Up, 0.028f, 0.012f, 16);
                Box("dark", at - Vec3.Up * 0.0115f, new Vec3(0.05f, 0.003f, 0.009f), deg * 2.3f, 0f);
            }
        }

        /// <summary>Kapalı kapağın hafif çukur ortası.</summary>
        private const float ClosedLevel = CaseBottom + 0.012f;

        private void BuildClosedBack(float w)
        {
            float r = w - 0.012f;
            Band("back", At(new float[_n], ClosedLevel), At(Flat(r - 0.014f), ClosedLevel));
            Band("case", At(Flat(r - 0.014f), ClosedLevel), At(Flat(r), CaseBottom));
            Band("back", At(Flat(r), CaseBottom), At(Flat(_ringR - 0.012f), CaseBottom));
            if (!IsDiver(_model)) return;
            // Dalgıç: ortada kazınmış üç dalga
            var mesh = MeshFor("engraving", "", false);
            const int steps = 72;
            for (int row = 0; row < 3; row++)
            {
                float z0 = r * (0.40f - row * 0.23f), half = (float)Math.Sqrt(0.62f * r * r - z0 * z0);
                Vec3 P(int i, float side)
                {
                    float t = i / (float)steps * 2f - 1f;
                    // Çizgi uçlara doğru incelir
                    float thick = r * 0.026f * (float)Math.Sqrt(Math.Max(0f, 1f - t * t));
                    return new Vec3(t * half, ClosedLevel - 0.004f, z0 + (float)Math.Sin(t * half / r * 13f + row * 1.4f) * r * 0.062f + side * thick);
                }
                for (int i = 0; i < steps; i++) Quad(mesh, P(i, -1f), P(i + 1, -1f), P(i, 1f), P(i + 1, 1f), -Vec3.Up);
            }
        }

        private const float PlateLevel = -0.150f;

        private void BuildCaliber(float w)
        {
            // Doku karesi makinenin tamamını kaplar; camın kenarından biraz taşar.
            float r = w * 1.02f;
            BackPlate("calPlate", "", w, PlateLevel, 1, 0f, true);
            BackPlate("calBridge", "", r, PlateLevel - 0.052f, 7, 0.0062f, false);
            // Denge çarkı: saniyede birkaç kez ileri geri salınır
            var bal = new Vec3(-(BalanceX - 160f) / 160f * r, PlateLevel - 0.030f, (160f - BalanceY) / 160f * r);
            Pivots.Add(new ShapePivot { Name = BalancePivot, Position = bal });
            BackPlate("calBalance", BalancePivot, r * BalanceR / 160f, 0f, 4, 0.004f, false);
            // Rotor: saat çevrilince ağırlığıyla döner
            Pivots.Add(new ShapePivot { Name = RotorPivot, Position = new Vec3(0f, PlateLevel - 0.092f, 0f) });
            BackPlate("calRotor", RotorPivot, r * 0.985f, 0f, 6, 0.005f, false);
        }

        /// <summary>Denge çarkının makine çizimindeki yeri (320'lik tuval; Tools/ArtGen/caliber-art.js ile aynı).</summary>
        private const float BalanceX = 92f, BalanceY = 222f, BalanceR = 50f;

        private float[] Flat(float r)
        {
            var a = new float[_n];
            for (int i = 0; i < _n; i++) a[i] = r;
            return a;
        }

        /// <summary>
        /// Arkaya bakan dokulu plaka; layers > 1 ise üst üste konup kalınlık verir (y: en dıştaki kat). Arkadan bakınca
        /// 12 yukarıda ve doku düz okunur.
        /// </summary>
        private void BackPlate(string material, string pivot, float r, float y, int layers, float gap, bool round)
        {
            var mesh = MeshFor(material, pivot, material != "glass");
            var down = -Vec3.Up;
            for (int l = layers - 1; l >= 0; l--)
            {
                float yy = y + l * gap;
                if (round)
                {
                    int c = mesh.Add(new Vec3(0f, yy, 0f), down, 0.5f, 0.5f);
                    int first = mesh.VertexCount;
                    for (int k = 0; k <= _n; k++) mesh.Add(new Vec3(_sin[k] * r, yy, _cos[k] * r), down, 0.5f - _sin[k] * 0.5f, 0.5f + _cos[k] * 0.5f);
                    for (int k = 0; k < _n; k++) mesh.Tri(c, first + k, first + k + 1, down);
                    continue;
                }
                int i = mesh.Add(new Vec3(-r, yy, -r), down, 1f, 0f);
                mesh.Add(new Vec3(r, yy, -r), down, 0f, 0f);
                mesh.Add(new Vec3(-r, yy, r), down, 1f, 1f);
                mesh.Add(new Vec3(r, yy, r), down, 0f, 1f);
                mesh.Tri(i, i + 1, i + 2, down);
                mesh.Tri(i + 1, i + 3, i + 2, down);
            }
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
                        BuildLug(center.X, b.W * K, center.Z >= 0f ? 1f : -1f, LugTip(b));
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

        private static float LugTip(WatchFaceBlock b)
        {
            float cy = b.Y + b.H / 2f;
            return (Math.Abs(WatchFace.CenterY - cy) + b.H / 2f) * K + 0.05f;
        }

        /// <summary>Kıvrımlı kulp: kasadan çıkar, incelerek bileğe doğru iner; kenarları parlak pahlı.</summary>
        private void BuildLug(float x, float w, float sz, float tip)
        {
            const int steps = 10;
            float z0 = tip - 0.62f;
            var rows = new Vec3[steps + 1][];
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float z = z0 + (tip - z0) * t;
                float top = 0.082f - 0.20f * t * t * (0.55f + 0.45f * t), bottom = -0.19f - 0.055f * t;
                float hw = w * (0.60f - 0.13f * t), bev = 0.028f + 0.012f * t;
                float shift = t > 0.92f ? 0.02f : 0f;
                top -= shift;
                bottom += shift;
                z = i == steps ? tip : z;
                rows[i] = new[]
                {
                    new Vec3(x - hw, bottom, sz * z), new Vec3(x - hw, top - bev, sz * z), new Vec3(x - hw + bev, top, sz * z),
                    new Vec3(x + hw - bev, top, sz * z), new Vec3(x + hw, top - bev, sz * z), new Vec3(x + hw, bottom, sz * z),
                };
            }
            for (int j = 0; j < 6; j++)
            {
                int j2 = (j + 1) % 6;
                var mesh = MeshFor(j == 1 || j == 3 ? "case" : "brushed");
                int b0 = mesh.VertexCount;
                var mid = new Vec3(j < 2 ? -1f : j == 3 || j == 4 ? 1f : 0f, j == 5 ? -1f : j == 0 || j == 4 ? 0f : 1f, 0f);
                for (int i = 0; i <= steps; i++)
                {
                    var along = rows[Math.Min(steps, i + 1)][j] - rows[Math.Max(0, i - 1)][j];
                    var n = Vec3.Cross(rows[i][j2] - rows[i][j], along).Normalized;
                    if (Vec3.Dot(n, mid) < 0f) n = -n;
                    mesh.Add(rows[i][j], n, 0f, 0f);
                    mesh.Add(rows[i][j2], n, 0f, 0f);
                }
                for (int i = 0; i < steps; i++)
                {
                    int a = b0 + i * 2;
                    mesh.Tri(a, a + 1, a + 2, mid);
                    mesh.Tri(a + 1, a + 3, a + 2, mid);
                }
            }
            var cap = MeshFor("case");
            var e = rows[steps];
            var outw = new Vec3(0f, 0f, sz);
            Quad(cap, e[0], e[5], e[1], e[4], outw);
            Quad(cap, e[1], e[4], e[2], e[3], outw);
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
                        if (c.Kind == WatchFaceCrownKind.Crown)
                        {
                            // Tırtıklı gövde, iki ucunda parlak bilezik ve kabarık uç
                            Cylinder("case", crownStart, dir, r * 0.95f, len, 28);
                            Ribs("case", crownStart + dir * (len * 0.12f), dir, r, len * 0.72f, 22);
                            Cylinder("case", crownStart + dir * len, dir, r * 0.72f, 0.012f, 24);
                        }
                        else Cylinder("case", crownStart, dir, r, len, 24);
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
            // Tokanın gölgesi arka kapağa düşmesin
            MeshFor("buckle", "", false);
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
                float tip = top ? lugEnd : lugBottom;
                float start = Math.Min(WatchFace.RadiusAt(face.CaseR, top ? 0f : 180f) * 0.9f, CaseCover(face.CaseR, s, top) * 0.96f) * K;
                if (tip > 0f) tip += 0.05f;
                Strap(s, sz, start, Math.Max(tip - start, 0.1f), worn && !top ? 0.6f : 0f, !top);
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

        /// <summary>Kayışın orta çizgisi: kulpların arasında düz çıkar, sonra bileğe doğru kıvrılır.</summary>
        private sealed class StrapPath
        {
            public readonly List<Vec3> P = new List<Vec3>();
            public readonly List<float> A = new List<float>();
            public const float Step = 0.02f;
            private readonly float _sz;

            public StrapPath(float sz, float startZ, float lead, float length)
            {
                _sz = sz;
                var p = new Vec3(0f, -0.055f, sz * startZ);
                float angle = 0f, dist = 0f;
                while (dist <= length + Step)
                {
                    P.Add(p);
                    A.Add(angle);
                    double a = angle * Math.PI / 180.0;
                    p = p + new Vec3(0f, -(float)Math.Sin(a), sz * (float)Math.Cos(a)) * Step;
                    dist += Step;
                    // Kulpun içinde hafif eğim, ucundan sonra yumuşakça artan kıvrım
                    float t = dist - lead;
                    angle += (t < 0f ? 26f : t < 0.35f ? 34f + 74f * t : 60f) * Step;
                }
            }

            public Vec3 At(float s, out Vec3 up, out Vec3 dir)
            {
                float f = Math.Max(0f, Math.Min(P.Count - 1.001f, s / Step));
                int i = (int)f;
                float t = f - i;
                double a = (A[i] + (A[i + 1] - A[i]) * t) * Math.PI / 180.0;
                up = new Vec3(0f, (float)Math.Cos(a), _sz * (float)Math.Sin(a));
                dir = new Vec3(0f, -(float)Math.Sin(a), _sz * (float)Math.Cos(a));
                return P[i] + (P[i + 1] - P[i]) * t;
            }
        }

        private void Strap(WatchFaceStrap s, float sz, float startZ, float lead, float missing, bool lower)
        {
            float length = lead + 2.7f - missing;
            var path = new StrapPath(sz, startZ, lead, length);
            float w = (s.X1 - s.X0) * K, xc = ((s.X0 + s.X1) / 2f - WatchFace.CenterX) * K;
            if (s.Kind == WatchFaceStrapKind.Bracelet) Bracelet(path, xc, w, lead, length, lower && missing <= 0f);
            else Band(path, s, xc, w, lead, length, lower);
            Vec3 up, dir;
            float extent = Math.Abs(path.At(length / 2f, out up, out dir).Z) + 0.3f;
            if (extent > Extent) Extent = extent;
        }

        // ---- Metal bilezik: her bakla ayrı bir parça ----

        private void Bracelet(StrapPath path, float xc, float w, float lead, float length, bool clasp)
        {
            bool jubilee = Has("jubilee"), president = Has("president"), half = Has("halfmoon"), wide = Has("integrated");
            float pitch = president ? 0.155f : jubilee ? 0.185f : 0.19f;
            const float thick = 0.105f, gap = 0.011f;
            // Kasaya oturan ara bakla
            float first = Math.Max(lead, 0.12f);
            Link("link", path, 0f, first - gap, xc, w * (wide ? 1.22f : 1f), thick, 0.014f, false);
            float s = first;
            int row = 0;
            float end = clasp ? length - 0.62f : length;
            while (s + pitch <= end + 0.001f)
            {
                // Bilezik tokaya doğru incelir
                float width = w * ((wide ? 1.13f : 1f) - (wide ? 0.33f : 0.2f) * Math.Min(1f, s / length));
                float a = s, b = s + pitch - gap;
                if (jubilee)
                {
                    float side = width * 0.27f, mid = (width - 2f * side) / 3f;
                    Link("link", path, a, b, xc - (width - side) / 2f, side - gap * 0.6f, thick, 0.018f, false);
                    Link("link", path, a, b, xc + (width - side) / 2f, side - gap * 0.6f, thick, 0.018f, false);
                    for (int h = 0; h < 2; h++)
                        for (int m = -1; m <= 1; m++)
                            Link("linkShine", path, a + h * pitch / 2f, a + (h + 1) * pitch / 2f - gap * 0.8f, xc + m * mid, mid - gap * 0.6f, thick, 0.012f, true);
                }
                else if (half)
                {
                    Link(row % 2 == 0 ? "linkShine" : "link", path, a, b, xc, width, thick, 0.02f, false);
                }
                else
                {
                    float side = width * (president ? 0.31f : 0.28f), mid = width - 2f * side;
                    Link("link", path, a, b, xc - (width - side) / 2f, side - gap * 0.6f, thick, 0.018f, president);
                    Link("link", path, a, b, xc + (width - side) / 2f, side - gap * 0.6f, thick, 0.018f, president);
                    // Orta bakla yarım adım kayık durur, parlaktır
                    float shift = president || wide ? 0f : pitch * 0.12f;
                    Link("linkShine", path, a + shift, b + shift, xc, mid - gap * 0.6f, thick * 1.04f, 0.018f, president);
                }
                s += pitch;
                row++;
            }
            if (!clasp) return;
            // Katlanır toka
            float cw = w * 0.86f;
            for (int i = 0; i < 4; i++) Link("link", path, s + i * 0.15f, s + (i + 1) * 0.15f + 0.002f, xc, cw, thick * 1.25f, 0.012f, false);
            Link("linkShine", path, s + 0.60f, s + 0.64f, xc, cw * 0.5f, thick * 1.5f, 0.012f, false);
        }

        /// <summary>
        /// Tek bakla: s0-s1 arasında, kenarları pahlı kutu. round: üstü yay kesitli (başkan ve jübile baklaları).
        /// </summary>
        private void Link(string material, StrapPath path, float s0, float s1, float x, float width, float thick, float bevel, bool round)
        {
            Vec3 up, dir;
            var c = path.At((s0 + s1) / 2f, out up, out dir);
            var right = new Vec3(1f, 0f, 0f);
            float hl = (s1 - s0) / 2f, hw = width / 2f, ht = thick / 2f;
            var mesh = MeshFor(material);
            Vec3 P(float px, float pl, float ph) => new Vec3(x + px, c.Y, c.Z) + dir * pl + up * ph;
            // Boyuna profil: uçta alçak, ortada yüksek
            var prof = new List<float[]>();
            if (round)
            {
                const int n = 6;
                for (int i = 0; i <= n; i++)
                {
                    double t = Math.PI * i / n;
                    prof.Add(new[] { -hl * (float)Math.Cos(t), ht - hl * 0.62f * (1f - (float)Math.Sin(t)) });
                }
            }
            else
            {
                prof.Add(new[] { -hl, ht - bevel });
                prof.Add(new[] { -hl + bevel, ht });
                prof.Add(new[] { hl - bevel, ht });
                prof.Add(new[] { hl, ht - bevel });
            }
            float ix = hw - bevel;
            for (int i = 0; i < prof.Count - 1; i++)
            {
                float l0 = prof[i][0], h0 = prof[i][1], l1 = prof[i + 1][0], h1 = prof[i + 1][1];
                if (round)
                {
                    // Yay boyunca yumuşak ışık
                    int b = mesh.VertexCount;
                    for (int e = 0; e < 2; e++)
                    {
                        float l = e == 0 ? l0 : l1, h = e == 0 ? h0 : h1;
                        var n = up + dir * (l / hl * 0.85f);
                        mesh.Add(P(-ix, l, h), n, 0f, 0f);
                        mesh.Add(P(ix, l, h), n, 0f, 0f);
                    }
                    mesh.Tri(b, b + 1, b + 2, up);
                    mesh.Tri(b + 1, b + 3, b + 2, up);
                }
                else Quad(mesh, P(-ix, l0, h0), P(ix, l0, h0), P(-ix, l1, h1), P(ix, l1, h1), up + dir * (i == 0 ? -0.5f : i == 2 ? 0.5f : 0f));
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    Quad(mesh, P(sx * ix, l0, h0), P(sx * ix, l1, h1), P(sx * hw, l0, h0 - bevel), P(sx * hw, l1, h1 - bevel), up + right * sx);
                    Quad(mesh, P(sx * hw, l0, h0 - bevel), P(sx * hw, l1, h1 - bevel), P(sx * hw, l0, -ht), P(sx * hw, l1, -ht), right * sx);
                }
            }
            float he = prof[0][1];
            Quad(mesh, P(-hw, -hl, -ht), P(hw, -hl, -ht), P(-ix, -hl, he), P(ix, -hl, he), -dir);
            Quad(mesh, P(-hw, hl, -ht), P(hw, hl, -ht), P(-ix, hl, he), P(ix, hl, he), dir);
            Quad(mesh, P(-hw, -hl, -ht), P(hw, -hl, -ht), P(-hw, hl, -ht), P(hw, hl, -ht), -up);
        }

        // ---- Deri, kauçuk, kumaş, hasır: tek parça şerit ----

        private void Band(StrapPath path, WatchFaceStrap s, float xc, float w, float lead, float length, bool lower)
        {
            float tile = Math.Max(0.05f, (s.Y1 - s.Y0) * K);
            bool soft = s.Kind == WatchFaceStrapKind.Leather || s.Kind == WatchFaceStrapKind.Rubber;
            float thick = s.Kind == WatchFaceStrapKind.Nato ? 0.045f : s.Kind == WatchFaceStrapKind.Mesh ? 0.055f : 0.12f;
            const int across = 10;
            int count = (int)(length / 0.055f);
            var top = MeshFor("strapTop");
            var side = MeshFor("strapSide");
            float Thick(float d) => soft ? thick - (thick - 0.065f) * Math.Min(1f, Math.Max(0f, d - lead) / 1.1f) : thick;
            float Half(float d)
            {
                float taper = soft ? 0.16f * Math.Min(1f, Math.Max(0f, d - lead) / 2.2f) : 0f;
                float hw = w / 2f * (1f - taper);
                // Alt kayışın sivri dili
                if (lower && soft && d > length - 0.24f)
                {
                    float t = (d - (length - 0.24f)) / 0.24f;
                    hw *= (float)Math.Sqrt(Math.Max(0.06f, 1f - t * t * 0.94f));
                }
                return hw;
            }
            // Kesit: ortası dolgulu, kenara doğru incelir
            float Pad(float u, float th) => soft ? th * 0.42f * (float)Math.Pow(Math.Abs(u), 3.2) : 0f;
            int baseTop = top.VertexCount, baseSide = side.VertexCount;
            for (int i = 0; i <= count; i++)
            {
                float d = length * i / count;
                Vec3 up, dir;
                var c = path.At(d, out up, out dir);
                float hw = Half(d), th = Thick(d);
                for (int j = 0; j <= across; j++)
                {
                    float u = 2f * j / across - 1f;
                    float slope = soft ? th * 0.42f * 3.2f * (float)Math.Pow(Math.Abs(u), 2.2) * Math.Sign(u) / Math.Max(0.05f, hw) : 0f;
                    var p = new Vec3(xc + u * hw, c.Y, c.Z) + up * (th / 2f - Pad(u, th));
                    top.Add(p, up + new Vec3(slope, 0f, 0f), 0.5f + u * 0.5f, d / tile);
                }
                var bl = new Vec3(xc - hw, c.Y, c.Z) - up * (th / 2f);
                var br = new Vec3(xc + hw, c.Y, c.Z) - up * (th / 2f);
                float edge = th / 2f - Pad(1f, th);
                side.Add(bl, -up, 0f, 0f);
                side.Add(br, -up, 0f, 0f);
                for (int e = -1; e <= 1; e += 2)
                {
                    var n = new Vec3(e, 0f, 0f);
                    side.Add(e < 0 ? bl : br, n, 0f, 0f);
                    side.Add(new Vec3(xc + e * hw, c.Y, c.Z) + up * edge, n, 0f, 0f);
                }
            }
            for (int i = 0; i < count; i++)
            {
                Vec3 up, dir;
                path.At(length * (i + 0.5f) / count, out up, out dir);
                for (int j = 0; j < across; j++)
                {
                    int a = baseTop + i * (across + 1) + j, b = a + across + 1;
                    top.Tri(a, a + 1, b, up);
                    top.Tri(a + 1, b + 1, b, up);
                }
                int q = baseSide + i * 6;
                for (int f = 0; f < 3; f++)
                {
                    var n = f == 0 ? -up : new Vec3(f == 1 ? -1f : 1f, 0f, 0f);
                    side.Tri(q + f * 2, q + f * 2 + 1, q + f * 2 + 6, n);
                    side.Tri(q + f * 2 + 1, q + f * 2 + 7, q + f * 2 + 6, n);
                }
            }
            {
                Vec3 up, dir;
                var c = path.At(length, out up, out dir);
                float hw = Half(length), th = Thick(length);
                var l = new Vec3(xc - hw, c.Y, c.Z);
                var r = new Vec3(xc + hw, c.Y, c.Z);
                Quad(side, l - up * (th / 2f), r - up * (th / 2f), l + up * (th / 2f), r + up * (th / 2f), dir);
            }

            if (s.Kind == WatchFaceStrapKind.Mesh) return;
            if (lower)
            {
                for (int k = 0; k < 6; k++)
                {
                    float d = length - 0.5f - k * 0.19f;
                    if (d < lead + 0.4f) break;
                    Vec3 up, dir;
                    var c = path.At(d, out up, out dir);
                    Disc("hole", new Vec3(xc, c.Y, c.Z) + up * (Thick(d) / 2f + 0.003f), up, 0.026f, 14);
                }
                return;
            }
            // Üst kayışın ucunda çerçeve toka, iğnesi ve iki halka
            {
                Vec3 up, dir;
                var c = path.At(length, out up, out dir);
                float hw = Half(length) + 0.05f;
                // Kutular yalnız X ekseninde döner: açı, kutunun +Z ekseni 'dir' olacak şekilde
                float pitch = (float)(Math.Atan2(-dir.Y, dir.Z) * 180.0 / Math.PI);
                var o = new Vec3(xc, c.Y, c.Z);
                Box("buckle", o, new Vec3(hw * 2f, 0.05f, 0.045f), 0f, pitch);
                Box("buckle", o + dir * 0.23f, new Vec3(hw * 2f + 0.05f, 0.05f, 0.05f), 0f, pitch);
                foreach (float sx in new[] { -1f, 1f })
                    Box("buckle", o + new Vec3(sx * hw, 0f, 0f) + dir * 0.115f, new Vec3(0.045f, 0.05f, 0.27f), 0f, pitch);
                Box("buckle", o + dir * 0.12f + up * 0.03f, new Vec3(0.035f, 0.025f, 0.26f), 0f, pitch);
                foreach (float back in new[] { 0.16f, 0.42f })
                {
                    Vec3 u2, d2;
                    var k = path.At(length - back, out u2, out d2);
                    float h2 = Half(length - back);
                    float p2 = (float)(Math.Atan2(-d2.Y, d2.Z) * 180.0 / Math.PI);
                    Box("strapSide", new Vec3(xc, k.Y, k.Z), new Vec3(h2 * 2f + 0.035f, Thick(length - back) + 0.05f, 0.07f), 0f, p2);
                }
            }
        }

        // ------------------------------------------------------------------
        //  Akrep, yelkovan, saniye, GMT: çizimden alınan dokulu ince plakalar
        // ------------------------------------------------------------------

        private void BuildHands(WatchFace face)
        {
            AddHand(HourPivot, 0, DialLevel + 0.030f);
            AddHand(MinutePivot, 1, DialLevel + 0.042f);
            if (face.GmtHand) AddHand(GmtPivot, 3, DialLevel + 0.052f);
            if (face.SecondHand) AddHand(SecondPivot, 2, DialLevel + 0.060f);
            // Göbek
            float capTop = DialLevel + (face.SecondHand ? 0.072f : 0.056f);
            Cylinder("case", new Vec3(0f, DialLevel + 0.015f, 0f), Vec3.Up, 8f * K, capTop - DialLevel - 0.015f, 20, cap: true);
        }

        /// <summary>Kabarık indeksler ve rakamlar: kadrandaki çizimin üstünde birkaç kat kesik plaka.</summary>
        private void BuildMarks()
        {
            var mesh = MeshFor("marks");
            const float h = FaceTexHalf * K;
            for (int l = 1; l <= 5; l++)
            {
                float y = DialLevel + l * 0.0032f;
                int i = mesh.Add(new Vec3(-h, y, -h), Vec3.Up, 0f, 0f);
                mesh.Add(new Vec3(h, y, -h), Vec3.Up, 1f, 0f);
                mesh.Add(new Vec3(-h, y, h), Vec3.Up, 0f, 1f);
                mesh.Add(new Vec3(h, y, h), Vec3.Up, 1f, 1f);
                mesh.Tri(i, i + 1, i + 2, Vec3.Up);
                mesh.Tri(i + 1, i + 3, i + 2, Vec3.Up);
            }
        }

        private void AddHand(string pivot, int cell, float y)
        {
            Pivots.Add(new ShapePivot { Name = pivot, Position = new Vec3(0f, y, 0f) });
            var mesh = MeshFor("hands", pivot);
            // Üst üste birkaç kat: akrep ve yelkovan ince bir metal parça gibi kalın görünür
            for (int layer = 3; layer >= 0; layer--) HandPlate(mesh, cell, -layer * 0.0032f);
        }

        private static void HandPlate(ShapeMesh mesh, int cell, float y)
        {
            // Hücre: 40 x 160 SVG; mil (20, 130). Yerel: x [-20, 20], z [-30, 130] (12 yönü +Z)
            float l = -20f * K, r = 20f * K, b = -30f * K, t = 130f * K;
            float u0 = cell / 4f, u1 = (cell + 1) / 4f;
            int i0 = mesh.Add(new Vec3(l, y, b), Vec3.Up, u0, 0f);
            int i1 = mesh.Add(new Vec3(r, y, b), Vec3.Up, u1, 0f);
            int i2 = mesh.Add(new Vec3(l, y, t), Vec3.Up, u0, 1f);
            int i3 = mesh.Add(new Vec3(r, y, t), Vec3.Up, u1, 1f);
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
            Dome(MeshFor("glass", "", false), GlassRadius(), CrystalY, false);
            if (face.Cyclops != null)
            {
                var c = face.Cyclops;
                var center = FromSvg(c[0] + c[2] / 2f, c[1] + c[3] / 2f, CrystalY + 0.022f);
                Box("lens", center, new Vec3(c[2] * K, 0.024f, c[3] * K), 0f, 0f, "", false);
            }
        }

        private void Overlay(string name, string material, float lift)
        {
            Dome(MeshFor(material, "", false), GlassRadius(), CrystalY + lift, true);
        }

        /// <summary>
        /// Hattın içini dolduran hafif bombeli cam. svgUv: 400x560'lık önden çizimin koordinatıyla eşle (kusur katmanları).
        /// </summary>
        private void Dome(ShapeMesh mesh, float[] radius, float y, bool svgUv)
        {
            float rise = Has("dome") ? 0.07f : 0.028f;
            var ks = new[] { 0f, 0.3f, 0.55f, 0.75f, 0.9f, 1f };
            int first = mesh.VertexCount;
            foreach (float q in ks)
                for (int k = 0; k <= _n; k++)
                {
                    float r = radius[k % _n];
                    var p = new Vec3(_sin[k] * r * q, y + rise * (1f - q * q), _cos[k] * r * q);
                    var n = new Vec3(_sin[k] * 2f * rise * q, 1f, _cos[k] * 2f * rise * q);
                    float u = svgUv ? (WatchFace.CenterX + p.X * WatchFace.Unit) / 400f : FaceU(p.X);
                    float v = svgUv ? 1f - (WatchFace.CenterY - p.Z * WatchFace.Unit) / 560f : FaceV(p.Z);
                    mesh.Add(p, n, u, v);
                }
            int stride = _n + 1;
            for (int j = 0; j < ks.Length - 1; j++)
                for (int k = 0; k < _n; k++)
                {
                    int a = first + j * stride + k;
                    if (j > 0) mesh.Tri(a, a + 1, a + stride, Vec3.Up);
                    mesh.Tri(a + 1, a + stride + 1, a + stride, Vec3.Up);
                }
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

            // Arka kapağın halkasına kazınmış yazılar: üstte marka ve makine, altta seri numarası (saat çevrilince okunur)
            uint engrave = Mix(model.Style.CaseColor, 0x000000, 0.72f);
            float mid = (_ringR + _windowR) / 2f, size = Math.Min(0.078f, (_ringR - _windowR) * 0.5f);
            string kind = automatic ? "OTOMATİK" : "QUARTZ";
            Labels.Add(Arc(string.IsNullOrEmpty(dialText) ? kind : dialText + " · " + kind, mid, size, engrave, true));
            if (!string.IsNullOrEmpty(serial)) Labels.Add(Arc("SN " + serial, mid, size, engrave, false));
            if (CaliberTexture != null) return;
            if (IsDiver(model)) Labels.Add(Line(model.Tier >= WatchTier.Premium ? "300 METRE" : "200 METRE", -_windowR * 0.42f, size * 1.15f, engrave));
            else
            {
                Labels.Add(Line("PASLANMAZ", size * 0.8f, size, engrave));
                Labels.Add(Line("ÇELİK KAPAK", -size * 0.8f, size, engrave));
            }
        }

        private static float GlyphWidth(char ch)
            => ch == 'I' || ch == 'İ' || ch == ' ' || ch == '·' || ch == '-' ? 0.42f : ch == 'M' || ch == 'O' || ch == 'Q' || ch == '&' ? 0.86f : 0.72f;

        /// <summary>Kapalı kapağın ortasında düz satır (z: ortadan yukarı uzaklık).</summary>
        private static ShapeLabel Line(string text, float z, float height, uint color)
        {
            var label = new ShapeLabel
            {
                Kind = ShapeLabelKind.Engraving, Text = text, Position = new Vec3(0f, ClosedLevel - 0.003f, z),
                Height = height, Color = color, Bold = true, Back = true, Glyphs = new List<ShapeGlyph>(),
            };
            float at = 0f;
            foreach (char ch in text) at -= GlyphWidth(ch) * height / 2f;
            foreach (char ch in text)
            {
                float w = GlyphWidth(ch) * height;
                if (ch != ' ') label.Glyphs.Add(new ShapeGlyph { Text = ch.ToString(), Position = new Vec3(-(at + w / 2f), label.Position.Y, z) });
                at += w;
            }
            return label;
        }

        /// <summary>Arka halkada yay yazısı. upper: 12 yönünde (dışarı okunur), değilse 6 yönünde (düz okunur).</summary>
        private static ShapeLabel Arc(string text, float radius, float height, uint color, bool upper)
        {
            var label = new ShapeLabel
            {
                Kind = ShapeLabelKind.Engraving, Text = text, Position = new Vec3(0f, CaseBottom - 0.003f, upper ? radius : -radius),
                Height = height, Color = color, Bold = true, Back = true, Glyphs = new List<ShapeGlyph>(),
            };
            float total = 0f;
            foreach (char ch in text) total += GlyphWidth(ch) * height;
            // Uzun yazı vidalara değmesin
            float k = Math.Min(1f, 1.75f * radius / Math.Max(0.01f, total));
            label.Height = height * k;
            float at = -total * k / 2f;
            foreach (char ch in text)
            {
                float w = GlyphWidth(ch) * label.Height;
                float deg = (at + w / 2f) / radius * 180f / (float)Math.PI;
                at += w;
                if (ch == ' ') continue;
                // Arkadan bakınca sağ = -X
                float a = deg * (float)Math.PI / 180f;
                var p = upper ? new Vec3(-(float)Math.Sin(a) * radius, label.Position.Y, (float)Math.Cos(a) * radius)
                    : new Vec3(-(float)Math.Sin(a) * radius, label.Position.Y, -(float)Math.Cos(a) * radius);
                label.Glyphs.Add(new ShapeGlyph { Text = ch.ToString(), Position = p, Deg = upper ? deg : -deg });
            }
            return label;
        }

        private ShapeLabel FaceLabel(ShapeLabelKind kind, string text, WatchFaceLabel l)
        {
            // Yazının dikey ortası: taban çizgisinin ~0.36 em üstü
            float cy = l.Y - l.Size * 0.36f;
            float dx = l.X - WatchFace.CenterX, dy = l.Y - WatchFace.CenterY;
            float deg = (float)(Math.Atan2(dx, -dy) * 180.0 / Math.PI);
            float r = (float)Math.Sqrt(dx * dx + dy * dy);
            bool onDial = r <= WatchFace.RadiusAt(Face.DialR, deg) + 2f;
            // Marka yazısı kabarık indekslerin de üstünde dursun, 12 indeksi harfleri örtmesin
            float y = onDial ? DialLevel + (kind == ShapeLabelKind.Brand && MarksTexture != null ? 0.0185f : 0.002f) : TopY + 0.002f;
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

        /// <summary>Kurma kolunun dişleri: her diş ayrı, üçgen kesitli.</summary>
        private void Ribs(string material, Vec3 start, Vec3 dir, float radius, float length, int count)
        {
            var mesh = MeshFor(material);
            dir = dir.Normalized;
            var e1 = Vec3.Cross(dir, Vec3.Up).Normalized;
            var e2 = Vec3.Cross(dir, e1).Normalized;
            Vec3 P(float i, float r) => start + (e1 * (float)Math.Cos(i * Math.PI / count) + e2 * (float)Math.Sin(i * Math.PI / count)) * r;
            for (int i = 0; i < count; i++)
            {
                Vec3 a = P(2 * i, radius * 0.93f), b = P(2 * i + 0.6f, radius * 1.05f), c = P(2 * i + 1.4f, radius * 1.05f), d = P(2 * i + 2, radius * 0.93f);
                var outw = (b + c) * 0.5f - start;
                var l = dir * length;
                Quad(mesh, a, b, a + l, b + l, outw);
                Quad(mesh, b, c, b + l, c + l, outw);
                Quad(mesh, c, d, c + l, d + l, outw);
                Quad(mesh, a, d, b, c, -dir);
                Quad(mesh, a + l, d + l, b + l, c + l, dir);
            }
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
