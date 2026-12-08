using System.Collections.Generic;
using RealmWardens.Core.Chibi;
using RealmWardens.Data;
using RealmWardens.Player;
using UnityEditor;
using UnityEngine;

namespace RealmWardens.EditorTools
{
    /// <summary>
    /// Turns <see cref="ChibiClipLibrary"/> poses into Humanoid muscle clips: each key is posed on the generated
    /// skeleton and read back with HumanPoseHandler, so the clips retarget to every race through the Avatar.
    /// Clips fill the Placeholder_* slots of a default override controller and of every class override that is
    /// still empty — real animations dropped in later are never replaced.
    /// </summary>
    public static class ChibiClipBuilder
    {
        public const string Folder = ProjectSetup.Root + "/Art/Animations/Chibi";
        public const string DefaultOverridePath = Folder + "/AOC_ChibiDefault.overrideController";

        public static readonly string[] ClipNames =
        {
            ChibiClipLibrary.Idle, ChibiClipLibrary.Run, ChibiClipLibrary.Hit, ChibiClipLibrary.Death,
            ChibiClipLibrary.Victory, ChibiClipLibrary.Attack,
        };

        /// <summary>Base controller placeholder clip name → chibi clip name.</summary>
        private static readonly Dictionary<string, string> PlaceholderMap = new Dictionary<string, string>
        {
            [PlayerAnimatorParams.ClipIdle] = ChibiClipLibrary.Idle,
            [PlayerAnimatorParams.ClipRun] = ChibiClipLibrary.Run,
            [PlayerAnimatorParams.ClipHit] = ChibiClipLibrary.Hit,
            [PlayerAnimatorParams.ClipDeath] = ChibiClipLibrary.Death,
            [PlayerAnimatorParams.ClipVictory] = ChibiClipLibrary.Victory,
            [PlayerAnimatorParams.ClipAttack] = ChibiClipLibrary.Attack,
        };

        private static readonly string[] FingerWords = { "Thumb", "Index", "Middle", "Ring", "Little" };

        public static void BuildClips(GameObject root, Avatar avatar, BonePose[] bonePoses,
            Dictionary<string, Transform> bones, ChibiBodySpec spec)
        {
            ProjectSetup.CreateFolderRecursive(Folder);
            var rest = new Dictionary<Transform, Vector3>();
            foreach (var b in bones.Values) rest[b] = b.localPosition;

            var handler = new HumanPoseHandler(avatar, root.transform);
            try
            {
                Make(ChibiClipLibrary.Idle, ChibiClipLibrary.IdleKeys(), true, handler, bones, rest);
                Make(ChibiClipLibrary.Run, ChibiClipLibrary.RunKeys(), true, handler, bones, rest);
                Make(ChibiClipLibrary.Hit, ChibiClipLibrary.HitKeys(), false, handler, bones, rest);
                Make(ChibiClipLibrary.Death, ChibiClipLibrary.DeathKeys(spec), false, handler, bones, rest);
                Make(ChibiClipLibrary.Victory, ChibiClipLibrary.VictoryKeys(), false, handler, bones, rest);
                Make(ChibiClipLibrary.Attack, ChibiClipLibrary.AttackKeys(), false, handler, bones, rest);
            }
            finally
            {
                handler.Dispose();
                ApplyPose(null, bones, rest);
            }
        }

        private static void Make(string name, ChibiPoseKey[] keys, bool loop, HumanPoseHandler handler,
            Dictionary<string, Transform> bones, Dictionary<Transform, Vector3> rest)
        {
            int muscleCount = HumanTrait.MuscleCount;
            var muscles = new AnimationCurve[muscleCount];
            for (int i = 0; i < muscleCount; i++) muscles[i] = new AnimationCurve();
            var rootT = new[] { new AnimationCurve(), new AnimationCurve(), new AnimationCurve() };
            var rootQ = new[] { new AnimationCurve(), new AnimationCurve(), new AnimationCurve(), new AnimationCurve() };

            var pose = new HumanPose();
            Quaternion previous = Quaternion.identity;
            foreach (var key in keys)
            {
                ApplyPose(key, bones, rest);
                handler.GetHumanPose(ref pose);
                for (int i = 0; i < muscleCount; i++) muscles[i].AddKey(key.Time, pose.muscles[i]);
                rootT[0].AddKey(key.Time, pose.bodyPosition.x);
                rootT[1].AddKey(key.Time, pose.bodyPosition.y);
                rootT[2].AddKey(key.Time, pose.bodyPosition.z);
                var q = pose.bodyRotation;
                if (Quaternion.Dot(q, previous) < 0f) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
                previous = q;
                rootQ[0].AddKey(key.Time, q.x);
                rootQ[1].AddKey(key.Time, q.y);
                rootQ[2].AddKey(key.Time, q.z);
                rootQ[3].AddKey(key.Time, q.w);
            }

            string path = $"{Folder}/{name}.anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            bool created = clip == null;
            if (created) clip = new AnimationClip { name = name };
            else clip.ClearCurves();

            for (int i = 0; i < muscleCount; i++)
            {
                string muscle = HumanTrait.MuscleName[i];
                if (IsFinger(muscle)) continue;
                SetCurve(clip, muscle, muscles[i]);
            }
            string[] axes = { "x", "y", "z", "w" };
            for (int i = 0; i < 3; i++) SetCurve(clip, "RootT." + axes[i], rootT[i]);
            for (int i = 0; i < 4; i++) SetCurve(clip, "RootQ." + axes[i], rootQ[i]);

            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            settings.keepOriginalOrientation = true;
            settings.keepOriginalPositionY = true;
            settings.keepOriginalPositionXZ = true;
            settings.loopBlendOrientation = true;
            settings.loopBlendPositionY = true;
            settings.loopBlendPositionXZ = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            if (created) AssetDatabase.CreateAsset(clip, path);
            else EditorUtility.SetDirty(clip);
        }

