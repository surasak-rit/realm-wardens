using System.Numerics;
using RealmWardens.Core.Character;

namespace RealmWardens.Core.Chibi
{
    /// <summary>Tint per <see cref="ChibiRegion"/> (linear-agnostic 0..1 RGB). Fixed region stays untinted.</summary>
    public sealed class RegionPalette
    {
        public const int RegionCount = 11;
        /// <summary>Secondary defaults to primary darkened by 35%.</summary>
        public const float SecondaryDarken = 0.65f;

        public static readonly Vector3 Metal = Hex("#B8C2CC");
        public static readonly Vector3 EnemyMetal = Hex("#4A4F57");
        public static readonly Vector3 Leather = Hex("#8A5A3B");
        public static readonly Vector3 Wood = Hex("#A9743F");
        public static readonly Vector3 ClothNeutral = Hex("#EDE6D6");
        public static readonly Vector3 DefaultEmissive = Hex("#8FD8FF");

        private readonly Vector3[] _tints = new Vector3[RegionCount];

        public RegionPalette()
        {
            for (int i = 0; i < RegionCount; i++) _tints[i] = Vector3.One;
            _tints[(int)ChibiRegion.Metal] = Metal;
            _tints[(int)ChibiRegion.Leather] = Leather;
            _tints[(int)ChibiRegion.Wood] = Wood;
            _tints[(int)ChibiRegion.ClothNeutral] = ClothNeutral;
            _tints[(int)ChibiRegion.Emissive] = DefaultEmissive;
        }

        public Vector3 this[ChibiRegion region]
        {
            get => (int)region >= 0 && (int)region < RegionCount ? _tints[(int)region] : Vector3.One;
            set
            {
                if ((int)region > 0 && (int)region < RegionCount) _tints[(int)region] = value;
            }
        }

        /// <summary>Player colors → palette. Secondary = primary × 0.65 unless given.</summary>
        public static RegionPalette Create(Vector3 skin, Vector3 hair, Vector3 eye, Vector3 primary, Vector3? secondary = null,
            bool enemy = false)
        {
            var p = new RegionPalette();
            p[ChibiRegion.Skin] = skin;
            p[ChibiRegion.Hair] = hair;
            p[ChibiRegion.Eye] = eye;
            p[ChibiRegion.Primary] = primary;
            p[ChibiRegion.Secondary] = secondary ?? primary * SecondaryDarken;
            if (enemy) p[ChibiRegion.Metal] = EnemyMetal;
            return p;
        }

        public static Vector3 Hex(string hex) =>
            ColorHex.TryParse(hex, out var r, out var g, out var b) ? new Vector3(r / 255f, g / 255f, b / 255f) : Vector3.One;
    }
}
