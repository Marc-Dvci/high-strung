using System;
using System.Collections.Generic;
using System.Linq;
using HighStrung.Core;

namespace HighStrung.Forge
{
    /// <summary>What kind of puzzle to look for.</summary>
    sealed class Order
    {
        public string Name;
        public int Cuts, Lamps, LeastLinks, MostLinks;
        public double LeastRise;

        /// <summary>Springs in line in each part of the chain that holds a lamp. Empty: decide at random.</summary>
        public int[][] Plans = new int[0][];
    }

    sealed class Found
    {
        public Puzzle Puzzle;
        public Report Report;
        public double Rise, Score;
        public string Shape;

        /// <summary>Cords that look like the answer and are not, and answers that don't look like one.</summary>
        public int Traps, Odd;
    }

    /// <summary>
    /// Builds a random rig out of parts, tries every set of cuts, then puts the rings where exactly one set takes the lamps.
    /// </summary>
    sealed class Maker
    {
        readonly Random random;
        List<Node> nodes;
        List<Link> links;
        List<(int a, int b)> loose;
        List<double> hooks;
        List<int> joints;

        public Maker(int seed) => random = new Random(seed);

        double Between(double a, double b) => a + (b - a) * random.NextDouble();
        int Knot(int above, int below) 
        {
            var a = nodes[above].Place;
            var b = nodes[below].Place;
            nodes.Add(new Node(NodeKind.Knot, (a + b) * 0.5 + new V3(Between(-0.05, 0.05), 0, 0), Rig.KnotMass));
            return nodes.Count - 1;
        }

        int Hook(double near)
        {
            for (int i = 0; i < 20; i++)
            {
                double x = Math.Clamp(near + Between(0.14, 0.45) * (random.Next(2) * 2 - 1), -0.95, 0.95);
                if (hooks.Any(h => Math.Abs(h - x) < 0.12)) continue;
                hooks.Add(x);
                nodes.Add(new Node(NodeKind.Hook, new V3(x, 0, Between(-0.12, 0.12)), 0));
                return nodes.Count - 1;
            }
            return 0;
        }

        void Spring(int a, int b, double k) => links.Add(new Link(LinkKind.Spring, a, b, Between(0.05, 0.12), k));
        void Cord(int a, int b, double length) => links.Add(new Link(LinkKind.Cord, a, b, length, Rig.CordStiffness));

        void Hang(int top, int bottom, double load, int depth)
        {
            double r = random.NextDouble();
            bool room = links.Count + loose.Count < 11;
            if (depth > 0 && room && r < 0.62)
            {
                int springs = random.NextDouble() < 0.22 && links.Count < 5 ? 3 : 2;
                var tops = new List<int>();
                var ends = new List<int>();
                int at = top;
                for (int i = 0; i < springs; i++)
                {
                    int end = i == springs - 1 ? bottom : Knot(at, bottom);
                    double k = load * Rig.Gravity / Between(0.22, 0.6);
                    if (depth > 1 && random.NextDouble() < 0.25) Hang(at, end, load, 0);
                    else Spring(at, end, k);
                    if (i == springs - 1) break;
                    ends.Add(end);
                    int next = Knot(end, bottom);
                    Cord(end, next, Between(0.08, 0.2));
                    tops.Add(next);
                    at = next;
                }
                foreach (int t in tops) loose.Add((nodes[top].Kind == NodeKind.Hook || random.NextDouble() < 0.7 ? Hook(nodes[top].Place.X) : top, t));
                foreach (int e in ends) loose.Add((e, bottom));
            }
            else if (depth > 0 && room && r < 0.78)
            {
                int middle = Knot(top, bottom);
                Hang(top, middle, load, depth - 1);
                Hang(middle, bottom, load, depth - 1);
            }
            else if (r < 0.92) Spring(top, bottom, load * Rig.Gravity / Between(0.15, 0.5));
            else Cord(top, bottom, Between(0.15, 0.6));
        }

        /// <summary>Springs in line, each tied to the next by a short cord, with a loose cord past every joint.</summary>
        void Chain(int top, int bottom, int springs, double stretch)
        {
            int at = top;
            for (int i = 0; i < springs; i++)
            {
                int end = i == springs - 1 ? bottom : Knot(at, bottom);
                Spring(at, end, Rig.Gravity / (stretch * Between(0.7, 1.2)));
                if (i == springs - 1) break;
                int next = Knot(end, bottom);
                joints.Add(links.Count);
                Cord(end, next, Between(0.06, 0.15));
                loose.Add((nodes[top].Kind == NodeKind.Hook || random.NextDouble() < 0.6 ? Hook(nodes[top].Place.X) : top, next));
                loose.Add((end, bottom));
                at = next;
            }
        }

