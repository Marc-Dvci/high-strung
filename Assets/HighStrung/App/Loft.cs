using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace HighStrung.App
{
    /// <summary>
    /// Every level is a small lamp high under the ceiling, lit once it is solved, so the room fills with the player's own lamps.
    /// Called down, the same lamps hang in front of the player and are the way to choose a level.
    /// </summary>
    public sealed class Loft : MonoBehaviour
    {
        const float Radius = 0.048f, Across = 0.200f, Down = 0.215f;
        const int Columns = 6;
        static readonly int OnId = Shader.PropertyToID("_On"), ColourId = Shader.PropertyToID("_Colour");
        static readonly int P0 = Shader.PropertyToID("_P0"), P1 = Shader.PropertyToID("_P1"), P2 = Shader.PropertyToID("_P2"), P3 = Shader.PropertyToID("_P3");

        sealed class Small
        {
            public Transform Body, Halo;
            public Material Glass, Glow, Wire;
            public TextMeshPro Number;
            public Vector3 High, Low;
            public float On, Hover, Lowered, Wait;
            public bool Solved, Clean;
        }

        readonly List<Small> lamps = new List<Small>();
        RoomScan room;
        Light together;
        bool open;

        /// <summary>The lamps hang in front of the player, ready to be chosen.</summary>
        public bool Open
        {
            get => open;
            set
            {
                if (open == value) return;
                open = value;
                for (int i = 0; i < lamps.Count; i++) lamps[i].Wait = 0.022f * (open ? i : lamps.Count - i);
            }
        }

        public int Count => lamps.Count;

        /// <summary>The lamp the player points at, or -1.</summary>
        public int Pointed { get; set; } = -1;

        public static Loft Hang(Transform stage, RoomScan room, int count)
        {
            var loft = new GameObject("Loft").AddComponent<Loft>();
            loft.room = room;
            loft.Make(stage, count);
            return loft;
        }

        void Make(Transform stage, int count)
        {
            var cap = Shapes.Turned("Small cap", new[]
            {
                new Vector2(0.0001f, 0.058f), new Vector2(0.0075f, 0.057f), new Vector2(0.0085f, 0.047f), new Vector2(0.020f, 0.042f), new Vector2(0.022f, 0.035f), new Vector2(0.0001f, 0.034f),
            }, 24);
            var globe = new Vector2[17];
            for (int i = 0; i < globe.Length; i++)
            {
                float a = Mathf.Lerp(22, 180, i / (globe.Length - 1f)) * Mathf.Deg2Rad;
                globe[i] = new Vector2(Mathf.Max(0.0001f, Radius * Mathf.Sin(a)), Radius * Mathf.Cos(a));
            }
            var ball = Shapes.Turned("Small globe", globe, 32);
            int rows = (count + Columns - 1) / Columns;
            for (int i = 0; i < count; i++)
            {
                var s = new Small { Glass = Look.Opal(), Wire = Look.Wire(), Glow = Look.Glow(Color.black, 2.6f) };
                s.Body = new GameObject($"Lamp {i + 1}").transform;
                s.Body.SetParent(transform, false);
                Shapes.Put(s.Body, "Globe", ball, s.Glass, false);
                Shapes.Put(s.Body, "Cap", cap, Look.BrassSolid, false);
                Shapes.Put(s.Body, "Wire", Shapes.Cord, s.Wire, false);
                s.Halo = Shapes.Put(s.Body, "Halo", Shapes.Card, s.Glow, false).transform;
                s.Halo.localScale = Vector3.one * 0.42f;
                s.Number = new GameObject("Number").AddComponent<TextMeshPro>();
                s.Number.transform.SetParent(s.Body, false);
                s.Number.font = Plate.Letters;
                s.Number.rectTransform.sizeDelta = new Vector2(0.1f, 0.06f);
                s.Number.alignment = TextAlignmentOptions.Center;
                s.Number.fontSize = 0.46f;
                s.Number.text = $"{i + 1}";
                s.High = Spot(stage, i, count);
                // Each row is a little to the side of the one above, so that no wire runs through a globe.
                int row = i / Columns, column = i % Columns;
                float x = (column - (Columns - 1) / 2f) * Across + (row - (rows - 1) / 2f) * 0.050f, y = 1.97f - row * Down;
                s.Low = stage.position + stage.right * x + Vector3.up * y - stage.forward * (0.10f + 0.10f * x * x);
                lamps.Add(s);
            }
            together = new GameObject("Light of all of them").AddComponent<Light>();
            together.transform.SetParent(transform, false);
            together.type = LightType.Point;
            together.range = 6;
            together.color = Look.Lamplight;
            together.shadows = LightShadows.None;
            together.intensity = 0;
            for (int i = 0; i < count; i++) Follow(lamps[i], 0, null);
        }

        /// <summary>A place under the ceiling: spread like the seeds of a sunflower, clear of the puzzle and its signs.</summary>
        Vector3 Spot(Transform stage, int i, int count)
        {
            for (int tried = 0; ; tried++)
            {
                float turn = (i + tried * 0.37f) * 2.39996f, far = 0.75f + 2.0f * Mathf.Sqrt((i + 0.5f) / count) * (1 - 0.06f * Mathf.Min(tried, 8));
                var aside = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * far;
                var place = stage.position + stage.right * aside.x + stage.forward * (aside.y - 0.35f);
                bool clear = Mathf.Abs(aside.x) > 0.62f || aside.y > 1.1f;
                if (tried < 14 && (!clear || !room.HasCeilingAbove(place))) continue;
                float drop = 0.16f + 0.34f * Mathf.Repeat(i * 0.618f, 1);
                place.y = Mathf.Max(room.Floor + 2.12f, room.CeilingAbove(place) - drop);
                return place;
            }
        }

        public void Mark(int lamp, bool solved, bool clean)
        {
            lamps[lamp].Solved = solved;
            lamps[lamp].Clean = clean;
        }

        /// <summary>The lamp a ray passes through, or -1.</summary>
        public int Hit(Ray ray)
        {
            if (!open) return -1;
            int found = -1;
            float best = 0.09f;
            for (int i = 0; i < lamps.Count; i++)
            {
                if (lamps[i].Lowered < 0.98f) continue;
                float off = Vector3.Cross(ray.direction, lamps[i].Body.position - ray.origin).magnitude;
                if (off >= best) continue;
                best = off;
                found = i;
            }
            return found;
        }

        public Vector3 Place(int lamp) => lamps[lamp].Body.position;

        public void Tick(float dt, Transform viewer)
        {
            var middle = Vector3.zero;
            float light = 0;
            for (int i = 0; i < lamps.Count; i++)
            {
                var s = lamps[i];
                s.Wait -= dt;
                if (s.Wait <= 0) s.Lowered = Mathf.MoveTowards(s.Lowered, open ? 1 : 0, dt / 0.9f);
                s.Hover = Mathf.MoveTowards(s.Hover, open && Pointed == i ? 1 : 0, dt * 7);
                s.On = Mathf.Lerp(s.On, s.Solved ? s.Clean ? 1.05f : 0.78f : 0.05f + 0.28f * s.Hover, 1 - Mathf.Exp(-dt * 4));
                Follow(s, dt, viewer);
                if (!s.Solved) continue;
                middle += s.Body.position;
                light += s.On;
            }
            together.enabled = light > 0.05f;
            if (!together.enabled) return;
            int count = 0;
            foreach (var s in lamps) if (s.Solved) count++;
            together.transform.position = middle / count + Vector3.down * 0.25f;
            together.intensity = 0.16f * Mathf.Sqrt(light);
        }

        void Follow(Small s, float dt, Transform viewer)
        {
            float t = Mathf.SmoothStep(0, 1, s.Lowered);
            var at = Vector3.Lerp(s.High, s.Low, t) + Vector3.down * (0.012f * s.Hover);
            s.Body.position = at;
            var top = new Vector3(at.x, room.CeilingAbove(at), at.z);
            var foot = at + Vector3.up * 0.056f;
            s.Wire.SetVector(P0, top);
            s.Wire.SetVector(P1, Vector3.Lerp(top, foot, 1 / 3f));
            s.Wire.SetVector(P2, Vector3.Lerp(top, foot, 2 / 3f));
            s.Wire.SetVector(P3, foot);
            s.Glass.SetFloat(OnId, s.On + 0.22f * s.Hover);
            s.Glow.SetColor(ColourId, Look.Lamplight * (0.17f * s.On * s.On + 0.05f * s.Hover));
            s.Number.gameObject.SetActive(t > 0.55f);
            // Dark figures on a lit globe, light ones on a globe that is out.
            s.Number.color = Color.Lerp(Look.Ink, new Color(0.10f, 0.05f, 0.02f), Mathf.InverseLerp(0.35f, 0.6f, s.On));
            if (viewer == null) return;
            var toViewer = (viewer.position - at).normalized;
            var facing = Quaternion.LookRotation(-toViewer);
            s.Halo.SetPositionAndRotation(at + toViewer * (Radius + 0.004f), facing);
            s.Number.transform.SetPositionAndRotation(at + toViewer * (Radius + 0.006f), facing);
        }
    }
}
