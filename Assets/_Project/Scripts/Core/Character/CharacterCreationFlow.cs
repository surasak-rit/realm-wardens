using System;
using System.Collections.Generic;

namespace RealmWardens.Core.Character
{
    /// <summary>Screens of the creator, in order (GDD 3.1).</summary>
    public enum CreationStep
    {
        Race = 0,
        Class = 1,
        Appearance = 2,
        Name = 3,
        Confirm = 4,
    }

    /// <summary>
    /// The character creator as a pure state machine: which step we are on, the draft profile,
    /// and whether the player may move on. The Unity views only display it and forward clicks.
    /// </summary>
    public sealed class CharacterCreationFlow
    {
        public const CreationStep FirstStep = CreationStep.Race;
        public const CreationStep LastStep = CreationStep.Confirm;

        private readonly CharacterCatalog _catalog;
        private readonly CharacterProfile _draft = new CharacterProfile();

        public CreationStep Step { get; private set; } = FirstStep;

        /// <summary>The profile being built. Read-only for views: change it through the methods.</summary>
        public CharacterProfile Draft => _draft;

        public NameError NameError { get; private set; } = NameError.Empty;

        /// <summary>Raised after any change (step, selection, color, name).</summary>
        public event Action Changed;

        public CharacterCreationFlow(CharacterCatalog catalog, string defaultRaceId = null, string defaultClassId = null)
        {
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            if (catalog.Races.Count == 0) throw new ArgumentException("Catalog has no races.");
            if (catalog.ClassIds.Count == 0) throw new ArgumentException("Catalog has no classes.");

            _draft.raceId = catalog.TryGetRace(defaultRaceId, out _) ? defaultRaceId : catalog.Races[0].Id;
            _draft.classId = catalog.HasClass(defaultClassId) ? defaultClassId : catalog.ClassIds[0];
            CharacterProfileValidator.RepairAppearance(_draft, catalog);
        }

        public bool CanGoBack => Step > FirstStep;

        public bool CanAdvance
        {
            get
            {
                switch (Step)
                {
                    case CreationStep.Race: return _catalog.TryGetRace(_draft.raceId, out _);
                    case CreationStep.Class: return _catalog.HasClass(_draft.classId);
                    case CreationStep.Appearance:
                        return CharacterProfileValidator.ValidateAppearance(_draft, _catalog) == ProfileIssues.None;
                    case CreationStep.Name: return NameError == NameError.None;
                    case CreationStep.Confirm: return CharacterProfileValidator.Validate(_draft, _catalog) == ProfileIssues.None;
                    default: return false;
                }
            }
        }

        public bool IsLastStep => Step == LastStep;

        /// <summary>Moves to the next step. Returns false if the current step is not complete or this is the last step.</summary>
        public bool Next()
        {
            if (IsLastStep || !CanAdvance) return false;
            Step++;
            Changed?.Invoke();
            return true;
        }

        public bool Back()
        {
            if (!CanGoBack) return false;
            Step--;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Switching race keeps every part/color that the new race can still use.</summary>
        public void SelectRace(string raceId)
        {
            if (!_catalog.TryGetRace(raceId, out _)) throw new ArgumentException($"Unknown race '{raceId}'.");
            if (_draft.raceId == raceId) return;
            _draft.raceId = raceId;
            CharacterProfileValidator.RepairAppearance(_draft, _catalog);
            Changed?.Invoke();
        }

        public void SelectClass(string classId)
        {
            if (!_catalog.HasClass(classId)) throw new ArgumentException($"Unknown class '{classId}'.");
            if (_draft.classId == classId) return;
            _draft.classId = classId;
            Changed?.Invoke();
        }

        public void SetPart(AppearanceSlot slot, string partId)
        {
            partId = partId ?? "";
            if (!_catalog.IsPartAllowed(slot, _draft.raceId, partId))
                throw new ArgumentException($"Part '{partId}' is not allowed in {slot} for race '{_draft.raceId}'.");
            _draft.SetPart(slot, partId);
            Changed?.Invoke();
        }

        /// <summary>Steps to the previous/next option of a slot, wrapping around. Returns the new part id.</summary>
        public string CyclePart(AppearanceSlot slot, int direction)
        {
            var options = _catalog.GetPartOptions(slot, _draft.raceId);
            if (options.Count == 0) return _draft.GetPart(slot);
            int index = options.IndexOf(_draft.GetPart(slot));
            if (index < 0) index = 0;
            index = ((index + Math.Sign(direction)) % options.Count + options.Count) % options.Count;
            SetPart(slot, options[index]);
            return options[index];
        }

        public void SetColor(ColorChannel channel, string hex)
        {
            var normalized = ColorHex.Normalize(hex);
            if (normalized == null) throw new ArgumentException($"Bad color '{hex}'.");
            var previous = _draft.GetColor(channel);
            _draft.SetColor(channel, normalized);
            if (CharacterProfileValidator.ValidateAppearance(_draft, _catalog) != ProfileIssues.None)
            {
                _draft.SetColor(channel, previous);
                throw new ArgumentException($"Color {normalized} is not allowed for {channel}.");
            }
            Changed?.Invoke();
        }

        public void Randomize(Randomness.SeededRandom rng)
        {
            AppearanceRandomizer.Randomize(_draft, _catalog, rng);
            Changed?.Invoke();
        }

        /// <summary>Stores the normalized name; check <see cref="NameError"/> for the result.</summary>
        public void SetName(string rawName)
        {
            var normalized = CharacterNameRules.Normalize(rawName);
            _draft.characterName = normalized;
            NameError = CharacterNameRules.Validate(normalized);
            Changed?.Invoke();
        }

        /// <summary>Finishes creation: returns a copy of the completed profile, stamped with the creation time.</summary>
        public CharacterProfile Complete(DateTime utcNow)
        {
            if (Step != CreationStep.Confirm) throw new InvalidOperationException("Creation is not on the Confirm step.");
            var issues = CharacterProfileValidator.Validate(_draft, _catalog);
            if (issues != ProfileIssues.None) throw new InvalidOperationException("Profile is not valid: " + issues);
            var result = _draft.Clone();
            result.createdUtc = utcNow.ToString("o");
            return result;
        }

        /// <summary>Part options for the current race (for the UI). Reuses <paramref name="results"/> if given.</summary>
        public List<string> GetPartOptions(AppearanceSlot slot, List<string> results = null) =>
            _catalog.GetPartOptions(slot, _draft.raceId, results);

        public IReadOnlyList<string> GetPalette(ColorChannel channel) => _catalog.GetPalette(channel, _draft.raceId);
    }
}
