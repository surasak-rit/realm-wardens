using UnityEngine;

namespace RealmWardens.Creation
{
    /// <summary>One screen of the character creator. Reads the flow, forwards clicks to it.</summary>
    public abstract class CreationView : MonoBehaviour
    {
        protected CharacterCreationController Controller { get; private set; }

        public void Bind(CharacterCreationController controller)
        {
            Controller = controller;
            OnBind();
        }

        protected abstract void OnBind();

        /// <summary>Called after every change while this view is visible.</summary>
        public abstract void Refresh();

        public void SetVisible(bool visible)
        {
            if (gameObject.activeSelf != visible) gameObject.SetActive(visible);
        }
    }
}
