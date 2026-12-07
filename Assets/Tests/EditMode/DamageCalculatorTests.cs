using NUnit.Framework;
using RealmWardens.Core.Combat;

namespace RealmWardens.Tests
{
    public class DamageCalculatorTests
    {
        private static readonly CombatTuningValues Tuning = CombatTuningValues.Default;

        [Test]
        public void Armor_ReducesByPercent()
        {
            Assert.AreEqual(100f, DamageCalculator.Mitigate(100f, 0f, Tuning), 1e-4);
            Assert.AreEqual(50f, DamageCalculator.Mitigate(100f, 100f, Tuning), 1e-4);   // armor K halves
            Assert.AreEqual(100f / 1.1f, DamageCalculator.Mitigate(100f, 10f, Tuning), 1e-3);
        }

        [Test]
        public void Armor_NegativeCountsAsZero_AndMinimumApplies()
        {
            Assert.AreEqual(20f, DamageCalculator.Mitigate(20f, -50f, Tuning), 1e-4);
            Assert.AreEqual(1f, DamageCalculator.Mitigate(0.5f, 1000f, Tuning), 1e-4);
            Assert.AreEqual(0f, DamageCalculator.Mitigate(0f, 0f, Tuning), 1e-4);
        }

        [Test]
        public void Outgoing_CritWhenRollBelowChance()
        {
            var normal = DamageCalculator.Outgoing(10f, 2f, 0.25f, 0.5f, DamageFlags.Melee, Team.Player, null, Tuning);
            Assert.AreEqual(20f, normal.Amount, 1e-4);
            Assert.IsFalse(normal.IsCritical);

            var crit = DamageCalculator.Outgoing(10f, 2f, 0.25f, 0.1f, DamageFlags.Melee, Team.Player, null, Tuning);
            Assert.AreEqual(30f, crit.Amount, 1e-4);
            Assert.IsTrue(crit.IsCritical);
            Assert.IsTrue((crit.Flags & DamageFlags.Melee) != 0);
        }

        [Test]
        public void Lifesteal_FractionOfDealt()
        {
            Assert.AreEqual(3f, DamageCalculator.Lifesteal(100f, 0.03f), 1e-4);
            Assert.AreEqual(0f, DamageCalculator.Lifesteal(0f, 0.5f), 1e-4);
        }

        [Test]
        public void Teams_Hostility()
        {
            Assert.IsTrue(TeamRules.IsHostile(Team.Player, Team.Enemy));
            Assert.IsTrue(TeamRules.IsHostile(Team.Player, Team.Obstacle));
            Assert.IsTrue(TeamRules.IsHostile(Team.Enemy, Team.Player));
            Assert.IsFalse(TeamRules.IsHostile(Team.Enemy, Team.Obstacle));
            Assert.IsFalse(TeamRules.IsHostile(Team.Enemy, Team.Enemy));
            Assert.IsFalse(TeamRules.IsHostile(Team.Obstacle, Team.Player));
        }
    }
}
