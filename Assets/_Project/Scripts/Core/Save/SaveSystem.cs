using System;
using System.Collections.Generic;

namespace RealmWardens.Core.Save
{
    /// <summary>
    /// Loads, migrates and saves one versioned data object.
    /// Bump <c>currentVersion</c> whenever the save shape changes and add an
    /// <see cref="ISaveMigration{TData}"/> from the previous version.
    /// </summary>
    public sealed class SaveSystem<TData> where TData : class, IVersionedSave, new()
    {
        private readonly ISaveStorage _storage;
        private readonly ISerializer _serializer;
        private readonly Dictionary<int, ISaveMigration<TData>> _migrations = new Dictionary<int, ISaveMigration<TData>>();

        public string Key { get; }
        public int CurrentVersion { get; }
        public TData Data { get; private set; }

        /// <summary>False after loading a save from a newer game version, to avoid overwriting it.</summary>
        public bool CanSave { get; private set; } = true;

        public SaveSystem(ISaveStorage storage, ISerializer serializer, int currentVersion,
            string key = "save", IEnumerable<ISaveMigration<TData>> migrations = null)
        {
            if (currentVersion < 1) throw new ArgumentOutOfRangeException(nameof(currentVersion));
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _serializer = serializer ?? throw new ArgumentNullException(nameof(serializer));
            CurrentVersion = currentVersion;
            SaveKeys.Validate(key);
            Key = key;

            if (migrations != null)
            {
                foreach (var m in migrations)
                {
                    if (_migrations.ContainsKey(m.FromVersion))
                        throw new ArgumentException($"Two migrations start from version {m.FromVersion}.");
                    _migrations[m.FromVersion] = m;
                }
            }
        }

        public SaveLoadResult Load()
        {
            CanSave = true;

            if (!_storage.Exists(Key))
            {
                Data = CreateFresh();
                return SaveLoadResult.NewGame;
            }

            var raw = _storage.Read(Key);
            var data = TryDeserialize(raw);
            bool fromBackup = false;

            if (data == null)
            {
                data = TryDeserialize(_storage.ReadBackup(Key));
                if (data == null)
                {
                    // Keep the unreadable text for debugging, then start fresh.
                    if (raw != null) _storage.Write(Key + "_corrupt", raw);
                    Data = CreateFresh();
                    return SaveLoadResult.Corrupted;
                }
                fromBackup = true;
            }

            if (data.Version > CurrentVersion)
            {
                Data = null;
                CanSave = false;
                return SaveLoadResult.NewerVersion;
            }

            bool migrated = false;
            while (data.Version < CurrentVersion)
            {
                if (!_migrations.TryGetValue(data.Version, out var migration))
                    throw new InvalidOperationException($"No save migration from version {data.Version} to {data.Version + 1}.");
                migration.Apply(data);
                data.Version++;
                migrated = true;
            }

            Data = data;
            if (fromBackup) return SaveLoadResult.RestoredFromBackup;
            return migrated ? SaveLoadResult.Migrated : SaveLoadResult.Loaded;
        }

        public void Save()
        {
            if (!CanSave) throw new InvalidOperationException("Saving is blocked: the existing save is from a newer game version.");
            if (Data == null) throw new InvalidOperationException("Nothing to save. Call Load() first.");
            Data.Version = CurrentVersion;
            _storage.Write(Key, _serializer.Serialize(Data));
        }

        /// <summary>Delete the save and start fresh in memory.</summary>
        public void Reset()
        {
            _storage.Delete(Key);
            Data = CreateFresh();
            CanSave = true;
        }

        private TData CreateFresh() => new TData { Version = CurrentVersion };

        private TData TryDeserialize(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;
            try
            {
                return _serializer.Deserialize<TData>(raw);
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
