using System;
using Xunit;
using static HighStrung.Core.Tests.Rigs;

namespace HighStrung.Core.Tests
{
    public class StaticsTests
    {
        static double LampHeight(Rig rig, uint kept) => Statics.Solve(rig, kept).Places[rig.Lamps[0]].Y;

        [Fact]
        public void A_lamp_on_a_cord_hangs_at_the_length_of_the_cord()
        {
            var rest = Statics.Solve(OnACord(1.2), 1);
            Assert.Equal(-1.2, rest.Places[1].Y, 3);
            Assert.Equal(Weight, rest.Pulls[0], 4);
        }

        [Theory]
        [InlineData(1, 20)]
        [InlineData(2, 20)]
        [InlineData(3, 35)]
        public void Springs_side_by_side_share_the_weight(int count, double stiffness)
        {
            var rig = OnSprings(count, stiffness);
            var rest = Statics.Solve(rig, rig.Whole);
            Assert.Equal(-(0.3 + Weight / (count * stiffness)), rest.Places[1].Y, 6);
            foreach (double pull in rest.Pulls) Assert.Equal(Weight / count, pull, 5);
        }

        [Theory]
        [InlineData(0.02)]
        [InlineData(0.10)]
        [InlineData(0.20)]
        public void Cutting_the_middle_cord_lifts_the_lamp_by_the_amount_worked_out_by_hand(double slack)
        {
            var rig = Paradox(slack);
            double knots = Rig.KnotMass * Rig.Gravity / 20;
            double before = 0.25 + (Weight + 2 * Rig.KnotMass * Rig.Gravity) / 20 + 0.12 + 0.25 + Weight / 20;
            double after = 0.25 + Weight / 20 + 0.12 + slack + 0.25 + Weight / 40;
            double rise = LampHeight(rig, Rig.Cut(rig.Whole, MiddleCord)) - LampHeight(rig, rig.Whole);
            Assert.InRange(rise, before - after - 2 * knots, before - after + 2 * knots);
            Assert.True(rise > 0.04);
        }

        [Fact]
        public void After_the_cut_each_spring_carries_half_the_lamp()
        {
            var rig = Paradox();
            var before = Statics.Solve(rig, rig.Whole);
            var after = Statics.Solve(rig, Rig.Cut(rig.Whole, MiddleCord));
            Assert.InRange(before.Pulls[0], Weight, Weight * 1.05);
            Assert.InRange(before.Pulls[2], Weight * 0.99, Weight * 1.01);
            Assert.InRange(after.Pulls[0], Weight * 0.45, Weight * 0.55);
            Assert.InRange(after.Pulls[2], Weight * 0.45, Weight * 0.55);
        }

        [Fact]
        public void The_two_loose_cords_carry_nothing_until_the_cut()
        {
            var rig = Paradox();
            var before = Statics.Solve(rig, rig.Whole);
            Assert.Equal(0, before.Pulls[3]);
            Assert.Equal(0, before.Pulls[4]);
            var after = Statics.Solve(rig, Rig.Cut(rig.Whole, MiddleCord));
            Assert.True(after.Pulls[3] > 1);
            Assert.True(after.Pulls[4] > 1);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(2)]
        public void Cutting_a_spring_lowers_the_lamp(int spring)
        {
            var rig = Paradox();
            Assert.True(LampHeight(rig, Rig.Cut(rig.Whole, spring)) < LampHeight(rig, rig.Whole) - 0.005);
        }

        [Fact]
        public void The_resting_place_is_the_same_wherever_the_search_starts()
        {
            var rig = Paradox();
            var random = new Random(4);
            foreach (uint kept in new[] { rig.Whole, Rig.Cut(rig.Whole, MiddleCord) })
            {
                double expected = LampHeight(rig, kept);
                for (int i = 0; i < 40; i++)
                {
                    var from = new V3[rig.Nodes.Count];
                    for (int n = 0; n < from.Length; n++)
                        from[n] = new V3(random.NextDouble() * 4 - 2, random.NextDouble() * 4 - 3, random.NextDouble() * 4 - 2);
                    var rest = Statics.Solve(rig, kept, from);
                    Assert.Equal(expected, rest.Places[ParadoxLamp].Y, 5);
                    Assert.True(rest.Residual < 1e-5);
                }
            }
        }

        [Fact]
        public void Hooks_never_move()
        {
            var rig = Paradox();
            var from = new[] { new V3(9, 9, 9), V3.Zero, V3.Zero, V3.Zero };
            Assert.Equal(V3.Zero, Statics.Solve(rig, rig.Whole, from).Places[0]);
        }

        [Fact]
        public void A_lamp_with_nothing_left_to_hold_it_is_not_hung()
        {
            var rest = Statics.Solve(OnACord(), 0);
            Assert.False(rest.Hung[1]);
            Assert.Equal(0, rest.Pulls[0]);
        }

        [Fact]
        public void Two_cords_at_an_angle_pull_the_lamp_to_the_middle()
        {
            var rig = new Rig(new[] { Hook(-0.6), Hook(0.6), Lamp(0.2, -0.5) }, new[] { Cord(0, 2, 1), Cord(1, 2, 1) });
            var rest = Statics.Solve(rig, rig.Whole);
            Assert.Equal(0, rest.Places[2].X, 4);
            Assert.Equal(-0.8, rest.Places[2].Y, 3);
            Assert.Equal(Weight / 2 / 0.8, rest.Pulls[0], 2);
        }

        [Theory]
        [InlineData(0.9, 0)]
        [InlineData(1.0, 0)]
        [InlineData(1.1, 2)]
        public void A_link_pulls_only_past_its_length(double distance, double pull) =>
            Assert.Equal(pull, Statics.Pull(Spring(0, 1, 1, 20), distance), 9);
    }
}
