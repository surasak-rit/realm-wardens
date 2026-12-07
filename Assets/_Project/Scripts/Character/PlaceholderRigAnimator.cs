using RealmWardens.Core.Character;
using UnityEngine;

namespace RealmWardens.Character
{
    /// <summary>
    /// Procedural motion for the primitive placeholder rig, which has no Humanoid Animator.
    /// Run cycle: legs swing and lift (stepping), arms swing opposite and splay out (readable from the
    /// high 55° camera), body bounces with a small squash on each footfall, leans forward with speed and
    /// into turns, torso twists with the stride. Idle: breathing, arm sway, head drift.
    /// Movement eases in/out instead of snapping. Attacks move the whole body (<see cref="PlaceholderAttackMoves"/>):
    /// wind-up → snap strike → hold → recovery with body twist, lunge, lean, squash and a leg stance; sword
    /// forehand/backhand, jab-jab-uppercut, mace hop-slam, whip sweep, bow draw/release, gun recoil, staff thrust.
    /// Ranged weapons hold an aim pose while fighting. Also plays hit, death, victory and hop. Does nothing when the character uses a real Humanoid rig (its Animator plays clips).
    /// No allocation per frame.
    /// </summary>
    [RequireComponent(typeof(CharacterAppearance))]
    public sealed class PlaceholderRigAnimator : MonoBehaviour
    {
        // Field names changed on 2026-12-07 so scenes built earlier pick up the stronger defaults.
        [Header("Run cycle")]
        [Tooltip("Stride cycles per second at full speed (one cycle = left + right step).")]
        [SerializeField] private float _runCadence = 2.4f;
        [Tooltip("Stride cycles per second when just starting to move.")]
        [SerializeField] private float _walkCadence = 1.5f;
        [SerializeField] private float _legSwingDegrees = 48f;
        [Tooltip("How high a foot lifts while it swings forward (metres).")]
        [SerializeField] private float _stepLift = 0.07f;
        [SerializeField] private float _armSwingDegrees = 50f;
        [Tooltip("Arms open outward while running so the swing reads from above.")]
        [SerializeField] private float _armSplayDegrees = 14f;
        [SerializeField] private float _runBounce = 0.07f;
        [Tooltip("Squash on each footfall (0.08 = 8% shorter).")]
        [SerializeField] private float _footfallSquash = 0.07f;
        [SerializeField] private float _runLeanDegrees = 12f;
        [Tooltip("Extra lean while speeding up / back while stopping.")]
        [SerializeField] private float _accelerationLean = 4f;
        [Tooltip("Degrees of sideways lean per 100°/s of turning.")]
        [SerializeField] private float _turnLean = 6f;
        [SerializeField] private float _maxTurnLean = 14f;
        [SerializeField] private float _torsoTwistDegrees = 10f;
        [Tooltip("Seconds to blend between standing and running.")]
        [SerializeField] private float _moveBlendTime = 0.1f;

        [Header("Idle")]
        [SerializeField] private float _breathRate = 1.6f;
        [SerializeField] private float _breathScale = 0.03f;
        [SerializeField] private float _idleBob = 0.02f;
        [SerializeField] private float _idleArmSway = 4f;

        [Header("Attacks")]
        [Tooltip("Seconds per attack motion at attack speed 1 (faster attackers play it faster).")]
        [SerializeField] private float _attackDuration = 0.5f;
        [Tooltip("Ranged weapons keep their aim pose this long after the last shot.")]
        [SerializeField] private float _readyHoldTime = 1.6f;
        [Tooltip("Blend speed in/out of the aim pose (1/s).")]
        [SerializeField] private float _readyBlendSpeed = 7f;
        [Tooltip("Gun recoil per burst shot: arm climb in degrees.")]
        [SerializeField] private float _recoilDegrees = 16f;
        [Tooltip("How fast the recoil settles (1/s).")]
        [SerializeField] private float _recoilRecovery = 16f;
        [Tooltip("A new swing within this many seconds continues the chain (sword forehand → backhand).")]
        [SerializeField] private float _chainResetTime = 1.5f;
        [Tooltip("How much of the attack body twist / lunge remains while running (0..1).")]
        [SerializeField, Range(0f, 1f)] private float _attackBodyWhileRunning = 0.45f;

