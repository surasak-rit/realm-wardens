using RealmWardens.Core.Character;
using UnityEngine;

namespace RealmWardens.Character
{
    /// <summary>
    /// One swappable look for a slot (GDD 3.1). Works with both kinds of character:
    /// primitive <see cref="Pieces"/> for placeholders, and/or a skinned <see cref="MeshPrefab"/>
    /// that is re-bound to the race's Humanoid rig when the race has one.
    /// </summary>
    [CreateAssetMenu(menuName = "RealmWardens/Character/Appearance Part", fileName = "Part_")]
    public sealed class AppearancePartDefinition : ScriptableObject
    {
        [Tooltip("Stable id stored in save files. Never change after release.")]
        [SerializeField] private string _id = "";
        [SerializeField] private string _displayName = "";
        [SerializeField] private AppearanceSlot _slot;
        [Tooltip("Race ids that may use this part. Empty = all races.")]
        [SerializeField] private string[] _raceIds = new string[0];

        [Header("Placeholder")]
        [SerializeField] private PrimitivePiece[] _pieces = new PrimitivePiece[0];

        [Header("Real model (optional)")]
        [Tooltip("Prefab with SkinnedMeshRenderer(s) using the shared skeleton (bone names must match the rig).")]
        [SerializeField] private GameObject _meshPrefab;
        [SerializeField] private PieceTint _meshTint = PieceTint.Outfit;

        public string Id => _id;
        public string DisplayName => _displayName;
        public AppearanceSlot Slot => _slot;
        public string[] RaceIds => _raceIds;
        public PrimitivePiece[] Pieces => _pieces;
        public GameObject MeshPrefab => _meshPrefab;
        public PieceTint MeshTint => _meshTint;

        public PartRules ToRules() => new PartRules(_id, _slot, _raceIds);

#if UNITY_EDITOR
        public void EditorInit(string id, string displayName, AppearanceSlot slot, string[] raceIds, PrimitivePiece[] pieces)
        {
            _id = id;
            _displayName = displayName;
            _slot = slot;
            _raceIds = raceIds ?? new string[0];
            _pieces = pieces ?? new PrimitivePiece[0];
        }
#endif
    }

    /// <summary>Looks up parts by id (implemented by the character database).</summary>
    public interface IAppearancePartSource
    {
        AppearancePartDefinition GetPart(string id);
    }
}
