using RealmWardens.Core.Combat;
using UnityEngine;

namespace RealmWardens.Combat
{
    /// <summary>Anything that can lose HP. Logic talks to this, not to a MonoBehaviour type.</summary>
    public interface IDamageable
    {
        Team Team { get; }
        bool IsAlive { get; }
        Vector3 Position { get; }

        /// <summary>Applies a hit (before armor). Returns what it actually did.</summary>
        DamageResult TakeDamage(in DamageInfo info);
    }
}
