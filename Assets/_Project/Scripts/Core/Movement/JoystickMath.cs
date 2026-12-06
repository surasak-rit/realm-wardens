using System;
using System.Numerics;

namespace RealmWardens.Core.Movement
{
    /// <summary>
    /// Floating virtual joystick (GDD 3.3): the stick appears where the finger lands.
    /// Works in screen pixels; output is a direction with length 0..1.
    /// </summary>
    public static class JoystickMath
    {
        /// <summary>
        /// Stick value for a finger at <paramref name="pointer"/> with the stick centred at <paramref name="origin"/>.
        /// Inside <paramref name="deadZone"/> (fraction of radius) the value is zero; outside it is
        /// rescaled so it still starts from 0 and reaches 1 at the rim.
        /// </summary>
        public static Vector2 Evaluate(Vector2 origin, Vector2 pointer, float radius, float deadZone)
        {
            if (radius <= 0f) throw new ArgumentOutOfRangeException(nameof(radius));
            deadZone = Clamp01(deadZone);

            var offset = (pointer - origin) / radius;
            float length = offset.Length();
            if (length <= deadZone || length <= 0f) return Vector2.Zero;

            var direction = offset / length;
            float magnitude = Math.Min(1f, length);
            if (deadZone < 1f) magnitude = (magnitude - deadZone) / (1f - deadZone);
            return direction * Clamp01(magnitude);
        }

        /// <summary>
        /// When the finger drags past the rim, the origin follows it so the player never has to
        /// return to where they first touched. Returns the new origin.
        /// </summary>
        public static Vector2 FollowOrigin(Vector2 origin, Vector2 pointer, float radius)
        {
            if (radius <= 0f) throw new ArgumentOutOfRangeException(nameof(radius));
            var offset = pointer - origin;
            float length = offset.Length();
            if (length <= radius) return origin;
            return pointer - offset / length * radius;
        }

        /// <summary>Knob position relative to the origin, clamped to the rim (for drawing).</summary>
        public static Vector2 KnobOffset(Vector2 origin, Vector2 pointer, float radius)
        {
            var offset = pointer - origin;
            float length = offset.Length();
            return length <= radius || length <= 0f ? offset : offset / length * radius;
        }

        private static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
    }
}
