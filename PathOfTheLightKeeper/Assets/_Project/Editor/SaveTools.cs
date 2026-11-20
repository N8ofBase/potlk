using LightKeeper.Game.Story;
using UnityEditor;
using UnityEngine;

namespace LightKeeper.EditorTools
{
    /// <summary>Light Keeper → Start Over: deletes your save, so the next Play from Start.unity makes a new Keeper.</summary>
    public static class SaveTools
    {
        [MenuItem("Light Keeper/Start Over (delete my save)")]
        public static void StartOver()
        {
            if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Start Over", "Stop Play mode first.", "OK"); return; }
            if (!GameSave.Exists) { EditorUtility.DisplayDialog("Start Over", "There's no save yet. Press Play in Start.unity to begin.", "OK"); return; }
            if (!EditorUtility.DisplayDialog("Start Over", "Delete your Keeper and all progress? This can't be undone.", "Delete", "Cancel")) return;
            GameSave.Delete();
            Debug.Log("Save deleted: " + GameSave.FilePath + ". Open Scenes/Start and press Play for a new Keeper.");
        }

        [MenuItem("Light Keeper/Show My Save File")]
        public static void ShowSave() => EditorUtility.RevealInFinder(GameSave.Exists ? GameSave.FilePath : Application.persistentDataPath);
    }
}
