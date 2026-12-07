using System;

namespace RealmWardens.Core.Combat
{
    /// <summary>
    /// Damage math (pure, no allocation). Order: stat damage × skill multiplier × passives → crit → armor.
    /// Armor reduces by percent: damage × K / (K + armor) — never reaches zero (decided 2026-12-07).
    /// </summary>
    public static class DamageCalculator
    {
        /// <summary>
        /// Outgoing hit before the target's armor.
        /// <paramref name="roll01"/> is a uniform 0..1 roll; crit when roll &lt; critChance.
        /// </summary>
        public static DamageInfo Outgoing(float damageStat, float multiplier, float critChance, float roll01,
            DamageFlags flags, Team team, object source, in CombatTuningValues tuning)
        {
            float amount = Math.Max(0f, damageStat) * Math.Max(0f, multiplier);
            if (roll01 < critChance)
            {
                amount *= tuning.critMultiplier;
                flags |= DamageFlags.Critical;
            }
            return new DamageInfo(amount, flags, team, source);
        }

        /// <summary>Damage left after armor. Negative armor counts as 0. At least the minimum when amount &gt; 0.</summary>
        public static float Mitigate(float amount, float armor, in CombatTuningValues tuning)
        {
            if (amount <= 0f) return 0f;
            float k = tuning.armorConstant > 0f ? tuning.armorConstant : 100f;
            float a = armor > 0f ? armor : 0f;
            float result = amount * k / (k + a);
            return result < tuning.minimumDamage ? tuning.minimumDamage : result;
        }

        /// <summary>HP healed from lifesteal: a fraction of the damage actually dealt.</summary>
        public static float Lifesteal(float dealt, float fraction) => dealt > 0f && fraction > 0f ? dealt * fraction : 0f;
    }
}