        [Header("One-shots")]
        [SerializeField] private float _hitDuration = 0.25f;
        [SerializeField] private float _deathDuration = 0.45f;
        [SerializeField] private float _hopHeight = 0.25f;
        [SerializeField] private float _hopDuration = 0.35f;
        [SerializeField] private float _victoryDuration = 1.2f;

        private const float TwoPi = Mathf.PI * 2f;

        private CharacterAppearance _appearance;

        // Rest pose captured from the built rig (re-captured whenever the appearance is rebuilt).
        private Transform _cachedRoot;
        private Transform _legR, _legL, _armR, _armL, _torso, _head;
        private Vector3 _rootScale, _legRPos, _legLPos, _torsoScale;
        private Quaternion _torsoRot, _headRot;

        private float _speed01;
        private float _move;
        private float _moveVelocity;
        private float _accelLean;
        private float _lastYaw;
        private float _turnRoll;
        private float _stridePhase;
        private float _time;

        private bool _attacking;
        private AttackMove _attackMove;
        private AttackTimeline _timeline;
        private RigPose _windUp, _strike, _mid;
        private bool _hasMid;
        private float _attackTime;
        private int _chain;
        private float _lastAttackAt = -100f;
        private WeaponType _readyWeapon;
        private RigPose _ready;
        private bool _hasReady;
        private float _engagedUntil = -1f;
        private float _readyWeight;
        private float _kick;
        private float _hitTime = -1f;
        private float _hopTime = -1f;
        private float _victoryTime = -1f;
        private float _deathTime = -1f;
        private bool _dead;

        /// <summary>Attack-speed multiplier for the sample attack (1 = normal).</summary>
        public float AttackSpeed { get; set; } = 1f;

        public bool IsAttacking => _attacking;

        private void Awake()
        {
            _appearance = GetComponent<CharacterAppearance>();
            _lastYaw = transform.eulerAngles.y;
        }

        /// <summary>0 = standing, 1 = full run speed.</summary>
        public void SetSpeed01(float speed01) => _speed01 = Mathf.Clamp01(speed01);

        public void PlayHop() => _hopTime = 0f;

        public void PlayHit()
        {
            if (!_dead) _hitTime = 0f;
        }

        public void PlayVictory()
        {
            if (!_dead) _victoryTime = 0f;
        }

        public void SetDead(bool dead)
        {
            if (dead == _dead) return;
            _dead = dead;
            _deathTime = dead ? 0f : -1f;
            if (dead)
            {
                _attacking = false;
                _engagedUntil = -1f;
                _kick = 0f;
            }
        }

        /// <summary>Plays the weapon's attack (preview / no combo info: fists and sword chain by themselves).</summary>
        public void PlayAttack(WeaponType weapon) => PlayAttack(weapon, -1);

        /// <summary>
        /// Plays the weapon's attack. <paramref name="comboIndex"/> = position in the class combo
        /// (fists: jab, jab, uppercut), or -1 when unknown.
        /// </summary>
        public void PlayAttack(WeaponType weapon, int comboIndex)
        {
            if (_dead) return;
            _chain = _time - _lastAttackAt <= _chainResetTime ? _chain + 1 : 0;
            _lastAttackAt = _time;
            _attackMove = AttackMoveRules.For(weapon, comboIndex, _chain);
            _timeline = PlaceholderAttackMoves.Describe(_attackMove, out _windUp, out _strike, out _mid, out _hasMid);
            _attacking = true;
            _attackTime = 0f;
            Engage(weapon);
        }

        /// <summary>
        /// Another shot of the same attack (burst). Guns kick with recoil; other weapons replay the release.
        /// </summary>
        public void PlayFollowUpShot(WeaponType weapon)
        {
            if (_dead) return;
            if (weapon == WeaponType.Gun)
            {
                _lastAttackAt = _time;
                Engage(weapon);
                _kick = 1f; // the aim pose holds; each shot kicks
            }
            else if (_attacking)
            {
                _lastAttackAt = _time;
                Engage(weapon);
                _attackTime = 0f; // replay the release / thrust
            }
            else
            {
                PlayAttack(weapon, -1);
            }
        }

