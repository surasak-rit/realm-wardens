using System.Collections.Generic;
using System.Numerics;

namespace RealmWardens.Core.Chibi
{
    /// <summary>
    /// Bone and socket positions from a <see cref="ChibiBodySpec"/> (CharacterArt-Chibi 3.2, 4). Pure, testable.
    /// Bones come parents-first; every rest rotation is identity.
    /// </summary>
    public static class ChibiSkeleton
    {
        /// <summary>Eyes sit this far below the head centre (× headR), CharacterArt-Chibi 10.4.</summary>
        public const float EyeDrop = 0.18f;

        public static BonePose[] Bones(ChibiBodySpec s)
        {
            var list = new List<BonePose>(48);
            float L = s.neckY - s.hipsY;
            float headY = s.neckY + s.headLift;
            float armY = s.neckY - 0.04f;

            list.Add(new BonePose(ChibiBones.Rig, null, Vector3.Zero));
            list.Add(new BonePose(ChibiBones.Hips, ChibiBones.Rig, new Vector3(0f, s.hipsY, 0f)));
            list.Add(new BonePose(ChibiBones.Spine, ChibiBones.Hips, new Vector3(0f, s.hipsY + 0.20f * L, 0f)));
            list.Add(new BonePose(ChibiBones.Spine1, ChibiBones.Spine, new Vector3(0f, s.hipsY + 0.47f * L, 0f)));
            list.Add(new BonePose(ChibiBones.Spine2, ChibiBones.Spine1, new Vector3(0f, s.hipsY + 0.73f * L, 0f)));
            list.Add(new BonePose(ChibiBones.Neck, ChibiBones.Spine2, new Vector3(0f, s.neckY, 0f)));
            list.Add(new BonePose(ChibiBones.Head, ChibiBones.Neck, new Vector3(0f, headY, 0f)));
            list.Add(new BonePose(ChibiBones.HeadTopEnd, ChibiBones.Head, new Vector3(0f, s.totalH, 0f)));
            list.Add(new BonePose(ChibiBones.FaceRig, ChibiBones.Head, new Vector3(0f, EyeY(s), 0f)));

            foreach (var side in new[] { Side.Left, Side.Right })
            {
                float x = side.Sign();
                var hand = new Vector3(x * (s.shoulderHalfW + s.upperArmLen + s.foreArmLen), armY, 0f);
                list.Add(new BonePose(ChibiBones.Shoulder(side), ChibiBones.Spine2, new Vector3(x * 0.035f, armY, 0f)));
                list.Add(new BonePose(ChibiBones.Arm(side), ChibiBones.Shoulder(side), new Vector3(x * s.shoulderHalfW, armY, 0f)));
                list.Add(new BonePose(ChibiBones.ForeArm(side), ChibiBones.Arm(side),
                    new Vector3(x * (s.shoulderHalfW + s.upperArmLen), armY, 0f)));
                list.Add(new BonePose(ChibiBones.Hand(side), ChibiBones.ForeArm(side), hand));
                list.Add(new BonePose(ChibiBones.Thumb1(side), ChibiBones.Hand(side), hand + new Vector3(x * 0.015f, 0f, 0.03f)));
                list.Add(new BonePose(ChibiBones.HandEnd(side), ChibiBones.Hand(side), hand + new Vector3(x * s.handSize, 0f, 0f)));
            }
            foreach (var side in new[] { Side.Left, Side.Right })
            {
                float x = side.Sign() * s.hipHalfW;
                list.Add(new BonePose(ChibiBones.UpLeg(side), ChibiBones.Hips, new Vector3(x, s.hipsY - 0.02f, 0f)));
                list.Add(new BonePose(ChibiBones.Leg(side), ChibiBones.UpLeg(side), new Vector3(x, KneeY(s), 0.005f)));
                list.Add(new BonePose(ChibiBones.Foot(side), ChibiBones.Leg(side), new Vector3(x, AnkleY, 0f)));
                list.Add(new BonePose(ChibiBones.ToeBase(side), ChibiBones.Foot(side), new Vector3(x, 0.015f, 0.55f * s.footLen)));
                list.Add(new BonePose(ChibiBones.ToeEnd(side), ChibiBones.ToeBase(side), new Vector3(x, 0.015f, s.footLen)));
            }
            return list.ToArray();
        }

