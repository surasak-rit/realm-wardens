using RealmWardens.Core.Combat;
using UnityEngine;

namespace RealmWardens.Combat
{
    /// <summary>
    /// HP bar floating above a unit or building (GDD 2: green bar over the head). Two quads with one shared
    /// unlit material, colored per renderer with a MaterialPropertyBlock; faces the camera. Built once in Awake.
    /// </summary>
    [RequireComponent(typeof(HealthComponent))]
    public sealed class WorldHealthBar : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [SerializeField] private Material _material;
        [SerializeField] private float _height = 2.1f;
        [SerializeField] private Vector2 _size = new Vector2(1f, 0.12f);
        [Tooltip("Hide while at full HP (units). Buildings keep it visible.")]
        [SerializeField] private bool _hideWhenFull = true;
        [SerializeField] private Color _playerColor = new Color(0.3f, 0.85f, 0.35f);
        [SerializeField] private Color _enemyColor = new Color(0.9f, 0.25f, 0.2f);
        [SerializeField] private Color _obstacleColor = new Color(0.95f, 0.75f, 0.3f);
        [SerializeField] private Color _backColor = new Color(0f, 0f, 0f, 0.75f);

        private HealthComponent _health;
        private Transform _root;
        private Transform _fill;
        private Transform _camera;
        private MaterialPropertyBlock _mpb;
        private float _shown = -1f;
        private bool _visible = true;

        public Material Material
        {
            get => _material;
            set => _material = value;
        }

        public float Height
        {
            get => _height;
            set => _height = value;
        }

        private void Awake()
        {
            _health = GetComponent<HealthComponent>();
            _mpb = new MaterialPropertyBlock();
            _root = new GameObject("HealthBar").transform;
            _root.SetParent(transform, false);
            _root.localPosition = Vector3.up * _height;

            var back = CreateQuad("Back", _root, _backColor, 0f);
            back.localScale = new Vector3(_size.x + 0.06f, _size.y + 0.06f, 1f);
            _fill = CreateQuad("Fill", _root, TeamColor(), -0.01f);
            _fill.localScale = new Vector3(_size.x, _size.y, 1f);
        }

        private Color TeamColor() =>
            _health.Team == Team.Player ? _playerColor : _health.Team == Team.Obstacle ? _obstacleColor : _enemyColor;

        private Transform CreateQuad(string name, Transform parent, Color color, float z)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0f, z);
            var r = go.GetComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            if (_material != null) r.sharedMaterial = _material;
            _mpb.SetColor(BaseColorId, color);
            _mpb.SetColor(ColorId, color);
            r.SetPropertyBlock(_mpb);
            return go.transform;
        }

        private void OnEnable() => _shown = -1f;

        private void LateUpdate()
        {
            float fraction = _health.IsAlive ? _health.Fraction : 0f;
            bool visible = _health.IsAlive && !(_hideWhenFull && fraction >= 0.999f);
            if (visible != _visible)
            {
                _visible = visible;
                _root.gameObject.SetActive(visible);
            }
            if (!visible) return;

            if (_camera == null && Camera.main != null) _camera = Camera.main.transform;
            if (_camera != null) _root.rotation = _camera.rotation;

            if (!Mathf.Approximately(fraction, _shown))
            {
                _shown = fraction;
                // Anchor the fill to the left edge (quad pivot is its centre).
                _fill.localScale = new Vector3(_size.x * fraction, _size.y, 1f);
                _fill.localPosition = new Vector3(-_size.x * (1f - fraction) * 0.5f, 0f, -0.01f);
            }
        }
    }
}
