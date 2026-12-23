using UnityEngine;

namespace HighStrung.App
{
    /// <summary>The cursor: a pair of brass scissors that waits on whatever can be cut and closes while the player keeps pressing.</summary>
    public sealed class Scissors : MonoBehaviour
    {
        const float Size = 0.17f, Open = 21;
        static readonly int FillId = Shader.PropertyToID("_Fill"), ColourId = Shader.PropertyToID("_Colour");

        Transform left, right, dial;
        Material dialGlow;
        float shown, shut;

        /// <summary>From 0 to 1, how far they have closed.</summary>
        public float Closing { get; set; }

        void Awake()
        {
            var body = new GameObject("Pair").transform;
            body.SetParent(transform, false);
            left = Shapes.Put(body, "Left blade", Shapes.Blade, Look.SteelSolid, false).transform;
            right = Shapes.Put(body, "Right blade", Shapes.Blade, Look.SteelSolid, false).transform;
            left.localPosition = new Vector3(0, 0, -0.010f);
            right.localPosition = new Vector3(0, 0, 0.010f);
            var pin = Shapes.Put(body, "Pin", Shapes.Turned("Pin", new[] { new Vector2(0.0001f, 0.03f), new Vector2(0.018f, 0.026f), new Vector2(0.024f, 0.018f), new Vector2(0.024f, -0.018f), new Vector2(0.018f, -0.026f), new Vector2(0.0001f, -0.03f) }, 20), Look.BrassSolid, false).transform;
            pin.localRotation = Quaternion.Euler(90, 0, 0);
            dialGlow = Look.Glow(new Color(1, 0.75f, 0.45f) * 0.9f, 1, true);
            dial = Shapes.Put(transform, "Dial", Shapes.Card, dialGlow, false).transform;
            dial.localScale = Vector3.one * 0.55f;
            transform.localScale = Vector3.zero;
        }

        /// <summary>Puts the blades around a point of a link, lying across it and facing the player.</summary>
        public void Hold(Vector3 point, Vector3 along, Transform viewer, float dt, bool wanted)
        {
            shown = Mathf.MoveTowards(shown, wanted ? 1 : 0, dt * 7);
            shut = Mathf.Lerp(shut, Closing, 1 - Mathf.Exp(-dt * 22));
            float size = Size * Mathf.SmoothStep(0, 1, shown);
            transform.localScale = Vector3.one * size;
            if (!wanted) return;
            var toViewer = (viewer.position - point).normalized;
            var flat = Vector3.ProjectOnPlane(along, toViewer);
            flat = flat.sqrMagnitude > 1e-4f ? flat.normalized : Vector3.up;
            // The blades come in from the lower right, so the hand does not cover the lamp.
            var blade = Vector3.Cross(toViewer, flat).normalized;
            if (Vector3.Dot(blade, viewer.right) > 0) blade = -blade;
            blade = Quaternion.AngleAxis(Vector3.Dot(flat, Vector3.up) >= 0 ? -14 : 14, toViewer) * blade;
            transform.rotation = Quaternion.LookRotation(-toViewer, blade);
            transform.position = point + toViewer * 0.025f - blade * (size * 0.17f);
            float angle = Mathf.Lerp(Open, 1.5f, shut);
            left.localRotation = Quaternion.Euler(0, 0, angle);
            right.localRotation = Quaternion.Euler(0, 180, angle);
            dial.position = point + toViewer * 0.03f;
            dial.rotation = Quaternion.LookRotation(-toViewer, Vector3.up);
            dialGlow.SetFloat(FillId, Closing);
            dialGlow.SetColor(ColourId, new Color(1, 0.75f, 0.45f) * (Closing > 0.02f ? 0.9f : 0));
        }
    }
}
