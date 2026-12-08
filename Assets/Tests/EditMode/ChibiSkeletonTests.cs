using System.Collections.Generic;
using NUnit.Framework;
using RealmWardens.Core.Chibi;

namespace RealmWardens.Tests.EditMode
{
    public class ChibiSkeletonTests
    {
        private static readonly string[] Races = { "human", "elf", "dwarf", "orc" };

        [Test]
        public void EveryRaceHasAPreset_UnknownIsNull()
        {
            foreach (var r in Races) Assert.IsNotNull(ChibiBodySpec.ForRace(r));
            Assert.IsNull(ChibiBodySpec.ForRace("goblin"));
        }

        [Test]
        public void Bones_ParentsComeFirst_NamesUnique()
        {
            foreach (var r in Races)
            {
                var bones = ChibiSkeleton.Bones(ChibiBodySpec.ForRace(r));
                var seen = new HashSet<string>();
                foreach (var b in bones)
                {
                    Assert.IsTrue(seen.Add(b.Name));
                    if (b.Parent != null) Assert.IsTrue(seen.Contains(b.Parent));
                }
                Assert.AreEqual(ChibiBones.Rig, bones[0].Name);
            }
        }

        [Test]
        public void Bones_FollowSpecFormulas()
        {
            var s = ChibiBodySpec.Human();
            var b = ChibiSkeleton.Bones(s);
            float L = s.neckY - s.hipsY;
            Assert.AreEqual(s.hipsY, ChibiSkeleton.Find(b, ChibiBones.Hips).Position.Y, 1e-5);
            Assert.AreEqual(s.hipsY + 0.2f * L, ChibiSkeleton.Find(b, ChibiBones.Spine).Position.Y, 1e-5);
            Assert.AreEqual(s.hipsY + 0.47f * L, ChibiSkeleton.Find(b, ChibiBones.Spine1).Position.Y, 1e-5);
            Assert.AreEqual(s.hipsY + 0.73f * L, ChibiSkeleton.Find(b, ChibiBones.Spine2).Position.Y, 1e-5);
            Assert.AreEqual(s.neckY + 0.04f, ChibiSkeleton.Find(b, ChibiBones.Head).Position.Y, 1e-5);
            Assert.AreEqual(s.totalH, ChibiSkeleton.Find(b, ChibiBones.HeadTopEnd).Position.Y, 1e-5);
            var hand = ChibiSkeleton.Find(b, ChibiBones.Hand(Side.Right)).Position;
            Assert.AreEqual(s.shoulderHalfW + s.upperArmLen + s.foreArmLen, hand.X, 1e-5);
            Assert.AreEqual(s.neckY - 0.04f, hand.Y, 1e-5);
            Assert.AreEqual(-hand.X, ChibiSkeleton.Find(b, ChibiBones.Hand(Side.Left)).Position.X, 1e-5);
            Assert.AreEqual(ChibiSkeleton.AnkleY, ChibiSkeleton.Find(b, ChibiBones.Foot(Side.Left)).Position.Y, 1e-5);
        }

        [Test]
        public void Bones_VerticalChainsRiseAndKneeSitsBetween()
        {
            foreach (var r in Races)
            {
                var s = ChibiBodySpec.ForRace(r);
                var b = ChibiSkeleton.Bones(s);
                float Y(string n) => ChibiSkeleton.Find(b, n).Position.Y;
                Assert.Less(Y(ChibiBones.Hips), Y(ChibiBones.Spine));
                Assert.Less(Y(ChibiBones.Spine2), Y(ChibiBones.Neck));
                Assert.Less(Y(ChibiBones.Neck), Y(ChibiBones.Head));
                Assert.Less(Y(ChibiBones.Head), Y(ChibiBones.FaceRig));
                Assert.Less(Y(ChibiBones.FaceRig), Y(ChibiBones.HeadTopEnd));
                Assert.Less(Y(ChibiBones.Foot(Side.Right)), Y(ChibiBones.Leg(Side.Right)));
                Assert.Less(Y(ChibiBones.Leg(Side.Right)), Y(ChibiBones.UpLeg(Side.Right)));
            }
        }

        [Test]
        public void BuildB_IsWiderButKeepsBoneHeights()
        {
            var a = ChibiBodySpec.Human();
            var bSpec = a.WithBuild(BodyBuild.B);
            Assert.AreEqual(a.shoulderHalfW * ChibiBodySpec.BuildBShoulder, bSpec.shoulderHalfW, 1e-6);
            Assert.AreEqual(a.torsoWidth * ChibiBodySpec.BuildBTorso, bSpec.torsoWidth, 1e-6);
            Assert.AreEqual(a.armR * ChibiBodySpec.BuildBLimb, bSpec.armR, 1e-6);
            Assert.AreEqual(1.0, bSpec.waist, 1e-6);
            var ba = ChibiSkeleton.Bones(a);
            var bb = ChibiSkeleton.Bones(bSpec);
            for (int i = 0; i < ba.Length; i++) Assert.AreEqual(ba[i].Position.Y, bb[i].Position.Y, 1e-6);
            var back = bSpec.WithBuild(BodyBuild.A);
            Assert.AreEqual(a.shoulderHalfW, back.shoulderHalfW, 1e-6);
        }

        [Test]
        public void Sockets_HaveKnownParents()
        {
            var s = ChibiBodySpec.Orc();
            var bones = ChibiSkeleton.Bones(s);
            foreach (var sock in ChibiSkeleton.Sockets(s))
                if (sock.Parent != null) Assert.IsTrue(ChibiSkeleton.IndexOf(bones, sock.Parent) >= 0);
            foreach (var name in ChibiBones.AllSockets)
            {
                bool found = false;
                foreach (var sock in ChibiSkeleton.Sockets(s)) found |= sock.Name == name;
                Assert.IsTrue(found);
            }
        }
    }
}
