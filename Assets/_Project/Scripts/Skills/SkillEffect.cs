using RealmWardens.Combat;
using UnityEngine;

namespace RealmWardens.Skills
{
    /// <summary>
    /// One building block of a skill (GDD 3.2: Damage, AreaDamage, Projectile, Status, Heal, Displace…).
    /// Skills are made by listing effects in a <see cref="SkillDefinition"/>; new skills should not need new code.
    /// Effects are stateless assets (usually sub-assets of the skill): all per-cast data comes in the context.
    /// </summary>
    public abstract class SkillEffect : ScriptableObject
    {
        /// <param name="target">The target this effect acts on (may be null for area / ground effects).</param>
        /// <param name="point">Where the effect lands (target position or impact point).</param>
        public abstract void Apply(in SkillContext ctx, ITargetable target, Vector3 point);

        /// <summary>Create pooled objects this effect spawns (projectiles) while loading.</summary>
        public virtual void Prewarm(PrefabPools pools, int count) { }

        /// <summary>Applies child effects to one target (status, pull…). Skips dead targets.</summary>
        protected static void ApplyAll(SkillEffect[] effects, in SkillContext ctx, ITargetable target, Vector3 point)
        {
            if (effects == null) return;
            for (int i = 0; i < effects.Length; i++)
            {
                var e = effects[i];
                if (e == null) continue;
                if (target != null && !target.IsAlive && e.NeedsLivingTarget) continue;
                e.Apply(ctx, target, point);
            }
        }

        /// <summary>True for effects that make no sense on a dead target (status, pull).</summary>
        public virtual bool NeedsLivingTarget => false;
    }
}
