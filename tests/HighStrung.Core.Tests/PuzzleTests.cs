using System;
using System.Linq;
using Xunit;
using static HighStrung.Core.Tests.Rigs;

namespace HighStrung.Core.Tests
{
    public class PuzzleTests
    {
        static readonly V3 Up = Statics.Solve(Paradox(), Rig.Cut(Paradox().Whole, MiddleCord)).Places[ParadoxLamp];

        static V3 At(double height) => new V3(0, height, 0);
        static Puzzle Classic(int cuts = 1) => new Puzzle("Classic", Paradox(), new[] { Up }, cuts);

        [Fact]
        public void The_checker_finds_the_one_cut_that_solves_the_classic()
        {
            var report = Checker.Check(Classic());
            Assert.True(report.Solvable);
            Assert.Equal(1, report.Fewest);
            Assert.Equal(new[] { MiddleCord }, report.Order);
            Assert.Equal(new[] { 1u << MiddleCord }, report.Solutions);
            Assert.Equal(1, report.GoodOrders);
            Assert.Equal(1, report.AllOrders);
            Assert.Equal(6, report.States);
        }

        [Fact]
        public void The_checker_counts_the_cuts_that_make_things_worse()
        {
            var report = Checker.Check(Classic());
            Assert.Equal(2, report.LoweringFirstCuts);
            Assert.Equal(0, report.FatalFirstCuts);
        }

        [Fact]
        public void The_checker_stops_at_the_fewest_cuts() => Assert.Equal(1, Checker.Check(Classic(3)).Fewest);

        [Fact]
        public void A_ring_nothing_can_reach_makes_a_puzzle_unsolvable()
        {
            var report = Checker.Check(new Puzzle("Too high", Paradox(), new[] { At(-0.4) }, 2));
            Assert.False(report.Solvable);
            Assert.Empty(report.Solutions);
            Assert.Equal(0, report.AllOrders);
        }

        [Fact]
        public void A_puzzle_that_starts_solved_is_refused()
        {
            var rig = OnACord();
            Assert.False(Checker.Check(new Puzzle("Done", rig, new[] { At(-1.0) }, 1)).Solvable);
        }

        [Fact]
        public void Cutting_the_only_cord_is_fatal()
        {
            var report = Checker.Check(new Puzzle("Alone", OnACord(), new[] { At(-0.5) }, 1));
            Assert.Equal(1, report.FatalFirstCuts);
            Assert.False(report.Solvable);
        }

        [Fact]
        public void An_order_that_drops_a_lamp_on_the_way_does_not_count()
        {
            // The classic with softer springs, held up by one more cord. Without that cord the two springs in line reach the floor;
            // side by side they don't. So the middle cord has to go first.
            const int holding = 5;
            var classic = Paradox(0.02, 12);
            var rig = new Rig(classic.Nodes, classic.Links.Append(Cord(0, ParadoxLamp, 1.4)).ToArray());
            uint left = Rig.Cut(Rig.Cut(rig.Whole, holding), MiddleCord);
            var puzzle = new Puzzle("Order", rig, new[] { Statics.Solve(rig, left).Places[ParadoxLamp] }, 2);

            Assert.Equal(Verdict.Broken, puzzle.Judge(Statics.Solve(rig, Rig.Cut(rig.Whole, holding))));
            var report = Checker.Check(puzzle);
            Assert.Equal(2, report.Fewest);
            Assert.Equal(new[] { MiddleCord, holding }, report.Order);
            Assert.Equal(1, report.GoodOrders);
            Assert.Equal(2, report.AllOrders);
            Assert.Equal(1, report.FatalFirstCuts);
        }

        [Theory]
        [InlineData(0, true)]
        [InlineData(0.024, true)]
        [InlineData(-0.024, true)]
        [InlineData(0.026, false)]
        [InlineData(-0.026, false)]
        public void A_ring_is_five_centimetres_tall(double off, bool inside) => Assert.Equal(inside, Classic().InRing(0, Up.Y + off));

        [Fact]
        public void The_verdict_is_open_then_solved_then_broken()
        {
            var puzzle = Classic();
            Assert.Equal(Verdict.Open, puzzle.Judge(Statics.Solve(puzzle.Rig, puzzle.Rig.Whole)));
            Assert.Equal(Verdict.Solved, puzzle.Judge(Statics.Solve(puzzle.Rig, Rig.Cut(puzzle.Rig.Whole, MiddleCord))));
            Assert.Equal(Verdict.Broken, puzzle.Judge(Statics.Solve(puzzle.Rig, 0)));
        }

        [Fact]
        public void A_lamp_that_hangs_too_low_is_broken()
        {
            var puzzle = new Puzzle("Low", OnACord(-Puzzle.Floor + 0.01), new[] { At(-1.0) }, 1);
            Assert.Equal(Verdict.Broken, puzzle.Judge(Statics.Solve(puzzle.Rig, 1)));
        }

