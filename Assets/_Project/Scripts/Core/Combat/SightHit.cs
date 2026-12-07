namespace RealmWardens.Core.Combat
{
    /// <summary>What a collider found along a shot's line does to it (see <see cref="LineOfSightRules"/>).</summary>
    public enum SightHit
    {
        /// <summary>See through it (the shooter, units, dead things).</summary>
        Ignore = 0,
        /// <summary>Stops the shot: walls, trees, ground, friendly or neutral buildings.</summary>
        Block = 1,
        /// <summary>Stops the shot and the shot hits it: a living hostile building / obstacle.</summary>
        Impact = 2,
    }
}
