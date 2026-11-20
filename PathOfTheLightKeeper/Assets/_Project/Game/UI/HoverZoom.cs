using System;
using UnityEngine;
using UnityEngine.UI;

namespace LightKeeper.Game.UI
{
    /// <summary>Grows a thing a little while the pointer is over it, easing in and out (N8, Nov 19: instead of a glow).
    /// Fade, if given, fades in with it (a lifted patch of painting that is only shown on hover).</summary>
    public class HoverZoom : MonoBehaviour
    {
        RectTransform target; Graphic fade; Action first; Vector3 rest; float scale = 1.06f, t; bool on;

        public void Init(RectTransform target, float scale, Graphic fade = null, Action firstHover = null)
        {
            this.target = target; this.scale = scale; this.fade = fade; first = firstHover; rest = target.localScale;
            if (fade != null) fade.color = new Color(1, 1, 1, 0);
        }

        public void Hover(bool over)
        {
            if (over && first != null) { var f = first; first = null; f(); }
            on = over;
        }

        void Update()
        {
            if (target == null) return;
            float goal = on ? 1 : 0; if (t == goal) return;
            t = Mathf.MoveTowards(t, goal, Time.unscaledDeltaTime * 7);
            float e = t * t * (3 - 2 * t);
            target.localScale = new Vector3(rest.x * Mathf.Lerp(1, scale, e), rest.y * Mathf.Lerp(1, scale, e), rest.z);
            if (fade != null) fade.color = new Color(1, 1, 1, e);
        }

        void OnDisable() { if (target != null) target.localScale = rest; if (fade != null) fade.color = new Color(1, 1, 1, 0); t = 0; on = false; }
    }
}
