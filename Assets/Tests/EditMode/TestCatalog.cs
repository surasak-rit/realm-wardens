using RealmWardens.Core.Character;

namespace RealmWardens.Tests
{
    /// <summary>Small hand-built catalog shaped like the real data (4 races, 7 classes).</summary>
    internal static class TestCatalog
    {
        public static CharacterCatalog Create()
        {
            var c = new CharacterCatalog()
                .AddRace(new RaceRules("human", true, new[] { "#F1C27D", "#C68642" }))
                .AddRace(new RaceRules("elf", false, new[] { "#FFE0BD", "#D8F0D0" }))
                .AddRace(new RaceRules("dwarf", true, new[] { "#E0AC69" }))
                .AddRace(new RaceRules("orc", true, new[] { "#7BA05B", "#5E7D3A" }));

            foreach (var id in new[] { "brawler", "swordsman", "crusher", "mage", "lasher", "archer", "gunner" })
                c.AddClass(id);

            c.AddPart(new PartRules("body_a", AppearanceSlot.Body))
             .AddPart(new PartRules("body_b", AppearanceSlot.Body))
             .AddPart(new PartRules("face_1", AppearanceSlot.Face))
             .AddPart(new PartRules("face_2", AppearanceSlot.Face))
             .AddPart(new PartRules("hair_short", AppearanceSlot.Hair))
             .AddPart(new PartRules("hair_long", AppearanceSlot.Hair))
             .AddPart(new PartRules("hair_elf_braid", AppearanceSlot.Hair, new[] { "elf" }))
             .AddPart(new PartRules("beard_full", AppearanceSlot.FacialHair))
             .AddPart(new PartRules("beard_dwarf_braid", AppearanceSlot.FacialHair, new[] { "dwarf" }));

            c.SetPalette(ColorChannel.Hair, new[] { "#222222", "#AA5500" })
             .SetPalette(ColorChannel.Eyes, new[] { "#3366CC" })
             .SetPalette(ColorChannel.Outfit, new[] { "#CC3333", "#3366CC" });
            return c;
        }
    }
}
