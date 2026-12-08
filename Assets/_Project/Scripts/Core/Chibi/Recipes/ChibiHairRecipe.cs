using System;
using System.Numerics;

namespace RealmWardens.Core.Chibi
{
    /// <summary>
    /// Hair styles (CharacterArt-Chibi 10.5). A cap shell 6% larger than the skull with a wavy lower edge (front edge
    /// above the brows), plus soft cone locks. Region Hair, rigid to Head. Budget ≤ 500 tris.
    /// </summary>
    public static class ChibiHairRecipe
    {
        public const int TriangleBudget = 500;
        public const string ShortMessyId = "hair_short_messy";
        public const float CapScale = 1.06f;

        public static MeshData ShortMessy(ChibiRecipeContext ctx)
        {
            var s = ctx.Spec;
            var surf = ctx.HeadSurface;
            float R = s.headR;
            var mesh = new MeshData();
            var head = ctx.Rigid(ChibiBones.Head);
            var hair = VertexPaint.Of(ChibiRegion.Hair);

            var capRadii = surf.Radii * CapScale;
            float frontLat = MathF.Asin(0.32f / CapScale); // edge sits above the brows
            float backLat = MathF.Asin(-0.5f);            // nape
            float EdgeLatitude(float theta)
            {
                float front = 0.5f * (1f + MathF.Cos(theta));
                return backLat + (frontLat - backLat) * front + 0.06f * MathF.Cos(7f * theta);
            }
            var cap = Primitives.Cap(capRadii, 5, 16, EdgeLatitude);
            var capCentre = surf.Centre + new Vector3(0f, 0.01f, -0.005f);
            mesh.Append(cap, ChibiRecipeContext.Place(capCentre), hair, head);

            var capSurface = new EllipsoidSurface(capCentre, capRadii);
            // (yaw, pitch, length × R, radius × R, sweep back, droop)
            AddLock(mesh, capSurface, head, 0.45f, 0.75f, 0.32f, 0.2f, 0.7f, 0f, R);
            AddLock(mesh, capSurface, head, -0.55f, 0.8f, 0.3f, 0.2f, 0.7f, 0f, R);
            AddLock(mesh, capSurface, head, 0.1f, 1.2f, 0.28f, 0.22f, 0.9f, 0f, R);
            AddLock(mesh, capSurface, head, 2.5f, 0.15f, 0.34f, 0.2f, 0.3f, 0.6f, R);
            AddLock(mesh, capSurface, head, -2.4f, 0.2f, 0.34f, 0.2f, 0.3f, 0.6f, R);
            // Fringe lock falling over the forehead.
            AddLock(mesh, capSurface, head, 0.25f, 0.5f, 0.24f, 0.15f, 0f, 1.6f, R);
            return mesh;
        }

        private static void AddLock(MeshData mesh, EllipsoidSurface cap, SkinBinding head, float yaw, float pitch,
            float length, float radius, float sweepBack, float droop, float R)
        {
            var root = cap.PointAt(yaw, pitch, -0.4f * radius * R);
            var normal = Vector3.Normalize((root - cap.Centre) / (cap.Radii * cap.Radii));
            var dir = Vector3.Normalize(normal + new Vector3(0f, -droop, -sweepBack));
            var cone = Primitives.Cone(radius * R, length * R, 6, 3);
            mesh.Append(cone, ChibiRecipeContext.Aim(dir, root), VertexPaint.Of(ChibiRegion.Hair), head);
        }
    }
}
