namespace RealmWardens.Core.Combat
{
    /// <summary>Who fights whom. Obstacles (walls, gates) can be hit by the player but never attack.</summary>
    public enum Team
    {
        Neutral = 0,
        Player = 1,
        Enemy = 2,
        /// <summary>Destructible walls / gates (GDD 3.6). Player attacks them; enemies ignore them.</summary>
        Obstacle = 3,
    }
}
