using System.Numerics;
using NUnit.Framework;
using RealmWardens.Core.Movement;

namespace RealmWardens.Tests
{
    public class MovementMathTests
    {
        private const double Eps = 1e-4;

        [Test]
        public void Joystick_DeadZoneIsZero_RimIsOne()
        {
            var o = new Vector2(100, 100);
            Assert.AreEqual(Vector2.Zero, JoystickMath.Evaluate(o, new Vector2(105, 100), 100f, 0.1f));
            var full = JoystickMath.Evaluate(o, new Vector2(200, 100), 100f, 0.1f);
            Assert.AreEqual(1f, full.X, Eps);
            Assert.AreEqual(0f, full.Y, Eps);
            var beyond = JoystickMath.Evaluate(o, new Vector2(100, 400), 100f, 0.1f);
            Assert.AreEqual(1f, beyond.Length(), Eps);
        }

        [Test]
        public void Joystick_RescalesAfterDeadZone()
        {
            // Half way between dead zone (0.2) and rim → 0.5.
            var v = JoystickMath.Evaluate(Vector2.Zero, new Vector2(0, 60), 100f, 0.2f);
            Assert.AreEqual(0.5f, v.Y, Eps);
            Assert.AreEqual(0f, v.X, Eps);
        }

        [Test]
        public void Joystick_OriginFollowsFingerPastRim()
        {
            var origin = JoystickMath.FollowOrigin(Vector2.Zero, new Vector2(300, 0), 100f);
            Assert.AreEqual(200f, origin.X, Eps);
            Assert.AreEqual(Vector2.Zero, JoystickMath.FollowOrigin(Vector2.Zero, new Vector2(50, 50), 100f));
            var knob = JoystickMath.KnobOffset(Vector2.Zero, new Vector2(0, -300), 100f);
            Assert.AreEqual(-100f, knob.Y, Eps);
        }

        [Test]
        public void InputToWorld_CameraYawRotatesInput()
        {
            var noYaw = MovementMath.InputToWorld(new Vector2(0, 1), 0f);
            Assert.AreEqual(0f, noYaw.X, Eps);
            Assert.AreEqual(1f, noYaw.Y, Eps);

            // Camera turned to face +X: pushing "up" moves toward +X; pushing "right" toward -Z.
            var up = MovementMath.InputToWorld(new Vector2(0, 1), 90f);
            Assert.AreEqual(1f, up.X, Eps);
            Assert.AreEqual(0f, up.Y, Eps);
            var right = MovementMath.InputToWorld(new Vector2(1, 0), 90f);
            Assert.AreEqual(0f, right.X, Eps);
            Assert.AreEqual(-1f, right.Y, Eps);

            Assert.AreEqual(1f, MovementMath.InputToWorld(new Vector2(3, 4), 0f).Length(), Eps);
        }

        [Test]
        public void Accelerate_StepsAndSnaps()
        {
            var v = MovementMath.Accelerate(Vector2.Zero, new Vector2(10, 0), 20f, 0.1f);
            Assert.AreEqual(2f, v.X, Eps);
            Assert.AreEqual(new Vector2(10, 0), MovementMath.Accelerate(new Vector2(9.5f, 0), new Vector2(10, 0), 20f, 0.1f));
        }

        [Test]
        public void Yaw_FromDirection()
        {
            Assert.AreEqual(0f, MovementMath.YawFromDirection(new Vector2(0, 1)), Eps);
            Assert.AreEqual(90f, MovementMath.YawFromDirection(new Vector2(1, 0)), Eps);
            Assert.AreEqual(180f, System.Math.Abs(MovementMath.YawFromDirection(new Vector2(0, -1))), Eps);
        }

        [Test]
        public void TurnTowards_TakesShortestWay()
        {
            Assert.AreEqual(-10f, MovementMath.DeltaAngle(5f, 355f), Eps);
            Assert.AreEqual(350f, MovementMath.TurnTowards(10f, 300f, 20f, 1f), Eps);    // 10 → 350 (wraps)
            Assert.AreEqual(300f, MovementMath.TurnTowards(310f, 300f, 720f, 0.1f), Eps); // snaps when close
            Assert.AreEqual(90f, MovementMath.TurnTowards(0f, 90f, 90f, 1f), Eps);
        }
    }
}
