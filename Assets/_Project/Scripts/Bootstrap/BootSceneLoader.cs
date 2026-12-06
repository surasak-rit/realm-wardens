using UnityEngine;
using UnityEngine.SceneManagement;

namespace RealmWardens.Bootstrap
{
    /// <summary>
    /// Lives in the Boot scene (build index 0). Loads the first real scene.
    /// Phase 1 changes the target to CharacterCreation when no profile exists.
    /// </summary>
    public sealed class BootSceneLoader : MonoBehaviour
    {
        [SerializeField] private string _firstScene = "Sandbox";

        private void Start()
        {
            if (string.IsNullOrEmpty(_firstScene))
            {
                Debug.LogError("[Boot] First scene is not set.", this);
                return;
            }
            SceneManager.LoadScene(_firstScene);
        }
    }
}
