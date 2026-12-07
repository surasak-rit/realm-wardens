namespace RealmWardens.Core.Combat
{
    /// <summary>
    /// One hit before the target's armor. <see cref="Source"/> is the attacker (any object, may be null)
    /// so kills can be credited (Orc heal on kill, EXP later). Readonly struct: passing it never allocates.
    /// </summary>
    public readonly struct DamageInfo
    {
        public readonly float Amount;
        public readonly DamageFlags Flags;
        public readonly Team SourceTeam;
        public readonly object Source;

        public DamageInfo(float amount, DamageFlags flags, Team sourceTeam, object source)
        {
            Amount = amount;
            Flags = flags;
            SourceTeam = sourceTeam;
            Source = source;
        }

        public bool IsCritical => (Flags & DamageFlags.Critical) != 0;

        public override string ToString() => $"{Amount:0.#} {Flags} from {SourceTeam}";
    }
}
