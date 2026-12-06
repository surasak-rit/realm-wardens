using System.Collections.Generic;
using NUnit.Framework;
using RealmWardens.Core.Character;
using RealmWardens.Core.Save;
using RealmWardens.Core.Save.Migrations;

namespace RealmWardens.Tests
{
    public class GameSaveMigrationTests
    {
        /// <summary>Keeps the object itself, so we test SaveSystem + migrations without a JSON library.</summary>
        private sealed class ObjectStoreSerializer : ISerializer
        {
            private readonly Dictionary<string, object> _objects = new Dictionary<string, object>();
            private int _next;

            public string Serialize<T>(T value)
            {
                var token = "obj" + _next++;
                _objects[token] = value is GameSaveData d ? Copy(d) : (object)value;
                return token;
            }

            public T Deserialize<T>(string data) => (T)(object)Copy((GameSaveData)_objects[data]);

            private static GameSaveData Copy(GameSaveData d) => new GameSaveData
            {
                version = d.version,
                createdUtc = d.createdUtc,
                lastSavedUtc = d.lastSavedUtc,
                profile = d.profile?.Clone(),
            };
        }

        [Test]
        public void EveryOldVersion_HasExactlyOneMigration()
        {
            var from = new HashSet<int>();
            foreach (var m in GameSaveMigrations.All) Assert.IsTrue(from.Add(m.FromVersion));
            for (int v = 1; v < GameSaveData.CurrentVersion; v++) Assert.IsTrue(from.Contains(v));
            Assert.AreEqual(GameSaveData.CurrentVersion - 1, from.Count);
        }

        [Test]
        public void Phase0Save_MigratesToEmptyProfile()
        {
            var storage = new InMemorySaveStorage();
            var serializer = new ObjectStoreSerializer();

            // A v1 save as Phase 0 wrote it: JsonUtility leaves unknown objects null-free, but be defensive.
            var v1 = new SaveSystem<GameSaveData>(storage, serializer, 1);
            v1.Load();
            v1.Data.profile = null;
            v1.Data.createdUtc = "2026-12-01";
            v1.Save();

            var current = new SaveSystem<GameSaveData>(storage, serializer, GameSaveData.CurrentVersion, "save", GameSaveMigrations.All);
            Assert.AreEqual(SaveLoadResult.Migrated, current.Load());
            Assert.IsNotNull(current.Data.profile);
            Assert.IsFalse(current.Data.HasCharacter);
            Assert.AreEqual("2026-12-01", current.Data.createdUtc);
        }

        [Test]
        public void Profile_SurvivesSaveAndReload()
        {
            var storage = new InMemorySaveStorage();
            var serializer = new ObjectStoreSerializer();
            var save = new SaveSystem<GameSaveData>(storage, serializer, GameSaveData.CurrentVersion, "save", GameSaveMigrations.All);
            save.Load();
            Assert.IsFalse(save.Data.HasCharacter);

            save.Data.profile = new CharacterProfile { characterName = "Lyra", raceId = "elf", classId = "archer", hairId = "hair_long" };
            save.Save();

            var reopened = new SaveSystem<GameSaveData>(storage, serializer, GameSaveData.CurrentVersion, "save", GameSaveMigrations.All);
            Assert.AreEqual(SaveLoadResult.Loaded, reopened.Load());
            Assert.IsTrue(reopened.Data.HasCharacter);
            Assert.AreEqual("Lyra", reopened.Data.profile.characterName);
            Assert.AreEqual("elf", reopened.Data.profile.raceId);
            Assert.AreEqual("archer", reopened.Data.profile.classId);
            Assert.AreEqual("hair_long", reopened.Data.profile.hairId);
        }
    }
}
