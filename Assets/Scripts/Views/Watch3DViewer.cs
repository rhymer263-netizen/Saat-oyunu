using System.Collections.Generic;
using SaatOyunu.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Saati 3 boyutlu inceleme penceresi: parmakla kaydırınca döner, iki parmakla (ya da +/-) yakınlaşır.
    /// Saat ayrı bir kamerayla bir RenderTexture'a çizilir ve arayüzde RawImage olarak gösterilir.
    /// 3D nesneler sahnede uzak bir noktada ve ayrı bir katmanda durur; ana kamera onları görmez.
    /// </summary>
    public sealed class Watch3DViewer : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private const int Layer = 31;
        private static readonly Vector3 RigPosition = new Vector3(5000f, 5000f, 5000f);
        private const float ViewSize = 1000f;
        private const float MinDistance = 3.6f;
        private const float MaxDistance = 14f;
        private const float DefaultDistance = 10.8f;

        private GameObject _root;
        private Lantern _lantern;
        private GameObject _rig;
        private Transform _pivot;
        private Camera _camera;
        private RenderTexture _texture;
        private Cubemap _studio;
        private Watch3D _watch;

        private float _yaw = -25f;
        private float _pitch = 18f;
        private float _targetYaw = -25f;
        private float _targetPitch = 18f;
        private float _distance = DefaultDistance;
        private float _targetDistance = DefaultDistance;
        private float _idle;
        private bool _touched;

        private readonly Dictionary<int, Vector2> _pointers = new Dictionary<int, Vector2>();
        private float _pinchStart;
        private float _pinchDistance;

        /// <summary>Saati 3D incelemeye açar.</summary>
        public static void Open(Transform layer, WatchItem watch)
        {
            if (watch == null || watch.Model == null) return;
            Open(layer, watch.Model, watch.Condition, watch.defects, watch.id, Fakes.DialText(watch), Fakes.Sweeps(watch),
                Fakes.SerialOf(watch), watch.MarketValue);
        }

        public static void Open(Transform layer, WatchModel model, WatchCondition condition, int defects, int seed,
            string dialText = null, bool? sweep = null, string serial = null, long value = -1)
        {
            var root = UIKit.MakeRect("Watch3DViewer", layer);
            UIKit.Stretch(root);
            root.SetAsLastSibling();
            var dim = UIKit.MakeImage(root, null, new Color(0.05f, 0.035f, 0.025f, 0.97f), "Dim");
            dim.raycastTarget = true;
            UIKit.Stretch(dim.rectTransform);

            // Başlık
            var brand = UIKit.MakeBold(root, string.IsNullOrEmpty(model.Brand) ? "Markasız" : UIKit.UpperTr(model.Brand), 32,
                Theme.TierColor(model.Tier), TextAnchor.MiddleCenter);
            UIKit.PlaceTop(brand.rectTransform, 0f, 130f, 1000f, 44f);
            var name = UIKit.MakeLabel(root, model.Name, 58, Theme.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.AddShadow(name);
            UIKit.PlaceTop(name.rectTransform, 0f, 176f, 1000f, 72f);
            if (value < 0) value = Catalog.MarketValue(model, condition, defects);
            string info = Catalog.ConditionName(condition) + "  ·  piyasa " + Money.Format(value);
            var sub = UIKit.MakeLabel(root, info, 30, Theme.TextMuted, TextAnchor.MiddleCenter);
            UIKit.PlaceTop(sub.rectTransform, 0f, 250f, 1000f, 44f);

            // Sahne: kadife zemin + ışık hâlesi + 3D görüntü
            var stage = UIKit.MakeRect("Stage", root);
            UIKit.Place(stage, ViewSize, ViewSize, 0f, 60f);
            var glow = UIKit.MakeArt(stage, "UI/glow", "Glow");
            if (glow != null)
            {
                glow.color = Theme.WithAlpha(Theme.TierColor(model.Tier), 0.35f);
                glow.raycastTarget = false;
                UIKit.Place(glow.rectTransform, ViewSize * 1.1f, ViewSize * 1.1f);
            }
            var view = new GameObject("View", typeof(RectTransform), typeof(RawImage));
            view.layer = root.gameObject.layer;
            var raw = view.GetComponent<RawImage>();
            raw.transform.SetParent(stage, false);
            UIKit.Stretch(raw.rectTransform);
            raw.raycastTarget = true;

            var viewer = view.AddComponent<Watch3DViewer>();
            viewer._root = root.gameObject;
            viewer.CreateRig(model, defects, seed, dialText, sweep, serial);
            raw.texture = viewer._texture;
            if (Lantern.On) viewer._lantern = Lantern.Create(stage, new Vector2(60f, 120f), 330f, 0.96f, false, 0.16f); // elektrik yok: fener parmağı izler

            // Kusur açıklaması
            string hint = defects != 0
                ? "Kusurlar: " + Repairs.Names(defects) + DefectHint(defects)
                : Lantern.On ? "Elektrik yok: fener parmağını izler. Kaydırarak çevir, kadran yazısına ve saniyeye bak."
                    : "Kaydırarak çevir: kadran yazısına, saniyenin hareketine, arka kapağa ve seri numarasına bak.";
            var h = UIKit.MakeLabel(root, hint, 28, defects != 0 ? Theme.NegativeText : Theme.TextSoft, TextAnchor.MiddleCenter);
            h.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.PlaceBottom(h.rectTransform, 0f, 330f, 980f, 90f);

            // Düğmeler
            var row = UIKit.MakeRow(root, 16f, true);
            UIKit.PlaceBottom(row, 0f, 200f, 1000f, 104f);
            AddButton(row, "Ön", "watch", () => viewer.SetView(0f, 0f));
            AddButton(row, "Yan", "arrowleft", () => viewer.SetView(-80f, 10f));
            AddButton(row, "Arka", "search", () => viewer.SetView(180f, 0f));
            AddButton(row, "", "minus", () => viewer.Zoom(1.25f));
            AddButton(row, "", "plus", () => viewer.Zoom(0.8f));

            var close = UIKit.MakeButton(root, "Kapat", ButtonStyle.Gold, viewer.Close, "x", 104f, 38);
            UIKit.PlaceBottom((RectTransform)close.transform, 0f, 70f, 500f, 104f);

            var tip = UIKit.MakeLabel(root, "Parmağınla kaydır: döndür  ·  iki parmak: yakınlaştır", 24, Theme.TextDim, TextAnchor.MiddleCenter);
            UIKit.PlaceBottom(tip.rectTransform, 0f, 20f, 1000f, 40f);

            SlideIn.Play(stage, new Vector2(0f, -40f), 0.25f);
            Tutorial.Run("watch3d", new GuideFunc(viewer.Guide), viewer, 0.6f);
        }

        private TutorialMove _tRotate;

        /// <summary>Öğretici: el saati kaydırarak çevirir, sonra oyuncu çevirir.</summary>
        private TutorialMove Guide(Tutorial t)
        {
            if (t.Learned("rotate")) return null;
            if (_tRotate == null)
                _tRotate = TutorialMove.Drag("rotate", "Kaydır, saati çevir", 1.1f);
            return _tRotate.At((RectTransform)transform, new Vector2(-200f, -40f), new Vector2(200f, 40f));
        }

        private static void AddButton(RectTransform row, string label, string icon, System.Action onClick)
        {
            var b = UIKit.MakeButton(row, label, ButtonStyle.Dark, onClick, icon, 96f, 30);
            UIKit.EqualWidth(b);
        }

        private static string DefectHint(int defects)
        {
            var parts = new List<string>();
            if (Repairs.Has(defects, WatchDefect.Kirli)) parts.Add("kadranda lekeler");
            if (Repairs.Has(defects, WatchDefect.Cizik)) parts.Add("camda ve bezelde çizikler");
            if (Repairs.Has(defects, WatchDefect.KayisEski)) parts.Add("kayış yıpranmış, ucu kopuk");
            if (Repairs.Has(defects, WatchDefect.Bozuk)) parts.Add("cam çatlak, akrep yelkovan durmuş");
            return parts.Count > 0 ? " (" + string.Join(", ", parts.ToArray()) + ")" : "";
        }

        // ------------------------------------------------------------------
        //  3D sahne
        // ------------------------------------------------------------------

        private void CreateRig(WatchModel model, int defects, int seed, string dialText, bool? sweep, string serial)
        {
            // Ana kamera 3D katmanı görmesin.
            var main = Camera.main;
            if (main != null) main.cullingMask &= ~(1 << Layer);

            _rig = new GameObject("Watch3DRig");
            _rig.transform.position = RigPosition;

            _pivot = new GameObject("Pivot").transform;
            _pivot.SetParent(_rig.transform, false);
            _watch = Watch3D.Build(model, defects, seed, _pivot, Layer, dialText, sweep, serial);
            _watch.Root.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f); // kadran kameraya, 12 yukarı
            _watch.Root.transform.localPosition = new Vector3(0f, 0f, -0.85f);      // kayış arkaya kıvrılır: dönme merkezi ortada olsun

            var camGo = new GameObject("Watch3DCamera");
            camGo.transform.SetParent(_rig.transform, false);
            _camera = camGo.AddComponent<Camera>();
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(0f, 0f, 0f, 0f);
            _camera.cullingMask = 1 << Layer;
            _camera.fieldOfView = 28f;
            _camera.nearClipPlane = 0.1f;
            _camera.farClipPlane = 50f;
            _camera.allowHDR = false;

            int size = Mathf.Clamp(Mathf.RoundToInt(ViewSize * CanvasScale() * 1.0f), 512, 1400);
            _texture = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32);
            _texture.antiAliasing = 4;
            _texture.name = "Watch3D";
            _camera.targetTexture = _texture;

            AddLight("Key", new Vector3(40f, -30f, 0f), new Color(1f, 0.96f, 0.88f), 1.15f, true);
            AddLight("Fill", new Vector3(15f, 40f, 0f), new Color(0.75f, 0.82f, 1f), 0.5f, false);
            AddLight("Rim", new Vector3(20f, 170f, 0f), new Color(1f, 0.9f, 0.75f), 0.6f, false);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.34f, 0.33f, 0.32f);
            AddReflections();

            ApplyTransform();
        }

        /// <summary>
        /// Metal kasa ve bilezik ancak yansıtacak bir şey olunca metal gibi görünür. Sahnede gökyüzü olmadığından
        /// stüdyo ışığı gibi bir küp doku üretilip saatin çevresine yansıma kaynağı olarak konur.
        /// </summary>
        private void AddReflections()
        {
            _studio = StudioCubemap(128);
            var go = new GameObject("Reflections");
            go.layer = Layer;
            go.transform.SetParent(_rig.transform, false);
            var probe = go.AddComponent<ReflectionProbe>();
            probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Custom;
            probe.customBakedTexture = _studio;
            probe.size = new Vector3(60f, 60f, 60f);
            probe.boxProjection = false;
            probe.importance = 100;
            probe.intensity = 1f;
            probe.blendDistance = 0f;
        }

        /// <summary>Stüdyo ortamı: koyu zemin üstünde keskin kenarlı ışık kutuları (metalin parlaklığı bu karşıtlıktan gelir).</summary>
        private static Cubemap StudioCubemap(int size)
        {
            var cube = new Cubemap(size, TextureFormat.RGBA32, true) { name = "Watch3DStudio" };
            var px = new Color[size * size];
            for (int face = 0; face < 6; face++)
            {
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        // Küp yüzü ızgarası (satır 0 yüzün üstü): sc sağa, tc aşağı
                        float sc = 2f * (x + 0.5f) / size - 1f, tc = 2f * (y + 0.5f) / size - 1f;
                        Vector3 d;
                        switch ((CubemapFace)face)
                        {
                            case CubemapFace.PositiveX: d = new Vector3(1f, -tc, -sc); break;
                            case CubemapFace.NegativeX: d = new Vector3(-1f, -tc, sc); break;
                            case CubemapFace.PositiveY: d = new Vector3(sc, 1f, tc); break;
                            case CubemapFace.NegativeY: d = new Vector3(sc, -1f, -tc); break;
                            case CubemapFace.PositiveZ: d = new Vector3(sc, -tc, 1f); break;
                            default: d = new Vector3(-sc, -tc, -1f); break;
                        }
                        px[y * size + x] = StudioColor(d.normalized);
                    }
                cube.SetPixels(px, (CubemapFace)face);
            }
            cube.Apply(true, true);
            return cube;
        }

        private static Color StudioColor(Vector3 d)
        {
            float c = 0.16f + 0.20f * Smooth(-0.8f, 0.1f, d.y) + 0.22f * Smooth(0.1f, 0.9f, d.y);
            c += SoftBox(d, -0.75f, 0.35f, -0.62f, 0.34f, 0.10f, 0.75f); // sol ön büyük kutu
            c += SoftBox(d, 0.85f, 0.1f, -0.5f, 0.20f, 0.08f, 0.6f);     // sağ ön dar kutu
            c += SoftBox(d, 0.1f, 1f, -0.25f, 0.42f, 0.14f, 0.6f);       // tavan
            c += SoftBox(d, 0.25f, -0.75f, -0.65f, 0.16f, 0.10f, 0.3f);  // alttan dolgu
            c += SoftBox(d, -0.6f, 0.2f, 0.8f, 0.25f, 0.12f, 0.5f);      // arkadan kenar ışığı
            c += SoftBox(d, 0.7f, 0.45f, 0.7f, 0.2f, 0.1f, 0.45f);
            c += SoftBox(d, 0.3f, 0.45f, -0.85f, 0.25f, 0.5f, 0.34f);    // önden geniş yumuşak ışık
            c = Mathf.Min(1f, c);
            return new Color(c, c * 0.985f, c * 0.95f, 1f);
        }

        /// <summary>Verilen yönde yumuşak kenarlı yuvarlak ışık kutusu (açılar radyan).</summary>
        private static float SoftBox(Vector3 d, float x, float y, float z, float half, float soft, float power) =>
            power * Smooth(Mathf.Cos(half + soft), Mathf.Cos(half), Vector3.Dot(d, new Vector3(x, y, z).normalized));

        private static float Smooth(float a, float b, float t)
        {
            t = Mathf.Clamp01((t - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        private void AddLight(string name, Vector3 euler, Color color, float intensity, bool shadows)
        {
            var go = new GameObject(name);
            go.layer = Layer;
            go.transform.SetParent(_rig.transform, false);
            go.transform.rotation = Quaternion.Euler(euler);
            var l = go.AddComponent<Light>();
            l.type = LightType.Directional;
            l.color = color;
            l.intensity = intensity;
            l.cullingMask = 1 << Layer;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            l.shadowStrength = 0.55f;
        }

        private float CanvasScale()
        {
            var canvas = GetComponentInParent<Canvas>();
            return canvas != null && canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
        }

        private void ApplyTransform()
        {
            _pivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f) * Quaternion.Euler(0f, _yaw, 0f);
            _camera.transform.localPosition = new Vector3(0f, 0f, -_distance);
            _camera.transform.localRotation = Quaternion.identity;
        }

        private void Update()
        {
            if (_pivot == null) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            _idle += dt;
            if (!_touched || _idle > 4f && _pointers.Count == 0) _targetYaw += 14f * dt; // kendi kendine yavaşça döner

            float t = 1f - Mathf.Exp(-12f * dt);
            _yaw = Mathf.Lerp(_yaw, _targetYaw, t);
            _pitch = Mathf.Lerp(_pitch, _targetPitch, t);
            _distance = Mathf.Lerp(_distance, _targetDistance, t);
            ApplyTransform();
            _watch.UpdateTime(dt);
        }

        private void SetView(float yaw, float pitch)
        {
            _touched = true;
            _idle = 0f;
            // En kısa yoldan dön
            float baseYaw = Mathf.Round(_targetYaw / 360f) * 360f;
            _targetYaw = baseYaw + yaw;
            _targetPitch = pitch;
        }

        private void Zoom(float factor)
        {
            _touched = true;
            _idle = 0f;
            _targetDistance = Mathf.Clamp(_targetDistance * factor, MinDistance, MaxDistance);
        }

        // ------------------------------------------------------------------
        //  Dokunma
        // ------------------------------------------------------------------

        public void OnPointerDown(PointerEventData e)
        {
            Tutorial.Press(e);
            _touched = true;
            _idle = 0f;
            _pointers[e.pointerId] = e.position;
            if (_lantern != null) _lantern.OnPointerDown(e);
            if (_pointers.Count == 2)
            {
                _pinchStart = PinchDistance();
                _pinchDistance = _targetDistance;
            }
        }

        public void OnDrag(PointerEventData e)
        {
            Tutorial.Drag(e);
            _idle = 0f;
            _pointers[e.pointerId] = e.position;
            if (_lantern != null) _lantern.OnDrag(e);
            if (_pointers.Count >= 2)
            {
                float d = PinchDistance();
                if (_pinchStart > 1f && d > 1f)
                    _targetDistance = Mathf.Clamp(_pinchDistance * _pinchStart / d, MinDistance, MaxDistance);
                return;
            }
            float scale = CanvasScale();
            _targetYaw -= e.delta.x / scale * 0.35f;
            if (_watch != null) _watch.Shake(-e.delta.x / scale * 0.35f);
            _targetPitch = Mathf.Clamp(_targetPitch + e.delta.y / scale * 0.3f, -75f, 75f);
        }

        public void OnPointerUp(PointerEventData e)
        {
            Tutorial.Release(e);
            _pointers.Remove(e.pointerId);
            _idle = 0f;
        }

        private float PinchDistance()
        {
            Vector2 a = Vector2.zero, b = Vector2.zero;
            int i = 0;
            foreach (var p in _pointers.Values)
            {
                if (i == 0) a = p;
                else if (i == 1) b = p;
                i++;
            }
            return Vector2.Distance(a, b);
        }

        // ------------------------------------------------------------------
        //  Kapatma
        // ------------------------------------------------------------------

        private void Close()
        {
            if (_root != null) Destroy(_root);
        }

        private void OnDestroy()
        {
            if (_watch != null) _watch.Destroy();
            if (_rig != null) Destroy(_rig);
            if (_camera != null) _camera.targetTexture = null;
            if (_texture != null)
            {
                _texture.Release();
                Destroy(_texture);
            }
            if (_studio != null) Destroy(_studio);
        }
    }
}