        private void Engage(WeaponType weapon)
        {
            if (!AttackMoveRules.HoldsReadyPose(weapon))
            {
                _hasReady = false;
                return;
            }
            if (!_hasReady || _readyWeapon != weapon)
            {
                _readyWeapon = weapon;
                _hasReady = PlaceholderAttackMoves.ReadyPose(weapon, out _ready);
            }
            _engagedUntil = _time + _readyHoldTime;
        }

        private void Update()
        {
            if (_appearance == null || !_appearance.IsPlaceholderRig) return;
            var root = _appearance.VisualRoot;
            if (root != _cachedRoot) CacheRestPose(root);

            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            _time += dt;

            UpdateLocomotionState(dt);
            float move = _move;
            float idle = 1f - move;

            // Stride phase: cadence rises with speed; amplitudes scale with move so limbs settle when stopping.
            if (move > 0.001f)
                _stridePhase = (_stridePhase + dt * Mathf.Lerp(_walkCadence, _runCadence, move) * TwoPi) % TwoPi;
            float stride = Mathf.Sin(_stridePhase);
            float strideVel = Mathf.Cos(_stridePhase);
            float footfall = Mathf.Pow(Mathf.Abs(stride), 4f); // 1 at each foot contact
            float breath = Mathf.Sin(_time * _breathRate * TwoPi * 0.5f);

            // ── Body ──
            float y = (1f - Mathf.Abs(stride)) * _runBounce * move     // highest mid-stride, lowest at contact
                      + (breath * 0.5f + 0.5f) * _idleBob * idle;
            float pitch = _runLeanDegrees * move + _accelLean;
            float roll = _turnRoll * move;
            float squash = footfall * _footfallSquash * move;

            ApplyOneShots(dt, ref y, ref pitch, ref squash);

            // ── Attack (whole body) ──
            EvaluateAttack(dt, out var pose, out float attackWeight, out float readyWeight);
            float bodyWeight = Mathf.Lerp(_attackBodyWhileRunning, 1f, idle);
            float yaw = pose.Yaw * bodyWeight;
            float lunge = pose.Lunge * bodyWeight;
            pitch += pose.Pitch * bodyWeight;
            roll += pose.Roll * bodyWeight;
            y += pose.Lift;
            squash += pose.Squash;

            if (_dead)
            {
                _deathTime += dt;
                float d = Mathf.Clamp01(_deathTime / _deathDuration);
                pitch = Mathf.Lerp(pitch, -90f, d * d);
                roll = 0f;
                y = 0f;
                squash = 0f;
                yaw = 0f;
                lunge = 0f;
            }

            root.localPosition = new Vector3(0f, y, lunge);
            root.localRotation = Quaternion.Euler(pitch, yaw, roll);
            float stretch = 1f + squash * 0.5f;
            root.localScale = new Vector3(_rootScale.x * stretch, _rootScale.y * (1f - squash), _rootScale.z * stretch);

            if (_torso != null)
            {
                float breathe = 1f + breath * _breathScale * idle;
                _torso.localScale = new Vector3(_torsoScale.x, _torsoScale.y * breathe, _torsoScale.z);
                _torso.localRotation = _torsoRot * Quaternion.Euler(0f, stride * _torsoTwistDegrees * move + pose.TorsoYaw * bodyWeight, 0f);
            }
            if (_head != null)
            {
                // Head stays steadier than the body (counter-bob) and drifts a little when idle.
                float nod = -pitch * 0.25f + Mathf.Sin(_time * 0.7f) * 3f * idle;
                float tilt = Mathf.Sin(_time * 0.45f) * 4f * idle - roll * 0.3f;
                float look = -yaw * 0.8f; // keep the eyes on the target while the body twists (side-on archer)
                _head.localRotation = _headRot * Quaternion.Euler(_dead ? 0f : nod, _dead ? 0f : look, _dead ? 0f : tilt);
            }

            // ── Legs: swing + lift the foot that is moving forward ──
            float legAngle = _dead ? 0f : stride * _legSwingDegrees * move;
            float stance = _dead ? 0f : idle; // the attack stance fades out while running
            float liftR = Mathf.Max(0f, -strideVel) * _stepLift * move;
            float liftL = Mathf.Max(0f, strideVel) * _stepLift * move;
            if (_legR != null)
            {
                _legR.localRotation = Quaternion.Euler(legAngle + pose.LegR * stance, 0f, 0f);
                _legR.localPosition = _legRPos + new Vector3(0f, liftR, 0f);
            }
            if (_legL != null)
            {
                _legL.localRotation = Quaternion.Euler(-legAngle + pose.LegL * stance, 0f, 0f);
                _legL.localPosition = _legLPos + new Vector3(0f, liftL, 0f);
            }

            // ── Arms: opposite to the legs, opened outward; aim pose / attack / victory override ──
            float armAngle = -stride * _armSwingDegrees * move;
            float splay = _armSplayDegrees * move + (_idleArmSway + breath * _idleArmSway * 0.5f) * idle;
            float bend = -12f * move; // carry the arms slightly forward while running
            var right = Quaternion.Euler(armAngle + bend, 0f, splay);
            var left = Quaternion.Euler(-armAngle + bend, 0f, -splay);
            if (_victoryTime >= 0f)
            {
                right = Quaternion.Euler(-160f, 0f, 15f);
                left = Quaternion.Euler(-160f, 0f, -15f);
            }
            else if (!_dead)
            {
                if (readyWeight > 0f)
                {
                    right = Quaternion.Slerp(right, Quaternion.Euler(_ready.ArmR), readyWeight);
                    left = Quaternion.Slerp(left, Quaternion.Euler(_ready.ArmL), readyWeight);
                }
                if (attackWeight > 0f)
                {
                    right = Quaternion.Slerp(right, Quaternion.Euler(pose.ArmR), attackWeight);
                    left = Quaternion.Slerp(left, Quaternion.Euler(pose.ArmL), attackWeight);
                }
                if (_kick > 0.001f) // recoil: the gun climbs, the support hand follows
                {
                    right *= Quaternion.Euler(-_recoilDegrees * _kick, 0f, 0f);
                    left *= Quaternion.Euler(-_recoilDegrees * 0.6f * _kick, 0f, 0f);
                }
            }
            if (_armR != null) _armR.localRotation = right;
            if (_armL != null) _armL.localRotation = left;
        }

