using System;
using System.Numerics;
using NUnit.Framework;
using RealmWardens.Core.Chibi;

namespace RealmWardens.Tests.EditMode
{
    public class ChibiMeshKitTests
    {
        /// <summary>For a closed convex shape around the origin every face must point away from the centre.</summary>
        private static void AssertOutward(Shape shape, Vector3 centre)
        {
            var t = shape.Triangles;
            for (int i = 0; i < t.Count; i += 3)
            {
                var a = shape.Positions[t[i]];
                var b = shape.Positions[t[i + 1]];
                var c = shape.Positions[t[i + 2]];
                var n = Vector3.Cross(b - a, c - a);
                var mid = (a + b + c) / 3f;
                Assert.IsTrue(Vector3.Dot(n, mid - centre) > 0f);
            }
        }

        [Test]
        public void Ellipsoid_CountsAndWinding()
        {
            var e = Primitives.Ellipsoid(new Vector3(1f, 2f, 0.5f), 4, 8);
            Assert.AreEqual(4 * 8 + 2, e.VertexCount);
            Assert.AreEqual(2 * 8 * 3 + 2 * 8, e.TriangleCount);
            AssertOutward(e, Vector3.Zero);
        }

        [Test]
        public void RoundedBoxLathe_Winding()
        {
            var box = Primitives.Ellipsoid(new Vector3(1f, 1f, 1f), 5, 12, 0.5f);
            AssertOutward(box, Vector3.Zero);
        }

        [Test]
        public void Capsule_WindingAndExtent()
        {
            var c = Primitives.Capsule(0.1f, 0.05f, 1f, 8, 2, 2);
            AssertOutward(c, new Vector3(0f, 0.5f, 0f));
            float minY = float.MaxValue, maxY = float.MinValue;
            foreach (var p in c.Positions)
            {
                minY = Math.Min(minY, p.Y);
                maxY = Math.Max(maxY, p.Y);
            }
            Assert.AreEqual(-0.1, minY, 1e-5);
            Assert.AreEqual(1.05, maxY, 1e-5);
        }

        [Test]
        public void Disc_FacesPlusZ()
        {
            var d = Primitives.Disc(1f, 0.5f, 10, 2);
            Assert.AreEqual(10 + 2 * 10, d.TriangleCount);
            for (int i = 0; i < d.Triangles.Count; i += 3)
            {
                var a = d.Positions[d.Triangles[i]];
                var n = Vector3.Cross(d.Positions[d.Triangles[i + 1]] - a, d.Positions[d.Triangles[i + 2]] - a);
                Assert.IsTrue(n.Z > 0f);
            }
        }

        [Test]
        public void Cap_TopClosedWithWavyEdge()
        {
            var cap = Primitives.Cap(Vector3.One, 4, 12, t => -0.3f + 0.1f * MathF.Cos(t));
            Assert.AreEqual(2 * 12 * 3 + 12, cap.TriangleCount);
            AssertOutward(cap, Vector3.Zero);
        }

        [Test]
        public void MeshData_NormalsUnitAndOutward_AfterTransform()
        {
            var mesh = new MeshData();
            var place = Matrix4x4.CreateRotationZ(0.7f) * Matrix4x4.CreateTranslation(1f, 2f, 3f);
            mesh.Append(Primitives.Ellipsoid(new Vector3(0.3f), 5, 10), place, VertexPaint.Of(ChibiRegion.Skin),
                SkinBinding.Rigid(0));
            var centre = new Vector3(1f, 2f, 3f);
            for (int i = 0; i < mesh.VertexCount; i++)
            {
                var n = mesh.Normals[i];
                Assert.AreEqual(1.0, n.Length(), 1e-4);
                Assert.IsTrue(Vector3.Dot(n, mesh.Positions[i] - centre) > 0f);
                Assert.IsTrue(mesh.Occlusion[i] >= MeshData.MinOcclusion - 1e-6f && mesh.Occlusion[i] <= 1f + 1e-6f);
            }
        }

        [Test]
        public void ChainBinding_BlendsOnlyNearJoints()
        {
            var chain = SkinBinding.Chain(new[] { 5, 6, 7 },
                new[] { Vector3.Zero, new Vector3(1f, 0f, 0f), new Vector3(2f, 0f, 0f) }, 0.1f);
            var w = chain.Evaluate(new Vector3(0.5f, 0.3f, 0f));
            Assert.AreEqual(5, w.Bone0);
            Assert.AreEqual(1.0, w.Weight0, 1e-6);
            w = chain.Evaluate(new Vector3(1f, 0f, 0f));
            Assert.AreEqual(0.5, w.Weight0, 1e-5);
            Assert.AreEqual(0.5, w.Weight1, 1e-5);
            w = chain.Evaluate(new Vector3(1.05f, 0f, 0f));
            Assert.AreEqual(6, w.Bone0);
            Assert.AreEqual(5, w.Bone1);
            Assert.AreEqual(1.0, w.Weight0 + w.Weight1, 1e-6);
            w = chain.Evaluate(new Vector3(3f, 0f, 0f));
            Assert.AreEqual(7, w.Bone0);
            Assert.AreEqual(0.0, w.Weight1, 1e-6);
        }

        [Test]
        public void EllipsoidSurface_ProjectsOntoSurface()
        {
            var s = new EllipsoidSurface(new Vector3(0f, 1f, 0f), new Vector3(2f, 1f, 1f));
            var p = s.Project(new Vector3(5f, 1f, 0f), 0f);
            Assert.AreEqual(2.0, p.X, 1e-5);
            var q = s.Project(new Vector3(0f, 1f, 3f), 0.1f);
            Assert.AreEqual(1.1, q.Z, 1e-5);
        }
    }
}
