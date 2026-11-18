using System.Collections.Generic;
using System.IO;
using System.Linq;
using LightKeeper.Core.Data;
using LightKeeper.Core.Hero;
using NUnit.Framework;

namespace LightKeeper.Core.Tests
{
    /// <summary>
    /// Building a Keeper against the prototype: tools/make_story_data.mjs runs castle-comet.html's own heroStats() and
    /// abilityOf() for every Lifeform x Role x Focus x pick (heroes.json); HeroBuild must give the same numbers.
    /// </summary>
    public class HeroParityTests
    {
        static StoryData data;
        internal static string StoryPath() => Path.Combine(UnityEngine.Application.dataPath, "_Project", "Data", "Story", "story.json");
        static Dictionary<string, object> D(object o) => (Dictionary<string, object>)o;
        static int I(object o) => (int)(double)o;

        [OneTimeSetUp] public void Load() => data = StoryData.FromJson(File.ReadAllText(StoryPath()));

        [Test]
        public void EveryBuildMatchesThePrototype()
        {
            var cases = ((List<object>)D(Json.Parse(File.ReadAllText(HexGridParityTests.FixturePath("heroes.json"))))["cases"]).Select(D).ToList();
            var bad = new List<string>();
            foreach (var c in cases)
            {
                var h = new HeroSheet { Lifeform = (string)c["lf"], Role = (string)c["role"], Focus = (string)c["focus"], Ability = I(c["ab"]) };
                var st = HeroBuild.Stats(data, h); var want = D(c["stats"]);
                string got = $"Life {st.Life} Def {st.Def} P {st.P} E {st.E} S {st.S} C {st.C} dmg {st.Damage} {HeroBuild.Ability(data, h).Name}";
                string exp = $"Life {I(want["life"])} Def {I(want["def"])} P {I(want["P"])} E {I(want["E"])} S {I(want["S"])} C {I(want["C"])} dmg {I(want["dmg"])} {c["ability"]}";
                if (got != exp) bad.Add($"{h.Lifeform} {h.Role} {h.Focus} {h.Ability}: want {exp}, got {got}");
            }
            Assert.AreEqual(true, cases.Count > 150, "cases");
            Assert.AreEqual(0, bad.Count, string.Join("\n", bad.Take(5)));
        }

        [Test]
        public void DataHasTheOpening()
        {
            Assert.AreEqual(9, data.Opening.Count);
            Assert.AreEqual(true, data.Opening[8].title, "the last opening scene is the title");
            Assert.AreEqual(true, data.Opening[0].text.Contains("Love"), "the universe is made of Love");
            Assert.AreEqual(5, data.Lifeforms.Count);
            Assert.AreEqual(20, data.Features.Count);
            Assert.AreEqual(4, data.Lifeform("Melkin").Colors.Count);
            Assert.AreEqual("The Last Lamb", data.Role("Maverick").IntroTitle);
            Assert.AreEqual(3, data.Role("Champion").Focuses.Count);
        }

        [Test]
        public void NamesAreCleanedLikeThePrototype()
        {
            Assert.AreEqual("Ash Vale", HeroBuild.CleanName("  Ash   Vale!! "));
            Assert.AreEqual(null, HeroBuild.CleanName("A"));
            Assert.AreEqual("O'Brien-Smythe Jr.", HeroBuild.CleanName("O'Brien-Smythe Jr."));
            Assert.AreEqual(18, HeroBuild.CleanName("Abcdefghijklmnopqrstuvwxyz").Length);
        }
    }
}
