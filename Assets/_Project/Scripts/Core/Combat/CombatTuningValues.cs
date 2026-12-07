using System;

namespace RealmWardens.Core.Combat
{
    /// <summary>
    /// Global combat numbers. Lives inside the CombatTuning ScriptableObject (balance is data, GDD header).
    /// Public fields for the Inspector.
    /// </summary>
    [Serializable]
    public struct CombatTuningValues
    {
        /// <summary>Critical hit damage = damage × this.</summary>
        public float critMultiplier;
        /// <summary>Armor formula: damage × K / (K + armor). Armor K halves damage.</summary>
        public float armorConstant;
        /// <summary>A landed hit always deals at least this much.</summary>
        public float minimumDamage;

        public static CombatTuningValues Default => new CombatTuningValues
        {
            critMultiplier = 1.5f,
            armorConstant = 100f,
            minimumDamage = 1f,
        };
    }
}
