using RealmWardens.Combat;
using RealmWardens.Core.Combat;
using RealmWardens.Core.Services;

namespace RealmWardens.Skills
{
    /// <summary>The single path every skill hit goes through: stats × multipliers × race passive → crit → target armor.</summary>
    public static class SkillHits
    {
        public static DamageResult Hit(in SkillContext ctx, ITargetable target, float multiplier, DamageFlags flags)
        {
            if (target == null || !target.IsAlive || target.Health == null) return DamageResult.None;
            if (!TeamRules.IsHostile(ctx.Team, target.Team)) return DamageResult.None;

            var tuning = ServiceLocator.Global.TryGet<CombatTuning>(out var t) && t != null ? t.Values : CombatTuningValues.Default;
            float passive = RacePassiveRules.OutgoingDamageMultiplier(flags, ctx.Stats.Passive, ctx.Stats.PassiveValue);
            var info = DamageCalculator.Outgoing(ctx.Stats.Damage, multiplier * ctx.DamageMultiplier * passive,
                ctx.Stats.CritChance, CombatRandom.Value01(), flags, ctx.Team, ctx.Caster, tuning);

            var result = target.Health.TakeDamage(info);
            if (result.Dealt > 0f && ctx.CasterAlive) ctx.Caster.OnDamageDealt(info, result);
            return result;
        }
    }
}
