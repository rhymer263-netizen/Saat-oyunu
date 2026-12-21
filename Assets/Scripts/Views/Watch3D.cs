using System;
using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Saatin 3 boyutlu modeli. Şekil Core/WatchShape'te Unity'siz kurulur (kasa, çerçeve, kadran, kurma kolları,
    /// kulplar, kayış, cam, kusurlar); burada Unity ağlarına, malzemelerine ve yazılarına çevrilir. Kadran, çerçeve
    /// yazıları, akrep-yelkovan ve kayış deseni saatin kendi çiziminden üretilen dokulardır (Resources/Art/Watch3D),
    /// bu yüzden 3D saat resimdekiyle aynı görünür. Model yerel olarak +Y yönüne bakar, saat 12 +Z yönündedir.
    /// </summary>
    public sealed class Watch3D
    {
        public GameObject Root { get; private set; }
        public WatchShape Shape { get; private set; }

        private Transform _hour, _minute, _second, _gmt, _tourbillon, _balance, _rotor;
        private float _clock, _rotorAngle, _rotorSpeed;
        private TextMesh _lcd, _date;
        private bool _stopped;
        private bool _sweep;

        private readonly List<UnityEngine.Object> _owned = new List<UnityEngine.Object>();
        private readonly List<Material> _textMaterials = new List<Material>();
        private Font _font;

        /// <summary>
        /// dialText: kadrandaki marka yazısı (taklitte hatalı olabilir); sweep: saniye akıcı mı (otomatik) yoksa tik tak mı;
        /// serial: arka kapağa kazınan seri numarası. Boş bırakılırsa modelin orijinal değerleri kullanılır.
        /// </summary>
        public static Watch3D Build(WatchModel model, int defects, int seed, Transform parent, int layer,
            string dialText = null, bool? sweep = null, string serial = null)
        {
            var w = new Watch3D();
            w._sweep = sweep ?? Fakes.IsAutomatic(model);
            w._stopped = Repairs.Has(defects, WatchDefect.Bozuk);
            w.Shape = WatchShape.Build(model, defects, seed, dialText, serial, Fakes.IsAutomatic(model),
                w._sweep && Fakes.IsAutomatic(model));
            w.Create(parent, layer);
            return w;
        }

        // ------------------------------------------------------------------
        //  Kurulum
        // ------------------------------------------------------------------

        private void Create(Transform parent, int layer)
        {
            Root = new GameObject("Watch3D");
            Root.transform.SetParent(parent, false);

            var pivots = new Dictionary<string, Transform>();
            foreach (var p in Shape.Pivots)
            {
                var t = new GameObject(p.Name).transform;
                t.SetParent(Root.transform, false);
                t.localPosition = V(p.Position);
                pivots[p.Name] = t;
            }
            pivots.TryGetValue(WatchShape.HourPivot, out _hour);
            pivots.TryGetValue(WatchShape.MinutePivot, out _minute);
            pivots.TryGetValue(WatchShape.SecondPivot, out _second);
            pivots.TryGetValue(WatchShape.GmtPivot, out _gmt);
            pivots.TryGetValue(WatchShape.TourbillonPivot, out _tourbillon);

            pivots.TryGetValue(WatchShape.BalancePivot, out _balance);
            pivots.TryGetValue(WatchShape.RotorPivot, out _rotor);

            var materials = new Dictionary<string, Material>();
            foreach (var kv in Shape.Materials) materials[kv.Key] = MakeMaterial(kv.Value);

            foreach (var sm in Shape.Meshes)
            {
                if (sm.Triangles.Count == 0) continue;
                Transform parentT = Root.transform;
                if (!string.IsNullOrEmpty(sm.Pivot))
                {
                    Transform pt;
                    if (pivots.TryGetValue(sm.Pivot, out pt)) parentT = pt;
                }
                Material mat;
                if (!materials.TryGetValue(sm.Material, out mat) || mat == null) continue;
                AddMesh(sm, parentT, mat);
            }

            foreach (var label in Shape.Labels)
            {
                if (label.Glyphs != null)
                {
                    // Yay üstündeki yazı: her harf kendi yerinde ve açısında
                    foreach (var g in label.Glyphs)
                        Label(new ShapeLabel
                        {
                            Kind = label.Kind, Text = g.Text, Position = g.Position, Height = label.Height, Color = label.Color,
                            Bold = label.Bold, Italic = label.Italic, Back = label.Back,
                        }, g.Deg);
                    continue;
                }
                var tm = Label(label);
                if (tm == null) continue;
                if (label.Kind == ShapeLabelKind.Date) _date = tm;
                if (label.Kind == ShapeLabelKind.Lcd) _lcd = tm;
            }

            SetLayer(Root.transform, layer);
            UpdateTime(0f);
        }

        private void AddMesh(ShapeMesh sm, Transform parent, Material mat)
        {
            int n = sm.Positions.Count;
            var verts = new Vector3[n];
            var norms = new Vector3[n];
            var uvs = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                verts[i] = V(sm.Positions[i]);
                norms[i] = V(sm.Normals[i]);
                uvs[i] = new Vector2(sm.Uv[i * 2], sm.Uv[i * 2 + 1]);
            }
            var mesh = new Mesh { name = sm.Name };
            if (n > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.triangles = sm.Triangles.ToArray();
            mesh.RecalculateBounds();
            _owned.Add(mesh);

            var go = new GameObject(sm.Name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = sm.CastShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.receiveShadows = true;
        }

        private static Vector3 V(Vec3 v) => new Vector3(v.X, v.Y, v.Z);

        // ------------------------------------------------------------------
        //  Zaman
        // ------------------------------------------------------------------

        /// <summary>Akrebi/yelkovanı gerçek saate göre çevirir (bozuk saat 10:08'de durur).</summary>
        public void UpdateTime(float dt)
        {
            var now = DateTime.Now;
            double h, m, s;
            if (_stopped)
            {
                h = 10;
                m = 8;
                s = 37;
            }
            else
            {
                s = now.Second + now.Millisecond / 1000.0;
                m = now.Minute + s / 60.0;
                h = now.Hour % 12 + m / 60.0;
            }
            if (_hour != null) _hour.localRotation = Quaternion.Euler(0f, (float)(h * 30.0), 0f);
            if (_minute != null) _minute.localRotation = Quaternion.Euler(0f, (float)(m * 6.0), 0f);
            // Otomatik makinede saniye akıcı süzülür, pilli makinede saniyede bir atlar.
            if (_second != null) _second.localRotation = Quaternion.Euler(0f, (float)((_sweep ? s : Math.Floor(s)) * 6.0), 0f);
            if (_gmt != null) _gmt.localRotation = Quaternion.Euler(0f, (float)((now.Hour + m / 60.0) * 15.0), 0f);
            if (_tourbillon != null && !_stopped) _tourbillon.Rotate(0f, 60f * dt, 0f, Space.Self);
            UpdateMovement(dt);
            if (_lcd != null)
            {
                string t = _stopped ? "" : now.ToString("HH:mm");
                if (_lcd.text != t) _lcd.text = t;
            }
            if (_date != null)
            {
                string d = now.Day.ToString();
                if (_date.text != d) _date.text = d;
            }
        }

        /// <summary>Cam arka kapaktan görünen makine: denge çarkı salınır, rotor ağırlığıyla sallanıp durulur.</summary>
        private void UpdateMovement(float dt)
        {
            _clock += dt;
            if (_balance != null && !_stopped) _balance.localRotation = Quaternion.Euler(0f, 150f * Mathf.Sin(_clock * 15f), 0f);
            if (_rotor == null) return;
            // Sönümlü sarkaç: ağır kenar hep aşağı (6 yönü) dönmek ister
            _rotorSpeed += (-Mathf.Sin(_rotorAngle * Mathf.Deg2Rad) * 620f - _rotorSpeed * 0.9f) * dt;
            _rotorAngle += _rotorSpeed * dt;
            _rotor.localRotation = Quaternion.Euler(0f, _rotorAngle, 0f);
        }

        /// <summary>Saat elle çevrildiğinde rotor savrulur (degrees: bu karede dönülen açı).</summary>
        public void Shake(float degrees)
        {
            _rotorSpeed = Mathf.Clamp(_rotorSpeed + degrees * 2.2f, -900f, 900f);
        }

        public void Destroy()
        {
            if (_font != null) Font.textureRebuilt -= OnFontRebuilt;
            foreach (var o in _owned) if (o != null) UnityEngine.Object.Destroy(o);
            _owned.Clear();
            _textMaterials.Clear();
            if (Root != null) UnityEngine.Object.Destroy(Root);
        }

        // ------------------------------------------------------------------
        //  Yazılar
        // ------------------------------------------------------------------

        private TextMesh Label(ShapeLabel label, float deg = 0f)
        {
            var font = UIKit.Font;
            if (font == null || string.IsNullOrEmpty(label.Text)) return null;
            var go = new GameObject("Label_" + label.Kind);
            go.transform.SetParent(Root.transform, false);
            go.transform.localPosition = V(label.Position);
            // Kadranın üstünde yatık, 12 yönüne okunur; arka kapaktaki yazı aşağı bakar (saat çevrilince düz okunur).
            go.transform.localRotation = label.Back
                ? Quaternion.Euler(-90f, 0f, 0f) * Quaternion.Euler(0f, 0f, 180f - deg)
                : Quaternion.Euler(90f, 0f, 0f);
            var tm = go.AddComponent<TextMesh>();
            tm.font = font;
            tm.text = label.Text;
            tm.fontSize = 64;
            tm.characterSize = label.Height / 6.4f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = label.Bold && label.Italic ? FontStyle.BoldAndItalic : label.Bold ? FontStyle.Bold : label.Italic ? FontStyle.Italic : FontStyle.Normal;
            var c = Theme.Hex(label.Color);
            tm.color = label.Back ? new Color(c.r, c.g, c.b, 0.85f) : c;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = TextMaterial(font);
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return tm;
        }

        /// <summary>
        /// Yazı malzemesi: derinlik testli (kasanın arkasındaki yazı görünmez) ve tek yüzlü. Unity'nin hazır yazı
        /// malzemesi her şeyin üstüne çizildiği için yazılar saatin içinden/arkasından görünüyordu.
        /// </summary>
        private Material TextMaterial(Font font)
        {
            if (_textMaterials.Count > 0) return _textMaterials[0];
            Material m = null;
            var template = Resources.Load<Material>("Materials/WatchText");
            if (template != null) m = new Material(template);
            else if (font.material != null)
            {
                m = new Material(font.material);
                // Yedek: yerleşik yazı gölgelendiricisinin derinlik testini aç
                m.SetFloat("unity_GUIZTestMode", (float)CompareFunction.LessEqual);
            }
            if (m == null) return font.material;
            m.mainTexture = font.material != null ? font.material.mainTexture : null;
            _owned.Add(m);
            _textMaterials.Add(m);
            if (_font == null)
            {
                _font = font;
                Font.textureRebuilt += OnFontRebuilt;
            }
            return m;
        }

        private void OnFontRebuilt(Font f)
        {
            if (f != _font || f.material == null) return;
            foreach (var m in _textMaterials) if (m != null) m.mainTexture = f.material.mainTexture;
        }

        // ------------------------------------------------------------------
        //  Malzemeler
        // ------------------------------------------------------------------

        private static Material _opaque, _cutout, _fade;

        private static Material Base(ShapeBlend blend)
        {
            switch (blend)
            {
                case ShapeBlend.Cutout:
                    if (_cutout == null) _cutout = LoadBase("Materials/Watch3DCutout", 1);
                    return _cutout;
                case ShapeBlend.Fade:
                    if (_fade == null) _fade = LoadBase("Materials/Watch3DFade", 2);
                    return _fade;
                default:
                    if (_opaque == null) _opaque = LoadBase("Materials/Watch3D", 0);
                    return _opaque;
            }
        }

        private static Material LoadBase(string path, int mode)
        {
            var m = Resources.Load<Material>(path);
            if (m != null) return m;
            var shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Legacy Shaders/Diffuse");
            if (shader == null) return null;
            m = new Material(shader);
            if (mode == 1)
            {
                m.SetFloat("_Mode", 1f);
                m.EnableKeyword("_ALPHATEST_ON");
                m.SetOverrideTag("RenderType", "TransparentCutout");
                m.renderQueue = (int)RenderQueue.AlphaTest;
            }
            else if (mode == 2)
            {
                m.SetFloat("_Mode", 2f);
                m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.EnableKeyword("_ALPHABLEND_ON");
                m.SetOverrideTag("RenderType", "Transparent");
                m.renderQueue = (int)RenderQueue.Transparent;
            }
            return m;
        }

        private Material MakeMaterial(ShapeMaterial sm)
        {
            var b = Base(sm.Blend);
            var m = b != null ? new Material(b) : new Material(Shader.Find("Sprites/Default"));
            var c = Theme.Hex(sm.Color);
            c.a = sm.Alpha;
            m.color = c;
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", sm.Metallic);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", sm.Smoothness);
            if (sm.Blend == ShapeBlend.Cutout && m.HasProperty("_Cutoff")) m.SetFloat("_Cutoff", 0.45f);
            var tex = TextureFor(sm.Texture);
            if (tex != null) m.mainTexture = tex;
            _owned.Add(m);
            return m;
        }

        private Texture2D TextureFor(ShapeTexture t)
        {
            string path = null;
            switch (t)
            {
                case ShapeTexture.Face: path = Shape.FaceTexture; break;
                case ShapeTexture.Hands: path = Shape.HandsTexture; break;
                case ShapeTexture.Strap: path = Shape.StrapTexture; break;
                case ShapeTexture.Marks: path = Shape.MarksTexture; break;
                case ShapeTexture.Brushed: path = WatchShape.BrushedTexture; break;
                case ShapeTexture.CalPlate: path = Shape.CaliberTexture + "_plate"; break;
                case ShapeTexture.CalBridge: path = Shape.CaliberTexture + "_bridge"; break;
                case ShapeTexture.CalBalance: path = Shape.CaliberTexture + "_balance"; break;
                case ShapeTexture.CalRotor: path = Shape.CaliberTexture + "_rotor"; break;
                case ShapeTexture.FxDirt: path = WatchShape.DirtTexture; break;
                case ShapeTexture.FxScratch: path = WatchShape.ScratchTexture; break;
                case ShapeTexture.FxCrack: path = WatchShape.CrackTexture; break;
            }
            return string.IsNullOrEmpty(path) ? null : Resources.Load<Texture2D>(path);
        }

        private static void SetLayer(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            for (int i = 0; i < t.childCount; i++) SetLayer(t.GetChild(i), layer);
        }
    }
}
