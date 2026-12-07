using RealmWardens.Core.Combat;
using UnityEngine;

namespace RealmWardens.Combat
{
    /// <summary>Something that attacks: the player, an enemy unit, a fortress.</summary>
    public interface ICombatant
    {
        Team Team { get; }
        Transform Transform { get; }
        HealthComponent Health { get; }
        CombatantStats Stats { get; }
        /// <summary>Where projectiles leave from (weapon / chest).</summary>
        Vector3 MuzzlePosition { get; }

        /// <summary>Called after each hit this combatant landed (lifesteal etc.).</summary>
        void OnDamageDealt(in DamageInfo info, in DamageResult result);
    }
}
