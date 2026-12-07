namespace RealmWardens.Core.Character
{
    /// <summary>Which motion an attack plays, and whether a weapon holds a ready / aim pose between shots. Pure.</summary>
    public static class AttackMoveRules
    {
        /// <summary>Hits in the fists chain: right jab, left jab, uppercut finisher.</summary>
        public const int FistChainLength = 3;

        /// <param name="comboIndex">Combo position from the attack rhythm, or -1 when unknown (preview).</param>
        /// <param name="chain">Attacks played in a row by this rig (used when the class has no combo).</param>
        public static AttackMove For(WeaponType weapon, int comboIndex, int chain)
        {
            switch (weapon)
            {
                case WeaponType.Sword:
                    return Mod(chain, 2) == 0 ? AttackMove.SwordForehand : AttackMove.SwordBackhand;
                case WeaponType.Fists:
                    int step = Mod(comboIndex >= 0 ? comboIndex : chain, FistChainLength);
                    return step == 0 ? AttackMove.JabRight : step == 1 ? AttackMove.JabLeft : AttackMove.Uppercut;
                case WeaponType.Mace: return AttackMove.MaceSlam;
                case WeaponType.Whip: return AttackMove.WhipSweep;
                case WeaponType.Bow: return AttackMove.BowShot;
                case WeaponType.Gun: return AttackMove.GunShot;
                default: return AttackMove.StaffThrust;
            }
        }

        /// <summary>Ranged weapons keep an aim pose while fighting.</summary>
        public static bool HoldsReadyPose(WeaponType weapon) =>
            weapon == WeaponType.Bow || weapon == WeaponType.Gun || weapon == WeaponType.Staff;

        private static int Mod(int value, int n)
        {
            int m = value % n;
            return m < 0 ? m + n : m;
        }
    }
}
