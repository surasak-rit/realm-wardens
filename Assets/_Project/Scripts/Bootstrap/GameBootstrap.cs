using System;
using System.IO;
using RealmWardens.Core.Events;
using RealmWardens.Core.Character;
using RealmWardens.Core.Save;
using RealmWardens.Core.Save.Migrations;
using RealmWardens.Core.Services;
using UnityEngine;

namespace RealmWardens.Bootstrap
{
    /// <summary>Published once after core services are ready.</summary>
    public readonly struct GameBootedEvent
    {
        public readonly SaveLoadResult SaveResult;
        public GameBootedEvent(SaveLoadResult saveResult) => SaveResult = saveResult;
    }

    /// <summary>
    /// Created automatically before the first scene loads, so pressing Play in ANY scene works.
    /// Registers core services in ServiceLocator.Global:
    ///   EventBus, SaveSystem&lt;GameSaveData&gt;.
    /// </summary>
    [DefaultExecutionOrder(-10000)]
    public sealed class GameBootstrap : MonoBehaviour
    {
        /// <summary>Save schema version. To change it, bump <see cref="GameSaveData.CurrentVersion"/> and add a migration.</summary>
        public const int SaveVersion = GameSaveData.CurrentVersion;
        public const int TargetFrameRate = 60;
        public const string SaveFolderName = "saves";

        private static GameBootstrap s_instance;

        public static string SaveDirectory => Path.Combine(Application.persistentDataPath, SaveFolderName);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            // Needed when "Enter Play Mode Options" disables domain reload.
            s_instance = null;
            ServiceLocator.ResetGlobal();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void AutoCreate()
        {
            if (s_instance != null) return;
            var go = new GameObject("[GameBootstrap]");
            go.AddComponent<GameBootstrap>();
        }

        private SaveSystem<GameSaveData> _save;

        private void Awake()
        {
            if (s_instance != null && s_instance != this)
            {
                Destroy(gameObject);
                return;
            }
            s_instance = this;
            DontDestroyOnLoad(gameObject);

            Application.targetFrameRate = TargetFrameRate;
            QualitySettings.vSyncCount = 0;

            var bus = new EventBus { ErrorHandler = Debug.LogException };

            _save = new SaveSystem<GameSaveData>(
                new FileSaveStorage(SaveDirectory),
                new UnityJsonSerializer(),
                SaveVersion,
                migrations: GameSaveMigrations.All);

            SaveLoadResult result;
            try
            {
                result = _save.Load();
            }
            catch (Exception ex)
            {
                // Missing migration etc. — keep the file untouched, play on fresh data, never save over it.
                Debug.LogException(ex);
                result = SaveLoadResult.NewerVersion;
            }

            if (result == SaveLoadResult.NewerVersion)
            {
                Debug.LogError("[Bootstrap] Save file cannot be used by this build. Saving is disabled for this session.");
            }
            else
            {
                if (result == SaveLoadResult.NewGame || result == SaveLoadResult.Corrupted)
                    _save.Data.createdUtc = DateTime.UtcNow.ToString("o");
                if (_save.Data.profile == null) _save.Data.profile = new CharacterProfile();
                if (result != SaveLoadResult.Loaded)
                    Debug.Log($"[Bootstrap] Save: {result}");
            }

            var services = ServiceLocator.Global;
            services.Replace(bus);
            services.Replace(_save);

            bus.Publish(new GameBootedEvent(result));
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) SaveNow();
        }

        private void OnApplicationQuit() => SaveNow();

        /// <summary>Saves immediately if allowed. Safe to call any time.</summary>
        public static void SaveNow()
        {
            if (s_instance == null) return;
            var save = s_instance._save;
            if (save == null || !save.CanSave || save.Data == null) return;
            try
            {
                save.Data.lastSavedUtc = DateTime.UtcNow.ToString("o");
                save.Save();
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
            }
        }
    }
}
