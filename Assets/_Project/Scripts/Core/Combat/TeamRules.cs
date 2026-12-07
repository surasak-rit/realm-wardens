namespace RealmWardens.Core.Combat
{
    public static class TeamRules
    {
        /// <summary>True when <paramref name="attacker"/> may target and damage <paramref name="target"/>.</summary>
        public static bool IsHostile(Team attacker, Team target)
        {
            switch (attacker)
            {
                case Team.Player: return target == Team.Enemy || target == Team.Obstacle;
                case Team.Enemy: return target == Team.Player;
                default: return false;
            }
        }
    }
}
