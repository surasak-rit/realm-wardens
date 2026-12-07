using System.Collections.Generic;
using RealmWardens.Bootstrap;
using UnityEngine;

namespace RealmWardens.Combat
{
    /// <summary>
    /// One <see cref="GameObjectPool"/> per prefab (projectiles, enemies, effects). Prewarm while loading so
    /// combat never Instantiates. Registered in ServiceLocator.Global by <see cref="CombatServices"/>.
    /// </summary>
    public sealed class PrefabPools
    {
        private readonly Transform _root;
        private readonly Dictionary<GameObject, GameObjectPool> _pools = new Dictionary<GameObject, GameObjectPool>();

        public PrefabPools(Transform root) => _root = root;

        public void Prewarm(GameObject prefab, int count, int maxSize = 200)
        {
            if (prefab == null) return;
            var pool = GetPool(prefab, maxSize);
            pool.Prewarm(count);
        }

        public GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation)
        {
            if (prefab == null) return null;
            return GetPool(prefab, 200).Spawn(position, rotation);
        }

        private GameObjectPool GetPool(GameObject prefab, int maxSize)
        {
            if (_pools.TryGetValue(prefab, out var pool) && pool != null) return pool;
            if (Application.isPlaying)
                Debug.Log($"[PrefabPools] Creating pool for '{prefab.name}'. Prewarm it while loading to avoid Instantiate in combat.");
            var go = new GameObject("Pool " + prefab.name);
            go.SetActive(false); // Awake runs after Initialize
            go.transform.SetParent(_root, false);
            pool = go.AddComponent<GameObjectPool>();
            pool.Initialize(prefab, 0, maxSize);
            go.SetActive(true);
            _pools[prefab] = pool;
            return pool;
        }
    }
}
