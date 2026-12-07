using NUnit.Framework;
using RealmWardens.Core.Character;

namespace RealmWardens.Tests
{
    public class AttackMotionTests
    {
        [Test]
        public void Sword_AlternatesForehandAndBackhand()
        {
            Assert.AreEqual(AttackMove.SwordForehand, AttackMoveRules.For(WeaponType.Sword, 0, 0));
            Assert.AreEqual(AttackMove.SwordBackhand, AttackMoveRules.For(WeaponType.Sword, 0, 1));
            Assert.AreEqual(AttackMove.SwordForehand, AttackMoveRules.For(WeaponType.Sword, 0, 2));
        }

        [Test]
        public void Fists_FollowComboIndex_ThenChainWhenUnknown()
        {
            Assert.AreEqual(AttackMove.JabRight, AttackMoveRules.For(WeaponType.Fists, 0, 5));
            Assert.AreEqual(AttackMove.JabLeft, AttackMoveRules.For(WeaponType.Fists, 1, 0));
            Assert.AreEqual(AttackMove.Uppercut, AttackMoveRules.For(WeaponType.Fists, 2, 0));
            Assert.AreEqual(AttackMove.JabRight, AttackMoveRules.For(WeaponType.Fists, 3, 0));
            Assert.AreEqual(AttackMove.Uppercut, AttackMoveRules.For(WeaponType.Fists, -1, 2));
            Assert.AreEqual(AttackMove.JabRight, AttackMoveRules.For(WeaponType.Fists, -1, -3));
        }

        [Test]
        public void OtherWeapons_OneMoveEach_RangedHoldReadyPose()
        {
            Assert.AreEqual(AttackMove.MaceSlam, AttackMoveRules.For(WeaponType.Mace, 0, 1));
            Assert.AreEqual(AttackMove.WhipSweep, AttackMoveRules.For(WeaponType.Whip, 0, 1));
            Assert.AreEqual(AttackMove.BowShot, AttackMoveRules.For(WeaponType.Bow, 0, 1));
            Assert.AreEqual(AttackMove.GunShot, AttackMoveRules.For(WeaponType.Gun, 2, 1));
            Assert.AreEqual(AttackMove.StaffThrust, AttackMoveRules.For(WeaponType.Staff, 0, 0));
            Assert.IsTrue(AttackMoveRules.HoldsReadyPose(WeaponType.Bow));
            Assert.IsTrue(AttackMoveRules.HoldsReadyPose(WeaponType.Gun));
            Assert.IsTrue(AttackMoveRules.HoldsReadyPose(WeaponType.Staff));
            Assert.IsFalse(AttackMoveRules.HoldsReadyPose(WeaponType.Sword));
            Assert.IsFalse(AttackMoveRules.HoldsReadyPose(WeaponType.Fists));
        }

        [Test]
        public void Timeline_EnvelopeStartsAndEndsAtRest_FullThroughHold()
        {
            var tl = new AttackTimeline(0.12f, 0.26f, 0.45f);
            Assert.AreEqual(0f, tl.Envelope(0f), 1e-5f);
            Assert.AreEqual(0f, tl.Envelope(1f), 1e-5f);
            Assert.AreEqual(1f, tl.Envelope(0.12f), 1e-5f);
            Assert.AreEqual(1f, tl.Envelope(0.3f), 1e-5f);
            Assert.AreEqual(1f, tl.Envelope(0.45f), 1e-5f);
            Assert.IsTrue(tl.Envelope(0.7f) > 0f && tl.Envelope(0.7f) < 1f);
        }

        [Test]
        public void Timeline_StrikeSnapsEarly_AndIsMonotonic()
        {
            var tl = new AttackTimeline(0.1f, 0.2f, 0.4f);
            Assert.AreEqual(0f, tl.Strike(0.05f), 1e-5f);
            Assert.AreEqual(1f, tl.Strike(0.2f), 1e-5f);
            Assert.AreEqual(1f, tl.Strike(0.9f), 1e-5f);
            Assert.IsTrue(tl.Strike(0.15f) > 0.5f); // ease-out: most of the swing happens early in the strike
            float last = 0f;
            for (int i = 0; i <= 100; i++)
            {
                float s = tl.Strike(i / 100f);
                Assert.IsTrue(s >= last - 1e-6f);
                last = s;
            }
        }

        [Test]
        public void Timeline_NoWindUp_StillBlendsIn()
        {
            var tl = new AttackTimeline(0f, 0.07f, 0.22f);
            Assert.IsTrue(tl.Envelope(0.01f) > 0f && tl.Envelope(0.01f) < 1f);
            Assert.AreEqual(1f, tl.Envelope(AttackTimeline.MinBlendIn), 1e-5f);
        }

        [Test]
        public void Timeline_RecoveryBump_PeaksMidRecovery()
        {
            var tl = new AttackTimeline(0f, 0.1f, 0.3f);
            Assert.AreEqual(0f, tl.RecoveryBump(0.2f), 1e-5f);
            Assert.AreEqual(1f, tl.RecoveryBump(0.65f), 1e-4f);
            Assert.AreEqual(0f, tl.RecoveryBump(1f), 1e-4f);
        }

        [Test]
        public void Timeline_OrdersBadValues()
        {
            var tl = new AttackTimeline(0.5f, 0.2f, 2f);
            Assert.AreEqual(0.5f, tl.WindUpEnd, 1e-6f);
            Assert.AreEqual(0.5f, tl.StrikeEnd, 1e-6f);
            Assert.AreEqual(0.95f, tl.HoldEnd, 1e-6f);
        }
    }
}
