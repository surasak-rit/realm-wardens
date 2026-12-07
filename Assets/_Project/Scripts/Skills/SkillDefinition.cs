using RealmWardens.Combat;
using UnityEngine;

namespace RealmWardens.Skills
{
    /// <summary>
    /// A skill or basic attack (GDD 3.2): targeting + a list of <see cref="SkillEffect"/>.
    /// Saves refer to skills by <see cref="Id"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "RealmWardens/Skills/Skill", fileName = "Skill_")]
    public sealed class SkillDefinition : ScriptableObject
    {
        [Tooltip("Stable id stored in save files. Never change after release.")]
        [SerializeField] private string _id = "";
        [SerializeField] private string _displayName = "";
        [SerializeField, TextArea(2, 4)] private string _description = "";
        [SerializeField] private SkillTargeting _targeting = SkillTargeting.Target;
        [Tooltip("Metres. 0 = use the caster's AttackRange stat (basic attacks).")]
        [SerializeField, Min(0f)] private float _range;
        [Tooltip("Seconds. Active skills only (Phase 4); basic attacks follow attack speed.")]
        [SerializeField, Min(0f)] private float _cooldown;
        [SerializeField] private SkillEffect[] _effects = new SkillEffect[0];

        public string Id => _id;
        public string DisplayName => _displayName;
        public string Description => _description;
        public SkillTargeting Targeting => _targeting;
        public float Range => _range;
        public float Cooldown => _cooldown;
        public SkillEffect[] Effects => _effects;

        /// <summary>
        /// True for ranged skills (they fire a <see cref="ProjectileEffect"/>): they need a clear line of sight
        /// to their target and cannot shoot through walls / buildings. Melee skills do not.
        /// </summary>
        public bool NeedsLineOfSight
        {
            get
            {
                for (int i = 0; i < _effects.Length; i++)
                    if (_effects[i] is ProjectileEffect) return true;
                return false;
            }
        }

        /// <summary>Range for a caster with the given AttackRange stat.</summary>
        public float RangeFor(float attackRange) => _range > 0f ? _range : attackRange;

        public void Cast(in SkillContext ctx)
        {
            var target = ctx.Target;
            Vector3 point = target != null ? target.Position
                : _targeting == SkillTargeting.Self ? ctx.CasterPosition
                : ctx.CasterPosition + ctx.Forward * RangeFor(ctx.Stats.AttackRange);
            for (int i = 0; i < _effects.Length; i++)
                if (_effects[i] != null) _effects[i].Apply(ctx, target, point);
        }

        public void Prewarm(PrefabPools pools, int count)
        {
            if (pools == null) return;
            for (int i = 0; i < _effects.Length; i++)
                if (_effects[i] != null) _effects[i].Prewarm(pools, count);
        }

#if UNITY_EDITOR
        public void EditorInit(string id, string displayName, string description, SkillTargeting targeting, float range,
            float cooldown, SkillEffect[] effects)
        {
            _id = id;
            _displayName = displayName;
            _description = description;
            _targeting = targeting;
            _range = range;
            _cooldown = cooldown;
            _effects = effects ?? new SkillEffect[0];
        }
#endif
    }
}
