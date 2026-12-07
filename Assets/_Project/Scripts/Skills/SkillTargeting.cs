namespace RealmWardens.Skills
{
    /// <summary>How a skill picks where it lands (GDD 3.2: SkillDefinition = targeting + effects).</summary>
    public enum SkillTargeting
    {
        /// <summary>Needs a hostile target in range (basic attacks).</summary>
        Target = 0,
        /// <summary>Centred on the caster.</summary>
        Self = 1,
        /// <summary>Straight ahead of the caster, no target needed.</summary>
        Forward = 2,
    }
}
