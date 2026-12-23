using System.Linq;

namespace HighStrung.Core.Tests
{
    /// <summary>Small rigs whose answers can be worked out by hand.</summary>
    static class Rigs
    {
        public const double Weight = Rig.LampMass * Rig.Gravity;

        public static Node Hook(double x = 0, double z = 0) => new Node(NodeKind.Hook, new V3(x, 0, z), 0);
        public static Node Knot(double x, double y) => new Node(NodeKind.Knot, new V3(x, y, 0), Rig.KnotMass);
        public static Node Lamp(double x, double y) => new Node(NodeKind.Lamp, new V3(x, y, 0), Rig.LampMass);
        public static Link Cord(int a, int b, double length) => new Link(LinkKind.Cord, a, b, length, Rig.CordStiffness);
        public static Link Spring(int a, int b, double length, double stiffness) => new Link(LinkKind.Spring, a, b, length, stiffness);

        public static Rig OnACord(double length = 1) => new Rig(new[] { Hook(), Lamp(0, -length) }, new[] { Cord(0, 1, length) });

        public static Rig OnSprings(int count, double stiffness, double length = 0.3) =>
            new Rig(new[] { Hook(), Lamp(0, -1) }, Enumerable.Range(0, count).Select(_ => Spring(0, 1, length, stiffness)).ToArray());

        /// <summary>The arrangement of Cohen and Horowitz (Nature, 1991): two springs in line, tied by a short cord, and two loose cords.</summary>
        public static Rig Paradox(double slack = 0.05, double stiffness = 20)
        {
            double loose = 0.25 + Weight / stiffness + 0.12 + slack;
            return new Rig(
                new[] { Hook(), Knot(0, -0.74), Knot(0, -0.86), Lamp(0, -1.6) },
                new[] { Spring(0, 1, 0.25, stiffness), Cord(1, 2, 0.12), Spring(2, 3, 0.25, stiffness), Cord(0, 2, loose), Cord(1, 3, loose) });
        }

        public const int MiddleCord = 1;
        public const int ParadoxLamp = 3;
    }
}
