using UnityEngine;

namespace RealmWardens.UI
{
    /// <summary>
    /// Fits this RectTransform (the root of a screen's UI) to <see cref="Screen.safeArea"/> (notch / home bar) and
    /// keeps the portrait layout a centred column when the screen is wider than <see cref="_maxAspect"/>
    /// (iPad, or a landscape / free-aspect Game view in the Editor), so anchored panels never stretch out of
    /// proportion. Re-fits only when the screen changes; no allocation.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFrame : MonoBehaviour
    {
        [Tooltip("Widest allowed width ÷ height of the UI column. 0 = no limit. 0.75 = iPad portrait.")]
        [SerializeField, Range(0f, 2f)] private float _maxAspect = 0.75f;

        private RectTransform _rect;
        private Rect _lastSafe;
        private int _lastWidth, _lastHeight;

        private void Awake()
        {
            _rect = (RectTransform)transform;
            Apply();
        }

        private void Update()
        {
            if (Screen.width != _lastWidth || Screen.height != _lastHeight || Screen.safeArea != _lastSafe) Apply();
        }

        private void Apply()
        {
            int width = Screen.width, height = Screen.height;
            var safe = Screen.safeArea;
            _lastWidth = width;
            _lastHeight = height;
            _lastSafe = safe;
            if (width <= 0 || height <= 0) return;

            if (_maxAspect > 0f && safe.width > safe.height * _maxAspect)
            {
                float column = safe.height * _maxAspect;
                safe.x += (safe.width - column) * 0.5f;
                safe.width = column;
            }

            _rect.anchorMin = new Vector2(safe.xMin / width, safe.yMin / height);
            _rect.anchorMax = new Vector2(safe.xMax / width, safe.yMax / height);
            _rect.offsetMin = Vector2.zero;
            _rect.offsetMax = Vector2.zero;
        }
    }
}
