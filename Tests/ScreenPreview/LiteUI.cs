// Unity taklidi: uGUI (resim, yazı, düğme, yerleşim grupları). Hesaplar gerçek uGUI ile aynı kurallara uyar.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.Events;
using UnityEngine.EventSystems;

namespace UnityEngine.EventSystems
{
    public abstract class UIBehaviour : MonoBehaviour { public virtual bool IsActive() => isActiveAndEnabled; }
    public class EventSystem : UIBehaviour
    {
        public static EventSystem current { get; set; }
        public EventSystem() => current = this;
        public int pixelDragThreshold { get; set; }
        public GameObject currentSelectedGameObject => null;
        public void SetSelectedGameObject(GameObject g) { }
        public void RaycastAll(PointerEventData e, List<RaycastResult> r) { }
    }
    public struct RaycastResult { public GameObject gameObject { get; set; } public bool isValid => false; }
    public static class ExecuteEvents
    {
        public delegate void EventFunction<T1>(T1 handler, BaseEventData e);
        public static EventFunction<IPointerDownHandler> pointerDownHandler => null;
        public static EventFunction<IPointerUpHandler> pointerUpHandler => null;
        public static EventFunction<IPointerClickHandler> pointerClickHandler => null;
        public static EventFunction<IInitializePotentialDragHandler> initializePotentialDrag => null;
        public static EventFunction<IBeginDragHandler> beginDragHandler => null;
        public static EventFunction<IDragHandler> dragHandler => null;
        public static EventFunction<IEndDragHandler> endDragHandler => null;
        public static bool Execute<T>(GameObject g, BaseEventData e, EventFunction<T> f) where T : IEventSystemHandler => false;
        public static GameObject ExecuteHierarchy<T>(GameObject g, BaseEventData e, EventFunction<T> f) where T : IEventSystemHandler => null;
        public static GameObject GetEventHandler<T>(GameObject g) where T : IEventSystemHandler => null;
    }
    public abstract class BaseInputModule : UIBehaviour { }
    public abstract class PointerInputModule : BaseInputModule { }
    public class StandaloneInputModule : PointerInputModule { }
    public abstract class BaseRaycaster : UIBehaviour { }
    public class BaseEventData { public BaseEventData(EventSystem s) { } }
    public class PointerEventData : BaseEventData
    {
        public enum InputButton { Left, Right, Middle }
        public PointerEventData(EventSystem s) : base(s) { }
        public Vector2 position { get; set; }
        public Vector2 delta { get; set; }
        public Vector2 pressPosition { get; set; }
        public Camera pressEventCamera => null;
        public Camera enterEventCamera => null;
        public int pointerId { get; set; }
        public InputButton button { get; set; }
        public int clickCount { get; set; }
        public float clickTime { get; set; }
        public bool eligibleForClick { get; set; }
        public bool useDragThreshold { get; set; }
        public bool dragging { get; set; }
        public GameObject pointerPress { get; set; }
        public GameObject rawPointerPress { get; set; }
        public GameObject pointerDrag { get; set; }
        public RaycastResult pointerCurrentRaycast { get; set; }
        public RaycastResult pointerPressRaycast { get; set; }
    }
    public interface IEventSystemHandler { }
    public interface IPointerDownHandler : IEventSystemHandler { void OnPointerDown(PointerEventData e); }
    public interface IPointerUpHandler : IEventSystemHandler { void OnPointerUp(PointerEventData e); }
    public interface IDragHandler : IEventSystemHandler { void OnDrag(PointerEventData e); }
    public interface IPointerClickHandler : IEventSystemHandler { void OnPointerClick(PointerEventData e); }
    public interface IInitializePotentialDragHandler : IEventSystemHandler { void OnInitializePotentialDrag(PointerEventData e); }
    public interface IBeginDragHandler : IEventSystemHandler { void OnBeginDrag(PointerEventData e); }
    public interface IEndDragHandler : IEventSystemHandler { void OnEndDrag(PointerEventData e); }
}

namespace UnityEngine.UI
{
    public interface ILayoutElement
    {
        float minWidth { get; }
        float preferredWidth { get; }
        float flexibleWidth { get; }
        float minHeight { get; }
        float preferredHeight { get; }
        float flexibleHeight { get; }
        int layoutPriority { get; }
    }
    public interface ILayoutController { void SetLayoutHorizontal(); void SetLayoutVertical(); }
    public interface ILayoutGroup : ILayoutController { }
    public interface ILayoutSelfController : ILayoutController { }
    public interface ILayoutIgnorer { bool ignoreLayout { get; } }

