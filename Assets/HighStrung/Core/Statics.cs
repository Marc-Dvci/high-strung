using System;

namespace HighStrung.Core
{
    /// <summary>Where everything comes to rest.</summary>
    public sealed class Rest
    {
        public readonly V3[] Places;
        public readonly double[] Pulls;
        public readonly bool[] Hung;

        /// <summary>Largest unbalanced force left on any node, in newtons.</summary>
        public readonly double Residual;

        internal Rest(V3[] places, double[] pulls, bool[] hung, double residual)
        {
            Places = places;
            Pulls = pulls;
            Hung = hung;
            Residual = residual;
        }
    }

    /// <summary>
    /// Finds the resting position of a rig. Every link only pulls, so the energy (stretch plus height) is a convex function of
    /// the positions: it has one lowest value, and any downhill path reaches it. That is why a level can be checked for good.
    /// </summary>
    public static class Statics
    {
        const int MostSteps = 400;
        const double Balanced = 1e-7;

        public static Rest Solve(Rig rig, uint kept, V3[] from = null)
        {
            int count = rig.Nodes.Count;
            var hung = rig.Hung(kept);
            var x = new V3[count];
            var slot = new int[count];
            int free = 0;
            for (int i = 0; i < count; i++)
            {
                var node = rig.Nodes[i];
                x[i] = node.Kind == NodeKind.Hook || from == null ? node.Place : from[i];
                slot[i] = node.Kind != NodeKind.Hook && hung[i] ? free++ : -1;
            }

            int n = 3 * free;
            var g = new double[n];
            var h = new double[n * n];
            var lower = new double[n * n];
            var step = new double[n];
            var trial = new V3[count];
            double energy = Energy(rig, kept, slot, x), damping = 1.0, residual = double.MaxValue;
            for (int it = 0; it < MostSteps && n > 0; it++)
            {
                Slope(rig, kept, slot, x, g, h);
                residual = 0;
                foreach (var v in g) residual = Math.Max(residual, Math.Abs(v));
                if (residual < Balanced) break;
                bool moved = false;
                for (int tries = 0; tries < 40; tries++)
                {
                    if (SolveDamped(h, g, damping, lower, step))
                    {
                        double longest = 0;
                        foreach (var v in step) longest = Math.Max(longest, Math.Abs(v));
                        double scale = longest > 0.5 ? 0.5 / longest : 1;
                        for (int i = 0; i < count; i++)
                            trial[i] = slot[i] < 0 ? x[i] : x[i] - new V3(step[3 * slot[i]], step[3 * slot[i] + 1], step[3 * slot[i] + 2]) * scale;
                        double e = Energy(rig, kept, slot, trial);
                        if (e <= energy)
                        {
                            moved = energy - e > 0 || longest > 1e-15;
                            energy = e;
                            Array.Copy(trial, x, count);
                            damping = Math.Max(damping * 0.2, 1e-9);
                            break;
                        }
                    }
                    damping = Math.Max(damping * 4, 1e-9);
                }
                if (!moved) break;
            }
            if (n == 0) residual = 0;

            var pulls = new double[rig.Links.Count];
            for (int k = 0; k < pulls.Length; k++)
            {
                var l = rig.Links[k];
                if (Rig.Has(kept, k) && hung[l.A]) pulls[k] = Pull(l, (x[l.B] - x[l.A]).Length);
            }
            return new Rest(x, pulls, hung, residual);
        }

        /// <summary>Pull of a link in newtons when its ends are this far apart.</summary>
        public static double Pull(Link link, double distance) => link.Stiffness * Math.Max(0, distance - link.Length);

        static double Energy(Rig rig, uint kept, int[] slot, V3[] x)
        {
            double e = 0;
            for (int i = 0; i < slot.Length; i++)
                if (slot[i] >= 0) e += rig.Nodes[i].Mass * Rig.Gravity * x[i].Y;
            for (int k = 0; k < rig.Links.Count; k++)
            {
                if (!Rig.Has(kept, k)) continue;
                var l = rig.Links[k];
                if (slot[l.A] < 0 && slot[l.B] < 0) continue;
                double s = Math.Max(0, (x[l.B] - x[l.A]).Length - l.Length);
                e += 0.5 * l.Stiffness * s * s;
            }
            return e;
        }

        static void Slope(Rig rig, uint kept, int[] slot, V3[] x, double[] g, double[] h)
        {
            int n = g.Length;
            Array.Clear(g, 0, n);
            Array.Clear(h, 0, h.Length);
            for (int i = 0; i < slot.Length; i++)
                if (slot[i] >= 0) g[3 * slot[i] + 1] += rig.Nodes[i].Mass * Rig.Gravity;
            for (int k = 0; k < rig.Links.Count; k++)
            {
                if (!Rig.Has(kept, k)) continue;
                var l = rig.Links[k];
                int a = slot[l.A], b = slot[l.B];
                if (a < 0 && b < 0) continue;
                var d = x[l.B] - x[l.A];
                double length = d.Length;
                if (length <= l.Length || length < 1e-9) continue;
                var u = d * (1 / length);
                double pull = l.Stiffness * (length - l.Length), across = pull / length, along = l.Stiffness - across;
                for (int r = 0; r < 3; r++)
                {
                    double ur = Axis(u, r);
                    if (a >= 0) g[3 * a + r] -= pull * ur;
                    if (b >= 0) g[3 * b + r] += pull * ur;
                    for (int c = 0; c < 3; c++)
                    {
                        double v = along * ur * Axis(u, c) + (r == c ? across : 0);
                        if (a >= 0) h[(3 * a + r) * n + 3 * a + c] += v;
                        if (b >= 0) h[(3 * b + r) * n + 3 * b + c] += v;
                        if (a < 0 || b < 0) continue;
                        h[(3 * a + r) * n + 3 * b + c] -= v;
                        h[(3 * b + r) * n + 3 * a + c] -= v;
                    }
                }
            }
        }

        static double Axis(V3 v, int i) => i == 0 ? v.X : i == 1 ? v.Y : v.Z;

        /// <summary>Solves (h + damping) step = g by Cholesky, row by row. False when the matrix is not positive definite.</summary>
        static bool SolveDamped(double[] h, double[] g, double damping, double[] c, double[] step)
        {
            int n = g.Length;
            for (int i = 0; i < n; i++)
            {
                int row = i * n;
                for (int j = 0; j < i; j++)
                {
                    int other = j * n;
                    double s = h[row + j];
                    for (int k = 0; k < j; k++) s -= c[row + k] * c[other + k];
                    c[row + j] = s / c[other + j];
                }
                double d = h[row + i] + damping;
                for (int k = 0; k < i; k++) d -= c[row + k] * c[row + k];
                if (d <= 0) return false;
                c[row + i] = Math.Sqrt(d);
            }
            for (int i = 0; i < n; i++)
            {
                double s = g[i];
                for (int k = 0; k < i; k++) s -= c[i * n + k] * step[k];
                step[i] = s / c[i * n + i];
            }
            for (int i = n - 1; i >= 0; i--)
            {
                double s = step[i];
                for (int k = i + 1; k < n; k++) s -= c[k * n + i] * step[k];
                step[i] = s / c[i * n + i];
            }
            return true;
        }
    }
}
