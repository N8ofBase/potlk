using System;
using System.Collections.Generic;
using System.Linq;
using LightKeeper.Core.Battle;
using LightKeeper.Core.Grid;
using LightKeeper.Game.Map.Prototype;
using UnityEngine;

namespace LightKeeper.Game.Battle
{
    /// <summary>
    /// Stands two teams of Keepers on the start hexes of a prototype-look map, drawn like hex-3v3.html drawUnit():
    /// on the hex, 4 px low, Rivals facing left. Added by itself to any scene with a PrototypeMapView, so the
    /// sparring scene shows its Keepers without scene edits. Change the teams in the Inspector while playing.
    /// </summary>
    public sealed class SparringKeepers : MonoBehaviour
    {
        [Serializable]
        public struct Pick
        {
            public string lifeform, role;
            [Range(0, 3), Tooltip("Create Your Past color (0 is the Lifeform's default).")] public int skin;
            public Pick(string lf, string r, int s) { lifeform = lf; role = r; skin = s; }
        }

        public Pick[] yours = { new Pick("Leyf", "Maverick", 0), new Pick("Sapien", "Brawler", 3), new Pick("Lizerus", "Champion", 1) };
        public Pick[] rivals = { new Pick("Melkin", "Whisper", 1), new Pick("Dimoneesh", "Soul Seer", 3), new Pick("Sapien", "Champion", 0) };

        PrototypeMapView map;
        readonly List<SpriteRenderer> figures = new List<SpriteRenderer>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AddToPrototypeMaps()
        {
            AddBattles();
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(UnityEngine.SceneManagement.Scene s, UnityEngine.SceneManagement.LoadSceneMode m) => AddBattles();

        /// <summary>In Play mode the prototype-look field becomes the playable 3v3 (SparringBattle draws its own Keepers).</summary>
        static void AddBattles()
        {
            foreach (var m in UnityEngine.Object.FindObjectsByType<PrototypeMapView>())
                if (m.GetComponent<SparringBattle>() == null && m.GetComponent<SparringKeepers>() == null) m.gameObject.AddComponent<SparringBattle>();
        }

        void Start()
        {
            map = GetComponent<PrototypeMapView>();
            if (map.Grid == null) map.Build();
            Place();
        }

        void OnValidate() { if (Application.isPlaying && map != null) Place(); }

        /// <summary>The figure's foot point for a hex: the prototype draws at (x, y + 4).</summary>
        Vector3 Foot(Hex h)
        {
            var p = PrototypeMapView.Center(h);
            return map.transform.TransformPoint(new Vector3(p.x / 30f, -(p.y + 4) / 30f, -0.01f));
        }

        public void Place()
        {
            if (map == null) map = GetComponent<PrototypeMapView>();
            if (map.Grid == null) map.Build();
            foreach (var f in figures) if (f != null) { if (Application.isPlaying) Destroy(f.gameObject); else DestroyImmediate(f.gameObject); }
            figures.Clear();
            Spawn(yours, map.Map.Starts(true).ToList(), false, "Your");
            Spawn(rivals, map.Map.Starts(false).ToList(), true, "Rival");
        }

        void Spawn(Pick[] team, List<Hex> starts, bool facingLeft, string word)
        {
            for (int i = 0; i < team.Length && i < starts.Count; i++)
            {
                var p = team[i]; var h = starts[i];
                var go = new GameObject($"{word} {p.lifeform} {p.role}");
                go.transform.SetParent(transform, true);
                go.transform.position = Foot(h);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = KeeperArt.Get(p.lifeform, p.role, p.skin);
                sr.flipX = facingLeft;
                sr.sortingOrder = 100 + Mathf.RoundToInt(PrototypeMapView.Center(h).y); // lower on the board draws in front
                figures.Add(sr);
            }
        }
    }
}
