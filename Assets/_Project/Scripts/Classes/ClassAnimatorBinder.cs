using UnityEngine;

namespace RealmWardens.Classes
{
    /// <summary>
    /// Picks the animator controller for a class (CLAUDE.md §2): the class's Animator Override
    /// Controller when it overrides the shared base controller, otherwise the base itself.
    /// </summary>
    public static class ClassAnimatorBinder
    {
        public static RuntimeAnimatorController Resolve(ClassDefinition cls, RuntimeAnimatorController baseController)
        {
            if (cls == null || cls.AnimatorOverride == null) return baseController;
            var over = cls.AnimatorOverride;
            if (baseController != null && over.runtimeAnimatorController != baseController)
                Debug.LogWarning($"[Animator] Override for class '{cls.Id}' is based on '{over.runtimeAnimatorController?.name}', " +
                                 $"not the shared base '{baseController.name}'.", cls);
            return over;
        }

        /// <summary>Assigns the resolved controller to <paramref name="animator"/> (no-op if null).</summary>
        public static void Apply(Animator animator, ClassDefinition cls, RuntimeAnimatorController baseController)
        {
            if (animator == null) return;
            var controller = Resolve(cls, baseController);
            if (controller != null && animator.runtimeAnimatorController != controller)
                animator.runtimeAnimatorController = controller;
        }
    }
}