        void Plan(int top, int bottom, int[] parts)
        {
            int total = parts.Sum();
            double stretch = Math.Max(0.1, (Between(1.35, 1.95) - 0.08 * total - 0.10 * (total - 1)) / total);
            int at = top;
            for (int i = 0; i < parts.Length; i++)
            {
                int end = i == parts.Length - 1 ? bottom : Knot(at, bottom);
                Chain(at, end, parts[i], stretch);
                at = end;
            }
        }

        Rig Build(Order order)
        {
            nodes = new List<Node>();
            links = new List<Link>();
            loose = new List<(int, int)>();
            hooks = new List<double>();
            joints = new List<int>();
            var lamps = new List<int>();
            double wide = order.Lamps == 1 ? 0 : order.Lamps == 2 ? 0.42 : 0.62;
            for (int i = 0; i < order.Lamps; i++)
            {
                double x = order.Lamps == 1 ? 0 : -wide + 2 * wide * i / (order.Lamps - 1);
                hooks.Add(x);
                nodes.Add(new Node(NodeKind.Hook, new V3(x, 0, 0), 0));
                nodes.Add(new Node(NodeKind.Lamp, new V3(x, -1.6, 0), Rig.LampMass));
                lamps.Add(nodes.Count - 1);
            }
            for (int i = 0; i < order.Lamps; i++)
            {
                if (order.Plans.Length > 0) Plan(lamps[i] - 1, lamps[i], order.Plans[random.Next(order.Plans.Length)]);
                else Hang(lamps[i] - 1, lamps[i], 1, order.Lamps == 1 ? 2 : 1);
            }

            // Ties between neighbours, so that a cut for one lamp is felt by the other.
            for (int i = 0; i + 1 < order.Lamps; i++)
            {
                int ties = random.Next(1, 3);
                for (int j = 0; j < ties; j++) loose.Add((Near(lamps[i]), Near(lamps[i + 1])));
            }

            var first = new Rig(nodes.ToArray(), links.ToArray());
            var rest = Statics.Solve(first, first.Whole);
            int extra = random.Next(0, 3);
            for (int i = 0; i < extra; i++) loose.Add((Hook(Between(-0.6, 0.6)), random.Next(nodes.Count)));
            var places = new List<V3>(rest.Places);
            while (places.Count < nodes.Count) places.Add(nodes[places.Count].Place);
            foreach (var (a, b) in loose)
            {
                if (a == b || nodes[a].Kind == NodeKind.Hook && nodes[b].Kind == NodeKind.Hook) continue;
                if (links.Any(l => l.A == a && l.B == b || l.A == b && l.B == a)) continue;
                double far = (places[a] - places[b]).Length;
                if (far < 0.12) continue;
                double r = random.NextDouble();
                if (r < 0.8) Cord(a, b, far + Between(0.012, 0.1));
                else if (r < 0.9) Cord(a, b, far - Between(0.0, 0.03));
                else links.Add(new Link(LinkKind.Spring, a, b, Math.Max(0.05, far * Between(0.4, 0.9)), Between(8, 25)));
            }
            return links.Count > Rig.MostLinks ? null : new Rig(nodes.ToArray(), links.ToArray());
        }

        /// <summary>A knot or lamp of the same hanger as this lamp.</summary>
        int Near(int lamp)
        {
            var seen = new HashSet<int> { lamp };
            for (int i = 0; i < 6; i++)
                foreach (var l in links)
                {
                    if (seen.Contains(l.A) && nodes[l.B].Kind == NodeKind.Knot) seen.Add(l.B);
                    if (seen.Contains(l.B) && nodes[l.A].Kind == NodeKind.Knot) seen.Add(l.A);
                }
            return seen.ElementAt(random.Next(seen.Count));
        }

