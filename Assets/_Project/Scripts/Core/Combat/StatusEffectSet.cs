using System;

namespace RealmWardens.Core.Combat
{
    /// <summary>
    /// Active statuses on one target. Fixed array, no allocation. Re-applying the same status keeps the
    /// longer duration and the stronger magnitude (statuses never stack into extreme values).
    /// Damage over time is paid in ticks of <see cref="TickInterval"/> seconds.
    /// </summary>
    public sealed class StatusEffectSet
    {
        public const float TickInterval = 0.5f;
        /// <summary>Slows never stop a target completely (stun does that).</summary>
        public const float MaxSlow = 0.9f;

        private readonly float[] _remaining = new float[StatusKinds.Count];
        private readonly float[] _magnitude = new float[StatusKinds.Count];
        private float _tickTimer;

        public bool Has(StatusKind kind) => _remaining[(int)kind] > 0f;
        public float Remaining(StatusKind kind) => _remaining[(int)kind];
        public float Magnitude(StatusKind kind) => _remaining[(int)kind] > 0f ? _magnitude[(int)kind] : 0f;

        public bool IsStunned => Has(StatusKind.Stun);

        /// <summary>Multiply move speed by this: 0 when stunned, (1 − slow) when slowed.</summary>
        public float MoveSpeedMultiplier
        {
            get
            {
                if (IsStunned) return 0f;
                return 1f - Math.Min(MaxSlow, Magnitude(StatusKind.Slow));
            }
        }

        public void Apply(StatusKind kind, float duration, float magnitude)
        {
            if (duration <= 0f) return;
            int i = (int)kind;
            bool wasActive = _remaining[i] > 0f;
            _remaining[i] = Math.Max(_remaining[i], duration);
            _magnitude[i] = wasActive ? Math.Max(_magnitude[i], magnitude) : magnitude;
        }

        /// <summary>Advances time. Returns damage-over-time due this frame (0 between ticks).</summary>
        public float Tick(float dt)
        {
            if (dt <= 0f) return 0f;
            float dps = Magnitude(StatusKind.Burn) + Magnitude(StatusKind.Poison);
            float damage = 0f;

            if (dps > 0f)
            {
                _tickTimer += dt;
                while (_tickTimer >= TickInterval)
                {
                    _tickTimer -= TickInterval;
                    damage += dps * TickInterval;
                }
            }
            else
            {
                _tickTimer = 0f;
            }

            for (int i = 0; i < StatusKinds.Count; i++)
                if (_remaining[i] > 0f) _remaining[i] = Math.Max(0f, _remaining[i] - dt);
            return damage;
        }

        public void Clear()
        {
            Array.Clear(_remaining, 0, _remaining.Length);
            Array.Clear(_magnitude, 0, _magnitude.Length);
            _tickTimer = 0f;
        }
    }
}
