using System.Collections.Generic;
using NUnit.Framework;
using RealmWardens.Core.Randomness;

namespace RealmWardens.Tests
{
    public class SeededRandomTests
    {
        [Test]
        public void SameSeed_SameSequence()
        {
            var a = new SeededRandom(12345);
            var b = new SeededRandom(12345);
            for (int i = 0; i < 1000; i++) Assert.AreEqual(a.NextUInt(), b.NextUInt());
        }

        [Test]
        public void DifferentSeeds_DifferentSequence()
        {
            var a = new SeededRandom(1);
            var b = new SeededRandom(2);
            int same = 0;
            for (int i = 0; i < 100; i++) if (a.NextUInt() == b.NextUInt()) same++;
            Assert.Less(same, 3);
        }

        [Test]
        public void KnownSequence_IsStableAcrossPlatforms()
        {
            // Golden values: if these change, every seeded boss/loot in existing saves changes too.
            var r = new SeededRandom(42);
            var actual = new uint[] { r.NextUInt(), r.NextUInt(), r.NextUInt() };
            CollectionAssert.AreEqual(Golden.Seed42, actual);
        }

        [Test]
        public void Range_StaysInBounds_AndHitsAllValues()
        {
            var r = new SeededRandom(7);
            var seen = new HashSet<int>();
            for (int i = 0; i < 10000; i++)
            {
                int v = r.Range(-3, 4);
                Assert.GreaterOrEqual(v, -3);
                Assert.Less(v, 4);
                seen.Add(v);
            }
            Assert.AreEqual(7, seen.Count);
        }

        [Test]
        public void Value01_InHalfOpenRange()
        {
            var r = new SeededRandom(99);
            for (int i = 0; i < 10000; i++)
            {
                float v = r.Value01();
                Assert.GreaterOrEqual(v, 0f);
                Assert.Less(v, 1f);
            }
        }

        [Test]
        public void WeightedIndex_FollowsWeights_AndSkipsZero()
        {
            var r = new SeededRandom(2026);
            var weights = new[] { 1f, 0f, 3f };
            var counts = new int[3];
            const int n = 40000;
            for (int i = 0; i < n; i++) counts[r.WeightedIndex(weights)]++;

            Assert.AreEqual(0, counts[1]);
            Assert.AreEqual(0.25, counts[0] / (double)n, 0.02);
            Assert.AreEqual(0.75, counts[2] / (double)n, 0.02);
        }

        [Test]
        public void StableHash_IsDeterministic()
        {
            Assert.AreEqual(StableHash.Fnv1a("zone_01"), StableHash.Fnv1a("zone_01"));
            Assert.AreNotEqual(StableHash.Fnv1a("zone_01"), StableHash.Fnv1a("zone_02"));
            Assert.AreEqual(Golden.HashSandbox, StableHash.Fnv1a("sandbox"));
        }
    }
}
