using System;
using RealmWardens.Core.Character;

namespace RealmWardens.Core.Save
{
    /// <summary>
    /// Root save object. Public fields only (JsonUtility).
    /// Every shape change → bump <see cref="CurrentVersion"/> and add a migration to <see cref="GameSaveMigrations"/>.
    /// </summary>
    [Serializable]
    public sealed class GameSaveData : IVersionedSave
    {
        /// <summary>
        /// Save schema version.
        /// 1 = Phase 0 (timestamps only). 2 = Phase 1 (+ character profile).
        /// </summary>
        public const int CurrentVersion = 2;

        public int version;
        public string createdUtc;
        public string lastSavedUtc;

        /// <summary>The created character. <c>profile.Exists</c> is false until creation is finished.</summary>
        public CharacterProfile profile = new CharacterProfile();

        public int Version
        {
            get => version;
            set => version = value;
        }

        public bool HasCharacter => profile != null && profile.Exists;
    }
}
