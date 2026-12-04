using System.Collections.Generic;
using System.Linq;
using LightKeeper.Core.Data;
using UnityEngine;
using UnityEngine.UI;

namespace LightKeeper.Game.UI
{
    /// <summary>
    /// Icons for the things you carry that the prototypes have no art for: weapons and armor (by gear id), dishes, Nutrient
    /// Paste, and Farluck's Pack (the Return Shard, seeds, the charm, the lantern...). Baked to Art/Items/Resources/Items by
    /// tools/make_item_icons.mjs; items.json lists them in order, 8 to a row.
    /// </summary>
    public static class ItemArt
    {
        static Texture2D atlas; static List<string> names; static int cols = 8;
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        static void Load()
        {
            if (names != null) return;
            var j = Resources.Load<TextAsset>("Items/items"); atlas = Resources.Load<Texture2D>("Items/items");
            names = new List<string>();
            if (j == null) return;
            var d = (Dictionary<string, object>)Json.Parse(j.text);
            names = ((List<object>)d["names"]).Cast<string>().ToList();
            if (d.TryGetValue("cols", out var c)) cols = System.Convert.ToInt32(c);
        }

        /// <summary>The icon's name for a thing: a gear id as it is, or a dish or Pack thing by its words. Null when there's no icon.</summary>
        public static string Key(string thing)
        {
            if (string.IsNullOrEmpty(thing)) return null;
            Load();
            if (names.Contains(thing)) return thing;
            var t = thing.ToLowerInvariant();
            if (t.Contains("paste")) return "paste";
            if (t.StartsWith("recipe")) return "recipe";
            foreach (var k in new[] { "porridge", "soup", "tart", "cooler", "stew", "shard", "thread", "seeds", "charm", "lantern", "note", "bucket", "salve" })
                if (t.Contains(k)) return k;
            if (t.Contains("weed") || t.Contains("root") || t.Contains("herb")) return "herbs";
            if (t == "stone") return "stone"; if (t == "wood") return "wood";   // the creek bed's materials
            return null;
        }

        public static Sprite Get(string thing)
        {
            var k = Key(thing); if (k == null) return null;
            if (cache.TryGetValue(k, out var s) && s != null) return s;
            int i = names.IndexOf(k); if (i < 0 || atlas == null) return null;
            int rows = (names.Count + cols - 1) / cols; float w = atlas.width / (float)cols, h = atlas.height / (float)rows;
            s = Sprite.Create(atlas, new Rect(i % cols * w, atlas.height - (i / cols + 1) * h, w, h), new Vector2(.5f, .5f), 100);
            return cache[k] = s;
        }

        /// <summary>A px-square icon for thing in parent (nothing when there's no icon).</summary>
        public static Image Icon(Transform parent, string thing, float px)
        {
            var s = Get(thing); if (s == null) return null;
            var img = new GameObject("Icon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            img.transform.SetParent(parent, false); img.sprite = s; img.preserveAspect = true; img.raycastTarget = false;
            Ui.Size(img, px, px);
            return img;
        }
    }
}