        /// <summary>Eases the move blend, and measures acceleration and turn rate for leaning.</summary>
        private void UpdateLocomotionState(float dt)
        {
            float target = _dead ? 0f : _speed01;
            float previous = _move;
            _move = Mathf.SmoothDamp(_move, target, ref _moveVelocity, _moveBlendTime, Mathf.Infinity, dt);
            float accel = (_move - previous) / dt; // 1/s
            _accelLean = Mathf.Lerp(_accelLean, Mathf.Clamp(accel * _accelerationLean * 0.15f, -_accelerationLean, _accelerationLean),
                1f - Mathf.Exp(-12f * dt));

            float yaw = transform.eulerAngles.y;
            float yawRate = Mathf.DeltaAngle(_lastYaw, yaw) / dt; // degrees/s, + = turning right
            _lastYaw = yaw;
            float targetRoll = Mathf.Clamp(-yawRate * _turnLean / 100f, -_maxTurnLean, _maxTurnLean);
            _turnRoll = Mathf.Lerp(_turnRoll, targetRoll, 1f - Mathf.Exp(-10f * dt));
        }

        private void ApplyOneShots(float dt, ref float y, ref float pitch, ref float squash)
        {
            if (_hopTime >= 0f)
            {
                _hopTime += dt;
                float h = _hopTime / _hopDuration;
                if (h >= 1f) _hopTime = -1f;
                else
                {
                    y += Mathf.Sin(h * Mathf.PI) * _hopHeight;
                    squash -= Mathf.Sin(h * Mathf.PI) * 0.08f; // stretch in the air
                }
            }
            if (_victoryTime >= 0f)
            {
                _victoryTime += dt;
                float v = _victoryTime / _victoryDuration;
                if (v >= 1f) _victoryTime = -1f;
                else y += Mathf.Abs(Mathf.Sin(v * Mathf.PI * 3f)) * _hopHeight;
            }
            if (_hitTime >= 0f)
            {
                _hitTime += dt;
                float h = _hitTime / _hitDuration;
                if (h >= 1f) _hitTime = -1f;
                else
                {
                    pitch -= Mathf.Sin(h * Mathf.PI) * 20f;
                    squash += Mathf.Sin(h * Mathf.PI) * 0.1f;
                }
            }
        }

