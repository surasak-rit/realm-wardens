#if RW_INPUT_SYSTEM
using RealmWardens.Core.Movement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.OnScreen;

namespace RealmWardens.UI
{
    /// <summary>
    /// Floating virtual joystick (GDD 3.3), lower-left of the screen: it appears where the finger
    /// lands, follows the finger past the rim, and feeds an Input System control
    /// (<c>&lt;Gamepad&gt;/leftStick</c>) so gameplay just reads the Move action.
    /// Put this on a transparent touch area; <see cref="_background"/> and <see cref="_knob"/> are its children.
    /// </summary>
    public sealed class FloatingJoystick : OnScreenControl, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [InputControl(layout = "Vector2")]
        [SerializeField] private string _controlPath = "<Gamepad>/leftStick";
        [SerializeField] private RectTransform _background;
        [SerializeField] private RectTransform _knob;
        [Tooltip("Stick radius in canvas units.")]
        [SerializeField] private float _radius = 110f;
        [Range(0f, 0.9f)]
        [SerializeField] private float _deadZone = 0.12f;
        [Tooltip("Origin moves with the finger when it goes past the rim.")]
        [SerializeField] private bool _followFinger = true;
        [Tooltip("Hide the stick while not touched.")]
        [SerializeField] private bool _hideWhenIdle = true;

        private RectTransform _area;
        private Canvas _canvas;
        private System.Numerics.Vector2 _origin;
        private int _pointerId = int.MinValue;

        protected override string controlPathInternal
        {
            get => _controlPath;
            set => _controlPath = value;
        }

        private void Awake()
        {
            _area = (RectTransform)transform;
            _canvas = GetComponentInParent<Canvas>();
            SetVisible(!_hideWhenIdle);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_pointerId != int.MinValue) return; // already held by another finger
            _pointerId = eventData.pointerId;
            _origin = ToLocal(eventData);
            if (_background != null) _background.anchoredPosition = ToUnity(_origin);
            SetVisible(true);
            Apply(_origin);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerId) return;
            var pointer = ToLocal(eventData);
            if (_followFinger)
            {
                _origin = JoystickMath.FollowOrigin(_origin, pointer, _radius);
                if (_background != null) _background.anchoredPosition = ToUnity(_origin);
            }
            Apply(pointer);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerId) return;
            _pointerId = int.MinValue;
            SendValueToControl(Vector2.zero);
            if (_knob != null) _knob.anchoredPosition = Vector2.zero;
            SetVisible(!_hideWhenIdle);
        }

        protected override void OnDisable()
        {
            _pointerId = int.MinValue;
            base.OnDisable();
        }

        private void Apply(System.Numerics.Vector2 pointer)
        {
            var value = JoystickMath.Evaluate(_origin, pointer, _radius, _deadZone);
            SendValueToControl(ToUnity(value));
            if (_knob != null) _knob.anchoredPosition = ToUnity(JoystickMath.KnobOffset(_origin, pointer, _radius));
        }

        /// <summary>Pointer position in the touch area's local space (canvas units, scale-independent).</summary>
        private System.Numerics.Vector2 ToLocal(PointerEventData eventData)
        {
            var cam = _canvas != null && _canvas.renderMode != RenderMode.ScreenSpaceOverlay ? _canvas.worldCamera : null;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_area, eventData.position, cam, out var local);
            return new System.Numerics.Vector2(local.x, local.y);
        }

        private void SetVisible(bool visible)
        {
            if (_background != null && _background.gameObject.activeSelf != visible) _background.gameObject.SetActive(visible);
        }

        private static Vector2 ToUnity(System.Numerics.Vector2 v) => new Vector2(v.X, v.Y);
    }
}
#endif
