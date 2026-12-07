namespace RealmWardens.Core.Combat
{
    /// <summary>One shot/hit the attacker should perform now.</summary>
    public readonly struct AttackShot
    {
        /// <summary>True for the first shot of an attack (play the attack animation once).</summary>
        public readonly bool StartsAttack;
        /// <summary>0-based position in the combo.</summary>
        public readonly int ComboIndex;
        /// <summary>0-based position in the burst.</summary>
        public readonly int ShotIndex;
        /// <summary>Extra damage multiplier (combo finisher).</summary>
        public readonly float DamageMultiplier;

        public AttackShot(bool startsAttack, int comboIndex, int shotIndex, float damageMultiplier)
        {
            StartsAttack = startsAttack;
            ComboIndex = comboIndex;
            ShotIndex = shotIndex;
            DamageMultiplier = damageMultiplier;
        }
    }
}
