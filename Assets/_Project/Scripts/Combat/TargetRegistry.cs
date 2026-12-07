using System;
using System.Collections.Generic;
using RealmWardens.Core.Combat;
using UnityEngine;

namespace RealmWardens.Combat
{
    /// <summary>
    /// Every living target in the scene. Targeting loops this list instead of physics queries or Find calls,
    /// so no layers are needed and nothing allocates. Targets add/remove themselves on enable/disable/death.
    /// </summary>
    public static class TargetRegistry
    {
        private static readonly List<ITargetable> s_targets = new List<ITargetable>(128);

        public static int Count => s_targets.Count;
        public static ITargetable Get(int index) => s_targets[index];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => s_targets.Clear();

        public static void Register(ITargetable t)
        {
            if (t != null && !s_targets.Contains(t)) s_targets.Add(t);
        }

        public static void Unregister(ITargetable t)
        {
            if (t == null) return;
            int i = s_targets.IndexOf(t);
            if (i < 0) return;
            int last = s_targets.Count - 1;
            s_targets[i] = s_targets[last]; // order does not matter
            s_targets.RemoveAt(last);
        }

        /// <summary>
        /// Best hostile target within <paramref name="range"/> (measured to its edge): units first, then
        /// buildings, then obstacles; nearest within a category (GDD 3.2 auto-attack). Null if none.
        /// </summary>
        public static ITargetable FindBest(Team attacker, Vector3 from, float range) => FindBest(attacker, from, range, null);

        /// <summary>
        /// As above, but skips targets <paramref name="accept"/> rejects (line of sight for ranged attacks).
        /// The filter only runs for a target that would beat the current best, so costly checks stay few.
        /// Pass a cached delegate: no allocation.
        /// </summary>
        public static ITargetable FindBest(Team attacker, Vector3 from, float range, Func<ITargetable, bool> accept)
        {
            ITargetable best = null;
            var bestCat = TargetCategory.Obstacle;
            float bestDistSq = float.MaxValue;
            for (int i = 0; i < s_targets.Count; i++)
            {
                var t = s_targets[i];
                if (!t.IsAlive || !TeamRules.IsHostile(attacker, t.Team)) continue;
                var p = t.Position;
                float dx = p.x - from.x, dz = p.z - from.z;
                float distSq = dx * dx + dz * dz;
                float reach = range + t.Radius;
                if (distSq > reach * reach) continue;
                if (best == null || TargetMath.IsBetter(t.Category, distSq, bestCat, bestDistSq))
                {
                    if (accept != null && !accept(t)) continue;
                    best = t;
                    bestCat = t.Category;
                    bestDistSq = distSq;
                }
            }
            return best;
        }

        /// <summary>Nearest hostile of any category within range (enemy AI aggro). Null if none.</summary>
        public static ITargetable FindNearest(Team attacker, Vector3 from, float range)
        {
            ITargetable best = null;
            float bestDistSq = range * range;
            for (int i = 0; i < s_targets.Count; i++)
            {
                var t = s_targets[i];
                if (!t.IsAlive || !TeamRules.IsHostile(attacker, t.Team)) continue;
                var p = t.Position;
                float dx = p.x - from.x, dz = p.z - from.z;
                float distSq = dx * dx + dz * dz;
                if (distSq <= bestDistSq)
                {
                    best = t;
                    bestDistSq = distSq;
                }
            }
            return best;
        }

        /// <summary>
        /// Fills <paramref name="results"/> (cleared first) with hostiles inside a circle, or a cone when
        /// <paramref name="angleDegrees"/> &lt; 360. Caller owns and reuses the list.
        /// </summary>
        public static void FindInArea(Team attacker, Vector3 center, float radius, Vector3 forward, float angleDegrees,
            List<ITargetable> results)
        {
            results.Clear();
            var c = new System.Numerics.Vector2(center.x, center.z);
            var f = new System.Numerics.Vector2(forward.x, forward.z);
            for (int i = 0; i < s_targets.Count; i++)
            {
                var t = s_targets[i];
                if (!t.IsAlive || !TeamRules.IsHostile(attacker, t.Team)) continue;
                var p = new System.Numerics.Vector2(t.Position.x, t.Position.z);
                if (!TargetMath.InRange(c, p, radius, t.Radius)) continue;
                if (!TargetMath.InCone(c, f, p, angleDegrees)) continue;
                results.Add(t);
            }
        }
    }
}
