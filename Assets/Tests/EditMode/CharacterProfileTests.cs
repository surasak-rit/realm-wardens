using NUnit.Framework;
using RealmWardens.Core.Character;

namespace RealmWardens.Tests
{
    public class CharacterProfileTests
    {
        private static CharacterProfile ValidHuman()
        {
            return new CharacterProfile
            {
                characterName = "Aria",
                raceId = "human",
                classId = "swordsman",
                bodyId = "body_a",
                faceId = "face_1",
                hairId = "hair_short",
                facialHairId = "",
                skinColor = "#F1C27D",
                hairColor = "#222222",
                eyeColor = "#3366CC",
                outfitColor = "#CC3333",
            };
        }

        [Test]
        public void ValidProfile_HasNoIssues()
        {
            Assert.AreEqual(ProfileIssues.None, CharacterProfileValidator.Validate(ValidHuman(), TestCatalog.Create()));
        }

        [Test]
        public void EmptyProfile_DoesNotExist()
        {
            Assert.IsFalse(new CharacterProfile().Exists);
            Assert.IsTrue(ValidHuman().Exists);
        }

        [Test]
        public void UnknownIds_AreReported()
        {
            var p = ValidHuman();
            p.raceId = "goblin";
            p.classId = "bard";
            var issues = CharacterProfileValidator.Validate(p, TestCatalog.Create());
            Assert.IsTrue((issues & ProfileIssues.UnknownRace) != 0);
            Assert.IsTrue((issues & ProfileIssues.UnknownClass) != 0);
        }

        [Test]
        public void RaceLockedPart_IsInvalidForOtherRace()
        {
            var p = ValidHuman();
            p.hairId = "hair_elf_braid";
            Assert.AreEqual(ProfileIssues.InvalidHair, CharacterProfileValidator.ValidateAppearance(p, TestCatalog.Create()));
        }

        [Test]
        public void Elf_CannotHaveFacialHair()
        {
            var p = ValidHuman();
            p.raceId = "elf";
            p.skinColor = "#FFE0BD";
            p.facialHairId = "beard_full";
            Assert.AreEqual(ProfileIssues.InvalidFacialHair, CharacterProfileValidator.ValidateAppearance(p, TestCatalog.Create()));
        }

        [Test]
        public void SkinColor_MustComeFromRacePalette_CaseInsensitive()
        {
            var catalog = TestCatalog.Create();
            var p = ValidHuman();
            p.skinColor = "#f1c27d";
            Assert.AreEqual(ProfileIssues.None, CharacterProfileValidator.ValidateAppearance(p, catalog));
            p.skinColor = "#7BA05B"; // orc green
            Assert.AreEqual(ProfileIssues.InvalidSkinColor, CharacterProfileValidator.ValidateAppearance(p, catalog));
        }

        [Test]
        public void OtherColors_AnyValidHexIsFine()
        {
            var p = ValidHuman();
            p.hairColor = "#123456"; // not in palette
            Assert.AreEqual(ProfileIssues.None, CharacterProfileValidator.ValidateAppearance(p, TestCatalog.Create()));
            p.hairColor = "red";
            Assert.AreEqual(ProfileIssues.InvalidHairColor, CharacterProfileValidator.ValidateAppearance(p, TestCatalog.Create()));
        }

        [Test]
        public void Repair_FixesRemovedPartsAndColors_KeepsIdentity()
        {
            var catalog = TestCatalog.Create();
            var p = ValidHuman();
            p.bodyId = "body_deleted_in_update";
            p.facialHairId = "beard_dwarf_braid";
            p.eyeColor = "";

            var fixedIssues = CharacterProfileValidator.RepairAppearance(p, catalog);

            Assert.AreEqual(ProfileIssues.InvalidBody | ProfileIssues.InvalidFacialHair | ProfileIssues.InvalidEyeColor, fixedIssues);
            Assert.AreEqual("body_a", p.bodyId);
            Assert.AreEqual("", p.facialHairId);
            Assert.AreEqual("#3366CC", p.eyeColor);
            Assert.AreEqual("hair_short", p.hairId);   // valid parts untouched
            Assert.AreEqual("Aria", p.characterName);
            Assert.AreEqual("human", p.raceId);
            Assert.AreEqual(ProfileIssues.None, CharacterProfileValidator.Validate(p, catalog));
        }

