using System;
using System.Numerics;

namespace RealmWardens.Core.Chibi
{
    /// <summary>
    /// Base body (CharacterArt-Chibi 10.3): torso, neck, arms, hands, legs, feet. Clothing regions: shirt = Primary,
    /// belt = Leather, pants = Secondary, boots = Leather. Budget ≤ 900 tris.
    /// </summary>
    public static class ChibiBodyRecipe
    {
        public const int TriangleBudget = 900;

        public static MeshData Build(ChibiRecipeContext ctx)
        {
            var s = ctx.Spec;
            var mesh = new MeshData();
            AddTorso(ctx, mesh);

            // Neck: short open tube hidden between torso and head.
            float neckR = s.headR * 0.22f;
            var neck = Primitives.Lathe(new[]
            {
                new LatheRing(s.neckY - 0.03f, neckR, neckR),
                new LatheRing(s.neckY + s.headLift + 0.03f, neckR * 0.95f, neckR * 0.95f),
            }, 8);
            mesh.Append(neck, Matrix4x4.Identity, VertexPaint.Of(ChibiRegion.Skin), ctx.Rigid(ChibiBones.Neck));

            foreach (var side in new[] { Side.Left, Side.Right })
            {
                AddArm(ctx, mesh, side);
                AddLeg(ctx, mesh, side);
            }
            return mesh;
        }

        private static void AddTorso(ChibiRecipeContext ctx, MeshData mesh)
        {
            var s = ctx.Spec;
            float w = s.torsoWidth * 0.5f, d = s.torsoDepth * 0.5f, L = s.neckY - s.hipsY;
            float beltLow = s.hipsY + 0.005f, beltHigh = s.hipsY + 0.03f;
            var torso = Primitives.Lathe(new[]
            {
                new LatheRing(s.hipsY - 0.07f, w * 0.78f, d * 0.75f),
                new LatheRing(s.hipsY - 0.03f, w * 0.95f, d * 0.95f),
                new LatheRing(beltLow, w * 0.97f, d * 0.97f),
                new LatheRing(beltHigh, w * 0.95f * s.waist / 0.9f, d * 0.95f),
                new LatheRing(s.hipsY + 0.45f * L, w * s.waist, d * 0.92f),
                new LatheRing(s.hipsY + 0.78f * L, w, d),
                new LatheRing(s.neckY - 0.015f, w * 0.78f, d * 0.8f),
            }, 12, 0.75f, s.hipsY - 0.085f, s.neckY + 0.01f);
            VertexPaint Paint(Vector3 p)
            {
                if (p.Y < beltLow - 0.001f) return VertexPaint.Of(ChibiRegion.Secondary);
                if (p.Y < beltHigh + 0.001f) return VertexPaint.Of(ChibiRegion.Leather);
                return VertexPaint.Of(ChibiRegion.Primary);
            }
            // CharacterArt-Chibi 10.2: torso = Segment(Hips, Spine2), a soft gradient across the whole trunk.
            float trunk = ctx.Pos(ChibiBones.Spine2).Y - ctx.Pos(ChibiBones.Hips).Y;
            mesh.Append(torso, Matrix4x4.Identity, Paint, ctx.Chain(trunk * 0.4f, ChibiBones.Hips, ChibiBones.Spine2));
        }

        private static void AddArm(ChibiRecipeContext ctx, MeshData mesh, Side side)
        {
            var s = ctx.Spec;
            var shoulder = ctx.Pos(ChibiBones.Arm(side));
            var hand = ctx.Pos(ChibiBones.Hand(side));
            float len = Vector3.Distance(shoulder, hand);
            // Sleeve: arm capsule from shoulder to wrist; the cap at the shoulder end sinks into the torso.
            var arm = Primitives.Capsule(s.armR, s.armR * 0.82f, len, 8, 2, 2);
            var place = Matrix4x4.CreateRotationZ(-side.Sign() * MathF.PI / 2f) * ContextPlace(shoulder);
            float elbowX = MathF.Abs(ctx.Pos(ChibiBones.ForeArm(side)).X);
            VertexPaint ArmPaint(Vector3 p) => MathF.Abs(p.X) < elbowX - 0.01f
                ? VertexPaint.Of(ChibiRegion.Primary)
                : VertexPaint.Of(ChibiRegion.Skin);
            mesh.Append(arm, place, ArmPaint,
                ctx.ToyChain(ChibiRecipeContext.JointBlend, ChibiBones.Arm(side), ChibiBones.ForeArm(side), ChibiBones.Hand(side)));

            // Mitten hand: flattened ellipsoid, palm down in T-pose.
            float h = s.handSize;
            var handShape = Primitives.Ellipsoid(new Vector3(h * 0.5f, h * 0.36f, h * 0.45f), 3, 8);
            mesh.Append(handShape, ContextPlace(hand + new Vector3(side.Sign() * h * 0.5f, 0f, 0f)),
                VertexPaint.Of(ChibiRegion.Skin), ctx.Rigid(ChibiBones.Hand(side)));
        }

        private static void AddLeg(ChibiRecipeContext ctx, MeshData mesh, Side side)
        {
            var s = ctx.Spec;
            var hip = ctx.Pos(ChibiBones.UpLeg(side));
            var ankle = ctx.Pos(ChibiBones.Foot(side));
            float len = hip.Y - ankle.Y;
            var leg = Primitives.Capsule(s.legR * 0.85f, s.legR, len, 8, 2, 2);
            mesh.Append(leg, ContextPlace(new Vector3(hip.X, ankle.Y, 0f)), VertexPaint.Of(ChibiRegion.Secondary),
                ctx.ToyChain(ChibiRecipeContext.JointBlend, ChibiBones.UpLeg(side), ChibiBones.Leg(side), ChibiBones.Foot(side)));

            // Boot: rounded box built along +Y then turned to point +Z (local Z becomes world −Y).
            float fw = s.legR * 1.08f, fh = 0.035f, fl = s.footLen;
            var boot = Primitives.Lathe(new[]
            {
                new LatheRing(-0.03f, fw * 0.75f, fh * 0.75f),
                new LatheRing(0.01f, fw, fh),
                new LatheRing(fl * 0.6f, fw, fh * 0.85f),
                new LatheRing(fl * 0.88f, fw * 0.82f, fh * 0.6f, fh * 0.15f),
            }, 8, 0.7f, -0.045f, fl);
            var place = Matrix4x4.CreateRotationX(MathF.PI / 2f) * ContextPlace(new Vector3(hip.X, fh, 0f));
            mesh.Append(boot, place, VertexPaint.Of(ChibiRegion.Leather), ctx.Rigid(ChibiBones.Foot(side)));
        }

        private static Matrix4x4 ContextPlace(Vector3 p) => ChibiRecipeContext.Place(p);
    }
}
