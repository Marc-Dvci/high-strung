using System;
using System.Collections.Generic;

namespace HighStrung.Core
{
    public enum Verdict
    {
        /// <summary>Every lamp still hangs, and at least one is away from its ring.</summary>
        Open,

        /// <summary>Every lamp rests in its ring.</summary>
        Solved,

        /// <summary>A lamp came down to the floor.</summary>
        Broken,
    }

    /// <summary>A rig, the height of each lamp's ring, and how many cuts there are to spend.</summary>
    public sealed class Puzzle
    {
        /// <summary>A lamp is in its ring when it rests this close to it, in metres.</summary>
        public const double RingHalf = 0.025;

        /// <summary>How far under the ceiling a lamp can hang before it touches the floor of the smallest room, in metres.</summary>
        public const double Floor = -2.25;

        public readonly string Name;
        public readonly Rig Rig;

        /// <summary>Where each lamp has to come to rest. Only the height is judged.</summary>
        public readonly IReadOnlyList<V3> Rings;
        public readonly int Cuts;

        public Puzzle(string name, Rig rig, IReadOnlyList<V3> rings, int cuts)
        {
            if (rings.Count != rig.Lamps.Count) throw new ArgumentException("Every lamp needs a ring.");
            if (cuts < 1) throw new ArgumentException("A puzzle needs at least one cut.");
            Name = name;
            Rig = rig;
            Rings = rings;
            Cuts = cuts;
        }

        public bool InRing(int lamp, double height) => Math.Abs(height - Rings[lamp].Y) <= RingHalf;

        public Verdict Judge(Rest rest)
        {
            bool all = true;
            for (int i = 0; i < Rig.Lamps.Count; i++)
            {
                int node = Rig.Lamps[i];
                if (!rest.Hung[node] || rest.Places[node].Y <= Floor) return Verdict.Broken;
                all &= InRing(i, rest.Places[node].Y);
            }
            return all ? Verdict.Solved : Verdict.Open;
        }
    }
}
