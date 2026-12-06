using System;
using System.Collections.Generic;

namespace RealmWardens.Core.Character
{
    /// <summary>What Core needs to know about a race to validate a profile.</summary>
    public sealed class RaceRules
    {
        public string Id { get; }
        public bool AllowsFacialHair { get; }
        /// <summary>Skin colors this race may pick ("#RRGGBB"). First = default.</summary>
        public IReadOnlyList<string> SkinPalette { get; }

        public RaceRules(string id, bool allowsFacialHair, IReadOnlyList<string> skinPalette)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("Race id is empty.", nameof(id));
            Id = id;
            AllowsFacialHair = allowsFacialHair;
            SkinPalette = skinPalette ?? Array.Empty<string>();
        }
    }

    /// <summary>What Core needs to know about an appearance part.</summary>
    public sealed class PartRules
    {
        public string Id { get; }
        public AppearanceSlot Slot { get; }
        /// <summary>Races that can use this part. Empty = every race.</summary>
        public IReadOnlyList<string> RaceIds { get; }

        public PartRules(string id, AppearanceSlot slot, IReadOnlyList<string> raceIds = null)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("Part id is empty.", nameof(id));
            Id = id;
            Slot = slot;
            RaceIds = raceIds ?? Array.Empty<string>();
        }

        public bool AllowsRace(string raceId)
        {
            if (RaceIds.Count == 0) return true;
            for (int i = 0; i < RaceIds.Count; i++)
                if (RaceIds[i] == raceId) return true;
            return false;
        }
    }

    /// <summary>
    /// Engine-free view of the character data (races, classes, parts, palettes).
    /// In Unity it is built from the ScriptableObjects in <c>CharacterDatabase</c>; tests build it by hand.
    /// List order is the order shown in the UI; the first valid entry is the default.
    /// </summary>
    public sealed class CharacterCatalog
    {
        private readonly List<RaceRules> _races = new List<RaceRules>();
        private readonly List<string> _classIds = new List<string>();
        private readonly List<PartRules> _parts = new List<PartRules>();
        private readonly Dictionary<string, RaceRules> _raceById = new Dictionary<string, RaceRules>();
        private readonly HashSet<string> _classSet = new HashSet<string>();
        private readonly Dictionary<string, PartRules> _partById = new Dictionary<string, PartRules>();
        private readonly Dictionary<ColorChannel, List<string>> _palettes = new Dictionary<ColorChannel, List<string>>();

        public IReadOnlyList<RaceRules> Races => _races;
        public IReadOnlyList<string> ClassIds => _classIds;
        public IReadOnlyList<PartRules> Parts => _parts;

        public CharacterCatalog AddRace(RaceRules race)
        {
            if (race == null) throw new ArgumentNullException(nameof(race));
            if (_raceById.ContainsKey(race.Id)) throw new ArgumentException($"Duplicate race id '{race.Id}'.");
            _raceById.Add(race.Id, race);
            _races.Add(race);
            return this;
        }

        public CharacterCatalog AddClass(string classId)
        {
            if (string.IsNullOrEmpty(classId)) throw new ArgumentException("Class id is empty.", nameof(classId));
            if (!_classSet.Add(classId)) throw new ArgumentException($"Duplicate class id '{classId}'.");
            _classIds.Add(classId);
            return this;
        }

        public CharacterCatalog AddPart(PartRules part)
        {
            if (part == null) throw new ArgumentNullException(nameof(part));
            if (_partById.ContainsKey(part.Id)) throw new ArgumentException($"Duplicate part id '{part.Id}'.");
            _partById.Add(part.Id, part);
            _parts.Add(part);
            return this;
        }

        /// <summary>Palette for Hair / Eyes / Outfit. Skin palettes belong to each race.</summary>
        public CharacterCatalog SetPalette(ColorChannel channel, IEnumerable<string> colors)
        {
            if (channel == ColorChannel.Skin) throw new ArgumentException("Skin colors come from RaceRules.SkinPalette.");
            var list = new List<string>();
            if (colors != null)
                foreach (var c in colors)
                {
                    var n = ColorHex.Normalize(c);
                    if (n == null) throw new ArgumentException($"Bad color '{c}' in {channel} palette.");
                    list.Add(n);
                }
            _palettes[channel] = list;
            return this;
        }

        public bool TryGetRace(string id, out RaceRules race)
        {
            race = null;
            return !string.IsNullOrEmpty(id) && _raceById.TryGetValue(id, out race);
        }

        public bool HasClass(string id) => !string.IsNullOrEmpty(id) && _classSet.Contains(id);

        public bool TryGetPart(string id, out PartRules part)
        {
            part = null;
            return !string.IsNullOrEmpty(id) && _partById.TryGetValue(id, out part);
        }

        /// <summary>Colors offered for a channel (skin depends on race).</summary>
        public IReadOnlyList<string> GetPalette(ColorChannel channel, string raceId)
        {
            if (channel == ColorChannel.Skin)
                return TryGetRace(raceId, out var race) ? race.SkinPalette : Array.Empty<string>();
            return _palettes.TryGetValue(channel, out var list) ? list : (IReadOnlyList<string>)Array.Empty<string>();
        }

        /// <summary>
        /// Part ids the race may pick for the slot, in catalog order. Optional slots start with ""
        /// (= none). Facial hair for a race that does not allow it is just [""].
        /// </summary>
        public List<string> GetPartOptions(AppearanceSlot slot, string raceId, List<string> results = null)
        {
            results = results ?? new List<string>();
            results.Clear();
            if (AppearanceSlots.IsOptional(slot)) results.Add("");
            if (slot == AppearanceSlot.FacialHair && (!TryGetRace(raceId, out var race) || !race.AllowsFacialHair))
                return results;

            for (int i = 0; i < _parts.Count; i++)
            {
                var p = _parts[i];
                if (p.Slot == slot && p.AllowsRace(raceId)) results.Add(p.Id);
            }
            return results;
        }

        /// <summary>True if <paramref name="partId"/> may fill <paramref name="slot"/> for the race ("" for optional slots).</summary>
        public bool IsPartAllowed(AppearanceSlot slot, string raceId, string partId)
        {
            if (string.IsNullOrEmpty(partId)) return AppearanceSlots.IsOptional(slot);
            if (slot == AppearanceSlot.FacialHair && (!TryGetRace(raceId, out var race) || !race.AllowsFacialHair))
                return false;
            return TryGetPart(partId, out var part) && part.Slot == slot && part.AllowsRace(raceId);
        }
    }
}
