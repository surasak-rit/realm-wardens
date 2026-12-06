using System.Collections.Generic;
using NUnit.Framework;
using RealmWardens.Core.Stats;

namespace RealmWardens.Tests
{
    public class StatCalculatorTests
    {
        private static readonly StatBlock Race = new StatBlock(100f, 10f, 5f, 1f, 10f, 0.05f);
        private static readonly StatBlock One = StatBlock.All(1f);

        [Test]
        public void RaceTimesClass_PlusClassFlat()
        {
            var classMul = new StatBlock(1.2f, 1.5f, 1f, 0.5f, 2f, 2f, 1f);
            var classFlat = new StatBlock(0f, 0f, 0f, 0f, 0f, 0f, 1.8f);
            var s = StatCalculator.Compute(Race, classMul, classFlat);

            Assert.AreEqual(120f, s.maxHealth, 1e-4);
            Assert.AreEqual(15f, s.armor, 1e-4);
            Assert.AreEqual(5f, s.moveSpeed, 1e-4);
            Assert.AreEqual(0.5f, s.attackSpeed, 1e-4);
            Assert.AreEqual(20f, s.damage, 1e-4);
            Assert.AreEqual(0.1f, s.critChance, 1e-4);
            Assert.AreEqual(1.8f, s.attackRange, 1e-4);
        }

        [Test]
        public void Modifiers_FlatThenPercentSum_ThenMultiply()
        {
            var mods = new List<StatModifier>
            {
                StatModifier.Flat(StatType.Damage, 10f),       // 10 + 10 = 20
                StatModifier.Percent(StatType.Damage, 0.25f),
                StatModifier.Percent(StatType.Damage, 0.25f),  // × 1.5 = 30
                StatModifier.Multiply(StatType.Damage, 2f),    // × 2 = 60
                StatModifier.Multiply(StatType.Damage, 0.5f),  // × 0.5 = 30
            };
            var s = StatCalculator.Compute(Race, One, default, mods);
            Assert.AreEqual(30f, s.damage, 1e-4);
            Assert.AreEqual(100f, s.maxHealth, 1e-4); // others untouched
        }

        [Test]
        public void ElfStyleRangePercent_AppliesToClassRange()
        {
            var flatRange = new StatBlock(0, 0, 0, 0, 0, 0, 10f);
            var s = StatCalculator.Compute(Race, One, flatRange,
                new[] { StatModifier.Percent(StatType.AttackRange, 0.15f) });
            Assert.AreEqual(11.5f, s.attackRange, 1e-4);
        }

        [Test]
        public void Results_AreClamped()
        {
            var s = StatCalculator.Compute(Race, One, default, new[]
            {
                StatModifier.Flat(StatType.Armor, -50f),
                StatModifier.Flat(StatType.CritChance, 5f),
            });
            Assert.AreEqual(0f, s.armor);
            Assert.AreEqual(1f, s.critChance);
        }

        [Test]
        public void NullModifiers_SameAsEmpty()
        {
            Assert.AreEqual(StatCalculator.Compute(Race, One, default, new StatModifier[0]),
                StatCalculator.Compute(Race, One, default));
        }

        [Test]
        public void Indexer_ReadsAndWritesEveryStat()
        {
            var b = default(StatBlock);
            for (int i = 0; i < StatTypes.Count; i++) b[(StatType)i] = i + 1;
            Assert.AreEqual(new StatBlock(1, 2, 3, 4, 5, 6, 7), b);
        }

        [Test]
        public void RaceBalance_FlagsOnlyStatsBeyondTwentyPercent()
        {
            var races = new List<KeyValuePair<string, StatBlock>>
            {
                new KeyValuePair<string, StatBlock>("a", new StatBlock(100, 10, 5, 1, 10, 0.05f)),
                new KeyValuePair<string, StatBlock>("b", new StatBlock(100, 10, 5, 1, 10, 0.05f)),
                new KeyValuePair<string, StatBlock>("c", new StatBlock(100, 10, 5, 1, 10, 0.05f)),
                new KeyValuePair<string, StatBlock>("d", new StatBlock(100, 10, 5, 1, 20, 0.05f)), // mean 12.5: d +60%, others -20%
            };
            var problems = RaceBalance.FindViolations(races);
            Assert.AreEqual(1, problems.Count);
            StringAssert.StartsWith("d: Damage", problems[0]);
        }

        [Test]
        public void RaceBalance_ExactlyTwentyPercent_Passes()
        {
            var races = new List<KeyValuePair<string, StatBlock>>
            {
                new KeyValuePair<string, StatBlock>("lo", new StatBlock(80, 10, 5, 1, 10, 0.05f)),
                new KeyValuePair<string, StatBlock>("hi", new StatBlock(120, 10, 5, 1, 10, 0.05f)),
            };
            Assert.AreEqual(0, RaceBalance.FindViolations(races).Count);
        }
    }
}
