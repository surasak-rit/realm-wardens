using RealmWardens.Core.Character;
using UnityEngine;

namespace RealmWardens.Character
{
    /// <summary>
    /// Keyframes of each placeholder attack (<see cref="AttackMove"/>): wind-up pose, strike pose, optional
    /// recovery pose, and timing. Damage lands when the attack is cast, so wind-ups are short and the strike
    /// snaps in early. Ranged weapons also have a ready / aim pose held between shots. Structs only, no allocation.
    /// </summary>
    internal static class PlaceholderAttackMoves
    {
        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        // Ready / aim poses (ranged). Bow: side-on stance, bow arm at the target, draw arm pulled back.
        private static readonly RigPose s_bowReady = RigPose.Body(55f, 2f, 0f, 0f, 0f, 0f, V(-88f, 118f, 0f), V(-90f, -57f, 0f), 16f, -16f);
        private static readonly RigPose s_gunReady = RigPose.Body(12f, 3f, 0f, 0f, 0f, 0f, V(-90f, -10f, 0f), V(-84f, 22f, -4f), 10f, -10f);
        private static readonly RigPose s_staffReady = RigPose.Body(10f, 0f, 0f, 0f, 0f, 0f, V(-55f, -15f, 12f), V(-35f, 20f, -15f), 10f, -10f);

        public static bool ReadyPose(WeaponType weapon, out RigPose ready)
        {
            switch (weapon)
            {
                case WeaponType.Bow: ready = s_bowReady; return true;
                case WeaponType.Gun: ready = s_gunReady; return true;
                case WeaponType.Staff: ready = s_staffReady; return true;
                default: ready = default; return false;
            }
        }

        /// <summary>Timing + poses of one move. <paramref name="hasMid"/> = blend to <paramref name="mid"/> mid-recovery.</summary>
        public static AttackTimeline Describe(AttackMove move, out RigPose windUp, out RigPose strike, out RigPose mid, out bool hasMid)
        {
            mid = default;
            hasMid = false;
            switch (move)
            {
                case AttackMove.SwordForehand: // coil right, sword high → cut across to the left with a lunge
                    windUp = RigPose.Body(28f, -4f, 0f, 0f, 0.04f, 12f, V(-135f, 55f, 15f), V(-35f, 0f, -30f), 14f, -14f);
                    strike = RigPose.Body(-32f, 12f, 0.2f, 0f, 0.06f, -14f, V(-75f, -75f, 0f), V(-20f, 20f, -35f), 22f, -26f);
                    return new AttackTimeline(0.12f, 0.26f, 0.45f);

                case AttackMove.SwordBackhand: // sword across the body → sweep back out to the right
                    windUp = RigPose.Body(-30f, -3f, 0f, 0f, 0.04f, -12f, V(-120f, -80f, 0f), V(-30f, 0f, -35f), 14f, -14f);
                    strike = RigPose.Body(30f, 10f, 0.16f, 0f, 0.05f, 14f, V(-70f, 80f, 25f), V(-25f, -10f, -30f), 24f, -22f);
                    return new AttackTimeline(0.12f, 0.26f, 0.45f);

                case AttackMove.JabRight: // left fist guards the face, right fist shoots out with a shoulder turn
                    windUp = RigPose.Body(12f, 2f, 0f, 0f, 0.03f, 6f, V(-60f, 10f, 20f), V(-115f, 30f, -10f), 12f, -12f);
                    strike = RigPose.Body(-20f, 10f, 0.14f, 0f, 0.04f, -10f, V(-95f, -12f, 0f), V(-110f, 30f, -10f), 20f, -18f);
                    return new AttackTimeline(0.08f, 0.18f, 0.32f);

                case AttackMove.JabLeft:
                    windUp = RigPose.Body(-12f, 2f, 0f, 0f, 0.03f, -6f, V(-115f, -30f, 10f), V(-60f, -10f, -20f), 12f, -12f);
                    strike = RigPose.Body(20f, 10f, 0.14f, 0f, 0.04f, 10f, V(-110f, -30f, 10f), V(-95f, 12f, 0f), 20f, -18f);
                    return new AttackTimeline(0.08f, 0.18f, 0.32f);

                case AttackMove.Uppercut: // crouch and coil → spring up, fist overhead, feet leave the ground
                    windUp = RigPose.Body(25f, 14f, 0f, -0.03f, 0.14f, 10f, V(-25f, 20f, 25f), V(-110f, 30f, -10f), 18f, -20f);
                    strike = RigPose.Body(-15f, -12f, 0.08f, 0.2f, -0.1f, -8f, V(-175f, -10f, 5f), V(-60f, 0f, -30f), 10f, -10f);
                    return new AttackTimeline(0.16f, 0.3f, 0.55f);

                case AttackMove.MaceSlam: // hop with the mace behind the head → slam down, squash on landing
                    windUp = RigPose.Body(0f, -16f, 0f, 0.18f, -0.08f, 0f, V(-190f, -5f, 5f), V(-190f, 5f, -5f), 15f, -25f);
                    strike = RigPose.Body(0f, 24f, 0.22f, 0f, 0.16f, 0f, V(-55f, -12f, 0f), V(-55f, 12f, 0f), 24f, -26f);
                    return new AttackTimeline(0.2f, 0.32f, 0.58f);

                case AttackMove.WhipSweep: // arm thrown wide to the right → long sweep across the front
                    windUp = RigPose.Body(35f, -4f, 0f, 0f, 0.03f, 15f, V(-105f, 95f, 30f), V(-30f, 0f, -35f), 14f, -14f);
                    strike = RigPose.Body(-38f, 9f, 0.1f, 0f, 0.04f, -15f, V(-85f, -100f, 0f), V(-20f, 30f, -30f), 22f, -20f);
                    return new AttackTimeline(0.14f, 0.3f, 0.5f);

                case AttackMove.BowShot: // release: draw hand flies back; then reach to the string and re-draw
                    windUp = s_bowReady;
                    strike = RigPose.Body(50f, -3f, -0.04f, 0f, 0f, 0f, V(-80f, 140f, 22f), V(-94f, -55f, 0f), 16f, -16f);
                    mid = RigPose.Body(55f, 2f, 0f, 0f, 0f, 0f, V(-90f, -35f, 0f), V(-90f, -57f, 0f), 16f, -16f);
                    hasMid = true;
                    return new AttackTimeline(0f, 0.07f, 0.22f);

                case AttackMove.GunShot: // muzzle climb + push back (burst follow-ups add a recoil kick)
                    windUp = s_gunReady;
                    strike = RigPose.Body(12f, -4f, -0.06f, 0f, 0.03f, 0f, V(-112f, -10f, 0f), V(-104f, 22f, -4f), 10f, -10f);
                    return new AttackTimeline(0f, 0.05f, 0.14f);

                default: // StaffThrust: raise the staff, rise on the toes → thrust forward
                    windUp = RigPose.Body(18f, -8f, 0f, 0.05f, -0.05f, 8f, V(-160f, 0f, 12f), V(-120f, 15f, -12f), 12f, -12f);
                    strike = RigPose.Body(-8f, 14f, 0.18f, 0f, 0.05f, -6f, V(-85f, -12f, 0f), V(-80f, 22f, -5f), 22f, -22f);
                    return new AttackTimeline(0.1f, 0.22f, 0.42f);
            }
        }
    }
}
