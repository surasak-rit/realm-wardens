using System.Collections.Generic;
using System.IO;
using System.Text;
using RealmWardens.Creation;
using RealmWardens.Data;
using RealmWardens.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace RealmWardens.EditorTools
{
    /// <summary>
    /// Tools → RealmWardens → Diagnose Setup: checks the data asset, the scenes and their wiring, and
    /// prints every problem with the menu that fixes it. Read-only: changes nothing.
    /// </summary>
    public static class SetupDiagnostics
    {
        [MenuItem("Tools/RealmWardens/Diagnose Setup", priority = 1)]
        public static void Run()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var problems = new List<string>();
            var report = new StringBuilder("[Diagnose] Realm Wardens setup report\n");

            // 1. Character database asset
            string dbPath = CharacterDatabase.DefaultAssetPath;
            var db = AssetDatabase.LoadAssetAtPath<CharacterDatabase>(dbPath);
            if (db == null)
            {
                if (File.Exists(dbPath))
                    problems.Add($"{dbPath} exists but is not a CharacterDatabase (its script reference is broken — usually " +
                                 "because script .meta files were regenerated after copying files). Fix: Data → Reset Character Data to Defaults, then Setup → 3. Build Scenes.");
                else
                    problems.Add($"{dbPath} does not exist. Fix: Data → Build Character Data, then Setup → 3. Build Scenes.");
            }
            else
            {
                report.AppendLine($"  OK  Character database: {db.Races.Count} races, {db.Classes.Count} classes, {db.Parts.Count} parts");
                foreach (var p in db.Validate()) problems.Add("Data: " + p + "  Fix: Data → Reset Character Data to Defaults.");
            }

            // 2. Build settings
            var inBuild = new HashSet<string>();
            foreach (var s in EditorBuildSettings.scenes) if (s.enabled) inBuild.Add(s.path);
            var scenes = new[] { SceneBuilder.BootScenePath, CreationSceneBuilder.ScenePath, SceneBuilder.SandboxScenePath };
            for (int i = 0; i < scenes.Length; i++)
            {
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenes[i]) == null)
                    problems.Add($"Scene missing: {scenes[i]}. Fix: Setup → 3. Build Scenes.");
                else if (!inBuild.Contains(scenes[i]))
                    problems.Add($"Scene not in Build Settings: {scenes[i]}. Fix: Setup → 3. Build Scenes.");
            }
            if (EditorBuildSettings.scenes.Length > 0 && EditorBuildSettings.scenes[0].path != SceneBuilder.BootScenePath)
                problems.Add("Boot is not the first scene in Build Settings. Fix: Setup → 3. Build Scenes.");

            // Combat data (Phase 3): every class needs a basic attack, the scene needs tuning.
            if (db != null)
                foreach (var cls in db.Classes)
                    if (cls != null && cls.BasicAttack == null)
                        problems.Add($"Class '{cls.Id}' has no basic attack (it cannot fight). Fix: Data → Build Combat Data, then Setup → 3. Build Scenes.");
            if (AssetDatabase.LoadAssetAtPath<RealmWardens.Combat.CombatTuning>(CombatDataBuilder.TuningPath) == null)
                problems.Add($"{CombatDataBuilder.TuningPath} does not exist. Fix: Data → Build Combat Data, then Setup → 3. Build Scenes.");

            // 3. Render pipeline (missing URP asset → Built-in renderer → every material is magenta)
            if (GraphicsSettings.defaultRenderPipeline == null)
                problems.Add("Graphics → Default Render Pipeline is not set (materials render pink/magenta). Fix: Setup → Fix Pink Materials.");
            else
                report.AppendLine($"  OK  Default render pipeline: {AssetDatabase.GetAssetPath(GraphicsSettings.defaultRenderPipeline)}");
            if (QualitySettings.renderPipeline == null && GraphicsSettings.defaultRenderPipeline == null)
                problems.Add($"Quality level '{QualitySettings.names[QualitySettings.GetQualityLevel()]}' has no render pipeline asset. Fix: Setup → Fix Pink Materials.");

            // 4. Scene wiring (opened additively, then closed)
            CheckScene<CharacterCreationController>(CreationSceneBuilder.ScenePath, db, problems, report);
            CheckScene<PlayerCharacterLoader>(SceneBuilder.SandboxScenePath, db, problems, report);
            CheckSceneField<RealmWardens.Combat.CombatServices>(SceneBuilder.SandboxScenePath, "_tuning", problems, report);

            if (problems.Count == 0)
            {
                report.AppendLine("  All checks passed.");
                Debug.Log(report.ToString());
            }
            else
            {
                foreach (var p in problems) report.AppendLine("  ✗ " + p);
                Debug.LogError(report.ToString());
            }
        }

        private static void CheckSceneField<T>(string path, string field, List<string> problems, StringBuilder report)
            where T : MonoBehaviour
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null) return;
            var already = SceneManager.GetSceneByPath(path);
            bool openedHere = !already.isLoaded;
            var scene = openedHere ? EditorSceneManager.OpenScene(path, OpenSceneMode.Additive) : already;
            try
            {
                string name = Path.GetFileNameWithoutExtension(path);
                T component = null;
                foreach (var root in scene.GetRootGameObjects())
                    if (component == null) component = root.GetComponentInChildren<T>(true);
                if (component == null)
                    problems.Add($"{name}: no {typeof(T).Name} found. Fix: Setup → 3. Build Scenes.");
                else if (new SerializedObject(component).FindProperty(field)?.objectReferenceValue == null)
                    problems.Add($"{name}: {typeof(T).Name}.{field} is not assigned. Fix: Setup → 3. Build Scenes.");
                else
                    report.AppendLine($"  OK  {name}: {typeof(T).Name}.{field} assigned");
            }
            finally
            {
                if (openedHere) EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static void CheckScene<T>(string path, CharacterDatabase expected, List<string> problems, StringBuilder report)
            where T : MonoBehaviour
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null) return;
            var already = SceneManager.GetSceneByPath(path);
            bool openedHere = !already.isLoaded;
            var scene = openedHere ? EditorSceneManager.OpenScene(path, OpenSceneMode.Additive) : already;
            try
            {
                int missingScripts = 0;
                T component = null;
                foreach (var root in scene.GetRootGameObjects())
                {
                    foreach (var t in root.GetComponentsInChildren<Transform>(true))
                        missingScripts += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                    if (component == null) component = root.GetComponentInChildren<T>(true);
                }

                string name = Path.GetFileNameWithoutExtension(path);
                if (missingScripts > 0)
                    problems.Add($"{name}: {missingScripts} component(s) with a missing script (script GUIDs changed). Fix: Setup → 3. Build Scenes.");
                if (component == null)
                {
                    problems.Add($"{name}: no {typeof(T).Name} found. Fix: Setup → 3. Build Scenes.");
                    return;
                }

                var assigned = new SerializedObject(component).FindProperty("_database")?.objectReferenceValue;
                if (assigned == null)
                    problems.Add($"{name}: {typeof(T).Name}._database is not assigned. Fix: Setup → 3. Build Scenes (after the database exists).");
                else if (expected != null && assigned != expected)
                    problems.Add($"{name}: {typeof(T).Name} uses '{AssetDatabase.GetAssetPath(assigned)}', not {CharacterDatabase.DefaultAssetPath}. Fix: Setup → 3. Build Scenes.");
                else
                    report.AppendLine($"  OK  {name}: {typeof(T).Name} wired to the database");
            }
            finally
            {
                if (openedHere) EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
