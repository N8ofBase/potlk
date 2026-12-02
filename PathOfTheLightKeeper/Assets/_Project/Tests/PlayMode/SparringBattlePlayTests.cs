using System.Collections;
using System.Linq;
using LightKeeper.Core.Grid;
using LightKeeper.Game.Battle;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace LightKeeper.PlayModeTests
{
    /// <summary>
    /// The playable 3v3 in Play mode, with its real pacing, walking and captions: wait for your turn, move one
    /// Keeper with the same calls the action bar and mouse make, end the turn, then let the computer play both
    /// sides (Watch) to the end. Any error or exception in the Console fails the test.
    /// </summary>
    public class SparringBattlePlayTests
    {
        [UnityTest]
        public IEnumerator PlayAMoveThenWatchToTheEnd()
        {
            SceneManager.LoadScene("Sparring3v3_Prototype");
            yield return null; yield return null;
            var battle = Object.FindAnyObjectByType<SparringBattle>();
            Assert.IsNotNull(battle, "the field should become a playable battle in Play mode");
            Time.timeScale = 6; battle.pace = SparringBattle.Pace.Fast;
            float start = Time.realtimeSinceStartup;
            bool TimedOut(float s) => Time.realtimeSinceStartup - start > s;

            while (battle.Flow == null || (!battle.Flow.MyTurn && !battle.Flow.Over) || battle.Busy) { if (TimedOut(120)) Assert.Fail("never got a turn"); yield return null; }
            if (!battle.Flow.Over)
            {
                var u = battle.Flow.Current;
                battle.OnPress("move");
                Assert.AreEqual("move", battle.Flow.Mode);
                var to = battle.Flow.Targets().Hexes.OrderBy(h => battle.Flow.B.EnemiesOf(u).Min(e => HexGrid.Distance(e.Pos, h))).First();
                Assert.IsTrue(battle.ClickHex(to), "the move should happen");
                while (battle.Busy) yield return null;
                Assert.AreEqual(to, u.Pos);
                battle.OnPress("end");
                battle.watch = true;
            }
            while (!battle.Flow.Over) { if (TimedOut(400)) Assert.Fail($"the bout didn't end (round {battle.Flow.B.Round})"); yield return null; }
            yield return new WaitForSeconds(2);
            Debug.Log($"[PlayTest] {battle.Flow.Result().title} in {battle.Flow.B.Round} rounds, {Time.realtimeSinceStartup - start:0}s");
            Time.timeScale = 1;
        }

        /// <summary>The garden fight calls two more gremlins in before round 2: they must get figures before they roll Speed
        /// (N8 hit a KeyNotFoundException on "Plague Gremlin 3"). Watch both sides to the end; any error fails the test.</summary>
        [UnityTest]
        public IEnumerator GardenFightWithLateGremlinsPlaysToTheEnd()
        {
            LightKeeper.Game.Story.GameSave.PathOverride = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "lightkeeper-garden-test.json");
            LightKeeper.Game.Story.GameSave.Delete();
            SparringBattle.Lead = new SparringBattle.TeamPick("Leyf", "Maverick", "", 0);
            SparringBattle.Farluck = true; SparringBattle.FarluckKind = "garden"; SparringBattle.FarluckLevel = 1; SparringBattle.FarluckFear = 0;
            SparringBattle.ReturnScene = null;
            try
            {
                SceneManager.LoadScene("Sparring3v3_Prototype");
                yield return null; yield return null;
                var battle = Object.FindAnyObjectByType<SparringBattle>();
                Assert.IsNotNull(battle);
                Time.timeScale = 6; battle.pace = SparringBattle.Pace.Fast; battle.watch = true;
                float start = Time.realtimeSinceStartup;
                while (battle.Flow == null || !battle.Flow.Over)
                {
                    if (Time.realtimeSinceStartup - start > 400) Assert.Fail($"the garden fight didn't end (round {battle.Flow?.B.Round})");
                    yield return null;
                }
                Assert.IsTrue(battle.Flow.B.Units.Count(u => u.Team == "B") > 2 || battle.Flow.B.Round < 2, "the late gremlins joined (unless it ended in round 1)");
                yield return new WaitForSeconds(1);
            }
            finally
            {
                Time.timeScale = 1;
                SparringBattle.Farluck = false; SparringBattle.Lead = null; SparringBattle.FarluckKind = "shed";
                LightKeeper.Game.Story.GameSave.Delete(); LightKeeper.Game.Story.GameSave.PathOverride = null;
            }
        }
    }
}
