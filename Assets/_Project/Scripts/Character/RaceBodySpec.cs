using RealmWardens.Core.Chibi;
using UnityEngine;

namespace RealmWardens.Character
{
    /// <summary>
    /// Chibi body measurements of one race (CharacterArt-Chibi 2.1). Edit the numbers here, then run
    /// Tools/RealmWardens/Build/Chibi Characters to rebuild meshes, skeleton and Avatar. Build B is derived.
    /// </summary>
    [CreateAssetMenu(menuName = "RealmWardens/Chibi/Race Body Spec", fileName = "BodySpec_")]
    public sealed class RaceBodySpec : ScriptableObject
    {
        [SerializeField] private ChibiBodySpec _spec = ChibiBodySpec.Human();

        public string RaceId => _spec != null ? _spec.raceId : "";

        /// <summary>Copy of the measurements for the given build.</summary>
        public ChibiBodySpec For(BodyBuild build) => (_spec ?? ChibiBodySpec.Human()).WithBuild(build);

#if UNITY_EDITOR
        public void EditorInit(ChibiBodySpec spec) => _spec = spec.Clone();
#endif
    }
}
