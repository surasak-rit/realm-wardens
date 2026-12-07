using System;

namespace RealmWardens.Core.Combat
{
    [Flags]
    public enum DamageFlags
    {
        None = 0,
        Melee = 1 << 0,
        Projectile = 1 << 1,
        /// <summary>Explosion / area hit. Dwarf passive boosts it (GDD 3.1).</summary>
        Area = 1 << 2,
        Critical = 1 << 3,
        /// <summary>Damage over time from a status (burn, poison).</summary>
        Status = 1 << 4,
    }
}