    public class VertexHelper : IDisposable
    {
        internal readonly List<Vector3> P = new List<Vector3>();
        internal readonly List<Color32> C = new List<Color32>();
        internal readonly List<Vector2> U = new List<Vector2>();
        internal readonly List<int> T = new List<int>();
        public int currentVertCount => P.Count;
        public void Clear() { P.Clear(); C.Clear(); U.Clear(); T.Clear(); }
        public void AddVert(Vector3 p, Color32 c, Vector4 uv) { P.Add(p); C.Add(c); U.Add(uv); }
        public void AddTriangle(int a, int b, int c) { T.Add(a); T.Add(b); T.Add(c); }
        internal void Quad(float x0, float y0, float x1, float y1, float u0, float v0, float u1, float v1, Color32 c)
        {
            int n = P.Count;
            AddVert(new Vector3(x0, y0), c, new Vector2(u0, v0));
            AddVert(new Vector3(x0, y1), c, new Vector2(u0, v1));
            AddVert(new Vector3(x1, y1), c, new Vector2(u1, v1));
            AddVert(new Vector3(x1, y0), c, new Vector2(u1, v0));
            AddTriangle(n, n + 1, n + 2);
            AddTriangle(n + 2, n + 3, n);
        }
        public void Dispose() { }
    }

    public abstract class Graphic : UIBehaviour
    {
        public virtual Color color { get; set; } = Color.white;
        public virtual bool raycastTarget { get; set; } = true;
        public RectTransform rectTransform => (RectTransform)transform;
        public virtual Material material { get; set; }
        public Canvas canvas => GetComponentInParent<Canvas>();
        public virtual Texture mainTexture => Texture2D.whiteTexture;
        public virtual void SetAllDirty() { }
        public virtual void SetVerticesDirty() { }
        public virtual void SetMaterialDirty() { }
        protected virtual void OnPopulateMesh(VertexHelper vh)
        {
            var r = rectTransform.rect;
            vh.Clear();
            vh.Quad(r.x, r.y, r.xMax, r.yMax, 0f, 0f, 1f, 1f, color);
        }
        internal void Fill(VertexHelper vh) => OnPopulateMesh(vh);
        public void CrossFadeAlpha(float a, float d, bool i) { }
    }

    public abstract class MaskableGraphic : Graphic { public bool maskable { get; set; } = true; }

