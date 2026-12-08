using System;
using System.Numerics;

namespace RealmWardens.Core.Chibi
{
    /// <summary>
    /// Low-poly primitive generators (CharacterArt-Chibi 10.2). All built along +Y in local space; recipes place them
    /// with a matrix. Rounded shapes only — no hard 90° edges, per the art direction.
    /// </summary>
    public static class Primitives
    {
        /// <summary>
        /// Stack of superellipse cross-sections (exponent 1 = ellipse, &lt;1 = rounded rectangle). Poles close the ends.
        /// </summary>
        public static Shape Lathe(LatheRing[] rings, int segments, float exponent = 1f, float? bottomPoleY = null,
            float? topPoleY = null)
        {
            if (rings == null || rings.Length == 0) throw new ArgumentException("no rings", nameof(rings));
            Vector3 Pos(int i, int j)
            {
                var r = rings[i];
                float t = RingMesh.Theta(j, segments);
                return new Vector3(r.HalfWidth * RingMesh.SignedPow(MathF.Sin(t), exponent), r.Y,
                    r.ZOffset + r.HalfDepth * RingMesh.SignedPow(MathF.Cos(t), exponent));
            }
            Vector3? bottom = bottomPoleY.HasValue ? new Vector3(0f, bottomPoleY.Value, rings[0].ZOffset) : (Vector3?)null;
            Vector3? top = topPoleY.HasValue
                ? new Vector3(0f, topPoleY.Value, rings[rings.Length - 1].ZOffset)
                : (Vector3?)null;
            return RingMesh.Build(rings.Length, segments, Pos, bottom, top);
        }

        /// <summary>Closed ellipsoid centred at the origin. <paramref name="rings"/> excludes the two poles.</summary>
        public static Shape Ellipsoid(Vector3 radii, int rings, int segments, float exponent = 1f)
        {
            var lr = new LatheRing[rings];
            for (int i = 0; i < rings; i++)
            {
                float phi = -MathF.PI / 2f + MathF.PI * (i + 1) / (rings + 1);
                float c = RingMesh.SignedPow(MathF.Cos(phi), exponent);
                lr[i] = new LatheRing(radii.Y * RingMesh.SignedPow(MathF.Sin(phi), exponent), radii.X * c, radii.Z * c);
            }
            return Lathe(lr, segments, exponent, -radii.Y, radii.Y);
        }

        /// <summary>
        /// Ellipsoid shell open at the bottom: the lower edge latitude varies with direction (front edge high above
        /// the brows, back edge low at the nape). Used for hair caps and helmets.
        /// </summary>
        /// <param name="edgeLatitude">θ (0 = +Z front) → lower edge latitude in radians.</param>
        public static Shape Cap(Vector3 radii, int rings, int segments, Func<float, float> edgeLatitude)
        {
            const float top = MathF.PI / 2f;
            Vector3 Pos(int i, int j)
            {
                float t = RingMesh.Theta(j, segments);
                float lat0 = edgeLatitude(t);
                float phi = lat0 + (top - lat0) * i / rings;
                float c = MathF.Cos(phi);
                return new Vector3(radii.X * c * MathF.Sin(t), radii.Y * MathF.Sin(phi), radii.Z * c * MathF.Cos(t));
            }
            return RingMesh.Build(rings, segments, Pos, null, new Vector3(0f, radii.Y, 0f));
        }

        /// <summary>
        /// Tapered capsule from y = 0 (radius <paramref name="r0"/>) to y = <paramref name="length"/> (radius
        /// <paramref name="r1"/>); the end caps bulge past both ends by their radius.
        /// </summary>
        /// <param name="capRings">Rings per hemispherical cap (≥ 1).</param>
        /// <param name="bodyRings">Extra rings along the straight part (≥ 0).</param>
        public static Shape Capsule(float r0, float r1, float length, int segments, int capRings = 2, int bodyRings = 0)
        {
            if (capRings < 1) throw new ArgumentOutOfRangeException(nameof(capRings));
            var lr = new LatheRing[capRings * 2 + Math.Max(0, bodyRings)];
            int k = 0;
            for (int i = 0; i < capRings; i++)
            {
                float phi = -MathF.PI / 2f + (MathF.PI / 2f) * (i + 1) / capRings; // last = equator
                lr[k++] = new LatheRing(r0 * MathF.Sin(phi), r0 * MathF.Cos(phi), r0 * MathF.Cos(phi));
            }
            for (int i = 0; i < bodyRings; i++)
            {
                float t = (i + 1f) / (bodyRings + 1f);
                float r = r0 + (r1 - r0) * t;
                lr[k++] = new LatheRing(length * t, r, r);
            }
            for (int i = 0; i < capRings; i++)
            {
                float phi = (MathF.PI / 2f) * i / capRings; // first = equator
                lr[k++] = new LatheRing(length + r1 * MathF.Sin(phi), r1 * MathF.Cos(phi), r1 * MathF.Cos(phi));
            }
            return Lathe(lr, segments, 1f, -r0, length + r1);
        }

        /// <summary>Cone from base radius at y = 0 to a slightly rounded tip at <paramref name="height"/>. Open base.</summary>
        public static Shape Cone(float baseRadius, float height, int segments, int rings = 2, bool closeBase = false)
        {
            var lr = new LatheRing[rings];
            for (int i = 0; i < rings; i++)
            {
                float t = (float)i / rings;
                // Convex profile (slight bulge) so spikes read as soft locks, not party hats.
                float r = baseRadius * (1f - t) * (1f + 0.35f * t);
                lr[i] = new LatheRing(height * t * 0.92f, r, r);
            }
            return Lathe(lr, segments, 1f, closeBase ? 0f : (float?)null, height);
        }

        /// <summary>
        /// Flat ellipse in the XY plane facing +Z (stickers: eyes, mouth, brows). <paramref name="rings"/> ≥ 1 concentric
        /// loops around a centre vertex.
        /// </summary>
        public static Shape Disc(float radiusX, float radiusY, int segments, int rings = 1)
        {
            if (segments < 3) throw new ArgumentOutOfRangeException(nameof(segments));
            if (rings < 1) throw new ArgumentOutOfRangeException(nameof(rings));
            var shape = new Shape();
            int centre = shape.Add(Vector3.Zero);
            for (int i = 1; i <= rings; i++)
            {
                float f = (float)i / rings;
                for (int j = 0; j < segments; j++)
                {
                    float t = j * (2f * MathF.PI / segments);
                    shape.Add(new Vector3(radiusX * f * MathF.Cos(t), radiusY * f * MathF.Sin(t), 0f));
                }
            }
            for (int j = 0; j < segments; j++)
                shape.Tri(centre, 1 + j, 1 + (j + 1) % segments);
            for (int i = 1; i < rings; i++)
            {
                int inner = 1 + (i - 1) * segments, outer = 1 + i * segments;
                for (int j = 0; j < segments; j++)
                {
                    int jn = (j + 1) % segments;
                    shape.Tri(inner + j, outer + j, outer + jn);
                    shape.Tri(inner + j, outer + jn, inner + jn);
                }
            }
            return shape;
        }
    }
}
