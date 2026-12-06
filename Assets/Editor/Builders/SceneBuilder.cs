using System.Collections.Generic;
using RealmWardens.Bootstrap;
using RealmWardens.Character;
using RealmWardens.Data;
using RealmWardens.Player;
using RealmWardens.Core.Randomness;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace RealmWardens.EditorTools
{
    /// <summary>
    /// Builds the Boot and Sandbox scenes from code (never edit .unity YAML by hand), then the
    /// character creation scene (<see cref="CreationSceneBuilder"/>). Re-running overwrites them.
    /// </summary>
    public static class SceneBuilder
    {
        private const string ScenesFolder = ProjectSetup.Root + "/Scenes";
        private const string MaterialsFolder = ProjectSetup.Root + "/Art/Materials";
        public const string BootScenePath = ScenesFolder + "/Boot.unity";
        public const string SandboxScenePath = ScenesFolder + "/Sandbox.unity";

        // Visual target from GDD §2
        private const float CameraPitch = 55f;
        private const float CameraFov = 38f;
        private const float CameraDistance = 24f;

        [MenuItem("Tools/RealmWardens/Setup/3. Build Scenes (Boot, Sandbox, CharacterCreation)", priority = 13)]
        public static void BuildScenes()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ProjectSetup.EnsureFolders();

            BuildBootScene();
            BuildSandboxScene();
            CreationSceneBuilder.Build(); // skipped with a dialog if TMP essentials are missing

            SyncBuildSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Scenes built. Press Play in Boot: no character → CharacterCreation, otherwise → Sandbox.");
        }

        /// <summary>Build order: Boot (index 0), CharacterCreation, Sandbox — only scenes that exist.</summary>
        public static void SyncBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>();
            foreach (var path in new[] { BootScenePath, CreationSceneBuilder.ScenePath, SandboxScenePath })
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null)
                    scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void BuildBootScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("BootSceneLoader");
            go.AddComponent<BootSceneLoader>();

            var cam = new GameObject("Boot Camera").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;

            EditorSceneManager.SaveScene(scene, BootScenePath);
        }

        private static void BuildSandboxScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Lighting: one warm directional light, bright flat ambient, short soft shadows.
            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.Soft;
            light.intensity = 1.2f;
            light.color = new Color(1f, 0.96f, 0.88f);
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.62f, 0.66f, 0.72f);
            RenderSettings.skybox = null;

            var matGround = GetOrCreateMaterial("M_Ground", new Color(0.42f, 0.62f, 0.33f));
            var matPath = GetOrCreateMaterial("M_Path", new Color(0.86f, 0.62f, 0.42f));
            var matTrunk = GetOrCreateMaterial("M_Trunk", new Color(0.45f, 0.3f, 0.2f));
            var matLeaves = GetOrCreateMaterial("M_Leaves", new Color(0.2f, 0.45f, 0.35f));
            var matStone = GetOrCreateMaterial("M_Stone", new Color(0.45f, 0.45f, 0.55f));
            var matPlayer = GetOrCreateMaterial("M_Player", new Color(0.25f, 0.55f, 0.95f));

            var env = new GameObject("Environment").transform;

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.SetParent(env);
            ground.transform.localScale = new Vector3(8f, 1f, 8f); // 80 m
            Assign(ground, matGround);

            var path = GameObject.CreatePrimitive(PrimitiveType.Cube);
            path.name = "Path";
            path.transform.SetParent(env);
            path.transform.SetPositionAndRotation(new Vector3(0f, 0.01f, 0f), Quaternion.Euler(0f, 25f, 0f));
            path.transform.localScale = new Vector3(4f, 0.02f, 80f);
            Object.DestroyImmediate(path.GetComponent<Collider>());
            Assign(path, matPath);

            // Deterministic scatter so the sandbox looks the same every rebuild.
            var rng = new SeededRandom(StableHash.Fnv1a("sandbox"));
            var trees = new GameObject("Trees").transform;
            trees.SetParent(env);
            var placed = new List<Vector3>();
            int attempts = 0;
            while (placed.Count < 40 && attempts++ < 500)
            {
                var p = new Vector3(rng.Range(-36f, 36f), 0f, rng.Range(-36f, 36f));
                if (p.magnitude < 8f) continue; // keep spawn area clear
                bool tooClose = false;
                foreach (var q in placed)
                    if ((q - p).sqrMagnitude < 9f) { tooClose = true; break; }
                if (tooClose) continue;
                placed.Add(p);
                CreateTree(trees, p, rng.Range(0.8f, 1.4f), matTrunk, matLeaves);
            }

            var walls = new GameObject("Walls").transform;
            walls.SetParent(env);
            CreateWall(walls, new Vector3(10f, 1f, 12f), new Vector3(8f, 2f, 1.5f), 10f, matStone);
            CreateWall(walls, new Vector3(-12f, 1f, 18f), new Vector3(6f, 2f, 1.5f), -20f, matStone);
            CreateWall(walls, new Vector3(4f, 1.5f, 26f), new Vector3(12f, 3f, 2f), 0f, matStone);

            // Player: built from the saved character profile (movement arrives in Phase 2).
            var db = AssetDatabase.LoadAssetAtPath<CharacterDatabase>(CharacterDataBuilder.DatabasePath);
            if (db == null) db = CharacterDataBuilder.Build(false);
            var player = new GameObject("Player");
            var appearance = player.AddComponent<CharacterAppearance>();
            appearance.PlaceholderMaterial = db.PlaceholderMaterial;
            var loader = player.AddComponent<PlayerCharacterLoader>();

            var fallback = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            fallback.name = "Fallback (no saved character)";
            fallback.transform.SetParent(player.transform, false);
            fallback.transform.localPosition = new Vector3(0f, 1f, 0f);
            Assign(fallback, matPlayer);
            fallback.SetActive(false);

            CreationSceneBuilder.Wire(loader, "_database", db);
            CreationSceneBuilder.Wire(loader, "_fallbackVisual", fallback);

            // Fixed-angle follow camera placeholder (Cinemachine replaces this in Phase 2).
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = CameraFov;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 120f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.42f, 0.62f, 0.33f);
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<UniversalAdditionalCameraData>();
            var rot = Quaternion.Euler(CameraPitch, 0f, 0f);
            camGo.transform.SetPositionAndRotation(player.transform.position + Vector3.up - rot * Vector3.forward * CameraDistance, rot);

            EditorSceneManager.SaveScene(scene, SandboxScenePath);
        }

        private static void CreateTree(Transform parent, Vector3 pos, float scale, Material trunk, Material leaves)
        {
            var root = new GameObject("Tree").transform;
            root.SetParent(parent);
            root.position = pos;
            root.localScale = Vector3.one * scale;

            var t = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            t.name = "Trunk";
            t.transform.SetParent(root, false);
            t.transform.localPosition = new Vector3(0f, 0.75f, 0f);
            t.transform.localScale = new Vector3(0.35f, 0.75f, 0.35f);
            Assign(t, trunk);

            var top = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            top.name = "Leaves";
            top.transform.SetParent(root, false);
            top.transform.localPosition = new Vector3(0f, 2.1f, 0f);
            top.transform.localScale = new Vector3(1.6f, 1.9f, 1.6f);
            Object.DestroyImmediate(top.GetComponent<Collider>());
            Assign(top, leaves);
        }

        private static void CreateWall(Transform parent, Vector3 pos, Vector3 size, float yaw, Material mat)
        {
            var w = GameObject.CreatePrimitive(PrimitiveType.Cube);
            w.name = "Wall";
            w.transform.SetParent(parent);
            w.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            w.transform.localScale = size;
            Assign(w, mat);
        }

        private static void Assign(GameObject go, Material mat)
        {
            var r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
        }

        public static Material GetOrCreateMaterial(string name, Color color)
        {
            string assetPath = $"{MaterialsFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat != null) return mat;

            var shader = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");

            mat = new Material(shader) { name = name };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            else mat.color = color;
            AssetDatabase.CreateAsset(mat, assetPath);
            return mat;
        }
    }
}
