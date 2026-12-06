namespace RealmWardens.Core.Stats
{
    /// <summary>Character stats from GDD 3.3. Keep the numeric values stable: they index arrays.</summary>
    public enum StatType
    {
        MaxHealth = 0,
        Armor = 1,
        MoveSpeed = 2,
        AttackSpeed = 3,
        Damage = 4,
        /// <summary>0..1 chance.</summary>
        CritChance = 5,
        /// <summary>Metres. Comes from the class (weapon); races start at 0.</summary>
        AttackRange = 6,
    }

    public static class StatTypes
    {
        public const int Count = 7;
    }
}
