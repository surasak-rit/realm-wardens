using System;

namespace RealmWardens.Core.Combat
{
    /// <summary>Hit points of one unit or building. Pure logic; HealthComponent wraps it in Unity.</summary>
    public sealed class Health
    {
        public float Max { get; private set; }
        public float Current { get; private set; }
        public bool IsDead => Current <= 0f;
        public float Fraction => Max > 0f ? Current / Max : 0f;

        public Health(float max)
        {
            Max = Math.Max(1f, max);
            Current = Max;
        }

        /// <summary>Changes max HP. <paramref name="keepFraction"/> keeps the same % (e.g. level-up); otherwise current is clamped.</summary>
        public void SetMax(float max, bool keepFraction)
        {
            float fraction = Fraction;
            Max = Math.Max(1f, max);
            if (IsDead) return;
            Current = keepFraction ? Math.Max(0.0001f, Max * fraction) : Math.Min(Current, Max);
        }

        /// <summary>Removes HP (already after armor). Hits on a dead target do nothing.</summary>
        public DamageResult ApplyDamage(float amount)
        {
            if (IsDead || amount <= 0f) return DamageResult.None;
            float dealt = Math.Min(amount, Current);
            Current -= dealt;
            if (Current < 0.0001f) Current = 0f;
            return new DamageResult(dealt, IsDead);
        }

        /// <summary>Returns HP actually restored. Dead targets cannot be healed (use <see cref="Revive"/>).</summary>
        public float Heal(float amount)
        {
            if (IsDead || amount <= 0f) return 0f;
            float healed = Math.Min(amount, Max - Current);
            Current += healed;
            return healed;
        }

        public void Revive(float fraction = 1f)
        {
            Current = Math.Max(1f, Max * Math.Min(1f, Math.Max(0f, fraction)));
        }
    }
}
