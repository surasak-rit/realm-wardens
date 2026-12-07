using UnityEngine;

namespace RealmWardens.Character
{
    /// <summary>
    /// Offsets from the placeholder rig's rest pose for one keyframe of an attack (whole body, not just arms).
    /// Rig conventions: arm −X raises it forward (−90 level, −170 overhead), arm +Y swings it to the right,
    /// right arm +Z / left arm −Z open outward; leg +X swings back; body +pitch leans forward, +yaw turns right.
    /// </summary>
    internal struct RigPose
    {
        /// <summary>Whole-body turn / lean / tilt in degrees.</summary>
        public float Yaw, Pitch, Roll;
        /// <summary>Metres forward (step into the hit) and up (hop).</summary>
        public float Lunge, Lift;
        /// <summary>Fraction shorter (+) or taller (−).</summary>
        public float Squash;
        public float TorsoYaw;
        /// <summary>Arm rotations (Euler, absolute — they replace the locomotion arm swing).</summary>
        public Vector3 ArmR, ArmL;
        /// <summary>Stance: leg swing in degrees (+ = back).</summary>
        public float LegR, LegL;

        public static RigPose Lerp(in RigPose a, in RigPose b, float t) => new RigPose
        {
            Yaw = a.Yaw + (b.Yaw - a.Yaw) * t,
            Pitch = a.Pitch + (b.Pitch - a.Pitch) * t,
            Roll = a.Roll + (b.Roll - a.Roll) * t,
            Lunge = a.Lunge + (b.Lunge - a.Lunge) * t,
            Lift = a.Lift + (b.Lift - a.Lift) * t,
            Squash = a.Squash + (b.Squash - a.Squash) * t,
            TorsoYaw = a.TorsoYaw + (b.TorsoYaw - a.TorsoYaw) * t,
            ArmR = a.ArmR + (b.ArmR - a.ArmR) * t,
            ArmL = a.ArmL + (b.ArmL - a.ArmL) * t,
            LegR = a.LegR + (b.LegR - a.LegR) * t,
            LegL = a.LegL + (b.LegL - a.LegL) * t,
        };

        public static RigPose Body(float yaw, float pitch, float lunge, float lift, float squash, float torsoYaw,
            Vector3 armR, Vector3 armL, float legR, float legL) => new RigPose
        {
            Yaw = yaw, Pitch = pitch, Lunge = lunge, Lift = lift, Squash = squash, TorsoYaw = torsoYaw,
            ArmR = armR, ArmL = armL, LegR = legR, LegL = legL,
        };
    }
}
