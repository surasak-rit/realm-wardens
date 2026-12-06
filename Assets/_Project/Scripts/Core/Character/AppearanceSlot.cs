namespace RealmWardens.Core.Character
{
    /// <summary>Swappable appearance part slots (GDD 3.1).</summary>
    public enum AppearanceSlot
    {
        /// <summary>Body shape / gender (2 per race). Required.</summary>
        Body = 0,
        /// <summary>Required.</summary>
        Face = 1,
        /// <summary>Optional: empty id = no hair.</summary>
        Hair = 2,
        /// <summary>Optional, and only for races that allow it (Human, Dwarf, Orc).</summary>
        FacialHair = 3,
    }

    /// <summary>Colors the player picks (GDD 3.1).</summary>
    public enum ColorChannel
    {
        Skin = 0,
        Hair = 1,
        Eyes = 2,
        Outfit = 3,
    }

    public static class AppearanceSlots
    {
        public static readonly AppearanceSlot[] All =
            { AppearanceSlot.Body, AppearanceSlot.Face, AppearanceSlot.Hair, AppearanceSlot.FacialHair };

        public static readonly ColorChannel[] AllColors =
            { ColorChannel.Skin, ColorChannel.Hair, ColorChannel.Eyes, ColorChannel.Outfit };

        public static bool IsOptional(AppearanceSlot slot) => slot == AppearanceSlot.Hair || slot == AppearanceSlot.FacialHair;
    }
}
