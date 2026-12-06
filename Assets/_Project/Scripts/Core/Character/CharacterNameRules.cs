using System.Globalization;
using System.Text;

namespace RealmWardens.Core.Character
{
    public enum NameError
    {
        None = 0,
        Empty,
        TooShort,
        TooLong,
        InvalidCharacter,
    }

    /// <summary>
    /// Character name rules. Letters of any script (Thai vowel/tone marks included), digits,
    /// single spaces, '-', '_' and '\''. Must start with a letter or digit.
    /// </summary>
    public static class CharacterNameRules
    {
        public const int MinLength = 2;
        public const int MaxLength = 16;

        /// <summary>Trims and collapses runs of whitespace into one space.</summary>
        public static string Normalize(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            var sb = new StringBuilder(raw.Length);
            bool pendingSpace = false;
            foreach (char c in raw.Trim())
            {
                if (char.IsWhiteSpace(c)) { pendingSpace = true; continue; }
                if (pendingSpace) { sb.Append(' '); pendingSpace = false; }
                sb.Append(c);
            }
            return sb.ToString();
        }

        /// <summary>Validates an already-normalized name.</summary>
        public static NameError Validate(string name)
        {
            if (string.IsNullOrEmpty(name)) return NameError.Empty;
            if (name.Length < MinLength) return NameError.TooShort;
            if (name.Length > MaxLength) return NameError.TooLong;
            if (!char.IsLetterOrDigit(name[0])) return NameError.InvalidCharacter;
            foreach (char c in name)
                if (!IsAllowed(c)) return NameError.InvalidCharacter;
            return NameError.None;
        }

        public static bool IsValid(string name) => Validate(name) == NameError.None;

        private static bool IsAllowed(char c)
        {
            if (char.IsLetterOrDigit(c)) return true;
            if (c == ' ' || c == '-' || c == '_' || c == '\'') return true;
            var cat = CharUnicodeInfo.GetUnicodeCategory(c);
            // Combining marks: Thai vowels above/below and tone marks.
            return cat == UnicodeCategory.NonSpacingMark || cat == UnicodeCategory.SpacingCombiningMark;
        }
    }
}
