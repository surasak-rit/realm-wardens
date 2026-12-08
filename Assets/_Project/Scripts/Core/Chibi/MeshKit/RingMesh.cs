using System;
using System.Numerics;

namespace RealmWardens.Core.Chibi
{
    /// <summary>
    /// Shared lattice for every round primitive: <c>rings</c> loops of <c>segments</c> vertices stacked bottom → top,
    /// optionally closed by a pole vertex at each end. No seam duplicates (no UVs are needed), so smooth normals
    /// wrap cleanly. Ring vertices must go clockwise seen from above (x = sin θ, z = cos θ) for outward winding.
    /// </summary>
    public static class RingMesh
    {
        /// <param name="position">(ring, segment) → local position.</param>
        public static Shape Build(int rings, int segments, Func<int, int, Vector3> position, Vector3? bottomPole,
            Vector3? topPole)
        {
            if (rings < 1) throw new ArgumentOutOfRangeException(nameof(rings));
            if (segments < 3) throw new ArgumentOutOfRangeException(nameof(segments));
            var shape = new Shape();
            for (int i = 0; i < rings; i++)
                for (int j = 0; j < segments; j++)
                    shape.Add(position(i, j));

            for (int i = 0; i < rings - 1; i++)
            {
                for (int j = 0; j < segments; j++)
                {
                    int jn = (j + 1) % segments;
                    int v00 = i * segments + j, v10 = i * segments + jn;
                    int v01 = (i + 1) * segments + j, v11 = (i + 1) * segments + jn;
                    shape.Tri(v00, v10, v01);
                    shape.Tri(v01, v10, v11);
                }
            }
            if (bottomPole.HasValue)
            {
                int pole = shape.Add(bottomPole.Value);
                for (int j = 0; j < segments; j++)
                    shape.Tri(pole, (j + 1) % segments, j);
            }
            if (topPole.HasValue)
            {
                int pole = shape.Add(topPole.Value);
                int baseIndex = (rings - 1) * segments;
                for (int j = 0; j < segments; j++)
                    shape.Tri(pole, baseIndex + j, baseIndex + (j + 1) % segments);
            }
            return shape;
        }

        /// <summary>Angle of segment j (0 faces +Z, increasing toward +X).</summary>
        public static float Theta(int j, int segments) => j * (2f * MathF.PI / segments);

        /// <summary>Signed power: keeps the sign, raises the magnitude (superellipse cross-sections).</summary>
        public static float SignedPow(float v, float e) => MathF.Sign(v) * MathF.Pow(MathF.Abs(v), e);
    }
}
