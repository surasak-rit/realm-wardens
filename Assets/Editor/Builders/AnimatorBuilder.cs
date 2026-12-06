using System.Collections.Generic;
using RealmWardens.Classes;
using RealmWardens.Data;
using RealmWardens.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace RealmWardens.EditorTools
{
    /// <summary>
    /// Builds the shared Humanoid base Animator Controller (CLAUDE.md §2, GDD 3.3) with EMPTY placeholder
    /// clips, an upper-body AvatarMask, and one Animator Override Controller per class.
    /// To add real animations later: open a class's override controller and drop clips onto the
    /// Placeholder_* slots — no code or controller changes needed.
    /// Layers:
    ///   Base:      Locomotion (1D blend Idle↔Run on Speed) · Hit (trigger) · Death (bool Dead) · Victory (trigger)
    ///   UpperBody: Empty ↔ Attack (trigger Attack, speed × AttackSpeed), masked to the upper body
    /// </summary>
    public static class AnimatorBuilder
    {
        public const string BaseFolder = ProjectSetup.Root + "/Art/Animations/Base";
        public const string ControllerPath = BaseFolder + "/AC_PlayerBase.controller";
        public const string UpperBodyMaskPath = BaseFolder + "/AM_UpperBody.mask";
        private const string ClassFolderRoot = ProjectSetup.Root + "/Art/Animations";

        [MenuItem("Tools/RealmWardens/Animation/Build Base Animator + Class Overrides", priority = 40)]
        public static void BuildMenu()
        {
            var controller = Build(rebuildController: true);
            Selection.activeObject = controller;
        }

        /// <summary>
        /// Creates the base controller (or rebuilds it when <paramref name="rebuildController"/>), then makes
        /// sure every class has an override controller. Existing override assets keep their clips.
        /// </summary>
        public static AnimatorController Build(bool rebuildController)
        {
            ProjectSetup.CreateFolderRecursive(BaseFolder);

            var clips = new Dictionary<string, AnimationClip>
            {
                [PlayerAnimatorParams.ClipIdle] = GetOrCreateClip(PlayerAnimatorParams.ClipIdle, loop: true),
                [PlayerAnimatorParams.ClipRun] = GetOrCreateClip(PlayerAnimatorParams.ClipRun, loop: true),
                [PlayerAnimatorParams.ClipHit] = GetOrCreateClip(PlayerAnimatorParams.ClipHit, loop: false),
                [PlayerAnimatorParams.ClipDeath] = GetOrCreateClip(PlayerAnimatorParams.ClipDeath, loop: false),
                [PlayerAnimatorParams.ClipVictory] = GetOrCreateClip(PlayerAnimatorParams.ClipVictory, loop: false),
                [PlayerAnimatorParams.ClipAttack] = GetOrCreateClip(PlayerAnimatorParams.ClipAttack, loop: false),
            };
            var mask = GetOrCreateUpperBodyMask();

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null || rebuildController)
            {
                if (controller != null) AssetDatabase.DeleteAsset(ControllerPath);
                controller = CreateController(clips, mask);
            }

            BuildClassOverrides(controller);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Animation] Base controller ready: {ControllerPath} (placeholder clips are empty until real animations are added).", controller);
            return controller;
        }

        private static AnimatorController CreateController(Dictionary<string, AnimationClip> clips, AvatarMask mask)
        {
            var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter(PlayerAnimatorParams.Speed, AnimatorControllerParameterType.Float);
            controller.AddParameter(PlayerAnimatorParams.AttackSpeed, AnimatorControllerParameterType.Float);
            controller.AddParameter(PlayerAnimatorParams.Attack, AnimatorControllerParameterType.Trigger);
            controller.AddParameter(PlayerAnimatorParams.Hit, AnimatorControllerParameterType.Trigger);
            controller.AddParameter(PlayerAnimatorParams.Dead, AnimatorControllerParameterType.Bool);
            controller.AddParameter(PlayerAnimatorParams.Victory, AnimatorControllerParameterType.Trigger);
            SetFloatDefault(controller, PlayerAnimatorParams.AttackSpeed, 1f);

            // ── Base layer ──
            var baseLayer = controller.layers[0];
            baseLayer.name = "Base";
            var sm = baseLayer.stateMachine;

            var locomotion = controller.CreateBlendTreeInController("Locomotion", out var tree, 0);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = PlayerAnimatorParams.Speed;
            tree.useAutomaticThresholds = false;
            tree.AddChild(clips[PlayerAnimatorParams.ClipIdle], 0f);
            tree.AddChild(clips[PlayerAnimatorParams.ClipRun], 1f);
            sm.defaultState = locomotion;

            var hit = sm.AddState("Hit");
            hit.motion = clips[PlayerAnimatorParams.ClipHit];
            var death = sm.AddState("Death");
            death.motion = clips[PlayerAnimatorParams.ClipDeath];
            var victory = sm.AddState("Victory");
            victory.motion = clips[PlayerAnimatorParams.ClipVictory];

            var toHit = sm.AddAnyStateTransition(hit);
            toHit.AddCondition(AnimatorConditionMode.If, 0f, PlayerAnimatorParams.Hit);
            toHit.AddCondition(AnimatorConditionMode.IfNot, 0f, PlayerAnimatorParams.Dead);
            Quick(toHit, 0.05f);
            ExitAfterClip(hit.AddTransition(locomotion));

            var toDeath = sm.AddAnyStateTransition(death);
            toDeath.AddCondition(AnimatorConditionMode.If, 0f, PlayerAnimatorParams.Dead);
            toDeath.canTransitionToSelf = false;
            Quick(toDeath, 0.1f);
            var revive = death.AddTransition(locomotion);
            revive.AddCondition(AnimatorConditionMode.IfNot, 0f, PlayerAnimatorParams.Dead);
            Quick(revive, 0.15f);

            var toVictory = sm.AddAnyStateTransition(victory);
            toVictory.AddCondition(AnimatorConditionMode.If, 0f, PlayerAnimatorParams.Victory);
            toVictory.AddCondition(AnimatorConditionMode.IfNot, 0f, PlayerAnimatorParams.Dead);
            Quick(toVictory, 0.1f);
            ExitAfterClip(victory.AddTransition(locomotion));

            var layers = controller.layers;
            layers[0] = baseLayer;
            controller.layers = layers;

            // ── Upper-body attack layer (ranged classes keep running while shooting, GDD 3.3) ──
            controller.AddLayer("UpperBody");
            layers = controller.layers;
            var upper = layers[PlayerAnimatorParams.UpperBodyLayer];
            upper.defaultWeight = 1f;
            upper.avatarMask = mask;
            upper.blendingMode = AnimatorLayerBlendingMode.Override;
            var usm = upper.stateMachine;
            var empty = usm.AddState("Empty");
            usm.defaultState = empty;
            var attack = usm.AddState("Attack");
            attack.motion = clips[PlayerAnimatorParams.ClipAttack];
            attack.speedParameterActive = true;
            attack.speedParameter = PlayerAnimatorParams.AttackSpeed;
            var toAttack = usm.AddAnyStateTransition(attack);
            toAttack.AddCondition(AnimatorConditionMode.If, 0f, PlayerAnimatorParams.Attack);
            toAttack.AddCondition(AnimatorConditionMode.IfNot, 0f, PlayerAnimatorParams.Dead);
            toAttack.canTransitionToSelf = true;
            Quick(toAttack, 0.05f);
            ExitAfterClip(attack.AddTransition(empty));
            controller.layers = layers;

            EditorUtility.SetDirty(controller);
            return controller;
        }

        /// <summary>One override controller per class in Art/Animations/&lt;ClassId&gt;/, assigned to the ClassDefinition.</summary>
        private static void BuildClassOverrides(AnimatorController controller)
        {
            var db = AssetDatabase.LoadAssetAtPath<CharacterDatabase>(CharacterDataBuilder.DatabasePath);
            if (db == null)
            {
                Debug.LogWarning("[Animation] CharacterDatabase not found; class overrides skipped. Run 'Build Character Data' first.");
                return;
            }

            foreach (var cls in db.Classes)
            {
                if (cls == null || string.IsNullOrEmpty(cls.Id)) continue;
                string folder = $"{ClassFolderRoot}/{Capitalize(cls.Id)}";
                ProjectSetup.CreateFolderRecursive(folder);
                string path = $"{folder}/AOC_{cls.Id}.overrideController";

                var aoc = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(path);
                if (aoc == null)
                {
                    aoc = new AnimatorOverrideController(controller) { name = "AOC_" + cls.Id };
                    AssetDatabase.CreateAsset(aoc, path);
                }
                else if (aoc.runtimeAnimatorController != controller)
                {
                    // Base was rebuilt: keep overrides whose placeholder names still exist.
                    var kept = new List<KeyValuePair<AnimationClip, AnimationClip>>();
                    aoc.GetOverrides(kept);
                    aoc.runtimeAnimatorController = controller;
                    var fresh = new List<KeyValuePair<AnimationClip, AnimationClip>>();
                    aoc.GetOverrides(fresh);
                    for (int i = 0; i < fresh.Count; i++)
                        foreach (var old in kept)
                            if (old.Key != null && old.Value != null && old.Key.name == fresh[i].Key.name)
                                fresh[i] = new KeyValuePair<AnimationClip, AnimationClip>(fresh[i].Key, old.Value);
                    aoc.ApplyOverrides(fresh);
                    EditorUtility.SetDirty(aoc);
                }

                var so = new SerializedObject(cls);
                so.FindProperty("_animatorOverride").objectReferenceValue = aoc;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static AnimationClip GetOrCreateClip(string name, bool loop)
        {
            string path = $"{BaseFolder}/{name}.anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip != null) return clip;
            clip = new AnimationClip { name = name };
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }

        private static AvatarMask GetOrCreateUpperBodyMask()
        {
            var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(UpperBodyMaskPath);
            if (mask != null) return mask;
            mask = new AvatarMask { name = "AM_UpperBody" };
            for (var part = AvatarMaskBodyPart.Root; part < AvatarMaskBodyPart.LastBodyPart; part++)
            {
                bool upper = part == AvatarMaskBodyPart.Body || part == AvatarMaskBodyPart.Head ||
                             part == AvatarMaskBodyPart.LeftArm || part == AvatarMaskBodyPart.RightArm ||
                             part == AvatarMaskBodyPart.LeftFingers || part == AvatarMaskBodyPart.RightFingers ||
                             part == AvatarMaskBodyPart.LeftHandIK || part == AvatarMaskBodyPart.RightHandIK;
                mask.SetHumanoidBodyPartActive(part, upper);
            }
            AssetDatabase.CreateAsset(mask, UpperBodyMaskPath);
            return mask;
        }

        private static void Quick(AnimatorStateTransition t, float duration)
        {
            t.hasExitTime = false;
            t.duration = duration;
        }

        private static void ExitAfterClip(AnimatorStateTransition t)
        {
            t.hasExitTime = true;
            t.exitTime = 0.9f;
            t.duration = 0.1f;
        }

        private static void SetFloatDefault(AnimatorController controller, string name, float value)
        {
            var ps = controller.parameters;
            for (int i = 0; i < ps.Length; i++)
                if (ps[i].name == name) ps[i].defaultFloat = value;
            controller.parameters = ps;
        }

        private static string Capitalize(string id) =>
            string.IsNullOrEmpty(id) ? id : char.ToUpperInvariant(id[0]) + id.Substring(1);
    }
}
