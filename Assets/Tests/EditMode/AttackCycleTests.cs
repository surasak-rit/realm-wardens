using NUnit.Framework;
using RealmWardens.Core.Combat;

namespace RealmWardens.Tests
{
    public class AttackCycleTests
    {
        private static int CountShots(AttackCycle c, float seconds, float aps, bool hasTarget, float dt = 0.01f)
        {
            int shots = 0;
            for (float t = 0f; t < seconds - 1e-6f; t += dt)
                if (c.Tick(dt, aps, hasTarget, out _)) shots++;
            return shots;
        }

        [Test]
        public void NoTarget_NoAttack()
        {
            var c = new AttackCycle(AttackPattern.Single);
            Assert.AreEqual(0, CountShots(c, 3f, 2f, false));
        }

        [Test]
        public void Single_AttacksPerSecond()
        {
            var c = new AttackCycle(AttackPattern.Single);
            // first attack immediately, then every 0.5 s → t = 0, 0.5, 1.0, 1.5 within 2 s (excl. 2.0)
            Assert.AreEqual(4, CountShots(c, 1.995f, 2f, true));
        }

        [Test]
        public void Combo_FinisherOnLastHit_ThenWraps()
        {
            var c = new AttackCycle(AttackPattern.Combo(3, 2f));
            var mults = new System.Collections.Generic.List<float>();
            var idx = new System.Collections.Generic.List<int>();
            for (int i = 0; i < 400 && mults.Count < 4; i++)
                if (c.Tick(0.01f, 4f, true, out var shot)) { mults.Add(shot.DamageMultiplier); idx.Add(shot.ComboIndex); }
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 0 }, idx);
            CollectionAssert.AreEqual(new[] { 1f, 1f, 2f, 1f }, mults);
        }

        [Test]
        public void Combo_ResetsAfterPause()
        {
            var c = new AttackCycle(AttackPattern.Combo(3, 2f, resetTime: 1f));
            Assert.IsTrue(c.Tick(0.01f, 4f, true, out var a));
            Assert.AreEqual(0, a.ComboIndex);
            CountShots(c, 2f, 4f, false);           // no target for 2 s
            Assert.IsTrue(c.Tick(0.01f, 4f, true, out var b));
            Assert.AreEqual(0, b.ComboIndex);
        }

        [Test]
        public void Burst_FiresAllShots_ThenWaitsForCooldown()
        {
            var c = new AttackCycle(AttackPattern.Burst(3, 0.1f));
            Assert.IsTrue(c.Tick(0.01f, 1f, true, out var first));
            Assert.IsTrue(first.StartsAttack);
            Assert.AreEqual(2, CountShots(c, 0.5f, 1f, true));    // remaining 2 shots of the burst
            Assert.AreEqual(0, CountShots(c, 0.45f, 1f, true));   // reloading (cooldown 1 s from start)
            Assert.AreEqual(1, CountShots(c, 0.1f, 1f, true));    // next burst starts
        }

        [Test]
        public void Burst_CancelledWhenTargetLost()
        {
            var c = new AttackCycle(AttackPattern.Burst(5, 0.1f));
            Assert.IsTrue(c.Tick(0.01f, 0.5f, true, out _));
            Assert.AreEqual(0, CountShots(c, 0.3f, 0.5f, false));
            Assert.IsFalse(c.IsBursting);
        }

        [Test]
        public void ZeroAttackSpeed_NeverAttacks()
        {
            var c = new AttackCycle(AttackPattern.Single);
            Assert.AreEqual(0, CountShots(c, 1f, 0f, true));
        }
    }
}
