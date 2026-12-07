using NUnit.Framework;
using RealmWardens.Core.Combat;

namespace RealmWardens.Tests
{
    public class LineOfSightRulesTests
    {
        private static SightHit Classify(bool hasHealth = true, bool shooter = false, bool target = false, bool alive = true,
            TargetCategory category = TargetCategory.Obstacle, bool hostile = false) =>
            LineOfSightRules.Classify(hasHealth, shooter, target, alive, category, hostile);

        [Test]
        public void Scenery_AlwaysBlocks()
        {
            Assert.AreEqual(SightHit.Block, Classify(hasHealth: false));
            Assert.AreEqual(SightHit.Block, Classify(hasHealth: false, shooter: true, target: true));
        }

        [Test]
        public void Shooter_Target_AndDeadThings_AreSeenThrough()
        {
            Assert.AreEqual(SightHit.Ignore, Classify(shooter: true, category: TargetCategory.Structure));
            Assert.AreEqual(SightHit.Ignore, Classify(target: true, hostile: true));
            Assert.AreEqual(SightHit.Ignore, Classify(alive: false, hostile: true));
        }

        [Test]
        public void Units_NeverBlock()
        {
            Assert.AreEqual(SightHit.Ignore, Classify(category: TargetCategory.Unit, hostile: true));
            Assert.AreEqual(SightHit.Ignore, Classify(category: TargetCategory.Unit, hostile: false));
        }

        [Test]
        public void Buildings_BlockFriendOrFoe_HostileOnesAreHit()
        {
            Assert.AreEqual(SightHit.Impact, Classify(category: TargetCategory.Obstacle, hostile: true));   // player vs palisade
            Assert.AreEqual(SightHit.Block, Classify(category: TargetCategory.Obstacle, hostile: false));   // enemy vs palisade
            Assert.AreEqual(SightHit.Impact, Classify(category: TargetCategory.Structure, hostile: true));
            Assert.AreEqual(SightHit.Block, Classify(category: TargetCategory.Structure, hostile: false));
        }

        [Test]
        public void BlocksSight_AnythingButIgnore()
        {
            Assert.IsFalse(LineOfSightRules.BlocksSight(SightHit.Ignore));
            Assert.IsTrue(LineOfSightRules.BlocksSight(SightHit.Block));
            Assert.IsTrue(LineOfSightRules.BlocksSight(SightHit.Impact));
        }
    }
}
