using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using static HighStrung.Core.Tests.Book;

namespace HighStrung.Core.Tests
{
    /// <summary>Every level played with the physics the player sees, until everything is still.</summary>
    public class PlayedToTheEndTests
    {
        [Theory]
        [MemberData(nameof(EveryLevel), MemberType = typeof(Book))]
        public void Playing_the_solution_leaves_every_lamp_in_its_ring(int level, string name)
        {
            var p = Levels[level];
            var motion = new Motion(p.Rig, Puzzle.Floor, p.Rig.Whole);
            foreach (int k in Of(p).Order)
            {
                motion.Cut(k);
                for (int i = 0; i < 72 * 6; i++) motion.Advance(1.0 / 72);
            }
            for (int i = 0; i < 72 * 8; i++) motion.Advance(1.0 / 72);
            for (int i = 0; i < p.Rings.Count; i++)
            {
                Assert.True(p.InRing(i, motion.Places[p.Rig.Lamps[i]].Y), $"{name}, lamp {i + 1}");
                Assert.True((motion.Places[p.Rig.Lamps[i]] - p.Rings[i]).Length < 0.02, $"{name}, lamp {i + 1} hangs beside its ring");
            }
        }
    }

    /// <summary>Every level played cut by cut, watching the floor.</summary>
    public class PlayedWithoutAFallTests
    {
        [Theory]
        [MemberData(nameof(EveryLevel), MemberType = typeof(Book))]
        public void No_lamp_touches_the_floor_while_the_solution_is_played(int level, string name)
        {
            var p = Levels[level];
            var motion = new Motion(p.Rig, Puzzle.Floor, p.Rig.Whole);
            foreach (int k in Of(p).Order)
            {
                motion.Cut(k);
                for (int i = 0; i < 72 * 4; i++)
                {
                    motion.Advance(1.0 / 72);
                    foreach (int lamp in p.Rig.Lamps) Assert.True(motion.Places[lamp].Y > Puzzle.Floor + 0.001, name);
                }
            }
        }
    }
}
