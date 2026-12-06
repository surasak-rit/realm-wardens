namespace RealmWardens.Core.Save
{
    /// <summary>Turns save data into text and back (Unity: JsonUtility).</summary>
    public interface ISerializer
    {
        string Serialize<T>(T value);
        T Deserialize<T>(string data);
    }

    /// <summary>Where save text is kept (file, memory, cloud later).</summary>
    public interface ISaveStorage
    {
        bool Exists(string key);
        string Read(string key);
        /// <summary>Returns the previous good copy, or null if there is none.</summary>
        string ReadBackup(string key);
        void Write(string key, string data);
        void Delete(string key);
    }

    /// <summary>Save data carries its schema version so old saves can be migrated.</summary>
    public interface IVersionedSave
    {
        int Version { get; set; }
    }

    /// <summary>Upgrades save data from <see cref="FromVersion"/> to FromVersion + 1.</summary>
    public interface ISaveMigration<in TData>
    {
        int FromVersion { get; }
        void Apply(TData data);
    }

    public enum SaveLoadResult
    {
        /// <summary>No save existed; fresh data was created.</summary>
        NewGame,
        Loaded,
        /// <summary>Loaded an older version and upgraded it.</summary>
        Migrated,
        /// <summary>The main file was unreadable; the backup was used.</summary>
        RestoredFromBackup,
        /// <summary>Main and backup were unreadable; a copy was kept and fresh data created.</summary>
        Corrupted,
        /// <summary>The save is from a newer game version. Data is not loaded and saving is blocked.</summary>
        NewerVersion
    }
}
