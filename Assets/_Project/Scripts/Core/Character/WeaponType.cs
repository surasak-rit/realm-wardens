namespace RealmWardens.Core.Character
{
    /// <summary>
    /// Weapon family of a class (GDD 3.2). Main-hand gear must match the class's type.
    /// Lives in Core so pure logic (gear rules, stats) can use it. Saved by name, never by number.
    /// </summary>
    public enum WeaponType
    {
        Fists = 0,
        Sword = 1,
        Mace = 2,
        Staff = 3,
        Whip = 4,
        Bow = 5,
        Gun = 6,
    }

    /// <summary>How close a class fights (GDD 3.2 "ระยะ"). Ranged passives (Elf) check this.</summary>
    public enum CombatRange
    {
        Melee = 0,
        Mid = 1,
        Long = 2,
    }
}
