using RealmWardens.Core.Combat;
using UnityEngine;

namespace RealmWardens.Combat
{
    /// <summary>Global combat balance (crit multiplier, armor formula constant, respawn). Data, not code.</summary>
    [CreateAssetMenu(menuName = "RealmWardens/Combat/Combat Tuning", fileName = "CombatTuning")]
    public sealed class CombatTuning : ScriptableObject
    {
        [SerializeField] private CombatTuningValues _values = CombatTuningValues.Default;
        [Tooltip("Seconds between the player's death and respawn at the start point (full HP).")]
        [SerializeField, Min(0f)] private float _respawnDelay = 3f;
        [Tooltip("Seconds a dead enemy stays on the ground before returning to the pool.")]
        [SerializeField, Min(0f)] private float _corpseTime = 1.5f;
        [Tooltip("Melee classes move this much slower while an attack plays (GDD 3.3).")]
        [SerializeField, Range(0f, 1f)] private float _meleeAttackMoveMultiplier = 0.5f;
        [Tooltip("Seconds the melee slow lasts after each attack starts.")]
        [SerializeField, Min(0f)] private float _meleeAttackSlowTime = 0.35f;

        public CombatTuningValues Values => _values;
        public float RespawnDelay => _respawnDelay;
        public float CorpseTime => _corpseTime;
        public float MeleeAttackMoveMultiplier => _meleeAttackMoveMultiplier;
        public float MeleeAttackSlowTime => _meleeAttackSlowTime;
    }
}
