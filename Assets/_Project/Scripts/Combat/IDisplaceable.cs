using UnityEngine;

namespace RealmWardens.Combat
{
    /// <summary>Optional: how a unit is moved by pulls / knockbacks (NavMeshAgent, CharacterController...).</summary>
    public interface IDisplaceable
    {
        void Displace(Vector3 worldDelta);
    }
}
