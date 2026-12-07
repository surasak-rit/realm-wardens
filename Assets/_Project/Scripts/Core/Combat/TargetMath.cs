using System;
using System.Numerics;

namespace RealmWardens.Core.Combat
{
    /// <summary>
    /// Ground-plane (XZ) targeting math. Positions are (x, z). Pure, no allocation.
    /// </summary>
    public static class TargetMath
    {
        /// <summary>True when the target's edge (centre − radius) is within <paramref name="range"/>.</summary>
        public static bool InRange(Vector2 from, Vector2 to, float range, float targetRadius = 0f)
        {
            float reach = range + Math.Max(0f, targetRadius);
            return Vector2.DistanceSquared(from, to) <= reach * reach;
        }

        /// <summary>
        /// True when <paramref name="to"/> is inside the cone of total angle <paramref name="angleDegrees"/>
        /// around <paramref name="forward"/>. 360 (or more) = full circle. A target on top of the origin counts.
        /// </summary>
        public static bool InCone(Vector2 from, Vector2 forward, Vector2 to, float angleDegrees)
        {
            if (angleDegrees >= 360f) return true;
            var d = to - from;
            float lenSq = d.LengthSquared();
            float fwdSq = forward.LengthSquared();
            if (lenSq < 1e-6f || fwdSq < 1e-6f) return true;
            float cos = Vector2.Dot(d, forward) / (float)Math.Sqrt(lenSq * fwdSq);
            float half = angleDegrees * 0.5f * (float)(Math.PI / 180.0);
            return cos >= (float)Math.Cos(half) - 1e-5f;
        }

        /// <summary>
        /// Auto-target priority: lower category wins (units before structures before obstacles), then nearer.
        /// </summary>
        public static bool IsBetter(TargetCategory category, float distanceSq, TargetCategory bestCategory, float bestDistanceSq)
        {
            if (category != bestCategory) return category < bestCategory;
            return distanceSq < bestDistanceSq;
        }

        /// <summary>Point <paramref name="distance"/> from <paramref name="from"/> towards <paramref name="to"/> (pull/push).</summary>
        public static Vector2 MoveTowards(Vector2 from, Vector2 to, float distance)
        {
            var d = to - from;
            float len = d.Length();
            if (len < 1e-6f || distance >= len) return distance >= len ? to : from;
            return from + d / len * distance;
        }
    }
}
