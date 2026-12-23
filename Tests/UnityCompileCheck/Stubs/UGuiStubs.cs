// Unity'nin uGUI paketinin (com.unity.ugui) SADECE derleme kontrolü için yazılmış taklidi.
// Gerçek oyunda kullanılmaz; Unity kendi UnityEngine.UI kütüphanesini kullanır.
// Oyunun kullandığı API yüzeyi gerçek uGUI ile aynı isim ve imzalara sahiptir.
#pragma warning disable 0067, 0649, 1591

using UnityEngine.Events;

namespace UnityEngine.EventSystems
{
    public abstract class UIBehaviour : MonoBehaviour
    {
        public virtual bool IsActive() { return isActiveAndEnabled; }
    }

    public class EventSystem : UIBehaviour
    {
        public static EventSystem current { get; set; }
        public GameObject currentSelectedGameObject { get { return null; } }
        public void SetSelectedGameObject(GameObject selected) { }
        public void RaycastAll(PointerEventData eventData, System.Collections.Generic.List<RaycastResult> raycastResults) { }
    }

    public struct RaycastResult
    {
        public BaseRaycaster module;
        public float distance;
        public float index;
        public int depth;
        public int sortingLayer;
        public int sortingOrder;
        public Vector3 worldPosition;
        public Vector3 worldNormal;
        public Vector2 screenPosition;
        public int displayIndex;
        public GameObject gameObject { get; set; }
        public bool isValid { get { return false; } }
        public void Clear() { }
    }

    public static class ExecuteEvents
    {
        public delegate void EventFunction<T1>(T1 handler, BaseEventData eventData);
        public static EventFunction<IPointerDownHandler> pointerDownHandler { get { return null; } }
        public static EventFunction<IPointerUpHandler> pointerUpHandler { get { return null; } }
        public static EventFunction<IPointerClickHandler> pointerClickHandler { get { return null; } }
        public static EventFunction<IInitializePotentialDragHandler> initializePotentialDrag { get { return null; } }
        public static EventFunction<IBeginDragHandler> beginDragHandler { get { return null; } }
        public static EventFunction<IDragHandler> dragHandler { get { return null; } }
        public static EventFunction<IEndDragHandler> endDragHandler { get { return null; } }
        public static bool Execute<T>(GameObject target, BaseEventData eventData, EventFunction<T> functor) where T : IEventSystemHandler { return false; }
        public static GameObject ExecuteHierarchy<T>(GameObject root, BaseEventData eventData, EventFunction<T> callbackFunction) where T : IEventSystemHandler { return null; }
        public static GameObject GetEventHandler<T>(GameObject root) where T : IEventSystemHandler { return null; }
    }

    public abstract class BaseInputModule : UIBehaviour { }
    public abstract class PointerInputModule : BaseInputModule { }
    public class StandaloneInputModule : PointerInputModule { }
    public abstract class BaseRaycaster : UIBehaviour { }

    public abstract class AbstractEventData { }
    public class BaseEventData : AbstractEventData
    {
        public BaseEventData(EventSystem eventSystem) { }
    }
    public class PointerEventData : BaseEventData
    {
        public enum InputButton { Left = 0, Right = 1, Middle = 2 }
        public PointerEventData(EventSystem eventSystem) : base(eventSystem) { }
        public Vector2 position { get; set; }
        public Vector2 delta { get; set; }
        public Vector2 pressPosition { get; set; }
        public Camera pressEventCamera { get { return null; } }
        public Camera enterEventCamera { get { return null; } }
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
    public interface IPointerDownHandler : IEventSystemHandler { void OnPointerDown(PointerEventData eventData); }
    public interface IPointerUpHandler : IEventSystemHandler { void OnPointerUp(PointerEventData eventData); }
    public interface IDragHandler : IEventSystemHandler { void OnDrag(PointerEventData eventData); }
    public interface IPointerClickHandler : IEventSystemHandler { void OnPointerClick(PointerEventData eventData); }
    public interface IInitializePotentialDragHandler : IEventSystemHandler { void OnInitializePotentialDrag(PointerEventData eventData); }
    public interface IBeginDragHandler : IEventSystemHandler { void OnBeginDrag(PointerEventData eventData); }
    public interface IEndDragHandler : IEventSystemHandler { void OnEndDrag(PointerEventData eventData); }
}

namespace UnityEngine.UI
{
    using UnityEngine.EventSystems;

    public interface ILayoutElement
    {
        float minWidth { get; }
        float preferredWidth { get; }
        float flexibleWidth { get; }
        float minHeight { get; }
        float preferredHeight { get; }
        float flexibleHeight { get; }
    }

    public abstract class Graphic : UIBehaviour
    {
        public virtual Color color { get; set; }
        public virtual bool raycastTarget { get; set; }
        public RectTransform rectTransform { get { return (RectTransform)transform; } }
        public virtual Material material { get; set; }
        public Canvas canvas { get { return null; } }
        public virtual Texture mainTexture { get { return null; } }
        public virtual void SetAllDirty() { }
        public virtual void SetVerticesDirty() { }
        public virtual void SetMaterialDirty() { }
        protected virtual void OnPopulateMesh(VertexHelper vh) { }
    }

