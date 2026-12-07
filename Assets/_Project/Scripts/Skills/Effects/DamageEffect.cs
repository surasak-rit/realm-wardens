using RealmWardens.Combat;
using RealmWardens.Core.Combat;
using UnityEngine;

namespace RealmWardens.Skills
{
    /// <summary>Damages the single target: caster Damage stat × multiplier. Then runs <c>onHit</c> on it.</summary>
    [CreateAssetMenu(menuName = "RealmWardens/Skills/Effects/Damage", fileName = "Fx_Damage")]
    public sealed class DamageEffect : SkillEffect
    {
        [SerializeField, Min(0f)] private float _multiplier = 1f;
        [SerializeField] private DamageFlags _flags = DamageFlags.Melee;
        [Tooltip("Applied to the target after the hit (status, pull…).")]
        [SerializeField] private SkillEffect[] _onHit = new SkillEffect[0];

        public override void Apply(in SkillContext ctx, ITargetable target, Vector3 point)
        {
            if (target == null) return;
            SkillHits.Hit(ctx, target, _multiplier, _flags);
            ApplyAll(_onHit, ctx, target, point);
        }

#if UNITY_EDITOR
        public void EditorInit(float multiplier, DamageFlags flags, params SkillEffect[] onHit)
        {
            _multiplier = multiplier;
            _flags = flags;
            _onHit = onHit ?? new SkillEffect[0];
        }
#endif
    }
}
