using System;
using UnityEngine;

namespace RealmWardens.Character
{
    /// <summary>Where a piece is attached on the character (placeholder rig or Humanoid bones).</summary>
    public enum PartAnchor
    {
        Root = 0,
        Torso = 1,
        Head = 2,
        HandRight = 3,
        HandLeft = 4,
        Back = 5,
        /// <summary>Shoulder pivot of the right arm (rotating it swings the weapon).</summary>
        ArmRight = 6,
        ArmLeft = 7,
        /// <summary>Hip pivot of the right leg (rotating it swings the leg).</summary>
        LegRight = 8,
        LegLeft = 9,
    }

    /// <summary>Which player color tints a piece.</summary>
    public enum PieceTint
    {
        Skin = 0,
        Hair = 1,
        Eyes = 2,
        Outfit = 3,
        /// <summary>Outfit color, darker (trousers, boots).</summary>
        OutfitDark = 4,
        /// <summary>Uses <see cref="PrimitivePiece.fixedColor"/> (metal, wood, teeth...).</summary>
        Fixed = 5,
    }

    /// <summary>
    /// One Unity primitive used to build placeholder characters and weapons until real models exist.
    /// Public fields so it reads cleanly in the Inspector and can be built from editor scripts.
    /// </summary>
    [Serializable]
    public struct PrimitivePiece
    {
        public PrimitiveType shape;
        public PartAnchor anchor;
        public Vector3 position;
        public Vector3 rotation;
        public Vector3 scale;
        public PieceTint tint;
        public Color fixedColor;

        public PrimitivePiece(PrimitiveType shape, PartAnchor anchor, Vector3 position, Vector3 scale,
            PieceTint tint, Vector3 rotation = default, Color fixedColor = default)
        {
            this.shape = shape;
            this.anchor = anchor;
            this.position = position;
            this.rotation = rotation;
            this.scale = scale;
            this.tint = tint;
            this.fixedColor = fixedColor;
        }
    }
}
