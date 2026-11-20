using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LightKeeper.Core.Castle;
using LightKeeper.Core.Dialog;
using LightKeeper.Core.Hero;
using UnityEngine;

namespace LightKeeper.Game.Story
{
    /// <summary>
    /// The save game (the prototype's S): where you are in the story, your Keeper, and what talking remembers.
    /// Saved as JSON in Application.persistentDataPath. Phases follow castle-comet.html: intro (the opening) → past
    /// (Create Your Past) → name → future → wake (the Barracks talk) → avatar (the long mirror) → castle.
    /// </summary>
    [Serializable]
    public sealed class GameSave
    {
        public const string Intro = "intro", Past = "past", Name = "name", Future = "future", Wake = "wake", Avatar = "avatar", Castle = "castle";
        public string phase = Intro;
        // the Keeper
        public string heroName, lifeform = "Sapien", role = "Brawler", style, feature = "Lucky", focus;
        public int skin, ability, ability3 = -1;
        public string pastLifeform, pastRole; public int pastSkin;
        public string diceBody = "gold", diceNumbers = "dark", diceFinish = "plain";
        public List<string> votes = new List<string>();
        // talking
        public List<string> clues = new List<string>(), warm = new List<string>(), met = new List<string>(), flags = new List<string>();
        // gear
        public List<string> gear = new List<string>();
        public string weapon, armor;
        /// <summary>Forged gear's bonuses (starting gear, not listed, is +1), and what the gear on now does in a fight.</summary>
        public List<Count> gearBonus = new List<Count>();
        public FightGear fightGear;
        /// <summary>A weapon is on (JsonUtility saves an empty one as "", not null).</summary>
        public bool Armed => !string.IsNullOrEmpty(weapon);
        // the castle: day, satchel, farm, kitchen, rooms built (Core/Castle)
        public LightKeeper.Core.Castle.CastleState castle = new LightKeeper.Core.Castle.CastleState();

        /// <summary>Tests and screenshots point this elsewhere so they never touch your real save.</summary>
        public static string PathOverride;
        public static string FilePath => PathOverride ?? Path.Combine(Application.persistentDataPath, "lightkeeper-save.json");
        public static bool Exists => File.Exists(FilePath);

        public static GameSave Load()
        {
            try { if (Exists) { var g = JsonUtility.FromJson<GameSave>(File.ReadAllText(FilePath)) ?? new GameSave(); g.castle?.Tidy(); return g; } }
            catch (Exception e) { Debug.LogWarning("Couldn't read the save, starting fresh: " + e.Message); }
            return new GameSave();
        }

        public void Save()
        {
            try { File.WriteAllText(FilePath, JsonUtility.ToJson(this, true)); SyncWeb(); }
            catch (Exception e) { Debug.LogWarning("Couldn't save: " + e.Message); }
        }

        public static void Delete() { if (Exists) { File.Delete(FilePath); SyncWeb(); } }

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void LightKeeperSyncSave();
        /// <summary>The web demo: push the save into the browser's storage (Plugins/SaveSync.jslib) so it's there next visit.</summary>
        static void SyncWeb() { if (PathOverride == null) LightKeeperSyncSave(); }
#else
        static void SyncWeb() { }
#endif

        public HeroSheet Sheet() => new HeroSheet
        {
            Name = heroName, Lifeform = lifeform, Role = role, Style = style ?? "Serious", Feature = feature, Focus = focus, Ability = ability, Ability3 = ability3, Skin = skin,
            PastLifeform = pastLifeform, PastRole = pastRole, PastSkin = pastSkin, DiceBody = diceBody, DiceNumbers = diceNumbers, DiceFinish = diceFinish,
        };

        public void SetSheet(HeroSheet h)
        {
            heroName = h.Name; lifeform = h.Lifeform; role = h.Role; style = h.Style; feature = h.Feature; focus = h.Focus; ability = h.Ability; ability3 = h.Ability3; skin = h.Skin;
            pastLifeform = h.PastLifeform; pastRole = h.PastRole; pastSkin = h.PastSkin; diceBody = h.DiceBody; diceNumbers = h.DiceNumbers; diceFinish = h.DiceFinish;
        }

        /// <summary>What the talk runner needs, filled from this save.</summary>
        public DialogState DialogState()
        {
            var s = new DialogState { Style = style, Name = heroName, Lifeform = lifeform, Role = role };
            foreach (var f in flags) s.Flags.Add(f);
            s.Warm.AddRange(warm); foreach (var m in met) s.Met.Add(m); s.Clues.AddRange(clues);
            return s;
        }

        /// <summary>Keeps what talking changed (Style, warm-ups, clues, who you met).</summary>
        public void Take(DialogState s)
        {
            style = s.Style;
            warm = s.Warm.ToList(); clues = s.Clues.ToList(); met = s.Met.OrderBy(x => x, StringComparer.Ordinal).ToList();
        }
    }
}
