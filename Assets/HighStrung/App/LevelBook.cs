using System;
using System.Collections.Generic;
using HighStrung.Core;
using UnityEngine;

namespace HighStrung.App
{
    /// <summary>All the puzzles, and which ones the player has solved.</summary>
    public sealed class LevelBook
    {
        const string Key = "solved", CleanKey = "clean";

        public readonly IReadOnlyList<Puzzle> Levels, Nights;
        long solved, clean;

        public LevelBook()
        {
            Levels = RigText.Read(Resources.Load<TextAsset>("levels").text);
            Nights = RigText.Read(Resources.Load<TextAsset>("nights").text);
            long.TryParse(PlayerPrefs.GetString(Key, "0"), out solved);
            long.TryParse(PlayerPrefs.GetString(CleanKey, "0"), out clean);
        }

        /// <summary>Starts again with every lamp down.</summary>
        public static void Forget()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.DeleteKey(CleanKey);
        }

        public bool IsSolved(int level) => (solved & (1L << level)) != 0;

        /// <summary>Solved without ever tying a cord back.</summary>
        public bool IsClean(int level) => (clean & (1L << level)) != 0;

        public int Solved => Count(solved);
        public int Clean => Count(clean);

        static int Count(long bits)
        {
            int n = 0;
            for (; bits != 0; bits &= bits - 1) n++;
            return n;
        }

        public void Solve(int level, bool withoutMistake)
        {
            solved |= 1L << level;
            if (withoutMistake) clean |= 1L << level;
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
