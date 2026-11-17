using System;
using System.Linq;
using LightKeeper.Core.Dice;
using LightKeeper.Core.Grid;
using NUnit.Framework;

namespace LightKeeper.Core.Tests
{
    /// <summary>
    /// Rolled battle maps keep N8's rules: 2 fence hexes a side joined on a diagonal, the same things on each side,
    /// one Dry Creek, no start on or touching a tree, and even for both teams without being mirrored.
    /// </summary>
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
        public void BothTeamsGetAnEvenField()
        {
            for (int seed = 1; seed <= 300; seed++)
            {
                var m = MapGenerator.Generate(new Mulberry32Dice(seed));
                var grid = new HexGrid(m.Rows);
                var a = MapGenerator.Score(grid, m.StartA); var b = MapGenerator.Score(grid, m.StartB);
                Assert.AreEqual(true, Math.Abs(a.Hill - b.Hill) <= MapGenerator.MaxHillGap, $"seed {seed}: {a} vs {b}");
                Assert.AreEqual(true, Math.Abs(a.Cover - b.Cover) <= MapGenerator.MaxCoverGap, $"seed {seed}: {a} vs {b}");
                Assert.AreEqual(true, Math.Abs(a.Room - b.Room) <= MapGenerator.MaxRoomGap, $"seed {seed}: {a} vs {b}");
            }
        }

        [Test]
        public void SidesAreNotMirrored()
        {
            int mirrored = 0;
            for (int seed = 1; seed <= 100; seed++)
            {
                var m = MapGenerator.Generate(new Mulberry32Dice(seed));
                if (m.Rows.All(r => r == new string(r.Reverse().ToArray()))) mirrored++;
            }
            Assert.That(mirrored, Is.EqualTo(0));
        }

        [Test]
        public void SameSeedSameMap()
        {
            var a = MapGenerator.Generate(new Mulberry32Dice(42));
            var b = MapGenerator.Generate(new Mulberry32Dice(42));
            CollectionAssert.AreEqual(a.Rows, b.Rows);
            CollectionAssert.AreEqual(a.StartA, b.StartA);
            CollectionAssert.AreEqual(a.StartB, b.StartB);
        }

        [Test]
        public void MapsDiffer()
        {
            int distinct = Enumerable.Range(1, 50).Select(s => string.Join("|", MapGenerator.Generate(new Mulberry32Dice(s)).Rows)).Distinct().Count();
            Assert.That(distinct, Is.EqualTo(50));
        }

        static string[] With(string[] rows, Hex h, char ch)
        {
            var copy = rows.ToArray(); var line = copy[h.R].ToCharArray(); line[h.C] = ch; copy[h.R] = new string(line); return copy;
        }

        [Test]
        public void CheckCatchesBrokenMaps()
        {
            var m = MapGenerator.Generate(new Mulberry32Dice(7));
            GeneratedMap Copy(string[] rows) => new GeneratedMap { Rows = rows, StartA = m.StartA, StartB = m.StartB };

            // A tree right below a start (the other side gets a tree too, so the tree counts still match).
            var below = new Hex(m.StartA[0].C, m.StartA[0].R + 1);
            var far = Enumerable.Range(0, m.Rows.Length).Select(r => new Hex(9, r)).First(h => m.Rows[h.R][h.C] == '.');
            var why = MapGenerator.Check(Copy(With(With(m.Rows, below, 'T'), far, 'T')));
            Assert.AreEqual(true, why != null && why.Contains("above a tree"), why);

            // A fence turned to run straight up and down.
            var fenceA = Enumerable.Range(0, m.Rows.Length).SelectMany(r => Enumerable.Range(0, 7).Select(c => new Hex(c, r)))
                .Where(h => m.Rows[h.R][h.C] == 'F').OrderBy(h => h.C).ToList();
            var turned = With(With(m.Rows, fenceA[1], '.'), new Hex(fenceA[0].C, fenceA[0].R + 1), 'F');
            why = MapGenerator.Check(Copy(turned));
            Assert.AreEqual(true, why != null && why.Contains("diagonal"), why);

            // An extra rock on one side only.
            var open = Enumerable.Range(0, m.Rows.Length).Select(r => new Hex(5, r)).First(h => m.Rows[h.R][h.C] == '.');
            why = MapGenerator.Check(Copy(With(m.Rows, open, 'R')));
            Assert.AreEqual(true, why != null && why.Contains("different numbers"), why);
        }
    }
}