        public Found Try(Order order)
        {
            var rig = Build(order);
            if (rig == null || rig.Links.Count < order.LeastLinks || rig.Links.Count > order.MostLinks) return null;
            rig = Tidy(rig);
            if (rig == null) return null;
            uint whole = rig.Whole;
            var start = Statics.Solve(rig, whole);
            if (start.Residual > 1e-5) return null;
            var lamps = rig.Lamps;
            foreach (int l in lamps)
                if (start.Places[l].Y > -1.05 || start.Places[l].Y < -2.12) return null;
            if (!Clear(rig, start)) return null;

            // The planned cuts have to be worth the trouble before everything else is tried.
            if (order.Plans.Length > 0 && joints.Count == order.Cuts)
            {
                uint planned = whole;
                foreach (int j in joints) planned = Rig.Cut(planned, j);
                var end = Statics.Solve(rig, planned, start.Places);
                if (lamps.Any(l => !end.Hung[l]) || lamps.Sum(l => end.Places[l].Y - start.Places[l].Y) < order.LeastRise * order.Lamps) return null;
            }

            // Every state within reach, whatever the order, with the lamps off the floor all the way.
            var layer = new Dictionary<uint, V3[]> { [whole] = start.Places };
            var states = new List<(uint kept, int cuts, V3[] places)> { (whole, 0, start.Places) };
            for (int c = 1; c <= order.Cuts; c++)
            {
                var next = new Dictionary<uint, V3[]>();
                foreach (var s in layer)
                    for (int k = 0; k < rig.Links.Count; k++)
                    {
                        if (!Rig.Has(s.Key, k)) continue;
                        uint left = Rig.Cut(s.Key, k);
                        if (next.ContainsKey(left)) continue;
                        var r = Statics.Solve(rig, left, s.Value);
                        if (lamps.Any(l => !r.Hung[l] || r.Places[l].Y <= Puzzle.Floor)) continue;
                        next[left] = r.Places;
                        states.Add((left, c, r.Places));
                    }
                layer = next;
            }

            double Sum(V3[] places) => lamps.Sum(l => places[l].Y - start.Places[l].Y);
            double top = states.Max(s => Sum(s.places));
            Found best = null;
            double most = double.MinValue;
            foreach (var s in states)
            {
                if (s.cuts != order.Cuts) continue;
                double least = lamps.Min(l => s.places[l].Y - start.Places[l].Y), sum = Sum(s.places);
                if (least < (order.Lamps == 1 ? order.LeastRise : 0.05) || sum < order.LeastRise * order.Lamps) continue;
                // A ring just under the highest place is a trap for whoever cuts everything that lifts.
                double worth = Interest(rig, whole & ~s.kept) + 0.8 * sum / order.Lamps + (top - sum > 0.07 ? 0.35 : 0);
                if (worth <= most) continue;
                // No other state may come near these rings.
                if (states.Any(o => o.kept != s.kept && lamps.All(l => Math.Abs(o.places[l].Y - s.places[l].Y) < 1.9 * Puzzle.RingHalf))) continue;
                most = worth;
                best = new Found { Rise = sum, Puzzle = new Puzzle(order.Name, rig, lamps.Select(l => new V3(Math.Round(s.places[l].X, 3), Math.Round(s.places[l].Y, 3), Math.Round(s.places[l].Z, 3))).ToArray(), order.Cuts) };
            }
            if (best == null) return null;
            best.Puzzle = RigText.Read(RigText.Write(new[] { best.Puzzle }))[0];
            best.Report = Checker.Check(best.Puzzle);
            var rep = best.Report;
            if (rep.Fewest != order.Cuts || rep.Solutions.Count != 1) return null;
            int n = rig.Links.Count, bad = rep.FatalFirstCuts + rep.LoweringFirstCuts;
            // A link nobody would ever consider makes a rig busier, not harder.
            double idle = Enumerable.Range(0, n).Count(k => start.Pulls[k] <= 0 && order.Cuts < 3 && StaysLoose(states, rig, k)) / (double)n;
            best.Traps = Enumerable.Range(0, n).Count(k => Tempting(rig, k) && !best.Report.Order.Contains(k));
            best.Odd = best.Report.Order.Count(k => !Tempting(rig, k));
            best.Score = most - 0.10 * Crossings(rig, start) + 0.5 * Math.Min(1, bad / (0.55 * n)) + (rep.AllOrders > 1 ? 0.5 * (1 - rep.GoodOrders / (double)rep.AllOrders) : 0) + Misleads(rig, states, rep, lamps) - 0.6 * idle - 0.012 * n;
            best.Shape = Shape(rig);
            return best;
        }

        /// <summary>A cord between two springs: the one the first level teaches to cut.</summary>
        static bool Tempting(Rig rig, int link)
        {
            var l = rig.Links[link];
            bool Sprung(int node) => rig.Nodes[node].Kind == NodeKind.Knot && rig.Links.Any(o => o.Kind == LinkKind.Spring && (o.A == node || o.B == node));
            return l.Kind == LinkKind.Cord && Sprung(l.A) && Sprung(l.B);
        }

        /// <summary>More when the obvious cords are not all right, and when a cut that does not look right is.</summary>
        static double Interest(Rig rig, uint cuts)
        {
            int traps = 0, odd = 0;
            for (int k = 0; k < rig.Links.Count; k++)
            {
                bool tempting = Tempting(rig, k), cut = Rig.Has(cuts, k);
                if (tempting && !cut) traps++;
                if (!tempting && cut) odd++;
            }
            return 0.4 * Math.Min(traps, 2) + 0.45 * Math.Min(odd, 1);
        }

