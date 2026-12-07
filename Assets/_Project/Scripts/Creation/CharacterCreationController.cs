using System;
using RealmWardens.Bootstrap;
using RealmWardens.Core.Character;
using RealmWardens.Core.Save;
using RealmWardens.Core.Services;
using RealmWardens.Data;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RealmWardens.Creation
{
    /// <summary>
    /// Runs the character creator scene (GDD 3.1): Race → Class → Appearance → Name → Confirm.
    /// Logic lives in <see cref="CharacterCreationFlow"/> (pure C#); this class shows the right view,
    /// keeps the 3D preview in sync and saves the finished profile.
    /// </summary>
    public sealed class CharacterCreationController : MonoBehaviour
    {
        [SerializeField] private CharacterDatabase _database;
        [SerializeField] private PreviewStage _stage;

        [Header("Navigation")]
        [SerializeField] private TMP_Text _stepTitle;
        [SerializeField] private TMP_Text _stepCounter;
        [SerializeField] private Button _backButton;
        [SerializeField] private Button _nextButton;
        [SerializeField] private TMP_Text _nextLabel;

        [Header("Views (Race, Class, Appearance, Name, Confirm)")]
        [SerializeField] private RaceSelectView _raceView;
        [SerializeField] private ClassSelectView _classView;
        [SerializeField] private CustomizeView _customizeView;
        [SerializeField] private NameView _nameView;
        [SerializeField] private ConfirmView _confirmView;

        [Header("After creation")]
        [SerializeField] private string _nextScene = "Sandbox";

        private static readonly string[] StepTitles = { "Choose your Race", "Choose your Class", "Appearance", "Name", "Ready?" };

        private CreationView[] _views;
        private SaveSystem<GameSaveData> _save;
        private string _builtLookKey;
        private string _builtClassId;
        private string _lastRaceId;
        private bool _finished;

        public CharacterCreationFlow Flow { get; private set; }
        public CharacterDatabase Database => _database;

        private void Awake()
        {
            _database = CharacterDatabaseLocator.Resolve(_database, this);
            if (_database == null)
            {
                // Show it on screen too: otherwise the page looks fine but no button works.
                if (_stepTitle != null) _stepTitle.text = "Setup error: CharacterDatabase missing\n<size=50%>Tools → RealmWardens → Diagnose Setup</size>";
                if (_nextButton != null) _nextButton.interactable = false;
                enabled = false;
                return;
            }
            var problems = _database.Validate();
            foreach (var p in problems) Debug.LogWarning("[Creation] Data: " + p, _database);

            ServiceLocator.Global.TryGet(out _save);

            Flow = new CharacterCreationFlow(_database.Catalog);
            if (_stage != null && _stage.Appearance != null && _stage.Appearance.PlaceholderMaterial == null)
                _stage.Appearance.PlaceholderMaterial = _database.PlaceholderMaterial;

            _views = new CreationView[] { _raceView, _classView, _customizeView, _nameView, _confirmView };
            foreach (var v in _views) v.Bind(this);

            _backButton.onClick.AddListener(() => Flow.Back());
            _nextButton.onClick.AddListener(OnNextClicked);
            Flow.Changed += Refresh;
        }

        private void Start() => Refresh();

        private void OnDestroy()
        {
            if (Flow != null) Flow.Changed -= Refresh;
        }

        private void OnNextClicked()
        {
            if (_finished) return;
            if (!Flow.IsLastStep)
            {
                Flow.Next();
                return;
            }
            Finish();
        }

        private void Finish()
        {
            if (_save == null || _save.Data == null || !_save.CanSave)
            {
                Debug.LogError("[Creation] Save system is not available; the character cannot be stored.", this);
                _stepTitle.text = "Cannot save — see console";
                return;
            }

            var profile = Flow.Complete(DateTime.UtcNow);
            _save.Data.profile = profile;
            GameBootstrap.SaveNow();
            _finished = true;
            Debug.Log($"[Creation] Created {profile}.");
            SceneManager.LoadScene(_nextScene);
        }

        private void Refresh()
        {
            int step = (int)Flow.Step;
            for (int i = 0; i < _views.Length; i++)
            {
                bool visible = i == step;
                _views[i].SetVisible(visible);
                if (visible) _views[i].Refresh();
            }

            _stepTitle.text = StepTitles[step];
            if (_stepCounter != null) _stepCounter.text = $"{step + 1} / {StepTitles.Length}";
            _backButton.gameObject.SetActive(Flow.CanGoBack);
            _nextButton.interactable = Flow.CanAdvance;
            _nextLabel.text = Flow.IsLastStep ? "Begin Adventure" : "Next";

            RefreshPreview();
        }

        private void RefreshPreview()
        {
            if (_stage == null || _stage.Appearance == null) return;
            var draft = Flow.Draft;
            var appearance = _stage.Appearance;

            // Rebuild only when parts or race changed; colors are a cheap property-block update.
            string lookKey = draft.raceId + "|" + draft.bodyId + "|" + draft.faceId + "|" + draft.hairId + "|" + draft.facialHairId;
            bool rebuilt = false;
            if (lookKey != _builtLookKey)
            {
                appearance.Build(draft, _database.GetRace(draft.raceId), _database);
                _builtLookKey = lookKey;
                rebuilt = true;
            }
            else
            {
                appearance.ApplyColors(draft);
            }

            var cls = _database.GetClass(draft.classId);
            if (cls != null && (rebuilt || draft.classId != _builtClassId))
            {
                bool classChanged = draft.classId != _builtClassId;
                appearance.SetWeapon(cls.WeaponPieces, cls.WeaponPrefab);
                _builtClassId = draft.classId;
                if (classChanged && Flow.Step == CreationStep.Class) _stage.PlayAttackDemo(cls.WeaponType);
            }

            if (draft.raceId != _lastRaceId)
            {
                if (_lastRaceId != null) _stage.PlayHop();
                _lastRaceId = draft.raceId;
            }
        }
    }
}
