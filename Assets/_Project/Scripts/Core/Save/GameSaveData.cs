using System;

namespace RealmWardens.Core.Save
{
    /// <summary>
    /// Root save object. Public fields only (JsonUtility).
    /// Later phases add fields here: character profile (Phase 1), inventory, skills, currencies...
    /// Every shape change → bump GameBootstrap.SaveVersion and add a migration.
    /// </summary>
    [Serializable]
    public sealed class GameSaveData : IVersionedSave
    {
        public int version;
        public string createdUtc;
        public string lastSavedUtc;

        public int Version
        {
            get => version;
            set => version = value;
        }
    }
}
