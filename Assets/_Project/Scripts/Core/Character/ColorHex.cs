using System;

namespace RealmWardens.Core.Character
{
    /// <summary>"#RRGGBB" text colors for save files (no Unity types in Core).</summary>
    public static class ColorHex
    {
        public static bool TryParse(string hex, out byte r, out byte g, out byte b)
        {
            r = g = b = 0;
            if (hex == null || hex.Length != 7 || hex[0] != '#') return false;
            if (!TryByte(hex, 1, out r) || !TryByte(hex, 3, out g) || !TryByte(hex, 5, out b)) return false;
            return true;
        }

        public static bool IsValid(string hex) => TryParse(hex, out _, out _, out _);

        public static string Format(byte r, byte g, byte b) => "#" + r.ToString("X2") + g.ToString("X2") + b.ToString("X2");

        /// <summary>Upper-case "#RRGGBB", or null if not a valid color. Use before comparing two colors.</summary>
        public static string Normalize(string hex) =>
            TryParse(hex, out var r, out var g, out var b) ? Format(r, g, b) : null;

        public static bool SameColor(string a, string b)
        {
            var na = Normalize(a);
            return na != null && string.Equals(na, Normalize(b), StringComparison.Ordinal);
        }

        private static bool TryByte(string s, int index, out byte value)
        {
            value = 0;
            int hi = Nibble(s[index]), lo = Nibble(s[index + 1]);
            if (hi < 0 || lo < 0) return false;
            value = (byte)(hi * 16 + lo);
            return true;
        }

        private static int Nibble(char c)
        {
            if (c >= '0' && c <= '9') return c - '0';
            if (c >= 'a' && c <= 'f') return c - 'a' + 10;
            if (c >= 'A' && c <= 'F') return c - 'A' + 10;
            return -1;
        }
    }
}
