using RealmWardens.Core.Save;
using RealmWardens.Core.Services;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RealmWardens.Bootstrap
{
    /// <summary>
    /// Lives in the Boot scene (build index 0). No character yet → character creator; otherwise → the game.
    /// </summary>
    public sealed class BootSceneLoader : MonoBehaviour
    {
        [SerializeField] private string _creationScene = "CharacterCreation";
        [SerializeField] private string _gameScene = "Sandbox";

        private void Start()
        {
            string target = HasCharacter() ? _gameScene : _creationScene;
            if (string.IsNullOrEmpty(target))
            {
                Debug.LogError("[Boot] Target scene is not set.", this);
                return;
            }
            SceneManager.LoadScene(target);
        }

        private static bool HasCharacter()
        {
            if (!ServiceLocator.Global.TryGet<SaveSystem<GameSaveData>>(out var save) || save.Data == null)
                return false;
            return save.Data.HasCharacter;
        }
    }
}
