using RealmWardens.Core.Character;

namespace RealmWardens.Combat
{
    /// <summary>Attack-side numbers of a combatant, already including race, class and modifiers.</summary>
    public struct CombatantStats
    {
        public float Damage;
        public float CritChance;
        public float AttackSpeed;
        public float AttackRange;
        /// <summary>Fraction of damage dealt healed back (melee classes, GDD 3.2).</summary>
        public float Lifesteal;
        public PassiveKind Passive;
        public float PassiveValue;
    }
}
