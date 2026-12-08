using System;
using System.Numerics;

namespace RealmWardens.Core.Chibi
{
    /// <summary>
    /// Head + face (CharacterArt-Chibi 10.4): skull, ears, nose, mouth, brows and layered sticker eyes. Eyes are bound to
    /// FaceRig so blinking is a Y scale. Budget ≤ 700 tris including eyes.
    /// </summary>
    public static class ChibiHeadRecipe
    {
        public const int TriangleBudget = 700;
        /// <summary>Eye centre distance from the face midline (× headR).</summary>
        public const float EyeSpacing = 0.32f;
        /// <summary>Gap between stacked eye layers (metres), avoids z-fighting.</summary>
        public const float LayerGap = 0.002f;

        public static MeshData Build(ChibiRecipeContext ctx)
        {
            var s = ctx.Spec;
            var surf = ctx.HeadSurface;
            float R = s.headR;
            var mesh = new MeshData();
            var head = ctx.Rigid(ChibiBones.Head);

            var skull = Primitives.Ellipsoid(surf.Radii, 10, 16);
            mesh.Append(skull, ChibiRecipeContext.Place(surf.Centre), VertexPaint.Of(ChibiRegion.Skin), head);

            // Ears (round human ears; pointed elf / orc ears are appearance parts in Phase C2).
            foreach (var side in new[] { Side.Left, Side.Right })
            {
                var ear = Primitives.Ellipsoid(new Vector3(0.11f * R, 0.22f * R, 0.15f * R), 3, 6);
                var at = surf.PointAt(side.Sign() * MathF.PI / 2f, -0.08f, -0.02f * R);
                mesh.Append(ear, ChibiRecipeContext.Place(at), VertexPaint.Of(ChibiRegion.Skin), head);
            }

            var front = surf.Centre.Z + surf.Radii.Z;
            // Nose: tiny bump.
            var nose = Primitives.Ellipsoid(new Vector3(0.09f * R, 0.07f * R, 0.07f * R), 2, 6);
            var noseAt = surf.Project(new Vector3(0f, surf.Centre.Y - 0.4f * R, front), -0.01f * R);
            mesh.Append(nose, ChibiRecipeContext.Place(noseAt), VertexPaint.Of(ChibiRegion.Skin), head);

            // Mouth sticker.
            var mouth = Primitives.Disc(0.11f * R, 0.045f * R, 8, 2);
            mesh.Append(mouth, ChibiRecipeContext.Place(new Vector3(0f, surf.Centre.Y - 0.6f * R, front)),
                VertexPaint.Fixed(ChibiPalette.Mouth), head, p => surf.Project(p, LayerGap));

            float eyeY = ChibiSkeleton.EyeY(s);
            float browThick = s.build == BodyBuild.B ? 1.4f : 1f;
            var face = ctx.Rigid(ChibiBones.FaceRig);
            foreach (var side in new[] { Side.Left, Side.Right })
            {
                float x = side.Sign() * EyeSpacing * R;

                // Brow sticker, tinted with the hair color, tilted slightly outward-up.
                var brow = Primitives.Disc(0.16f * R, 0.035f * R * browThick, 8, 1);
                var browPlace = Matrix4x4.CreateRotationZ(side.Sign() * 0.12f) *
                                ChibiRecipeContext.Place(new Vector3(x, eyeY + 0.36f * R, front));
                mesh.Append(brow, browPlace, VertexPaint.Of(ChibiRegion.Hair), head, p => surf.Project(p, LayerGap));

                AddEye(mesh, surf, face, new Vector3(x, eyeY, front), R);
            }
            return mesh;
        }

        private static void AddEye(MeshData mesh, EllipsoidSurface surf, SkinBinding face, Vector3 centre, float R)
        {
            var white = Primitives.Disc(0.2f * R, 0.25f * R, 12, 2);
            mesh.Append(white, ChibiRecipeContext.Place(centre), VertexPaint.Fixed(ChibiPalette.EyeWhite), face,
                p => surf.Project(p, LayerGap));

            // Iris: tinted by eye color, lighter toward the bottom (classic anime gradient).
            float irisRy = 0.2f * R;
            var iris = Primitives.Disc(0.15f * R, irisRy, 12, 2);
            VertexPaint IrisPaint(Vector3 p)
            {
                float t = Math.Clamp((p.Y - centre.Y) / irisRy * 0.5f + 0.5f, 0f, 1f); // 0 bottom .. 1 top
                return new VertexPaint(ChibiRegion.Eye, new Vector3(1f - 0.3f * t));
            }
            mesh.Append(iris, ChibiRecipeContext.Place(centre + new Vector3(0f, -0.02f * R, 0f)), IrisPaint, face,
                p => surf.Project(p, LayerGap * 2f));

            var pupil = Primitives.Disc(0.075f * R, 0.1f * R, 8, 1);
            mesh.Append(pupil, ChibiRecipeContext.Place(centre + new Vector3(0f, -0.02f * R, 0f)),
                VertexPaint.Fixed(ChibiPalette.Pupil), face, p => surf.Project(p, LayerGap * 3f));

            // Highlights: same screen side on both eyes so the light reads as one source.
            var big = Primitives.Disc(0.05f * R, 0.05f * R, 6, 1);
            mesh.Append(big, ChibiRecipeContext.Place(centre + new Vector3(-0.05f * R, 0.08f * R, 0f)),
                VertexPaint.Fixed(ChibiPalette.Highlight), face, p => surf.Project(p, LayerGap * 4f));
            var small = Primitives.Disc(0.025f * R, 0.025f * R, 6, 1);
            mesh.Append(small, ChibiRecipeContext.Place(centre + new Vector3(0.05f * R, -0.09f * R, 0f)),
                VertexPaint.Fixed(ChibiPalette.Highlight), face, p => surf.Project(p, LayerGap * 4f));
        }
    }
}
