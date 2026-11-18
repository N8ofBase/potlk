using System.Collections;
using System.IO;
using LightKeeper.Game.Dialog;
using LightKeeper.Game.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace LightKeeper.PlayModeTests
{
    /// <summary>
    /// The opening in Play mode, start to finish, with a test save: the narration, Create Your Past as a Leyf Maverick
    /// (the last day of that life, whose answers choose the Style), a new name, waking in the Barracks, the long mirror,
    /// and Bruxanna's mission. Checks what was saved. Any error in the Console fails the test.
    /// </summary>
    public class StoryPlayTests
    {
        static IEnumerator Settle(DialogBox box, float timeout = 10)
        {
            float t = Time.realtimeSinceStartup;
            while (box.Typing || box.Pausing) { if (Time.realtimeSinceStartup - t > timeout) Assert.Fail("the talk never settled"); yield return null; }
        }

        [UnityTest]
        public IEnumerator PlayTheOpening()
        {
            GameSave.PathOverride = Path.Combine(Application.temporaryCachePath, "story-playtest.json");
            GameSave.Delete();
            try
            {
                SceneManager.LoadScene("Start");
                yield return null; yield return null;
                var flow = Object.FindAnyObjectByType<StoryFlow>();
                Assert.IsNotNull(flow, "the Start scene has the story");
                Assert.AreEqual("opening", flow.Screen, "a new game starts with the opening");
                for (int i = 0; i < 12 && flow.Screen == "opening"; i++) { flow.NextOpening(); flow.NextOpening(); yield return null; }
                Assert.AreEqual("pick", flow.Screen, "the opening leads to Create Your Past");

                flow.Draft.Lifeform = "Leyf"; flow.Draft.Role = "Maverick"; flow.Draft.Skin = 2;
                flow.StartIntro();
                yield return Settle(flow.Box);
                Assert.AreEqual("Maverick1", flow.Box.Runner.Key);
                flow.Box.Choose(2); yield return Settle(flow.Box);   // Shy
                flow.Box.Choose(1); yield return Settle(flow.Box);   // Silly
                flow.Box.Choose(2); yield return Settle(flow.Box);   // Shy
                Assert.AreEqual("MaverickEnd", flow.Box.Runner.Key);
                flow.Box.Advance(); yield return null;
                Assert.AreEqual("name", flow.Screen);
                Assert.AreEqual("Shy", flow.Save.style, "the past life's answers chose the Style");
                Assert.AreEqual(1, flow.Save.clues.Count, "the last day leaves a clue");

                Assert.IsFalse(flow.ChooseName("A"), "a name needs two letters");
                Assert.IsTrue(flow.ChooseName("Tamsin"));
                Assert.AreEqual("future", flow.Screen);
                flow.Save.phase = GameSave.Wake; flow.ShowBarracks("wake1");
                yield return Settle(flow.Box);
                StringAssert.Contains("Tamsin", flow.Box.Runner.Text, "Bruxanna greets you by name");
                for (int k = 0; k < 15 && flow.Screen == "barracks"; k++)
                {
                    if (flow.Box.Runner.Choices.Count > 0) flow.Box.Choose(0); else flow.Box.Advance();
                    yield return Settle(flow.Box);
                }
                Assert.AreEqual("mirror", flow.Screen, "Bruxanna sends you to the long mirror");
                flow.Draft.Feature = "Pathfinder";
                flow.Become(true);
                yield return Settle(flow.Box);
                Assert.AreEqual(GameSave.Castle, flow.Save.phase);
                Assert.AreEqual("mission1", flow.Box.Runner.Key, "Bruxanna's mission line");
                var saved = GameSave.Load();
                Assert.AreEqual("Tamsin", saved.heroName);
                Assert.AreEqual("Leyf", saved.lifeform); Assert.AreEqual("Maverick", saved.role); Assert.AreEqual(2, saved.skin);
                Assert.AreEqual("Pathfinder", saved.feature);
                Assert.AreEqual("Leyf", saved.pastLifeform);
                Assert.IsNotNull(saved.weapon, "a starter weapon");
                Debug.Log($"[StoryTest] {saved.heroName} the {saved.lifeform} {saved.role}, {saved.style} Style, weapon {saved.weapon}");
            }
            finally { GameSave.Delete(); GameSave.PathOverride = null; }
        }
    }
}
