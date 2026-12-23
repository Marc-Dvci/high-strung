using System;

namespace HighStrung.Core
{
    /// <summary>
    /// The same rig, moving. Forces are the ones <see cref="Statics"/> balances, plus a little friction, so the lamp always
    /// settles where the level checker said it would. The step is fixed: the same cut gives the same bounce every time.
    /// </summary>
    public sealed class Motion
    {
        public const double Step = 1.0 / 2400;
        const double Air = 1.5;
        const double CordFriction = 4;
        const double SpringFriction = 0.35;

        readonly Rig rig;
        readonly V3[] force;
        double owed;

        public readonly V3[] Places;
        public readonly V3[] Speeds;
        public uint Kept { get; private set; }

        /// <summary>Height of the floor, measured down from the ceiling. Things that come loose stop there.</summary>
        public readonly double Floor;

        public Motion(Rig rig, double floor, uint kept, V3[] places = null)
        {
            this.rig = rig;
            Floor = floor;
            Kept = kept;
            Places = (V3[])(places ?? Statics.Solve(rig, kept).Places).Clone();
            Speeds = new V3[Places.Length];
            force = new V3[Places.Length];
        }

        public void Cut(int link) => Kept = Rig.Cut(Kept, link);

        /// <summary>Ties a cut link again and puts everything back where it rested before.</summary>
        public void Restore(uint kept, V3[] places)
        {
            Kept = kept;
            Array.Copy(places, Places, Places.Length);
            Array.Clear(Speeds, 0, Speeds.Length);
        }

        /// <summary>A small knock, for a plucked link: both its ends jump sideways.</summary>
        public void Knock(int link, V3 push)
        {
            var l = rig.Links[link];
            if (rig.Nodes[l.A].Kind == NodeKind.Knot) Speeds[l.A] += push;
            if (rig.Nodes[l.B].Kind == NodeKind.Knot) Speeds[l.B] += push;
        }

        public void Advance(double seconds)
        {
            owed = Math.Min(owed + seconds, 0.25);
            while (owed >= Step)
            {
                Tick();
                owed -= Step;
            }
        }

        public double Pull(int link)
        {
            var l = rig.Links[link];
            return Rig.Has(Kept, link) ? Statics.Pull(l, (Places[l.B] - Places[l.A]).Length) : 0;
        }

        /// <summary>Speed of the fastest lamp in metres per second.</summary>
        public double LampSpeed
        {
            get
            {
                double most = 0;
                foreach (int i in rig.Lamps) most = Math.Max(most, Speeds[i].Length);
                return most;
            }
        }

        /// <summary>How fast the quickest lamp goes up or down, in metres per second. Swinging sideways does not count.</summary>
        public double LampClimb
        {
            get
            {
                double most = 0;
                foreach (int i in rig.Lamps) most = Math.Max(most, Math.Abs(Speeds[i].Y));
                return most;
            }
        }

        void Tick()
        {
            for (int i = 0; i < force.Length; i++)
                force[i] = new V3(0, -Rig.Gravity * rig.Nodes[i].Mass, 0) - Speeds[i] * (Air * rig.Nodes[i].Mass);
            for (int k = 0; k < rig.Links.Count; k++)
            {
                if (!Rig.Has(Kept, k)) continue;
                var l = rig.Links[k];
                var d = Places[l.B] - Places[l.A];
                double length = d.Length;
                if (length <= l.Length || length < 1e-9) continue;
                var u = d * (1 / length);
                double friction = l.Kind == LinkKind.Cord ? CordFriction : SpringFriction;
                double pull = Math.Max(0, l.Stiffness * (length - l.Length) + friction * V3.Dot(Speeds[l.B] - Speeds[l.A], u));
                force[l.A] += u * pull;
                force[l.B] -= u * pull;
            }
            for (int i = 0; i < force.Length; i++)
            {
                if (rig.Nodes[i].Kind == NodeKind.Hook) continue;
                Speeds[i] += force[i] * (Step / rig.Nodes[i].Mass);
                Places[i] += Speeds[i] * Step;
                if (Places[i].Y >= Floor) continue;
                Places[i] = new V3(Places[i].X, Floor, Places[i].Z);
                Speeds[i] = new V3(Speeds[i].X * 0.9, 0, Speeds[i].Z * 0.9);
            }
        }
    }
}
