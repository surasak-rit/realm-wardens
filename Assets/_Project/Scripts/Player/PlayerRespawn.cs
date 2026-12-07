using RealmWardens.Combat;
using RealmWardens.Core.Events;
using RealmWardens.Core.Services;
using UnityEngine;

namespace RealmWardens.Player
{
    /// <summary>
    /// After the player dies: wait <see cref="CombatTuning.RespawnDelay"/> seconds, then come back at the start
    /// point with full HP. Enemies and buildings keep their damage (decided 2026-12-07).
    /// </summary>
    [RequireComponent(typeof(HealthComponent), typeof(PlayerCombat))]
    public sealed class PlayerRespawn : MonoBehaviour
    {
        [Tooltip("Empty = where the player stands when the scene starts.")]
        [SerializeField] private Transform _spawnPoint;
        [Tooltip("Used when there is no CombatTuning.")]
        [SerializeField, Min(0f)] private float _fallbackDelay = 3f;

        private HealthComponent _health;
        private PlayerCombat _combat;
        private CharacterController _body;
        private Vector3 _spawnPosition;
        private Quaternion _spawnRotation;
        private float _respawnAt = -1f;

        private void Awake()
        {
            _health = GetComponent<HealthComponent>();
            _combat = GetComponent<PlayerCombat>();
            _body = GetComponent<CharacterController>();
            _spawnPosition = _spawnPoint != null ? _spawnPoint.position : transform.position;
            _spawnRotation = _spawnPoint != null ? _spawnPoint.rotation : transform.rotation;
        }

        private void OnEnable() => _health.Died += OnDied;
        private void OnDisable() => _health.Died -= OnDied;

        private void OnDied(HealthComponent hp, Core.Combat.DamageInfo info)
        {
            float delay = ServiceLocator.Global.TryGet<CombatTuning>(out var t) && t != null ? t.RespawnDelay : _fallbackDelay;
            _respawnAt = Time.time + delay;
        }

        private void Update()
        {
            if (_respawnAt < 0f || Time.time < _respawnAt) return;
            _respawnAt = -1f;

            // CharacterController overrides transform moves while enabled.
            if (_body != null) _body.enabled = false;
            transform.SetPositionAndRotation(_spawnPosition, _spawnRotation);
            if (_body != null) _body.enabled = true;

            _health.Revive();
            _combat.OnRespawned();
            if (ServiceLocator.Global.TryGet<EventBus>(out var bus)) bus.Publish(new PlayerRespawnedEvent(_spawnPosition));
        }
    }
}
