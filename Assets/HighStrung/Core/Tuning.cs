using System;

namespace HighStrung.Core
{
    /// <summary>What a plucked link sounds like: tight is high, loose is a dull knock, and every note belongs to one scale.</summary>
    public static class Tuning
    {
        /// <summary>Under this pull, in newtons, a link carries no more than a knot and does not ring.</summary>
        public const double Silent = 0.6;

        /// <summary>Kilograms per metre of the cord, which sets how high it rings.</summary>
        const double Weight = 0.004;

        static readonly int[] Scale = { 0, 2, 4, 7, 9 };

        /// <summary>True when a pluck gives a note, false when it gives a knock.</summary>
        public static bool Rings(double pull) => pull >= Silent;

        /// <summary>Frequency of a stretched string, in hertz.</summary>
        public static double Pitch(double pull, double length) => Math.Sqrt(Math.Max(pull, 0) / Weight) / (2 * Math.Max(length, 0.05));

        /// <summary>
        /// The note of a link, in semitones above the lowest one. It follows the pull only, not the length, so two cords can be
        /// compared by ear: the higher note always carries more. It is rounded to a five-note scale, so any two notes agree.
        /// </summary>
        public static int Note(double pull)
        {
            double octaves = Math.Log(Math.Max(pull, Silent) / Silent, 2) * 0.75;
            int step = (int)Math.Round(octaves * Scale.Length);
            return 12 * (step / Scale.Length) + Scale[step % Scale.Length];
        }
    }
}
