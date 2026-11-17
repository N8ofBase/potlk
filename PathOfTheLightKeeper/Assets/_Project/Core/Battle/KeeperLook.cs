using System.Collections.Generic;

namespace LightKeeper.Core.Battle
{
    /// <summary>
    /// How Keepers and townsfolk look, from the prototypes (castle-comet.html LF_COLORS, FOLK_CLOTH, SIZE and the battle
    /// ROLE_LOOK). A Keeper's skin is one of the 4 colors picked in Create Your Past; the first is the default.
    /// KeeperLookTests checks these against castle-comet.html.
    /// </summary>
    public static class KeeperLook
    {
        public static readonly IReadOnlyDictionary<string, string[]> SkinChoices = new Dictionary<string, string[]>
        {
            ["Sapien"] = new[] { "#8a5e3c", "#5e3f2a", "#a2703f", "#5a5a7a" },
            ["Lizerus"] = new[] { "#8fae5a", "#5f8a4a", "#b0884a", "#7a6aa8" },
            ["Leyf"] = new[] { "#7fa36a", "#5f7f4a", "#8a7a4a", "#4f8a7a" },
            ["Dimoneesh"] = new[] { "#8fa8d0", "#5a6a8a", "#4a7a6a", "#3e3a4e" },
            ["Melkin"] = new[] { "#c9a0d8", "#c9a04a", "#8a6a4a", "#5a3e4a" },
        };

        /// <summary>Cloak color per Role on the battle map.</summary>
        public static readonly IReadOnlyDictionary<string, string> RoleCloak = new Dictionary<string, string>
        {
            ["Maverick"] = "#3f6b45", ["Brawler"] = "#8a4a2a", ["Champion"] = "#b08a2a", ["Soul Seer"] = "#5a4a8a", ["Whisper"] = "#2f3a4a",
        };

        /// <summary>Everyday cloth for townsfolk, per Lifeform.</summary>
        public static readonly IReadOnlyDictionary<string, string> FolkCloth = new Dictionary<string, string>
        {
            ["Sapien"] = "#7a8a5a", ["Lizerus"] = "#5a6a8a", ["Leyf"] = "#8a6a3a", ["Dimoneesh"] = "#3f5a7a", ["Melkin"] = "#6a8a9a",
        };

        /// <summary>Drawing scale: Melkin are small, Dimoneesh a bit smaller than the rest. (Baked into the sprites.)</summary>
        public static float Size(string lifeform) => lifeform == "Melkin" ? .62f : lifeform == "Dimoneesh" ? .9f : 1f;

        public static int ClampSkin(string lifeform, int skin) =>
            skin < 0 || !SkinChoices.TryGetValue(lifeform, out var c) || skin >= c.Length ? 0 : skin;

        /// <summary>
        /// Sprite name baked by tools/make_keeper_sprites.mjs, e.g. "leyf-soul-seer-2". Use role "Folk" for townsfolk.
        /// </summary>
        public static string SpriteName(string lifeform, string role, int skin) =>
            Slug(lifeform) + "-" + Slug(role) + "-" + ClampSkin(lifeform, skin);

        static string Slug(string s) => s.ToLowerInvariant().Replace(' ', '-');
    }
}
