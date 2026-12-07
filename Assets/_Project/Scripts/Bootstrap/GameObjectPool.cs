using RealmWardens.Core.Pooling;
using UnityEngine;

namespace RealmWardens.Bootstrap
{
    /// <summary>
    /// Pools instances of one prefab. Spawn instead of Instantiate, Despawn instead of Destroy.
    /// Pooled objects get a <see cref="PooledObject"/> so they can return themselves.
    /// </summary>
    public sealed class GameObjectPool : MonoBehaviour
    {
        [SerializeField] private GameObject _prefab;
        [SerializeField, Min(0)] private int _prewarm = 10;
        [SerializeField, Min(1)] private int _maxSize = 200;

        private Pool<GameObject> _pool;

        public int CountActive => _pool?.CountActive ?? 0;
        public int CountInactive => _pool?.CountInactive ?? 0;

        private void Awake()
        {
            if (_prefab == null)
            {
                Debug.LogError($"[{nameof(GameObjectPool)}] Prefab is not assigned.", this);
                enabled = false;
                return;
            }
            EnsurePool();
            _pool.Prewarm(_prewarm);
        }

        /// <summary>Configure from code (call before first Spawn when not set in the Inspector).</summary>
        public void Initialize(GameObject prefab, int prewarm, int maxSize)
        {
            _prefab = prefab;
            _prewarm = prewarm;
            _maxSize = maxSize;
            _pool = null;
            EnsurePool();
            _pool.Prewarm(prewarm);
        }

        /// <summary>Creates up to <paramref name="count"/> more inactive instances now (call while loading).</summary>
        public void Prewarm(int count)
        {
            EnsurePool();
            _pool.Prewarm(count);
        }

        public GameObject Spawn(Vector3 position, Quaternion rotation)
        {
            EnsurePool();
            var go = _pool.Get();
            go.transform.SetPositionAndRotation(position, rotation);
            go.SetActive(true); // activate after positioning so OnEnable sees the right place
            return go;
        }

        public void Despawn(GameObject go)
        {
            if (go == null) return;
            _pool.Release(go);
        }

        private void EnsurePool()
        {
            if (_pool != null) return;
            _pool = new Pool<GameObject>(
                create: CreateInstance,
                onGet: null,
                onRelease: go =>
                {
                    go.SetActive(false);
                    go.transform.SetParent(transform, false);
                },
                onDestroy: go => Destroy(go),
                maxSize: _maxSize,
                collectionCheck: Debug.isDebugBuild);
        }

        private GameObject CreateInstance()
        {
            var go = Instantiate(_prefab, transform);
            go.SetActive(false);
            if (!go.TryGetComponent(out PooledObject pooled)) pooled = go.AddComponent<PooledObject>();
            pooled.Owner = this;
            return go;
        }

        private void OnDestroy() => _pool?.Clear();
    }
}
