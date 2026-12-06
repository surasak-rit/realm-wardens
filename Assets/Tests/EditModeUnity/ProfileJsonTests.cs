using NUnit.Framework;
using RealmWardens.Bootstrap;
using RealmWardens.Core.Character;
using RealmWardens.Core.Save;
using RealmWardens.Core.Save.Migrations;

namespace RealmWardens.Tests
{
    /// <summary>Unity-only: the real JsonUtility serializer with the character profile (not run by tools/CoreTests).</summary>
    public class ProfileJsonTests
    {
        [Test]
        public void Profile_RoundTripsThroughJsonUtility()
        {
            var storage = new InMemorySaveStorage();
            var save = new SaveSystem<GameSaveData>(storage, new UnityJsonSerializer(), GameSaveData.CurrentVersion, "save", GameSaveMigrations.All);
            save.Load();
            save.Data.profile = new CharacterProfile
            {
                characterName = "สมศักดิ์", raceId = "dwarf", classId = "crusher",
                bodyId = "body_broad", faceId = "face_fierce", hairId = "", facialHairId = "facialhair_full",
                skinColor = "#E0AC69", hairColor = "#B0302A", eyeColor = "#3F8F4E", outfitColor = "#34495E",
            };
            save.Save();

            var again = new SaveSystem<GameSaveData>(storage, new UnityJsonSerializer(), GameSaveData.CurrentVersion, "save", GameSaveMigrations.All);
            Assert.AreEqual(SaveLoadResult.Loaded, again.Load());
            var p = again.Data.profile;
            Assert.AreEqual("สมศักดิ์", p.characterName);
            Assert.AreEqual("dwarf", p.raceId);
            Assert.AreEqual("crusher", p.classId);
            Assert.AreEqual("", p.hairId);
            Assert.AreEqual("facialhair_full", p.facialHairId);
            Assert.AreEqual("#34495E", p.outfitColor);
        }

        [Test]
        public void Phase0Json_MigratesWithEmptyProfile()
        {
            var storage = new InMemorySaveStorage();
            storage.Write("save", "{\"version\":1,\"createdUtc\":\"2026-12-01T00:00:00Z\",\"lastSavedUtc\":\"\"}");

            var save = new SaveSystem<GameSaveData>(storage, new UnityJsonSerializer(), GameSaveData.CurrentVersion, "save", GameSaveMigrations.All);
            Assert.AreEqual(SaveLoadResult.Migrated, save.Load());
            Assert.IsNotNull(save.Data.profile);
            Assert.IsFalse(save.Data.HasCharacter);
            Assert.AreEqual("2026-12-01T00:00:00Z", save.Data.createdUtc);
        }
    }
}
