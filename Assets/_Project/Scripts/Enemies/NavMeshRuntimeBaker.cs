using UnityEngine;
#if RW_AI_NAVIGATION
using Unity.AI.Navigation;
#endif

namespace RealmWardens.Enemies
{
    /// <summary>
    /// Bakes the scene's NavMeshSurface when the scene loads, before enemies spawn (GDD 3.6: soldiers walk
    /// with NavMesh). Baking at runtime means the editor builders never have to save NavMesh assets.
    /// Without the AI Navigation package this does nothing and enemies walk straight at their target.
    /// </summary>
    [DefaultExecutionOrder(-900)]
    public sealed class NavMeshRuntimeBaker : MonoBehaviour
    {
        private void Awake()
        {
#if RW_AI_NAVIGATION
            var surface = GetComponent<NavMeshSurface>();
            if (surface == null)
            {
                Debug.LogWarning("[NavMesh] No NavMeshSurface on this object; enemies will walk straight.", this);
                return;
            }
            float t = Time.realtimeSinceStartup;
            surface.BuildNavMesh();
            Debug.Log($"[NavMesh] Baked in {(Time.realtimeSinceStartup - t) * 1000f:0} ms.", this);
#else
            Debug.LogWarning("[NavMesh] AI Navigation package is not installed (Setup → 1. Install Packages); enemies walk straight.", this);
#endif
        }
    }
}