        private static void SetCurve(AnimationClip clip, string property, AnimationCurve curve)
        {
            for (int k = 0; k < curve.length; k++)
            {
                AnimationUtility.SetKeyLeftTangentMode(curve, k, AnimationUtility.TangentMode.ClampedAuto);
                AnimationUtility.SetKeyRightTangentMode(curve, k, AnimationUtility.TangentMode.ClampedAuto);
            }
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), property), curve);
        }

        /// <summary>Resets the skeleton to its T-pose, then applies <paramref name="key"/> (null = T-pose).</summary>
        private static void ApplyPose(ChibiPoseKey key, Dictionary<string, Transform> bones, Dictionary<Transform, Vector3> rest)
        {
            foreach (var kv in rest)
            {
                kv.Key.localPosition = kv.Value;
                kv.Key.localRotation = Quaternion.identity;
                kv.Key.localScale = Vector3.one;
            }
            if (key == null) return;
            foreach (var kv in key.Euler)
                if (bones.TryGetValue(kv.Key, out var t)) t.localRotation = Quaternion.Euler(kv.Value);
                else Debug.LogWarning($"[Chibi] Pose uses unknown bone '{kv.Key}'.");
            var hips = bones[ChibiBones.Hips];
            hips.localPosition += key.HipsOffset;
            hips.localRotation = Quaternion.Euler(key.HipsEuler);
        }

        private static bool IsFinger(string muscle)
        {
            foreach (var w in FingerWords)
                if (muscle.Contains(w)) return true;
            return false;
        }

        /// <summary>Override controller used by the prefab itself (menus / previews before a class is bound).</summary>
        public static AnimatorOverrideController EnsureDefaultOverride()
        {
            var baseController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(AnimatorBuilder.ControllerPath);
            if (baseController == null) return null;
            var aoc = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(DefaultOverridePath);
            if (aoc == null)
            {
                aoc = new AnimatorOverrideController(baseController) { name = "AOC_ChibiDefault" };
                AssetDatabase.CreateAsset(aoc, DefaultOverridePath);
            }
            else if (aoc.runtimeAnimatorController != baseController)
            {
                aoc.runtimeAnimatorController = baseController;
            }
            Fill(aoc, onlyEmpty: false);
            return aoc;
        }

        /// <summary>Puts the chibi clips into every class override slot that is still empty (or still a chibi clip).</summary>
        public static void AssignToClassOverrides()
        {
            var db = AssetDatabase.LoadAssetAtPath<CharacterDatabase>(CharacterDataBuilder.DatabasePath);
            if (db == null)
            {
                Debug.LogWarning("[Chibi] CharacterDatabase not found; class overrides were not filled. Run Build Character Data, then Build All again.");
                return;
            }
            foreach (var cls in db.Classes)
                if (cls != null && cls.AnimatorOverride != null) Fill(cls.AnimatorOverride, onlyEmpty: true);
        }

        private static void Fill(AnimatorOverrideController aoc, bool onlyEmpty)
        {
            var overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>();
            aoc.GetOverrides(overrides);
            bool changed = false;
            for (int i = 0; i < overrides.Count; i++)
            {
                var original = overrides[i].Key;
                if (original == null || !PlaceholderMap.TryGetValue(original.name, out var chibiName)) continue;
                var current = overrides[i].Value;
                if (onlyEmpty && current != null && !current.name.StartsWith("Chibi_")) continue;
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{Folder}/{chibiName}.anim");
                if (clip == null || clip == current) continue;
                overrides[i] = new KeyValuePair<AnimationClip, AnimationClip>(original, clip);
                changed = true;
            }
            if (!changed) return;
            aoc.ApplyOverrides(overrides);
            EditorUtility.SetDirty(aoc);
        }
    }
}
