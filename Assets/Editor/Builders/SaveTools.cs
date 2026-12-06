using System.IO;
using RealmWardens.Bootstrap;
using RealmWardens.Core.Save;
using UnityEditor;
using UnityEngine;

namespace RealmWardens.EditorTools
{
    public static class SaveTools
    {
        [MenuItem("Tools/RealmWardens/Save/Open Save Folder", priority = 100)]
        public static void OpenSaveFolder()
        {
            Directory.CreateDirectory(GameBootstrap.SaveDirectory);
            EditorUtility.RevealInFinder(GameBootstrap.SaveDirectory);
        }

        [MenuItem("Tools/RealmWardens/Save/Delete Save", priority = 101)]
        public static void DeleteSave()
        {
            if (Application.isPlaying)
            {
                EditorUtility.DisplayDialog("Delete Save", "Stop Play Mode first.", "OK");
                return;
            }
            if (!EditorUtility.DisplayDialog("Delete Save", "Delete the local save file (and its backup)?", "Delete", "Cancel"))
                return;

            new FileSaveStorage(GameBootstrap.SaveDirectory).Delete("save");
            Debug.Log("[Save] Local save deleted.");
        }
    }
}
