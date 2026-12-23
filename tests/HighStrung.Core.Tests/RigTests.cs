using System;
using Xunit;
using static HighStrung.Core.Tests.Rigs;

namespace HighStrung.Core.Tests
{
    public class RigTests
    {
        [Fact]
        public void A_rig_needs_a_lamp() =>
            Assert.Throws<ArgumentException>(() => new Rig(new[] { Hook(), Knot(0, -1) }, new[] { Cord(0, 1, 1) }));

        [Theory]
        [InlineData(0, 0)]
        [InlineData(0, 2)]
        [InlineData(-1, 1)]
        public void A_link_joins_two_different_nodes_that_exist(int a, int b) =>
            Assert.Throws<ArgumentException>(() => new Rig(new[] { Hook(), Lamp(0, -1) }, new[] { Cord(a, b, 1) }));

        [Theory]
        [InlineData(0, 20)]
        [InlineData(-1, 20)]
        [InlineData(1, 0)]
        [InlineData(double.NaN, 20)]
        public void A_link_needs_a_length_and_a_stiffness(double length, double stiffness) =>
            Assert.Throws<ArgumentException>(() => new Rig(new[] { Hook(), Lamp(0, -1) }, new[] { Spring(0, 1, length, stiffness) }));

        [Fact]
        public void A_rig_has_room_for_24_links_and_no_more()
        {
            Assert.Equal((1u << 24) - 1, OnSprings(24, 20).Whole);
            Assert.Throws<ArgumentException>(() => OnSprings(25, 20));
        }

        [Fact]
        public void Cutting_removes_one_link_from_the_set()
        {
            uint kept = Rig.Cut(0b1111, 2);
            Assert.Equal(0b1011u, kept);
            Assert.False(Rig.Has(kept, 2));
            Assert.True(Rig.Has(kept, 3));
            Assert.Equal(kept, Rig.Cut(kept, 2));
        }

        [Fact]
        public void Everything_below_a_cut_comes_loose_with_it()
        {
            var rig = new Rig(new[] { Hook(), Knot(0, -0.5), Lamp(0, -1) }, new[] { Cord(0, 1, 0.5), Cord(1, 2, 0.5) });
            Assert.Equal(new[] { true, true, true }, rig.Hung(0b11));
            Assert.Equal(new[] { true, false, false }, rig.Hung(0b10));
            Assert.Equal(new[] { true, true, false }, rig.Hung(0b01));
        }

        [Fact]
        public void A_direction_has_a_length_a_product_and_a_readable_form()
        {
            var v = new V3(3, 0, 4);
            Assert.Equal(5, v.Length);
            Assert.Equal(25, V3.Dot(v, v));
            Assert.Equal(new V3(6, 0, 8), v * 2);
            Assert.Equal(V3.Zero, v - v);
            Assert.True(v.Equals((object)new V3(3, 0, 4)));
            Assert.False(v.Equals("v"));
            Assert.Equal(v.GetHashCode(), new V3(3, 0, 4).GetHashCode());
            Assert.Equal("(3, 0, 4)", v.ToString());
        }
    }
}
