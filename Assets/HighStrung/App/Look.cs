using UnityEngine;

namespace HighStrung.App
{
    /// <summary>Every colour and material, in one place.</summary>
    public static class Look
    {
        public static readonly Color Vermilion = new Color(0.78f, 0.105f, 0.045f);
        public static readonly Color Brass = new Color(0.86f, 0.62f, 0.27f);
        public static readonly Color Iron = new Color(0.10f, 0.105f, 0.12f);
        public static readonly Color Enamel = new Color(0.012f, 0.045f, 0.16f);
        public static readonly Color Ink = new Color(0.93f, 0.95f, 1f);
        public static readonly Color Lamplight = new Color(1f, 0.76f, 0.48f);
        /// <summary>What the dark adds to the room, in linear light: night is blue, not black.</summary>
        public static Vector4 Night = new Vector4(0.0025f, 0.0050f, 0.0120f, 0);
        public static readonly Color Found = new Color(1f, 0.86f, 0.62f);

        static readonly int DarkId = Shader.PropertyToID("_HS_Dark"), NightId = Shader.PropertyToID("_HS_Night"), FillId = Shader.PropertyToID("_HS_Fill"), AwakeId = Shader.PropertyToID("_HS_Awake");

        /// <summary>How much of the real room is hidden where no lamp shines, from 0 to 1.</summary>
        public static float Dark
        {
            get => dark;
            set
            {
                dark = value;
                Shader.SetGlobalFloat(DarkId, value);
                Shader.SetGlobalVector(NightId, Night);
            }
        }

        /// <summary>0 while a puzzle is open, 1 once it is solved.</summary>
        public static float Awake
        {
            get => awake;
            set
            {
                awake = value;
                Shader.SetGlobalFloat(AwakeId, value);
                Shader.SetGlobalFloat(FillId, Mathf.Lerp(0.20f, 0.30f, value));
            }
        }

        static float dark, awake;
        static Material brass, iron, enamel, steel, surface;

        static Material Make(string shader) => new Material(Shader.Find("High Strung/" + shader));

        public static Material RoomSurface => surface != null ? surface : surface = Make("Room Light");

        public static Material Solid(Color colour, float metal, float gloss)
        {
            var m = Make("Solid");
            m.SetColor("_Colour", colour);
            m.SetFloat("_Metal", metal);
            m.SetFloat("_Gloss", gloss);
            return m;
        }

        public static Material BrassSolid => brass != null ? brass : brass = Solid(Brass, 1, 0.62f);
        public static Material IronSolid => iron != null ? iron : iron = Solid(Iron, 0.6f, 0.35f);
        public static Material EnamelSolid => enamel != null ? enamel : enamel = Solid(Enamel, 0, 0.85f);
        public static Material SteelSolid => steel != null ? steel : steel = Solid(new Color(0.80f, 0.83f, 0.88f), 0.55f, 0.6f);

        public static Material Cord()
        {
            var m = Make("Link");
            m.SetColor("_Colour", Vermilion);
            m.SetColor("_Second", new Color(1f, 0.55f, 0.35f, 0.7f));
            m.SetFloat("_Radius", 0.0056f);
            m.SetFloat("_Gloss", 0.12f);
            return m;
        }

        public static Material Spring()
        {
            var m = Make("Link");
            m.SetColor("_Colour", Brass);
            m.SetFloat("_Metal", 1);
            m.SetFloat("_Gloss", 0.62f);
            m.SetFloat("_Radius", 0.0024f);
            m.SetFloat("_Coil", 0.0185f);
            m.SetFloat("_Turns", 26);
            return m;
        }

        public static Material Wire()
        {
            var m = Make("Link");
            m.SetColor("_Colour", Brass * 0.8f);
            m.SetFloat("_Metal", 1);
            m.SetFloat("_Gloss", 0.5f);
            m.SetFloat("_Radius", 0.0011f);
            m.SetFloat("_Braid", 0);
            return m;
        }

        public static Material Opal() => Make("Opal");

        public static Material Glow(Color colour, float fall, bool ring = false)
        {
            var m = Make("Glow");
            m.SetColor("_Colour", colour);
            m.SetFloat("_Fall", fall);
            m.SetFloat("_Hole", ring ? 1 : 0);
            return m;
        }
    }
}
