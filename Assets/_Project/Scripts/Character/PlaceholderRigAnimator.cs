using RealmWardens.Core.Character;
using UnityEngine;

namespace RealmWardens.Character
{
    /// <summary>
    /// Procedural motion for the primitive placeholder rig, which has no Humanoid Animator:
    /// idle bob, run cycle (legs/arms swing), sample attacks per weapon, hit, death, victory and hop.
    /// Does nothing when the character uses a real Humanoid rig (its Animator plays clips instead).
    /// No allocation per frame.
    /// </summary>
    [RequireComponent(typeof(CharacterAppearance))]
    public sealed class PlaceholderRigAnimator : MonoBehaviour
    {
        [Header("Idle / run")]
        [SerializeField] private float _idleBobHeight = 0.025f;
        [SerializeField] private float _idleBobSpeed = 2.2f;
        [Tooltip("Stride cycles per second at full speed.")]
        [SerializeField] private float _strideRate = 2.6f;
        [SerializeField] private float _legSwing = 38f;
        [SerializeField] private float _armSwing = 28f;
        [SerializeField] private float _runBobHeight = 0.06f;
        [SerializeField] private float _runLean = 8f;

        [Header("One-shots")]
        [SerializeField] private float _attackDuration = 0.5f;
        [SerializeField] private float _hitDuration = 0.25f;
        [SerializeField] private float _deathDuration = 0.45f;
        [SerializeField] private float _hopHeight = 0.25f;
        [SerializeField] private float _hopDuration = 0.35f;
        [SerializeField] private float _victoryDuration = 1.2f;

        private enum Attack { None, Swing, Smash, Punch, Aim, Lash }

        private CharacterAppearance _appearance;
        private float _speed01;
        private float _stridePhase;
        private Attack _attack;
        private float _attackTime;
        private float _hitTime = -1f;
        private float _hopTime = -1f;
        private float _victoryTime = -1f;
        private float _deathTime = -1f;
        private bool _dead;

        /// <summary>Attack-speed multiplier for the sample attack (1 = normal).</summary>
        public float AttackSpeed { get; set; } = 1f;

        public bool IsAttacking => _attack != Attack.None;

        private void Awake() => _appearance = GetComponent<CharacterAppearance>();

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
            if (dead) _attack = Attack.None;
        }

        public void PlayAttack(WeaponType weapon)
        {
            if (_dead) return;
            switch (weapon)
            {
                case WeaponType.Fists: _attack = Attack.Punch; break;
                case WeaponType.Sword: _attack = Attack.Swing; break;
                case WeaponType.Mace: _attack = Attack.Smash; break;
                case WeaponType.Whip: _attack = Attack.Lash; break;
                default: _attack = Attack.Aim; break; // Staff, Bow, Gun
            }
            _attackTime = 0f;
        }

        private void Update()
        {
            if (_appearance == null || !_appearance.IsPlaceholderRig) return;
            float dt = Time.deltaTime;
            var root = _appearance.VisualRoot;

            // ── Body: bob, lean, hop, hit, death, victory ──
            float speed = _dead ? 0f : _speed01;
            _stridePhase = (_stridePhase + dt * _strideRate * speed * Mathf.PI * 2f) % (Mathf.PI * 2f);
            float stride = Mathf.Sin(_stridePhase);

            float y = Mathf.Sin(Time.time * _idleBobSpeed) * _idleBobHeight * (1f - speed)
                      + Mathf.Abs(stride) * _runBobHeight * speed;
            float pitch = _runLean * speed;

            if (_hopTime >= 0f)
            {
                _hopTime += dt;
                float h = _hopTime / _hopDuration;
                if (h >= 1f) _hopTime = -1f;
                else y += Mathf.Sin(h * Mathf.PI) * _hopHeight;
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
                else pitch -= Mathf.Sin(h * Mathf.PI) * 20f;
            }
            if (_dead)
            {
                _deathTime += dt;
                float d = Mathf.Clamp01(_deathTime / _deathDuration);
                pitch = Mathf.Lerp(pitch, -90f, d * d);
                y = 0f;
            }

            root.localPosition = new Vector3(0f, y, 0f);
            root.localRotation = Quaternion.Euler(pitch, 0f, 0f);

            // ── Legs ──
            float legAngle = stride * _legSwing * speed;
            SetLocalRotation(PartAnchor.LegRight, Quaternion.Euler(legAngle, 0f, 0f), root);
            SetLocalRotation(PartAnchor.LegLeft, Quaternion.Euler(-legAngle, 0f, 0f), root);

            // ── Arms: run swing, overridden by attack / victory ──
            float armAngle = -stride * _armSwing * speed;
            var right = Quaternion.Euler(armAngle, 0f, 0f);
            var left = Quaternion.Euler(-armAngle, 0f, 0f);
            if (_victoryTime >= 0f)
            {
                right = Quaternion.Euler(-160f, 0f, 0f);
                left = right;
            }
            else if (_attack != Attack.None)
            {
                EvaluateAttack(dt, ref right, ref left);
            }
            SetLocalRotation(PartAnchor.ArmRight, right, root);
            SetLocalRotation(PartAnchor.ArmLeft, left, root);
        }

        private void EvaluateAttack(float dt, ref Quaternion right, ref Quaternion left)
        {
            _attackTime += dt * Mathf.Max(0.1f, AttackSpeed);
            float t = Mathf.Clamp01(_attackTime / _attackDuration);
            switch (_attack)
            {
                case Attack.Swing: // raise then cut down-forward
                    right = Quaternion.Euler(Curve(t, -150f, 20f), 0f, Curve(t, -20f, 10f));
                    break;
                case Attack.Smash: // two-handed overhead slam
                    right = Quaternion.Euler(Curve(t, -170f, 0f), 0f, 0f);
                    left = right;
                    break;
                case Attack.Punch: // right-left-right jabs
                    float phase = t * 3f;
                    int jab = Mathf.Min(2, (int)phase);
                    var jabRot = Quaternion.Euler(Mathf.Sin((phase - jab) * Mathf.PI) * -90f, 0f, 0f);
                    if (jab == 1) left = jabRot;
                    else right = jabRot;
                    break;
                case Attack.Lash: // sideways sweep
                    right = Quaternion.Euler(-80f, Curve(t, -70f, 80f), 0f);
                    break;
                case Attack.Aim: // raise forward, hold, small recoil
                    float raise = Mathf.Sin(Mathf.Min(1f, t * 2.5f) * Mathf.PI * 0.5f);
                    float recoil = t > 0.6f && t < 0.75f ? 12f : 0f;
                    right = Quaternion.Euler(-90f * raise + recoil, 0f, 0f);
                    left = Quaternion.Euler(-70f * raise, 0f, 0f);
                    break;
            }
            if (t >= 1f) _attack = Attack.None;
        }

        private void SetLocalRotation(PartAnchor anchor, Quaternion rotation, Transform root)
        {
            var t = _appearance.GetAnchor(anchor);
            if (t != null && t != root) t.localRotation = rotation;
        }

        /// <summary>0 → wind-up (first 40%) → strike → back to 0.</summary>
        private static float Curve(float t, float windUp, float strike)
        {
            if (t < 0.4f) return Mathf.Lerp(0f, windUp, t / 0.4f);
            if (t < 0.7f) return Mathf.Lerp(windUp, strike, (t - 0.4f) / 0.3f);
            return Mathf.Lerp(strike, 0f, (t - 0.7f) / 0.3f);
        }
    }
}
