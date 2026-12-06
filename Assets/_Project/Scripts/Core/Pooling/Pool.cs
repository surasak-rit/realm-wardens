using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace RealmWardens.Core.Pooling
{
    /// <summary>
    /// Engine-agnostic object pool. Use for projectiles, damage numbers, VFX, enemies —
    /// anything created/destroyed during combat. See GameObjectPool for the Unity wrapper.
    /// </summary>
    public sealed class Pool<T> where T : class
    {
        private readonly Stack<T> _inactive;
        private readonly HashSet<T> _inactiveSet;
        private readonly Func<T> _create;
        private readonly Action<T> _onGet;
        private readonly Action<T> _onRelease;
        private readonly Action<T> _onDestroy;
        private readonly int _maxSize;

        public int CountAll { get; private set; }
        public int CountInactive => _inactive.Count;
        public int CountActive => CountAll - CountInactive;

        /// <param name="create">Creates a new item (called when the pool is empty).</param>
        /// <param name="onGet">Called on every Get.</param>
        /// <param name="onRelease">Called on every Release.</param>
        /// <param name="onDestroy">Called when an item is dropped because the pool is full, or on Clear.</param>
        /// <param name="maxSize">Max inactive items kept. Extra released items are destroyed.</param>
        /// <param name="collectionCheck">Throw when the same item is released twice (small cost; keep on in development).</param>
        public Pool(Func<T> create, Action<T> onGet = null, Action<T> onRelease = null,
            Action<T> onDestroy = null, int maxSize = 1000, bool collectionCheck = true)
        {
            if (maxSize <= 0) throw new ArgumentOutOfRangeException(nameof(maxSize));
            _create = create ?? throw new ArgumentNullException(nameof(create));
            _onGet = onGet;
            _onRelease = onRelease;
            _onDestroy = onDestroy;
            _maxSize = maxSize;
            _inactive = new Stack<T>(Math.Min(maxSize, 64));
            if (collectionCheck) _inactiveSet = new HashSet<T>(ReferenceComparer.Instance);
        }

        public T Get()
        {
            T item;
            if (_inactive.Count == 0)
            {
                item = _create();
                if (item == null) throw new InvalidOperationException("Pool create function returned null.");
                CountAll++;
            }
            else
            {
                item = _inactive.Pop();
                _inactiveSet?.Remove(item);
            }
            _onGet?.Invoke(item);
            return item;
        }

        public void Release(T item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            if (_inactiveSet != null && _inactiveSet.Contains(item))
                throw new InvalidOperationException("Trying to release an item that is already in the pool.");

            _onRelease?.Invoke(item);

            if (_inactive.Count < _maxSize)
            {
                _inactive.Push(item);
                _inactiveSet?.Add(item);
            }
            else
            {
                CountAll--;
                _onDestroy?.Invoke(item);
            }
        }

        /// <summary>Create items up front (e.g. during loading) so combat never allocates.</summary>
        public void Prewarm(int count)
        {
            for (int i = 0; i < count && _inactive.Count < _maxSize; i++)
            {
                var item = _create();
                if (item == null) throw new InvalidOperationException("Pool create function returned null.");
                CountAll++;
                _inactive.Push(item);
                _inactiveSet?.Add(item);
            }
        }

        /// <summary>Destroy all inactive items. Active items stay counted until released.</summary>
        public void Clear()
        {
            while (_inactive.Count > 0)
            {
                var item = _inactive.Pop();
                CountAll--;
                _onDestroy?.Invoke(item);
            }
            _inactiveSet?.Clear();
        }

        private sealed class ReferenceComparer : IEqualityComparer<T>
        {
            public static readonly ReferenceComparer Instance = new ReferenceComparer();
            public bool Equals(T x, T y) => ReferenceEquals(x, y);
            public int GetHashCode(T obj) => RuntimeHelpers.GetHashCode(obj);
        }
    }
}
