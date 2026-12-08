using System;

namespace RealmWardens.Core.Chibi
{
    /// <summary>
    /// Body measurements of one race × build in metres (CharacterArt-Chibi 2.1–2.2). Character faces +Z,
    /// its right is +X, up is +Y. Pure data: the Unity side keeps these in <c>RaceBodySpec</c> assets.
    /// </summary>
    [Serializable]
    public sealed class ChibiBodySpec
    {
        public string raceId = "human";
        public float totalH = 1.05f;
        public float hipsY = 0.36f;
        public float neckY = 0.66f;
        public float headR = 0.19f;
        /// <summary>Head pivot above the neck (Dwarf 0.02).</summary>
        public float headLift = 0.04f;
        public float shoulderHalfW = 0.12f;
        public float upperArmLen = 0.12f;
        public float foreArmLen = 0.10f;
        public float handSize = 0.075f;
        public float hipHalfW = 0.075f;
        public float armR = 0.035f;
        public float legR = 0.045f;
        public float footLen = 0.11f;
        public float torsoWidth = 0.20f;
        public float torsoDepth = 0.15f;
        /// <summary>Waist width multiplier (Build A 0.9).</summary>
        public float waist = 0.9f;
        public BodyBuild build = BodyBuild.A;

        // Build B multipliers (CharacterArt-Chibi 2.2).
        public const float BuildBShoulder = 1.12f;
        public const float BuildBTorso = 1.10f;
        public const float BuildBLimb = 1.10f;

        public ChibiBodySpec Clone() => (ChibiBodySpec)MemberwiseClone();

        /// <summary>Copy for the given build. Bone heights (Y) never change between builds.</summary>
        public ChibiBodySpec WithBuild(BodyBuild b)
        {
            var s = Clone();
            if (build == b) return s;
            float k = b == BodyBuild.B ? 1f : -1f; // A→B multiplies, B→A divides
            s.shoulderHalfW = Scale(shoulderHalfW, BuildBShoulder, k);
            s.torsoWidth = Scale(torsoWidth, BuildBTorso, k);
            s.torsoDepth = Scale(torsoDepth, BuildBTorso, k);
            s.armR = Scale(armR, BuildBLimb, k);
            s.legR = Scale(legR, BuildBLimb, k);
            s.waist = b == BodyBuild.A ? 0.9f : 1f;
            s.build = b;
            return s;
        }

        private static float Scale(float v, float m, float k) => k > 0f ? v * m : v / m;

        public static ChibiBodySpec Human() => new ChibiBodySpec
        {
            raceId = "human", totalH = 1.05f, hipsY = 0.36f, neckY = 0.66f, headR = 0.19f, headLift = 0.04f,
            shoulderHalfW = 0.12f, upperArmLen = 0.12f, foreArmLen = 0.10f, handSize = 0.075f, hipHalfW = 0.075f,
            armR = 0.035f, legR = 0.045f, footLen = 0.11f, torsoWidth = 0.20f, torsoDepth = 0.15f,
        };

        public static ChibiBodySpec Elf() => new ChibiBodySpec
        {
            raceId = "elf", totalH = 1.12f, hipsY = 0.42f, neckY = 0.74f, headR = 0.18f, headLift = 0.04f,
            shoulderHalfW = 0.11f, upperArmLen = 0.13f, foreArmLen = 0.11f, handSize = 0.07f, hipHalfW = 0.07f,
            armR = 0.03f, legR = 0.04f, footLen = 0.11f, torsoWidth = 0.18f, torsoDepth = 0.13f,
        };

        public static ChibiBodySpec Dwarf() => new ChibiBodySpec
        {
            raceId = "dwarf", totalH = 0.92f, hipsY = 0.25f, neckY = 0.54f, headR = 0.2f, headLift = 0.02f,
            shoulderHalfW = 0.15f, upperArmLen = 0.11f, foreArmLen = 0.09f, handSize = 0.085f, hipHalfW = 0.09f,
            armR = 0.048f, legR = 0.058f, footLen = 0.14f, torsoWidth = 0.28f, torsoDepth = 0.2f,
        };

        public static ChibiBodySpec Orc() => new ChibiBodySpec
        {
            raceId = "orc", totalH = 1.12f, hipsY = 0.38f, neckY = 0.72f, headR = 0.19f, headLift = 0.04f,
            shoulderHalfW = 0.17f, upperArmLen = 0.14f, foreArmLen = 0.12f, handSize = 0.095f, hipHalfW = 0.09f,
            armR = 0.052f, legR = 0.058f, footLen = 0.13f, torsoWidth = 0.3f, torsoDepth = 0.2f,
        };

        /// <summary>Preset by race id (table 2.1), Build A. Null for unknown ids.</summary>
        public static ChibiBodySpec ForRace(string raceId)
        {
            switch (raceId)
            {
                case "human": return Human();
                case "elf": return Elf();
                case "dwarf": return Dwarf();
                case "orc": return Orc();
                default: return null;
            }
        }
    }
}
