using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using static HighStrung.Core.Tests.Book;

namespace HighStrung.Core.Tests
{
    /// <summary>The puzzles that ship, each one checked by trying everything a player could do.</summary>
    public class LevelTests
    {
        [Theory]
        [MemberData(nameof(EveryLevel), MemberType = typeof(Book))]
        public void A_level_has_exactly_one_solution_and_it_uses_every_cut(int level, string name)
        {
            Assert.Equal(name, Levels[level].Name);
            HasOneSolution(Levels[level]);
        }

        [Theory]
        [MemberData(nameof(EveryLevel), MemberType = typeof(Book))]
        public void Every_lamp_of_a_level_ends_higher_than_it_started(int level, string name)
        {
            var p = Levels[level];
            var start = Statics.Solve(p.Rig, p.Rig.Whole);
            for (int i = 0; i < p.Rings.Count; i++)
                Assert.True(p.Rings[i].Y > start.Places[p.Rig.Lamps[i]].Y + 2 * Puzzle.RingHalf, $"{name}, lamp {i + 1}");
        }

        [Fact]
        public void The_first_level_needs_one_cut_and_lifts_the_lamp_a_long_way()
        {
            var p = Levels[0];
            Assert.Equal(1, p.Cuts);
            Assert.Equal(5, p.Rig.Links.Count);
            Assert.True(p.Rings[0].Y - Statics.Solve(p.Rig, p.Rig.Whole).Places[p.Rig.Lamps[0]].Y > 0.28);
        }

        [Fact]
        public void The_book_has_24_levels_with_different_names_and_different_rigs()
        {
            Assert.Equal(24, Levels.Count);
            Assert.Equal(24, Levels.Select(p => p.Name).Distinct().Count());
            Assert.Equal(24, Levels.Select(p => RigText.Write(new[] { new Puzzle("x", p.Rig, p.Rings, p.Cuts) })).Distinct().Count());
        }

        [Fact]
        public void Levels_never_ask_for_fewer_cuts_or_lamps_than_the_one_before() =>
            Assert.Equal(Levels.Select(p => (p.Rig.Lamps.Count, p.Cuts)), Levels.Select(p => (p.Rig.Lamps.Count, p.Cuts)).OrderBy(x => x));
    }
}
