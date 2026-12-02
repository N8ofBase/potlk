using System.Collections;
using System.Collections.Generic;
using System.IO;
using LightKeeper.Game.Farluck;
using LightKeeper.Game.Story;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace LightKeeper.PlayModeTests
{
    /// <summary>Clicking the ground walks there (N8, Dec 2: the painting was click-through, so the ground never heard a click).
    /// Sends real clicks through the EventSystem at points on the landing stones' ground and on the stones themselves.</summary>
    public class FarluckGroundClickTests
    {
        [UnityTest]
        public IEnumerator ClickingTheGroundWalksThere()
        {
            GameSave.PathOverride = Path.Combine(Application.temporaryCachePath, "ground-click.json");
            GameSave.Delete();
            new GameSave { phase = GameSave.Castle, heroName = "T", lifeform = "Leyf", role = "Maverick", style = "Shy" }.Save();
            try
            {
                FarluckView.Trip = null; SceneManager.LoadScene(FarluckView.SceneName);
                for (int i = 0; i < 10; i++) yield return null;
                var view = Object.FindAnyObjectByType<FarluckView>();
                var F = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
                var art = (RectTransform)typeof(FarluckView).GetField("art", F).GetValue(view);
                var cam = art.GetComponentInParent<Canvas>().worldCamera;
                Debug.Log($"[ground] screen {Screen.width}x{Screen.height} scene {view.Adv.Scene.Id} cam {cam}");
                foreach (var (sx, sy) in new[] { (150f, 470f), (250f, 500f), (700f, 480f), (480f, 420f) })
                {
                    var world = art.TransformPoint(new Vector3(sx * 1.25f - art.rect.width * .5f, -sy * 1.25f + art.rect.height * .5f, 0));
                    Vector2 scr = RectTransformUtility.WorldToScreenPoint(cam, world);
                    var pd = new PointerEventData(EventSystem.current) { position = scr, button = PointerEventData.InputButton.Left };
                    var hits = new List<RaycastResult>();
                    EventSystem.current.RaycastAll(pd, hits);
                    string top = hits.Count > 0 ? hits[0].gameObject.name : "nothing";
                    if (hits.Count > 0)
                    {
                        pd.pointerPressRaycast = pd.pointerCurrentRaycast = hits[0]; pd.pressPosition = scr;
                        ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, pd, ExecuteEvents.pointerClickHandler);
                    }
                    var walking = (bool)typeof(FarluckView).GetField("walking", F).GetValue(view);
                    var target = (Vector2)typeof(FarluckView).GetField("walkTarget", F).GetValue(view);
                    NUnit.Framework.Assert.IsTrue(walking, $"a click on the ground at ({sx},{sy}) walks (it hit {top})");
                    NUnit.Framework.Assert.AreEqual(sx, target.x, 2f); NUnit.Framework.Assert.AreEqual(sy, target.y, 2f);
                    Debug.Log($"[ground] story ({sx},{sy}) screen {scr} top hit {top} (all: {string.Join(" > ", hits.ConvertAll(h => h.gameObject.name))}); walking {walking} to {target}; said: {view.Adv.Said}");
                    view.Arrive();
                }
            }
            finally { GameSave.Delete(); GameSave.PathOverride = null; FarluckView.Trip = null; }
        }
    }
}
