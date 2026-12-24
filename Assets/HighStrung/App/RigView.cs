using System;
using System.Collections.Generic;
using HighStrung.Core;
using UnityEngine;
using Motion = HighStrung.Core.Motion;

namespace HighStrung.App
{
    /// <summary>A puzzle hanging in the room: it moves by the same physics the level checker used, and it can be plucked and cut.</summary>
    public sealed class RigView : MonoBehaviour
    {
        /// <summary>Height of the hooks above the floor. With this a lamp touches the floor exactly where the checker calls it broken.</summary>
        public const float HookHeight = 2.47f;
        const float KnotSize = 0.0105f;

        Motion motion;
        LinkView[] links;
        LampView[] lamps;
        RingView[] rings;
        Transform[] nodes;
        double[] pulls;
        int[] lanes;
        bool[] barred;
        Transform[] rods;
        RoomScan room;
        float arrive, still;
        bool leaving, lit;
        readonly Stack<Step> done = new Stack<Step>();

        readonly struct Step
        {
            public readonly int Link;
            public readonly uint Kept;
            public readonly V3[] Places;
            public readonly double Pull;

            public Step(int link, uint kept, V3[] places, double pull)
            {
                Pull = pull;
                Link = link;
                Kept = kept;
                Places = places;
            }
        }

        public Puzzle Puzzle { get; private set; }
        public IReadOnlyList<LinkView> Links => links;
        public IReadOnlyList<LampView> Lamps => lamps;
        public uint Kept => motion.Kept;
        public int CutsLeft => Puzzle.Cuts - done.Count;
        public int CutsMade => done.Count;
        public bool Ready => arrive >= 1 && !leaving && !Away;

        /// <summary>Pulled up out of the way, to come back as it was.</summary>
        public bool Away { get; set; }

        public bool Hidden => Away && arrive <= 0;

        /// <summary>Waits a moment before coming down, while another rig goes up.</summary>
        public void WaitForRoom() => arrive = -0.4f;

        public bool Gone => leaving && arrive <= 0;
        public bool Broken { get; private set; }

        /// <summary>Every lamp has been quiet for a moment.</summary>
        public bool Settled => still > 0.3f;

        public bool Solved { get; private set; }

        /// <summary>How far the lamps have gone up since the start, on average, in metres.</summary>
        public float Rise { get; private set; }

        /// <summary>The last cut changed the height of a lamp.</summary>
        public bool Moved { get; private set; }

        /// <summary>How far the last cut moved the lamps, up or down, on average.</summary>
        public float LastMove { get; private set; }

        /// <summary>The link cut last was carrying something.</summary>
        public bool LastWasTight => done.Count > 0 && Tuning.Rings(done.Peek().Pull);

        double[] startHeights;

        public void Build(Puzzle puzzle, RoomScan around)
        {
            Puzzle = puzzle;
            room = around;
            var rig = puzzle.Rig;
            motion = new Motion(rig, Puzzle.Floor, rig.Whole);
            pulls = new double[rig.Links.Count];
            startHeights = new double[rig.Lamps.Count];
            for (int i = 0; i < startHeights.Length; i++) startHeights[i] = motion.Places[rig.Lamps[i]].Y;

            lanes = Lanes.Of(rig, Statics.Solve(rig, rig.Whole));
            barred = new bool[rig.Nodes.Count];
            links = new LinkView[rig.Links.Count];
            for (int k = 0; k < links.Length; k++)
            {
                links[k] = new LinkView(transform, k, rig.Links[k], lanes[k]);
                pulls[k] = motion.Pull(k);
            }
            lamps = new LampView[rig.Lamps.Count];
            rings = new RingView[rig.Lamps.Count];
            for (int i = 0; i < lamps.Length; i++)
            {
                lamps[i] = new LampView(transform, true) { Target = 0 };
                rings[i] = new RingView(transform);
            }
            var hook = Shapes.Turned("Hook", new[]
            {
                new Vector2(0.0001f, 0.012f), new Vector2(0.022f, 0.011f), new Vector2(0.024f, 0.006f), new Vector2(0.021f, 0.002f), new Vector2(0.008f, 0), new Vector2(0.007f, -0.010f), new Vector2(0.0001f, -0.012f),
            }, 28);
            nodes = new Transform[rig.Nodes.Count];
            rods = new Transform[rig.Nodes.Count];
            for (int n = 0; n < nodes.Length; n++)
            {
                switch (rig.Nodes[n].Kind)
                {
                    case NodeKind.Hook:
                        nodes[n] = Shapes.Put(transform, "Hook", hook, Look.BrassSolid, false).transform;
                        // A rod up to the real ceiling, however high it is.
                        rods[n] = Shapes.Put(nodes[n], "Rod", Shapes.Turned("Rod", new[] { new Vector2(0.0055f, 1), new Vector2(0.0055f, 0) }, 14), Look.IronSolid, false).transform;
                        break;
                    case NodeKind.Knot:
                        nodes[n] = Shapes.Put(transform, "Knot", Shapes.Torus("Knot ring", KnotSize, 0.0026f, 30, 8), Look.BrassSolid, false).transform;
                        nodes[n].localRotation = Quaternion.Euler(90, 0, 0);
                        break;
                }
            }
            for (int n = 0; n < nodes.Length; n++) MakeBar(n);
            Follow(0, null);
        }

