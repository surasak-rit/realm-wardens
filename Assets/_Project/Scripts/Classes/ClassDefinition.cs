using System.Collections.Generic;
using RealmWardens.Character;
using RealmWardens.Core.Character;
using RealmWardens.Core.Combat;
using RealmWardens.Core.Stats;
using RealmWardens.Skills;
using UnityEngine;

namespace RealmWardens.Classes
{
    /// <summary>
    /// A class / profession tied to one <see cref="WeaponType"/> (GDD 3.2). Saves refer to it by <see cref="Id"/>.
    /// Basic attack + rhythm since Phase 3; the skill tree comes in Phase 4.
    /// </summary>
    [CreateAssetMenu(menuName = "RealmWardens/Classes/Class", fileName = "Class_")]
    public sealed class ClassDefinition : ScriptableObject
    {
        [Tooltip("Stable id stored in save files. Never change after release.")]
        [SerializeField] private string _id = "";
        [SerializeField] private string _displayName = "";
        [SerializeField, TextArea(2, 4)] private string _description = "";
        [SerializeField] private WeaponType _weaponType;
        [SerializeField] private CombatRange _combatRange;

        [Header("Stats")]
        [Tooltip("Multiplies the race base stats. AttackRange multiplier is normally 1.")]
        [SerializeField] private StatBlock _statMultiplier = StatBlock.All(1f);
        [Tooltip("Added after the multiplier. Attack range (metres) comes from here.")]
        [SerializeField] private StatBlock _statFlat = new StatBlock(0f, 0f, 0f, 0f, 0f, 0f, 1.5f);

        [Header("Combat (GDD 3.2)")]
        [Tooltip("Automatic basic attack (targeting + effects).")]
        [SerializeField] private SkillDefinition _basicAttack;
        [Tooltip("Combo / burst rhythm of the basic attack. Attacks start every 1 / AttackSpeed seconds.")]
        [SerializeField] private AttackPattern _attackPattern = AttackPattern.Single;
        [Tooltip("Fraction of damage dealt healed back. Melee classes get a little (GDD 3.2).")]
        [SerializeField, Range(0f, 0.5f)] private float _lifesteal;

        [Header("Skill tree preview (full tree in Phase 4)")]
        [SerializeField] private string[] _skillBranches = new string[3];

        [Header("Visuals")]
        [Tooltip("Per-class animations on top of the shared Humanoid base controller (Phase 2).")]
        [SerializeField] private AnimatorOverrideController _animatorOverride;
        [Tooltip("Starting weapon model. Empty = primitive placeholder pieces below.")]
        [SerializeField] private GameObject _weaponPrefab;
        [SerializeField] private PrimitivePiece[] _weaponPieces = new PrimitivePiece[0];

        public string Id => _id;
        public string DisplayName => _displayName;
        public string Description => _description;
        public WeaponType WeaponType => _weaponType;
        public CombatRange CombatRange => _combatRange;
        public StatBlock StatMultiplier => _statMultiplier;
        public StatBlock StatFlat => _statFlat;
        public IReadOnlyList<string> SkillBranches => _skillBranches;
        public AnimatorOverrideController AnimatorOverride => _animatorOverride;
        public GameObject WeaponPrefab => _weaponPrefab;
        public PrimitivePiece[] WeaponPieces => _weaponPieces;

        public SkillDefinition BasicAttack => _basicAttack;
        public AttackPattern AttackPattern => _attackPattern;
        public float Lifesteal => _lifesteal;

        public bool IsMelee => _combatRange == CombatRange.Melee;

        /// <summary>Stats for this class played by <paramref name="race"/>, plus optional level/skill/gear modifiers.</summary>
        public StatBlock ComputeStats(RaceDefinition race, IReadOnlyList<StatModifier> modifiers = null)
        {
            var raceBase = race != null ? race.BaseStats : default;
            return StatCalculator.Compute(raceBase, _statMultiplier, _statFlat, modifiers);
        }

#if UNITY_EDITOR
        public void EditorInit(string id, string displayName, string description, WeaponType weapon, CombatRange range,
            StatBlock multiplier, StatBlock flat, string[] branches, PrimitivePiece[] weaponPieces)
        {
            _id = id;
            _displayName = displayName;
            _description = description;
            _weaponType = weapon;
            _combatRange = range;
            _statMultiplier = multiplier;
            _statFlat = flat;
            _skillBranches = branches ?? new string[3];
            _weaponPieces = weaponPieces ?? new PrimitivePiece[0];
        }

        public void EditorSetCombat(SkillDefinition basicAttack, AttackPattern pattern, float lifesteal)
        {
            _basicAttack = basicAttack;
            _attackPattern = pattern;
            _lifesteal = lifesteal;
        }
#endif
    }
}
