using RealmWardens.Character;
using RealmWardens.Classes;
using UnityEngine;

namespace RealmWardens.Player
{
    /// <summary>
    /// Drives the character's animation from gameplay (GDD 3.3):
    /// a Humanoid rig gets the shared base controller + the class Override Controller;
    /// the primitive placeholder rig gets <see cref="PlaceholderRigAnimator"/> instead.
    /// Combat (Phase 3) calls PlayAttack / PlayHit / SetDead. The context menu triggers them for testing.
    /// </summary>
    public sealed class PlayerAnimator : MonoBehaviour
    {
        [Tooltip("Shared Humanoid base controller (Idle/Run/Hit/Death/Victory + upper-body Attack layer).")]
        [SerializeField] private RuntimeAnimatorController _baseController;
        [SerializeField] private CharacterAppearance _appearance;
        [SerializeField] private PlaceholderRigAnimator _placeholder;
        [SerializeField] private PlayerController _controller;
        [Tooltip("Damping for the Speed parameter (seconds).")]
        [SerializeField] private float _speedDamping = 0.08f;

        private ClassDefinition _class;
        private Animator _animator;
        private bool _dead;

        public RuntimeAnimatorController BaseController => _baseController;

        /// <summary>Call after the appearance is built (and again if the class or rig changes).</summary>
        public void Bind(ClassDefinition cls)
        {
            _class = cls;
            _animator = _appearance != null ? _appearance.RigAnimator : null;
            ClassAnimatorBinder.Apply(_animator, cls, _baseController);
        }

        /// <param name="comboIndex">Position in the class combo (placeholder fists: jab, jab, uppercut); -1 = unknown.</param>
        public void PlayAttack(float attackSpeed = 1f, int comboIndex = -1)
        {
            if (_dead) return;
            if (_animator != null)
            {
                _animator.SetFloat(PlayerAnimatorParams.AttackSpeedId, attackSpeed);
                _animator.SetTrigger(PlayerAnimatorParams.AttackId);
            }
            else if (_placeholder != null && _class != null)
            {
                _placeholder.AttackSpeed = attackSpeed;
                _placeholder.PlayAttack(_class.WeaponType, comboIndex);
            }
        }

        /// <summary>
        /// A later shot of the same attack (burst). The placeholder rig recoils / re-releases; the Humanoid
        /// Animator keeps playing the attack clip it started (no re-trigger, so the clip is not cut).
        /// </summary>
        public void PlayFollowUpShot()
        {
            if (_dead || _animator != null) return;
            if (_placeholder != null && _class != null) _placeholder.PlayFollowUpShot(_class.WeaponType);
        }

        public void PlayHit()
        {
            if (_dead) return;
            if (_animator != null) _animator.SetTrigger(PlayerAnimatorParams.HitId);
            else if (_placeholder != null) _placeholder.PlayHit();
        }

        public void PlayVictory()
        {
            if (_dead) return;
            if (_animator != null) _animator.SetTrigger(PlayerAnimatorParams.VictoryId);
            else if (_placeholder != null) _placeholder.PlayVictory();
        }

        public void SetDead(bool dead)
        {
            _dead = dead;
            if (_animator != null) _animator.SetBool(PlayerAnimatorParams.DeadId, dead);
            else if (_placeholder != null) _placeholder.SetDead(dead);
            if (_controller != null) _controller.SetLocked(dead);
        }

        private void Update()
        {
            float speed01 = _controller != null ? _controller.Speed01 : 0f;
            if (_animator != null) _animator.SetFloat(PlayerAnimatorParams.SpeedId, speed01, _speedDamping, Time.deltaTime);
            else if (_placeholder != null) _placeholder.SetSpeed01(speed01);
        }

        [ContextMenu("Test/Attack")] private void TestAttack() => PlayAttack();
        [ContextMenu("Test/Hit")] private void TestHit() => PlayHit();
        [ContextMenu("Test/Victory")] private void TestVictory() => PlayVictory();
        [ContextMenu("Test/Toggle Death")] private void TestDeath() => SetDead(!_dead);
    }
}
