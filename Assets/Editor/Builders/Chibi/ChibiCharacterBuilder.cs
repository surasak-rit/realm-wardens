using System.Collections.Generic;
using System.Text;
using RealmWardens.Character;
using RealmWardens.Core.Chibi;
using RealmWardens.Data;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace RealmWardens.EditorTools
{
    /// <summary>
    /// Generates chibi characters entirely from code (CharacterArt-Chibi 10–12, MVP Phase C1): mesh assets (no FBX),
    /// skeleton, Humanoid Avatar, prefab, ChibiToon material and placeholder clips. Idempotent: rebuilding refills the
    /// same assets, so GUIDs and references survive. Race measurements come from Data/RaceBodySpecs.
    /// </summary>
    public static class ChibiCharacterBuilder
    {
        private const string MenuRoot = "Tools/RealmWardens/Build/Chibi Characters/";
        public const string ArtRoot = ProjectSetup.Root + "/Art/Characters";
        public const string PrefabRoot = ProjectSetup.Root + "/Prefabs/Characters";
        public const string SpecFolder = ProjectSetup.Root + "/Data/RaceBodySpecs";
        public const string MaterialPath = ProjectSetup.Root + "/Art/Materials/ChibiToon.mat";
        public const string ShaderName = "RealmWardens/ChibiToon";
        private const string RaceAssetFolder = ProjectSetup.Root + "/Data/Races";

        /// <summary>Phase C1 builds Human Build A only; later phases add races and builds here.</summary>
        private static readonly (string race, BodyBuild build)[] Targets = { ("human", BodyBuild.A) };

        private static readonly string[] RaceIds = { "human", "elf", "dwarf", "orc" };

        [MenuItem(MenuRoot + "Build All", priority = 60)]
        public static void BuildAllMenu()
        {
            var built = BuildAll();
            if (built.Count > 0) Selection.activeObject = built[0];
            ValidateMenu();
        }

        [MenuItem(MenuRoot + "Validate", priority = 61)]
        public static void ValidateMenu()
        {
            var report = new StringBuilder("[Chibi] Validation\n");
            bool ok = true;
            foreach (var (race, build) in Targets) ok &= Validate(race, build, report);
            if (ok) Debug.Log(report.ToString());
            else Debug.LogError(report.ToString());
        }

        [MenuItem(MenuRoot + "Use Chibi Human In Game", priority = 80)]
        public static void UseInGameMenu()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath("human", BodyBuild.A));
            if (prefab == null)
            {
                Debug.LogError("[Chibi] Chibi human prefab not found. Run Build All first.");
                return;
            }
            SetRacePrefab("human", prefab);
        }

        [MenuItem(MenuRoot + "Revert Human To Placeholder Rig", priority = 81)]
        public static void RevertMenu() => SetRacePrefab("human", null);

        public static List<GameObject> BuildAll()
        {
            ProjectSetup.CreateFolderRecursive(ArtRoot);
            ProjectSetup.CreateFolderRecursive(PrefabRoot);
            ProjectSetup.CreateFolderRecursive(SpecFolder);
            ProjectSetup.CreateFolderRecursive(ChibiClipBuilder.Folder);

            var specs = EnsureSpecs();
            var material = EnsureMaterial();
            if (AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(AnimatorBuilder.ControllerPath) == null)
                AnimatorBuilder.Build(rebuildController: false);

            var prefabs = new List<GameObject>();
            bool clipsBuilt = false;
            foreach (var (race, build) in Targets)
            {
                if (!specs.TryGetValue(race, out var specAsset))
                {
                    Debug.LogError($"[Chibi] No body spec for race '{race}'.");
                    continue;
                }
                var prefab = BuildCharacter(specAsset.For(build), material, ref clipsBuilt);
                if (prefab != null) prefabs.Add(prefab);
            }
            ChibiClipBuilder.AssignToClassOverrides();
            AssetDatabase.SaveAssets();
            return prefabs;
        }

        public static string PrefabPath(string race, BodyBuild build) => $"{PrefabRoot}/Chibi_{Cap(race)}_{build}.prefab";
        private static string AvatarPath(string race, BodyBuild build) => $"{ArtRoot}/{Cap(race)}/{Cap(race)}_{build}_Avatar.asset";
        private static string MeshPath(string race, BodyBuild build, string part) => $"{ArtRoot}/{Cap(race)}/Meshes/Chibi_{race}_{build}_{part}.asset";

        // ───────────────────────── Character ─────────────────────────

        private static GameObject BuildCharacter(ChibiBodySpec spec, Material material, ref bool clipsBuilt)
        {
            string race = spec.raceId;
            ProjectSetup.CreateFolderRecursive($"{ArtRoot}/{Cap(race)}/Meshes");
            var rootName = $"Chibi_{Cap(race)}_{spec.build}";
            var root = new GameObject(rootName);
            try
            {
                var bonePoses = ChibiSkeleton.Bones(spec);
                var bones = CreateSkeleton(root.transform, bonePoses);
                var byName = new Dictionary<string, Transform>();
                foreach (var b in bones) byName[b.name] = b;
                var sockets = CreateSockets(spec, byName);

                var renderers = new List<SkinnedMeshRenderer>();
                foreach (var part in ChibiCharacterRecipe.Build(spec))
                {
                    var mesh = WriteMesh(MeshPath(race, spec.build, part.Id), part.Mesh, root.transform, bones);
                    renderers.Add(CreateRenderer(root.transform, "Mesh_" + part.Id, mesh, material, bones, byName[ChibiBones.Hips]));
                }

                var avatar = BuildAvatar(root, AvatarPath(race, spec.build));
                var animator = root.AddComponent<Animator>();
                animator.avatar = avatar;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

                if (!clipsBuilt && avatar != null && avatar.isHuman)
                {
                    ChibiClipBuilder.BuildClips(root, avatar, bonePoses, byName, spec);
                    clipsBuilt = true;
                }
                animator.runtimeAnimatorController = ChibiClipBuilder.EnsureDefaultOverride();

                var rig = root.AddComponent<ChibiRig>();
                rig.EditorInit(race, spec.build, renderers.ToArray(), sockets.ToArray(), byName[ChibiBones.FaceRig],
                    FindIn(sockets, ChibiBones.WeaponAnchorRight), FindIn(sockets, ChibiBones.WeaponAnchorLeft));
                var face = root.AddComponent<FaceRigController>();
                face.FaceRig = byName[ChibiBones.FaceRig];

                var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath(race, spec.build), out bool saved);
                if (!saved) Debug.LogError($"[Chibi] Could not save prefab {PrefabPath(race, spec.build)}.");
                else Debug.Log($"[Chibi] Built {PrefabPath(race, spec.build)}", prefab);
                return prefab;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static Transform[] CreateSkeleton(Transform root, BonePose[] poses)
        {
            var result = new Transform[poses.Length];
            for (int i = 0; i < poses.Length; i++)
            {
                var t = new GameObject(poses[i].Name).transform;
                Transform parent = root;
                if (poses[i].Parent != null)
                    parent = result[ChibiSkeleton.IndexOf(poses, poses[i].Parent)];
                t.SetParent(parent, false);
                t.position = U(poses[i].Position);
                t.rotation = Quaternion.identity;
                result[i] = t;
            }
            return result;
        }

        private static List<Transform> CreateSockets(ChibiBodySpec spec, Dictionary<string, Transform> bones)
        {
            var list = new List<Transform>();
            foreach (var s in ChibiSkeleton.Sockets(spec))
            {
                var t = new GameObject(s.Name).transform;
                t.SetParent(s.Parent != null ? bones[s.Parent] : bones[ChibiBones.Rig], false);
                t.position = U(s.Position);
                // Weapon anchors reproduce the old placeholder hand frame once the arm hangs down.
                // Hand sockets (CharacterArt-Chibi 4): weapon +Z along world up, +Y along world forward in T-pose.
                if (s.Name == ChibiBones.SocketRightHand || s.Name == ChibiBones.SocketLeftHand)
                    t.rotation = Quaternion.LookRotation(Vector3.up, Vector3.forward);
                else if (s.Name == ChibiBones.WeaponAnchorRight) t.localRotation = Quaternion.Euler(0f, 0f, 90f);
                else if (s.Name == ChibiBones.WeaponAnchorLeft) t.localRotation = Quaternion.Euler(0f, 0f, -90f);
                list.Add(t);
            }
            return list;
        }

        private static Mesh WriteMesh(string path, MeshData data, Transform root, Transform[] bones)
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool created = mesh == null;
            if (created) mesh = new Mesh();
            mesh.Clear();
            mesh.name = System.IO.Path.GetFileNameWithoutExtension(path);
            mesh.indexFormat = data.VertexCount > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;

            int n = data.VertexCount;
            var verts = new Vector3[n];
            var normals = new Vector3[n];
            var colors = new Color[n];
            var ao = new List<Vector2>(n);
            var weights = new BoneWeight[n];
            for (int i = 0; i < n; i++)
            {
                verts[i] = U(data.Positions[i]);
                normals[i] = U(data.Normals[i]);
                var c = data.Colors[i];
                colors[i] = new Color(c.X, c.Y, c.Z, c.W);
                ao.Add(new Vector2(data.Occlusion[i], 0f));
                var w = data.Weights[i];
                weights[i] = new BoneWeight { boneIndex0 = w.Bone0, weight0 = w.Weight0, boneIndex1 = w.Bone1, weight1 = w.Weight1 };
            }
            mesh.vertices = verts;
            mesh.normals = normals;
            mesh.colors = colors;
            mesh.SetUVs(1, ao);
            mesh.SetTriangles(data.Triangles, 0);
            mesh.boneWeights = weights;
            var bind = new Matrix4x4[bones.Length];
            for (int i = 0; i < bones.Length; i++) bind[i] = bones[i].worldToLocalMatrix * root.localToWorldMatrix;
            mesh.bindposes = bind;
            mesh.RecalculateBounds();
            mesh.UploadMeshData(false); // stay readable: ChibiRig bakes colors at runtime

            if (created) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static SkinnedMeshRenderer CreateRenderer(Transform root, string name, Mesh mesh, Material material,
            Transform[] bones, Transform hips)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            var smr = go.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = mesh;
            smr.sharedMaterial = material;
            smr.bones = bones;
            smr.rootBone = hips;
            smr.quality = SkinQuality.Bone2;
            smr.updateWhenOffscreen = false;
            smr.skinnedMotionVectors = false;
            smr.shadowCastingMode = ShadowCastingMode.On;
            var b = mesh.bounds;
            smr.localBounds = new Bounds(b.center - hips.position, b.size * 1.3f);
            return smr;
        }

        // ───────────────────────── Avatar ─────────────────────────

        private static readonly (string human, string bone)[] HumanMap = BuildHumanMap();

        private static (string, string)[] BuildHumanMap()
        {
            var list = new List<(string, string)>
            {
                ("Hips", ChibiBones.Hips), ("Spine", ChibiBones.Spine), ("Chest", ChibiBones.Spine1),
                ("UpperChest", ChibiBones.Spine2), ("Neck", ChibiBones.Neck), ("Head", ChibiBones.Head),
            };
            foreach (var side in new[] { Side.Left, Side.Right })
            {
                string p = side.Prefix();
                list.Add((p + "Shoulder", ChibiBones.Shoulder(side)));
                list.Add((p + "UpperArm", ChibiBones.Arm(side)));
                list.Add((p + "LowerArm", ChibiBones.ForeArm(side)));
                list.Add((p + "Hand", ChibiBones.Hand(side)));
                list.Add((p + "UpperLeg", ChibiBones.UpLeg(side)));
                list.Add((p + "LowerLeg", ChibiBones.Leg(side)));
                list.Add((p + "Foot", ChibiBones.Foot(side)));
                list.Add((p + "Toes", ChibiBones.ToeBase(side)));
            }
            // Thumbs are not mapped: one-bone mitten thumbs cannot form a Humanoid finger chain.
            return list.ToArray();
        }

        private static Avatar BuildAvatar(GameObject root, string path)
        {
            var human = new List<HumanBone>();
            foreach (var (h, b) in HumanMap)
            {
                var hb = new HumanBone { humanName = h, boneName = b };
                hb.limit.useDefaultValues = true;
                human.Add(hb);
            }
            var skeleton = new List<SkeletonBone>();
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.GetComponent<SkinnedMeshRenderer>() != null) continue;
                skeleton.Add(new SkeletonBone
                {
                    name = t.name, position = t.localPosition, rotation = t.localRotation, scale = t.localScale,
                });
            }
            var desc = new HumanDescription
            {
                human = human.ToArray(),
                skeleton = skeleton.ToArray(),
                upperArmTwist = 0.5f,
                lowerArmTwist = 0.5f,
                upperLegTwist = 0.5f,
                lowerLegTwist = 0.5f,
                armStretch = 0.05f,
                legStretch = 0.05f,
                feetSpacing = 0f,
                hasTranslationDoF = false,
            };
            var avatar = AvatarBuilder.BuildHumanAvatar(root, desc);
            avatar.name = System.IO.Path.GetFileNameWithoutExtension(path);
            if (!avatar.isValid || !avatar.isHuman)
            {
                Debug.LogError($"[Chibi] Avatar for {root.name} is not a valid Humanoid (isValid={avatar.isValid}, isHuman={avatar.isHuman}).");
                return avatar;
            }
            var existing = AssetDatabase.LoadAssetAtPath<Avatar>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(avatar, existing);
                existing.name = avatar.name;
                EditorUtility.SetDirty(existing);
                Object.DestroyImmediate(avatar);
                return existing;
            }
            AssetDatabase.CreateAsset(avatar, path);
            return avatar;
        }

        // ───────────────────────── Data / material ─────────────────────────

        private static Dictionary<string, RaceBodySpec> EnsureSpecs()
        {
            var map = new Dictionary<string, RaceBodySpec>();
            foreach (var id in RaceIds)
            {
                string path = $"{SpecFolder}/BodySpec_{id}.asset";
                var asset = AssetDatabase.LoadAssetAtPath<RaceBodySpec>(path);
                if (asset == null)
                {
                    asset = ScriptableObject.CreateInstance<RaceBodySpec>();
                    asset.EditorInit(ChibiBodySpec.ForRace(id));
                    AssetDatabase.CreateAsset(asset, path);
                }
                map[id] = asset;
            }
            return map;
        }

        private static Material EnsureMaterial()
        {
            var shader = Shader.Find(ShaderName);
            if (shader == null)
                Debug.LogError($"[Chibi] Shader '{ShaderName}' not found (did it compile?). Using URP Unlit; vertex colors will not show.");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (mat == null)
            {
                ProjectSetup.CreateFolderRecursive(System.IO.Path.GetDirectoryName(MaterialPath).Replace('\\', '/'));
                mat = new Material(shader != null ? shader : Shader.Find("Universal Render Pipeline/Unlit")) { name = "ChibiToon" };
                mat.enableInstancing = true;
                AssetDatabase.CreateAsset(mat, MaterialPath);
            }
            else if (shader != null && mat.shader != shader)
            {
                mat.shader = shader;
                EditorUtility.SetDirty(mat);
            }
            return mat;
        }

        private static void SetRacePrefab(string raceId, GameObject prefab)
        {
            var db = AssetDatabase.LoadAssetAtPath<CharacterDatabase>(CharacterDataBuilder.DatabasePath);
            var race = db != null ? db.GetRace(raceId) : AssetDatabase.LoadAssetAtPath<RaceDefinition>($"{RaceAssetFolder}/Race_{raceId}.asset");
            if (race == null)
            {
                Debug.LogError($"[Chibi] Race '{raceId}' not found. Run Build Character Data first.");
                return;
            }
            var so = new SerializedObject(race);
            so.FindProperty("_rigPrefab").objectReferenceValue = prefab;
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            Debug.Log(prefab != null
                ? $"[Chibi] Race '{raceId}' now uses {AssetDatabase.GetAssetPath(prefab)}. Press Play in Sandbox to try it."
                : $"[Chibi] Race '{raceId}' is back on the primitive placeholder rig.", race);
        }

        // ───────────────────────── Validation ─────────────────────────

        private static bool Validate(string race, BodyBuild build, StringBuilder report)
        {
            bool ok = true;
            void Check(bool pass, string what)
            {
                report.AppendLine((pass ? "  ✓ " : "  ✗ ") + what);
                ok &= pass;
            }

            string path = PrefabPath(race, build);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            report.AppendLine($"{race} {build}: {path}");
            Check(prefab != null, "prefab exists (run Build All)");
            if (prefab == null) return false;

            var animator = prefab.GetComponent<Animator>();
            var avatar = animator != null ? animator.avatar : null;
            Check(avatar != null && avatar.isValid && avatar.isHuman, "Animator avatar is a valid Humanoid (avatar.isHuman)");
            Check(animator != null && animator.runtimeAnimatorController != null, "Animator has a controller");

            int tris = 0;
            float top = float.MinValue, bottom = float.MaxValue, headTop = float.MinValue;
            bool materialOk = true, weightsOk = true;
            foreach (var smr in prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mesh = smr.sharedMesh;
                if (mesh == null) { Check(false, smr.name + " has a mesh"); continue; }
                tris += mesh.triangles.Length / 3;
                top = Mathf.Max(top, mesh.bounds.max.y);
                bottom = Mathf.Min(bottom, mesh.bounds.min.y);
                if (smr.name == "Mesh_" + ChibiCharacterRecipe.HeadId) headTop = mesh.bounds.max.y;
                materialOk &= smr.sharedMaterial != null && smr.sharedMaterial.shader != null && smr.sharedMaterial.shader.name == ShaderName;
                weightsOk &= smr.quality == SkinQuality.Bone2 && mesh.bindposes.Length == smr.bones.Length && mesh.isReadable;
            }
            Check(tris > 0 && tris <= ChibiCharacterRecipe.TriangleBudget, $"triangles {tris} ≤ {ChibiCharacterRecipe.TriangleBudget}");
            Check(materialOk, $"all parts use {ShaderName}");
            Check(weightsOk, "2-bone skinning, bindposes match bones, meshes readable");

            var rig = prefab.GetComponent<ChibiRig>();
            var spec = rig != null ? ChibiBodySpec.ForRace(race) : null;
            var specAsset = AssetDatabase.LoadAssetAtPath<RaceBodySpec>($"{SpecFolder}/BodySpec_{race}.asset");
            if (specAsset != null) spec = specAsset.For(build);
            if (spec != null)
            {
                float tol = spec.totalH * ChibiCharacterRecipe.HeightTolerance;
                Check(Mathf.Abs(headTop - spec.totalH) <= tol, $"head top {headTop:F3} m ≈ totalH {spec.totalH:F3} m (±3%)");
                Check(Mathf.Abs(bottom) <= 0.01f, $"feet on the ground (min y {bottom:F3})");
            }
            Check(rig != null && rig.FaceRig != null && rig.WeaponAnchorRight != null, "ChibiRig with FaceRig + weapon anchors");
            foreach (var socket in ChibiBones.AllSockets)
                if (rig != null && rig.GetSocket(socket) == null) Check(false, "socket " + socket);
            Check(prefab.GetComponent<FaceRigController>() != null, "FaceRigController (blink)");
            foreach (var clip in ChibiClipBuilder.ClipNames)
                Check(AssetDatabase.LoadAssetAtPath<AnimationClip>($"{ChibiClipBuilder.Folder}/{clip}.anim") != null, "clip " + clip);
            return ok;
        }

        // ───────────────────────── helpers ─────────────────────────

        private static Transform FindIn(List<Transform> list, string name)
        {
            foreach (var t in list) if (t.name == name) return t;
            return null;
        }

        internal static Vector3 U(System.Numerics.Vector3 v) => new Vector3(v.X, v.Y, v.Z);

        private static string Cap(string id) => string.IsNullOrEmpty(id) ? id : char.ToUpperInvariant(id[0]) + id.Substring(1);
    }
}
