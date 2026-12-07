using System;

namespace RealmWardens.Core.Combat
{
    /// <summary>
    /// Auto-attack timer (GDD 3.2: attacks automatically while a target is in range). Pure, no allocation.
    /// Call <see cref="Tick"/> every frame; it reports at most one shot per call.
    /// An attack starts when the cooldown is over and a target exists; its burst continues while a target exists.
    /// The next attack can start 1 / attacksPerSecond after the previous one started, but never before its burst ends.
    /// </summary>
    public sealed class AttackCycle
    {
        private AttackPattern _pattern;
        private float _cooldown;
        private float _sinceAttackStart = float.MaxValue;
        private int _comboIndex = -1;
        private int _shotsLeft;
        private int _shotIndex;
        private float _burstTimer;

        public AttackCycle(AttackPattern pattern) => SetPattern(pattern);

        public AttackPattern Pattern => _pattern;
        public int ComboIndex => _comboIndex < 0 ? 0 : _comboIndex;
        public bool IsBursting => _shotsLeft > 0;
        /// <summary>Seconds until the next attack may start (≤ 0 = ready).</summary>
        public float Cooldown => _cooldown;

        public void SetPattern(AttackPattern pattern)
        {
            if (pattern.comboLength < 1) pattern.comboLength = 1;
            if (pattern.burstCount < 1) pattern.burstCount = 1;
            if (pattern.burstInterval < 0f) pattern.burstInterval = 0f;
            if (pattern.comboFinisherMultiplier <= 0f) pattern.comboFinisherMultiplier = 1f;
            _pattern = pattern;
        }

        public void Reset()
        {
            _cooldown = 0f;
            _sinceAttackStart = float.MaxValue;
            _comboIndex = -1;
            _shotsLeft = 0;
            _shotIndex = 0;
            _burstTimer = 0f;
        }

        public bool Tick(float dt, float attacksPerSecond, bool hasTarget, out AttackShot shot)
        {
            shot = default;
            if (dt < 0f) dt = 0f;
            _cooldown -= dt;
            if (_sinceAttackStart < float.MaxValue) _sinceAttackStart += dt;

            if (_shotsLeft > 0)
            {
                if (!hasTarget)
                {
                    _shotsLeft = 0; // target lost: the rest of the burst is cancelled
                    return false;
                }
                _burstTimer -= dt;
                if (_burstTimer > 0f) return false;
                _burstTimer += _pattern.burstInterval;
                _shotsLeft--;
                _shotIndex++;
                shot = new AttackShot(false, ComboIndex, _shotIndex, FinisherMultiplier(ComboIndex));
                return true;
            }

            if (!hasTarget || _cooldown > 0f || attacksPerSecond <= 0f) return false;

            bool continues = _comboIndex >= 0 && _sinceAttackStart <= _pattern.comboResetTime;
            _comboIndex = continues ? (_comboIndex + 1) % _pattern.comboLength : 0;
            _sinceAttackStart = 0f;

            float burstDuration = (_pattern.burstCount - 1) * _pattern.burstInterval;
            _cooldown = Math.Max(1f / attacksPerSecond, burstDuration);
            _shotsLeft = _pattern.burstCount - 1;
            _shotIndex = 0;
            _burstTimer = _pattern.burstInterval;

            shot = new AttackShot(true, _comboIndex, 0, FinisherMultiplier(_comboIndex));
            return true;
        }

        private float FinisherMultiplier(int comboIndex) =>
            _pattern.comboLength > 1 && comboIndex == _pattern.comboLength - 1 ? _pattern.comboFinisherMultiplier : 1f;
    }
}