        /// <summary>Where links hang side by side, a small brass bar joins them: a bar instead of a ring, or under a hook, or above a lamp.</summary>
        void MakeBar(int n)
        {
            var rig = Puzzle.Rig;
            int least = 0, most = 0;
            for (int k = 0; k < links.Length; k++)
            {
                if (rig.Links[k].A != n && rig.Links[k].B != n) continue;
                least = Mathf.Min(least, lanes[k]);
                most = Mathf.Max(most, lanes[k]);
            }
            if (least == most) return;
            barred[n] = true;
            float lane = (float)Lanes.Width, left = least * lane - 0.009f, right = most * lane + 0.009f;
            if (rig.Nodes[n].Kind == NodeKind.Knot) Destroy(nodes[n].gameObject);
            if (nodes[n] == null || rig.Nodes[n].Kind == NodeKind.Knot)
            {
                nodes[n] = new GameObject("Bar").transform;
                nodes[n].SetParent(transform, false);
            }
            var bar = Shapes.Put(nodes[n], "Bar", Shapes.Turned("Bar", new[] { new Vector2(0.0001f, 1), new Vector2(0.0042f, 1), new Vector2(0.0042f, 0), new Vector2(0.0001f, 0) }, 14), Look.BrassSolid, false).transform;
            bar.localRotation = Quaternion.Euler(0, 0, -90);
            bar.localScale = new Vector3(1, right - left, 1);
            bar.localPosition = new Vector3(left, 0, 0);
            var bead = Shapes.Turned("Bead", new[] { new Vector2(0.0001f, 0.0068f), new Vector2(0.0048f, 0.0048f), new Vector2(0.0068f, 0), new Vector2(0.0048f, -0.0048f), new Vector2(0.0001f, -0.0068f) }, 16);
            foreach (float x in new[] { left, right }) Shapes.Put(nodes[n], "Bead", bead, Look.BrassSolid, false).transform.localPosition = new Vector3(x, 0, 0);
        }

        public void Leave() => leaving = true;

        Vector3 World(V3 p) => transform.TransformPoint(new Vector3((float)p.X, (float)p.Y, (float)p.Z)) + Vector3.up * (1.9f * (1 - Ease(arrive)));

        static float Ease(float t) => 1 - Mathf.Pow(1 - Mathf.Clamp01(t), 3);

        public void Tick(float dt, Transform viewer)
        {
            bool up = leaving || Away;
            arrive = Mathf.MoveTowards(arrive, up ? 0 : 1, dt / (up ? 0.8f : 1.5f));
            if (Away && lit)
            {
                lit = false;
                foreach (var l in lamps) l.Target = 0;
            }
            if (arrive > 0.55f && !lit && !up)
            {
                lit = true;
                foreach (var l in lamps) l.Target = Solved ? 1.25f : 0.7f;
            }
            if (leaving) foreach (var l in lamps) l.Target = 0;
            if (Ready) motion.Advance(dt);
            Listen();
            Follow(dt, viewer);
            if (Ready) Watch(dt);
        }

        void Follow(float dt, Transform viewer)
        {
            var rig = Puzzle.Rig;
            for (int n = 0; n < nodes.Length; n++)
            {
                if (nodes[n] == null) continue;
                nodes[n].position = World(motion.Places[n]);
                if (rods[n] != null) rods[n].localScale = new Vector3(1, Mathf.Max(0.02f, (room.CeilingAbove(nodes[n].position) - nodes[n].position.y) / transform.localScale.y), 1);
            }
            for (int k = 0; k < links.Length; k++)
            {
                var l = rig.Links[k];
                var aside = transform.right * (lanes[k] * (float)Lanes.Width * transform.lossyScale.x);
                Vector3 a = World(motion.Places[l.A]) + aside, b = World(motion.Places[l.B]) + aside;
                var d = (b - a).normalized;
                links[k].Follow(a + d * Clear(l.A), b - d * Clear(l.B), (float)(motion.Places[l.B] - motion.Places[l.A]).Length, dt, transform.right);
            }
            for (int i = 0; i < lamps.Length; i++)
            {
                var at = motion.Places[rig.Lamps[i]];
                lamps[i].Follow(World(at), dt, viewer);
                rings[i].Follow(World(Puzzle.Rings[i]), room, dt);
                rings[i].Filled = Ready && Puzzle.InRing(i, at.Y);
            }
        }

        float Clear(int node) => barred[node] ? 0.003f : Puzzle.Rig.Nodes[node].Kind == NodeKind.Knot ? KnotSize : 0.009f;

