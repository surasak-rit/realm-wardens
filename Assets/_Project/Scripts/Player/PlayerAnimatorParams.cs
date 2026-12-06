using UnityEngine;

namespace RealmWardens.Player
{
    /// <summary>
    /// Names shared by the base Animator Controller (built by the editor) and <see cref="PlayerAnimator"/>.
    /// Every class Override Controller replaces only the clips, never these names.
    /// </summary>
    public static class PlayerAnimatorParams
    {
        public const string Speed = "Speed";
        public const string AttackSpeed = "AttackSpeed";
        public const string Attack = "Attack";
        public const string Hit = "Hit";
        public const string Dead = "Dead";
        public const string Victory = "Victory";

        // Placeholder clip names in the base controller; class overrides map their own clips onto these.
        public const string ClipIdle = "Placeholder_Idle";
        public const string ClipRun = "Placeholder_Run";
        public const string ClipHit = "Placeholder_Hit";
        public const string ClipDeath = "Placeholder_Death";
        public const string ClipVictory = "Placeholder_Victory";
        public const string ClipAttack = "Placeholder_Attack";

        public const int BaseLayer = 0;
        public const int UpperBodyLayer = 1;

        public static readonly int SpeedId = Animator.StringToHash(Speed);
        public static readonly int AttackSpeedId = Animator.StringToHash(AttackSpeed);
        public static readonly int AttackId = Animator.StringToHash(Attack);
        public static readonly int HitId = Animator.StringToHash(Hit);
        public static readonly int DeadId = Animator.StringToHash(Dead);
        public static readonly int VictoryId = Animator.StringToHash(Victory);
    }
}
