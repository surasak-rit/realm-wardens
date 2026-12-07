using System.Collections.Generic;
using RealmWardens.Combat;
using RealmWardens.Core.Randomness;
using RealmWardens.Core.Services;
using UnityEngine;

namespace RealmWardens.Enemies
{
    /// <summary>
    /// Sends soldiers out of a camp (GDD 3.6) from the prefab pool: a few at start, then one every interval
    /// while fewer than the maximum are alive. Stops for good when its fortress falls. All instances are
    /// created while loading (prewarm), so spawning never instantiates.
    /// </summary>
    public sealed class EnemySpawner : MonoBehaviour
    {
        [SerializeField] private GameObject[] _prefabs = new GameObject[0];
        [SerializeField, Min(0)] private int _initialCount = 3;
        [SerializeField, Min(1)] private int _maxAlive = 6;
        [SerializeField, Min(0.5f)] private float _interval = 6f;
        [SerializeField, Min(0f)] private float _spawnRadius = 2.5f;
        [Tooltip("Spawning starts when the player comes within this distance. 0 = immediately.")]
        [SerializeField, Min(0f)] private float _activationRange = 22f;

        private readonly List<HealthComponent> _alive = new List<HealthComponent>(16);
        private PrefabPools _pools;
        private SeededRandom _rng;
        private float _nextSpawn;
        private bool _stopped;
        private bool _activated;
        private int _spawnIndex;

        public bool Stopped => _stopped;

#if UNITY_EDITOR
        public void EditorInit(GameObject[] prefabs, int initialCount, int maxAlive, float interval, float spawnRadius, float activationRange)
        {
            _prefabs = prefabs;
            _initialCount = initialCount;
            _maxAlive = maxAlive;
            _interval = interval;
            _spawnRadius = spawnRadius;
            _activationRange = activationRange;
        }
#endif

        private void Start()
        {
            _rng = new SeededRandom(StableHash.Fnv1a(name) ^ Mathf.RoundToInt(transform.position.x * 31f + transform.position.z));
            if (!ServiceLocator.Global.TryGet(out _pools))
            {
                Debug.LogError("[Spawner] No PrefabPools service: add CombatServices to the scene.", this);
                enabled = false;
                return;
            }
            // Every soldier this camp can field exists from the start (inactive).
            for (int i = 0; i < _prefabs.Length; i++)
                if (_prefabs[i] != null) _pools.Prewarm(_prefabs[i], _maxAlive);
        }

        public void Stop() => _stopped = true;

        private void Update()
        {
            if (_stopped || _pools == null || _prefabs.Length == 0) return;

            if (!_activated)
            {
                if (_activationRange > 0f && TargetRegistry.FindNearest(Core.Combat.Team.Enemy, transform.position, _activationRange) == null) return;
                _activated = true;
                for (int i = 0; i < _initialCount && CountAlive() < _maxAlive; i++) SpawnOne();
                _nextSpawn = Time.time + _interval;
                return;
            }

            if (Time.time < _nextSpawn) return;
            _nextSpawn = Time.time + _interval;
            if (CountAlive() < _maxAlive) SpawnOne();
        }

        private int CountAlive()
        {
            for (int i = _alive.Count - 1; i >= 0; i--)
            {
                var h = _alive[i];
                if (h == null || !h.IsAlive || !h.isActiveAndEnabled) _alive.RemoveAt(i);
            }
            return _alive.Count;
        }

        private void SpawnOne()
        {
            var prefab = _prefabs[_spawnIndex++ % _prefabs.Length];
            if (prefab == null) return;
            float angle = _rng.Range(0f, Mathf.PI * 2f);
            float radius = _rng.Range(0.3f, 1f) * _spawnRadius;
            var pos = transform.position + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            var go = _pools.Spawn(prefab, pos, transform.rotation);
            if (go != null && go.TryGetComponent(out HealthComponent h)) _alive.Add(h);
        }
    }
}
