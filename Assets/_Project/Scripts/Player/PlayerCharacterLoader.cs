using RealmWardens.Bootstrap;
using RealmWardens.Character;
using RealmWardens.Core.Character;
using RealmWardens.Core.Save;
using RealmWardens.Core.Services;
using RealmWardens.Data;
using UnityEngine;

namespace RealmWardens.Player
{
    /// <summary>
    /// Builds the saved character on this object when the scene starts, then hands the stats and
    /// class to movement (<see cref="PlayerController"/>), animation (<see cref="PlayerAnimator"/>) and combat (<see cref="PlayerCombat"/>).
    /// Parts/colors that no longer exist in the data are repaired and the save is updated.
    /// </summary>
    [RequireComponent(typeof(CharacterAppearance))]
    public sealed class PlayerCharacterLoader : MonoBehaviour
    {
        [SerializeField] private CharacterDatabase _database;
        [Tooltip("Shown when there is no saved character (e.g. pressing Play directly in this scene).")]
        [SerializeField] private GameObject _fallbackVisual;

        [SerializeField] private PlayerController _controller;
        [SerializeField] private PlayerAnimator _animator;
        [Tooltip("Optional: combat (HP, basic attack, passives). Empty in non-fighting scenes.")]
        [SerializeField] private PlayerCombat _combat;

        private CharacterAppearance _appearance;

        public CharacterProfile Profile { get; private set; }
        public CharacterAppearance Appearance => _appearance;

        private void Awake()
        {
            _appearance = GetComponent<CharacterAppearance>();
        }

        private void Start()
        {
            _database = CharacterDatabaseLocator.Resolve(_database, this);
            if (_database == null)
            {
                if (_fallbackVisual != null) _fallbackVisual.SetActive(true);
                return;
            }

            var services = ServiceLocator.Global;
            if (!services.TryGet<SaveSystem<GameSaveData>>(out var save) || save.Data == null || !save.Data.HasCharacter)
            {
                Debug.LogWarning("[Player] No saved character. Start from the Boot scene to create one.", this);
                if (_fallbackVisual != null) _fallbackVisual.SetActive(true);
                return;
            }

            Profile = save.Data.profile;
            var catalog = _database.Catalog;
            var race = _database.GetRace(Profile.raceId);
            var cls = _database.GetClass(Profile.classId);
            if (race == null || cls == null)
            {
                Debug.LogError($"[Player] Saved race '{Profile.raceId}' or class '{Profile.classId}' is missing from the database.", this);
                if (_fallbackVisual != null) _fallbackVisual.SetActive(true);
                return;
            }

            var repaired = CharacterProfileValidator.RepairAppearance(Profile, catalog);
            if (repaired != ProfileIssues.None)
            {
                Debug.LogWarning($"[Player] Repaired saved appearance: {repaired}", this);
                GameBootstrap.SaveNow();
            }

            if (_fallbackVisual != null) _fallbackVisual.SetActive(false);
            if (_appearance.PlaceholderMaterial == null) _appearance.PlaceholderMaterial = _database.PlaceholderMaterial;
            _appearance.Build(Profile, race, _database);
            _appearance.SetWeapon(cls.WeaponPieces, cls.WeaponPrefab);

            var stats = cls.ComputeStats(race);
            if (_controller != null) _controller.SetMoveSpeed(stats.moveSpeed);
            if (_animator != null) _animator.Bind(cls);
            if (_combat != null) _combat.Setup(race, cls, stats);
            Debug.Log($"[Player] Loaded {Profile} — {stats}", this);
        }
    }
}
