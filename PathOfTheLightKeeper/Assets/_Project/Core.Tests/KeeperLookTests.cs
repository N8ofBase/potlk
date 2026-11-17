using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using LightKeeper.Core.Battle;
using NUnit.Framework;

namespace LightKeeper.Core.Tests
{
    /// <summary>KeeperLook must match the look tables in the intro prototype (castle-comet.html).</summary>
    public class KeeperLookTests
    {
        static string proto;

        [OneTimeSetUp]
        public void Load() => proto = File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath, "..", "..",
            ".claude", "skills", "path-of-the-light-keeper", "prototypes", "html", "castle-comet.html"));

        /// <summary>Reads a one-line JS object literal like {Sapien:["#..",..],Leyf:"#.."} into a dictionary.</summary>
        static Dictionary<string, object> Table(string name)
        {
            var line = proto.Split('\n').First(l => Regex.IsMatch(l, @"^const " + name + @"\s*="));
            var body = line.Substring(line.IndexOf('{'));
            body = body.Substring(0, body.LastIndexOf('}') + 1);
            var json = Regex.Replace(body, @"([{,]\s*)(""[^""]+""|[A-Za-z][A-Za-z ]*)\s*:", m =>
                m.Groups[1].Value + (m.Groups[2].Value.StartsWith("\"") ? m.Groups[2].Value : "\"" + m.Groups[2].Value + "\"") + ":");
            return (Dictionary<string, object>)MiniJson.Parse(json);
        }

        [Test]
        public void SkinChoicesMatchCreateYourPast()
        {
            var t = Table("LF_COLORS");
            Assert.AreEqual(t.Count, KeeperLook.SkinChoices.Count);
            foreach (var kv in t)
                CollectionAssert.AreEqual(((List<object>)kv.Value).Cast<string>().ToList(), KeeperLook.SkinChoices[kv.Key], kv.Key);
        }

        [Test]
        public void ClothAndCloaksMatchPrototype()
        {
            foreach (var kv in Table("FOLK_CLOTH")) Assert.AreEqual((string)kv.Value, KeeperLook.FolkCloth[kv.Key], kv.Key);
            foreach (var kv in Table("ROLE_LOOK")) Assert.AreEqual((string)kv.Value, KeeperLook.RoleCloak[kv.Key], kv.Key);
        }

        [Test]
        public void SpriteNames()
        {
            Assert.AreEqual("leyf-soul-seer-2", KeeperLook.SpriteName("Leyf", "Soul Seer", 2));
            Assert.AreEqual("melkin-folk-0", KeeperLook.SpriteName("Melkin", "Folk", 0));
            Assert.AreEqual("sapien-brawler-0", KeeperLook.SpriteName("Sapien", "Brawler", 9), "out-of-range skin falls back to the default");
        }
    }
}
