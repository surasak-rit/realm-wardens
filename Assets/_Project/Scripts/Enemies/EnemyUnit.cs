using RealmWardens.Bootstrap;
using RealmWardens.Character;
using RealmWardens.Classes;
using RealmWardens.Combat;
using RealmWardens.Core.Character;
using RealmWardens.Core.Combat;
using RealmWardens.Core.Randomness;
using RealmWardens.Core.Services;
using RealmWardens.Data;
using RealmWardens.Player;
using UnityEngine;

namespace RealmWardens.Enemies
{
    /// <summary>
    /// A pooled enemy soldier (GDD 3.6). Its look is built ONCE when the pool creates it (while loading) from
    /// its race + class with a seeded random appearance, so spawning in combat only re-enables it. Uses the same
    /// rig, weapon and basic attack system as the player. Returns to the pool a moment after dying.
    /// </summary>
    [RequireComponent(typeof(HealthComponent), typeof(BasicAttack), typeof(EnemyAI))]
    [RequireComponent(typeof(CharacterAppearance))]
    public sealed class EnemyUnit : MonoBehaviour, ICombatant
    {
        private const float HitAnimCooldown = 0.4f;
        private static int s_instanceCounter;

        [SerializeField] private EnemyDefinition _definition;
        [SerializeField] private CharacterDatabase _database;
        [Tooltip("Shared Humanoid base controller, used when the race has a real rig.")]
        [SerializeField] private RuntimeAnimatorController _baseController;
        [SerializeField, Min(1)] private int _projectilePrewarm = 4;

        private HealthComponent _health;
        private BasicAttack _attack;
        private EnemyAI _ai;
        private CharacterAppearance _appearance;
        private PlaceholderRigAnimator _placeholder;
        private Animator _animator;
        private ClassDefinition _class;
        private CombatantStats _stats;
        private PooledObject _pooled;
        private float _despawnAt = -1f;
        private float _nextHitAnim;
        private bool _ready;

        public EnemyDefinition Definition => _definition;
        public Team Team => Team.Enemy;
        public Transform Transform => transform;
        public HealthComponent Health => _health;
        public CombatantStats Stats => _stats;

        public Vector3 MuzzlePosition =>
            _appearance != null && _appearance.IsBuilt ? _appearance.GetAnchor(PartAnchor.HandRight).position : transform.position + Vector3.up;

        private void Awake()
        {
            _health = GetComponent<HealthComponent>();
            _attack = GetComponent<BasicAttack>();
            _ai = GetComponent<EnemyAI>();
            _appearance = GetComponent<CharacterAppearance>();
            _placeholder = GetComponent<PlaceholderRigAnimator>();
            Build();
        }

        private void Build()
        {
            if (_definition == null)
            {
                Debug.LogError($"[Enemy] '{name}' has no EnemyDefinition.", this);
                return;
            }
            _database = CharacterDatabaseLocator.Resolve(_database, this);
            if (_database == null) return;

            var race = _database.GetRace(_definition.RaceId);
            _class = _database.GetClass(_definition.ClassId);
            if (race == null || _class == null)
            {
                Debug.LogError($"[Enemy] '{_definition.Id}': race '{_definition.RaceId}' or class '{_definition.ClassId}' not in the database.", this);
                return;
            }

            // Look: same pools as the player, seeded per instance so a crowd is varied but repeatable.
            var profile = new CharacterProfile { characterName = _definition.DisplayName, raceId = race.Id, classId = _class.Id };
            var rng = new SeededRandom(StableHash.Fnv1a(_definition.Id) + 7919 * s_instanceCounter++);
            AppearanceRandomizer.Randomize(profile, _database.Catalog, rng);
            if (!string.IsNullOrEmpty(_definition.OutfitColor)) profile.SetColor(ColorChannel.Outfit, ColorHex.Normalize(_definition.OutfitColor));
            if (_appearance.PlaceholderMaterial == null) _appearance.PlaceholderMaterial = _database.PlaceholderMaterial;
            _appearance.Build(profile, race, _database);
            _appearance.SetWeapon(_class.WeaponPieces, _class.WeaponPrefab);
            if (_appearance.VisualRoot != null) _appearance.VisualRoot.localScale *= _definition.Scale;
            _animator = _appearance.RigAnimator;
            ClassAnimatorBinder.Apply(_animator, _class, _baseController);

            var s = _definition.Stats;
            _stats = new CombatantStats
            {
                Damage = s.damage,
                CritChance = s.critChance,
                AttackSpeed = s.attackSpeed,
                AttackRange = s.attackRange > 0f ? s.attackRange : _class.StatFlat.attackRange,
            };
            var skill = _definition.AttackOverride != null ? _definition.AttackOverride : _class.BasicAttack;
            var pattern = _definition.OverridePattern ? _definition.Pattern : _class.AttackPattern;
            _health.Setup(Team.Enemy, TargetCategory.Unit, s.maxHealth, s.armor, refill: true);
            _attack.Setup(this, skill, pattern, faceTarget: true);
            _ai.Setup(s.moveSpeed, _attack.Range, _definition.AggroRange);
            if (skill != null && ServiceLocator.Global.TryGet<PrefabPools>(out var pools)) skill.Prewarm(pools, _projectilePrewarm);
            _ready = true;
        }

