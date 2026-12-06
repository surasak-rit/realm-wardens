using RealmWardens.Core.Character;

namespace RealmWardens.Core.Save.Migrations
{
    /// <summary>Phase 1: saves from Phase 0 have no profile → start with an empty one (player goes to the creator).</summary>
    public sealed class V1ToV2AddCharacterProfile : ISaveMigration<GameSaveData>
    {
        public int FromVersion => 1;

        public void Apply(GameSaveData data)
        {
            if (data.profile == null) data.profile = new CharacterProfile();
        }
    }
}
