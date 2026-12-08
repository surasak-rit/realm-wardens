using System.Collections.Generic;
using UnityEngine;

namespace RealmWardens.EditorTools
{
    /// <summary>
    /// One keyframe of a generated placeholder clip, written as local bone rotations relative to the chibi T-pose
    /// (Quaternion.Euler: Z, then X, then Y). Converted to Humanoid muscles with HumanPoseHandler.
    /// Sign guide — right arm (+X): Z− lowers it, X− swings it forward; left arm mirrors Z.
    /// Legs: X− swings forward; knees: X+ bends. Spine / head: X+ leans forward. Forearms: right Y− / left Y+ bends.
    /// </summary>
    public sealed class ChibiPoseKey
    {
        public float Time;
        public readonly Dictionary<string, Vector3> Euler = new Dictionary<string, Vector3>();
        public Vector3 HipsOffset;
        public Vector3 HipsEuler;

        public ChibiPoseKey(float time) => Time = time;

        public ChibiPoseKey Set(string bone, float x, float y, float z)
        {
            Euler[bone] = new Vector3(x, y, z);
            return this;
        }

        public ChibiPoseKey Hips(Vector3 offset, Vector3 euler = default)
        {
            HipsOffset = offset;
            HipsEuler = euler;
            return this;
        }

        public ChibiPoseKey CopyAt(float time)
        {
            var k = new ChibiPoseKey(time) { HipsOffset = HipsOffset, HipsEuler = HipsEuler };
            foreach (var kv in Euler) k.Euler[kv.Key] = kv.Value;
            return k;
        }
    }
}
