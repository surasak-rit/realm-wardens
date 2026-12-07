using RealmWardens.Classes;
using RealmWardens.Combat;
using RealmWardens.Core.Combat;
using RealmWardens.Core.Events;
using RealmWardens.Core.Services;
using RealmWardens.Skills;
using UnityEngine;

namespace RealmWardens.Enemies
{
    /// <summary>
    /// Enemy camp / fortress (GDD 3.6): a building with an HP bar that shoots back at the player and keeps
    /// sending soldiers until destroyed. Destroying it stops its spawners, collapses the model and publishes
    /// <see cref="FortressDestroyedEvent"/>.
    /// </summary>
    [RequireComponent(typeof(HealthComponent), typeof(BasicAttack))]
    public sealed class EnemyFortress : MonoBehaviour, ICombatant
    {
        [SerializeField] private string _displayName = "Enemy Fortress";
        [Header("Stats")]
        [SerializeField, Min(1f)] private float _maxHealth = 1200f;
        [SerializeField, Min(0f)] private float _armor = 25f;
        [SerializeField, Min(0f)] private float _damage = 12f;
        [SerializeField, Min(0f)] private float _attackSpeed = 0.5f;
        [SerializeField, Min(1f)] private float _attackRange = 11f;
        [SerializeField, Range(0f, 1f)] private float _critChance;
        [SerializeField] private SkillDefinition _attackSkill;

        [Header("Parts")]
        [SerializeField] private Transform _muzzle;
        [Tooltip("Model that collapses when destroyed.")]
        [SerializeField] private Transform _visual;
        [Tooltip("Shown after destruction (optional).")]
        [SerializeField] private GameObject _rubble;
        [SerializeField] private EnemySpawner[] _spawners = new EnemySpawner[0];
        [SerializeField, Min(0.1f)] private float _collapseTime = 1f;

        private HealthComponent _health;
        private BasicAttack _attack;
        private CombatantStats _stats;
        private float _collapse = -1f;
        private Vector3 _visualScale;

        public string DisplayName => _displayName;
        public Team Team => Team.Enemy;
        public Transform Transform => transform;
        public HealthComponent Health => _health;
        public CombatantStats Stats => _stats;
        public Vector3 MuzzlePosition => _muzzle != null ? _muzzle.position : transform.position + Vector3.up * 3f;

#if UNITY_EDITOR
        public void EditorInit(SkillDefinition attackSkill, Transform muzzle, Transform visual, GameObject rubble, EnemySpawner[] spawners)
        {
            _attackSkill = attackSkill;
            _muzzle = muzzle;
            _visual = visual;
            _rubble = rubble;
            _spawners = spawners ?? new EnemySpawner[0];
        }
#endif

        private void Awake()
        {
            _health = GetComponent<HealthComponent>();
            _attack = GetComponent<BasicAttack>();
            _stats = new CombatantStats
            {
                Damage = _damage,
                CritChance = _critChance,
                AttackSpeed = _attackSpeed,
                AttackRange = _attackRange,
            };
            _health.Setup(Team.Enemy, TargetCategory.Structure, _maxHealth, _armor, refill: true);
            _attack.Setup(this, _attackSkill, AttackPattern.Single, faceTarget: false);
            if (_visual != null) _visualScale = _visual.localScale;
            if (_rubble != null) _rubble.SetActive(false);
        }

        private void Start()
        {
            if (_attackSkill != null && ServiceLocator.Global.TryGet<PrefabPools>(out var pools)) _attackSkill.Prewarm(pools, 6);
        }

        private void OnEnable() => _health.Died += OnDied;
        private void OnDisable() => _health.Died -= OnDied;

        public void OnDamageDealt(in DamageInfo info, in DamageResult result) { }

        private void OnDied(HealthComponent hp, DamageInfo info)
        {
            _attack.SetPaused(true);
            for (int i = 0; i < _spawners.Length; i++)
                if (_spawners[i] != null) _spawners[i].Stop();
            _collapse = 0f;
            if (_rubble != null) _rubble.SetActive(true);
            if (ServiceLocator.Global.TryGet<EventBus>(out var bus)) bus.Publish(new FortressDestroyedEvent(transform.position));
            Debug.Log($"[Combat] {_displayName} destroyed.", this);
        }

        private void Update()
        {
            if (_collapse < 0f || _visual == null) return;
            _collapse += Time.deltaTime / _collapseTime;
            float t = Mathf.Clamp01(_collapse);
            float ease = t * t;
            _visual.localScale = new Vector3(_visualScale.x * (1f + 0.15f * ease), _visualScale.y * Mathf.Lerp(1f, 0.12f, ease), _visualScale.z * (1f + 0.15f * ease));
            if (t >= 1f) _collapse = -1f;
        }
    }
}
