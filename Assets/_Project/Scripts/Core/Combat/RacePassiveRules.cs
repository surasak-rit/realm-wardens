using RealmWardens.Core.Character;

namespace RealmWardens.Core.Combat
{
    /// <summary>
    /// What each race passive (GDD 3.1, <see cref="PassiveKind"/>) does in combat. Pure, tested.
    /// Elf range bonus counts for every non-melee class (Mid + Long), decided 2026-12-07.
    /// </summary>
    public static class RacePassiveRules
    {
        public static float AttackRange(float baseRange, CombatRange classRange, PassiveKind kind, float value) =>
            kind == PassiveKind.RangedRangeBonus && classRange != CombatRange.Melee ? baseRange * (1f + value) : baseRange;

        /// <summary>Multiplier for damage the passive owner deals. Dwarf: area/explosion hits only.</summary>
        public static float OutgoingDamageMultiplier(DamageFlags flags, PassiveKind kind, float value) =>
            kind == PassiveKind.AreaDamageBonus && (flags & DamageFlags.Area) != 0 ? 1f + value : 1f;

        /// <summary>HP restored when the owner destroys any target (unit, building or obstacle). Orc.</summary>
        public static float HealOnKill(float maxHealth, PassiveKind kind, float value) =>
            kind == PassiveKind.HealOnKill && value > 0f ? maxHealth * value : 0f;

        /// <summary>EXP/Gold multiplier (Human). Used once EXP and Gold exist (Phase 4).</summary>
        public static float RewardMultiplier(PassiveKind kind, float value) =>
            kind == PassiveKind.ExpAndGoldBonus ? 1f + value : 1f;
    }
}