    public class RawImage : MaskableGraphic
    {
        public Texture texture { get; set; }
        public Rect uvRect { get; set; } = new Rect(0f, 0f, 1f, 1f);
        public override Texture mainTexture => texture != null ? texture : Texture2D.whiteTexture;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            var r = rectTransform.rect;
            vh.Clear();
            vh.Quad(r.x, r.y, r.xMax, r.yMax, uvRect.x, uvRect.y, uvRect.xMax, uvRect.yMax, color);
        }
    }

    public class Image : MaskableGraphic, ILayoutElement
    {
        public enum Type { Simple, Sliced, Tiled, Filled }
        public enum FillMethod { Horizontal, Vertical, Radial90, Radial180, Radial360 }
        public Sprite sprite { get; set; }
        public Sprite overrideSprite { get => sprite; set => sprite = value; }
        public Type type { get; set; }
        public bool preserveAspect { get; set; }
        public bool fillCenter { get; set; } = true;
        public FillMethod fillMethod { get; set; }
        public float fillAmount { get; set; } = 1f;
        public float pixelsPerUnitMultiplier { get; set; } = 1f;
        public float pixelsPerUnit => sprite != null ? sprite.pixelsPerUnit / 100f : 1f;
        public override Texture mainTexture => sprite != null ? sprite.texture : Texture2D.whiteTexture;
        public void SetNativeSize() { if (sprite != null) rectTransform.sizeDelta = sprite.rect.size / pixelsPerUnit; }

        public float minWidth => 0f;
        public float minHeight => 0f;
        public float flexibleWidth => -1f;
        public float flexibleHeight => -1f;
        public int layoutPriority => 0;
        public float preferredWidth => sprite == null ? 0f : (type == Type.Sliced || type == Type.Tiled ? sprite.border.x + sprite.border.z : sprite.rect.width) / pixelsPerUnit;
        public float preferredHeight => sprite == null ? 0f : (type == Type.Sliced || type == Type.Tiled ? sprite.border.y + sprite.border.w : sprite.rect.height) / pixelsPerUnit;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            if (sprite == null)
            {
                vh.Quad(r.x, r.y, r.xMax, r.yMax, 0f, 0f, 1f, 1f, color);
                return;
            }
            float tw = sprite.texture.width, th = sprite.texture.height;
            float u0 = sprite.rect.x / tw, v0 = sprite.rect.y / th, u1 = sprite.rect.xMax / tw, v1 = sprite.rect.yMax / th;
            float ppu = pixelsPerUnit * pixelsPerUnitMultiplier;
            var b = sprite.border;
            if (type == Type.Sliced && (b.x > 0f || b.y > 0f || b.z > 0f || b.w > 0f))
            {
                float l = b.x / ppu, bo = b.y / ppu, ri = b.z / ppu, to = b.w / ppu;
                if (l + ri > r.width && l + ri > 0f) { float k = r.width / (l + ri); l *= k; ri *= k; }
                if (bo + to > r.height && bo + to > 0f) { float k = r.height / (bo + to); bo *= k; to *= k; }
                float[] x = { r.x, r.x + l, r.xMax - ri, r.xMax }, y = { r.y, r.y + bo, r.yMax - to, r.yMax };
                float[] u = { u0, u0 + b.x / tw, u1 - b.z / tw, u1 }, v = { v0, v0 + b.y / th, v1 - b.w / th, v1 };
                for (int i = 0; i < 3; i++)
                    for (int j = 0; j < 3; j++)
                        if ((fillCenter || i != 1 || j != 1) && x[i + 1] > x[i] && y[j + 1] > y[j]) vh.Quad(x[i], y[j], x[i + 1], y[j + 1], u[i], v[j], u[i + 1], v[j + 1], color);
                return;
            }
            if (type == Type.Tiled)
            {
                float w = sprite.rect.width / ppu, h = sprite.rect.height / ppu;
                for (float y = r.y; y < r.yMax - 0.01f; y += h)
                    for (float x = r.x; x < r.xMax - 0.01f; x += w)
                    {
                        float x1 = Math.Min(x + w, r.xMax), y1 = Math.Min(y + h, r.yMax);
                        vh.Quad(x, y, x1, y1, u0, v0, u0 + (u1 - u0) * (x1 - x) / w, v0 + (v1 - v0) * (y1 - y) / h, color);
                    }
                return;
            }
            if (type == Type.Filled)
            {
                if (fillMethod == FillMethod.Vertical) { r.height *= fillAmount; v1 = v0 + (v1 - v0) * fillAmount; }
                else { r.width *= fillAmount; u1 = u0 + (u1 - u0) * fillAmount; }
            }
            if (preserveAspect && sprite.rect.width > 0f && r.width > 0f && r.height > 0f)
            {
                float sr = sprite.rect.width / sprite.rect.height;
                var p = rectTransform.pivot;
                if (sr > r.width / r.height) { float h = r.width / sr; r.y += (r.height - h) * p.y; r.height = h; }
                else { float w = r.height * sr; r.x += (r.width - w) * p.x; r.width = w; }
            }
            vh.Quad(r.x, r.y, r.xMax, r.yMax, u0, v0, u1, v1, color);
        }
    }

    public class Text : MaskableGraphic, ILayoutElement
    {
        private string _text = "";
        public virtual string text { get => _text; set => _text = value ?? ""; }
        public Font font { get; set; }
        public int fontSize { get; set; } = 14;
        public FontStyle fontStyle { get; set; }
        public TextAnchor alignment { get; set; }
        public bool alignByGeometry { get; set; }
        public HorizontalWrapMode horizontalOverflow { get; set; }
        public VerticalWrapMode verticalOverflow { get; set; }
        public bool supportRichText { get; set; } = true;
        public float lineSpacing { get; set; } = 1f;
        public bool resizeTextForBestFit { get; set; }
        public int resizeTextMinSize { get; set; } = 10;
        public int resizeTextMaxSize { get; set; } = 40;

        internal TextFlow Flow(float width, int size) => new TextFlow(this, width, size);
        public float minWidth => 0f;
        public float minHeight => 0f;
        public float flexibleWidth => -1f;
        public float flexibleHeight => -1f;
        public int layoutPriority => 0;
        public float preferredWidth => Flow(float.PositiveInfinity, resizeTextForBestFit ? resizeTextMaxSize : fontSize).Width;
        public float preferredHeight => Flow(horizontalOverflow == HorizontalWrapMode.Wrap ? rectTransform.rect.width : float.PositiveInfinity, resizeTextForBestFit ? resizeTextMaxSize : fontSize).Height;
    }

    // ---------------------------------------------------------------- dokunulanlar
    public struct ColorBlock
    {
        public Color normalColor { get; set; }
        public Color highlightedColor { get; set; }
        public Color pressedColor { get; set; }
        public Color selectedColor { get; set; }
        public Color disabledColor { get; set; }
        public float colorMultiplier { get; set; }
        public float fadeDuration { get; set; }
        public static ColorBlock defaultColorBlock => new ColorBlock();
    }
    public struct Navigation { public enum Mode { None, Automatic } public Mode mode { get; set; } }
    public class Selectable : UIBehaviour
    {
        public enum Transition { None, ColorTint, SpriteSwap, Animation }
        public bool interactable { get; set; } = true;
        public Graphic targetGraphic { get; set; }
        public ColorBlock colors { get; set; }
        public Transition transition { get; set; }
        public Navigation navigation { get; set; }
        public Image image { get; set; }
        public bool IsInteractable() => interactable;
    }
    public class Button : Selectable
    {
        public class ButtonClickedEvent : UnityEvent { }
        public ButtonClickedEvent onClick { get; set; } = new ButtonClickedEvent();
    }
    public class Slider : Selectable
    {
        public enum Direction { LeftToRight, RightToLeft, BottomToTop, TopToBottom }
        public class SliderEvent : UnityEvent<float> { }
        private float _v;
        public RectTransform fillRect { get; set; }
        public RectTransform handleRect { get; set; }
        public Direction direction { get; set; }
        public float minValue { get; set; }
        public float maxValue { get; set; } = 1f;
        public bool wholeNumbers { get; set; }
        public float normalizedValue { get => Mathf.InverseLerp(minValue, maxValue, _v); set => this.value = Mathf.Lerp(minValue, maxValue, value); }
        public float value
        {
            get => _v;
            set
            {
                _v = Mathf.Clamp(wholeNumbers ? Mathf.Round(value) : value, minValue, maxValue);
                Show();
                onValueChanged.Invoke(_v);
            }
        }
        public SliderEvent onValueChanged { get; set; } = new SliderEvent();
        public void SetValueWithoutNotify(float v) { _v = Mathf.Clamp(v, minValue, maxValue); Show(); }
        private void Show()
        {
            float n = normalizedValue;
            if (fillRect != null) { fillRect.anchorMin = Vector2.zero; fillRect.anchorMax = new Vector2(n, 1f); }
            if (handleRect != null) { handleRect.anchorMin = new Vector2(n, 0f); handleRect.anchorMax = new Vector2(n, 1f); }
        }
    }
    public class InputField : Selectable
    {
        public enum LineType { SingleLine, MultiLineSubmit, MultiLineNewline }
        public enum ContentType { Standard, Alphanumeric, Name }
        public class OnChangeEvent : UnityEvent<string> { }
        public class SubmitEvent : UnityEvent<string> { }
        private string _t = "";
        private Text _c;
        private Graphic _p;
        public Text textComponent { get => _c; set { _c = value; Show(); } }
        public Graphic placeholder { get => _p; set { _p = value; Show(); } }
        public int characterLimit { get; set; }
        public LineType lineType { get; set; }
        public ContentType contentType { get; set; }
        public int caretWidth { get; set; }
        public bool customCaretColor { get; set; }
        public Color caretColor { get; set; }
        public Color selectionColor { get; set; }
        public bool isFocused => false;
        public string text { get => _t; set { _t = value ?? ""; Show(); onValueChanged.Invoke(_t); } }
        public OnChangeEvent onValueChanged { get; set; } = new OnChangeEvent();
        public SubmitEvent onEndEdit { get; set; } = new SubmitEvent();
        public void ActivateInputField() { }
        private void Show() { if (_c != null) _c.text = _t; if (_p != null) _p.enabled = _t.Length == 0; }
    }

    public class ScrollRect : UIBehaviour, IInitializePotentialDragHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public enum MovementType { Unrestricted, Elastic, Clamped }
        public class ScrollRectEvent : UnityEvent<Vector2> { }
        public RectTransform content { get; set; }
        public RectTransform viewport { get; set; }
        public bool horizontal { get; set; } = true;
        public bool vertical { get; set; } = true;
        public bool inertia { get; set; }
        public float elasticity { get; set; }
        public float decelerationRate { get; set; }
        public float scrollSensitivity { get; set; }
        public MovementType movementType { get; set; }
        public Vector2 velocity { get; set; }
        public ScrollRectEvent onValueChanged { get; set; } = new ScrollRectEvent();
        private RectTransform View => viewport != null ? viewport : (RectTransform)transform;
        public float verticalNormalizedPosition
        {
            get { float h = content.rect.height - View.rect.height; return h <= 0f ? 1f : 1f - Mathf.Clamp01(content.anchoredPosition.y / h); }
            set { float h = Mathf.Max(0f, content.rect.height - View.rect.height); content.anchoredPosition = new Vector2(content.anchoredPosition.x, (1f - value) * h); }
        }
        public float horizontalNormalizedPosition
        {
            get { float w = content.rect.width - View.rect.width; return w <= 0f ? 0f : Mathf.Clamp01(-content.anchoredPosition.x / w); }
            set { float w = Mathf.Max(0f, content.rect.width - View.rect.width); content.anchoredPosition = new Vector2(-value * w, content.anchoredPosition.y); }
        }
        public Vector2 normalizedPosition { get => new Vector2(horizontalNormalizedPosition, verticalNormalizedPosition); set { horizontalNormalizedPosition = value.x; verticalNormalizedPosition = value.y; } }
        public void StopMovement() { }
        public virtual void OnInitializePotentialDrag(PointerEventData e) { }
        public virtual void OnBeginDrag(PointerEventData e) { }
        public virtual void OnDrag(PointerEventData e) { }
        public virtual void OnEndDrag(PointerEventData e) { }
    }

    public class RectMask2D : UIBehaviour { public Vector4 padding { get; set; } }
    public class Mask : UIBehaviour { public bool showMaskGraphic { get; set; } = true; }
    public class GraphicRaycaster : BaseRaycaster { public bool ignoreReversedGraphics { get; set; } }
    public class CanvasScaler : UIBehaviour
    {
        public enum ScaleMode { ConstantPixelSize, ScaleWithScreenSize, ConstantPhysicalSize }
        public enum ScreenMatchMode { MatchWidthOrHeight, Expand, Shrink }
        public ScaleMode uiScaleMode { get; set; }
        public float referencePixelsPerUnit { get; set; }
        public float scaleFactor { get; set; }
        public Vector2 referenceResolution { get; set; }
        public ScreenMatchMode screenMatchMode { get; set; }
        public float matchWidthOrHeight { get; set; }
    }
    public class Shadow : UIBehaviour
    {
        public Color effectColor { get; set; } = new Color(0f, 0f, 0f, 0.5f);
        public Vector2 effectDistance { get; set; } = new Vector2(1f, -1f);
        public bool useGraphicAlpha { get; set; } = true;
    }
    public class Outline : Shadow { }

    // ---------------------------------------------------------------- yerleşim
    public class LayoutElement : UIBehaviour, ILayoutElement, ILayoutIgnorer
    {
        public virtual bool ignoreLayout { get; set; }
        public virtual float minWidth { get; set; } = -1f;
        public virtual float minHeight { get; set; } = -1f;
        public virtual float preferredWidth { get; set; } = -1f;
        public virtual float preferredHeight { get; set; } = -1f;
        public virtual float flexibleWidth { get; set; } = -1f;
        public virtual float flexibleHeight { get; set; } = -1f;
        public virtual int layoutPriority { get; set; } = 1;
    }

    public static class LayoutUtility
    {
        public static float Get(RectTransform r, Func<ILayoutElement, float> f, float def = 0f)
        {
            if (r == null) return 0f;
            float v = def;
            int max = int.MinValue;
            foreach (var p in r.gameObject.Parts)
            {
                if (!(p is ILayoutElement e) || (p is Behaviour b && !b.isActiveAndEnabled)) continue;
                int pr = e.layoutPriority;
                if (pr < max) continue;
                float x = f(e);
                if (x < 0f) continue;
                if (pr > max) { v = x; max = pr; }
                else if (x > v) v = x;
            }
            return v;
        }
        public static float GetMinSize(RectTransform r, int axis) => axis == 0 ? Get(r, e => e.minWidth) : Get(r, e => e.minHeight);
        public static float GetPreferredSize(RectTransform r, int axis) => axis == 0 ? GetPreferredWidth(r) : GetPreferredHeight(r);
        public static float GetFlexibleSize(RectTransform r, int axis) => axis == 0 ? Get(r, e => e.flexibleWidth) : Get(r, e => e.flexibleHeight);
        public static float GetPreferredWidth(RectTransform r) => Mathf.Max(Get(r, e => e.minWidth), Get(r, e => e.preferredWidth));
        public static float GetPreferredHeight(RectTransform r) => Mathf.Max(Get(r, e => e.minHeight), Get(r, e => e.preferredHeight));
    }

    public abstract class LayoutGroup : UIBehaviour, ILayoutElement, ILayoutGroup
    {
        public RectOffset padding { get; set; } = new RectOffset();
        public TextAnchor childAlignment { get; set; }
        protected readonly List<RectTransform> Children = new List<RectTransform>();
        protected readonly float[] Min = new float[2], Pref = new float[2], Flex = new float[2];
        public float minWidth => Min[0];
        public float preferredWidth => Pref[0];
        public float flexibleWidth => Flex[0];
        public float minHeight => Min[1];
        public float preferredHeight => Pref[1];
        public float flexibleHeight => Flex[1];
        public int layoutPriority => 0;
        protected RectTransform Rt => (RectTransform)transform;

        public virtual void CalculateLayoutInputHorizontal()
        {
            Children.Clear();
            foreach (var t in transform.Kids)
            {
                if (!(t is RectTransform r) || !r.gameObject.activeInHierarchy) continue;
                bool any = false, use = false;
                foreach (var p in r.gameObject.Parts)
                    if (p is ILayoutIgnorer ig) { any = true; if (!ig.ignoreLayout) use = true; }
                if (!any || use) Children.Add(r);
            }
        }
        public abstract void CalculateLayoutInputVertical();
        public abstract void SetLayoutHorizontal();
        public abstract void SetLayoutVertical();

        protected float Align(int axis) => axis == 0 ? (int)childAlignment % 3 * 0.5f : (int)childAlignment / 3 * 0.5f;
        protected float StartOffset(int axis, float need)
        {
            float pad = axis == 0 ? padding.horizontal : padding.vertical;
            return (axis == 0 ? padding.left : padding.top) + (Rt.rect.size[axis] - need - pad) * Align(axis);
        }
        protected static void SetChild(RectTransform r, int axis, float pos, float? size)
        {
            r.anchorMin = Vector2.up;
            r.anchorMax = Vector2.up;
            var s = r.sizeDelta;
            if (size.HasValue) { s[axis] = size.Value; r.sizeDelta = s; }
            var p = r.anchoredPosition;
            p[axis] = axis == 0 ? pos + s[axis] * r.pivot.x : -pos - s[axis] * (1f - r.pivot.y);
            r.anchoredPosition = p;
        }
    }

    public abstract class HorizontalOrVerticalLayoutGroup : LayoutGroup
    {
        public float spacing { get; set; }
        public bool childForceExpandWidth { get; set; } = true;
        public bool childForceExpandHeight { get; set; } = true;
        public bool childControlWidth { get; set; } = true;
        public bool childControlHeight { get; set; } = true;
        public bool childScaleWidth { get; set; }
        public bool childScaleHeight { get; set; }
        public bool reverseArrangement { get; set; }

        private void Sizes(RectTransform c, int axis, bool control, bool expand, out float min, out float pref, out float flex)
        {
            if (!control) { min = pref = c.sizeDelta[axis]; flex = 0f; }
            else { min = LayoutUtility.GetMinSize(c, axis); pref = LayoutUtility.GetPreferredSize(c, axis); flex = LayoutUtility.GetFlexibleSize(c, axis); }
            if (expand) flex = Mathf.Max(flex, 1f);
        }

        protected void Calc(int axis, bool isVertical)
        {
            float pad = axis == 0 ? padding.horizontal : padding.vertical, tMin = pad, tPref = pad, tFlex = 0f;
            bool control = axis == 0 ? childControlWidth : childControlHeight, expand = axis == 0 ? childForceExpandWidth : childForceExpandHeight;
            bool other = isVertical ^ (axis == 1);
            foreach (var c in Children)
            {
                Sizes(c, axis, control, expand, out float min, out float pref, out float flex);
                if (other) { tMin = Mathf.Max(min + pad, tMin); tPref = Mathf.Max(pref + pad, tPref); tFlex = Mathf.Max(flex, tFlex); }
                else { tMin += min + spacing; tPref += pref + spacing; tFlex += flex; }
            }
            if (!other && Children.Count > 0) { tMin -= spacing; tPref -= spacing; }
            Min[axis] = tMin;
            Pref[axis] = Mathf.Max(tMin, tPref);
            Flex[axis] = tFlex;
        }

        protected void Arrange(int axis, bool isVertical)
        {
            float size = Rt.rect.size[axis];
            bool control = axis == 0 ? childControlWidth : childControlHeight, expand = axis == 0 ? childForceExpandWidth : childForceExpandHeight;
            float align = Align(axis), pad = axis == 0 ? padding.horizontal : padding.vertical;
            if (isVertical ^ (axis == 1))
            {
                float inner = size - pad;
                foreach (var c in Children)
                {
                    Sizes(c, axis, control, expand, out float min, out float pref, out float flex);
                    float need = Mathf.Clamp(inner, min, flex > 0f ? size : pref), start = StartOffset(axis, need);
                    if (control) SetChild(c, axis, start, need);
                    else SetChild(c, axis, start + (need - c.sizeDelta[axis]) * align, null);
                }
                return;
            }
            float pos = axis == 0 ? padding.left : padding.top, mult = 0f, surplus = size - Pref[axis];
            if (surplus > 0f)
            {
                if (Flex[axis] == 0f) pos = StartOffset(axis, Pref[axis] - pad);
                else mult = surplus / Flex[axis];
            }
            float lerp = Min[axis] != Pref[axis] ? Mathf.Clamp01((size - Min[axis]) / (Pref[axis] - Min[axis])) : 0f;
            foreach (var c in Children)
            {
                Sizes(c, axis, control, expand, out float min, out float pref, out float flex);
                float s = Mathf.Lerp(min, pref, lerp) + flex * mult;
                if (control) SetChild(c, axis, pos, s);
                else SetChild(c, axis, pos + (s - c.sizeDelta[axis]) * align, null);
                pos += s + spacing;
            }
        }
    }

    public class HorizontalLayoutGroup : HorizontalOrVerticalLayoutGroup
    {
        public override void CalculateLayoutInputHorizontal() { base.CalculateLayoutInputHorizontal(); Calc(0, false); }
        public override void CalculateLayoutInputVertical() => Calc(1, false);
        public override void SetLayoutHorizontal() => Arrange(0, false);
        public override void SetLayoutVertical() => Arrange(1, false);
    }
    public class VerticalLayoutGroup : HorizontalOrVerticalLayoutGroup
    {
        public override void CalculateLayoutInputHorizontal() { base.CalculateLayoutInputHorizontal(); Calc(0, true); }
        public override void CalculateLayoutInputVertical() => Calc(1, true);
        public override void SetLayoutHorizontal() => Arrange(0, true);
        public override void SetLayoutVertical() => Arrange(1, true);
    }
    public class GridLayoutGroup : LayoutGroup
    {
        public Vector2 cellSize { get; set; }
        public Vector2 spacing { get; set; }
        private int Cols => Mathf.Max(1, Mathf.FloorToInt((Rt.rect.width - padding.horizontal + spacing.x + 0.001f) / (cellSize.x + spacing.x)));
        public override void CalculateLayoutInputHorizontal() { base.CalculateLayoutInputHorizontal(); Min[0] = Pref[0] = padding.horizontal + cellSize.x; Flex[0] = -1f; }
        public override void CalculateLayoutInputVertical()
        {
            int rows = Mathf.CeilToInt(Children.Count / (float)Cols - 0.001f);
            Min[1] = Pref[1] = padding.vertical + (cellSize.y + spacing.y) * rows - spacing.y;
            Flex[1] = -1f;
        }
        public override void SetLayoutHorizontal() { }
        public override void SetLayoutVertical()
        {
            int cols = Cols, used = Mathf.Min(cols, Children.Count), rows = Mathf.CeilToInt(Children.Count / (float)cols - 0.001f);
            float x = StartOffset(0, used * cellSize.x + (used - 1) * spacing.x), y = StartOffset(1, rows * cellSize.y + (rows - 1) * spacing.y);
            for (int i = 0; i < Children.Count; i++)
            {
                SetChild(Children[i], 0, x + i % cols * (cellSize.x + spacing.x), cellSize.x);
                SetChild(Children[i], 1, y + i / cols * (cellSize.y + spacing.y), cellSize.y);
            }
        }
    }

    public class ContentSizeFitter : UIBehaviour, ILayoutSelfController
    {
        public enum FitMode { Unconstrained, MinSize, PreferredSize }
        public FitMode horizontalFit { get; set; }
        public FitMode verticalFit { get; set; }
        private void Fit(int axis, FitMode m)
        {
            if (m == FitMode.Unconstrained) return;
            var r = (RectTransform)transform;
            r.SetSizeWithCurrentAnchors((RectTransform.Axis)axis, m == FitMode.MinSize ? LayoutUtility.GetMinSize(r, axis) : LayoutUtility.GetPreferredSize(r, axis));
        }
        public void SetLayoutHorizontal() => Fit(0, horizontalFit);
        public void SetLayoutVertical() => Fit(1, verticalFit);
    }

    public class AspectRatioFitter : UIBehaviour, ILayoutSelfController
    {
        public enum AspectMode { None, WidthControlsHeight, HeightControlsWidth, FitInParent, EnvelopeParent }
        public AspectMode aspectMode { get; set; }
        public float aspectRatio { get; set; } = 1f;
        internal void Fit()
        {
            var r = (RectTransform)transform;
            if (aspectMode == AspectMode.HeightControlsWidth) r.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, r.rect.height * aspectRatio);
            else if (aspectMode == AspectMode.WidthControlsHeight) r.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, r.rect.width / aspectRatio);
            else if (aspectMode != AspectMode.None)
            {
                r.anchorMin = Vector2.zero;
                r.anchorMax = Vector2.one;
                r.anchoredPosition = Vector2.zero;
                var p = ((RectTransform)r.parent).rect.size;
                var s = Vector2.zero;
                if ((p.y * aspectRatio < p.x) ^ (aspectMode == AspectMode.FitInParent)) s.y = p.x / aspectRatio - p.y;
                else s.x = p.y * aspectRatio - p.x;
                r.sizeDelta = s;
            }
        }
        public void SetLayoutHorizontal() => Fit();
        public void SetLayoutVertical() => Fit();
    }

    public static class LayoutRebuilder
    {
        public static void MarkLayoutForRebuild(RectTransform r) { }

        /// <summary>Kökten aşağı: kendi başına duran her yerleşimi sırayla hesaplar.</summary>
        internal static void All(RectTransform r)
        {
            if (!r.gameObject.Self) return;
            if (Has<ILayoutController>(r) && !(r.Up is RectTransform p && Has<ILayoutGroup>(p))) ForceRebuildLayoutImmediate(r);
            for (int i = 0; i < r.Kids.Count; i++) if (r.Kids[i] is RectTransform k) All(k);
        }

        public static void ForceRebuildLayoutImmediate(RectTransform r)
        {
            Measure(r, 0);
            Control(r, 0);
            Measure(r, 1);
            Control(r, 1);
        }

        private static bool Has<T>(RectTransform r)
        {
            foreach (var p in r.gameObject.Parts) if (p is T && (!(p is Behaviour b) || b.isActiveAndEnabled)) return true;
            return false;
        }

        private static void Measure(RectTransform r, int axis)
        {
            if (!r.gameObject.activeInHierarchy || !(Has<ILayoutElement>(r) || Has<ILayoutGroup>(r))) return;
            for (int i = 0; i < r.Kids.Count; i++) if (r.Kids[i] is RectTransform k) Measure(k, axis);
            foreach (var p in r.gameObject.Parts)
                if (p is LayoutGroup g && g.isActiveAndEnabled) { if (axis == 0) g.CalculateLayoutInputHorizontal(); else g.CalculateLayoutInputVertical(); }
        }

        private static void Control(RectTransform r, int axis)
        {
            if (!r.gameObject.activeInHierarchy || !Has<ILayoutController>(r)) return;
            for (int pass = 0; pass < 2; pass++)
                foreach (var p in r.gameObject.Parts)
                    if (p is ILayoutController c && (p is ILayoutSelfController) == (pass == 0) && ((Behaviour)p).isActiveAndEnabled)
                    {
                        if (axis == 0) c.SetLayoutHorizontal();
                        else c.SetLayoutVertical();
                    }
            for (int i = 0; i < r.Kids.Count; i++) if (r.Kids[i] is RectTransform k) Control(k, axis);
        }
    }
}
