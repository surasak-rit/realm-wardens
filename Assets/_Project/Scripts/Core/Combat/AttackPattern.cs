using System;

namespace RealmWardens.Core.Combat
{
    /// <summary>
    /// Rhythm of a basic attack (GDD 3.2): combos (Brawler 3-hit), bursts (Gunner fires several shots then reloads).
    /// One "attack" starts every 1 / attackSpeed seconds. Public fields for the Inspector.
    /// </summary>
    [Serializable]
    public struct AttackPattern
    {
        /// <summary>Hits in a combo; 1 = no combo.</summary>
        public int comboLength;
        /// <summary>Damage multiplier of the last hit of a combo.</summary>
        public float comboFinisherMultiplier;
        /// <summary>Combo restarts if no attack starts within this many seconds.</summary>
        public float comboResetTime;
        /// <summary>Shots fired per attack; 1 = single shot.</summary>
        public int burstCount;
        /// <summary>Seconds between shots of a burst.</summary>
        public float burstInterval;

        public static AttackPattern Single => new AttackPattern
        {
            comboLength = 1, comboFinisherMultiplier = 1f, comboResetTime = 1.5f, burstCount = 1, burstInterval = 0.1f,
        };

        public static AttackPattern Combo(int length, float finisherMultiplier, float resetTime = 1.5f) => new AttackPattern
        {
            comboLength = length, comboFinisherMultiplier = finisherMultiplier, comboResetTime = resetTime, burstCount = 1, burstInterval = 0.1f,
        };

        public static AttackPattern Burst(int shots, float interval) => new AttackPattern
        {
            comboLength = 1, comboFinisherMultiplier = 1f, comboResetTime = 1.5f, burstCount = shots, burstInterval = interval,
        };
    }
}
