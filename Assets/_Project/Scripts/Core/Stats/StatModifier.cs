namespace RealmWardens.Core.Stats
{
    public enum StatModifierKind
    {
        /// <summary>Added after base × class multiplier.</summary>
        Flat = 0,
        /// <summary>Summed with other percents, then applied once: × (1 + Σ). 0.1 = +10%.</summary>
        PercentAdd = 1,
        /// <summary>Applied one by one: × value. 1.2 = ×1.2.</summary>
        Multiply = 2,
    }

    /// <summary>One change to one stat, from a level, skill node, gear piece or passive.</summary>
    public readonly struct StatModifier
    {
        public readonly StatType Stat;
        public readonly StatModifierKind Kind;
        public readonly float Value;

        public StatModifier(StatType stat, StatModifierKind kind, float value)
        {
            Stat = stat;
            Kind = kind;
            Value = value;
        }

        public static StatModifier Flat(StatType stat, float value) => new StatModifier(stat, StatModifierKind.Flat, value);
        public static StatModifier Percent(StatType stat, float value) => new StatModifier(stat, StatModifierKind.PercentAdd, value);
        public static StatModifier Multiply(StatType stat, float value) => new StatModifier(stat, StatModifierKind.Multiply, value);

        public override string ToString() => $"{Stat} {Kind} {Value}";
    }
}
