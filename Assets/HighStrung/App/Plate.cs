using System;
using TMPro;
using UnityEngine;

namespace HighStrung.App
{
    /// <summary>
    /// A blue enamel plate hung from the ceiling on two wires, like an old street sign. It carries words, and if it has something
    /// to do, pressing it does it.
    /// </summary>
    public sealed class Plate : MonoBehaviour
    {
        static readonly int LitId = Shader.PropertyToID("_Lit");
        static readonly int P0 = Shader.PropertyToID("_P0"), P1 = Shader.PropertyToID("_P1"), P2 = Shader.PropertyToID("_P2"), P3 = Shader.PropertyToID("_P3");
        static TMP_FontAsset font;

        Vector2 size;
        Material enamel;
        TextMeshPro words;
        readonly Material[] wires = new Material[2];
        Transform[] rivets;
        RoomScan room;
        float shown, hover;
        bool wanted = true;
        Vector3 place;

        public Action Pressed;
        public bool Pointed { get; set; }

        /// <summary>Warm instead of blue: this one has been solved.</summary>
        public bool Lamplit { get; set; }

        public bool CanPress => Pressed != null && wanted && shown > 0.9f;
        public bool Gone => !wanted && shown <= 0;

        public static Plate Hang(Transform parent, string name, Vector2 size, Vector3 place, Quaternion facing, RoomScan room, float letters)
        {
            var p = new GameObject(name).AddComponent<Plate>();
            p.transform.SetParent(parent, false);
            p.Make(size, place, facing, room, letters);
            return p;
        }

        void Make(Vector2 plateSize, Vector3 where, Quaternion facing, RoomScan around, float letters)
        {
            size = plateSize;
            place = where;
            room = around;
            transform.rotation = facing;
            enamel = Look.Solid(Look.Enamel, 0, 0.85f);
            Shapes.Put(transform, "Enamel", Shapes.Plate(size.x, size.y, 0.018f, 0.008f), enamel, false);
            // The white line every enamel sign has just inside its edge.
            var line = Look.Solid(Look.Ink * 0.75f, 0, 0.6f);
            Shapes.Put(transform, "Line", Shapes.Plate(size.x - 0.018f, size.y - 0.018f, 0.012f, 0.0084f), line, false);
            Shapes.Put(transform, "Field", Shapes.Plate(size.x - 0.023f, size.y - 0.023f, 0.010f, 0.0088f), enamel, false);
            rivets = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                rivets[i] = Shapes.Put(transform, "Rivet", Shapes.Turned("Rivet", new[] { new Vector2(0.0001f, 0.004f), new Vector2(0.004f, 0.0034f), new Vector2(0.0062f, 0.0015f), new Vector2(0.0066f, -0.001f) }, 18), Look.BrassSolid, false).transform;
                rivets[i].localRotation = Quaternion.Euler(-90, 0, 0);
                rivets[i].localPosition = new Vector3((i == 0 ? -1 : 1) * (size.x / 2 - 0.026f), size.y / 2 - 0.024f, -0.0045f);
                wires[i] = Look.Wire();
                Shapes.Put(transform.parent, "Plate wire", Shapes.Cord, wires[i], false).transform.SetParent(transform, true);
            }
            words = new GameObject("Words").AddComponent<TextMeshPro>();
            words.transform.SetParent(transform, false);
            words.transform.localPosition = new Vector3(0, 0, -0.0056f);
            words.font = Letters;
            words.rectTransform.sizeDelta = new Vector2(size.x - 0.07f, size.y - 0.035f);
            words.alignment = TextAlignmentOptions.Center;
            words.textWrappingMode = TextWrappingModes.Normal;
            words.fontSize = letters * 10;
            words.enableAutoSizing = true;
            words.fontSizeMin = letters * 6;
            words.fontSizeMax = letters * 10;
            words.lineSpacing = -8;
            words.color = Look.Ink;
            Follow(0);
        }

        public static TMP_FontAsset Letters
        {
            get
            {
                if (font != null) return font;
                font = TMP_FontAsset.CreateFontAsset(Resources.Load<Font>("BarlowSemiCondensed-SemiBold"), 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024);
                font.name = "Barlow";
                return font;
            }
        }

        public string Words
        {
            get => words.text;
            set
            {
                if (words.text != value) words.text = value;
            }
        }

        public void Show() => wanted = true;
        public void Hide() => wanted = false;

        /// <summary>Distance along the ray to the plate, or infinity when it misses.</summary>
        public float Hit(Ray ray)
        {
            var plane = new Plane(transform.forward, transform.position);
            if (!plane.Raycast(ray, out float d)) return float.PositiveInfinity;
            var p = transform.InverseTransformPoint(ray.GetPoint(d));
            return Mathf.Abs(p.x) < size.x / 2 + 0.015f && Mathf.Abs(p.y) < size.y / 2 + 0.015f ? d : float.PositiveInfinity;
        }

        void Update() => Follow(Time.deltaTime);

        void Follow(float dt)
        {
            shown = Mathf.MoveTowards(shown, wanted ? 1 : 0, dt * (wanted ? 1.5f : 2.6f));
            hover = Mathf.MoveTowards(hover, Pointed && CanPress ? 1 : 0, dt * 7);
            float ease = wanted ? 1 - Mathf.Pow(1 - shown, 3) : shown * shown;
            // Plates are pulled up into the ceiling, never faded.
            float away = room.CeilingAbove(place) - place.y + size.y;
            transform.position = place + Vector3.up * (away * (1 - ease)) - transform.forward * (0.012f * hover);
            bool visible = ease > 0.004f;
            foreach (Transform t in transform) t.gameObject.SetActive(visible);
            enamel.SetColor(LitId, (Lamplit ? new Color(0.34f, 0.17f, 0.05f) : new Color(0.02f, 0.06f, 0.18f)) * (0.20f + 0.9f * hover + (Lamplit ? 0.35f : 0)));
            for (int i = 0; i < 2; i++)
            {
                var foot = rivets[i].position;
                var top = new Vector3(foot.x, room.CeilingAbove(foot), foot.z);
                wires[i].SetVector(P0, top);
                wires[i].SetVector(P1, Vector3.Lerp(top, foot, 1 / 3f));
                wires[i].SetVector(P2, Vector3.Lerp(top, foot, 2 / 3f));
                wires[i].SetVector(P3, foot);
            }
        }
    }
}