        private void OnEnable()
        {
            _health.Damaged += OnDamaged;
            _health.Died += OnDied;
            _attack.Attacked += OnAttacked;
            if (!_ready) return;
            // (Re)spawned from the pool.
            _despawnAt = -1f;
            if (!_health.IsAlive) _health.Revive();
            _attack.SetPaused(false);
            SetDeadVisual(false);
        }

        private void OnDisable()
        {
            _health.Damaged -= OnDamaged;
            _health.Died -= OnDied;
            _attack.Attacked -= OnAttacked;
        }

        public void OnDamageDealt(in DamageInfo info, in DamageResult result) { }

        private void Update()
        {
            if (_despawnAt >= 0f)
            {
                if (Time.time >= _despawnAt) Despawn();
                return;
            }
            float speed01 = _ai.Speed01;
            if (_animator != null) _animator.SetFloat(PlayerAnimatorParams.SpeedId, speed01, 0.08f, Time.deltaTime);
            else if (_placeholder != null) _placeholder.SetSpeed01(speed01);
        }

        private void OnAttacked(AttackShot shot, ITargetable target)
        {
            if (!shot.StartsAttack)
            {
                // Burst shots: the placeholder rig recoils per shot; a Humanoid Animator keeps its attack clip.
                if (_animator == null && _placeholder != null && _class != null) _placeholder.PlayFollowUpShot(_class.WeaponType);
                return;
            }
            if (_animator != null)
            {
                _animator.SetFloat(PlayerAnimatorParams.AttackSpeedId, Mathf.Max(0.5f, _stats.AttackSpeed));
                _animator.SetTrigger(PlayerAnimatorParams.AttackId);
            }
            else if (_placeholder != null && _class != null)
            {
                _placeholder.AttackSpeed = Mathf.Max(0.5f, _stats.AttackSpeed);
                _placeholder.PlayAttack(_class.WeaponType, shot.ComboIndex);
            }
        }

        private void OnDamaged(HealthComponent hp, DamageInfo info, DamageResult result)
        {
            if (result.Killed || (info.Flags & DamageFlags.Status) != 0 || Time.time < _nextHitAnim) return;
            _nextHitAnim = Time.time + HitAnimCooldown;
            if (_animator != null) _animator.SetTrigger(PlayerAnimatorParams.HitId);
            else if (_placeholder != null) _placeholder.PlayHit();
        }

        private void OnDied(HealthComponent hp, DamageInfo info)
        {
            _attack.SetPaused(true);
            _ai.Halt();
            SetDeadVisual(true);
            float corpse = ServiceLocator.Global.TryGet<CombatTuning>(out var t) && t != null ? t.CorpseTime : 1.5f;
            _despawnAt = Time.time + corpse;
        }

        private void SetDeadVisual(bool dead)
        {
            if (_animator != null) _animator.SetBool(PlayerAnimatorParams.DeadId, dead);
            else if (_placeholder != null) _placeholder.SetDead(dead);
        }

        private void Despawn()
        {
            _despawnAt = -1f;
            if (_pooled == null) _pooled = GetComponent<PooledObject>();
            if (_pooled != null) _pooled.Despawn();
            else gameObject.SetActive(false);
        }
    }
}
