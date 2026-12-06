using RealmWardens.Core.Character;
using UnityEngine;

namespace RealmWardens.Character
{
    /// <summary>A race passive (GDD 3.1). Applied in combat from Phase 3.</summary>
    [CreateAssetMenu(menuName = "RealmWardens/Character/Passive Effect", fileName = "Passive_")]
    public sealed class PassiveEffect : ScriptableObject
    {
        [SerializeField] private string _id = "";
        [SerializeField] private string _displayName = "";
        [SerializeField, TextArea] private string _description = "";
        [SerializeField] private PassiveKind _kind;
        [Tooltip("0.1 = 10%")]
        [SerializeField] private float _value;

        public string Id => _id;
        public string DisplayName => _displayName;
        public string Description => _description;
        public PassiveKind Kind => _kind;
        public float Value => _value;

#if UNITY_EDITOR
        public void EditorInit(string id, string displayName, string description, PassiveKind kind, float value)
        {
            _id = id;
            _displayName = displayName;
            _description = description;
            _kind = kind;
            _value = value;
        }
#endif
    }
}
