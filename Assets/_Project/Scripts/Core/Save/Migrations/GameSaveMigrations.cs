using System.Collections.Generic;

namespace RealmWardens.Core.Save.Migrations
{
    /// <summary>Every migration for <see cref="GameSaveData"/>, one per version step. Add new ones at the end.</summary>
    public static class GameSaveMigrations
    {
        public static IReadOnlyList<ISaveMigration<GameSaveData>> All { get; } = new ISaveMigration<GameSaveData>[]
        {
            new V1ToV2AddCharacterProfile(),
        };
    }
}
