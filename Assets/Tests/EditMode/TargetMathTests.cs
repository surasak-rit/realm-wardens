using System.Numerics;
using NUnit.Framework;
using RealmWardens.Core.Character;
using RealmWardens.Core.Combat;

namespace RealmWardens.Tests
{
    public class TargetMathTests
    {
        [Test]
        public void Range_CountsTargetRadius()
        {
            Assert.IsTrue(TargetMath.InRange(Vector2.Zero, new Vector2(3f, 0f), 3f));
            Assert.IsFalse(TargetMath.InRange(Vector2.Zero, new Vector2(3.5f, 0f), 3f));
            Assert.IsTrue(TargetMath.InRange(Vector2.Zero, new Vector2(3.5f, 0f), 3f, 0.6f));
        }

        [Test]
        public void Cone_HalfAngleEachSide()
        {
            var fwd = new Vector2(0f, 1f);
            Assert.IsTrue(TargetMath.InCone(Vector2.Zero, fwd, new Vector2(0f, 2f), 90f));
            Assert.IsTrue(TargetMath.InCone(Vector2.Zero, fwd, new Vector2(1f, 1f), 90f));     // exactly 45°
            Assert.IsFalse(TargetMath.InCone(Vector2.Zero, fwd, new Vector2(1f, 0.5f), 90f));
            Assert.IsFalse(TargetMath.InCone(Vector2.Zero, fwd, new Vector2(0f, -1f), 180f));
            Assert.IsTrue(TargetMath.InCone(Vector2.Zero, fwd, new Vector2(0f, -1f), 360f));
            Assert.IsTrue(TargetMath.InCone(Vector2.Zero, fwd, Vector2.Zero, 10f));
        }

        [Test]
        public void Priority_CategoryBeforeDistance()
        {
            Assert.IsTrue(TargetMath.IsBetter(TargetCategory.Unit, 100f, TargetCategory.Obstacle, 1f));
            Assert.IsFalse(TargetMath.IsBetter(TargetCategory.Obstacle, 1f, TargetCategory.Structure, 100f));
            Assert.IsTrue(TargetMath.IsBetter(TargetCategory.Unit, 4f, TargetCategory.Unit, 9f));
        }

        [Test]
        public void MoveTowards_StopsAtTarget()
        {
            var p = TargetMath.MoveTowards(new Vector2(4f, 0f), Vector2.Zero, 1.5f);
            Assert.AreEqual(2.5f, p.X, 1e-4);
            Assert.AreEqual(Vector2.Zero, TargetMath.MoveTowards(new Vector2(1f, 0f), Vector2.Zero, 5f));
        }

        [Test]
        public void RacePassives()
        {
            Assert.AreEqual(11.5f, RacePassiveRules.AttackRange(10f, CombatRange.Long, PassiveKind.RangedRangeBonus, 0.15f), 1e-4);
            Assert.AreEqual(4.6f, RacePassiveRules.AttackRange(4f, CombatRange.Mid, PassiveKind.RangedRangeBonus, 0.15f), 1e-4);
            Assert.AreEqual(1.8f, RacePassiveRules.AttackRange(1.8f, CombatRange.Melee, PassiveKind.RangedRangeBonus, 0.15f), 1e-4);
            Assert.AreEqual(10f, RacePassiveRules.AttackRange(10f, CombatRange.Long, PassiveKind.AreaDamageBonus, 0.2f), 1e-4);

            Assert.AreEqual(1.2f, RacePassiveRules.OutgoingDamageMultiplier(DamageFlags.Area | DamageFlags.Projectile, PassiveKind.AreaDamageBonus, 0.2f), 1e-4);
            Assert.AreEqual(1f, RacePassiveRules.OutgoingDamageMultiplier(DamageFlags.Melee, PassiveKind.AreaDamageBonus, 0.2f), 1e-4);

            Assert.AreEqual(2f, RacePassiveRules.HealOnKill(100f, PassiveKind.HealOnKill, 0.02f), 1e-4);
            Assert.AreEqual(0f, RacePassiveRules.HealOnKill(100f, PassiveKind.ExpAndGoldBonus, 0.1f), 1e-4);
            Assert.AreEqual(1.1f, RacePassiveRules.RewardMultiplier(PassiveKind.ExpAndGoldBonus, 0.1f), 1e-4);
        }
    }
}
