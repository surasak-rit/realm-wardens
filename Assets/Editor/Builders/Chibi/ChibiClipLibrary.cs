using RealmWardens.Core.Chibi;
using UnityEngine;

namespace RealmWardens.EditorTools
{
    /// <summary>
    /// Placeholder chibi motions (CharacterArt-Chibi 7, MVP C1): short, readable, exaggerated. Real hand-keyed
    /// clips replace them later through the class Override Controllers — nothing in code depends on these.
    /// </summary>
    public static class ChibiClipLibrary
    {
        public const string Idle = "Chibi_Idle";
        public const string Run = "Chibi_Run";
        public const string Hit = "Chibi_Hit";
        public const string Death = "Chibi_Death";
        public const string Victory = "Chibi_Victory";
        public const string Attack = "Chibi_Attack";

        private const float ArmDown = 68f;

        private static readonly string RArm = ChibiBones.Arm(Side.Right), LArm = ChibiBones.Arm(Side.Left);
        private static readonly string RFore = ChibiBones.ForeArm(Side.Right), LFore = ChibiBones.ForeArm(Side.Left);
        private static readonly string RUp = ChibiBones.UpLeg(Side.Right), LUp = ChibiBones.UpLeg(Side.Left);
        private static readonly string RLeg = ChibiBones.Leg(Side.Right), LLeg = ChibiBones.Leg(Side.Left);

        /// <summary>Relaxed stance every clip starts from.</summary>
        public static ChibiPoseKey Rest(float t) => new ChibiPoseKey(t)
            .Set(RArm, 0f, 0f, -ArmDown).Set(LArm, 0f, 0f, ArmDown)
            .Set(RFore, 0f, -12f, 0f).Set(LFore, 0f, 12f, 0f);

        public static ChibiPoseKey[] IdleKeys()
        {
            var a = Rest(0f);
            var b = new ChibiPoseKey(1f)
                .Set(RArm, 0f, 0f, -ArmDown + 4f).Set(LArm, 0f, 0f, ArmDown - 4f)
                .Set(RFore, 0f, -16f, 0f).Set(LFore, 0f, 16f, 0f)
                .Set(ChibiBones.Spine1, -2f, 0f, 0f).Set(ChibiBones.Head, -2f, 0f, 1.5f)
                .Hips(new Vector3(0f, 0.005f, 0f));
            return new[] { a, b, a.CopyAt(2f) };
        }

        public static ChibiPoseKey[] RunKeys()
        {
            ChibiPoseKey Contact(float t, float s) => new ChibiPoseKey(t) // s = +1: right leg forward
                .Set(RUp, s > 0 ? -35f : 30f, 0f, 0f).Set(RLeg, s > 0 ? 15f : 50f, 0f, 0f)
                .Set(LUp, s > 0 ? 30f : -35f, 0f, 0f).Set(LLeg, s > 0 ? 50f : 15f, 0f, 0f)
                .Set(RArm, 35f * s, 0f, -ArmDown + 8f).Set(LArm, -35f * s, 0f, ArmDown - 8f)
                .Set(RFore, 0f, -55f, 0f).Set(LFore, 0f, 55f, 0f)
                .Set(ChibiBones.Spine, 10f, 6f * s, 0f).Set(ChibiBones.Head, -6f, -6f * s, 0f)
                .Hips(new Vector3(0f, -0.01f, 0f));
            ChibiPoseKey Pass(float t, float s) => new ChibiPoseKey(t) // s = +1: left leg lifted
                .Set(RUp, s > 0 ? 0f : -10f, 0f, 0f).Set(RLeg, s > 0 ? 10f : 80f, 0f, 0f)
                .Set(LUp, s > 0 ? -10f : 0f, 0f, 0f).Set(LLeg, s > 0 ? 80f : 10f, 0f, 0f)
                .Set(RArm, 0f, 0f, -ArmDown + 8f).Set(LArm, 0f, 0f, ArmDown - 8f)
                .Set(RFore, 0f, -55f, 0f).Set(LFore, 0f, 55f, 0f)
                .Set(ChibiBones.Spine, 10f, 0f, 0f).Set(ChibiBones.Head, -6f, 0f, 0f)
                .Hips(new Vector3(0f, 0.02f, 0f));
            return new[] { Contact(0f, 1f), Pass(0.125f, 1f), Contact(0.25f, -1f), Pass(0.375f, -1f), Contact(0.5f, 1f) };
        }

