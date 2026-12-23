using HighStrung.Core;
using UnityEngine;

namespace HighStrung.App
{
    /// <summary>One cord or spring as the player sees it: tight or sagging, shivering after a pluck, in two pieces after a cut.</summary>
    public sealed class LinkView
    {
        const float Beat = 7.5f, PluckSize = 0.017f, StubLength = 0.055f;
        static readonly int P0 = Shader.PropertyToID("_P0"), P1 = Shader.PropertyToID("_P1"), P2 = Shader.PropertyToID("_P2"), P3 = Shader.PropertyToID("_P3");
        static readonly int ShiverId = Shader.PropertyToID("_Shiver"), LitId = Shader.PropertyToID("_Lit"), BraidId = Shader.PropertyToID("_Braid"), TurnsId = Shader.PropertyToID("_Turns");

        public readonly int Index;
        public readonly Link Link;
        readonly float side;
        readonly GameObject whole;
        readonly Material material;
        readonly Half[] halves = new Half[2];
        readonly Vector3[] curve = new Vector3[4];
        float shiver, shiverTime, highlight;
        Vector3 across = Vector3.right;

        public bool IsCut { get; private set; }

        /// <summary>From 0 to 1: the pointer is on this link.</summary>
        public float Highlight { get; set; }

        /// <summary>A second light, used by hints and by the first explanation.</summary>
        public Color Mark { get; set; }

        /// <summary>One loose end: a chain of three pieces that falls, swings and curls up to a stub.</summary>
        sealed class Half
        {
            public readonly GameObject Body;
            public readonly Material Material;
            public readonly Vector3[] Now = new Vector3[4], Last = new Vector3[4];
            public float Full, Rest, Age;

            public Half(Transform parent, Mesh mesh, Material material)
            {
                Material = material;
                Body = Shapes.Put(parent, "Loose end", mesh, material, mesh == Shapes.Cord);
                Body.SetActive(false);
            }
        }

        public LinkView(Transform parent, int index, Link link, int lane)
        {
            Index = index;
            Link = link;
            side = lane != 0 ? Mathf.Sign(lane) : index % 2 == 0 ? 1 : -1;
            bool cord = link.Kind == LinkKind.Cord;
            var mesh = cord ? Shapes.Cord : Shapes.Coil;
            material = cord ? Look.Cord() : Look.Spring();
            // From the lamp below, a spring is seen end on and would only draw a disc on the ceiling: cords alone cast shadows.
            whole = Shapes.Put(parent, $"{link.Kind} {index}", mesh, material, cord);
            for (int i = 0; i < 2; i++)
            {
                halves[i] = new Half(parent, mesh, cord ? Look.Cord() : Look.Spring());
                if (!cord) halves[i].Material.SetFloat(TurnsId, 13);
            }
        }

        /// <summary>A place on the link, 0 at its first end and 1 at its second.</summary>
        public Vector3 At(float t)
        {
            float s = 1 - t;
            return curve[0] * (s * s * s) + curve[1] * (3 * s * s * t) + curve[2] * (3 * s * t * t) + curve[3] * (t * t * t);
        }

        public Vector3 Along(float t) => (At(Mathf.Min(1, t + 0.05f)) - At(Mathf.Max(0, t - 0.05f))).normalized;

        public void Pluck(float strength = 1)
        {
            shiver = strength;
            shiverTime = 0;
        }

        public void Cut(float place)
        {
            if (IsCut) return;
            IsCut = true;
            float length = Mathf.Max((float)Link.Length, Vector3.Distance(curve[0], curve[3]));
            for (int h = 0; h < 2; h++)
            {
                var half = halves[h];
                half.Full = length * (h == 0 ? place : 1 - place);
                half.Rest = Link.Kind == LinkKind.Spring ? Mathf.Max(0.05f, (float)Link.Length * 0.5f) : half.Full;
                half.Age = 0;
                for (int i = 0; i < 4; i++)
                {
                    float t = h == 0 ? place * i / 3f : 1 - (1 - place) * i / 3f;
                    half.Now[i] = At(t);
                    // A tight cord springs back when it parts.
                    half.Last[i] = half.Now[i] - (half.Now[0] - half.Now[i]).normalized * (0.004f * i);
                }
                half.Body.SetActive(true);
            }
            whole.SetActive(false);
        }

