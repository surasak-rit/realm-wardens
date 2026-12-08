using System;
using System.Collections.Generic;
using System.Numerics;

namespace RealmWardens.Core.Chibi
{
    /// <summary>
    /// Bakes player colors into vertex colors (CharacterArt-Chibi 8.2): rgb × tint of the vertex's region; alpha keeps the
    /// region id so the shader still finds emissive parts. One shared material, no MaterialPropertyBlock, so characters
    /// stay SRP-Batcher friendly. Run when the look changes (menus / spawn), never per frame.
    /// </summary>
    public static class RegionColorBaker
    {
        public const float AlphaScale = 15f;

        public static float Encode(ChibiRegion region) => (int)region / AlphaScale;

        public static ChibiRegion Decode(float alpha)
        {
            int id = (int)Math.Round(alpha * AlphaScale);
            return id >= 0 && id < RegionPalette.RegionCount ? (ChibiRegion)id : ChibiRegion.Fixed;
        }

        /// <summary>Writes baked colors into <paramref name="dest"/> (same length as <paramref name="source"/>).</summary>
        public static void Bake(IReadOnlyList<Vector4> source, RegionPalette palette, Vector4[] dest)
        {
            if (source == null || palette == null || dest == null) throw new ArgumentNullException();
            if (dest.Length < source.Count) throw new ArgumentException("dest is shorter than source", nameof(dest));
            for (int i = 0; i < source.Count; i++)
            {
                var c = source[i];
                var region = Decode(c.W);
                var tint = region == ChibiRegion.Fixed ? Vector3.One : palette[region];
                dest[i] = new Vector4(c.X * tint.X, c.Y * tint.Y, c.Z * tint.Z, c.W);
            }
        }
    }
}
