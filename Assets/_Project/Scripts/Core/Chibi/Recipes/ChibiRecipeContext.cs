using System;
using System.Numerics;

namespace RealmWardens.Core.Chibi
{
    /// <summary>Spec + T-pose skeleton shared by the part recipes, with bone lookup and placement helpers.</summary>
    public sealed class ChibiRecipeContext
    {
        public readonly ChibiBodySpec Spec;
        public readonly BonePose[] Bones;
        public readonly EllipsoidSurface HeadSurface;

        public ChibiRecipeContext(ChibiBodySpec spec)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            Bones = ChibiSkeleton.Bones(spec);
            HeadSurface = new EllipsoidSurface(new Vector3(0f, ChibiSkeleton.HeadCenterY(spec), 0f),
                new Vector3(spec.headR, ChibiSkeleton.HeadRadiusY(spec), spec.headR * HeadDepth));
        }

        /// <summary>Head depth (Z radius) as a fraction of headR: slightly flatter front-to-back.</summary>
        public const float HeadDepth = 0.9f;

        public int Bone(string name)
        {
            int i = ChibiSkeleton.IndexOf(Bones, name);
            if (i < 0) throw new ArgumentException("Unknown bone " + name);
            return i;
        }

        public Vector3 Pos(string name) => Bones[Bone(name)].Position;

        public SkinBinding Rigid(string bone) => SkinBinding.Rigid(Bone(bone));

        public SkinBinding Chain(float blend, params string[] bones)
        {
            var idx = new int[bones.Length];
            var joints = new Vector3[bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                idx[i] = Bone(bones[i]);
                joints[i] = Bones[idx[i]].Position;
            }
            return SkinBinding.Chain(idx, joints, blend);
        }

        /// <summary>
        /// Chain whose joint blends span <paramref name="fraction"/> of the shortest segment in total
        /// (CharacterArt-Chibi 10.3: 15–20% → bends like a toy, not rubber).
        /// </summary>
        public SkinBinding ToyChain(float fraction, params string[] bones)
        {
            float shortest = float.MaxValue;
            for (int i = 1; i < bones.Length; i++)
                shortest = MathF.Min(shortest, Vector3.Distance(Pos(bones[i - 1]), Pos(bones[i])));
            return Chain(shortest * fraction * 0.5f, bones);
        }

        /// <summary>Joint blend width as a fraction of the segment (10.3).</summary>
        public const float JointBlend = 0.18f;

        public static Matrix4x4 Place(Vector3 position) => Matrix4x4.CreateTranslation(position);

        /// <summary>Rotates local +Y onto <paramref name="direction"/>, then moves to <paramref name="position"/>.</summary>
        public static Matrix4x4 Aim(Vector3 direction, Vector3 position)
        {
            var d = Vector3.Normalize(direction);
            float dot = Vector3.Dot(Vector3.UnitY, d);
            Quaternion q;
            if (dot > 0.9999f) q = Quaternion.Identity;
            else if (dot < -0.9999f) q = Quaternion.CreateFromAxisAngle(Vector3.UnitX, MathF.PI);
            else q = Quaternion.CreateFromAxisAngle(Vector3.Normalize(Vector3.Cross(Vector3.UnitY, d)), MathF.Acos(dot));
            return Matrix4x4.CreateFromQuaternion(q) * Matrix4x4.CreateTranslation(position);
        }
    }
}
