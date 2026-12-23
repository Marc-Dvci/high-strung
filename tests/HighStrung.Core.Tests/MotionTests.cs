using System;
using Xunit;
using static HighStrung.Core.Tests.Rigs;

namespace HighStrung.Core.Tests
{
    public class MotionTests
    {
        const double Frame = 1.0 / 72;

        static void Run(Motion motion, double seconds)
        {
            for (double t = 0; t < seconds; t += Frame) motion.Advance(Frame);
        }

        [Fact]
        public void A_rig_left_alone_stays_where_it_rests()
        {
            var rig = Paradox();
            var motion = new Motion(rig, -2.4, rig.Whole);
            double before = motion.Places[ParadoxLamp].Y;
            Run(motion, 2);
            Assert.Equal(before, motion.Places[ParadoxLamp].Y, 3);
            Assert.True(motion.LampSpeed < 0.001);
        }

        [Fact]
        public void After_a_cut_the_lamp_settles_where_the_level_checker_says()
        {
            var rig = Paradox();
            uint left = Rig.Cut(rig.Whole, MiddleCord);
            var motion = new Motion(rig, -2.4, rig.Whole);
            motion.Cut(MiddleCord);
            Assert.Equal(left, motion.Kept);
            Run(motion, 14);
            Assert.Equal(Statics.Solve(rig, left).Places[ParadoxLamp].Y, motion.Places[ParadoxLamp].Y, 3);
        }

        [Fact]
        public void Climbing_counts_up_and_down_but_not_swinging()
        {
            var motion = new Motion(OnACord(), -2.4, 1);
            motion.Speeds[1] = new V3(0.5, 0, 0);
            Assert.Equal(0.5, motion.LampSpeed, 9);
            Assert.Equal(0, motion.LampClimb, 9);
            motion.Speeds[1] = new V3(0, -0.2, 0);
            Assert.Equal(0.2, motion.LampClimb, 9);
        }

        [Fact]
        public void The_lamp_goes_up_within_a_second_of_the_cut()
        {
            var rig = Paradox();
            var motion = new Motion(rig, -2.4, rig.Whole);
            double before = motion.Places[ParadoxLamp].Y, highest = before;
            motion.Cut(MiddleCord);
            for (double t = 0; t < 1; t += Frame)
            {
                motion.Advance(Frame);
                highest = Math.Max(highest, motion.Places[ParadoxLamp].Y);
            }
            Assert.True(highest > before + 0.24);
        }

        [Theory]
        [InlineData(1.0 / 20)]
        [InlineData(1.0 / 90)]
        [InlineData(1.0 / 144)]
        public void The_bounce_is_the_same_at_any_frame_rate(double frame)
        {
            var rig = Paradox();
            Motion At(double step)
            {
                var m = new Motion(rig, -2.4, rig.Whole);
                m.Cut(MiddleCord);
                int steps = (int)Math.Round(0.6 / step);
                for (int i = 0; i < steps; i++) m.Advance(step);
                m.Advance(0.6 - steps * step);
                return m;
            }
            // Two frame rates may end one step of 1/2400 s apart.
            Assert.InRange(At(frame).Places[ParadoxLamp].Y - At(Frame).Places[ParadoxLamp].Y, -0.002, 0.002);
        }

        [Fact]
        public void A_long_pause_does_not_make_the_rig_jump()
        {
            var rig = Paradox();
            var motion = new Motion(rig, -2.4, rig.Whole);
            motion.Cut(MiddleCord);
            motion.Advance(60);
            Assert.InRange(motion.Places[ParadoxLamp].Y, -1.7, -1.0);
        }

        [Fact]
        public void A_lamp_cut_loose_falls_to_the_floor_and_stops_there()
        {
            var motion = new Motion(OnACord(), -2.4, 1);
            motion.Cut(0);
            Run(motion, 2);
            Assert.Equal(-2.4, motion.Places[1].Y, 6);
            Assert.Equal(0, motion.Pull(0));
        }

        [Fact]
        public void Tying_a_cord_again_puts_everything_back()
        {
            var rig = Paradox();
            var before = Statics.Solve(rig, rig.Whole);
            var motion = new Motion(rig, -2.4, rig.Whole);
            motion.Cut(MiddleCord);
            Run(motion, 1);
            motion.Restore(rig.Whole, before.Places);
            Assert.Equal(rig.Whole, motion.Kept);
            Assert.Equal(before.Places, motion.Places);
            Assert.Equal(0, motion.LampSpeed);
        }

        [Fact]
        public void A_pluck_shakes_the_knots_and_leaves_the_lamp_where_it_was()
        {
            var rig = Paradox();
            var motion = new Motion(rig, -2.4, rig.Whole);
            double before = motion.Places[ParadoxLamp].Y;
            motion.Knock(MiddleCord, new V3(0.4, 0, 0));
            motion.Knock(0, new V3(0.4, 0, 0));
            motion.Advance(0.05);
            Assert.NotEqual(0, motion.Places[1].X);
            Run(motion, 14);
            Assert.Equal(before, motion.Places[ParadoxLamp].Y, 3);
        }
    }
}