        [Fact]
        public void Every_lamp_needs_a_ring_and_every_puzzle_a_cut()
        {
            Assert.Throws<ArgumentException>(() => new Puzzle("None", Paradox(), new V3[0], 1));
            Assert.Throws<ArgumentException>(() => new Puzzle("None", Paradox(), new[] { At(-1.0) }, 0));
        }

        [Fact]
        public void With_two_lamps_both_have_to_reach_their_ring()
        {
            var rig = new Rig(new[] { Hook(), Hook(0.5), Lamp(0, -1), Lamp(0.5, -1) }, new[] { Cord(0, 2, 1), Cord(1, 3, 1) });
            var rest = Statics.Solve(rig, rig.Whole);
            Assert.Equal(Verdict.Solved, new Puzzle("Both", rig, new[] { At(-1.0), At(-1.0) }, 1).Judge(rest));
            Assert.Equal(Verdict.Open, new Puzzle("One", rig, new[] { At(-1.0), At(-0.8) }, 1).Judge(rest));
        }
    }

    public class TuningTests
    {
        [Fact]
        public void A_loose_cord_knocks_and_a_tight_one_rings()
        {
            Assert.False(Tuning.Rings(0));
            Assert.False(Tuning.Rings(Rig.KnotMass * Rig.Gravity));
            Assert.True(Tuning.Rings(Weight / 2));
        }

        [Fact]
        public void More_pull_never_gives_a_lower_note()
        {
            int last = Tuning.Note(Tuning.Silent);
            Assert.Equal(0, last);
            for (double pull = Tuning.Silent; pull < 60; pull += 0.05)
            {
                int note = Tuning.Note(pull);
                Assert.True(note >= last);
                last = note;
            }
            Assert.InRange(last, 24, 72);
        }

        [Fact]
        public void The_whole_lamp_and_half_the_lamp_are_different_notes() =>
            Assert.True(Tuning.Note(Weight) - Tuning.Note(Weight / 2) >= 5);

        [Fact]
        public void Every_note_belongs_to_the_same_five_note_scale()
        {
            var scale = new[] { 0, 2, 4, 7, 9 };
            for (double pull = 0.1; pull < 80; pull *= 1.03) Assert.Contains(Tuning.Note(pull) % 12, scale);
        }

        [Fact]
        public void Four_times_the_pull_is_an_octave_higher()
        {
            Assert.Equal(2, Tuning.Pitch(8, 1) / Tuning.Pitch(2, 1), 9);
            Assert.Equal(2, Tuning.Pitch(5, 0.5) / Tuning.Pitch(5, 1), 9);
            Assert.Equal(0, Tuning.Pitch(-1, 1));
        }
    }

    public class RigTextTests
    {
        static V3 At(double height) => new V3(0, height, 0);
        const string Text = "# a comment\npuzzle Loose Ends\ncuts 1\nhook 0 0\nknot 0 -0.6 0\nlamp 0.1 -1.5 0 ring 0 -1.2 0\nspring 0 1 0.1 20\ncord 1 2 0.12\n";

        [Fact]
        public void A_puzzle_reads_as_it_is_written()
        {
            var p = Assert.Single(RigText.Read(Text));
            Assert.Equal("Loose Ends", p.Name);
            Assert.Equal(1, p.Cuts);
            Assert.Equal(At(-1.2), Assert.Single(p.Rings));
            Assert.Equal(new[] { NodeKind.Hook, NodeKind.Knot, NodeKind.Lamp }, p.Rig.Nodes.Select(n => n.Kind));
            Assert.Equal(0.1, p.Rig.Nodes[2].Place.X);
            Assert.Equal(20, p.Rig.Links[0].Stiffness);
            Assert.Equal(LinkKind.Cord, p.Rig.Links[1].Kind);
        }

        [Fact]
        public void Writing_and_reading_gives_the_same_text_back()
        {
            string once = RigText.Write(RigText.Read(Text + "\n" + Text));
            Assert.Equal(once, RigText.Write(RigText.Read(once)));
            Assert.Equal(2, RigText.Read(once).Count);
        }

        [Theory]
        [InlineData("puzzle A\ncuts 1\nrope 0 1 2\n", "Line 3")]
        [InlineData("puzzle A\ncuts one\n", "Line 2")]
        [InlineData("puzzle A\nlamp 0 0 0\n", "Line 2")]
        [InlineData("puzzle A\nlamp 0 0 0 halo 0 1 0\n", "Line 2")]
        public void A_mistake_is_reported_with_its_line(string text, string where) =>
            Assert.Contains(where, Assert.Throws<FormatException>(() => RigText.Read(text)).Message);

        [Fact]
        public void Empty_text_has_no_puzzles() => Assert.Empty(RigText.Read("\n# nothing\n"));
    }
}
