using System;
using RealmWardens.Core.Combat;
using RealmWardens.Core.Events;
using RealmWardens.Core.Services;
using UnityEngine;
using CoreHealth = RealmWardens.Core.Combat.Health;

namespace RealmWardens.Combat
{
    /// <summary>
    /// HP, armor and statuses of one unit / building / obstacle. Wraps the pure <see cref="CoreHealth"/>
    /// and <see cref="StatusEffectSet"/>, registers itself for targeting while alive, and reports hits and
    /// deaths (C# events + EventBus). No allocation per hit.
    /// </summary>
    public sealed class HealthComponent : MonoBehaviour, IDamageable, ITargetable
    {
        [SerializeField] private Team _team = Team.Enemy;
        [SerializeField] private TargetCategory _category = TargetCategory.Unit;
        [Tooltip("Used until Setup() is called by the owner (player / enemy stats).")]
        [SerializeField, Min(1f)] private float _maxHealth = 100f;
        [SerializeField, Min(0f)] private float _armor;
        [SerializeField, Min(0f)] private float _radius = 0.4f;
        [Tooltip("Height of the aim point (chest) above the pivot.")]
        [SerializeField] private float _aimHeight = 0.8f;

        private CoreHealth _health;
        private readonly StatusEffectSet _statuses = new StatusEffectSet();
        private CombatTuningValues _tuning = CombatTuningValues.Default;
        private EventBus _bus;
        private IDisplaceable _displaceable;
        private object _lastStatusSource;
        private Team _lastStatusTeam;

        /// <summary>(this, hit, result) after every hit that removed HP.</summary>
        public event Action<HealthComponent, DamageInfo, DamageResult> Damaged;
        /// <summary>(this, killing hit).</summary>
        public event Action<HealthComponent, DamageInfo> Died;
        public event Action<HealthComponent> Revived;
        /// <summary>(this, amount healed).</summary>
        public event Action<HealthComponent, float> Healed;

        public Team Team => _team;
        public TargetCategory Category => _category;
        public bool IsAlive => State != null && !State.IsDead;
        public Vector3 Position => transform.position;
        public Vector3 AimPoint => transform.position + Vector3.up * _aimHeight;
        public float Radius => _radius;
        public HealthComponent Health => this;
        public float Armor => _armor;
        public float Current => State.Current;
        public float Max => State.Max;
        public float Fraction => State.Fraction;
        public StatusEffectSet Statuses => _statuses;
        public bool IsStunned => _statuses.IsStunned;
        public float MoveSpeedMultiplier => _statuses.MoveSpeedMultiplier;

        private CoreHealth State => _health ??= new CoreHealth(_maxHealth);

        private void Awake()
        {
            _displaceable = GetComponent<IDisplaceable>();
            var services = ServiceLocator.Global;
            if (services.TryGet<CombatTuning>(out var tuning) && tuning != null) _tuning = tuning.Values;
            services.TryGet(out _bus);
        }

        private void OnEnable()
        {
            if (IsAlive) TargetRegistry.Register(this);
        }

        private void OnDisable() => TargetRegistry.Unregister(this);

        /// <summary>Sets stats from the owner. <paramref name="refill"/> = full HP (spawn); otherwise keep the HP %.</summary>
        public void Setup(Team team, TargetCategory category, float maxHealth, float armor, bool refill)
        {
            _team = team;
            _category = category;
            _maxHealth = Mathf.Max(1f, maxHealth);
            _armor = Mathf.Max(0f, armor);
            State.SetMax(_maxHealth, keepFraction: !refill);
            if (refill) Revive();
        }

        public void SetArmor(float armor) => _armor = Mathf.Max(0f, armor);

        public DamageResult TakeDamage(in DamageInfo info)
        {
            if (!IsAlive || info.Amount <= 0f) return DamageResult.None;
            float amount = DamageCalculator.Mitigate(info.Amount, _armor, _tuning);
            var result = State.ApplyDamage(amount);
            if (result.Dealt <= 0f) return result;

            Damaged?.Invoke(this, info, result);
            _bus?.Publish(new DamageDealtEvent(AimPoint, result.Dealt, info.Flags, _team));
            if (result.Killed) HandleDeath(info);
            return result;
        }

        public float Heal(float amount)
        {
            float healed = State.Heal(amount);
            if (healed > 0f) Healed?.Invoke(this, healed);
            return healed;
        }

        public void ApplyStatus(StatusKind kind, float duration, float magnitude, in DamageInfo source)
        {
            if (!IsAlive) return;
            _statuses.Apply(kind, duration, magnitude);
            if (kind == StatusKind.Burn || kind == StatusKind.Poison)
            {
                _lastStatusSource = source.Source;
                _lastStatusTeam = source.SourceTeam;
            }
        }

        /// <summary>Moves the target (pull / knockback). Uses its <see cref="IDisplaceable"/> when present.</summary>
        public void Displace(Vector3 worldDelta)
        {
            if (!IsAlive || _category != TargetCategory.Unit) return;
            worldDelta.y = 0f;
            if (_displaceable != null) _displaceable.Displace(worldDelta);
            else transform.position += worldDelta;
        }

        public void Revive(float fraction = 1f)
        {
            State.Revive(fraction);
            _statuses.Clear();
            if (isActiveAndEnabled) TargetRegistry.Register(this);
            Revived?.Invoke(this);
        }

        private void Update()
        {
            if (!IsAlive) return;
            float dot = _statuses.Tick(Time.deltaTime);
            if (dot > 0f)
            {
                // Status damage ignores armor (it was already reduced when the status landed).
                var info = new DamageInfo(dot, DamageFlags.Status, _lastStatusTeam, _lastStatusSource);
                var result = State.ApplyDamage(dot);
                if (result.Dealt > 0f)
                {
                    Damaged?.Invoke(this, info, result);
                    _bus?.Publish(new DamageDealtEvent(AimPoint, result.Dealt, info.Flags, _team));
                    if (result.Killed) HandleDeath(info);
                }
            }
        }

        private void HandleDeath(in DamageInfo info)
        {
            TargetRegistry.Unregister(this);
            _statuses.Clear();
            Died?.Invoke(this, info);
            _bus?.Publish(new UnitKilledEvent(this, info.Source, _team, _category, transform.position));
        }
    }
}