        /// <summary>Links that cross in front of each other as the player sees them.</summary>
        static int Crossings(Rig rig, Rest rest)
        {
            int n = 0;
            double Side(V3 a, V3 b, V3 c) => (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);
            for (int i = 0; i < rig.Links.Count; i++)
                for (int j = 0; j < i; j++)
                {
                    Link p = rig.Links[i], q = rig.Links[j];
                    if (p.A == q.A || p.A == q.B || p.B == q.A || p.B == q.B) continue;
                    V3 a = rest.Places[p.A], b = rest.Places[p.B], c = rest.Places[q.A], d = rest.Places[q.B];
                    if (Side(a, b, c) * Side(a, b, d) < 0 && Side(c, d, a) * Side(c, d, b) < 0) n++;
                }
            return n;
        }

        static bool StaysLoose(List<(uint kept, int cuts, V3[] places)> states, Rig rig, int k)
        {
            var l = rig.Links[k];
            foreach (var s in states)
                if (Rig.Has(s.kept, k) && Statics.Pull(l, (s.places[l.A] - s.places[l.B]).Length) > Tuning.Silent) return false;
            return true;
        }

        /// <summary>0.4 when the single best-looking first cut is not part of the solution.</summary>
        static double Misleads(Rig rig, List<(uint kept, int cuts, V3[] places)> states, Report rep, IReadOnlyList<int> lamps)
        {
            if (rep.Fewest < 2) return 0;
            var one = states.Where(s => s.cuts == 1).OrderByDescending(s => lamps.Sum(l => s.places[l].Y)).FirstOrDefault();
            return one.places != null && (rep.Solutions[0] & (rig.Whole & ~one.kept)) == 0 ? 0.4 : 0;
        }

        /// <summary>Drops the hooks nothing hangs from, and lays the nodes out where they rest.</summary>
        static Rig Tidy(Rig rig)
        {
            var rest = Statics.Solve(rig, rig.Whole);
            var used = new HashSet<int>(rig.Links.SelectMany(l => new[] { l.A, l.B }));
            var map = new Dictionary<int, int>();
            var nodes = new List<Node>();
            for (int i = 0; i < rig.Nodes.Count; i++)
            {
                if (!used.Contains(i)) continue;
                if (!rest.Hung[i]) return null;
                map[i] = nodes.Count;
                var p = rest.Places[i];
                nodes.Add(new Node(rig.Nodes[i].Kind, new V3(Math.Round(p.X, 3), Math.Round(p.Y, 3), Math.Round(p.Z, 3)), rig.Nodes[i].Mass));
            }
            var links = rig.Links.Select(l => new Link(l.Kind, map[l.A], map[l.B], Math.Round(l.Length, 3), Math.Round(l.Stiffness, 1)));
            return new Rig(nodes, links.ToArray());
        }

        /// <summary>Rings and lamps far enough apart to point at, and nothing outside the frame.</summary>
        static bool Clear(Rig rig, Rest rest)
        {
            for (int i = 0; i < rig.Nodes.Count; i++)
            {
                if (Math.Abs(rest.Places[i].X) > 1.0) return false;
                for (int j = 0; j < i; j++)
                {
                    double need = rig.Nodes[i].Kind == NodeKind.Lamp || rig.Nodes[j].Kind == NodeKind.Lamp ? 0.2 : 0.075;
                    if (rig.Nodes[i].Kind == NodeKind.Lamp && rig.Nodes[j].Kind == NodeKind.Lamp) need = 0.34;
                    if ((rest.Places[i] - rest.Places[j]).Length < need) return false;
                }
            }
            return true;
        }

        /// <summary>A signature that is the same for two rigs joined the same way.</summary>
        public static string Shape(Rig rig)
        {
            var tag = rig.Nodes.Select(n => n.Kind.ToString().Substring(0, 1)).ToArray();
            for (int round = 0; round < 3; round++)
            {
                var next = new string[tag.Length];
                for (int i = 0; i < tag.Length; i++)
                    next[i] = tag[i] + "(" + string.Join(",", rig.Links.Where(l => l.A == i || l.B == i).Select(l => (l.Kind == LinkKind.Cord ? "c" : "s") + tag[l.A == i ? l.B : l.A]).OrderBy(x => x, StringComparer.Ordinal)) + ")";
                tag = next.Select(t => ((uint)Hash(t)).ToString("x")).ToArray();
            }
            return ((uint)Hash(string.Join("|", tag.OrderBy(x => x, StringComparer.Ordinal)))).ToString("x8");
        }

        static int Hash(string s)
        {
            unchecked
            {
                int h = (int)2166136261;
                foreach (char c in s) h = (h ^ c) * 16777619;
                return h;
            }
        }
    }
}
