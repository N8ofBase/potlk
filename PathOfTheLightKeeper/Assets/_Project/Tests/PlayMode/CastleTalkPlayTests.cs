using System.Collections;
using LightKeeper.Game.Dialog;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace LightKeeper.PlayModeTests
{
    /// <summary>
    /// The dialog screen in Play mode, with its typing and the pause after a Charm roll: talk to Wexler with no Style
    /// (the three opening questions come first), keep the Style, ask for his notes, then tap through to the end.
    /// Any error in the Console fails the test.
    /// </summary>
    public class CastleTalkPlayTests
    {
        static IEnumerator Settle(DialogBox box, float timeout = 10)
        {
            float t = Time.realtimeSinceStartup;
            while (box.Typing || box.Pausing) { if (Time.realtimeSinceStartup - t > timeout) Assert.Fail("the dialog never settled"); yield return null; }
        }

        [UnityTest]
        public IEnumerator TalkToWexlerFromTheOpeningQuestions()
        {
            LightKeeper.Game.Story.GameSave.PathOverride = System.IO.Path.Combine(Application.temporaryCachePath, "no-save-here.json"); // talk as a fresh Keeper, not your real save
            LightKeeper.Game.Story.GameSave.Delete();
            SceneManager.LoadScene("CastleTalk");
            yield return null; yield return null;
            var talk = Object.FindAnyObjectByType<CastleTalk>();
            Assert.IsNotNull(talk, "CastleTalk scene");
            var box = talk.Box;
            Assert.IsNull(talk.State.Style, "the scene starts with no Style");

            box.Open("wexler");
            Assert.AreEqual("narrator", box.Runner.Who, "no Style yet: the opening questions first");
            Assert.IsTrue(box.Typing, "the line types out");
            yield return Settle(box);
            for (int q = 0; q < 3; q++) { box.Choose(0); yield return Settle(box); }   // three Serious answers
            Assert.AreEqual("Serious", box.Runner.Node.Keep);
            box.Choose(0); yield return Settle(box);                                  // keep it
            Assert.AreEqual("Serious", talk.State.Style);
            Assert.AreEqual("wexler", box.Runner.Who);

            int check = box.Runner.Choices.FindIndex(c => !c.IsStyle && c.Answer.Check > 0);
            Assert.GreaterOrEqual(check, 0, "Wexler's notes need a Charm check");
            box.Choose(check);
            Assert.IsTrue(box.Pausing, "the roll shows before his reply");
            yield return Settle(box);
            Assert.IsTrue(box.Runner.Key == "notesOk" || box.Runner.Key == "notesNo", box.Runner.Key);

            for (int k = 0; k < 10 && box.IsOpen; k++)
            {
                if (box.Runner.Choices.Count > 0) box.Choose(box.Runner.Choices.Count - 1); else box.Advance();
                yield return Settle(box);
            }
            Assert.IsFalse(box.IsOpen, "the talk ends");
            yield return new WaitForSeconds(.5f);
            Debug.Log($"[TalkTest] Style {talk.State.Style}, clues {talk.State.Clues.Count}, warm {talk.State.Warm.Count}");
            LightKeeper.Game.Story.GameSave.PathOverride = null;
        }
    }
}
