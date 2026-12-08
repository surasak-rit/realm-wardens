using System.Numerics;
using NUnit.Framework;
using RealmWardens.Core.Chibi;

namespace RealmWardens.Tests.EditMode
{
    public class RegionColorBakerTests
    {
        [Test]
        public void EncodeDecode_RoundTripsEveryRegion()
        {
            for (int i = 0; i < RegionPalette.RegionCount; i++)
                Assert.AreEqual((ChibiRegion)i, RegionColorBaker.Decode(RegionColorBaker.Encode((ChibiRegion)i)));
        }

        [Test]
        public void Bake_TintsByRegion_KeepsAlpha_LeavesFixed()
        {
            var palette = RegionPalette.Create(new Vector3(1f, 0.8f, 0.6f), new Vector3(0.2f, 0.1f, 0f),
                new Vector3(0f, 0.5f, 1f), new Vector3(0.4f, 0.4f, 1f));
            var src = new[]
            {
                new Vector4(1f, 1f, 1f, RegionColorBaker.Encode(ChibiRegion.Skin)),
                new Vector4(0.5f, 0.5f, 0.5f, RegionColorBaker.Encode(ChibiRegion.Fixed)),
                new Vector4(1f, 1f, 1f, RegionColorBaker.Encode(ChibiRegion.Secondary)),
                new Vector4(0.5f, 1f, 1f, RegionColorBaker.Encode(ChibiRegion.Eye)),
            };
            var dst = new Vector4[src.Length];
            RegionColorBaker.Bake(src, palette, dst);
            Assert.AreEqual(0.8, dst[0].Y, 1e-6);
            Assert.AreEqual(src[0].W, dst[0].W);
            Assert.AreEqual(0.5, dst[1].X, 1e-6);
            Assert.AreEqual(0.4 * RegionPalette.SecondaryDarken, dst[2].X, 1e-6);
            Assert.AreEqual(0.0, dst[3].X, 1e-6);
            Assert.AreEqual(1.0, dst[3].Z, 1e-6);
        }

        [Test]
        public void Palette_DefaultsAndEnemyMetal()
        {
            var p = RegionPalette.Create(Vector3.One, Vector3.One, Vector3.One, Vector3.One, enemy: true);
            Assert.AreEqual(RegionPalette.EnemyMetal, p[ChibiRegion.Metal]);
            Assert.AreEqual(RegionPalette.Leather, p[ChibiRegion.Leather]);
            Assert.AreEqual(184 / 255.0, RegionPalette.Metal.X, 1e-6);
        }
    }
}
