using NUnit.Framework;
using RealmWardens.Core.Combat;

namespace RealmWardens.Tests
{
    public class HealthTests
    {
        [Test]
        public void Damage_ClampsAtZero_KillsOnce()
        {
            var h = new Health(50f);
            var r1 = h.ApplyDamage(30f);
            Assert.AreEqual(30f, r1.Dealt, 1e-4);
            Assert.IsFalse(r1.Killed);

            var r2 = h.ApplyDamage(100f);
            Assert.AreEqual(20f, r2.Dealt, 1e-4);
            Assert.IsTrue(r2.Killed);
            Assert.IsTrue(h.IsDead);

            var r3 = h.ApplyDamage(10f);
            Assert.AreEqual(0f, r3.Dealt, 1e-4);
            Assert.IsFalse(r3.Killed);
        }

        [Test]
        public void Heal_CapsAtMax_NotWhenDead()
        {
            var h = new Health(100f);
            h.ApplyDamage(10f);
            Assert.AreEqual(10f, h.Heal(50f), 1e-4);
            Assert.AreEqual(100f, h.Current, 1e-4);

            h.ApplyDamage(500f);
            Assert.AreEqual(0f, h.Heal(50f), 1e-4);
            h.Revive();
            Assert.AreEqual(100f, h.Current, 1e-4);
            Assert.IsFalse(h.IsDead);
        }

        [Test]
        public void SetMax_KeepFractionOrClamp()
        {
            var h = new Health(100f);
            h.ApplyDamage(50f);
            h.SetMax(200f, keepFraction: true);
            Assert.AreEqual(100f, h.Current, 1e-4);
            h.SetMax(80f, keepFraction: false);
            Assert.AreEqual(80f, h.Current, 1e-4);
        }

        [Test]
        public void Status_RefreshKeepsLongerAndStronger()
        {
            var s = new StatusEffectSet();
            s.Apply(StatusKind.Slow, 2f, 0.3f);
            s.Apply(StatusKind.Slow, 1f, 0.5f);
            Assert.AreEqual(2f, s.Remaining(StatusKind.Slow), 1e-4);
            Assert.AreEqual(0.5f, s.Magnitude(StatusKind.Slow), 1e-4);
            Assert.AreEqual(0.5f, s.MoveSpeedMultiplier, 1e-4);

            s.Tick(2.1f);
            Assert.IsFalse(s.Has(StatusKind.Slow));
            Assert.AreEqual(1f, s.MoveSpeedMultiplier, 1e-4);
        }

        [Test]
        public void Status_StunStopsMovement_SlowIsCapped()
        {
            var s = new StatusEffectSet();
            s.Apply(StatusKind.Slow, 1f, 5f);
            Assert.AreEqual(1f - StatusEffectSet.MaxSlow, s.MoveSpeedMultiplier, 1e-4);
            s.Apply(StatusKind.Stun, 0.5f, 0f);
            Assert.IsTrue(s.IsStunned);
            Assert.AreEqual(0f, s.MoveSpeedMultiplier, 1e-4);
        }

        [Test]
        public void Status_BurnTicksEveryHalfSecond()
        {
            var s = new StatusEffectSet();
            s.Apply(StatusKind.Burn, 2f, 10f); // 10 dps
            Assert.AreEqual(0f, s.Tick(0.3f), 1e-4);
            Assert.AreEqual(5f, s.Tick(0.3f), 1e-4);  // 0.6 s → one tick
            float total = 5f;
            for (int i = 0; i < 20; i++) total += s.Tick(0.1f);
            Assert.AreEqual(20f, total, 1e-3);        // 2 s of burn = 20, no more
        }
    }
}
