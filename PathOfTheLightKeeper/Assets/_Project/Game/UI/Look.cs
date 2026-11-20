using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LightKeeper.Game.UI
{
    /// <summary>
    /// The game's storybook look (N8, Nov 19, from the talk box): warm dark panels with a double gold edge, parchment for
    /// what people say, and pill buttons (dark with a gold edge that lights on hover; gold for the main one).
    /// Every screen's panels, bars and buttons use these.
    /// </summary>
    public static class Look
    {
        public static readonly Color
            Night = Ui.Hex("#120d09"), Panel = Ui.Hex("#1d1610"), Stone = Ui.Hex("#2a2016"),
            Parchment = Ui.Hex("#f4e7c9"), ParchmentInk = Ui.Hex("#2b1d10"),
            Gold = Ui.Hex("#c99a3c"), DeepGold = Ui.Hex("#9a7228"), GoldHot = Ui.Hex("#e2bc62"), Cream = Ui.Hex("#f6ead0"),
            PillFill = Ui.Hex("#1d1610", .94f), PillHot = Ui.Hex("#3a2b18", .97f), PillEdge = Ui.Hex("#7a6040"), Ribbon = Ui.Hex("#7a2e1c");

        /// <summary>A rounded edge over the whole of parent, inset px from its sides.</summary>
        public static Image Edge(Transform parent, Color c, float inset = 0, float corner = 1)
        {
            var e = Ui.RoundEdge(parent, c);
            if (inset != 0) Ui.Stretch(e.rectTransform, inset, inset, inset, inset);
            e.pixelsPerUnitMultiplier = corner;
            return e;
        }

        /// <summary>Makes r a rounded panel in fill (warm dark by default) with the double gold edge.</summary>
        public static void Frame(RectTransform r, Color? fill = null, float alpha = 1)
        {
            var img = r.GetComponent<Image>(); if (img == null) img = r.gameObject.AddComponent<Image>();
            var f = fill ?? Panel; f.a *= alpha;
            img.sprite = Ui.Rounded; img.type = Image.Type.Sliced; img.color = f;
            Edge(r, DeepGold);
            Edge(r, new Color(Gold.r, Gold.g, Gold.b, .4f), 4);
        }

        /// <summary>A parchment panel with the double gold edge (for what people say, notes and toasts).</summary>
        public static void Parch(RectTransform r) => Frame(r, Parchment);

        /// <summary>Turns a Ui.Button box into a pill: dark with a gold edge that lights on hover, or gold (primary).</summary>
        public static Image Pill(RectTransform b, bool primary = false)
        {
            var face = b.GetComponent<Image>(); face.sprite = Ui.Rounded; face.type = Image.Type.Sliced;
            var square = b.Find("Edge"); if (square != null) { square.gameObject.SetActive(false); Ui.Kill(square.gameObject); }
            var edge = Edge(b, primary ? DeepGold : PillEdge);
            if (primary) { face.color = Gold; Hover(b.gameObject, face, edge, Gold, GoldHot, DeepGold, DeepGold); }
            else { face.color = PillFill; Hover(b.gameObject, face, edge, PillFill, PillHot, PillEdge, GoldHot); }
            return edge;
        }

        /// <summary>Text color for a pill's words.</summary>
        public static Color PillInk(bool primary) => primary ? ParchmentInk : Cream;

        /// <summary>Swaps fill and edge colors on hover (skipped while the button can't be clicked).</summary>
        public static void Hover(GameObject go, Image fill, Image edge, Color fill0, Color fill1, Color edge0, Color edge1)
        {
            var tr = go.GetComponent<EventTrigger>(); if (tr == null) tr = go.AddComponent<EventTrigger>();
            var sel = go.GetComponent<Selectable>();
            void On(EventTriggerType type, bool hot)
            {
                var e = new EventTrigger.Entry { eventID = type };
                e.callback.AddListener(_ =>
                {
                    if (hot && sel != null && !sel.interactable) return;
                    if (fill != null) fill.color = hot ? fill1 : fill0;
                    if (edge != null) edge.color = hot ? edge1 : edge0;
                });
                tr.triggers.Add(e);
            }
            On(EventTriggerType.PointerEnter, true); On(EventTriggerType.PointerExit, false);
        }
    }
}
