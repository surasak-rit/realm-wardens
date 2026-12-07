using RealmWardens.Combat;
using RealmWardens.Core.Combat;
using UnityEngine;

namespace RealmWardens.Skills
{
    /// <summary>Pulls the target towards the caster (negative distance) or pushes it away (positive). Units only.</summary>
    [CreateAssetMenu(menuName = "RealmWardens/Skills/Effects/Displace", fileName = "Fx_Displace")]
    public sealed class DisplaceEffect : SkillEffect
    {
        [Tooltip("Metres. Negative = pull towards the caster, positive = knock back.")]
        [SerializeField] private float _distance = -1.5f;
        [Tooltip("Pulls stop this far from the caster.")]
        [SerializeField, Min(0f)] private float _minGap = 1f;

        public override bool NeedsLivingTarget => true;

        public override void Apply(in SkillContext ctx, ITargetable target, Vector3 point)
        {
            if (target == null || !target.IsAlive || target.Health == null) return;
            if (!TeamRules.IsHostile(ctx.Team, target.Team)) return;

            Vector3 from = ctx.CasterPosition;
            Vector3 away = target.Position - from;
            away.y = 0f;
            float dist = away.magnitude;
            if (dist < 1e-3f) return;
            Vector3 dir = away / dist;

            float move = _distance;
            if (move < 0f) move = -Mathf.Min(-move, Mathf.Max(0f, dist - _minGap - target.Radius));
            if (Mathf.Abs(move) < 1e-3f) return;
            target.Health.Displace(dir * move);
        }

#if UNITY_EDITOR
        public void EditorInit(float distance, float minGap)
        {
            _distance = distance;
            _minGap = minGap;
        }
#endif
    }
}
