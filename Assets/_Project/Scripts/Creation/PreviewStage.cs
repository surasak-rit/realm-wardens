using RealmWardens.Character;
using RealmWardens.Core.Character;
using UnityEngine;

namespace RealmWardens.Creation
{
    /// <summary>
    /// The 3D turntable in the creator: drag to rotate, idle bob, a hop on race change and a sample
    /// attack per weapon (procedural placeholders until the Humanoid animations arrive in Phase 2).
    /// </summary>
    public sealed class PreviewStage : MonoBehaviour
    {
        [SerializeField] private CharacterAppearance _appearance;
        [Tooltip("Rotated by dragging. Usually the parent of the appearance.")]
        [SerializeField] private Transform _turntable;
        [SerializeField] private float _degreesPerPixel = 0.35f;
        [SerializeField] private float _bobHeight = 0.025f;
        [SerializeField] private float _bobSpeed = 2.2f;
        [SerializeField] private float _hopHeight = 0.25f;
        [SerializeField] private float _hopDuration = 0.35f;
        [SerializeField] private float _attackDuration = 0.5f;

        private enum Demo { None, Swing, Smash, Punch, Aim, Lash }

        private Demo _demo;
        private float _demoTime;
        private float _hopTime = -1f;

        public CharacterAppearance Appearance => _appearance;

        public void Rotate(float pixels)
        {
            if (_turntable != null) _turntable.Rotate(0f, -pixels * _degreesPerPixel, 0f, Space.Self);
        }

        public void PlayHop() => _hopTime = 0f;

        public void PlayAttackDemo(WeaponType weapon)
        {
            switch (weapon)
            {
                case WeaponType.Fists: _demo = Demo.Punch; break;
                case WeaponType.Sword: _demo = Demo.Swing; break;
                case WeaponType.Mace: _demo = Demo.Smash; break;
                case WeaponType.Whip: _demo = Demo.Lash; break;
                default: _demo = Demo.Aim; break; // Staff, Bow, Gun
            }
            _demoTime = 0f;
        }

        private void Update()
        {
            if (_appearance == null || !_appearance.IsBuilt) return;
            float dt = Time.deltaTime;

            // Idle bob + hop
            float y = Mathf.Sin(Time.time * _bobSpeed) * _bobHeight;
            if (_hopTime >= 0f)
            {
                _hopTime += dt;
                float h = _hopTime / _hopDuration;
                if (h >= 1f) _hopTime = -1f;
                else y += Mathf.Sin(h * Mathf.PI) * _hopHeight;
            }
            var root = _appearance.VisualRoot;
            var p = root.localPosition;
            p.y = y;
            root.localPosition = p;

            // Sample attack
            var armR = _appearance.GetAnchor(PartAnchor.ArmRight);
            var armL = _appearance.GetAnchor(PartAnchor.ArmLeft);
            if (_demo == Demo.None) return;

            _demoTime += dt;
            float t = Mathf.Clamp01(_demoTime / _attackDuration);
            Quaternion right = Quaternion.identity, left = Quaternion.identity;
            switch (_demo)
            {
                case Demo.Swing: // raise then cut down-forward
                    right = Quaternion.Euler(Curve(t, -150f, 20f), 0f, Curve(t, -20f, 10f));
                    break;
                case Demo.Smash: // big overhead slam
                    right = Quaternion.Euler(Curve(t, -170f, 0f), 0f, 0f);
                    left = right;
                    break;
                case Demo.Punch: // right-left-right jabs
                    float phase = t * 3f;
                    int jab = Mathf.Min(2, (int)phase);
                    float j = Mathf.Sin((phase - jab) * Mathf.PI) * -90f;
                    if (jab == 1) left = Quaternion.Euler(j, 0f, 0f);
                    else right = Quaternion.Euler(j, 0f, 0f);
                    break;
                case Demo.Lash: // sideways sweep
                    right = Quaternion.Euler(-80f, Curve(t, -70f, 80f), 0f);
                    break;
                case Demo.Aim: // raise forward, hold, small recoil
                    float raise = Mathf.Sin(Mathf.Min(1f, t * 2.5f) * Mathf.PI * 0.5f);
                    float recoil = t > 0.6f && t < 0.75f ? 12f : 0f;
                    right = Quaternion.Euler(-90f * raise + recoil, 0f, 0f);
                    left = Quaternion.Euler(-70f * raise, 0f, 0f);
                    break;
            }
            if (t >= 1f)
            {
                _demo = Demo.None;
                right = left = Quaternion.identity;
            }
            if (armR != null && armR != root) armR.localRotation = right;
            if (armL != null && armL != root) armL.localRotation = left;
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
