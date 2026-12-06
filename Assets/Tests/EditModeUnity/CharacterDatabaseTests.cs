using System.Collections.Generic;
using NUnit.Framework;
using RealmWardens.Character;
using RealmWardens.Classes;
using RealmWardens.Core.Character;
using RealmWardens.Core.Stats;
using RealmWardens.Data;
using UnityEngine;

namespace RealmWardens.Tests
{
    /// <summary>Unity-only: the ScriptableObject database builds a correct engine-free catalog.</summary>
    public class CharacterDatabaseTests
    {
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _created) Object.DestroyImmediate(o);
            _created.Clear();
        }

        private T Make<T>() where T : ScriptableObject
        {
            var so = ScriptableObject.CreateInstance<T>();
            _created.Add(so);
            return so;
        }

        [Test]
        public void Database_LooksUpById_AndBuildsCatalog()
        {
            var passive = Make<PassiveEffect>();
            passive.EditorInit("p", "P", "", PassiveKind.HealOnKill, 0.02f);
            var elf = Make<RaceDefinition>();
            elf.EditorInit("elf", "Elf", "", new StatBlock(85, 9, 5.6f, 1.1f, 10, 0.06f), passive,
                new[] { new Color(1f, 0.9f, 0.8f) }, false, Vector3.one, null);
            var orc = Make<RaceDefinition>();
            orc.EditorInit("orc", "Orc", "", new StatBlock(105, 8, 5f, 0.95f, 12, 0.05f), passive,
                new[] { new Color(0.5f, 0.7f, 0.3f) }, true, Vector3.one, null);
            var archer = Make<ClassDefinition>();
            archer.EditorInit("archer", "Archer", "", WeaponType.Bow, CombatRange.Long, StatBlock.All(1f),
                new StatBlock(0, 0, 0, 0, 0, 0, 10f), new[] { "A", "B", "C" }, null);
            var body = Make<AppearancePartDefinition>();
            body.EditorInit("body_slim", "Slim", AppearanceSlot.Body, null, null);
            var face = Make<AppearancePartDefinition>();
            face.EditorInit("face_round", "Round", AppearanceSlot.Face, null, null);
            var beard = Make<AppearancePartDefinition>();
            beard.EditorInit("facialhair_full", "Full", AppearanceSlot.FacialHair, null, null);

            var db = Make<CharacterDatabase>();
            db.EditorInit(new List<RaceDefinition> { elf, orc }, new List<ClassDefinition> { archer },
                new List<AppearancePartDefinition> { body, face, beard },
                new[] { Color.black }, new[] { Color.blue }, new[] { Color.red }, null);

            Assert.AreSame(orc, db.GetRace("orc"));
            Assert.AreSame(archer, db.GetClass("archer"));
            Assert.AreSame(beard, db.GetPart("facialhair_full"));
            Assert.IsNull(db.GetRace("goblin"));

            var catalog = db.Catalog;
            CollectionAssert.AreEqual(new[] { "" }, catalog.GetPartOptions(AppearanceSlot.FacialHair, "elf"));
            CollectionAssert.AreEqual(new[] { "", "facialhair_full" }, catalog.GetPartOptions(AppearanceSlot.FacialHair, "orc"));

            var flow = new CharacterCreationFlow(catalog);
            Assert.AreEqual("elf", flow.Draft.raceId);
            Assert.AreEqual(ProfileIssues.None, CharacterProfileValidator.ValidateAppearance(flow.Draft, catalog));

            var stats = archer.ComputeStats(elf);
            Assert.AreEqual(85f, stats.maxHealth, 1e-4);
            Assert.AreEqual(10f, stats.attackRange, 1e-4);
        }
    }
}
