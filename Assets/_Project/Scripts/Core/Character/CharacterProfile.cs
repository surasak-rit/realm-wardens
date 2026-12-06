using System;

namespace RealmWardens.Core.Character
{
    /// <summary>
    /// The player's created character, stored in the save file (GDD 3.1).
    /// Everything is referenced by stable string ids and "#RRGGBB" colors, never by asset reference,
    /// so moving or renaming asset files cannot break a save.
    /// Public fields for JsonUtility. Skill allocation is added in Phase 4.
    /// </summary>
    [Serializable]
    public sealed class CharacterProfile
    {
        public string characterName = "";
        public string raceId = "";
        public string classId = "";

        public string bodyId = "";
        public string faceId = "";
        /// <summary>Empty = no hair.</summary>
        public string hairId = "";
        /// <summary>Empty = none.</summary>
        public string facialHairId = "";

        public string skinColor = "";
        public string hairColor = "";
        public string eyeColor = "";
        public string outfitColor = "";

        public string createdUtc = "";

        /// <summary>True once a character has been created (the save has a race).</summary>
        public bool Exists => !string.IsNullOrEmpty(raceId);

        public string GetPart(AppearanceSlot slot)
        {
            switch (slot)
            {
                case AppearanceSlot.Body: return bodyId ?? "";
                case AppearanceSlot.Face: return faceId ?? "";
                case AppearanceSlot.Hair: return hairId ?? "";
                case AppearanceSlot.FacialHair: return facialHairId ?? "";
                default: throw new ArgumentOutOfRangeException(nameof(slot), slot, null);
            }
        }

        public void SetPart(AppearanceSlot slot, string partId)
        {
            partId = partId ?? "";
            switch (slot)
            {
                case AppearanceSlot.Body: bodyId = partId; break;
                case AppearanceSlot.Face: faceId = partId; break;
                case AppearanceSlot.Hair: hairId = partId; break;
                case AppearanceSlot.FacialHair: facialHairId = partId; break;
                default: throw new ArgumentOutOfRangeException(nameof(slot), slot, null);
            }
        }

        public string GetColor(ColorChannel channel)
        {
            switch (channel)
            {
                case ColorChannel.Skin: return skinColor ?? "";
                case ColorChannel.Hair: return hairColor ?? "";
                case ColorChannel.Eyes: return eyeColor ?? "";
                case ColorChannel.Outfit: return outfitColor ?? "";
                default: throw new ArgumentOutOfRangeException(nameof(channel), channel, null);
            }
        }

        public void SetColor(ColorChannel channel, string hex)
        {
            hex = hex ?? "";
            switch (channel)
            {
                case ColorChannel.Skin: skinColor = hex; break;
                case ColorChannel.Hair: hairColor = hex; break;
                case ColorChannel.Eyes: eyeColor = hex; break;
                case ColorChannel.Outfit: outfitColor = hex; break;
                default: throw new ArgumentOutOfRangeException(nameof(channel), channel, null);
            }
        }

        public CharacterProfile Clone() => (CharacterProfile)MemberwiseClone();

        public void CopyFrom(CharacterProfile other)
        {
            if (other == null) throw new ArgumentNullException(nameof(other));
            characterName = other.characterName;
            raceId = other.raceId;
            classId = other.classId;
            bodyId = other.bodyId;
            faceId = other.faceId;
            hairId = other.hairId;
            facialHairId = other.facialHairId;
            skinColor = other.skinColor;
            hairColor = other.hairColor;
            eyeColor = other.eyeColor;
            outfitColor = other.outfitColor;
            createdUtc = other.createdUtc;
        }

        public override string ToString() => $"'{characterName}' {raceId}/{classId}";
    }
}
