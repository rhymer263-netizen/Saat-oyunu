// Unity taklidi: nesneler, bileşenler, ekran, zaman, kaynaklar. Yalnızca oyunun ekran kodunun kullandığı kadarı.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using SkiaSharp;

namespace UnityEngine
{
    // ---------------------------------------------------------------- işaretler
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
    public sealed class RequireComponent : Attribute { public Type Type; public RequireComponent(Type t) { Type = t; } }
    public enum RuntimeInitializeLoadType { AfterSceneLoad, BeforeSceneLoad }
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class RuntimeInitializeOnLoadMethodAttribute : Attribute { public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t) { } }
    [AttributeUsage(AttributeTargets.Field)] public sealed class SerializeField : Attribute { }

    // ---------------------------------------------------------------- nesneler
    public class Object
    {
        internal bool Dead;
        public string name { get; set; } = "";
        public HideFlags hideFlags { get; set; }

        public static bool operator ==(Object a, Object b)
        {
            bool na = a is null || a.Dead, nb = b is null || b.Dead;
            return na || nb ? na && nb : ReferenceEquals(a, b);
        }
        public static bool operator !=(Object a, Object b) => !(a == b);
        public static implicit operator bool(Object o) => o != null;
        public override bool Equals(object o) => ReferenceEquals(this, o);
        public override int GetHashCode() => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this);

        public static void Destroy(Object o, float after = 0f)
        {
            if (o != null) Lite.Doomed.Add(o);
        }
        public static void DestroyImmediate(Object o) => Lite.Kill(o);
        public static void DontDestroyOnLoad(Object o) { }
        public static T FindAnyObjectByType<T>() where T : Object => Lite.Behaviours.OfType<T>().FirstOrDefault();
        public static T FindObjectOfType<T>() where T : Object => FindAnyObjectByType<T>();
        public int GetInstanceID() => GetHashCode();
    }

    [Flags] public enum HideFlags { None = 0, HideAndDontSave = 61, DontSave = 52 }

    public sealed class GameObject : Object
    {
        internal readonly List<Component> Parts = new List<Component>();
        internal bool Self = true;
        public Transform transform { get; private set; }
        public int layer { get; set; }
        public string tag { get; set; } = "Untagged";
        public GameObject gameObject => this;
        public bool activeSelf => Self;
        public bool activeInHierarchy
        {
            get
            {
                for (var t = transform; t is object; t = t.Up) if (!t.gameObject.Self) return false;
                return true;
            }
        }

        public GameObject() : this("GameObject") { }
        public GameObject(string name, params Type[] parts)
        {
            this.name = name;
            transform = Array.IndexOf(parts, typeof(RectTransform)) >= 0 ? new RectTransform() : new Transform();
            transform.gameObject = this;
            Parts.Add(transform);
            foreach (var p in parts) if (p != typeof(RectTransform)) AddComponent(p);
        }

        public T AddComponent<T>() where T : Component => (T)AddComponent(typeof(T));

        public Component AddComponent(Type type)
        {
            foreach (RequireComponent r in type.GetCustomAttributes(typeof(RequireComponent), true))
                if (r.Type != typeof(RectTransform) && !Parts.Any(p => r.Type.IsInstanceOfType(p))) AddComponent(r.Type);
            var c = (Component)Activator.CreateInstance(type, true);
            c.gameObject = this;
            Parts.Add(c);
            if (c is Behaviour b)
            {
                Lite.Behaviours.Add(b);
                Lite.Wake(b);
            }
            return c;
        }

        public T GetComponent<T>()
        {
            foreach (var p in Parts) if (p is T t && !p.Dead) return t;
            return default;
        }
        public T[] GetComponents<T>() => Parts.Where(p => !p.Dead).OfType<T>().ToArray();
        public T GetComponentInChildren<T>(bool inactive = false) => GetComponentsInChildren<T>(inactive).FirstOrDefault();
        public T[] GetComponentsInChildren<T>(bool inactive = false)
        {
            var list = new List<T>();
            Collect(this, inactive, list);
            return list.ToArray();
        }
        private static void Collect<T>(GameObject g, bool inactive, List<T> list)
        {
            if (!inactive && !g.activeInHierarchy) return;
            list.AddRange(g.GetComponents<T>());
            foreach (var c in g.transform.Kids) Collect(c.gameObject, inactive, list);
        }
        public T GetComponentInParent<T>(bool inactive = false)
        {
            for (var t = transform; t is object; t = t.Up)
            {
                var c = t.gameObject.GetComponent<T>();
                if (c != null) return c;
            }
            return default;
        }
        public void SetActive(bool on)
        {
            if (Self == on) return;
            Self = on;
            Lite.Refresh(this);
        }
    }

    public class Component : Object
    {
        public GameObject gameObject { get; internal set; }
        public Transform transform => gameObject.transform;
        public new string name { get => gameObject.name; set => gameObject.name = value; }
        public string tag { get => gameObject.tag; set => gameObject.tag = value; }
        public T GetComponent<T>() => gameObject.GetComponent<T>();
        public T[] GetComponents<T>() => gameObject.GetComponents<T>();
        public T GetComponentInChildren<T>(bool inactive = false) => gameObject.GetComponentInChildren<T>(inactive);
        public T[] GetComponentsInChildren<T>(bool inactive = false) => gameObject.GetComponentsInChildren<T>(inactive);
        public T GetComponentInParent<T>(bool inactive = false) => gameObject.GetComponentInParent<T>(inactive);
    }

    public class Behaviour : Component
    {
        internal bool On = true, Awoken, Started, Live;
        public bool enabled { get => On; set { if (On == value) return; On = value; Lite.Refresh(gameObject); } }
        public bool isActiveAndEnabled => On && !Dead && gameObject.activeInHierarchy;
    }

    public class MonoBehaviour : Behaviour
    {
        public Coroutine StartCoroutine(IEnumerator e) { while (e.MoveNext()) { } return new Coroutine(); }
        public void StopAllCoroutines() { }
        public void CancelInvoke() { }
        public void Invoke(string m, float t) { }
    }
    public sealed class Coroutine { }

    public class Transform : Component, IEnumerable
    {
        internal Transform Up;
        internal readonly List<Transform> Kids = new List<Transform>();
        protected Vector3 Pos;
        public virtual Vector3 localPosition { get => Pos; set => Pos = value; }
        public Quaternion localRotation { get; set; } = Quaternion.identity;
        public Vector3 localScale { get; set; } = Vector3.one;
        public Vector3 localEulerAngles { get => localRotation.eulerAngles; set => localRotation = Quaternion.Euler(value); }
        public Quaternion rotation { get => Up is null ? localRotation : Up.rotation * localRotation; set => localRotation = value; }
        public Transform parent { get => Up; set => SetParent(value); }
        public int childCount => Kids.Count;
        public Transform root { get { var t = this; while (t.Up is object) t = t.Up; return t; } }
        public Transform GetChild(int i) => Kids[i];
        public IEnumerator GetEnumerator() => Kids.ToArray().GetEnumerator();
        public Vector3 lossyScale { get { var s = localScale; for (var t = Up; t is object; t = t.Up) s = new Vector3(s.x * t.localScale.x, s.y * t.localScale.y, s.z * t.localScale.z); return s; } }

        public void SetParent(Transform p, bool worldStays = true)
        {
            if (ReferenceEquals(Up, p)) return;
            var world = worldStays ? position : Vector3.zero;
            Up?.Kids.Remove(this);
            Up = p;
            p?.Kids.Add(this);
            if (worldStays) position = world;
            Lite.Refresh(gameObject);
        }
        public void SetAsFirstSibling() => SetSiblingIndex(0);
        public void SetAsLastSibling() => SetSiblingIndex(int.MaxValue);
        public int GetSiblingIndex() => Up is null ? 0 : Up.Kids.IndexOf(this);
        public void SetSiblingIndex(int i)
        {
            if (Up is null) return;
            Up.Kids.Remove(this);
            Up.Kids.Insert(Math.Max(0, Math.Min(i, Up.Kids.Count)), this);
        }
        public bool IsChildOf(Transform t) { for (var u = this; u is object; u = u.Up) if (ReferenceEquals(u, t)) return true; return false; }
        public Transform Find(string n) => Kids.FirstOrDefault(k => k.gameObject.name == n);

        internal Affine Local
        {
            get
            {
                var p = localPosition;
                var x = localRotation * new Vector3(localScale.x, 0f, 0f);
                var y = localRotation * new Vector3(0f, localScale.y, 0f);
                return new Affine { a = x.x, b = x.y, c = y.x, d = y.y, tx = p.x, ty = p.y };
            }
        }
        internal Affine World => Up is null ? Local : Up.World * Local;

        public Vector3 position
        {
            get { var w = World; return new Vector3(w.tx, w.ty, 0f); }
            set => localPosition = Up is null ? value : (Vector3)Up.World.Inverse().Apply(value);
        }
        public Vector3 TransformPoint(Vector3 p) => World.Apply(p);
        public Vector3 TransformPoint(float x, float y, float z) => World.Apply(new Vector2(x, y));
        public Vector3 InverseTransformPoint(Vector3 p) => World.Inverse().Apply(p);
        public Vector3 InverseTransformVector(Vector3 p) { var m = World.Inverse(); m.tx = m.ty = 0f; return m.Apply(p); }
        public Vector3 TransformVector(Vector3 p) { var m = World; m.tx = m.ty = 0f; return m.Apply(p); }
    }

    public sealed class RectTransform : Transform
    {
        public enum Axis { Horizontal, Vertical }
        public enum Edge { Left, Right, Top, Bottom }

        public Vector2 anchorMin { get; set; } = new Vector2(0.5f, 0.5f);
        public Vector2 anchorMax { get; set; } = new Vector2(0.5f, 0.5f);
        public Vector2 pivot { get; set; } = new Vector2(0.5f, 0.5f);
        public Vector2 sizeDelta { get; set; } = new Vector2(100f, 100f);
        public Vector2 anchoredPosition { get; set; }
        public Vector3 anchoredPosition3D { get => anchoredPosition; set => anchoredPosition = value; }

        private Vector2 ParentSize => Up is RectTransform p ? p.Size : Vector2.zero;
        internal Vector2 Size => anchorMin == anchorMax ? sizeDelta : ParentSize * (anchorMax - anchorMin) + sizeDelta;
        public Rect rect { get { var s = Size; return new Rect(-pivot.x * s.x, -pivot.y * s.y, s.x, s.y); } }

        private Vector2 AnchorPoint
        {
            get
            {
                if (!(Up is RectTransform p)) return Vector2.zero;
                return p.rect.min + p.Size * (anchorMin + (anchorMax - anchorMin) * pivot);
            }
        }
        public override Vector3 localPosition
        {
            get { var v = AnchorPoint + anchoredPosition; return new Vector3(v.x, v.y, Pos.z); }
            set { Pos = value; anchoredPosition = (Vector2)value - AnchorPoint; }
        }

        public Vector2 offsetMin
        {
            get => anchoredPosition - sizeDelta * pivot;
            set { var o = value - offsetMin; sizeDelta -= o; anchoredPosition += o * (Vector2.one - pivot); }
        }
        public Vector2 offsetMax
        {
            get => anchoredPosition + sizeDelta * (Vector2.one - pivot);
            set { var o = value - offsetMax; sizeDelta += o; anchoredPosition += o * pivot; }
        }
        public void SetSizeWithCurrentAnchors(Axis axis, float size)
        {
            int i = (int)axis;
            var s = sizeDelta;
            s[i] = size - ParentSize[i] * (anchorMax[i] - anchorMin[i]);
            sizeDelta = s;
        }
        public void GetWorldCorners(Vector3[] c)
        {
            var r = rect;
            var w = World;
            c[0] = w.Apply(new Vector2(r.x, r.y));
            c[1] = w.Apply(new Vector2(r.x, r.yMax));
            c[2] = w.Apply(new Vector2(r.xMax, r.yMax));
            c[3] = w.Apply(new Vector2(r.xMax, r.y));
        }
        public void ForceUpdateRectTransforms() { }
    }

    // ---------------------------------------------------------------- akış
    /// <summary>Taklidin kalbi: uyandırma, kareler, silme.</summary>
    public static class Lite
    {
        internal static readonly List<Behaviour> Behaviours = new List<Behaviour>();
        internal static readonly List<Object> Doomed = new List<Object>();
        private static readonly Dictionary<(Type, string), MethodInfo> Methods = new Dictionary<(Type, string), MethodInfo>();
        public static string ArtRoot;
        public static int Warnings;

        private static void Call(Behaviour b, string name)
        {
            var key = (b.GetType(), name);
            if (!Methods.TryGetValue(key, out var m))
            {
                for (var t = b.GetType(); t != null && t.Namespace != null && !t.Namespace.StartsWith("UnityEngine") && m == null; t = t.BaseType)
                    m = t.GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly, null, Type.EmptyTypes, null);
                Methods[key] = m;
            }
            if (m == null) return;
            try { m.Invoke(b, null); }
            catch (TargetInvocationException e) { System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(e.InnerException).Throw(); }
        }

        internal static void Wake(Behaviour b)
        {
            if (b.Dead) return;
            bool active = b.gameObject.activeInHierarchy;
            if (active && !b.Awoken)
            {
                b.Awoken = true;
                Call(b, "Awake");
            }
            bool live = active && b.On;
            if (live == b.Live) return;
            b.Live = live;
            Call(b, live ? "OnEnable" : "OnDisable");
        }

        internal static void Refresh(GameObject g)
        {
            foreach (var p in g.Parts.ToArray()) if (p is Behaviour b) Wake(b);
            foreach (var k in g.transform.Kids.ToArray()) Refresh(k.gameObject);
        }

        internal static void Kill(Object o)
        {
            if (o is null || o.Dead) return;
            if (o is GameObject g)
            {
                foreach (var k in g.transform.Kids.ToArray()) Kill(k.gameObject);
                foreach (var p in g.Parts.ToArray()) KillPart(p);
                g.transform.Up?.Kids.Remove(g.transform);
                g.Dead = true;
            }
            else if (o is Component c)
            {
                KillPart(c);
                c.gameObject.Parts.Remove(c);
            }
            else o.Dead = true;
        }

        private static void KillPart(Component c)
        {
            if (c.Dead) return;
            if (c is Behaviour b)
            {
                if (b.Live) Call(b, "OnDisable");
                b.Live = false;
                if (b.Awoken) Call(b, "OnDestroy");
                Behaviours.Remove(b);
            }
            c.Dead = true;
        }

        /// <summary>Bir kare: Start, Update, LateUpdate, yerleşim, silinecekler.</summary>
        public static void Frame(float dt)
        {
            Time.frameCount++;
            Time.unscaledTime += dt;
            Time.unscaledDeltaTime = dt;
            foreach (var b in Behaviours.ToArray())
                if (b.Live && !b.Started && !b.Dead) { b.Started = true; Call(b, "Start"); }
            foreach (var b in Behaviours.ToArray()) if (b.Live && !b.Dead) Call(b, "Update");
            foreach (var b in Behaviours.ToArray()) if (b.Live && !b.Dead) Call(b, "LateUpdate");
            foreach (var o in Doomed.ToArray()) Kill(o);
            Doomed.Clear();
            Canvas.ForceUpdateCanvases();
        }

        public static void Frames(float seconds, float dt = 1f / 30f)
        {
            for (float t = 0f; t < seconds; t += dt) Frame(dt);
        }
    }

    public static class Time
    {
        public static float unscaledTime { get; internal set; } = 1f;
        public static float unscaledDeltaTime { get; internal set; } = 1f / 60f;
        public static float time => unscaledTime;
        public static float deltaTime => unscaledDeltaTime;
        public static float realtimeSinceStartup => unscaledTime;
        public static float timeScale { get; set; } = 1f;
        public static int frameCount { get; internal set; }
    }

    public static class Random
    {
        private static System.Random _r = new System.Random(5);
        public static void InitState(int seed) => _r = new System.Random(seed);
        public static float value => (float)_r.NextDouble();
        public static float Range(float a, float b) => a + (b - a) * value;
        public static int Range(int a, int b) => b <= a ? a : _r.Next(a, b);
        public static Vector2 insideUnitCircle { get { float t = value * Mathf.PI * 2f, r = Mathf.Sqrt(value); return new Vector2(Mathf.Cos(t) * r, Mathf.Sin(t) * r); } }
    }

    // ---------------------------------------------------------------- cihaz
    public enum ScreenOrientation { Portrait = 1, AutoRotation = 5 }
    public static class SleepTimeout { public const int NeverSleep = -1, SystemSetting = -2; }
    public static class Screen
    {
        public static int width = 1080, height = 2340, sleepTimeout;
        public static Rect safeArea = new Rect(0f, 60f, 1080f, 2180f);
        public static ScreenOrientation orientation;
        public static float dpi = 420f;
    }
    public enum RuntimePlatform { Android = 11, IPhonePlayer = 8, WindowsPlayer = 2, LinuxPlayer = 13, WebGLPlayer = 17 }
    public static class Application
    {
        public static string persistentDataPath = Path.GetTempPath();
        public static string version = "1.0";
        public static int targetFrameRate;
        public static bool isMobilePlatform = true, isPlaying = true, isEditor = false;
        public static RuntimePlatform platform = RuntimePlatform.Android;
        public static void Quit() { }
        public static void OpenURL(string u) { }
    }
    public static class Debug
    {
        public static void Log(object o) { }
        public static void LogWarning(object o) { Lite.Warnings++; Console.WriteLine("  uyarı: " + o); }
        public static void LogError(object o) { Lite.Warnings++; Console.WriteLine("  HATA: " + o); }
        public static void LogException(Exception e) => LogError(e);
    }
    public static class PlayerPrefs
    {
        private static readonly Dictionary<string, object> D = new Dictionary<string, object>();
        public static int GetInt(string k, int d = 0) => D.TryGetValue(k, out var v) ? (int)v : d;
        public static float GetFloat(string k, float d = 0f) => D.TryGetValue(k, out var v) ? (float)v : d;
        public static string GetString(string k, string d = "") => D.TryGetValue(k, out var v) ? (string)v : d;
        public static void SetInt(string k, int v) => D[k] = v;
        public static void SetFloat(string k, float v) => D[k] = v;
        public static void SetString(string k, string v) => D[k] = v;
        public static bool HasKey(string k) => D.ContainsKey(k);
        public static void DeleteKey(string k) => D.Remove(k);
        public static void Save() { }
    }
    /// <summary>Kayıt yok: her çalıştırma yeni oyunla başlar.</summary>
    public static class JsonUtility
    {
        public static string ToJson(object o) => " ";
        public static T FromJson<T>(string s) => default;
    }
    public static class ColorUtility { public static string ToHtmlStringRGB(Color c) { Color32 k = c; return k.r.ToString("X2") + k.g.ToString("X2") + k.b.ToString("X2"); } }
    public static class Handheld { public static void Vibrate() { } }

    // ---------------------------------------------------------------- kaynaklar
    public enum TextureFormat { RGBA32, ARGB32, RGB24, Alpha8 }
    public enum TextureWrapMode { Repeat, Clamp }
    public enum FilterMode { Point, Bilinear, Trilinear }
    public enum SpriteMeshType { FullRect, Tight }

    public class Texture : Object
    {
        internal SKImage Picture;
        public virtual int width { get; protected set; }
        public virtual int height { get; protected set; }
        public TextureWrapMode wrapMode { get; set; }
        public FilterMode filterMode { get; set; } = FilterMode.Bilinear;
        public int anisoLevel { get; set; }
    }

    public class Texture2D : Texture
    {
        private Color32[] _px;
        private static Texture2D _white;
        public static Texture2D whiteTexture
        {
            get
            {
                if (_white is null)
                {
                    _white = new Texture2D(4, 4);
                    _white.SetPixels32(Enumerable.Repeat(new Color32(255, 255, 255, 255), 16).ToArray());
                    _white.Apply();
                }
                return _white;
            }
        }
        public Texture2D(int w, int h, TextureFormat f = TextureFormat.RGBA32, bool mip = true) { width = w; height = h; _px = new Color32[w * h]; }
        internal Texture2D(SKImage p) { Picture = p; width = p.Width; height = p.Height; }
        public void SetPixels32(Color32[] c) => _px = (Color32[])c.Clone();
        public void SetPixels(Color[] c) => _px = c.Select(k => (Color32)k).ToArray();
        public void SetPixel(int x, int y, Color c) => _px[y * width + x] = c;
        public void Apply(bool mip = true, bool noLonger = false)
        {
            using (var b = new SKBitmap(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Unpremul)))
            {
                for (int y = 0; y < height; y++)
                    for (int x = 0; x < width; x++)
                    {
                        var c = _px[(height - 1 - y) * width + x]; // Unity'de ilk satır alttadır
                        b.SetPixel(x, y, new SKColor(c.r, c.g, c.b, c.a));
                    }
                Picture = SKImage.FromBitmap(b);
            }
        }
    }

    public sealed class Sprite : Object
    {
        public Texture2D texture { get; private set; }
        public Rect rect { get; private set; }
        public Vector4 border { get; private set; }
        public float pixelsPerUnit { get; private set; }
        public Vector2 pivot { get; private set; }
        public static Sprite Create(Texture2D t, Rect r, Vector2 pivot, float ppu = 100f, uint extrude = 0, SpriteMeshType m = SpriteMeshType.Tight, Vector4 border = default)
            => new Sprite { texture = t, rect = r, border = border, pixelsPerUnit = ppu, pivot = new Vector2(pivot.x * r.width, pivot.y * r.height) };
    }

    public static class Resources
    {
        public static T Load<T>(string path) where T : Object
        {
            if (typeof(T) == typeof(Font))
            {
                string ttf = Path.Combine(Lite.ArtRoot, path + ".ttf");
                return File.Exists(ttf) ? (T)(Object)new Font { name = path, Face = SKTypeface.FromFile(ttf) } : null;
            }
            if (typeof(T) == typeof(AudioClip))
                return File.Exists(Path.Combine(Lite.ArtRoot, path + ".ogg")) ? (T)(Object)AudioClip.Create(path, 44100 * 90, 2, 44100, true) : null;
            string file = Path.Combine(Lite.ArtRoot, path + ".png");
            if (!File.Exists(file)) file = Path.ChangeExtension(file, ".jpg");
            if (!File.Exists(file) || (typeof(T) != typeof(Sprite) && typeof(T) != typeof(Texture2D))) return null;
            var t = new Texture2D(SKImage.FromEncodedData(file)) { name = Path.GetFileName(path) };
            return typeof(T) == typeof(Sprite) ? (T)(Object)Sprite.Create(t, new Rect(0f, 0f, t.width, t.height), new Vector2(0.5f, 0.5f)) : (T)(Object)t;
        }
        public static T GetBuiltinResource<T>(string name) where T : Object => typeof(T) == typeof(Font) ? (T)(Object)new Font { name = name } : null;
        public static void UnloadUnusedAssets() { }
    }

    public enum FontStyle { Normal, Bold, Italic, BoldAndItalic }
    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }
    public enum HorizontalWrapMode { Wrap, Overflow }
    public enum VerticalWrapMode { Truncate, Overflow }
    public class Font : Object { public Material material; internal SKTypeface Face; }
    public class Material : Object { public Texture mainTexture; public Color color; }

    // ---------------------------------------------------------------- ses (sessiz)
    public class AudioClip : Object
    {
        public delegate void PCMReaderCallback(float[] data);
        public float length { get; private set; }
        public int samples { get; private set; }
        public static AudioClip Create(string n, int samples, int ch, int hz, bool stream) => new AudioClip { name = n, samples = samples, length = samples / (float)hz };
        public static AudioClip Create(string n, int samples, int ch, int hz, bool stream, PCMReaderCallback cb) => Create(n, samples, ch, hz, stream);
        public bool SetData(float[] d, int o) => true;
    }
    public class AudioListener : Behaviour { public static float volume { get; set; } = 1f; public static bool pause { get; set; } }
    public class AudioSource : Behaviour
    {
        public AudioClip clip { get; set; }
        public float volume { get; set; }
        public float pitch { get; set; }
        public float spatialBlend { get; set; }
        private float _from;
        public float time { get => isPlaying ? Time.unscaledTime - _from : 0f; set => _from = Time.unscaledTime - value; }
        public int priority { get; set; }
        public int timeSamples { get; set; }
        public bool loop { get; set; }
        public bool playOnAwake { get; set; }
        public bool ignoreListenerPause { get; set; }
        public bool bypassEffects { get; set; }
        public bool isPlaying { get; private set; }
        public void Play() { isPlaying = true; time = 0f; }
        public void Stop() => isPlaying = false;
        public void Pause() => isPlaying = false;
        public void UnPause() => isPlaying = true;
        public void PlayOneShot(AudioClip c, float v = 1f) { }
        public void PlayScheduled(double t) { }
    }
    public static class AudioSettings { public static int outputSampleRate = 44100; public static double dspTime => Time.unscaledTime; }

    // ---------------------------------------------------------------- kamera, tuval
    public enum CameraClearFlags { SolidColor, Skybox, Depth, Nothing }
    public class Camera : Behaviour
    {
        public static Camera main { get; private set; }
        public Camera() { if (main is null) main = this; }
        public CameraClearFlags clearFlags { get; set; }
        public Color backgroundColor { get; set; }
        public bool orthographic { get; set; }
        public int cullingMask { get; set; }
        public float fieldOfView { get; set; }
        public float nearClipPlane { get; set; }
        public float farClipPlane { get; set; }
        public bool allowHDR { get; set; }
        public RenderTexture targetTexture { get; set; }
    }

    public enum RenderMode { ScreenSpaceOverlay, ScreenSpaceCamera, WorldSpace }
    public class Canvas : Behaviour
    {
        public RenderMode renderMode { get; set; }
        public int sortingOrder { get; set; }
        public bool overrideSorting { get; set; }
        public bool pixelPerfect { get; set; }
        public Camera worldCamera { get; set; }
        public float scaleFactor => 1f;
        public float referencePixelsPerUnit => 100f;
        public Canvas rootCanvas => transform.root.GetComponent<Canvas>();
        internal static readonly List<Canvas> Roots = new List<Canvas>();

        /// <summary>Kök tuvalleri ekrana oturtur ve yerleşimi hesaplar.</summary>
        public static void ForceUpdateCanvases()
        {
            foreach (var b in Lite.Behaviours.ToArray())
                if (b is Canvas c && c.transform.parent == null && c.transform is RectTransform rt)
                {
                    float scale = Screen.width * 1920f > Screen.height * 1080f ? Screen.height / 1920f : Screen.width / 1080f;
                    rt.localScale = new Vector3(scale, scale, 1f);
                    rt.sizeDelta = new Vector2(Screen.width / scale, Screen.height / scale);
                    rt.anchoredPosition = new Vector2(Screen.width / 2f, Screen.height / 2f);
                    UI.LayoutRebuilder.All(rt);
                }
        }
    }
    public class CanvasGroup : Behaviour
    {
        public float alpha { get; set; } = 1f;
        public bool interactable { get; set; } = true;
        public bool blocksRaycasts { get; set; } = true;
        public bool ignoreParentGroups { get; set; }
    }
    public class CanvasRenderer : Component { public void SetAlpha(float a) { } }

    public static class RectTransformUtility
    {
        public static Vector2 WorldToScreenPoint(Camera c, Vector3 p) => p;
        public static bool ScreenPointToLocalPointInRectangle(RectTransform r, Vector2 s, Camera c, out Vector2 p)
        {
            p = r.World.Inverse().Apply(s);
            return true;
        }
        public static bool RectangleContainsScreenPoint(RectTransform r, Vector2 s, Camera c = null) => r.rect.Contains(r.World.Inverse().Apply(s));
    }
}

namespace UnityEngine.Events
{
    public delegate void UnityAction();
    public delegate void UnityAction<T>(T a);
    public class UnityEvent
    {
        private UnityAction _a;
        public void AddListener(UnityAction a) => _a += a;
        public void RemoveListener(UnityAction a) => _a -= a;
        public void RemoveAllListeners() => _a = null;
        public void Invoke() => _a?.Invoke();
    }
    public class UnityEvent<T>
    {
        private UnityAction<T> _a;
        public void AddListener(UnityAction<T> a) => _a += a;
        public void RemoveListener(UnityAction<T> a) => _a -= a;
        public void RemoveAllListeners() => _a = null;
        public void Invoke(T v) => _a?.Invoke(v);
    }
}