        public static ChibiPoseKey[] HitKeys()
        {
            var flinch = new ChibiPoseKey(0.08f)
                .Set(RArm, 20f, 0f, -50f).Set(LArm, 20f, 0f, 50f)
                .Set(RFore, 0f, -30f, 0f).Set(LFore, 0f, 30f, 0f)
                .Set(ChibiBones.Spine, -10f, 0f, 0f).Set(ChibiBones.Spine2, -6f, 0f, 0f).Set(ChibiBones.Head, -12f, 0f, 4f)
                .Hips(new Vector3(0f, -0.01f, -0.02f));
            return new[] { Rest(0f), flinch, Rest(0.35f) };
        }

        public static ChibiPoseKey[] DeathKeys(ChibiBodySpec spec)
        {
            var stagger = new ChibiPoseKey(0.2f)
                .Set(RArm, 25f, 0f, -45f).Set(LArm, 25f, 0f, 45f)
                .Set(ChibiBones.Spine, -15f, 0f, 0f).Set(ChibiBones.Head, -15f, 0f, 0f)
                .Set(RLeg, 25f, 0f, 0f).Set(LLeg, 25f, 0f, 0f)
                .Hips(new Vector3(0f, -0.04f, -0.03f), new Vector3(-15f, 0f, 0f));
            float lie = -(spec.hipsY - spec.torsoDepth * 0.6f);
            var down = new ChibiPoseKey(0.7f)
                .Set(RArm, 0f, 0f, -25f).Set(LArm, 0f, 0f, 25f)
                .Set(RUp, -8f, 0f, 0f).Set(LUp, -4f, 0f, 0f).Set(RLeg, 10f, 0f, 0f)
                .Set(ChibiBones.Head, 8f, 0f, 10f)
                .Hips(new Vector3(0f, lie, -0.12f), new Vector3(-78f, 0f, 0f)); // tilted so the big head rests on the ground
            return new[] { Rest(0f), stagger, down, down.CopyAt(1f) };
        }

        public static ChibiPoseKey[] VictoryKeys()
        {
            ChibiPoseKey Up(float t, float hop) => new ChibiPoseKey(t)
                .Set(RArm, -10f, 0f, 62f).Set(LArm, -10f, 0f, -62f)
                .Set(RFore, 0f, -25f, 0f).Set(LFore, 0f, 25f, 0f)
                .Set(ChibiBones.Spine1, -6f, 0f, 0f).Set(ChibiBones.Head, -10f, 0f, 0f)
                .Set(RLeg, hop > 0 ? 30f : 0f, 0f, 0f).Set(LLeg, hop > 0 ? 30f : 0f, 0f, 0f)
                .Hips(new Vector3(0f, hop, 0f));
            return new[] { Rest(0f), Up(0.3f, 0.08f), Up(0.55f, 0f), Up(1.2f, 0f) };
        }

        /// <summary>Generic overhead swing on the upper-body layer (per-weapon attacks come in Phase C3).</summary>
        public static ChibiPoseKey[] AttackKeys()
        {
            var windup = Rest(0.15f)
                .Set(RArm, -20f, 0f, 75f).Set(RFore, 0f, -60f, 0f)
                .Set(ChibiBones.Spine1, -4f, 20f, 0f).Set(ChibiBones.Head, 0f, -12f, 0f);
            var strike = Rest(0.28f)
                .Set(RArm, -60f, 0f, -40f).Set(RFore, 0f, -10f, 0f)
                .Set(LArm, -20f, 0f, 55f)
                .Set(ChibiBones.Spine1, 10f, -25f, 0f).Set(ChibiBones.Head, 0f, 15f, 0f);
            return new[] { Rest(0f), windup, strike, strike.CopyAt(0.36f), Rest(0.55f) };
        }
    }
}
