namespace RealmWardens.Core.Character
{
    /// <summary>
    /// What a race passive does (GDD 3.1). Data only in Phase 1; combat applies them in Phase 3.
    /// Keep numeric values stable: assets store them.
    /// </summary>
    public enum PassiveKind
    {
        None = 0,
        /// <summary>Human: +value EXP and Gold gained (0.1 = +10%).</summary>
        ExpAndGoldBonus = 1,
        /// <summary>Elf: +value attack range for ranged weapons (which ranges count is decided with combat in Phase 3).</summary>
        RangedRangeBonus = 2,
        /// <summary>Dwarf: +value explosion / AoE damage.</summary>
        AreaDamageBonus = 3,
        /// <summary>Orc: heal value × max HP when destroying a target.</summary>
        HealOnKill = 4,
    }
}
