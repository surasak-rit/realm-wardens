using System.Collections.Generic;
using RealmWardens.Combat;
using RealmWardens.Core.Combat;
using UnityEngine;

namespace RealmWardens.Skills
{
    /// <summary>
    /// Damages every hostile in a circle or a cone (Swordsman cleave, Crusher slam, Mage bolt blast, Lasher sweep).
    /// Always flagged Area so area passives apply (Dwarf, GDD 3.1).
    /// </summary>
    [CreateAssetMenu(menuName = "RealmWardens/Skills/Effects/Area Damage", fileName = "Fx_AreaDamage")]
    public sealed class AreaDamageEffect : SkillEffect
    {
        public enum Center
        {
            /// <summary>Around the caster, facing its forward (cleaves, sweeps).</summary>
            Caster = 0,
            /// <summary>Around the impact point (explosions, slams on the target).</summary>
            Point = 1,
        }

        [SerializeField] private Center _center = Center.Caster;
        [Tooltip("Metres. 0 = the caster's AttackRange stat.")]
        [SerializeField, Min(0f)] private float _radius;
        [Tooltip("Total cone angle in degrees. 360 = full circle.")]
        [SerializeField, Range(10f, 360f)] private float _angle = 360f;
        [SerializeField, Min(0f)] private float _multiplier = 1f;
        [SerializeField] private DamageFlags _flags = DamageFlags.Melee;
        [Tooltip("0 = no limit. Nearest-first is not guaranteed; keep small numbers for sweeps.")]
        [SerializeField, Min(0)] private int _maxTargets;
        [SerializeField] private SkillEffect[] _onHit = new SkillEffect[0];

        // Scratch lists, one per nesting level (an onHit effect may itself be an area effect).
        private static readonly List<ITargetable>[] s_lists =
            { new List<ITargetable>(32), new List<ITargetable>(32), new List<ITargetable>(32), new List<ITargetable>(32) };
        private static int s_depth;

        public override void Apply(in SkillContext ctx, ITargetable target, Vector3 point)
        {
            float radius = _radius > 0f ? _radius : ctx.Stats.AttackRange;
            Vector3 center = _center == Center.Caster ? ctx.CasterPosition : point;
            float angle = _center == Center.Caster ? _angle : 360f;

            if (s_depth >= s_lists.Length) return; // runaway nesting guard
            var hits = s_lists[s_depth++];
            TargetRegistry.FindInArea(ctx.Team, center, radius, ctx.Forward, angle, hits);
            int count = _maxTargets > 0 ? Mathf.Min(_maxTargets, hits.Count) : hits.Count;
            // Hits can kill targets: that edits the registry, not this list.
            for (int i = 0; i < count; i++)
            {
                var t = hits[i];
                SkillHits.Hit(ctx, t, _multiplier, _flags | DamageFlags.Area);
                ApplyAll(_onHit, ctx, t, t.Position);
            }
            hits.Clear();
            s_depth--;
        }

#if UNITY_EDITOR
        public void EditorInit(Center center, float radius, float angle, float multiplier, DamageFlags flags, int maxTargets,
            params SkillEffect[] onHit)
        {
            _center = center;
            _radius = radius;
            _angle = angle;
            _multiplier = multiplier;
            _flags = flags;
            _maxTargets = maxTargets;
            _onHit = onHit ?? new SkillEffect[0];
        }
#endif
    }
}
