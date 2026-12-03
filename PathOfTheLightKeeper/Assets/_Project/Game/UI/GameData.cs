using UnityEngine;

namespace LightKeeper.Game.UI
{
    /// <summary>
    /// Links every data file the game reads, so a built game (the web demo) finds them too.
    /// The editor can read Assets/ by path; a build can't, and the battle is added at run time with no scene to link its rules.
    /// Lives in Resources/GameData.asset. Rewriting the JSON keeps the links (they follow the file's GUID).
    /// </summary>
    [CreateAssetMenu(menuName = "Light Keeper/Game Data")]
    public class GameData : ScriptableObject
    {
        public TextAsset rules, castle, dialog, farluck, story, sparringMap;

        static GameData links;

        /// <summary>The data file at that Assets path (as the editor names it), or null.</summary>
        public static TextAsset Get(string path)
        {
            if (links == null) links = Resources.Load<GameData>("GameData");
            if (links == null || string.IsNullOrEmpty(path)) return null;
            if (path.EndsWith("Rules/rules.json")) return links.rules;
            if (path.EndsWith("Castle/castle.json")) return links.castle;
            if (path.EndsWith("Dialog/castle-comet.json")) return links.dialog;
            if (path.EndsWith("Farluck/farluck.json")) return links.farluck;
            if (path.EndsWith("Story/story.json")) return links.story;
            if (path.EndsWith("Maps/sparring-3v3.json")) return links.sparringMap;
            return null;
        }
    }
}