        public void Tie()
        {
            IsCut = false;
            whole.SetActive(true);
            foreach (var h in halves) h.Body.SetActive(false);
            Pluck(0.6f);
        }

        /// <summary>Follows the two nodes. The ends are points in the world; the distance between the nodes says how loose it is.</summary>
        public void Follow(Vector3 a, Vector3 b, float apart, float dt, Vector3 right)
        {
            Shape(a, b, (float)Link.Length / Mathf.Max(apart, 1e-4f) - 1, right);
            highlight = Mathf.MoveTowards(highlight, Highlight, dt * 7);
            var lit = (Link.Kind == LinkKind.Cord ? new Color(0.95f, 0.22f, 0.10f) : new Color(0.75f, 0.52f, 0.22f)) * (highlight * 0.55f) + Mark;
            if (IsCut)
            {
                for (int h = 0; h < 2; h++) Fall(halves[h], h == 0 ? a : b, dt);
                return;
            }
            shiverTime += dt;
            float swing = shiver * PluckSize * Mathf.Exp(-shiverTime * 2.6f) * Mathf.Cos(shiverTime * Beat * 2 * Mathf.PI);
            for (int i = 0; i < 4; i++) material.SetVector(i == 0 ? P0 : i == 1 ? P1 : i == 2 ? P2 : P3, curve[i]);
            material.SetVector(ShiverId, new Vector4(across.x * swing, across.y * swing, across.z * swing, 1));
            material.SetColor(LitId, lit);
            if (Link.Kind == LinkKind.Cord) material.SetFloat(BraidId, (float)Link.Length * 105);
        }

        void Shape(Vector3 a, Vector3 b, float extra, Vector3 right)
        {
            var chord = b - a;
            float far = Mathf.Max(chord.magnitude, 1e-4f);
            var u = chord / far;
            across = Vector3.ProjectOnPlane(right, u);
            across = across.sqrMagnitude > 1e-4f ? across.normalized : Vector3.up;
            if (extra <= 0.0004f)
            {
                curve[0] = a;
                curve[1] = a + chord / 3;
                curve[2] = a + chord * (2 / 3f);
                curve[3] = b;
                return;
            }
            // Even a cord that is only just loose must look loose, because straight means tight.
            extra += 0.014f * Mathf.Clamp01(extra / 0.003f);
            // A parabola as long as the link: it hangs down where it can, and bows to the side where it runs straight down.
            float sag = far * Mathf.Sqrt(0.375f * Mathf.Min(extra, 3));
            var down = Vector3.ProjectOnPlane(Vector3.down, u);
            var way = (down + across * (side * 0.45f)).normalized;
            var handle = (a + b) / 2 + way * (2 * sag);
            curve[0] = a;
            curve[1] = Vector3.Lerp(a, handle, 2 / 3f);
            curve[2] = Vector3.Lerp(b, handle, 2 / 3f);
            curve[3] = b;
        }

        void Fall(Half h, Vector3 held, float dt)
        {
            h.Age += dt;
            float length = Mathf.Lerp(h.Full, h.Rest, Mathf.Clamp01(h.Age / 0.12f));
            length = Mathf.Lerp(length, Mathf.Min(length, StubLength), Mathf.SmoothStep(0, 1, (h.Age - 0.9f) / 0.7f));
            float piece = length / 3, step = Mathf.Min(dt, 1 / 30f);
            h.Now[0] = held;
            for (int i = 1; i < 4; i++)
            {
                var speed = (h.Now[i] - h.Last[i]) * Mathf.Exp(-step * 1.8f);
                h.Last[i] = h.Now[i];
                h.Now[i] += speed + Vector3.down * (9.81f * step * step);
            }
            for (int pass = 0; pass < 8; pass++)
                for (int i = 1; i < 4; i++)
                {
                    var d = h.Now[i] - h.Now[i - 1];
                    float m = d.magnitude;
                    if (m < 1e-5f) continue;
                    var fix = d * ((m - piece) / m);
                    if (i == 1) h.Now[1] -= fix;
                    else
                    {
                        h.Now[i] -= fix * 0.5f;
                        h.Now[i - 1] += fix * 0.5f;
                    }
                }
            for (int i = 0; i < 4; i++) h.Material.SetVector(i == 0 ? P0 : i == 1 ? P1 : i == 2 ? P2 : P3, h.Now[i]);
            if (Link.Kind == LinkKind.Cord) h.Material.SetFloat(BraidId, length * 105);
        }
    }
}
