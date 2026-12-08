namespace RealmWardens.Core.Chibi
{
    /// <summary>One cross-section of a <see cref="Primitives.Lathe"/>: height, half width (X), half depth (Z), Z shift.</summary>
    public readonly struct LatheRing
    {
        public readonly float Y;
        public readonly float HalfWidth;
        public readonly float HalfDepth;
        public readonly float ZOffset;

        public LatheRing(float y, float halfWidth, float halfDepth, float zOffset = 0f)
        {
            Y = y;
            HalfWidth = halfWidth;
            HalfDepth = halfDepth;
            ZOffset = zOffset;
        }
    }
}
