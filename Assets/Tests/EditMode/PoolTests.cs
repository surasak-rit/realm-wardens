using System;
using NUnit.Framework;
using RealmWardens.Core.Pooling;

namespace RealmWardens.Tests
{
    public class PoolTests
    {
        private sealed class Item
        {
            public bool Active;
            public bool Destroyed;
        }

        private static Pool<Item> MakePool(int max = 10) => new Pool<Item>(
            () => new Item(),
            onGet: i => i.Active = true,
            onRelease: i => i.Active = false,
            onDestroy: i => i.Destroyed = true,
            maxSize: max);

        [Test]
        public void Get_ReusesReleasedItems()
        {
            var pool = MakePool();
            var a = pool.Get();
            pool.Release(a);
            var b = pool.Get();

            Assert.AreSame(a, b);
            Assert.AreEqual(1, pool.CountAll);
            Assert.IsTrue(b.Active);
        }

        [Test]
        public void Counts_TrackActiveAndInactive()
        {
            var pool = MakePool();
            var a = pool.Get();
            pool.Get();
            pool.Release(a);

            Assert.AreEqual(2, pool.CountAll);
            Assert.AreEqual(1, pool.CountActive);
            Assert.AreEqual(1, pool.CountInactive);
        }

        [Test]
        public void DoubleRelease_Throws()
        {
            var pool = MakePool();
            var a = pool.Get();
            pool.Release(a);
            Assert.Throws<InvalidOperationException>(() => pool.Release(a));
        }

        [Test]
        public void Release_BeyondMaxSize_DestroysItem()
        {
            var pool = MakePool(max: 1);
            var a = pool.Get();
            var b = pool.Get();
            pool.Release(a);
            pool.Release(b);

            Assert.IsFalse(a.Destroyed);
            Assert.IsTrue(b.Destroyed);
            Assert.AreEqual(1, pool.CountAll);
        }

        [Test]
        public void Prewarm_CreatesInactiveItems_ThenGetDoesNotCreate()
        {
            int created = 0;
            var pool = new Pool<Item>(() => { created++; return new Item(); });
            pool.Prewarm(5);
            Assert.AreEqual(5, pool.CountInactive);

            for (int i = 0; i < 5; i++) pool.Get();
            Assert.AreEqual(5, created);
        }

        [Test]
        public void Clear_DestroysInactiveOnly()
        {
            var pool = MakePool();
            var active = pool.Get();
            var idle = pool.Get();
            pool.Release(idle);
            pool.Clear();

            Assert.IsTrue(idle.Destroyed);
            Assert.IsFalse(active.Destroyed);
            Assert.AreEqual(1, pool.CountAll);
        }
    }
}
