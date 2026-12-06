using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using RealmWardens.Core.Save;

namespace RealmWardens.Tests
{
    public class SaveSystemTests
    {
        [Serializable]
        private sealed class TestData : IVersionedSave
        {
            public int version;
            public int gold;
            public string note;
            public int Version { get => version; set => version = value; }
        }

        /// <summary>Tiny line-based serializer so tests don't depend on Unity's JsonUtility.</summary>
        private sealed class FakeSerializer : ISerializer
        {
            public string Serialize<T>(T value)
            {
                var d = (TestData)(object)value;
                return $"{d.version}|{d.gold}|{d.note}";
            }

            public T Deserialize<T>(string data)
            {
                var parts = data.Split('|');
                if (parts.Length != 3) throw new FormatException("bad save");
                var d = new TestData { version = int.Parse(parts[0]), gold = int.Parse(parts[1]), note = parts[2] };
                return (T)(object)d;
            }
        }

        private sealed class AddNoteMigration : ISaveMigration<TestData>
        {
            public int FromVersion => 1;
            public void Apply(TestData data) => data.note = "migrated";
        }

        private sealed class DoubleGoldMigration : ISaveMigration<TestData>
        {
            public int FromVersion => 2;
            public void Apply(TestData data) => data.gold *= 2;
        }

        private static SaveSystem<TestData> Make(ISaveStorage storage, int version, params ISaveMigration<TestData>[] migrations)
            => new SaveSystem<TestData>(storage, new FakeSerializer(), version, "save", migrations);

        [Test]
        public void Load_WithNoFile_IsNewGame_AtCurrentVersion()
        {
            var save = Make(new InMemorySaveStorage(), 3);
            Assert.AreEqual(SaveLoadResult.NewGame, save.Load());
            Assert.AreEqual(3, save.Data.Version);
        }

        [Test]
        public void SaveThenLoad_RoundTrips()
        {
            var storage = new InMemorySaveStorage();
            var save = Make(storage, 1);
            save.Load();
            save.Data.gold = 42;
            save.Save();

            var again = Make(storage, 1);
            Assert.AreEqual(SaveLoadResult.Loaded, again.Load());
            Assert.AreEqual(42, again.Data.gold);
        }

        [Test]
        public void Load_OldVersion_RunsMigrationsInOrder()
        {
            var storage = new InMemorySaveStorage();
            var v1 = Make(storage, 1);
            v1.Load();
            v1.Data.gold = 10;
            v1.Save();

            var v3 = Make(storage, 3, new DoubleGoldMigration(), new AddNoteMigration());
            Assert.AreEqual(SaveLoadResult.Migrated, v3.Load());
            Assert.AreEqual(3, v3.Data.Version);
            Assert.AreEqual(20, v3.Data.gold);
            Assert.AreEqual("migrated", v3.Data.note);
        }

        [Test]
        public void Load_MissingMigration_Throws()
        {
            var storage = new InMemorySaveStorage();
            var v1 = Make(storage, 1);
            v1.Load();
            v1.Save();

            var v2 = Make(storage, 2);
            Assert.Throws<InvalidOperationException>(() => v2.Load());
        }

        [Test]
        public void Load_NewerVersion_BlocksSaving()
        {
            var storage = new InMemorySaveStorage();
            var v5 = Make(storage, 5);
            v5.Load();
            v5.Save();

            var v4 = Make(storage, 4);
            Assert.AreEqual(SaveLoadResult.NewerVersion, v4.Load());
            Assert.IsFalse(v4.CanSave);
            Assert.Throws<InvalidOperationException>(() => v4.Save());
        }

        [Test]
        public void Load_CorruptMain_UsesBackup()
        {
            var storage = new InMemorySaveStorage();
            var save = Make(storage, 1);
            save.Load();
            save.Data.gold = 1;
            save.Save();          // first good write
            save.Data.gold = 2;
            save.Save();          // second write; first becomes backup
            storage.Corrupt("save", "###");

            var again = Make(storage, 1);
            Assert.AreEqual(SaveLoadResult.RestoredFromBackup, again.Load());
            Assert.AreEqual(1, again.Data.gold);
        }

        [Test]
        public void Load_CorruptMainAndNoBackup_StartsFreshAndKeepsCopy()
        {
            var storage = new InMemorySaveStorage();
            storage.Write("save", "garbage");

            var save = Make(storage, 1);
            Assert.AreEqual(SaveLoadResult.Corrupted, save.Load());
            Assert.AreEqual(0, save.Data.gold);
            Assert.AreEqual("garbage", storage.Read("save_corrupt"));
        }

        [Test]
        public void InvalidKey_Throws()
        {
            Assert.Throws<ArgumentException>(() =>
                new SaveSystem<TestData>(new InMemorySaveStorage(), new FakeSerializer(), 1, "../evil"));
        }

        [Test]
        public void FileStorage_WriteKeepsBackup_AndDeleteRemovesAll()
        {
            var dir = Path.Combine(Path.GetTempPath(), "rw-save-test-" + Guid.NewGuid().ToString("N"));
            try
            {
                var storage = new FileSaveStorage(dir);
                storage.Write("slot", "one");
                storage.Write("slot", "two");

                Assert.AreEqual("two", storage.Read("slot"));
                Assert.AreEqual("one", storage.ReadBackup("slot"));
                Assert.IsFalse(File.Exists(Path.Combine(dir, "slot.json.tmp")));

                storage.Delete("slot");
                Assert.IsFalse(storage.Exists("slot"));
                Assert.IsNull(storage.ReadBackup("slot"));
            }
            finally
            {
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
            }
        }
    }
}
