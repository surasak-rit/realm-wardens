using System.Collections.Generic;

namespace RealmWardens.Core.Stats
{
    /// <summary>
    /// Final stats (GDD 3.3): race base × class multiplier + class flat, then modifiers from
    /// level / skill tree / gear / passives:
    /// <code>value = (base × classMul + classFlat + ΣFlat) × (1 + ΣPercent) × ΠMultiply</code>
    /// Results are clamped: nothing below 0, crit chance at most 1. No allocation.
    /// </summary>
    public static class StatCalculator
    {
        public static StatBlock Compute(in StatBlock raceBase, in StatBlock classMultiplier, in StatBlock classFlat,
            IReadOnlyList<StatModifier> modifiers = null)
        {
            var flat = default(StatBlock);
            var percent = default(StatBlock);
            var multiply = StatBlock.All(1f);

            if (modifiers != null)
            {
                for (int i = 0; i < modifiers.Count; i++)
                {
                    var m = modifiers[i];
                    switch (m.Kind)
                    {
                        case StatModifierKind.Flat: flat[m.Stat] += m.Value; break;
                        case StatModifierKind.PercentAdd: percent[m.Stat] += m.Value; break;
                        case StatModifierKind.Multiply: multiply[m.Stat] *= m.Value; break;
                    }
                }
            }

            var result = default(StatBlock);
            for (int i = 0; i < StatTypes.Count; i++)
            {
                var s = (StatType)i;
                float v = (raceBase[s] * classMultiplier[s] + classFlat[s] + flat[s]) * (1f + percent[s]) * multiply[s];
                if (v < 0f) v = 0f;
                if (s == StatType.CritChance && v > 1f) v = 1f;
                result[s] = v;
            }
            return result;
        }
    }
}
