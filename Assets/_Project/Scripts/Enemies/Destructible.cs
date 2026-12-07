using RealmWardens.Combat;
using RealmWardens.Core.Combat;
using UnityEngine;
using UnityEngine.AI;

namespace RealmWardens.Enemies
{
    /// <summary>
    /// Wall / wooden gate the player can break (GDD 3.6 Obstacles). The player auto-attacks it only when no
    /// enemy is in range. When broken its colliders and NavMesh carving turn off and the model sinks away.
    /// </summary>
    [RequireComponent(typeof(HealthComponent))]
    public sealed class Destructible : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float _maxHealth = 150f;
        [SerializeField, Min(0f)] private float _armor = 5f;
        [Tooltip("Model to hide when broken. Empty = all child renderers.")]
        [SerializeField] private Transform _visual;
        [SerializeField, Min(0.05f)] private float _breakTime = 0.4f;

        private HealthComponent _health;
        private float _break = -1f;
        private Vector3 _visualScale;

        private void Awake()
        {
            _health = GetComponent<HealthComponent>();
            _health.Setup(Team.Obstacle, TargetCategory.Obstacle, _maxHealth, _armor, refill: true);
            if (_visual == null) _visual = transform;
            _visualScale = _visual.localScale;
        }

        private void OnEnable() => _health.Died += OnBroken;
        private void OnDisable() => _health.Died -= OnBroken;

        private void OnBroken(HealthComponent hp, DamageInfo info)
        {
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            foreach (var o in GetComponentsInChildren<NavMeshObstacle>()) o.enabled = false;
            _break = 0f;
        }

        private void Update()
        {
            if (_break < 0f) return;
            _break += Time.deltaTime / _breakTime;
            float t = Mathf.Clamp01(_break);
            _visual.localScale = Vector3.Lerp(_visualScale, new Vector3(_visualScale.x * 1.1f, 0.01f, _visualScale.z * 1.1f), t);
            if (t >= 1f)
            {
                _break = -1f;
                if (_visual != transform) _visual.gameObject.SetActive(false);
                else foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
            }
        }
    }
}
