using System;
using System.Numerics;
using NUnit.Framework;
using RealmWardens.Core.Chibi;

namespace RealmWardens.Tests.EditMode
{
    public class ChibiRecipeTests
    {
        private static readonly string[] Races = { "human", "elf", "dwarf", "orc" };

        private static ChibiBodySpec[] AllSpecs()
        {
            var list = new ChibiBodySpec[Races.Length * 2];
            for (int i = 0; i < Races.Length; i++)
            {
                list[i * 2] = ChibiBodySpec.ForRace(Races[i]);
                list[i * 2 + 1] = list[i * 2].WithBuild(BodyBuild.B);
            }
            return list;
        }

        [Test]
        public void Parts_StayWithinTriangleBudgets()
        {
            foreach (var spec in AllSpecs())
            {
                int total = 0;
                foreach (var part in ChibiCharacterRecipe.Build(spec))
                {
                    Assert.IsTrue(part.Mesh.TriangleCount > 0);
                    Assert.IsTrue(part.Mesh.TriangleCount <= part.TriangleBudget);
                    total += part.Mesh.TriangleCount;
                }
                Assert.IsTrue(total <= ChibiCharacterRecipe.TriangleBudget);
            }
        }

        [Test]
        public void Vertices_AreValid()
        {
            foreach (var spec in AllSpecs())
            {
                int boneCount = ChibiSkeleton.Bones(spec).Length;
                foreach (var part in ChibiCharacterRecipe.Build(spec))
                {
                    var m = part.Mesh;
                    Assert.AreEqual(m.VertexCount, m.Normals.Count);
                    Assert.AreEqual(m.VertexCount, m.Colors.Count);
                    Assert.AreEqual(m.VertexCount, m.Weights.Count);
                    Assert.AreEqual(m.VertexCount, m.Occlusion.Count);
                    for (int i = 0; i < m.VertexCount; i++)
                    {
                        var n = m.Normals[i];
                        Assert.IsFalse(float.IsNaN(n.X) || float.IsNaN(n.Y) || float.IsNaN(n.Z));
                        Assert.AreEqual(1.0, n.Length(), 1e-3);
                        var w = m.Weights[i];
                        Assert.AreEqual(1.0, w.Weight0 + w.Weight1, 1e-5);
                        Assert.IsTrue(w.Weight0 >= w.Weight1);
                        Assert.IsTrue(w.Bone0 >= 0 && w.Bone0 < boneCount && w.Bone1 >= 0 && w.Bone1 < boneCount);
                        var region = RegionColorBaker.Decode(m.Colors[i].W);
                        Assert.AreEqual(m.Colors[i].W * RegionColorBaker.AlphaScale, (int)region, 1e-4);
                        Assert.IsTrue(m.Positions[i].Y > -0.02f);
                    }
                    foreach (var t in m.Triangles) Assert.IsTrue(t >= 0 && t < m.VertexCount);
                }
            }
        }

        [Test]
        public void HeadTop_MatchesTotalHeight_AndFeetTouchGround()
        {
            foreach (var spec in AllSpecs())
            {
                var parts = ChibiCharacterRecipe.Build(spec);
                parts[1].Mesh.Bounds(out _, out var headMax);
                Assert.AreEqual(spec.totalH, headMax.Y, spec.totalH * ChibiCharacterRecipe.HeightTolerance);
                parts[0].Mesh.Bounds(out var bodyMin, out _);
                Assert.AreEqual(0.0, bodyMin.Y, 0.01);
                parts[2].Mesh.Bounds(out _, out var hairMax);
                Assert.IsTrue(hairMax.Y < spec.totalH * 1.12f);
            }
        }

        [Test]
        public void Eyes_AreBoundToFaceRig_AndInFrontOfSkull()
        {
            var spec = ChibiBodySpec.Human();
            var bones = ChibiSkeleton.Bones(spec);
            int face = ChibiSkeleton.IndexOf(bones, ChibiBones.FaceRig);
            var head = ChibiCharacterRecipe.Build(spec)[1].Mesh;
            int eyeVerts = 0;
            for (int i = 0; i < head.VertexCount; i++)
            {
                if (RegionColorBaker.Decode(head.Colors[i].W) != ChibiRegion.Eye) continue;
                eyeVerts++;
                Assert.AreEqual(face, head.Weights[i].Bone0);
                Assert.IsTrue(head.Positions[i].Z > spec.headR * 0.5f);
            }
            Assert.IsTrue(eyeVerts > 0);
        }

        [Test]
        public void Body_UsesTwoBoneBlendsAcrossJoints()
        {
            var spec = ChibiBodySpec.Human();
            var body = ChibiCharacterRecipe.Build(spec)[0].Mesh;
            int blended = 0;
            foreach (var w in body.Weights)
                if (w.Weight1 > 0.05f) blended++;
            Assert.IsTrue(blended > 20);
        }
    }
}
