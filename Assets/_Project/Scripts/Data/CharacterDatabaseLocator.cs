using UnityEngine;

namespace RealmWardens.Data
{
    /// <summary>
    /// Returns the scene's assigned <see cref="CharacterDatabase"/>. In the Editor, if the reference was
    /// lost (e.g. scene built before the data, or script GUIDs changed after copying files), it falls back
    /// to the asset at <see cref="CharacterDatabase.DefaultAssetPath"/> and warns, so play-testing keeps working.
    /// Builds never fall back: rebuild the scene with Tools → RealmWardens → Setup.
    /// </summary>
    public static class CharacterDatabaseLocator
    {
        public static CharacterDatabase Resolve(CharacterDatabase assigned, Object context)
        {
            if (assigned != null) return assigned;
#if UNITY_EDITOR
            var loaded = UnityEditor.AssetDatabase.LoadAssetAtPath<CharacterDatabase>(CharacterDatabase.DefaultAssetPath);
            if (loaded != null)
            {
                Debug.LogWarning($"[Data] CharacterDatabase was not assigned on '{(context != null ? context.name : "?")}'; " +
                                 $"loaded {CharacterDatabase.DefaultAssetPath} instead (Editor only). " +
                                 "Run Tools → RealmWardens → Diagnose Setup, then rebuild the scenes.", context);
                return loaded;
            }
#endif
            Debug.LogError("[Data] CharacterDatabase is not assigned and could not be found. " +
                           "Run Tools → RealmWardens → Data → Build Character Data, then Setup → 3. Build Scenes. " +
                           "Tools → RealmWardens → Diagnose Setup explains what is wrong.", context);
            return null;
        }
    }
}
