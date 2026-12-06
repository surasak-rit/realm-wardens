using System.Collections.Generic;
using UnityEngine;

namespace RealmWardens.Character
{
    /// <summary>Shared meshes of Unity's built-in primitives, so placeholder pieces need no colliders or new meshes.</summary>
    public static class PrimitiveMeshes
    {
        private static readonly Dictionary<PrimitiveType, Mesh> s_meshes = new Dictionary<PrimitiveType, Mesh>();

        public static Mesh Get(PrimitiveType type)
        {
            if (s_meshes.TryGetValue(type, out var mesh) && mesh != null) return mesh;
            var go = GameObject.CreatePrimitive(type);
            go.SetActive(false);
            mesh = go.GetComponent<MeshFilter>().sharedMesh;
            if (Application.isPlaying) Object.Destroy(go);
            else Object.DestroyImmediate(go);
            s_meshes[type] = mesh;
            return mesh;
        }
    }
}
