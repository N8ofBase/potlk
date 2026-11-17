using System.Linq;
using LightKeeper.Core.Dice;
using LightKeeper.Core.Grid;
using NUnit.Framework;

namespace LightKeeper.Core.Tests
{
    /// <summary>Rolled battle maps keep N8's rules (2 joined fence hexes a side, one Dry Creek, no start on or touching a tree).</summary>
    public class MapGeneratorTests
    {
        [Test]
        public void EveryRolledMapKeepsTheRules()
        {
            for (int seed = 1; seed <= 1000; seed++)
            {
                var m = MapGenerator.Generate(new Mulberry32Dice(seed));
                Assert.AreEqual(null, MapGenerator.Check(m), $"seed {seed}:\n" + string.Join("\n", m.Rows));
                Assert.AreEqual(3, m.StartA.Length, $"seed {seed} starts");
                Assert.AreEqual(4, m.Rows.Sum(r => r.Count(ch => ch == 'F')), $"seed {seed} fences");
            }
        }

        [Test]
        public void SameSeedSameMap()
        {
            var a = MapGenerator.Generate(new Mulberry32Dice(42));
            var b = MapGenerator.Generate(new Mulberry32Dice(42));
            CollectionAssert.AreEqual(a.Rows, b.Rows);
            CollectionAssert.AreEqual(a.StartA, b.StartA);
        }

        [Test]
        public void MapsDiffer()
        {
            int distinct = Enumerable.Range(1, 50).Select(s => string.Join("|", MapGenerator.Generate(new Mulberry32Dice(s)).Rows)).Distinct().Count();
            Assert.That(distinct, Is.EqualTo(50));
        }

        [Test]
        public void CheckCatchesBrokenMaps()
        {
            var m = MapGenerator.Generate(new Mulberry32Dice(7));
            var below = new Hex(m.StartA[0].C, m.StartA[0].R + 1);
            var rows = m.Rows.ToArray();
            char[] line = rows[below.R].ToCharArray(); line[below.C] = 'T'; line[line.Length - 1 - below.C] = 'T'; rows[below.R] = new string(line);
            var why = MapGenerator.Check(new GeneratedMap { Rows = rows, StartA = m.StartA, StartB = m.StartB });
            Assert.AreEqual(true, why != null && why.Contains("above a tree"), why);
        }
    }
}
