using System;
using System.Collections.Generic;
using System.Numerics;

namespace RealmWardens.Core.Chibi
{
    /// <summary>
    /// Engine-free skinned mesh under construction: positions in character space (T-pose, feet at y = 0, facing +Z),
    /// smooth normals, base vertex colors (rgb + region id in alpha), fake AO (uv1.x) and two-bone weights.
    /// The editor builder copies this into a UnityEngine.Mesh.
    /// </summary>
    public sealed class MeshData
    {
        public readonly List<Vector3> Positions = new List<Vector3>();
        public readonly List<Vector3> Normals = new List<Vector3>();
        public readonly List<Vector4> Colors = new List<Vector4>();
        public readonly List<float> Occlusion = new List<float>();
        public readonly List<BoneWeight2> Weights = new List<BoneWeight2>();
        public readonly List<int> Triangles = new List<int>();

        /// <summary>Darkest fake AO (on downward-facing surfaces). Sky-facing surfaces get 1.</summary>
        public const float MinOcclusion = 0.72f;

        public int VertexCount => Positions.Count;
        public int TriangleCount => Triangles.Count / 3;

        /// <summary>
        /// Adds a primitive: <paramref name="transform"/> places it (row-vector System.Numerics convention), then the
        /// optional <paramref name="deform"/> bends final positions. Normals are smooth within this primitive.
        /// </summary>
        public void Append(Shape shape, Matrix4x4 transform, Func<Vector3, VertexPaint> paint, SkinBinding skin,
            Func<Vector3, Vector3> deform = null)
        {
            if (shape == null) throw new ArgumentNullException(nameof(shape));
            if (paint == null) throw new ArgumentNullException(nameof(paint));
            if (skin == null) throw new ArgumentNullException(nameof(skin));

            int baseIndex = Positions.Count;
            int n = shape.VertexCount;
            var pos = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                var p = Vector3.Transform(shape.Positions[i], transform);
                pos[i] = deform != null ? deform(p) : p;
            }

            var normals = new Vector3[n];
            var tris = shape.Triangles;
            for (int t = 0; t < tris.Count; t += 3)
            {
                int a = tris[t], b = tris[t + 1], c = tris[t + 2];
                var face = Vector3.Cross(pos[b] - pos[a], pos[c] - pos[a]); // length = 2 × area → area weighting
                normals[a] += face;
                normals[b] += face;
                normals[c] += face;
            }

            for (int i = 0; i < n; i++)
            {
                var nrm = normals[i];
                float len = nrm.Length();
                nrm = len > 1e-12f && !float.IsNaN(len) ? nrm / len : Vector3.UnitY;
                var vp = paint(pos[i]);
                Positions.Add(pos[i]);
                Normals.Add(nrm);
                Colors.Add(new Vector4(vp.Color, RegionColorBaker.Encode(vp.Region)));
                Occlusion.Add(MinOcclusion + (1f - MinOcclusion) * (nrm.Y * 0.5f + 0.5f));
                Weights.Add(skin.Evaluate(pos[i]));
            }
            for (int t = 0; t < tris.Count; t++) Triangles.Add(baseIndex + tris[t]);
        }

        public void Append(Shape shape, Matrix4x4 transform, VertexPaint paint, SkinBinding skin,
            Func<Vector3, Vector3> deform = null) =>
            Append(shape, transform, _ => paint, skin, deform);

        /// <summary>Axis-aligned bounds of all positions.</summary>
        public void Bounds(out Vector3 min, out Vector3 max)
        {
            min = new Vector3(float.MaxValue);
            max = new Vector3(float.MinValue);
            foreach (var p in Positions)
            {
                min = Vector3.Min(min, p);
                max = Vector3.Max(max, p);
            }
        }
    }
}
