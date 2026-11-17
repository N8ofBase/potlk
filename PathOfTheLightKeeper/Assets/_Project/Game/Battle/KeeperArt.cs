using System.Collections.Generic;
using LightKeeper.Core.Battle;
using UnityEngine;

namespace LightKeeper.Game.Battle
{
    /// <summary>
    /// The prototype's Keeper and townsfolk drawings as sprites (baked by tools/make_keeper_sprites.mjs into
    /// Art/Keepers/Resources/Keepers). The pivot is at the feet, and one sprite is the size of a figure on the
    /// prototype board (30 px per unit, figures at 0.42).
    /// </summary>
    public static class KeeperArt
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        /// <summary>A Keeper (or role "Folk" for townsfolk) in one of the Lifeform's 4 Create Your Past skins.</summary>
        public static Sprite Get(string lifeform, string role, int skin)
        {
            var name = KeeperLook.SpriteName(lifeform, role, skin);
            if (cache.TryGetValue(name, out var s) && s != null) return s;
            s = Resources.Load<Sprite>("Keepers/" + name);
            if (s == null) Debug.LogWarning("No Keeper sprite " + name + ". Rebake with tools/make_keeper_sprites.mjs.");
            cache[name] = s;
            return s;
        }

        public static Sprite Get(KeeperSpec sp) => Get(sp.Lifeform, sp.Role, sp.Skin);

        /// <summary>One of the castle folk (Bruxanna, Wexler, Shnee...), baked from the prototype's CAST as cast-&lt;id&gt;.</summary>
        public static Sprite Cast(string id)
        {
            var name = "cast-" + id;
            if (cache.TryGetValue(name, out var s) && s != null) return s;
            s = Resources.Load<Sprite>("Keepers/" + name);
            if (s == null) Debug.LogWarning("No cast sprite " + name + ". Rebake with tools/make_keeper_sprites.mjs --cast-only.");
            cache[name] = s;
            return s;
        }
    }
}
