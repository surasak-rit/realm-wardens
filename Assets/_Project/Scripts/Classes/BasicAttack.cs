using System;
using RealmWardens.Combat;
using RealmWardens.Core.Combat;
using RealmWardens.Skills;
using UnityEngine;

namespace RealmWardens.Classes
{
    /// <summary>
    /// Automatic basic attack (GDD 3.2): while a hostile is in range, casts the class's basic-attack skill on the
    /// rhythm of its <see cref="AttackPattern"/> (combo / burst) at the owner's AttackSpeed. Used by the player,
    /// enemy units and fortresses. Melee attackers turn to face their target. Ranged skills only pick targets in
    /// line of sight (<see cref="LineOfSight"/>). No allocation per frame.
    /// </summary>
    public sealed class BasicAttack : MonoBehaviour
    {
        [SerializeField] private SkillDefinition _skill;
        [SerializeField] private AttackPattern _pattern = AttackPattern.Single;
        [Tooltip("Turn the owner towards the target when an attack starts.")]
        [SerializeField] private bool _faceTarget = true;

        private ICombatant _owner;
        private AttackCycle _cycle;
        private bool _paused;
        private bool _needsSight;
        private Func<ITargetable, bool> _sightFilter;
        private Vector3 _sightFrom;

        /// <summary>(shot, target) after each shot is cast. StartsAttack = play the attack animation.</summary>
        public event Action<AttackShot, ITargetable> Attacked;

        public ITargetable CurrentTarget { get; private set; }
        public SkillDefinition Skill => _skill;

        /// <summary>Range including the owner's stats (race passive already applied in its AttackRange).</summary>
        public float Range => _skill != null && _owner != null ? _skill.RangeFor(_owner.Stats.AttackRange) : 0f;

        public void Setup(ICombatant owner, SkillDefinition skill, AttackPattern pattern, bool faceTarget)
        {
            _owner = owner;
            _skill = skill;
            _pattern = pattern;
            _faceTarget = faceTarget;
            _cycle = new AttackCycle(pattern);
            _needsSight = skill != null && skill.NeedsLineOfSight;
            _sightFilter ??= HasLineOfSight;
            if (skill == null) Debug.LogWarning($"[BasicAttack] '{name}' has no basic attack skill.", this);
        }

        /// <summary>Stops attacking (death, cutscenes). The rhythm restarts on resume.</summary>
        public void SetPaused(bool paused)
        {
            _paused = paused;
            if (paused)
            {
                CurrentTarget = null;
                _cycle?.Reset();
            }
        }

        private void OnEnable() => _cycle?.Reset();

        private bool HasLineOfSight(ITargetable target) =>
            LineOfSight.IsClear(_sightFrom, target, _owner.Health, _owner.Team);

        private void Update()
        {
            if (_cycle == null || _owner == null || _skill == null) return;
            var health = _owner.Health;
            float dt = Time.deltaTime;

            if (_paused || health == null || !health.IsAlive || health.IsStunned)
            {
                CurrentTarget = null;
                _cycle.Tick(dt, 0f, false, out _);
                return;
            }

            var stats = _owner.Stats;
            var self = _owner.Transform;
            float range = _skill.RangeFor(stats.AttackRange);
            if (_needsSight)
            {
                // Ranged: only targets the shot can reach. A palisade / wall in the way hides what is behind it,
                // so a breakable obstacle in the way becomes the target instead.
                _sightFrom = _owner.MuzzlePosition;
                CurrentTarget = TargetRegistry.FindBest(_owner.Team, self.position, range, _sightFilter);
            }
            else
            {
                CurrentTarget = TargetRegistry.FindBest(_owner.Team, self.position, range);
            }
            if (!_cycle.Tick(dt, stats.AttackSpeed, CurrentTarget != null, out var shot)) return;

            var target = CurrentTarget;
            Vector3 forward = target.Position - self.position;
            forward.y = 0f;
            if (forward.sqrMagnitude < 1e-4f) forward = self.forward;
            if (_faceTarget && shot.StartsAttack) self.rotation = Quaternion.LookRotation(forward.normalized, Vector3.up);

            var ctx = new SkillContext(_owner, stats, shot.DamageMultiplier, self.position, forward, target);
            _skill.Cast(ctx);
            Attacked?.Invoke(shot, target);
        }
    }
}
