namespace RealmWardens.Core.Combat
{
    /// <summary>
    /// Auto-target priority (lower = preferred): fight what fights back first, then buildings, then
    /// obstacles. Within one category the nearest wins. Keep numeric values stable.
    /// </summary>
    public enum TargetCategory
    {
        Unit = 0,
        Structure = 1,
        Obstacle = 2,
    }
}
