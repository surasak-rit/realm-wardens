using RealmWardens.Character;
using RealmWardens.Classes;
using RealmWardens.Combat;
using RealmWardens.Core.Character;
using RealmWardens.Core.Combat;
using RealmWardens.Core.Events;
using RealmWardens.Core.Services;
using RealmWardens.Core.Stats;
using UnityEngine;

namespace RealmWardens.Player
{
    /// <summary>
    /// The player's side of combat (GDD 3.2, 3.3): HP/armor from stats, the class basic attack, lifesteal,
    /// the race passive (range, area damage, heal on kill), melee slow while attacking, statuses on movement,
    /// and animation hooks. <see cref="PlayerCharacterLoader"/> calls <see cref="Setup"/> once the character is built.
    /// </summary>
    [RequireComponent(typeof(HealthComponent), typeof(BasicAttack))]
    public sealed class PlayerCombat : MonoBehaviour, ICombatant
    {
        private const int ProjectilePrewarm = 16;
        private const float HitAnimCooldown = 0.35f;

        [SerializeField] private PlayerController _controller;
        [SerializeField] private PlayerAnimator _animator;
        [SerializeField] private CharacterAppearance _appearance;

        private HealthComponent _health;
        private BasicAttack _attack;
        private ClassDefinition _class;
        private CombatantStats _stats;
        private EventBus _bus;
        private CombatTuning _tuning;
        private float _baseMoveSpeed;
        private float _appliedMoveSpeed = -1f;
        private float _meleeSlowUntil;
        private float _nextHitAnim;

        public Team Team => Team.Player;
        public Transform Transform => transform;
        public HealthComponent Health => _health;
        public CombatantStats Stats => _stats;
        public bool IsReady => _class != null;

        public Vector3 MuzzlePosition
        {
            get
            {
                if (_appearance != null && _appearance.IsBuilt)
                    return _appearance.GetAnchor(PartAnchor.HandRight).position;
                return transform.position + Vector3.up;
            }
        }

        private void Awake()
        {
            _health = GetComponent<HealthComponent>();
            _attack = GetComponent<BasicAttack>();
        }

        private void OnEnable()
        {
            _health.Damaged += OnDamaged;
            _health.Died += OnDied;
            _attack.Attacked += OnAttacked;
            if (ServiceLocator.Global.TryGet(out _bus))
            {
                _bus.Subscribe<UnitKilledEvent>(OnUnitKilled);
                _bus.Subscribe<FortressDestroyedEvent>(OnFortressDestroyed);
            }
        }

        private void OnDisable()
        {
            _health.Damaged -= OnDamaged;
            _health.Died -= OnDied;
            _attack.Attacked -= OnAttacked;
            if (_bus != null)
            {
                _bus.Unsubscribe<UnitKilledEvent>(OnUnitKilled);
                _bus.Unsubscribe<FortressDestroyedEvent>(OnFortressDestroyed);
            }
        }

        /// <summary>Applies race × class stats and starts the class basic attack.</summary>
        public void Setup(RaceDefinition race, ClassDefinition cls, in StatBlock stats)
        {
            _class = cls;
            ServiceLocator.Global.TryGet(out _tuning);
            var passive = race != null && race.Passive != null ? race.Passive.Kind : PassiveKind.None;
            float passiveValue = race != null && race.Passive != null ? race.Passive.Value : 0f;

            _stats = new CombatantStats
            {
                Damage = stats.damage,
                CritChance = stats.critChance,
                AttackSpeed = stats.attackSpeed,
                AttackRange = RacePassiveRules.AttackRange(stats.attackRange, cls.CombatRange, passive, passiveValue),
                Lifesteal = cls.Lifesteal,
                Passive = passive,
                PassiveValue = passiveValue,
            };
            _baseMoveSpeed = stats.moveSpeed;
            _appliedMoveSpeed = -1f;

            _health.Setup(Team.Player, TargetCategory.Unit, stats.maxHealth, stats.armor, refill: true);
            _attack.Setup(this, cls.BasicAttack, cls.AttackPattern, faceTarget: true);
            if (cls.BasicAttack != null && ServiceLocator.Global.TryGet<PrefabPools>(out var pools))
                cls.BasicAttack.Prewarm(pools, ProjectilePrewarm);
        }

        public void OnDamageDealt(in DamageInfo info, in DamageResult result)
        {
            if (_stats.Lifesteal > 0f) _health.Heal(DamageCalculator.Lifesteal(result.Dealt, _stats.Lifesteal));
        }

        private void Update()
        {
            if (_class == null || _controller == null) return;
            float multiplier = _health.IsAlive ? _health.MoveSpeedMultiplier : 0f;
            if (_class.IsMelee && Time.time < _meleeSlowUntil && _tuning != null) multiplier *= _tuning.MeleeAttackMoveMultiplier;
            float speed = _baseMoveSpeed * multiplier;
            if (!Mathf.Approximately(speed, _appliedMoveSpeed))
            {
                _appliedMoveSpeed = speed;
                _controller.SetMoveSpeed(speed);
            }
        }

        private void OnAttacked(AttackShot shot, ITargetable target)
        {
            if (!shot.StartsAttack)
            {
                if (_animator != null) _animator.PlayFollowUpShot(); // burst shots: recoil per shot
                return;
            }
            if (_animator != null) _animator.PlayAttack(Mathf.Max(0.5f, _stats.AttackSpeed), shot.ComboIndex);
            if (_class != null && _class.IsMelee && _tuning != null) _meleeSlowUntil = Time.time + _tuning.MeleeAttackSlowTime;
        }

        private void OnDamaged(HealthComponent hp, DamageInfo info, DamageResult result)
        {
            if (result.Killed || (info.Flags & DamageFlags.Status) != 0 || Time.time < _nextHitAnim) return;
            _nextHitAnim = Time.time + HitAnimCooldown;
            if (_animator != null) _animator.PlayHit();
        }

        private void OnDied(HealthComponent hp, DamageInfo info)
        {
            _attack.SetPaused(true);
            if (_animator != null) _animator.SetDead(true);
            _bus?.Publish(new PlayerDiedEvent(transform.position));
        }

        /// <summary>Called by <see cref="PlayerRespawn"/> after HP is restored.</summary>
        public void OnRespawned()
        {
            if (_animator != null) _animator.SetDead(false);
            _attack.SetPaused(false);
            _appliedMoveSpeed = -1f;
        }

        private void OnUnitKilled(UnitKilledEvent e)
        {
            if (!ReferenceEquals(e.Killer, this) || !_health.IsAlive) return;
            float heal = RacePassiveRules.HealOnKill(_health.Max, _stats.Passive, _stats.PassiveValue);
            if (heal > 0f) _health.Heal(heal);
        }

        private void OnFortressDestroyed(FortressDestroyedEvent e)
        {
            if (_health.IsAlive && _animator != null) _animator.PlayVictory();
        }
    }
}
