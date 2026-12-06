using System;
using System.Collections.Generic;

namespace RealmWardens.Core.Stats
{
    /// <summary>
    /// GDD 3.1: race base stats may differ by at most ±20% so no race is a "must pick".
    /// Each stat of each race is compared with the average of that stat over all races.
    /// </summary>
    public static class RaceBalance
    {
        public const float DefaultTolerance = 0.2f;

        /// <summary>Returns one readable line per stat that is outside the tolerance. Empty = OK.</summary>
        public static List<string> FindViolations(IReadOnlyList<KeyValuePair<string, StatBlock>> races,
            float tolerance = DefaultTolerance)
        {
            if (races == null) throw new ArgumentNullException(nameof(races));
            var problems = new List<string>();
            if (races.Count < 2) return problems;

            for (int i = 0; i < StatTypes.Count; i++)
            {
                var stat = (StatType)i;
                float sum = 0f;
                for (int r = 0; r < races.Count; r++) sum += races[r].Value[stat];
                float mean = sum / races.Count;
                if (mean <= 0f) continue; // e.g. AttackRange: races don't set it

                for (int r = 0; r < races.Count; r++)
                {
                    float deviation = races[r].Value[stat] / mean - 1f;
                    // Small epsilon so exactly ±20% passes despite float rounding.
                    if (Math.Abs(deviation) > tolerance + 1e-4f)
                        problems.Add($"{races[r].Key}: {stat} {races[r].Value[stat]} is {deviation:+0%;-0%} from the average {mean:0.###}");
                }
            }
            return problems;
        }
    }
}