        [Test]
        public void PartOptions_OptionalSlotsStartWithNone()
        {
            var catalog = TestCatalog.Create();
            CollectionAssert.AreEqual(new[] { "", "hair_short", "hair_long", "hair_elf_braid" },
                catalog.GetPartOptions(AppearanceSlot.Hair, "elf"));
            CollectionAssert.AreEqual(new[] { "" }, catalog.GetPartOptions(AppearanceSlot.FacialHair, "elf"));
            CollectionAssert.AreEqual(new[] { "", "beard_full", "beard_dwarf_braid" },
                catalog.GetPartOptions(AppearanceSlot.FacialHair, "dwarf"));
            CollectionAssert.AreEqual(new[] { "body_a", "body_b" }, catalog.GetPartOptions(AppearanceSlot.Body, "orc"));
        }

        [Test]
        public void Catalog_RejectsDuplicateIds()
        {
            var catalog = TestCatalog.Create();
            Assert.Throws<System.ArgumentException>(() => catalog.AddClass("mage"));
            Assert.Throws<System.ArgumentException>(() => catalog.AddPart(new PartRules("face_1", AppearanceSlot.Face)));
        }

        [Test]
        public void Clone_IsIndependentCopy()
        {
            var a = ValidHuman();
            var b = a.Clone();
            b.hairId = "hair_long";
            Assert.AreEqual("hair_short", a.hairId);
            var c = new CharacterProfile();
            c.CopyFrom(b);
            Assert.AreEqual("hair_long", c.hairId);
            Assert.AreEqual("Aria", c.characterName);
        }

        [Test]
        public void ColorHex_ParseFormatNormalize()
        {
            Assert.IsTrue(ColorHex.TryParse("#0aFf10", out var r, out var g, out var b));
            Assert.AreEqual(10, r);
            Assert.AreEqual(255, g);
            Assert.AreEqual(16, b);
            Assert.AreEqual("#0AFF10", ColorHex.Format(r, g, b));
            Assert.AreEqual("#0AFF10", ColorHex.Normalize("#0aff10"));
            Assert.IsNull(ColorHex.Normalize("0AFF10"));
            Assert.IsNull(ColorHex.Normalize("#0AFF1"));
            Assert.IsNull(ColorHex.Normalize("#0AFG10"));
            Assert.IsNull(ColorHex.Normalize(null));
        }

        [Test]
        public void Names_NormalizeAndValidate()
        {
            Assert.AreEqual("Sir Lance", CharacterNameRules.Normalize("  Sir    Lance \t"));
            Assert.AreEqual(NameError.None, CharacterNameRules.Validate("Aria"));
            Assert.AreEqual(NameError.None, CharacterNameRules.Validate("O'Neil-2"));
            Assert.AreEqual(NameError.None, CharacterNameRules.Validate("สมศักดิ์"));   // Thai with vowel/tone marks
            Assert.AreEqual(NameError.Empty, CharacterNameRules.Validate(""));
            Assert.AreEqual(NameError.TooShort, CharacterNameRules.Validate("A"));
            Assert.AreEqual(NameError.TooLong, CharacterNameRules.Validate(new string('a', CharacterNameRules.MaxLength + 1)));
            Assert.AreEqual(NameError.InvalidCharacter, CharacterNameRules.Validate("-Aria"));
            Assert.AreEqual(NameError.InvalidCharacter, CharacterNameRules.Validate("Ar<i>a"));
            Assert.AreEqual(NameError.InvalidCharacter, CharacterNameRules.Validate("Ar\nia"));
        }

        [Test]
        public void Randomizer_SameSeedSameLook_AndAlwaysValid()
        {
            var catalog = TestCatalog.Create();
            for (int seed = 0; seed < 200; seed++)
            {
                var a = ValidHuman();
                a.raceId = (seed % 2 == 0) ? "dwarf" : "elf";
                var b = a.Clone();
                AppearanceRandomizer.Randomize(a, catalog, new Core.Randomness.SeededRandom(seed));
                AppearanceRandomizer.Randomize(b, catalog, new Core.Randomness.SeededRandom(seed));
                Assert.AreEqual(ProfileIssues.None, CharacterProfileValidator.ValidateAppearance(a, catalog));
                Assert.AreEqual(a.bodyId + a.faceId + a.hairId + a.facialHairId + a.skinColor + a.hairColor,
                    b.bodyId + b.faceId + b.hairId + b.facialHairId + b.skinColor + b.hairColor);
            }
        }
    }
}
