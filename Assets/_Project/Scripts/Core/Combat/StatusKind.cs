namespace RealmWardens.Core.Combat
{
    /// <summary>Statuses from GDD 3.2 (Upgrade nodes add burn/slow/stun). Values index arrays: keep them stable.</summary>
    public enum StatusKind
    {
        /// <summary>Magnitude = fraction of move speed removed (0.4 = 40% slower).</summary>
        Slow = 0,
        /// <summary>Cannot move or attack.</summary>
        Stun = 1,
        /// <summary>Magnitude = damage per second.</summary>
        Burn = 2,
        /// <summary>Magnitude = damage per second.</summary>
        Poison = 3,
    }

    public static class StatusKinds
    {
        public const int Count = 4;
    }
}