    public class VertexHelper : System.IDisposable
    {
        public int currentVertCount { get { return 0; } }
        public void Clear() { }
        public void AddVert(Vector3 position, Color32 color, Vector4 uv0) { }
        public void AddTriangle(int idx0, int idx1, int idx2) { }
        public void Dispose() { }
    }

    public abstract class MaskableGraphic : Graphic
    {
        public bool maskable { get; set; }
    }

    public class RawImage : MaskableGraphic
    {
        public Texture texture { get; set; }
        public Rect uvRect { get; set; }
    }

    public class Image : MaskableGraphic, ILayoutElement
    {
        public enum Type { Simple, Sliced, Tiled, Filled }
        public enum FillMethod { Horizontal, Vertical, Radial90, Radial180, Radial360 }

        public Sprite sprite { get; set; }
        public Sprite overrideSprite { get; set; }
        public Type type { get; set; }
        public bool preserveAspect { get; set; }
        public bool fillCenter { get; set; }
        public FillMethod fillMethod { get; set; }
        public float fillAmount { get; set; }
        public float pixelsPerUnitMultiplier { get; set; }
        public float pixelsPerUnit { get { return 100f; } }
        public void SetNativeSize() { }

        public float minWidth { get { return 0; } }
        public float preferredWidth { get { return 0; } }
        public float flexibleWidth { get { return -1; } }
        public float minHeight { get { return 0; } }
        public float preferredHeight { get { return 0; } }
        public float flexibleHeight { get { return -1; } }
    }

    public class Text : MaskableGraphic, ILayoutElement
    {
        public virtual string text { get; set; }
        public Font font { get; set; }
        public int fontSize { get; set; }
        public FontStyle fontStyle { get; set; }
        public TextAnchor alignment { get; set; }
        public bool alignByGeometry { get; set; }
        public HorizontalWrapMode horizontalOverflow { get; set; }
        public VerticalWrapMode verticalOverflow { get; set; }
        public bool supportRichText { get; set; }
        public float lineSpacing { get; set; }
        public bool resizeTextForBestFit { get; set; }
        public int resizeTextMinSize { get; set; }
        public int resizeTextMaxSize { get; set; }

        public float minWidth { get { return 0; } }
        public float preferredWidth { get { return 0; } }
        public float flexibleWidth { get { return -1; } }
        public float minHeight { get { return 0; } }
        public float preferredHeight { get { return 0; } }
        public float flexibleHeight { get { return -1; } }
    }

    [System.Serializable]
    public struct ColorBlock
    {
        public Color normalColor { get; set; }
        public Color highlightedColor { get; set; }
        public Color pressedColor { get; set; }
        public Color selectedColor { get; set; }
        public Color disabledColor { get; set; }
        public float colorMultiplier { get; set; }
        public float fadeDuration { get; set; }
        public static ColorBlock defaultColorBlock { get { return new ColorBlock(); } }
    }

    public class Selectable : UIBehaviour
    {
        public enum Transition { None, ColorTint, SpriteSwap, Animation }

        public bool interactable { get; set; }
        public Graphic targetGraphic { get; set; }
        public ColorBlock colors { get; set; }
        public Transition transition { get; set; }
        public Image image { get; set; }
        public virtual void Select() { }
        public virtual bool IsInteractable() { return interactable; }
    }

    public class Button : Selectable
    {
        public class ButtonClickedEvent : UnityEvent { }

        public ButtonClickedEvent onClick { get; set; } = new ButtonClickedEvent();
    }

    public class InputField : Selectable
    {
        public enum ContentType { Standard, Autocorrected, IntegerNumber, DecimalNumber, Alphanumeric, Name, EmailAddress, Password, Pin, Custom }
        public enum LineType { SingleLine, MultiLineSubmit, MultiLineNewline }
        public class SubmitEvent : UnityEvent<string> { }
        public class OnChangeEvent : UnityEvent<string> { }

        public string text { get; set; }
        public Text textComponent { get; set; }
        public Graphic placeholder { get; set; }
        public int characterLimit { get; set; }
        public LineType lineType { get; set; }
        public ContentType contentType { get; set; }
        public int caretWidth { get; set; }
        public Color caretColor { get; set; }
        public bool customCaretColor { get; set; }
        public Color selectionColor { get; set; }
        public bool shouldHideMobileInput { get; set; }
        public SubmitEvent onEndEdit { get; set; }
        public OnChangeEvent onValueChanged { get; set; }
        public void ActivateInputField() { }
    }

    public class Slider : Selectable
    {
        public enum Direction { LeftToRight, RightToLeft, BottomToTop, TopToBottom }

        [System.Serializable]
        public class SliderEvent : UnityEvent<float> { }

        public RectTransform fillRect { get; set; }
        public RectTransform handleRect { get; set; }
        public Direction direction { get; set; }
        public float minValue { get; set; }
        public float maxValue { get; set; }
        public bool wholeNumbers { get; set; }
        public virtual float value { get; set; }
        public float normalizedValue { get; set; }
        public SliderEvent onValueChanged { get; set; } = new SliderEvent();
        public virtual void SetValueWithoutNotify(float input) { }
        public void SetDirection(Direction direction, bool includeRectLayouts) { }
    }

