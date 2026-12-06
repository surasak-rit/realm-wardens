using System;
using System.Collections.Generic;

namespace RealmWardens.Core.Character
{
    [Flags]
    public enum ProfileIssues
    {
        None = 0,
        InvalidName = 1 << 0,
        UnknownRace = 1 << 1,
        UnknownClass = 1 << 2,
        InvalidBody = 1 << 3,
        InvalidFace = 1 << 4,
        InvalidHair = 1 << 5,
        InvalidFacialHair = 1 << 6,
        InvalidSkinColor = 1 << 7,
        InvalidHairColor = 1 << 8,
        InvalidEyeColor = 1 << 9,
        InvalidOutfitColor = 1 << 10,

        AnyAppearance = InvalidBody | InvalidFace | InvalidHair | InvalidFacialHair |
                        InvalidSkinColor | InvalidHairColor | InvalidEyeColor | InvalidOutfitColor,
    }

    /// <summary>
    /// Checks a <see cref="CharacterProfile"/> against the catalog and repairs what it can
    /// (e.g. a part that was removed from the game, or parts left over after switching race).
    /// </summary>
    public static class CharacterProfileValidator
    {
        public static ProfileIssues Validate(CharacterProfile p, CharacterCatalog catalog)
        {
            if (p == null) throw new ArgumentNullException(nameof(p));
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));

            var issues = ProfileIssues.None;
            if (!CharacterNameRules.IsValid(p.characterName)) issues |= ProfileIssues.InvalidName;
            if (!catalog.TryGetRace(p.raceId, out _)) issues |= ProfileIssues.UnknownRace;
            if (!catalog.HasClass(p.classId)) issues |= ProfileIssues.UnknownClass;
            return issues | ValidateAppearance(p, catalog);
        }

        public static ProfileIssues ValidateAppearance(CharacterProfile p, CharacterCatalog catalog)
        {
            var issues = ProfileIssues.None;
            foreach (var slot in AppearanceSlots.All)
                if (!catalog.IsPartAllowed(slot, p.raceId, p.GetPart(slot)))
                    issues |= SlotIssue(slot);

            foreach (var channel in AppearanceSlots.AllColors)
                if (!IsColorAllowed(catalog, p, channel))
                    issues |= ColorIssue(channel);
            return issues;
        }

        /// <summary>
        /// Replaces every invalid part / color with the first allowed option. Never touches race,
        /// class or name (those are the player's identity — the caller decides). Returns what was fixed.
        /// </summary>
        public static ProfileIssues RepairAppearance(CharacterProfile p, CharacterCatalog catalog)
        {
            if (p == null) throw new ArgumentNullException(nameof(p));
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));

            var fixedIssues = ProfileIssues.None;
            var options = new List<string>();

            foreach (var slot in AppearanceSlots.All)
            {
                if (catalog.IsPartAllowed(slot, p.raceId, p.GetPart(slot))) continue;
                catalog.GetPartOptions(slot, p.raceId, options);
                p.SetPart(slot, options.Count > 0 ? options[0] : "");
                fixedIssues |= SlotIssue(slot);
            }

            foreach (var channel in AppearanceSlots.AllColors)
            {
                if (IsColorAllowed(catalog, p, channel))
                {
                    p.SetColor(channel, ColorHex.Normalize(p.GetColor(channel)));
                    continue;
                }
                var palette = catalog.GetPalette(channel, p.raceId);
                p.SetColor(channel, palette.Count > 0 ? ColorHex.Normalize(palette[0]) : "#FFFFFF");
                fixedIssues |= ColorIssue(channel);
            }
            return fixedIssues;
        }

        /// <summary>
        /// Skin must be in the race palette (when the race has one). Other channels accept any
        /// valid color, so palettes can change in updates without invalidating old saves.
        /// </summary>
        private static bool IsColorAllowed(CharacterCatalog catalog, CharacterProfile p, ColorChannel channel)
        {
            var color = p.GetColor(channel);
            if (!ColorHex.IsValid(color)) return false;
            if (channel != ColorChannel.Skin) return true;

            var palette = catalog.GetPalette(ColorChannel.Skin, p.raceId);
            if (palette.Count == 0) return true;
            for (int i = 0; i < palette.Count; i++)
                if (ColorHex.SameColor(palette[i], color)) return true;
            return false;
        }

        private static ProfileIssues SlotIssue(AppearanceSlot slot)
        {
            switch (slot)
            {
                case AppearanceSlot.Body: return ProfileIssues.InvalidBody;
                case AppearanceSlot.Face: return ProfileIssues.InvalidFace;
                case AppearanceSlot.Hair: return ProfileIssues.InvalidHair;
                default: return ProfileIssues.InvalidFacialHair;
            }
        }

        private static ProfileIssues ColorIssue(ColorChannel channel)
        {
            switch (channel)
            {
                case ColorChannel.Skin: return ProfileIssues.InvalidSkinColor;
                case ColorChannel.Hair: return ProfileIssues.InvalidHairColor;
                case ColorChannel.Eyes: return ProfileIssues.InvalidEyeColor;
                default: return ProfileIssues.InvalidOutfitColor;
            }
        }
    }
}
