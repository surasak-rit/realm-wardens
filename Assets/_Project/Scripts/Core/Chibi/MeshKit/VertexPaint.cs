using System.Numerics;

namespace RealmWardens.Core.Chibi
{
    /// <summary>Base color + region of a vertex. Tintable regions use white so the bake multiplies the player color in.</summary>
    public readonly struct VertexPaint
    {
        public readonly ChibiRegion Region;
        public readonly Vector3 Color;

        public VertexPaint(ChibiRegion region, Vector3 color)
        {
            Region = region;
            Color = color;
        }

        public static VertexPaint Of(ChibiRegion region) => new VertexPaint(region, Vector3.One);
        public static VertexPaint Fixed(Vector3 color) => new VertexPaint(ChibiRegion.Fixed, color);
    }
}
