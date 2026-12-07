using RealmWardens.Combat;
using RealmWardens.Core.Combat;
using UnityEngine;

namespace RealmWardens.Skills
{
    /// <summary>Puts a status on the target: slow, stun, burn, poison (GDD 3.2).</summary>
    [CreateAssetMenu(menuName = "RealmWardens/Skills/Effects/Apply Status", fileName = "Fx_Status")]
    public sealed class ApplyStatusEffect : SkillEffect
    {
        [SerializeField] private StatusKind _kind = StatusKind.Slow;
        [SerializeField, Min(0f)] private float _duration = 1.5f;
        [Tooltip("Slow: fraction (0.4 = 40% slower). Burn/Poison: damage per second (× caster Damage if scaled). Stun: unused.")]
        [SerializeField, Min(0f)] private float _magnitude = 0.4f;
        [Tooltip("Burn/Poison: magnitude is a fraction of the caster's Damage stat.")]
        [SerializeField] private bool _scaleWithDamage;

        public override bool NeedsLivingTarget => true;

        public override void Apply(in SkillContext ctx, ITargetable target, Vector3 point)
        {
            if (target == null || !target.IsAlive || target.Health == null) return;
            if (!TeamRules.IsHostile(ctx.Team, target.Team)) return;
            float magnitude = _scaleWithDamage ? _magnitude * ctx.Stats.Damage : _magnitude;
            var source = new DamageInfo(0f, DamageFlags.Status, ctx.Team, ctx.Caster);
            target.Health.ApplyStatus(_kind, _duration, magnitude, source);
        }

#if UNITY_EDITOR
        public void EditorInit(StatusKind kind, float duration, float magnitude, bool scaleWithDamage)
        {
            _kind = kind;
            _duration = duration;
            _magnitude = magnitude;
            _scaleWithDamage = scaleWithDamage;
        }
#endif
    }
}
