using System.Collections.Generic;
using RealmWardens.Character;
using RealmWardens.Classes;
using RealmWardens.Core.Character;
using RealmWardens.Core.Stats;
using UnityEngine;

namespace RealmWardens.Data
{
    /// <summary>
    /// Registry of all races, classes and appearance parts, looked up by stable id.
    /// Scenes reference this one asset; list order = UI order (first entry = default).
    /// </summary>
    [CreateAssetMenu(menuName = "RealmWardens/Character Database", fileName = "CharacterDatabase")]
    public sealed class CharacterDatabase : ScriptableObject, IAppearancePartSource
    {
        /// <summary>Where the editor builders create the database.</summary>
        public const string DefaultAssetPath = "Assets/_Project/Data/CharacterDatabase.asset";

        [SerializeField] private List<RaceDefinition> _races = new List<RaceDefinition>();
        [SerializeField] private List<ClassDefinition> _classes = new List<ClassDefinition>();
        [SerializeField] private List<AppearancePartDefinition> _parts = new List<AppearancePartDefinition>();

        [Header("Color palettes (skin palettes are on each race)")]
        [SerializeField] private Color[] _hairPalette = new Color[0];
        [SerializeField] private Color[] _eyePalette = new Color[0];
        [SerializeField] private Color[] _outfitPalette = new Color[0];

        [Header("Rendering")]
        [SerializeField] private Material _placeholderMaterial;

        private Dictionary<string, RaceDefinition> _raceById;
        private Dictionary<string, ClassDefinition> _classById;
        private Dictionary<string, AppearancePartDefinition> _partById;
        private CharacterCatalog _catalog;

        public IReadOnlyList<RaceDefinition> Races => _races;
        public IReadOnlyList<ClassDefinition> Classes => _classes;
        public IReadOnlyList<AppearancePartDefinition> Parts => _parts;
        public Material PlaceholderMaterial => _placeholderMaterial;

        /// <summary>Engine-free view used by validation and the creation flow.</summary>
        public CharacterCatalog Catalog
        {
            get
            {
                if (_catalog == null) BuildCaches();
                return _catalog;
            }
        }

        public RaceDefinition GetRace(string id)
        {
            if (_raceById == null) BuildCaches();
            return id != null && _raceById.TryGetValue(id, out var r) ? r : null;
        }

        public ClassDefinition GetClass(string id)
        {
            if (_classById == null) BuildCaches();
            return id != null && _classById.TryGetValue(id, out var c) ? c : null;
        }

        public AppearancePartDefinition GetPart(string id)
        {
            if (_partById == null) BuildCaches();
            return id != null && _partById.TryGetValue(id, out var p) ? p : null;
        }

        /// <summary>
        /// Data problems: missing/duplicate ids, empty palettes, races beyond ±20% (GDD 3.1).
        /// Empty list = OK. Used by the editor menu "Validate Character Data".
        /// </summary>
        public List<string> Validate()
        {
            var problems = new List<string>();
            var ids = new HashSet<string>();

            void CheckId(Object asset, string id, string kind)
            {
                if (asset == null) { problems.Add($"{kind}: empty list entry"); return; }
                if (string.IsNullOrWhiteSpace(id)) problems.Add($"{kind} '{asset.name}': id is empty");
                else if (!ids.Add(kind + ":" + id)) problems.Add($"{kind} '{asset.name}': duplicate id '{id}'");
            }

            foreach (var r in _races)
            {
                CheckId(r, r != null ? r.Id : null, "Race");
                if (r != null && (r.SkinPalette == null || r.SkinPalette.Length == 0)) problems.Add($"Race '{r.Id}': skin palette is empty");
                if (r != null && r.Passive == null) problems.Add($"Race '{r.Id}': passive is not set");
            }
            foreach (var c in _classes) CheckId(c, c != null ? c.Id : null, "Class");
            foreach (var p in _parts) CheckId(p, p != null ? p.Id : null, "Part");

            if (_races.Count == 0) problems.Add("No races");
            if (_classes.Count == 0) problems.Add("No classes");
            if (_placeholderMaterial == null) problems.Add("Placeholder material is not set");

            var raceStats = new List<KeyValuePair<string, StatBlock>>();
            foreach (var r in _races)
                if (r != null) raceStats.Add(new KeyValuePair<string, StatBlock>(r.Id, r.BaseStats));
            problems.AddRange(RaceBalance.FindViolations(raceStats));

            if (problems.Count == 0)
            {
                // Catalog construction also checks that every body/face slot has at least one option.
                var catalog = Catalog;
                foreach (var race in catalog.Races)
                {
                    if (catalog.GetPartOptions(AppearanceSlot.Body, race.Id).Count == 0) problems.Add($"Race '{race.Id}': no body part");
                    if (catalog.GetPartOptions(AppearanceSlot.Face, race.Id).Count == 0) problems.Add($"Race '{race.Id}': no face part");
                }
            }
            return problems;
        }

        private void OnEnable() => ClearCaches();
        private void OnValidate() => ClearCaches();

        private void ClearCaches()
        {
            _raceById = null;
            _classById = null;
            _partById = null;
            _catalog = null;
        }

        private void BuildCaches()
        {
            _raceById = new Dictionary<string, RaceDefinition>();
            _classById = new Dictionary<string, ClassDefinition>();
            _partById = new Dictionary<string, AppearancePartDefinition>();
            var catalog = new CharacterCatalog();

            foreach (var r in _races)
            {
                if (r == null || string.IsNullOrEmpty(r.Id) || _raceById.ContainsKey(r.Id)) continue;
                _raceById.Add(r.Id, r);
                catalog.AddRace(r.ToRules());
            }
            foreach (var c in _classes)
            {
                if (c == null || string.IsNullOrEmpty(c.Id) || _classById.ContainsKey(c.Id)) continue;
                _classById.Add(c.Id, c);
                catalog.AddClass(c.Id);
            }
            foreach (var p in _parts)
            {
                if (p == null || string.IsNullOrEmpty(p.Id) || _partById.ContainsKey(p.Id)) continue;
                _partById.Add(p.Id, p);
                catalog.AddPart(p.ToRules());
            }
            catalog.SetPalette(ColorChannel.Hair, ColorConvert.ToHexArray(_hairPalette));
            catalog.SetPalette(ColorChannel.Eyes, ColorConvert.ToHexArray(_eyePalette));
            catalog.SetPalette(ColorChannel.Outfit, ColorConvert.ToHexArray(_outfitPalette));
            _catalog = catalog;
        }

#if UNITY_EDITOR
        public void EditorInit(List<RaceDefinition> races, List<ClassDefinition> classes, List<AppearancePartDefinition> parts,
            Color[] hair, Color[] eyes, Color[] outfit, Material placeholderMaterial)
        {
            _races = races;
            _classes = classes;
            _parts = parts;
            _hairPalette = hair;
            _eyePalette = eyes;
            _outfitPalette = outfit;
            _placeholderMaterial = placeholderMaterial;
            ClearCaches();
        }
#endif
    }
}
