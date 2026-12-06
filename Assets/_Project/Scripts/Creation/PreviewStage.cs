using RealmWardens.Character;
using RealmWardens.Core.Character;
using UnityEngine;

namespace RealmWardens.Creation
{
    /// <summary>
    /// The 3D turntable in the creator: drag to rotate, plus a hop on race change and a sample
    /// attack per weapon. Motion comes from <see cref="PlaceholderRigAnimator"/> (shared with gameplay).
    /// </summary>
    public sealed class PreviewStage : MonoBehaviour
    {
        [SerializeField] private CharacterAppearance _appearance;
        [SerializeField] private PlaceholderRigAnimator _motion;
        [Tooltip("Rotated by dragging. Usually the parent of the appearance.")]
        [SerializeField] private Transform _turntable;
        [SerializeField] private float _degreesPerPixel = 0.35f;

        public CharacterAppearance Appearance => _appearance;

        public void Rotate(float pixels)
        {
            if (_turntable != null) _turntable.Rotate(0f, -pixels * _degreesPerPixel, 0f, Space.Self);
        }

        public void PlayHop()
        {
            if (_motion != null) _motion.PlayHop();
        }

        public void PlayAttackDemo(WeaponType weapon)
        {
            if (_motion != null) _motion.PlayAttack(weapon);
        }
    }
}
