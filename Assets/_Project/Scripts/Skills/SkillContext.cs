using RealmWardens.Combat;
using RealmWardens.Core.Combat;
using UnityEngine;

namespace RealmWardens.Skills
{
    /// <summary>
    /// Everything an effect needs, copied at cast time (projectiles in flight keep the caster's stats from
    /// the moment they were fired). Readonly struct: passing it never allocates.
    /// </summary>
    public readonly struct SkillContext
    {
        public readonly ICombatant Caster;
        public readonly Team Team;
        public readonly CombatantStats Stats;
        /// <summary>Extra multiplier from the attack rhythm (combo finisher).</summary>
        public readonly float DamageMultiplier;
        public readonly Vector3 Origin;
        /// <summary>Flat (y = 0), normalised facing.</summary>
        public readonly Vector3 Forward;
        public readonly ITargetable Target;

        public SkillContext(ICombatant caster, in CombatantStats stats, float damageMultiplier, Vector3 origin, Vector3 forward,
            ITargetable target)
        {
            Caster = caster;
            Team = caster != null ? caster.Team : Team.Neutral;
            Stats = stats;
            DamageMultiplier = damageMultiplier;
            Origin = origin;
            forward.y = 0f;
            Forward = forward.sqrMagnitude > 1e-6f ? forward.normalized : Vector3.forward;
            Target = target;
        }

        /// <summary>The caster as a Unity object, or null if it was destroyed meanwhile.</summary>
        public bool CasterAlive => Caster is Object o && o != null;

        public Vector3 CasterPosition => CasterAlive ? Caster.Transform.position : Origin;
    }
}
