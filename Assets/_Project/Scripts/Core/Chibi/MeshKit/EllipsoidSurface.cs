using System.Numerics;

namespace RealmWardens.Core.Chibi
{
    /// <summary>Conforms flat stickers (eyes, mouth, brows) onto the head (CharacterArt-Chibi 10.2 "face patch").</summary>
    public readonly struct EllipsoidSurface
    {
        public readonly Vector3 Centre;
        public readonly Vector3 Radii;

        public EllipsoidSurface(Vector3 centre, Vector3 radii)
        {
            Centre = centre;
            Radii = radii;
        }

        /// <summary>Moves <paramref name="p"/> radially onto the surface, then <paramref name="offset"/> along its normal.</summary>
        public Vector3 Project(Vector3 p, float offset)
        {
            var local = (p - Centre) / Radii;
            float len = local.Length();
            var u = len < 1e-6f ? Vector3.UnitZ : local / len;
            var onSurface = Centre + u * Radii;
            var normal = Vector3.Normalize(u / Radii);
            return onSurface + normal * offset;
        }

        /// <summary>Point on the surface in direction (yaw around Y from +Z, pitch up from the equator), radians.</summary>
        public Vector3 PointAt(float yaw, float pitch, float offset = 0f)
        {
            var dir = new Vector3(System.MathF.Cos(pitch) * System.MathF.Sin(yaw), System.MathF.Sin(pitch),
                System.MathF.Cos(pitch) * System.MathF.Cos(yaw));
            return Project(Centre + dir * Radii, offset);
        }
    }
}
