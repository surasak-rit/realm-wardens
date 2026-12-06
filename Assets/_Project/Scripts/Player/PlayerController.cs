using RealmWardens.Core.Movement;
using UnityEngine;
#if RW_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace RealmWardens.Player
{
    /// <summary>
    /// Moves the player with a CharacterController (GDD 3.3): stick/WASD → world direction relative to
    /// the fixed camera, smooth acceleration, turns to face the movement. Speed comes from stats.
    /// Math lives in <see cref="MovementMath"/> (pure C#, tested). No allocation per frame.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerController : MonoBehaviour
    {
#if RW_INPUT_SYSTEM
        [Tooltip("Gameplay/Move from RealmWardensInput (floating joystick writes to <Gamepad>/leftStick).")]
        [SerializeField] private InputActionReference _moveAction;
#endif
        [Tooltip("Used until stats are applied (e.g. no saved character). Normally set from MoveSpeed stat.")]
        [SerializeField] private float _fallbackMoveSpeed = 5f;
        [Tooltip("Metres per second², how fast the player reaches full speed / stops.")]
        [SerializeField] private float _acceleration = 40f;
        [SerializeField] private float _turnSpeed = 900f;
        [SerializeField] private float _gravity = -25f;
        [Tooltip("Camera whose yaw defines 'up' on the stick. Empty = Camera.main at start.")]
        [SerializeField] private Transform _cameraTransform;

        private CharacterController _body;
        private float _moveSpeed;
        private System.Numerics.Vector2 _velocity;
        private float _verticalSpeed;
        private float _yaw;
        private float _cameraYaw;
        private bool _locked;

        /// <summary>Current horizontal speed as a fraction of max speed (0..1), for animation.</summary>
        public float Speed01 => _moveSpeed > 0f ? Mathf.Clamp01(_velocity.Length() / _moveSpeed) : 0f;

        public float MoveSpeed => _moveSpeed;

        private void Awake()
        {
            _body = GetComponent<CharacterController>();
            _moveSpeed = _fallbackMoveSpeed;
            _yaw = transform.eulerAngles.y;
        }

        private void Start()
        {
            if (_cameraTransform == null && Camera.main != null) _cameraTransform = Camera.main.transform;
            // The camera never rotates (GDD 2), so its yaw is read once.
            _cameraYaw = _cameraTransform != null ? _cameraTransform.eulerAngles.y : 0f;
        }

#if RW_INPUT_SYSTEM
        private void OnEnable()
        {
            if (_moveAction != null) _moveAction.action.Enable();
        }
#endif

        /// <summary>Applies the MoveSpeed stat (race × class, later + gear/skills).</summary>
        public void SetMoveSpeed(float metresPerSecond) => _moveSpeed = Mathf.Max(0f, metresPerSecond);

        /// <summary>Stops reading input (death, victory, menus). Gravity still applies.</summary>
        public void SetLocked(bool locked)
        {
            _locked = locked;
            if (locked) _velocity = System.Numerics.Vector2.Zero;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            var input = _locked ? System.Numerics.Vector2.Zero : ReadInput();

            var direction = MovementMath.InputToWorld(input, _cameraYaw);
            _velocity = MovementMath.Accelerate(_velocity, direction * _moveSpeed, _acceleration, dt);

            if (direction.LengthSquared() > 0.0001f)
            {
                _yaw = MovementMath.TurnTowards(_yaw, MovementMath.YawFromDirection(direction), _turnSpeed, dt);
                transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            }

            if (_body.isGrounded && _verticalSpeed < 0f) _verticalSpeed = -2f; // keep grounded on slopes
            else _verticalSpeed += _gravity * dt;

            var motion = new Vector3(_velocity.X, _verticalSpeed, _velocity.Y) * dt;
            _body.Move(motion);

            // Don't keep pushing into walls: use the speed we actually achieved.
            if (dt > 0f)
            {
                var actual = _body.velocity;
                var achieved = new System.Numerics.Vector2(actual.x, actual.z);
                if (achieved.LengthSquared() < _velocity.LengthSquared()) _velocity = achieved;
            }
        }

        private System.Numerics.Vector2 ReadInput()
        {
#if RW_INPUT_SYSTEM
            if (_moveAction == null) return System.Numerics.Vector2.Zero;
            var v = _moveAction.action.ReadValue<Vector2>();
            return new System.Numerics.Vector2(v.x, v.y);
#else
            return System.Numerics.Vector2.Zero;
#endif
        }
    }
}
