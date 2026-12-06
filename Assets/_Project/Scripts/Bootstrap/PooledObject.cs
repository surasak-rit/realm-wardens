using UnityEngine;

namespace RealmWardens.Bootstrap
{
    /// <summary>Added to pooled instances so they can despawn themselves.</summary>
    public sealed class PooledObject : MonoBehaviour
    {
        public GameObjectPool Owner { get; internal set; }

        public void Despawn()
        {
            if (Owner != null) Owner.Despawn(gameObject);
            else Destroy(gameObject);
        }
    }
}