        private void CacheRestPose(Transform root)
        {
            _cachedRoot = root;
            _rootScale = root.localScale;
            _legR = Anchor(PartAnchor.LegRight, root);
            _legL = Anchor(PartAnchor.LegLeft, root);
            _armR = Anchor(PartAnchor.ArmRight, root);
            _armL = Anchor(PartAnchor.ArmLeft, root);
            _torso = Anchor(PartAnchor.Torso, root);
            _head = Anchor(PartAnchor.Head, root);
            if (_legR != null) _legRPos = _legR.localPosition;
            if (_legL != null) _legLPos = _legL.localPosition;
            if (_torso != null)
            {
                _torsoScale = _torso.localScale;
                _torsoRot = _torso.localRotation;
            }
            if (_head != null) _headRot = _head.localRotation;
        }

        /// <summary>The anchor's transform, or null when the rig has no separate pivot for it.</summary>
        private Transform Anchor(PartAnchor anchor, Transform root)
        {
            var t = _appearance.GetAnchor(anchor);
            return t != null && t != root ? t : null;
        }

        /// <summary>
        /// Body offsets of the aim pose + current attack, the arm override weight of the attack, and of the aim pose.
        /// The attack pose is wind-up → strike (snap) → optional mid-recovery pose, faded in/out by its envelope.
        /// </summary>
        private void EvaluateAttack(float dt, out RigPose pose, out float attackWeight, out float readyWeight)
        {
            // Aim pose: held while engaged (ranged), blends out a while after the last shot.
            float readyTarget = !_dead && _hasReady && _time < _engagedUntil ? 1f : 0f;
            _readyWeight = Mathf.MoveTowards(_readyWeight, readyTarget, _readyBlendSpeed * dt);
            readyWeight = _hasReady ? Mathf.SmoothStep(0f, 1f, _readyWeight) : 0f;
            var basePose = _hasReady ? RigPose.Lerp(default, _ready, readyWeight) : default;

            _kick = _kick > 0.001f ? _kick * Mathf.Exp(-_recoilRecovery * dt) : 0f;

            attackWeight = 0f;
            pose = basePose;
            if (_attacking)
            {
                _attackTime += dt * Mathf.Max(0.1f, AttackSpeed);
                float t = _attackTime / Mathf.Max(0.05f, _attackDuration);
                if (t >= 1f)
                {
                    _attacking = false;
                }
                else
                {
                    var motion = RigPose.Lerp(_windUp, _strike, _timeline.Strike(t));
                    attackWeight = _timeline.Envelope(t);
                    pose = RigPose.Lerp(basePose, motion, attackWeight);
                    // Arms are absolute targets: the caller slerps them over the aim / run arms by attackWeight.
                    pose.ArmR = motion.ArmR;
                    pose.ArmL = motion.ArmL;
                    if (_hasMid)
                    {
                        // Applied on top of the fade so the reach (e.g. nocking the next arrow) reads fully.
                        float bump = _timeline.RecoveryBump(t);
                        pose = RigPose.Lerp(pose, _mid, bump);
                        attackWeight = Mathf.Max(attackWeight, bump);
                    }
                }
            }

            if (_kick > 0.001f)
            {
                pose.Pitch -= 5f * _kick;
                pose.Lunge -= 0.05f * _kick;
                pose.Squash += 0.03f * _kick;
            }
        }
    }
}
