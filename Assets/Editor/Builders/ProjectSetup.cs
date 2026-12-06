using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace RealmWardens.EditorTools
{
    /// <summary>
    /// One-click project setup. Menu: Tools/RealmWardens/Setup/...
    /// Run in order: 1 → 2 → 3 → 4 (or "Run All").
    /// </summary>
    public static class ProjectSetup
    {
        public const string Root = "Assets/_Project";

        public static readonly string[] Folders =
        {
            Root + "/Art/Characters",
            Root + "/Art/Weapons",
            Root + "/Art/Gear",
            Root + "/Art/Environment",
            Root + "/Art/Materials",
            Root + "/Art/Textures",
            Root + "/Art/Shaders",
            Root + "/Art/VFX",
            Root + "/Art/Animations",
            Root + "/Prefabs/Player",
            Root + "/Prefabs/Gear",
            Root + "/Prefabs/Enemies",
            Root + "/Prefabs/Projectiles",
            Root + "/Prefabs/UI",
            Root + "/Prefabs/Environment",
            Root + "/Scenes",
            Root + "/Data",
            Root + "/Settings/Input",
        };

        // Added without versions: Package Manager picks the version that matches this editor.
        private static readonly string[] Packages =
        {
            "com.unity.inputsystem",
            "com.unity.cinemachine",
            "com.unity.animation.rigging",
        };

        private static AddAndRemoveRequest s_packageRequest;

        [MenuItem("Tools/RealmWardens/Setup/Run All (2 → data → 3 → 1)", priority = 0)]
        public static void RunAll()
        {
            ConfigureProject();
            CharacterDataBuilder.Build(false);
            SceneBuilder.BuildScenes(); // also builds the character creation scene (step 4)
            // Packages last: installing them triggers a recompile / possible editor restart prompt.
            InstallPackages();
        }

        [MenuItem("Tools/RealmWardens/Setup/1. Install Packages", priority = 11)]
        public static void InstallPackages()
        {
            if (s_packageRequest != null && !s_packageRequest.IsCompleted)
            {
                Debug.LogWarning("[Setup] Package install already running.");
                return;
            }
            Debug.Log("[Setup] Installing: " + string.Join(", ", Packages) + " …");
            s_packageRequest = Client.AddAndRemove(Packages, null);
            EditorApplication.update += PollPackages;
        }

        private static void PollPackages()
        {
            if (s_packageRequest == null || !s_packageRequest.IsCompleted) return;
            EditorApplication.update -= PollPackages;

            if (s_packageRequest.Status == StatusCode.Success)
                Debug.Log("[Setup] Packages installed. If Unity asks to enable the new Input System backend, choose Yes (the editor restarts).");
            else
                Debug.LogError("[Setup] Package install failed: " + s_packageRequest.Error?.message);

            s_packageRequest = null;
        }

        [MenuItem("Tools/RealmWardens/Setup/2. Configure Project (Player + URP Mobile)", priority = 12)]
        public static void ConfigureProject()
        {
            EnsureFolders();

            PlayerSettings.productName = "Realm Wardens";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "com.realmwardens.game");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.realmwardens.game");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.iOS.targetOSVersionString = "15.0";
            PlayerSettings.colorSpace = ColorSpace.Linear;

            ConfigureUrpMobile();

            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Project configured: portrait, iOS 15+, URP Mobile tuned. " +
                      "Change the bundle id in Player Settings before your first TestFlight build.");
        }

        private static void ConfigureUrpMobile()
        {
            UniversalRenderPipelineAsset mobile = null;
            foreach (var guid in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!Path.GetFileName(path).ToLowerInvariant().Contains("mobile")) continue;
                mobile = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
                if (mobile != null) break;
            }

            if (mobile == null)
            {
                Debug.LogWarning("[Setup] Mobile URP asset not found. Create the project from the 'Universal 3D' template " +
                                 "(it ships Assets/Settings/Mobile_RPAsset), then run this again.");
                return;
            }

            mobile.shadowDistance = 30f;
            mobile.shadowCascadeCount = 1;
            mobile.msaaSampleCount = 2;
            mobile.supportsHDR = false;
            mobile.renderScale = 1f;
            EditorUtility.SetDirty(mobile);

            int original = QualitySettings.GetQualityLevel();
            string[] names = QualitySettings.names;
            int mobileLevel = -1;
            for (int i = 0; i < names.Length; i++)
            {
                if (!names[i].ToLowerInvariant().Contains("mobile")) continue;
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = mobile;
                mobileLevel = i;
            }
            QualitySettings.SetQualityLevel(mobileLevel >= 0 ? mobileLevel : original, false);

            Debug.Log($"[Setup] URP Mobile asset tuned: {AssetDatabase.GetAssetPath(mobile)} " +
                      (mobileLevel >= 0 ? $"(quality level '{names[mobileLevel]}' is now active in the editor)" : "(no 'Mobile' quality level found)"));
        }

        public static void EnsureFolders()
        {
            foreach (var folder in Folders) CreateFolderRecursive(folder);
        }

        public static void CreateFolderRecursive(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent)) CreateFolderRecursive(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
