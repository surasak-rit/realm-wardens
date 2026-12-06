using RealmWardens.Core.Character;
using RealmWardens.Core.Stats;
using UnityEngine;

namespace RealmWardens.Character
{
    /// <summary>A playable race (GDD 3.1). Saves refer to it by <see cref="Id"/> only.</summary>
    [CreateAssetMenu(menuName = "RealmWardens/Character/Race", fileName = "Race_")]
    public sealed class RaceDefinition : ScriptableObject
    {
        [Tooltip("Stable id stored in save files. Never change after release.")]
        [SerializeField] private string _id = "";
        [SerializeField] private string _displayName = "";
        [SerializeField, TextArea(2, 4)] private string _description = "";

        [Header("Stats")]
        [Tooltip("Base stats before the class multiplier. Races must stay within ±20% of each other (GDD 3.1). AttackRange stays 0.")]
        [SerializeField] private StatBlock _baseStats = new StatBlock(100f, 10f, 5f, 1f, 10f, 0.05f);
        [SerializeField] private PassiveEffect _passive;

        [Header("Appearance")]
        [Tooltip("Skin colors this race may pick. The first is the default.")]
        [SerializeField] private Color[] _skinPalette = { new Color(0.95f, 0.76f, 0.6f) };
        [SerializeField] private bool _allowsFacialHair = true;
        [SerializeField] private Vector3 _characterScale = Vector3.one;
        [Tooltip("Always-on placeholder features (Elf ears, Orc tusks...).")]
        [SerializeField] private PrimitivePiece[] _featurePieces = new PrimitivePiece[0];
        [Tooltip("Optional real model: Humanoid skeleton with an Animator. Empty = primitive placeholder rig.")]
        [SerializeField] private GameObject _rigPrefab;

        [Header("Audio (Phase 7)")]
        [SerializeField] private AudioClip[] _voiceClips = new AudioClip[0];

        public string Id => _id;
        public string DisplayName => _displayName;
        public string Description => _description;
        public StatBlock BaseStats => _baseStats;
        public PassiveEffect Passive => _passive;
        public Color[] SkinPalette => _skinPalette;
        public bool AllowsFacialHair => _allowsFacialHair;
        public Vector3 CharacterScale => _characterScale;
        public PrimitivePiece[] FeaturePieces => _featurePieces;
        public GameObject RigPrefab => _rigPrefab;
        public AudioClip[] VoiceClips => _voiceClips;

        public RaceRules ToRules() => new RaceRules(_id, _allowsFacialHair, ColorConvert.ToHexArray(_skinPalette));

#if UNITY_EDITOR
        public void EditorInit(string id, string displayName, string description, StatBlock baseStats,
            PassiveEffect passive, Color[] skinPalette, bool allowsFacialHair, Vector3 scale, PrimitivePiece[] features)
        {
            _id = id;
            _displayName = displayName;
            _description = description;
            _baseStats = baseStats;
            _passive = passive;
            _skinPalette = skinPalette;
            _allowsFacialHair = allowsFacialHair;
            _characterScale = scale;
            _featurePieces = features ?? new PrimitivePiece[0];
        }
#endif
    }
}
