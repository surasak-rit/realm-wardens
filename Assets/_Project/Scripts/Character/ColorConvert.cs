using RealmWardens.Core.Character;
using UnityEngine;

namespace RealmWardens.Character
{
    /// <summary>Converts between Unity colors and the "#RRGGBB" text used in save files.</summary>
    public static class ColorConvert
    {
        public static string ToHex(Color c)
        {
            Color32 c32 = c;
            return ColorHex.Format(c32.r, c32.g, c32.b);
        }

        public static Color FromHex(string hex, Color fallback)
        {
            return ColorHex.TryParse(hex, out var r, out var g, out var b) ? (Color)new Color32(r, g, b, 255) : fallback;
        }

        public static string[] ToHexArray(Color[] colors)
        {
            if (colors == null) return System.Array.Empty<string>();
            var result = new string[colors.Length];
            for (int i = 0; i < colors.Length; i++) result[i] = ToHex(colors[i]);
            return result;
        }
    }
}
