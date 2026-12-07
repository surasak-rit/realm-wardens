using RealmWardens.Core.Combat;
using UnityEngine;

namespace RealmWardens.Combat
{
    /// <summary>Something auto-targeting can pick (registered in <see cref="TargetRegistry"/>).</summary>
    public interface ITargetable
    {
        Team Team { get; }
        TargetCategory Category { get; }
        bool IsAlive { get; }
        /// <summary>Ground position (feet).</summary>
        Vector3 Position { get; }
        /// <summary>Where projectiles aim (chest height).</summary>
        Vector3 AimPoint { get; }
        /// <summary>Body radius in metres: range checks measure to the edge.</summary>
        float Radius { get; }
        HealthComponent Health { get; }
    }
}
