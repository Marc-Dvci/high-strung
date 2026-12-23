using System;
using System.Collections.Generic;
using System.Linq;

namespace HighStrung.Core
{
    /// <summary>
    /// Many rigs hang on one upright line, where a cord would hide the spring beside it. Lanes set such links side by side, tied to
    /// a small bar instead of a ring, so that every link can be seen and pointed at. Only the drawing changes, never the forces.
    /// </summary>
    public static class Lanes
    {
        /// <summary>Distance between two lanes, in metres.</summary>
        public const double Width = 0.055;

        /// <summary>Two links closer than this over a stretch of height hide each other.</summary>
        const double Near = 0.044, Stretch = 0.03;

        /// <summary>The lane of every link: 0 is where its nodes are, 1 is one lane to the right, -1 one to the left.</summary>
        public static int[] Of(Rig rig, Rest rest)
        {
            int count = rig.Links.Count;
            var lanes = new int[count];
            var placed = new List<int>();
            // Springs keep the middle, then the cords that carry something; loose cords give way.
            foreach (int k in Enumerable.Range(0, count).OrderBy(k => rig.Links[k].Kind == LinkKind.Spring ? 0 : Tuning.Rings(rest.Pulls[k]) ? 1 : 2).ThenByDescending(k => rig.Links[k].Length))
            {
                for (int tried = 0; ; tried++)
                {
                    lanes[k] = tried == 0 ? 0 : (tried + 1) / 2 * ((tried + k) % 2 == 0 ? 1 : -1);
                    if (placed.All(o => !Hides(rig, rest, k, lanes[k], o, lanes[o]))) break;
                }
                placed.Add(k);
            }
            return lanes;
        }

        /// <summary>Whether two links, drawn in these lanes, run on top of each other as seen from the front.</summary>
        public static bool Hides(Rig rig, Rest rest, int first, int firstLane, int second, int secondLane)
        {
            V3 a = rest.Places[rig.Links[first].A], b = rest.Places[rig.Links[first].B], c = rest.Places[rig.Links[second].A], d = rest.Places[rig.Links[second].B];
            double top = Math.Min(Math.Max(a.Y, b.Y), Math.Max(c.Y, d.Y)), bottom = Math.Max(Math.Min(a.Y, b.Y), Math.Min(c.Y, d.Y));
            if (top - bottom < Stretch) return false;
            // Compared a little inside the shared height, because links that only meet at a node are fine.
            double high = Math.Abs(Across(a, b, top - 0.25 * (top - bottom)) + firstLane * Width - Across(c, d, top - 0.25 * (top - bottom)) - secondLane * Width);
            double low = Math.Abs(Across(a, b, bottom + 0.25 * (top - bottom)) + firstLane * Width - Across(c, d, bottom + 0.25 * (top - bottom)) - secondLane * Width);
            return high < Near && low < Near;
        }

        static double Across(V3 a, V3 b, double y) => Math.Abs(b.Y - a.Y) < 1e-9 ? a.X : a.X + (b.X - a.X) * (y - a.Y) / (b.Y - a.Y);
    }
}
