using RealmWardens.Core.Combat;
using RealmWardens.Core.Stats;
using RealmWardens.Skills;
using UnityEngine;

namespace RealmWardens.Enemies
{
    /// <summary>
    /// An enemy soldier type (GDD 3.6). Built from a race + class like the player (same humanoid rig, weapon
    /// and basic attack), with its own flat stats. Saves/spawners refer to it by <see cref="Id"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "RealmWardens/Enemies/Enemy", fileName = "Enemy_")]
    public sealed class EnemyDefinition : ScriptableObject
    {
        [Tooltip("Stable id. Never change after release.")]
        [SerializeField] private string _id = "";
        [SerializeField] private string _displayName = "";
        [Tooltip("Race id for body and look (CharacterDatabase).")]
        [SerializeField] private string _raceId = "orc";
        [Tooltip("Class id for weapon, basic attack and attack rhythm.")]
        [SerializeField] private string _classId = "swordsman";
        [Tooltip("Final stats (not multiplied by race/class). AttackRange 0 = the class's range.")]
        [SerializeField] private StatBlock _stats = new StatBlock(60f, 5f, 3.2f, 0.8f, 6f, 0f, 0f);
        [Tooltip("Optional: replaces the class basic attack.")]
        [SerializeField] private SkillDefinition _attackOverride;
        [SerializeField] private bool _overridePattern;
        [SerializeField] private AttackPattern _pattern = AttackPattern.Single;
        [Tooltip("Starts chasing the player inside this distance (metres).")]
        [SerializeField, Min(1f)] private float _aggroRange = 14f;
        [Tooltip("Enemy outfit tint (#RRGGBB): enemy tones (red/black) per GDD 3.7.")]
        [SerializeField] private string _outfitColor = "#8E2A2A";
        [SerializeField, Min(0.1f)] private float _scale = 1f;

        public string Id => _id;
        public string DisplayName => _displayName;
        public string RaceId => _raceId;
        public string ClassId => _classId;
        public StatBlock Stats => _stats;
        public SkillDefinition AttackOverride => _attackOverride;
        public bool OverridePattern => _overridePattern;
        public AttackPattern Pattern => _pattern;
        public float AggroRange => _aggroRange;
        public string OutfitColor => _outfitColor;
        public float Scale => _scale;

#if UNITY_EDITOR
        public void EditorInit(string id, string displayName, string raceId, string classId, StatBlock stats, float aggroRange,
            string outfitColor, float scale)
        {
            _id = id;
            _displayName = displayName;
            _raceId = raceId;
            _classId = classId;
            _stats = stats;
            _aggroRange = aggroRange;
            _outfitColor = outfitColor;
            _scale = scale;
        }
#endif
    }
}
