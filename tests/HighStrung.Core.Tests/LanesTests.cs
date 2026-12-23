using System;
using System.Linq;
using Xunit;
using static HighStrung.Core.Tests.Book;

namespace HighStrung.Core.Tests
{
    /// <summary>What the player sees: no cord may hide another one.</summary>
    public class LanesTests
    {
        static void NothingIsHidden(Puzzle p)
        {
            var rest = Statics.Solve(p.Rig, p.Rig.Whole);
            var lanes = Lanes.Of(p.Rig, rest);
            for (int i = 0; i < lanes.Length; i++)
                for (int j = 0; j < i; j++)
                    Assert.False(Lanes.Hides(p.Rig, rest, i, lanes[i], j, lanes[j]), $"{p.Name}: links {j} and {i}");
            Assert.All(lanes, l => Assert.InRange(l, -3, 3));
        }

        [Theory]
        [MemberData(nameof(EveryLevel), MemberType = typeof(Book))]
        public void No_link_of_a_level_hides_another(int level, string name)
        {
            Assert.Equal(name, Levels[level].Name);
            NothingIsHidden(Levels[level]);
        }

        [Fact]
        public void No_link_of_a_nightly_lamp_hides_another()
        {
            foreach (var p in Nights) NothingIsHidden(p);
        }

        [Fact]
        public void The_springs_of_the_first_level_stay_in_the_middle_and_the_loose_cord_beside_them_moves_over()
        {
            var p = Levels[0];
            var lanes = Lanes.Of(p.Rig, Statics.Solve(p.Rig, p.Rig.Whole));
            Assert.Equal(new[] { 0, 0, 0 }, lanes.Take(3));
            Assert.NotEqual(0, lanes[4]);
        }

        [Fact]
        public void Links_that_only_meet_at_a_node_share_a_lane()
        {
            var p = Levels[0];
            var rest = Statics.Solve(p.Rig, p.Rig.Whole);
            Assert.False(Lanes.Hides(p.Rig, rest, 0, 0, 1, 0));
            Assert.True(Lanes.Hides(p.Rig, rest, 2, 0, 4, 0));
        }
    }
}
