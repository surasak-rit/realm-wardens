using System.Collections.Generic;
using System.Numerics;

namespace RealmWardens.Core.Chibi
{
    /// <summary>
    /// Raw primitive geometry in its own local space (no normals, colors or weights yet). Triangles wind so that
    /// <c>cross(b − a, c − a)</c> points outward — Unity's front face. Built by <see cref="Primitives"/>.
    /// </summary>
    public sealed class Shape
    {
        public readonly List<Vector3> Positions = new List<Vector3>();
        public readonly List<int> Triangles = new List<int>();

        public int VertexCount => Positions.Count;
        public int TriangleCount => Triangles.Count / 3;

        public int Add(Vector3 p)
        {
            Positions.Add(p);
            return Positions.Count - 1;
        }

        public void Tri(int a, int b, int c)
        {
            Triangles.Add(a);
            Triangles.Add(b);
            Triangles.Add(c);
        }
    }
}
