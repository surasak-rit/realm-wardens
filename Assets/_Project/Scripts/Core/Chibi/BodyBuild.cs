namespace RealmWardens.Core.Chibi
{
    /// <summary>
    /// Body frame (GDD 3.1 "two builds per race"; CharacterArt-Chibi 2.2). Never gendered in code:
    /// the UI shows a shape icon. Both builds share bone heights so animations retarget identically.
    /// </summary>
    public enum BodyBuild
    {
        /// <summary>Slim frame: table values, eyelashes, slightly narrower waist.</summary>
        A = 0,
        /// <summary>Sturdy frame: wider shoulders / torso / limbs, thicker brows.</summary>
        B = 1,
    }
}