    public class ScrollRect : UIBehaviour
    {
        public enum MovementType { Unrestricted, Elastic, Clamped }
        public enum ScrollbarVisibility { Permanent, AutoHide, AutoHideAndExpandViewport }

        public RectTransform content { get; set; }
        public RectTransform viewport { get; set; }
        public bool horizontal { get; set; }
        public bool vertical { get; set; }
        public MovementType movementType { get; set; }
        public float elasticity { get; set; }
        public bool inertia { get; set; }
        public float decelerationRate { get; set; }
        public float scrollSensitivity { get; set; }
        public Vector2 normalizedPosition { get; set; }
        public float horizontalNormalizedPosition { get; set; }
        public float verticalNormalizedPosition { get; set; }
        public Vector2 velocity { get; set; }
        public void StopMovement() { }
        public virtual void OnInitializePotentialDrag(EventSystems.PointerEventData eventData) { }
        public virtual void OnBeginDrag(EventSystems.PointerEventData eventData) { }
        public virtual void OnDrag(EventSystems.PointerEventData eventData) { }
        public virtual void OnEndDrag(EventSystems.PointerEventData eventData) { }
    }

    public class RectMask2D : UIBehaviour { }

    public class Mask : UIBehaviour
    {
        public bool showMaskGraphic { get; set; }
    }

    public abstract class LayoutGroup : UIBehaviour, ILayoutElement
    {
        public RectOffset padding { get; set; }
        public TextAnchor childAlignment { get; set; }

        public float minWidth { get { return 0; } }
        public float preferredWidth { get { return 0; } }
        public float flexibleWidth { get { return -1; } }
        public float minHeight { get { return 0; } }
        public float preferredHeight { get { return 0; } }
        public float flexibleHeight { get { return -1; } }
    }

    public abstract class HorizontalOrVerticalLayoutGroup : LayoutGroup
    {
        public float spacing { get; set; }
        public bool childForceExpandWidth { get; set; }
        public bool childForceExpandHeight { get; set; }
        public bool childControlWidth { get; set; }
        public bool childControlHeight { get; set; }
        public bool childScaleWidth { get; set; }
        public bool childScaleHeight { get; set; }
        public bool reverseArrangement { get; set; }
    }

    public class HorizontalLayoutGroup : HorizontalOrVerticalLayoutGroup { }
    public class VerticalLayoutGroup : HorizontalOrVerticalLayoutGroup { }

    public class GridLayoutGroup : LayoutGroup
    {
        public Vector2 cellSize { get; set; }
        public Vector2 spacing { get; set; }
    }

    public class LayoutElement : UIBehaviour, ILayoutElement
    {
        public virtual bool ignoreLayout { get; set; }
        public virtual float minWidth { get; set; }
        public virtual float minHeight { get; set; }
        public virtual float preferredWidth { get; set; }
        public virtual float preferredHeight { get; set; }
        public virtual float flexibleWidth { get; set; }
        public virtual float flexibleHeight { get; set; }
        public virtual int layoutPriority { get; set; }
    }

    public class ContentSizeFitter : UIBehaviour
    {
        public enum FitMode { Unconstrained, MinSize, PreferredSize }

        public FitMode horizontalFit { get; set; }
        public FitMode verticalFit { get; set; }
    }

    public class AspectRatioFitter : UIBehaviour
    {
        public enum AspectMode { None, WidthControlsHeight, HeightControlsWidth, FitInParent, EnvelopeParent }

        public AspectMode aspectMode { get; set; }
        public float aspectRatio { get; set; }
    }

    public class CanvasScaler : UIBehaviour
    {
        public enum ScaleMode { ConstantPixelSize, ScaleWithScreenSize, ConstantPhysicalSize }
        public enum ScreenMatchMode { MatchWidthOrHeight = 0, Expand = 1, Shrink = 2 }

        public ScaleMode uiScaleMode { get; set; }
        public float referencePixelsPerUnit { get; set; }
        public float scaleFactor { get; set; }
        public Vector2 referenceResolution { get; set; }
        public ScreenMatchMode screenMatchMode { get; set; }
        public float matchWidthOrHeight { get; set; }
    }

    public class GraphicRaycaster : BaseRaycaster
    {
        public bool ignoreReversedGraphics { get; set; }
    }

    public class Shadow : UIBehaviour
    {
        public Color effectColor { get; set; }
        public Vector2 effectDistance { get; set; }
        public bool useGraphicAlpha { get; set; }
    }

    public class Outline : Shadow { }

    public static class LayoutUtility
    {
        public static float GetMinHeight(RectTransform rect) => 0f;
        public static float GetPreferredHeight(RectTransform rect) => 0f;
        public static float GetPreferredWidth(RectTransform rect) => 0f;
    }

    public static class LayoutRebuilder
    {
        public static void ForceRebuildLayoutImmediate(RectTransform layoutRoot) { }
        public static void MarkLayoutForRebuild(RectTransform rect) { }
    }
}
