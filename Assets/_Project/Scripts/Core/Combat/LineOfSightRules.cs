namespace RealmWardens.Core.Combat
{
    /// <summary>
    /// Ranged shots may not pass through obstacles (player and enemies alike). Classifies one collider
    /// found between the shooter and its target. Units never block (shots fly past soldiers, so crowds do
    /// not hide each other); scenery and buildings do. Pure and allocation-free.
    /// </summary>
    public static class LineOfSightRules
    {
        /// <param name="hasHealth">The collider belongs to something with HP (unit / building / obstacle).
        /// False = plain scenery (wall, tree, ground): always blocks.</param>
        /// <param name="isShooter">It is the shooter itself (its own body or building).</param>
        /// <param name="isTarget">It is the target being aimed at (its own collider never hides it).</param>
        /// <param name="isAlive">False for broken / dead things (their leftovers do not block).</param>
        /// <param name="category">Its target category.</param>
        /// <param name="isHostile">The shooter may damage it.</param>
        public static SightHit Classify(bool hasHealth, bool isShooter, bool isTarget, bool isAlive,
            TargetCategory category, bool isHostile)
        {
            if (!hasHealth) return SightHit.Block;
            if (isShooter || isTarget || !isAlive) return SightHit.Ignore;
            if (category == TargetCategory.Unit) return SightHit.Ignore;
            return isHostile ? SightHit.Impact : SightHit.Block;
        }

        /// <summary>True when the hit hides whatever is behind it from the shooter.</summary>
        public static bool BlocksSight(SightHit hit) => hit != SightHit.Ignore;
    }
}
