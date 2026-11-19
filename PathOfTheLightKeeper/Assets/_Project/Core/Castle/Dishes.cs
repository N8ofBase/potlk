using System.Linq;

namespace LightKeeper.Core.Castle
{
    /// <summary>
    /// What a dish does when you eat it in a fight (from a Ready slot, 1 action). Nutrient Paste is the castle's old food
    /// (the custodians lived on it before the Farm): 3 tins wait in your chest, and each heals 1 Life. Porridge heals 1D6
    /// and Char Bean Soup 2D6 (their recipes say "restores 1D6 / 2D6 Life on Talus"). The others are for before a battle.
    /// Cooked dishes carry a quality in front ("Tasty Gorgrain Porridge", "Cecil's Char Bean Soup"), so names match on the end.
    /// </summary>
    public static class Dishes
    {
        public const string Paste = "Nutrient Paste";
        public const int StartingPaste = 3;

        /// <summary>The Life a dish heals in a fight: dice of sides, plus flat. All zero when it isn't a healing dish.</summary>
        public static (int dice, int sides, int flat) Heal(string dish)
        {
            if (string.IsNullOrEmpty(dish)) return (0, 0, 0);
            if (dish == Paste) return (0, 0, 1);
            if (dish.EndsWith("Porridge")) return (1, 6, 0);
            if (dish.EndsWith("Soup")) return (2, 6, 0);
            return (0, 0, 0);
        }

        public static bool Heals(string dish) { var h = Heal(dish); return h.dice > 0 || h.flat > 0; }

        /// <summary>"+1 Life", "+1D6 Life" (null when it doesn't heal).</summary>
        public static string HealText(string dish)
        {
            var (n, s, f) = Heal(dish);
            return n > 0 ? $"+{n}D{s} Life" : f > 0 ? $"+{f} Life" : null;
        }

        /// <summary>What the dish does, for the chest and the loadout.</summary>
        public static string Effect(CastleData data, string dish)
        {
            if (dish == Paste) return "heals 1 Life in a fight";
            var r = data?.Recipes.Where(x => dish != null && dish.EndsWith(x.Name)).OrderByDescending(x => x.Name.Length).FirstOrDefault();
            return r?.Effect ?? "";
        }
    }
}
