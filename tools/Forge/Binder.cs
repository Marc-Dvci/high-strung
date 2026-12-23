using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HighStrung.Core;

namespace HighStrung.Forge
{
    /// <summary>Puts found puzzles in order: the 24 levels, then one lamp for every night, a little harder towards Sunday.</summary>
    static class Binder
    {
        static readonly (string kind, int count)[] Levels = { ("easy", 3), ("one", 2), ("wild", 3), ("two", 5), ("pair", 4), ("pair3", 3), ("trio", 3) };
        static readonly string[] Week = { "one", "wild", "one", "two", "pair", "pair3", "trio" };

        static readonly string[] Names =
        {
            "High Strung", "Loose Ends", "Cut Some Slack", "No Strings Attached", "Second String", "Tug of War", "Spring Forward", "At the End of My Rope",
            "A Good Stretch", "Knot So Fast", "Under Tension", "Hanging by a Thread", "Coiled", "Tied Together", "Pulling Strings", "Double Knot",
            "Give and Take", "Rope Trick", "The Long Way Down", "Fit to Be Tied", "Learn the Ropes", "Three on a String", "Highwire", "Out of Reach",
        };

        /// <summary>The arrangement of 1991: two springs in a row, tied by a short cord, and two loose cords waiting to share the load.</summary>
        public static Puzzle Classic()
        {
            const double k = 15, l0 = 0.08, tie = 0.24, slack = 0.02, aside = 0.24;
            double e = (Rig.LampMass + Rig.KnotMass) * Rig.Gravity / k;
            var nodes = new[]
            {
                new Node(NodeKind.Hook, V3.Zero, 0), new Node(NodeKind.Hook, new V3(-aside, 0, 0), 0),
                new Node(NodeKind.Knot, new V3(0, -l0 - e, 0), Rig.KnotMass), new Node(NodeKind.Knot, new V3(0, -l0 - e - tie, 0), Rig.KnotMass),
                new Node(NodeKind.Lamp, new V3(0, -2 * (l0 + e) - tie, 0), Rig.LampMass),
            };
            double down = l0 + e + tie;
            var links = new[]
            {
                new Link(LinkKind.Spring, 0, 2, l0, k), new Link(LinkKind.Cord, 2, 3, tie, Rig.CordStiffness), new Link(LinkKind.Spring, 3, 4, l0, k),
                new Link(LinkKind.Cord, 1, 3, Math.Round(Math.Sqrt(down * down + aside * aside) + slack, 3), Rig.CordStiffness), new Link(LinkKind.Cord, 2, 4, Math.Round(down + slack, 3), Rig.CordStiffness),
            };
            var rig = new Rig(nodes, links);
            var ring = Statics.Solve(rig, Rig.Cut(rig.Whole, 1)).Places[4];
            return RigText.Read(RigText.Write(new[] { new Puzzle(Names[0], rig, new[] { ring }, 1) }))[0];
        }

        public static int Bind(string found, string output)
        {
            var pool = new Dictionary<string, Queue<Puzzle>>();
            foreach (var kind in Levels.Select(l => l.kind))
            {
                // The files of one kind, dealt in turn, so that the best of each search comes first.
                var files = Directory.GetFiles(found, kind + "-*.rig").OrderBy(f => f, StringComparer.Ordinal).Select(f => RigText.Read(File.ReadAllText(f))).ToList();
                var dealt = new List<Puzzle>();
                for (int i = 0; files.Any(f => i < f.Count); i++) dealt.AddRange(files.Where(f => i < f.Count).Select(f => f[i]));
                pool[kind] = new Queue<Puzzle>(dealt.GroupBy(p => Maker.Shape(p.Rig)).Select(g => g.First()));
            }

            var levels = new List<Puzzle> { Classic() };
            foreach (var (kind, count) in Levels)
                levels.AddRange(Enumerable.Range(0, count).Select(_ => pool[kind].Dequeue()).OrderBy(p => p.Rig.Links.Count));
            if (levels.Count != Names.Length) throw new InvalidOperationException($"{levels.Count} levels, {Names.Length} names");
            for (int i = 0; i < levels.Count; i++) levels[i] = new Puzzle(Names[i], levels[i].Rig, levels[i].Rings, levels[i].Cuts);

            var nights = new List<Puzzle>();
            for (; nights.Count < 364 && Week.GroupBy(k => k).All(g => pool[g.Key].Count >= g.Count());)
                foreach (var kind in Week) nights.Add(new Puzzle($"Night {nights.Count + 1}", pool[kind].Peek().Rig, pool[kind].Peek().Rings, pool[kind].Dequeue().Cuts));

            Directory.CreateDirectory(output);
            File.WriteAllText(Path.Combine(output, "levels.txt"), RigText.Write(levels));
            File.WriteAllText(Path.Combine(output, "nights.txt"), RigText.Write(nights));
            Console.WriteLine($"{levels.Count} levels, {nights.Count} nights");
            return 0;
        }
    }
}
