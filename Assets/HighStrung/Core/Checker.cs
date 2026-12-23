using System;
using System.Collections.Generic;

namespace HighStrung.Core
{
    /// <summary>What the checker knows about a puzzle after trying everything a player could do.</summary>
    public sealed class Report
    {
        /// <summary>Fewest cuts that solve it, or 0 when it cannot be solved.</summary>
        public int Fewest { get; internal set; }

        /// <summary>Sets of links that solve it with the fewest cuts.</summary>
        public readonly List<uint> Solutions = new List<uint>();

        /// <summary>One order of cuts that works, link by link.</summary>
        public readonly List<int> Order = new List<int>();

        /// <summary>First cuts that end with a lamp on the floor.</summary>
        public int FatalFirstCuts { get; internal set; }

        /// <summary>First cuts that leave the lamps lower than before, taken together.</summary>
        public int LoweringFirstCuts { get; internal set; }

        /// <summary>Orders of the first solution that work, and all its orders.</summary>
        public int GoodOrders { get; internal set; }

        public int AllOrders { get; internal set; }

        /// <summary>Different states looked at.</summary>
        public int States { get; internal set; }

        public bool Solvable => Fewest > 0;
    }

    /// <summary>
    /// Tries every set of cuts a player can afford. Where a rig rests depends only on which links are left, so each set is solved
    /// once. The order still matters: a set only counts if the lamps stay off the floor after every cut on the way there.
    /// </summary>
    public static class Checker
    {
        public static Report Check(Puzzle puzzle)
        {
            var rig = puzzle.Rig;
            var report = new Report();
            uint whole = rig.Whole;
            var start = Statics.Solve(rig, whole);
            var rests = new Dictionary<uint, Rest> { [whole] = start };
            var layer = new Dictionary<uint, int[]> { [whole] = new int[0] };
            double before = Height(rig, start);
            if (puzzle.Judge(start) != Verdict.Open) return report;

            for (int cut = 1; cut <= puzzle.Cuts && !report.Solvable; cut++)
            {
                var next = new Dictionary<uint, int[]>();
                foreach (var state in layer)
                {
                    for (int k = 0; k < rig.Links.Count; k++)
                    {
                        if (!Rig.Has(state.Key, k)) continue;
                        uint left = Rig.Cut(state.Key, k);
                        if (next.ContainsKey(left)) continue;
                        if (!rests.TryGetValue(left, out var rest))
                            rests[left] = rest = Statics.Solve(rig, left, rests[state.Key].Places);
                        var verdict = puzzle.Judge(rest);
                        if (cut == 1)
                        {
                            if (verdict == Verdict.Broken) report.FatalFirstCuts++;
                            else if (Height(rig, rest) < before - 0.01) report.LoweringFirstCuts++;
                        }
                        if (verdict == Verdict.Broken) continue;
                        var path = new int[state.Value.Length + 1];
                        state.Value.CopyTo(path, 0);
                        path[path.Length - 1] = k;
                        next[left] = path;
                        if (verdict != Verdict.Solved) continue;
                        report.Fewest = cut;
                        report.Solutions.Add(whole & ~left);
                        if (report.Order.Count == 0) report.Order.AddRange(path);
                    }
                }
                layer = next;
            }
            report.States = rests.Count;
            if (report.Solvable) CountOrders(puzzle, rests, report);
            return report;
        }

        static void CountOrders(Puzzle puzzle, Dictionary<uint, Rest> rests, Report report)
        {
            void Walk(uint kept, List<int> left)
            {
                if (left.Count == 0)
                {
                    report.GoodOrders++;
                    return;
                }
                for (int i = 0; i < left.Count; i++)
                {
                    uint after = Rig.Cut(kept, left[i]);
                    if (!rests.TryGetValue(after, out var rest)) rests[after] = rest = Statics.Solve(puzzle.Rig, after);
                    if (puzzle.Judge(rest) == Verdict.Broken) continue;
                    var others = new List<int>(left);
                    others.RemoveAt(i);
                    Walk(after, others);
                }
            }

            Walk(puzzle.Rig.Whole, new List<int>(report.Order));
            report.AllOrders = 1;
            for (int i = 2; i <= report.Order.Count; i++) report.AllOrders *= i;
        }

        static double Height(Rig rig, Rest rest)
        {
            double sum = 0;
            foreach (int lamp in rig.Lamps) sum += rest.Places[lamp].Y;
            return sum;
        }
    }
}
