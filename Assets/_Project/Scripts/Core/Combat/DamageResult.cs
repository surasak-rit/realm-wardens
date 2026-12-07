namespace RealmWardens.Core.Combat
{
    /// <summary>What a hit actually did after armor and remaining HP.</summary>
    public readonly struct DamageResult
    {
        /// <summary>HP actually removed (never more than the HP the target had).</summary>
        public readonly float Dealt;
        /// <summary>True only for the hit that brought HP to 0.</summary>
        public readonly bool Killed;

        public DamageResult(float dealt, bool killed)
        {
            Dealt = dealt;
            Killed = killed;
        }

        public static readonly DamageResult None = new DamageResult(0f, false);
    }
}
