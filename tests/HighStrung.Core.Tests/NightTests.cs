using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using static HighStrung.Core.Tests.Book;

namespace HighStrung.Core.Tests
{
    /// <summary>One lamp for every night of the year. Four classes share the weeks, because classes run side by side.</summary>
    public class NightTests
    {
        public static IEnumerable<object[]> Quarter(int q) => Enumerable.Range(0, Nights.Count / 7).Where(w => w % 4 == q).Select(w => new object[] { w });

        public static void WeekHasOneSolutionEach(int week)
        {
            for (int d = 0; d < 7; d++) HasOneSolution(Nights[7 * week + d]);
        }

        [Fact]
        public void No_night_repeats_another_night_or_a_level()
        {
            var all = Levels.Concat(Nights).Select(p => RigText.Write(new[] { new Puzzle("x", p.Rig, p.Rings, p.Cuts) })).ToList();
            Assert.Equal(all.Count, all.Distinct().Count());
            Assert.Equal(0, Nights.Count % 7);
        }

        [Fact]
        public void A_loose_cord_and_a_tight_one_can_be_told_apart_by_ear_in_every_puzzle()
        {
            foreach (var p in Levels.Concat(Nights))
            {
                var pulls = Statics.Solve(p.Rig, p.Rig.Whole).Pulls;
                Assert.Contains(pulls, Tuning.Rings);
                Assert.Contains(pulls, x => !Tuning.Rings(x));
            }
        }
    }

    public class NightTests0
    {
        public static IEnumerable<object[]> Weeks => NightTests.Quarter(0);

        [Theory]
        [MemberData(nameof(Weeks))]
        public void Every_night_of_a_week_has_exactly_one_solution(int week) => NightTests.WeekHasOneSolutionEach(week);
    }

    public class NightTests1
    {
        public static IEnumerable<object[]> Weeks => NightTests.Quarter(1);

        [Theory]
        [MemberData(nameof(Weeks))]
        public void Every_night_of_a_week_has_exactly_one_solution(int week) => NightTests.WeekHasOneSolutionEach(week);
    }

    public class NightTests2
    {
        public static IEnumerable<object[]> Weeks => NightTests.Quarter(2);

        [Theory]
        [MemberData(nameof(Weeks))]
        public void Every_night_of_a_week_has_exactly_one_solution(int week) => NightTests.WeekHasOneSolutionEach(week);
    }

    public class NightTests3
    {
        public static IEnumerable<object[]> Weeks => NightTests.Quarter(3);

        [Theory]
        [MemberData(nameof(Weeks))]
        public void Every_night_of_a_week_has_exactly_one_solution(int week) => NightTests.WeekHasOneSolutionEach(week);
    }
}
