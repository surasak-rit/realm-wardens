using RealmWardens.Combat;
using UnityEngine;

namespace RealmWardens.Skills
{
    /// <summary>Heals the caster: a fraction of its max HP plus a flat amount.</summary>
    [CreateAssetMenu(menuName = "RealmWardens/Skills/Effects/Heal", fileName = "Fx_Heal")]
    public sealed class HealEffect : SkillEffect
    {
        [SerializeField, Min(0f)] private float _maxHealthFraction = 0.1f;
        [SerializeField, Min(0f)] private float _flat;

        public override void Apply(in SkillContext ctx, ITargetable target, Vector3 point)
        {
            if (!ctx.CasterAlive || ctx.Caster.Health == null) return;
            var hp = ctx.Caster.Health;
            hp.Heal(hp.Max * _maxHealthFraction + _flat);
        }

#if UNITY_EDITOR
        public void EditorInit(float maxHealthFraction, float flat)
        {
            _maxHealthFraction = maxHealthFraction;
            _flat = flat;
        }
#endif
    }
}
