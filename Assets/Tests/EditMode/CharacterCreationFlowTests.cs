using System;
using NUnit.Framework;
using RealmWardens.Core.Character;
using RealmWardens.Core.Randomness;

namespace RealmWardens.Tests
{
    public class CharacterCreationFlowTests
    {
        private static CharacterCreationFlow NewFlow() => new CharacterCreationFlow(TestCatalog.Create());

        [Test]
        public void StartsOnRace_WithValidDefaults()
        {
            var flow = NewFlow();
            Assert.AreEqual(CreationStep.Race, flow.Step);
            Assert.AreEqual("human", flow.Draft.raceId);
            Assert.AreEqual("brawler", flow.Draft.classId);
            Assert.AreEqual(ProfileIssues.None, CharacterProfileValidator.ValidateAppearance(flow.Draft, TestCatalog.Create()));
            Assert.IsFalse(flow.CanGoBack);
        }

        [Test]
        public void Name_BlocksAdvanceUntilValid()
        {
            var flow = NewFlow();
            flow.Next(); flow.Next(); flow.Next();
            Assert.AreEqual(CreationStep.Name, flow.Step);
            Assert.IsFalse(flow.Next());

            flow.SetName("x");
            Assert.AreEqual(NameError.TooShort, flow.NameError);
            Assert.IsFalse(flow.Next());

            flow.SetName("  Brom   Ironfist ");
            Assert.AreEqual("Brom Ironfist", flow.Draft.characterName);
            Assert.IsTrue(flow.Next());
            Assert.AreEqual(CreationStep.Confirm, flow.Step);
            Assert.IsTrue(flow.IsLastStep);
            Assert.IsFalse(flow.Next());
        }

        [Test]
        public void Back_ReturnsAndKeepsChoices()
        {
            var flow = NewFlow();
            flow.SelectRace("orc");
            flow.Next();
            flow.SelectClass("archer");
            Assert.IsTrue(flow.Back());
            Assert.AreEqual(CreationStep.Race, flow.Step);
            Assert.AreEqual("orc", flow.Draft.raceId);
            Assert.AreEqual("archer", flow.Draft.classId);
        }

        [Test]
        public void SwitchingRace_RepairsOnlyWhatTheNewRaceCannotUse()
        {
            var flow = NewFlow();
            flow.SelectRace("dwarf");
            flow.SetPart(AppearanceSlot.FacialHair, "beard_dwarf_braid");
            flow.SetPart(AppearanceSlot.Hair, "hair_long");

            flow.SelectRace("elf");

            Assert.AreEqual("", flow.Draft.facialHairId);       // elves have no beards
            Assert.AreEqual("hair_long", flow.Draft.hairId);    // still allowed → kept
            Assert.AreEqual("#FFE0BD", flow.Draft.skinColor);   // dwarf skin not in elf palette → elf default
        }

        [Test]
        public void SetPart_NotAllowed_Throws()
        {
            var flow = NewFlow();
            Assert.Throws<ArgumentException>(() => flow.SetPart(AppearanceSlot.Hair, "hair_elf_braid"));
            Assert.Throws<ArgumentException>(() => flow.SetPart(AppearanceSlot.Body, ""));
            Assert.Throws<ArgumentException>(() => flow.SelectRace("goblin"));
        }

        [Test]
        public void SetColor_SkinOutsidePalette_ThrowsAndKeepsOld()
        {
            var flow = NewFlow();
            var before = flow.Draft.skinColor;
            Assert.Throws<ArgumentException>(() => flow.SetColor(ColorChannel.Skin, "#7BA05B"));
            Assert.AreEqual(before, flow.Draft.skinColor);
            flow.SetColor(ColorChannel.Skin, "#c68642");
            Assert.AreEqual("#C68642", flow.Draft.skinColor);
        }

        [Test]
        public void CyclePart_WrapsBothWays()
        {
            var flow = NewFlow(); // human hair options: "", hair_short, hair_long
            flow.SetPart(AppearanceSlot.Hair, "");
            Assert.AreEqual("hair_short", flow.CyclePart(AppearanceSlot.Hair, +1));
            Assert.AreEqual("hair_long", flow.CyclePart(AppearanceSlot.Hair, +1));
            Assert.AreEqual("", flow.CyclePart(AppearanceSlot.Hair, +1));
            Assert.AreEqual("hair_long", flow.CyclePart(AppearanceSlot.Hair, -1));
        }

        [Test]
        public void Changed_IsRaisedOnEdits()
        {
            var flow = NewFlow();
            int count = 0;
            flow.Changed += () => count++;
            flow.SelectRace("elf");
            flow.SelectRace("elf"); // same → no event
            flow.SelectClass("mage");
            flow.Randomize(new SeededRandom(7));
            flow.Next();
            Assert.AreEqual(4, count);
        }

        [Test]
        public void Complete_ReturnsStampedCopy()
        {
            var flow = NewFlow();
            Assert.Throws<InvalidOperationException>(() => flow.Complete(DateTime.UtcNow));

            flow.SelectRace("dwarf");
            flow.Next();
            flow.SelectClass("crusher");
            flow.Next();
            flow.Next();
            flow.SetName("Thrain");
            flow.Next();

            var when = new DateTime(2026, 12, 6, 10, 0, 0, DateTimeKind.Utc);
            var profile = flow.Complete(when);
            Assert.AreEqual("dwarf", profile.raceId);
            Assert.AreEqual("crusher", profile.classId);
            Assert.AreEqual("Thrain", profile.characterName);
            Assert.AreEqual(when.ToString("o"), profile.createdUtc);
            Assert.IsFalse(ReferenceEquals(profile, flow.Draft));
            Assert.AreEqual(ProfileIssues.None, CharacterProfileValidator.Validate(profile, TestCatalog.Create()));
        }
    }
}