        /// <summary>Socket transforms (not skinned). Rotations are set on the Unity side (hand sockets only).</summary>
        public static BonePose[] Sockets(ChibiBodySpec s)
        {
            var bones = Bones(s);
            Vector3 P(string n) => Find(bones, n).Position;
            var rHand = P(ChibiBones.Hand(Side.Right));
            var lHand = P(ChibiBones.Hand(Side.Left));
            var spine2 = P(ChibiBones.Spine2);
            var head = P(ChibiBones.Head);
            return new[]
            {
                new BonePose(ChibiBones.SocketRightHand, ChibiBones.Hand(Side.Right), rHand + new Vector3(0.6f * s.handSize, 0f, 0f)),
                new BonePose(ChibiBones.SocketLeftHand, ChibiBones.Hand(Side.Left), lHand + new Vector3(-0.6f * s.handSize, 0f, 0f)),
                new BonePose(ChibiBones.SocketBack, ChibiBones.Spine2, spine2 + new Vector3(0f, 0f, -(s.torsoDepth * 0.5f + 0.02f))),
                new BonePose(ChibiBones.SocketShoulderL, ChibiBones.Spine2, spine2 + new Vector3(-s.shoulderHalfW, 0.03f, 0f)),
                new BonePose(ChibiBones.SocketShoulderR, ChibiBones.Spine2, spine2 + new Vector3(s.shoulderHalfW, 0.03f, 0f)),
                new BonePose(ChibiBones.SocketHead, ChibiBones.Head, head + new Vector3(0f, s.headR * 1.7f, 0f)),
                new BonePose(ChibiBones.SocketOverhead, ChibiBones.Head, head + new Vector3(0f, s.headR * 2.6f, 0f)),
                new BonePose(ChibiBones.SocketFamiliarOrbit, null, new Vector3(0f, s.hipsY + 0.3f, 0f)),
                new BonePose(ChibiBones.WeaponAnchorRight, ChibiBones.Hand(Side.Right), rHand + new Vector3(0.6f * s.handSize, 0f, 0f)),
                new BonePose(ChibiBones.WeaponAnchorLeft, ChibiBones.Hand(Side.Left), lHand + new Vector3(-0.6f * s.handSize, 0f, 0f)),
            };
        }

        public const float AnkleY = 0.05f;
        public static float KneeY(ChibiBodySpec s) => AnkleY + 0.48f * (s.hipsY - 0.07f);

        /// <summary>Chin sits this far below the neck joint so the head rests on the collar (chibi: no visible neck).</summary>
        public const float ChinDrop = 0.01f;

        /// <summary>Head ellipsoid: horizontal radius headR, vertical radius fills chin → totalH.</summary>
        public static float HeadRadiusY(ChibiBodySpec s) => (s.totalH - ChinY(s)) * 0.5f;
        public static float HeadCenterY(ChibiBodySpec s) => ChinY(s) + HeadRadiusY(s);
        public static float ChinY(ChibiBodySpec s) => s.neckY - ChinDrop;
        public static float EyeY(ChibiBodySpec s) => HeadCenterY(s) - EyeDrop * s.headR;

        public static BonePose Find(BonePose[] bones, string name)
        {
            for (int i = 0; i < bones.Length; i++)
                if (bones[i].Name == name) return bones[i];
            throw new KeyNotFoundException(name);
        }

        public static int IndexOf(BonePose[] bones, string name)
        {
            for (int i = 0; i < bones.Length; i++)
                if (bones[i].Name == name) return i;
            return -1;
        }
    }
}
