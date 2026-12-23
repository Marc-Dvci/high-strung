using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace HighStrung.Core.Tests
{
    /// <summary>The puzzles that ship, read from the files the game reads. Test classes run side by side, so they share one set of reports.</summary>
    public static class Book
    {
        public static readonly IReadOnlyList<Puzzle> Levels = Load("levels.txt"), Nights = Load("nights.txt");
        static readonly ConcurrentDictionary<Puzzle, Report> Reports = new ConcurrentDictionary<Puzzle, Report>();

        static IReadOnlyList<Puzzle> Load(string file) => RigText.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Levels", file)));
        public static Report Of(Puzzle p) => Reports.GetOrAdd(p, Checker.Check);

        public static IEnumerable<object[]> EveryLevel => Enumerable.Range(0, Levels.Count).Select(i => new object[] { i, Levels[i].Name });

        public static void HasOneSolution(Puzzle p)
        {
            var r = Of(p);
            Assert.Equal(p.Cuts, r.Fewest);
            Assert.Single(r.Solutions);
        }
    }
}
