using UnityEngine;

namespace HighStrung.App
{
    /// <summary>A globe of opal glass under a brass cap, with a real light inside.</summary>
    public sealed class LampView
    {
        public const float Drop = 0.135f; // from the eye it hangs by to the middle of the globe
        const float Radius = 0.085f;
        static readonly int OnId = Shader.PropertyToID("_On"), ColourId = Shader.PropertyToID("_Colour");

        readonly Transform root, tilt, halo;
        readonly Material glass, glow;
        readonly Light light;
        readonly AudioSource hum;
        float on, target = 0.7f, flicker;
        Vector3 last, lean;
        bool started;

        public Vector3 Eye => root.position;
        public Vector3 Globe => light.transform.position;

        public LampView(Transform parent, bool shadows)
        {
            root = new GameObject("Lamp").transform;
            root.SetParent(parent, false);
            tilt = new GameObject("Tilt").transform;
            tilt.SetParent(root, false);
            var cap = Shapes.Turned("Lamp cap", new[]
            {
                new Vector2(0.0001f, -0.012f), new Vector2(0.011f, -0.013f), new Vector2(0.013f, -0.02f), new Vector2(0.013f, -0.036f), new Vector2(0.022f, -0.041f),
                new Vector2(0.034f, -0.046f), new Vector2(0.040f, -0.053f), new Vector2(0.041f, -0.066f), new Vector2(0.036f, -0.068f), new Vector2(0.0001f, -0.068f),
            });
            Shapes.Put(tilt, "Cap", cap, Look.BrassSolid, false);
            var eye = Shapes.Put(tilt, "Eye", Shapes.Torus("Lamp eye", 0.009f, 0.0022f, 28, 8), Look.BrassSolid, false);
            eye.transform.localPosition = new Vector3(0, -0.006f, 0);
            eye.transform.localRotation = Quaternion.Euler(90, 0, 0);

            var globe = new Vector2[25];
            for (int i = 0; i < globe.Length; i++)
            {
                float a = Mathf.Lerp(24, 180, i / (globe.Length - 1f)) * Mathf.Deg2Rad;
                globe[i] = new Vector2(Mathf.Max(0.0001f, Radius * Mathf.Sin(a)), Radius * Mathf.Cos(a) * 0.96f);
            }
            glass = Look.Opal();
            var ball = Shapes.Put(tilt, "Globe", Shapes.Turned("Lamp globe", globe, 48), glass, false);
            ball.transform.localPosition = new Vector3(0, -Drop, 0);

            light = new GameObject("Light").AddComponent<Light>();
            light.transform.SetParent(ball.transform, false);
            light.type = LightType.Point;
            light.range = 7;
            light.color = Look.Lamplight;
            light.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            light.shadowStrength = 0.9f;
            light.shadowBias = 0.02f;
            light.shadowNormalBias = 0.1f;
            // What is tied right above the globe would cover half the ceiling with its shadow.
            light.shadowNearPlane = 0.34f;

            glow = Look.Glow(Look.Lamplight * 0.5f, 2.6f);
            halo = Shapes.Put(root, "Halo", Shapes.Card, glow, false).transform;
            halo.localScale = Vector3.one * 0.9f;

            hum = ball.AddComponent<AudioSource>();
            hum.clip = Sound.Instance != null ? Sound.Instance.Hum : null;
            hum.loop = true;
            hum.spatialBlend = 1;
            hum.minDistance = 0.25f;
            hum.maxDistance = 4;
            hum.volume = 0;
            hum.dopplerLevel = 0;
            if (hum.clip != null) hum.Play();
        }

        /// <summary>How bright it should become: 0 is out, 0.7 waiting, 1 in its ring, more when the puzzle is solved.</summary>
        public float Target
        {
            get => target;
            set => target = value;
        }

        public void Follow(Vector3 eye, float dt, Transform viewer)
        {
            root.position = eye;
            if (!started)
            {
                last = eye;
                started = true;
            }
            var speed = dt > 1e-4f ? Vector3.ClampMagnitude((eye - last) / dt, 3) : Vector3.zero;
            last = eye;
            lean = Vector3.Lerp(lean, new Vector3(speed.x, 0, speed.z), 1 - Mathf.Exp(-dt * 6));
            tilt.localRotation = Quaternion.Euler(lean.z * -10, 0, lean.x * 10);

            on = Mathf.Lerp(on, target, 1 - Mathf.Exp(-dt * (target < on ? 9 : 3.2f)));
            // A filament that shakes flickers.
            flicker = Mathf.Lerp(flicker, Mathf.Clamp01(speed.magnitude * 0.5f), 1 - Mathf.Exp(-dt * 8));
            float shown = on * (1 - flicker * 0.22f * Mathf.PerlinNoise(Time.time * 17, root.GetInstanceID() * 0.01f % 100));
            glass.SetFloat(OnId, Mathf.Clamp(shown * 1.15f, 0, 1.3f));
            light.intensity = shown * shown * shown * 2.4f;
            light.enabled = shown > 0.02f;
            glow.SetColor(ColourId, Look.Lamplight * (0.30f * shown * shown));
            hum.volume = 0.022f * shown;
            if (viewer == null) return;
            halo.position = Globe + (viewer.position - Globe).normalized * 0.1f;
            halo.rotation = Quaternion.LookRotation(halo.position - viewer.position);
        }
    }

    /// <summary>The brass hoop a lamp has to rise into, hung from the ceiling on three wires.</summary>
    public sealed class RingView
    {
        const float Radius = 0.128f;
        static readonly int LitId = Shader.PropertyToID("_Lit");
        static readonly int P0 = Shader.PropertyToID("_P0"), P1 = Shader.PropertyToID("_P1"), P2 = Shader.PropertyToID("_P2"), P3 = Shader.PropertyToID("_P3");

        readonly Transform hoop;
        readonly Material material;
        readonly Material[] wires = new Material[3];
        readonly GameObject[] wireBodies = new GameObject[3];
        float shine;

        public bool Filled { get; set; }
        public Vector3 Place => hoop.position;

        public RingView(Transform parent)
        {
            material = Look.Solid(Look.Brass, 1, 0.65f);
            hoop = Shapes.Put(parent, "Ring", Shapes.Torus("Ring hoop", Radius, 0.0042f), material, false).transform;
            for (int i = 0; i < 3; i++)
            {
                wires[i] = Look.Wire();
                wireBodies[i] = Shapes.Put(parent, "Ring wire", Shapes.Cord, wires[i], false);
            }
        }

        public void Follow(Vector3 lampEyeWhenIn, RoomScan room, float dt)
        {
            hoop.position = lampEyeWhenIn + Vector3.down * LampView.Drop;
            for (int i = 0; i < 3; i++)
            {
                float a = (i * 120 + 90) * Mathf.Deg2Rad;
                var foot = hoop.position + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * Radius;
                var top = new Vector3(foot.x, room.CeilingAbove(foot), foot.z);
                wires[i].SetVector(P0, top);
                wires[i].SetVector(P1, Vector3.Lerp(top, foot, 1 / 3f));
                wires[i].SetVector(P2, Vector3.Lerp(top, foot, 2 / 3f));
                wires[i].SetVector(P3, foot);
            }
            shine = Mathf.MoveTowards(shine, Filled ? 1 : 0, dt * 2.5f);
            float breath = 0.10f + 0.05f * Mathf.Sin(Time.time * 1.7f);
            material.SetColor(LitId, Look.Found * Mathf.Lerp(breath, 0.85f, shine));
        }
    }
}
