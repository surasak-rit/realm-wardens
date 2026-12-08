using System;
using System.Numerics;

namespace RealmWardens.Core.Chibi
{
    /// <summary>
    /// How a primitive's vertices follow the skeleton (CharacterArt-Chibi 6.1). Either rigid to one bone, or a chain of
    /// bones along a straight T-pose line (spine, arm, leg) with a smooth two-bone blend around each joint.
    /// </summary>
    public sealed class SkinBinding
    {
        private readonly int[] _bones;
        private readonly Vector3 _start;
        private readonly Vector3 _axis;
        private readonly float[] _jointDistance;
        private readonly float _blend;

        private SkinBinding(int[] bones, Vector3 start, Vector3 axis, float[] jointDistance, float blend)
        {
            _bones = bones;
            _start = start;
            _axis = axis;
            _jointDistance = jointDistance;
            _blend = blend;
        }

        public static SkinBinding Rigid(int bone) =>
            new SkinBinding(new[] { bone }, Vector3.Zero, Vector3.UnitY, new[] { 0f }, 0f);

        /// <summary>
        /// Chain: bone i owns the stretch from joint i to joint i + 1 (the last bone owns everything past its joint).
        /// Vertices within <paramref name="blend"/> metres of an inner joint mix the two bones with a smoothstep.
        /// </summary>
        /// <param name="joints">T-pose positions of each bone, in order, on one straight line.</param>
        public static SkinBinding Chain(int[] bones, Vector3[] joints, float blend)
        {
            if (bones == null || joints == null || bones.Length == 0 || bones.Length != joints.Length)
                throw new ArgumentException("bones and joints must match");
            if (bones.Length == 1) return Rigid(bones[0]);
            var dir = joints[joints.Length - 1] - joints[0];
            float len = dir.Length();
            if (len < 1e-6f) throw new ArgumentException("chain has zero length");
            var axis = dir / len;
            var dist = new float[joints.Length];
            for (int i = 0; i < joints.Length; i++) dist[i] = Vector3.Dot(joints[i] - joints[0], axis);
            return new SkinBinding((int[])bones.Clone(), joints[0], axis, dist, MathF.Max(1e-4f, blend));
        }

        public BoneWeight2 Evaluate(Vector3 position)
        {
            if (_bones.Length == 1) return BoneWeight2.Rigid(_bones[0]);
            float s = Vector3.Dot(position - _start, _axis);
            int last = _bones.Length - 1;
            // Nearest inner joint (1.._bones.Length-1) decides the blend pair.
            for (int k = 1; k <= last; k++)
            {
                float d = s - _jointDistance[k];
                if (d < -_blend) return BoneWeight2.Rigid(_bones[k - 1]);
                if (d <= _blend)
                {
                    float w = SmoothStep(-_blend, _blend, d);
                    return new BoneWeight2(_bones[k - 1], 1f - w, _bones[k], w);
                }
            }
            return BoneWeight2.Rigid(_bones[last]);
        }

        public static float SmoothStep(float a, float b, float x)
        {
            float t = Math.Clamp((x - a) / (b - a), 0f, 1f);
            return t * t * (3f - 2f * t);
        }
    }
}
