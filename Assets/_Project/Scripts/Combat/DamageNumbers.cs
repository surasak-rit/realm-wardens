using RealmWardens.Core.Combat;
using RealmWardens.Core.Events;
using RealmWardens.Core.Services;
using TMPro;
using UnityEngine;

namespace RealmWardens.Combat
{
    /// <summary>
    /// Floating damage numbers (GDD 2). A fixed ring of TextMeshPro labels is created at load; each hit reuses
    /// the oldest one, so combat never instantiates or allocates (SetText with a number does not allocate).
    /// </summary>
    public sealed class DamageNumbers : MonoBehaviour
    {
        [SerializeField, Min(4)] private int _capacity = 40;
        [SerializeField] private float _lifetime = 0.8f;
        [SerializeField] private float _riseSpeed = 1.6f;
        [SerializeField] private float _fontSize = 3.2f;
        [SerializeField] private float _critScale = 1.45f;
        [SerializeField] private Color _enemyHitColor = Color.white;
        [SerializeField] private Color _critColor = new Color(1f, 0.85f, 0.2f);
        [SerializeField] private Color _playerHitColor = new Color(1f, 0.35f, 0.3f);
        [SerializeField] private Color _statusColor = new Color(0.85f, 0.55f, 1f);
        [Tooltip("Optional font. Empty = TMP default font.")]
        [SerializeField] private TMP_FontAsset _font;

        private struct Label
        {
            public TextMeshPro Text;
            public Transform Transform;
            public float Age;
            public float Scale;
            public Color Color;
        }

        private Label[] _labels;
        private int _next;
        private EventBus _bus;
        private Transform _camera;

        private void Awake()
        {
            _labels = new Label[_capacity];
            for (int i = 0; i < _capacity; i++)
            {
                var go = new GameObject("DamageNumber");
                go.transform.SetParent(transform, false);
                var tmp = go.AddComponent<TextMeshPro>();
                if (_font != null) tmp.font = _font;
                tmp.fontSize = _fontSize;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.fontStyle = FontStyles.Bold;
                tmp.outlineWidth = 0.2f;
                tmp.outlineColor = new Color32(0, 0, 0, 200);
                tmp.textWrappingMode = TextWrappingModes.NoWrap;
                tmp.raycastTarget = false;
                go.SetActive(false);
                _labels[i] = new Label { Text = tmp, Transform = go.transform, Age = float.MaxValue };
            }
        }

        private void OnEnable()
        {
            if (ServiceLocator.Global.TryGet(out _bus)) _bus.Subscribe<DamageDealtEvent>(OnDamage);
        }

        private void OnDisable() => _bus?.Unsubscribe<DamageDealtEvent>(OnDamage);

        private void OnDamage(DamageDealtEvent e)
        {
            ref var l = ref _labels[_next];
            _next = (_next + 1) % _labels.Length;

            bool crit = (e.Flags & DamageFlags.Critical) != 0;
            l.Color = e.TargetTeam == Team.Player ? _playerHitColor
                : (e.Flags & DamageFlags.Status) != 0 ? _statusColor
                : crit ? _critColor : _enemyHitColor;
            l.Scale = crit ? _critScale : 1f;
            l.Age = 0f;
            l.Text.SetText("{0}", Mathf.Max(1, Mathf.RoundToInt(e.Amount)));
            l.Text.color = l.Color;
            // Small sideways jitter so numbers from fast hits don't stack exactly.
            float jitter = ((_next * 37) % 11 - 5) * 0.06f;
            l.Transform.position = e.Position + new Vector3(jitter, 0.4f, 0f);
            l.Transform.localScale = Vector3.one * l.Scale;
            l.Transform.gameObject.SetActive(true);
        }

        private void LateUpdate()
        {
            if (_camera == null && Camera.main != null) _camera = Camera.main.transform;
            var rot = _camera != null ? _camera.rotation : Quaternion.identity;
            float dt = Time.deltaTime;
            for (int i = 0; i < _labels.Length; i++)
            {
                ref var l = ref _labels[i];
                if (l.Age >= _lifetime) continue;
                l.Age += dt;
                if (l.Age >= _lifetime)
                {
                    l.Transform.gameObject.SetActive(false);
                    continue;
                }
                float t = l.Age / _lifetime;
                l.Transform.position += Vector3.up * (_riseSpeed * (1f - t) * dt);
                l.Transform.rotation = rot;
                // Pop in, then fade out in the last 40%.
                float pop = t < 0.15f ? Mathf.Lerp(1.4f, 1f, t / 0.15f) : 1f;
                l.Transform.localScale = Vector3.one * (l.Scale * pop);
                var c = l.Color;
                c.a = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
                l.Text.color = c;
            }
        }
    }
}
