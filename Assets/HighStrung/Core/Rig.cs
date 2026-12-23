using System;
using System.Collections.Generic;

namespace HighStrung.Core
{
    public enum NodeKind
    {
        /// <summary>Screwed into the ceiling. Never moves.</summary>
        Hook,

        /// <summary>A small brass ring where links meet.</summary>
        Knot,

        /// <summary>A lamp. The thing that has to go up.</summary>
        Lamp,
    }

    public enum LinkKind
    {
        /// <summary>Goes tight at its length and barely stretches past it.</summary>
        Cord,

        /// <summary>Stretches in proportion to its pull. A close-wound coil: it pulls and never pushes.</summary>
        Spring,
    }

    public readonly struct Node
    {
        public readonly NodeKind Kind;
        public readonly V3 Place;
        public readonly double Mass;

        public Node(NodeKind kind, V3 place, double mass)
        {
            Kind = kind;
            Place = place;
            Mass = mass;
        }
    }

    public readonly struct Link
    {
        public readonly LinkKind Kind;
        public readonly int A, B;

        /// <summary>Length in metres at which it starts to pull.</summary>
        public readonly double Length;

        /// <summary>Newtons of pull per metre of stretch.</summary>
        public readonly double Stiffness;

        public Link(LinkKind kind, int a, int b, double length, double stiffness)
        {
            Kind = kind;
            A = a;
            B = b;
            Length = length;
            Stiffness = stiffness;
        }
    }

    /// <summary>
    /// Lamps hung from a ceiling by cords and springs. Heights are measured down from the ceiling, so a lamp hanging 1.5 m
    /// under it has y = -1.5 and the same rig fits a room of any height. Links are numbered; a set of links is a bit mask.
    /// </summary>
    public sealed class Rig
    {
        public const double Gravity = 9.81;
        public const double CordStiffness = 20000;
        public const double LampMass = 1.0;
        public const double KnotMass = 0.02;
        public const int MostLinks = 24;

        public readonly IReadOnlyList<Node> Nodes;
        public readonly IReadOnlyList<Link> Links;
        public readonly IReadOnlyList<int> Lamps;

        public Rig(IReadOnlyList<Node> nodes, IReadOnlyList<Link> links)
        {
            if (links.Count > MostLinks) throw new ArgumentException($"A rig has at most {MostLinks} links.");
            var lamps = new List<int>();
            for (int i = 0; i < nodes.Count; i++)
                if (nodes[i].Kind == NodeKind.Lamp) lamps.Add(i);
            if (lamps.Count == 0) throw new ArgumentException("A rig needs a lamp.");
            foreach (var l in links)
            {
                if (l.A < 0 || l.B < 0 || l.A >= nodes.Count || l.B >= nodes.Count || l.A == l.B)
                    throw new ArgumentException($"A link joins two different nodes; this one joins {l.A} and {l.B}.");
                if (!(l.Length > 0) || !(l.Stiffness > 0)) throw new ArgumentException("A link needs a length and a stiffness.");
            }
            Nodes = nodes;
            Links = links;
            Lamps = lamps;
        }

        /// <summary>The mask with every link still in place.</summary>
        public uint Whole => Links.Count == 32 ? uint.MaxValue : (1u << Links.Count) - 1;

        public static bool Has(uint kept, int link) => (kept & (1u << link)) != 0;
        public static uint Cut(uint kept, int link) => kept & ~(1u << link);

        /// <summary>Which nodes are still tied, through any chain of kept links, to the ceiling.</summary>
        public bool[] Hung(uint kept)
        {
            var hung = new bool[Nodes.Count];
            for (int i = 0; i < hung.Length; i++) hung[i] = Nodes[i].Kind == NodeKind.Hook;
            for (bool grew = true; grew;)
            {
                grew = false;
                for (int k = 0; k < Links.Count; k++)
                {
                    if (!Has(kept, k)) continue;
                    var l = Links[k];
                    if (hung[l.A] == hung[l.B]) continue;
                    hung[l.A] = hung[l.B] = true;
                    grew = true;
                }
            }
            return hung;
        }
    }
}
