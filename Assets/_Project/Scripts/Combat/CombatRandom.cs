using RealmWardens.Core.Randomness;

namespace RealmWardens.Combat
{
    /// <summary>
    /// Shared roll source for crits and other in-fight chances (project rule: SeededRandom only).
    /// Fights don't need to repeat, so it is seeded once per play session.
    /// </summary>
    public static class CombatRandom
    {
        private static SeededRandom s_rng = new SeededRandom(StableHash.Fnv1a("realm-wardens-combat"));

        public static float Value01() => s_rng.Value01();

        public static void Reseed(int seed) => s_rng = new SeededRandom(seed);
    }
}
