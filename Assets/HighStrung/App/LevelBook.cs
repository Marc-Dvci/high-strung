using System;
using System.Collections.Generic;
using HighStrung.Core;
using UnityEngine;

namespace HighStrung.App
{
    /// <summary>All the puzzles, and which ones the player has solved.</summary>
    public sealed class LevelBook
    {
        const string Key = "solved", CleanKey = "clean", SlippedKey = "slipped";

        public readonly IReadOnlyList<Puzzle> Levels, Nights;
        long solved, clean, slipped;

        public LevelBook()
        {
            Levels = RigText.Read(Resources.Load<TextAsset>("levels").text);
            Nights = RigText.Read(Resources.Load<TextAsset>("nights").text);
            long.TryParse(PlayerPrefs.GetString(Key, "0"), out solved);
            long.TryParse(PlayerPrefs.GetString(CleanKey, "0"), out clean);
            long.TryParse(PlayerPrefs.GetString(SlippedKey, "0"), out slipped);
        }

        /// <summary>Starts again with every lamp down.</summary>
        public static void Forget()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.DeleteKey(CleanKey);
            PlayerPrefs.DeleteKey(SlippedKey);
        }

        public bool IsSolved(int level) => (solved & (1L << level)) != 0;

        /// <summary>Solved at the first try: no wrong cut, nothing tied back and no answer shown before it.</summary>
        public bool IsClean(int level) => (clean & (1L << level)) != 0;

        public int Solved => Count(solved);
        public int Clean => Count(clean);
        public bool AllSolved => Solved == Levels.Count;

        static int Count(long bits)
        {
            int n = 0;
            for (; bits != 0; bits &= bits - 1) n++;
            return n;
        }

        /// <summary>A first try happens once, so a mistake is remembered when the player leaves the level and comes back.</summary>
        public void Slip(int level)
        {
            if (level < 0 || (slipped & (1L << level)) != 0) return;
            slipped |= 1L << level;
            PlayerPrefs.SetString(SlippedKey, slipped.ToString());
            PlayerPrefs.Save();
        }

        public void Solve(int level)
        {
            solved |= 1L << level;
            if ((slipped & (1L << level)) == 0) clean |= 1L << level;
            PlayerPrefs.SetString(Key, solved.ToString());
            PlayerPrefs.SetString(CleanKey, clean.ToString());
            PlayerPrefs.Save();
        }

        /// <summary>The first level still to solve, or the first one when all are done.</summary>
        public int FirstOpen
        {
            get
            {
                for (int i = 0; i < Levels.Count; i++)
                    if (!IsSolved(i)) return i;
                return 0;
            }
        }

        /// <summary>One puzzle for every night, the same for everybody.</summary>
        public Puzzle Tonight(DateTime day) => Nights[(int)((day.Date - new DateTime(2026, 1, 1)).TotalDays % Nights.Count + Nights.Count) % Nights.Count];
    }
}
