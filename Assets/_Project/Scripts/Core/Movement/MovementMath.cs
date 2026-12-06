using System;
using System.Numerics;

namespace RealmWardens.Core.Movement
{
    /// <summary>
    /// Pure movement math for the player (GDD 3.3): stick → world direction (relative to the
    /// fixed camera yaw), acceleration toward the target velocity, and turning to face the movement.
    /// World plane is X/Z; yaw is degrees clockwise from +Z (Unity convention).
    /// </summary>
    public static class MovementMath
    {
        /// <summary>
        /// Converts stick input (x = right, y = up/forward, length ≤ 1) into a world X/Z direction
        /// as seen from a camera rotated <paramref name="cameraYawDegrees"/> around Y. Length is kept (≤ 1).
        /// </summary>
        public static Vector2 InputToWorld(Vector2 input, float cameraYawDegrees)
        {
            float length = input.Length();
            if (length > 1f) input /= length;
            double rad = cameraYawDegrees * Math.PI / 180.0;
            float sin = (float)Math.Sin(rad), cos = (float)Math.Cos(rad);
            // Rotate clockwise by yaw: forward (0,1) → (sin, cos).
            return new Vector2(input.X * cos + input.Y * sin, -input.X * sin + input.Y * cos);
        }

        /// <summary>Moves <paramref name="current"/> toward <paramref name="target"/> by at most acceleration × dt.</summary>
        public static Vector2 Accelerate(Vector2 current, Vector2 target, float acceleration, float dt)
        {
            var delta = target - current;
            float maxStep = acceleration * dt;
            float length = delta.Length();
            if (length <= maxStep || length <= 0f) return target;
            return current + delta / length * maxStep;
        }

        /// <summary>Yaw (degrees, 0 = +Z, 90 = +X) that faces a world X/Z direction.</summary>
        public static float YawFromDirection(Vector2 worldXZ) =>
            (float)(Math.Atan2(worldXZ.X, worldXZ.Y) * 180.0 / Math.PI);

        /// <summary>Signed shortest angle from a to b, in (-180, 180].</summary>
        public static float DeltaAngle(float a, float b)
        {
            float d = (b - a) % 360f;
            if (d > 180f) d -= 360f;
            else if (d <= -180f) d += 360f;
            return d;
        }

        /// <summary>Turns from <paramref name="currentYaw"/> toward <paramref name="targetYaw"/> by at most degreesPerSecond × dt.</summary>
        public static float TurnTowards(float currentYaw, float targetYaw, float degreesPerSecond, float dt)
        {
            float delta = DeltaAngle(currentYaw, targetYaw);
            float step = degreesPerSecond * dt;
            if (Math.Abs(delta) <= step) return Normalize(currentYaw + delta);
            return Normalize(currentYaw + Math.Sign(delta) * step);
        }

        /// <summary>Yaw in [0, 360).</summary>
        public static float Normalize(float yaw)
        {
            yaw %= 360f;
            return yaw < 0f ? yaw + 360f : yaw;
        }
    }
}
