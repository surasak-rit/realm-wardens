using RealmWardens.Core.Combat;
using UnityEngine;

namespace RealmWardens.Combat
{
    /// <summary>
    /// Physics checks that keep ranged shots from passing through obstacles (walls, trees, palisades,
    /// buildings) for both the player and enemies. Rules live in <see cref="LineOfSightRules"/>.
    /// Uses one shared hit buffer: no allocation. Main thread only.
    /// </summary>
    public static class LineOfSight
    {
        private const int MaxHits = 16;
        private static readonly RaycastHit[] s_hits = new RaycastHit[MaxHits];

        /// <summary>
        /// True when nothing blocks the line from <paramref name="from"/> to the target's aim point.
        /// <paramref name="shooter"/> = the shooter's own HP (its colliders are ignored); may be null.
        /// </summary>
        public static bool IsClear(Vector3 from, ITargetable target, HealthComponent shooter, Team shooterTeam)
        {
            if (target == null) return false;
            return !FindFirst(from, target.AimPoint, shooter, target.Health, shooterTeam, out _, out _, out _);
        }

        /// <summary>
        /// The nearest collider between <paramref name="from"/> and <paramref name="to"/> that stops a shot.
        /// <paramref name="kind"/> is <see cref="SightHit.Impact"/> when it is a living hostile building /
        /// obstacle (<paramref name="hitHealth"/> set), otherwise <see cref="SightHit.Block"/>.
        /// </summary>
        public static bool FindFirst(Vector3 from, Vector3 to, HealthComponent shooter, HealthComponent target, Team shooterTeam,
            out Vector3 point, out HealthComponent hitHealth, out SightHit kind)
        {
            point = to;
            hitHealth = null;
            kind = SightHit.Ignore;

            Vector3 delta = to - from;
            float length = delta.magnitude;
            if (length < 1e-4f) return false;

            int count = Physics.RaycastNonAlloc(from, delta / length, s_hits, length, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                var hit = s_hits[i];
                if (hit.distance >= best) continue;
                var health = hit.collider.GetComponentInParent<HealthComponent>();
                bool hasHealth = health != null;
                var result = LineOfSightRules.Classify(
                    hasHealth,
                    hasHealth && health == shooter,
                    hasHealth && health == target,
                    hasHealth && health.IsAlive,
                    hasHealth ? health.Category : TargetCategory.Obstacle,
                    hasHealth && TeamRules.IsHostile(shooterTeam, health.Team));
                if (!LineOfSightRules.BlocksSight(result)) continue;

                best = hit.distance;
                // A ray that starts inside a collider reports distance 0 and no point: use the start.
                point = hit.distance > 0f ? hit.point : from;
                kind = result;
                hitHealth = result == SightHit.Impact ? health : null;
            }
            return kind != SightHit.Ignore;
        }
    }
}
