using System.Numerics;

namespace RealmWardens.Core.Chibi
{
    /// <summary>Fixed (untinted) colors baked into the base meshes.</summary>
    public static class ChibiPalette
    {
        public static readonly Vector3 EyeWhite = Vector3.One;
        public static readonly Vector3 Pupil = RegionPalette.Hex("#1B1B24");
        public static readonly Vector3 Highlight = Vector3.One;
        public static readonly Vector3 Mouth = RegionPalette.Hex("#7A3B3B");
    }
}