        /// <summary>When a loose cord suddenly takes the load it rings by itself.</summary>
        void Listen()
        {
            for (int k = 0; k < links.Length; k++)
            {
                double now = motion.Pull(k), before = pulls[k];
                pulls[k] = now;
                if (!Ready || before > Tuning.Silent * 0.5 || now < 5) continue;
                links[k].Pluck(Mathf.Clamp01((float)now / 30));
                if (Sound.Instance != null) Sound.Instance.Link(links[k].Link.Kind, Math.Min(now, 12), links[k].At(0.5f), Mathf.Clamp((float)now / 60, 0.08f, 0.35f));
            }
        }

        void Watch(float dt)
        {
            var rig = Puzzle.Rig;
            double sum = 0, most = 0, last = 0;
            bool all = true;
            for (int i = 0; i < lamps.Length; i++)
            {
                double y = motion.Places[rig.Lamps[i]].Y;
                sum += y - startHeights[i];
                if (done.Count > 0)
                {
                    double by = y - done.Peek().Places[rig.Lamps[i]].Y;
                    most = Math.Max(most, Math.Abs(by));
                    last += by;
                }
                bool inside = Puzzle.InRing(i, y);
                all &= inside;
                if (!Solved && !Broken) lamps[i].Target = inside ? 1 : 0.7f;
                if (Broken || y > Puzzle.Floor + 0.004) continue;
                Broken = true;
                foreach (var l in lamps) l.Target = l == lamps[i] ? 0 : 0.35f;
                if (Sound.Instance == null) continue;
                Sound.Instance.Thud(lamps[i].Globe, 1);
                Sound.Instance.Glass(lamps[i].Globe);
            }
            if (!Solved) Rise = (float)(sum / lamps.Length);
            LastMove = (float)(last / lamps.Length);
            Moved = most > 0.012;
            still = motion.LampClimb < 0.07 ? still + dt : 0;
            if (Solved || Broken || !all || !Settled || done.Count == 0) return;
            Solved = true;
            // The lamps still swing a little. The height to tell the player is the one they will come to rest at.
            var rest = Statics.Solve(rig, motion.Kept, motion.Places);
            sum = 0;
            for (int i = 0; i < lamps.Length; i++) sum += rest.Places[rig.Lamps[i]].Y - startHeights[i];
            Rise = (float)(sum / lamps.Length);
            foreach (var l in lamps) l.Target = 1.25f;
        }

        public double Pull(int link) => motion.Pull(link);

        /// <summary>The link the ray passes closest to, and the place on it. False when it passes none.</summary>
        public bool Point(Ray ray, int current, out int link, out float place)
        {
            link = -1;
            place = 0.5f;
            float best = 2.6f;
            for (int k = 0; k < links.Length; k++)
            {
                if (links[k].IsCut) continue;
                for (int i = 1; i < 20; i++)
                {
                    float t = i / 20f;
                    float angle = Vector3.Angle(ray.direction, links[k].At(t) - ray.origin) - (k == current ? 0.4f : 0);
                    if (angle >= best) continue;
                    best = angle;
                    link = k;
                    place = t;
                }
            }
            return link >= 0;
        }

        public void Pluck(int link, float place)
        {
            links[link].Pluck();
            var l = Puzzle.Rig.Links[link];
            motion.Knock(link, new V3(link % 2 == 0 ? 0.25 : -0.25, 0, 0));
            if (Sound.Instance != null) Sound.Instance.Link(l.Kind, motion.Pull(link), links[link].At(place));
        }

        public void Cut(int link, float place)
        {
            if (!Ready || Solved || Broken || CutsLeft <= 0 || links[link].IsCut) return;
            done.Push(new Step(link, motion.Kept, Statics.Solve(Puzzle.Rig, motion.Kept, motion.Places).Places, motion.Pull(link)));
            links[link].Cut(Mathf.Clamp(place, 0.12f, 0.88f));
            motion.Cut(link);
            still = 0;
            if (Sound.Instance != null) Sound.Instance.Snip(links[link].At(place));
        }

        public bool Undo()
        {
            if (done.Count == 0) return false;
            var step = done.Pop();
            motion.Restore(step.Kept, step.Places);
            links[step.Link].Tie();
            for (int k = 0; k < pulls.Length; k++) pulls[k] = motion.Pull(k);
            Broken = Solved = false;
            still = 0;
            foreach (var l in lamps) l.Target = 0.7f;
            return true;
        }

        /// <summary>Plays every cord that carries something, from the lowest note to the highest.</summary>
        public void Ring()
        {
            var order = new List<int>();
            for (int k = 0; k < links.Length; k++)
                if (!links[k].IsCut && Tuning.Rings(motion.Pull(k))) order.Add(k);
            order.Sort((a, b) => motion.Pull(a).CompareTo(motion.Pull(b)));
            for (int i = 0; i < order.Count; i++)
            {
                links[order[i]].Pluck(0.8f);
                if (Sound.Instance != null) Sound.Instance.Link(links[order[i]].Link.Kind, motion.Pull(order[i]), links[order[i]].At(0.5f), 0.5f, 0.11f * i);
            }
        }
    }
}
