using System;
using System.Collections.Generic;
using RealmWardens.Core.Randomness;

namespace RealmWardens.Core.Character
{
    /// <summary>"Randomize" button in the creator. Same seed + same catalog = same look.</summary>
    public static class AppearanceRandomizer
    {
        public static void Randomize(CharacterProfile p, CharacterCatalog catalog, SeededRandom rng)
        {
            if (p == null) throw new ArgumentNullException(nameof(p));
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));
            if (rng == null) throw new ArgumentNullException(nameof(rng));

            var options = new List<string>();
            foreach (var slot in AppearanceSlots.All)
            {
                catalog.GetPartOptions(slot, p.raceId, options);
                if (options.Count > 0) p.SetPart(slot, rng.Pick(options));
            }
            foreach (var channel in AppearanceSlots.AllColors)
            {
                var palette = catalog.GetPalette(channel, p.raceId);
                if (palette.Count > 0) p.SetColor(channel, ColorHex.Normalize(rng.Pick(palette)));
            }
            CharacterProfileValidator.RepairAppearance(p, catalog);
        }
    }
}
