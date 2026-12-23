using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using HighStrung.Core;

namespace HighStrung.Forge
{
    /// <summary>
    /// dotnet run -c Release -- find [name] [seconds] [seed] [folder]   looks for puzzles of one kind
    /// dotnet run -c Release -- bind [folder] [output]                    makes levels.txt and nights.txt from what was found
    /// dotnet run -c Release -- check [file]                             lists every puzzle of a file with what the checker says
    /// </summary>
    static class Program
    {
        static readonly Order[] Orders =
        {
            new Order { Name = "easy", Cuts = 1, Lamps = 1, LeastLinks = 6, MostLinks = 8, LeastRise = 0.16, Plans = new[] { new[] { 2 }, new[] { 1, 2 }, new[] { 2, 1 } } },
            new Order { Name = "one", Cuts = 1, Lamps = 1, LeastLinks = 5, MostLinks = 10, LeastRise = 0.09, Plans = new[] { new[] { 2 }, new[] { 2, 2 }, new[] { 3 }, new[] { 2, 1 }, new[] { 1, 2 } } },
            new Order { Name = "wild", Cuts = 1, Lamps = 1, LeastLinks = 5, MostLinks = 9, LeastRise = 0.12 },
            new Order { Name = "two", Cuts = 2, Lamps = 1, LeastLinks = 8, MostLinks = 14, LeastRise = 0.11, Plans = new[] { new[] { 2, 2 }, new[] { 2, 2, 2 }, new[] { 3, 2 }, new[] { 2, 3 }, new[] { 4 }, new[] { 2, 1, 2 } } },
            new Order { Name = "pair", Cuts = 2, Lamps = 2, LeastLinks = 8, MostLinks = 14, LeastRise = 0.09 },
            new Order { Name = "pair3", Cuts = 3, Lamps = 2, LeastLinks = 9, MostLinks = 15, LeastRise = 0.09 },
            new Order { Name = "trio", Cuts = 3, Lamps = 3, LeastLinks = 11, MostLinks = 17, LeastRise = 0.08 },
        };

        static int Main(string[] args)
        {
            if (args.Length >= 2 && args[0] == "find") return Find(args);
            if (args.Length == 2 && args[0] == "check") return Check(args[1]);
            if (args.Length == 3 && args[0] == "bind") return Binder.Bind(args[1], args[2]);
            Console.Error.WriteLine("find <easy|one|wild|two|pair|pair3|trio> [seconds] [seed] [folder]   or   check <file>");
            return 2;
        }

        static int Find(string[] args)
        {
            var order = Orders.First(o => o.Name == args[1]);
            double seconds = args.Length > 2 ? double.Parse(args[2]) : 30;
            int seed = args.Length > 3 ? int.Parse(args[3]) : 1;
            string folder = args.Length > 4 ? args[4] : ".";
            var maker = new Maker(seed);
            var best = new Dictionary<string, Found>();
            var clock = Stopwatch.StartNew();
            int tried = 0, good = 0;
            while (clock.Elapsed.TotalSeconds < seconds)
            {
                tried++;
                var f = maker.Try(order);
                if (f == null) continue;
                good++;
                if (!best.TryGetValue(f.Shape, out var old) || f.Score > old.Score) best[f.Shape] = f;
            }
            var top = best.Values.OrderByDescending(f => f.Score).Take(160).ToList();
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, $"{order.Name}-{seed}.rig"), RigText.Write(top.Select((f, i) => new Puzzle($"{order.Name} {seed}-{i + 1}", f.Puzzle.Rig, f.Puzzle.Rings, f.Puzzle.Cuts))));
            Console.WriteLine($"{order.Name}: {tried} rigs built, {good} good puzzles, {best.Count} different shapes; best {string.Join("  ", top.Take(4).Select(f => $"[{f.Puzzle.Rig.Links.Count} links, +{100 * f.Rise / order.Lamps:0} cm a lamp, {f.Report.FatalFirstCuts} fatal, {f.Report.LoweringFirstCuts} lower, {f.Traps} traps, {f.Odd} odd, score {f.Score:0.00}]"))}");
            return 0;
        }

        static int Check(string file)
        {
            int bad = 0;
            foreach (var p in RigText.Read(File.ReadAllText(file)))
            {
                var r = Checker.Check(p);
                bool ok = r.Fewest == p.Cuts && r.Solutions.Count == 1;
                if (!ok) bad++;
                Console.WriteLine($"{(ok ? "ok " : "BAD")} {p.Name,-22} lamps {p.Rig.Lamps.Count} links {p.Rig.Links.Count,2} cuts {p.Cuts} (fewest {r.Fewest}, {r.Solutions.Count} solution) cut {string.Join(",", r.Order)}; first cuts: {r.FatalFirstCuts} fatal, {r.LoweringFirstCuts} lower; {r.States} states");
            }
            return bad == 0 ? 0 : 1;
        }
    }
}
