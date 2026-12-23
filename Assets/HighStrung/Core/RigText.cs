using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace HighStrung.Core
{
    /// <summary>
    /// Reads and writes puzzles as plain text, one line per part, so a level can be read and changed by hand:
    /// <code>
    /// puzzle Loose Ends
    /// cuts 1
    /// hook 0 0
    /// knot 0 -0.6 0
    /// lamp 0 -1.5 0 ring 0 -1.2 0
    /// spring 0 1 0.1 20
    /// cord 1 2 0.12
    /// </code>
    /// Nodes are numbered in the order they appear, from 0.
    /// </summary>
    public static class RigText
    {
        public static List<Puzzle> Read(string text)
        {
            var puzzles = new List<Puzzle>();
            string name = null;
            int cuts = 0;
            var nodes = new List<Node>();
            var links = new List<Link>();
            var rings = new List<V3>();

            void Finish()
            {
                if (name != null) puzzles.Add(new Puzzle(name, new Rig(nodes.ToArray(), links.ToArray()), rings.ToArray(), cuts));
                nodes.Clear();
                links.Clear();
                rings.Clear();
                cuts = 0;
            }

            int number = 0;
            foreach (var raw in text.Split('\n'))
            {
                number++;
                var line = raw.Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                var w = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                try
                {
                    switch (w[0])
                    {
                        case "puzzle":
                            Finish();
                            name = line.Substring(6).Trim();
                            break;
                        case "cuts":
                            cuts = int.Parse(w[1], CultureInfo.InvariantCulture);
                            break;
                        case "hook":
                            nodes.Add(new Node(NodeKind.Hook, new V3(Number(w[1]), 0, Number(w[2])), 0));
                            break;
                        case "knot":
                            nodes.Add(new Node(NodeKind.Knot, new V3(Number(w[1]), Number(w[2]), Number(w[3])), Rig.KnotMass));
                            break;
                        case "lamp":
                            nodes.Add(new Node(NodeKind.Lamp, new V3(Number(w[1]), Number(w[2]), Number(w[3])), Rig.LampMass));
                            if (w[4] != "ring") throw new FormatException("a lamp line ends with its ring");
                            rings.Add(new V3(Number(w[5]), Number(w[6]), Number(w[7])));
                            break;
                        case "spring":
                            links.Add(new Link(LinkKind.Spring, int.Parse(w[1]), int.Parse(w[2]), Number(w[3]), Number(w[4])));
                            break;
                        case "cord":
                            links.Add(new Link(LinkKind.Cord, int.Parse(w[1]), int.Parse(w[2]), Number(w[3]), Rig.CordStiffness));
                            break;
                        default:
                            throw new FormatException($"unknown word '{w[0]}'");
                    }
                }
                catch (Exception e) when (e is FormatException || e is IndexOutOfRangeException || e is OverflowException)
                {
                    throw new FormatException($"Line {number}: {e.Message}", e);
                }
            }
            Finish();
            return puzzles;
        }

        public static string Write(IEnumerable<Puzzle> puzzles)
        {
            var s = new StringBuilder();
            foreach (var p in puzzles)
            {
                if (s.Length > 0) s.Append('\n');
                s.Append("puzzle ").Append(p.Name).Append('\n').Append("cuts ").Append(p.Cuts).Append('\n');
                int lamp = 0;
                foreach (var n in p.Rig.Nodes)
                {
                    if (n.Kind == NodeKind.Hook) s.Append("hook ").Append(Text(n.Place.X)).Append(' ').Append(Text(n.Place.Z));
                    else
                    {
                        s.Append(n.Kind == NodeKind.Lamp ? "lamp " : "knot ");
                        s.Append(Text(n.Place.X)).Append(' ').Append(Text(n.Place.Y)).Append(' ').Append(Text(n.Place.Z));
                        if (n.Kind == NodeKind.Lamp) s.Append(" ring ").Append(Text(p.Rings[lamp].X)).Append(' ').Append(Text(p.Rings[lamp].Y)).Append(' ').Append(Text(p.Rings[lamp++].Z));
                    }
                    s.Append('\n');
                }
                foreach (var l in p.Rig.Links)
                {
                    s.Append(l.Kind == LinkKind.Cord ? "cord " : "spring ").Append(l.A).Append(' ').Append(l.B).Append(' ').Append(Text(l.Length));
                    if (l.Kind == LinkKind.Spring) s.Append(' ').Append(Text(l.Stiffness));
                    s.Append('\n');
                }
            }
            return s.ToString();
        }

        static double Number(string s) => double.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture);
        static string Text(double v) => Math.Round(v, 4).ToString("0.####", CultureInfo.InvariantCulture);
    }
}
