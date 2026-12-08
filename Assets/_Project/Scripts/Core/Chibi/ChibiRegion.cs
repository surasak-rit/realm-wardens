namespace RealmWardens.Core.Chibi
{
    /// <summary>
    /// Color region of a vertex (CharacterArt-Chibi 8.1), stored in vertex color alpha as id / 15.
    /// Keep numbers stable: art and shaders depend on them.
    /// </summary>
    public enum ChibiRegion
    {
        Fixed = 0,
        Skin = 1,
        Hair = 2,
        Eye = 3,
        Primary = 4,
        Secondary = 5,
        Metal = 6,
        Leather = 7,
        Wood = 8,
        Emissive = 9,
        ClothNeutral = 10,
    }
}
