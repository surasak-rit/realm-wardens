using System;
using System.Collections.Generic;

namespace RealmWardens.Core.Randomness
{
    /// <summary>
    /// Deterministic PRNG (xoshiro128**, seeded via SplitMix64). Gives the same sequence
    /// on every platform and runtime — unlike System.Random or UnityEngine.Random.
    /// Use for boss generation, loot rolls, world scatter: anything that must repeat from a seed.
    /// </summary>
    public sealed class SeededRandom
    {
        private uint _s0, _s1, _s2, _s3;

        public SeededRandom(int seed) : this(unchecked((ulong)(uint)seed)) { }

        public SeededRandom(ulong seed)
        {
            ulong x = seed;
            ulong a = SplitMix64(ref x);
            ulong b = SplitMix64(ref x);
            _s0 = (uint)a;
            _s1 = (uint)(a >> 32);
            _s2 = (uint)b;
            _s3 = (uint)(b >> 32);
            if ((_s0 | _s1 | _s2 | _s3) == 0) _s0 = 1;
        }

        public uint NextUInt()
        {
            uint result = RotL(_s1 * 5, 7) * 9;
            uint t = _s1 << 9;
            _s2 ^= _s0;
            _s3 ^= _s1;
            _s1 ^= _s2;
            _s0 ^= _s3;
            _s2 ^= t;
            _s3 = RotL(_s3, 11);
            return result;
        }

        /// <summary>Uniform float in [0, 1).</summary>
        public float Value01() => (NextUInt() >> 8) * (1f / 16777216f);

        /// <summary>Uniform int in [minInclusive, maxExclusive).</summary>
        public int Range(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive) throw new ArgumentException("maxExclusive must be greater than minInclusive.");
            uint range = (uint)(maxExclusive - minInclusive);
            // Rejection sampling to avoid modulo bias.
            uint limit = uint.MaxValue - (uint.MaxValue % range);
            uint r;
            do { r = NextUInt(); } while (r >= limit);
            return (int)(minInclusive + r % range);
        }

        /// <summary>Uniform float in [min, max).</summary>
        public float Range(float min, float max) => min + (max - min) * Value01();

        /// <summary>True with probability p (0..1).</summary>
        public bool Chance(float p) => Value01() < p;

        public T Pick<T>(IReadOnlyList<T> items)
        {
            if (items == null || items.Count == 0) throw new ArgumentException("List is empty.", nameof(items));
            return items[Range(0, items.Count)];
        }

        /// <summary>Index chosen in proportion to its weight. Weights must be ≥ 0 with a positive sum.</summary>
        public int WeightedIndex(IReadOnlyList<float> weights)
        {
            if (weights == null || weights.Count == 0) throw new ArgumentException("Weights are empty.", nameof(weights));
            float total = 0f;
            for (int i = 0; i < weights.Count; i++)
            {
                if (weights[i] < 0f) throw new ArgumentException("Weights must be non-negative.", nameof(weights));
                total += weights[i];
            }
            if (total <= 0f) throw new ArgumentException("Weights must have a positive sum.", nameof(weights));

            float roll = Value01() * total;
            for (int i = 0; i < weights.Count; i++)
            {
                roll -= weights[i];
                if (roll < 0f) return i;
            }
            // Floating-point edge: return the last positive weight.
            for (int i = weights.Count - 1; i >= 0; i--)
                if (weights[i] > 0f) return i;
            return weights.Count - 1;
        }

        private static uint RotL(uint x, int k) => (x << k) | (x >> (32 - k));

        private static ulong SplitMix64(ref ulong x)
        {
            ulong z = x += 0x9E3779B97F4A7C15UL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }
    }

    /// <summary>
    /// Stable hashes for building seeds (string.GetHashCode differs between runs/platforms — never use it for seeds).
    /// </summary>
    public static class StableHash
    {
        public static int Fnv1a(string text)
        {
            unchecked
            {
                uint hash = 2166136261;
                if (text != null)
                {
                    foreach (char c in text)
                    {
                        hash ^= (byte)c;
                        hash *= 16777619;
                        hash ^= (byte)(c >> 8);
                        hash *= 16777619;
                    }
                }
                return (int)hash;
            }
        }

        public static int Combine(int a, int b)
        {
            unchecked
            {
                uint h = (uint)a;
                h ^= (uint)b + 0x9E3779B9u + (h << 6) + (h >> 2);
                return (int)h;
            }
        }

        public static int Combine(int a, int b, int c) => Combine(Combine(a, b), c);
    }
}
