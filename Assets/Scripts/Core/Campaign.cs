using System;
using System.Collections.Generic;

namespace EnigmaSnake.Core
{
    /// <summary>Order of the levels and rules for unlocking them.</summary>
    public sealed class Campaign
    {
        public const int LevelsPerWorld = 12;
        /// <summary>Solved levels needed in a world to open the next one: nobody stays stuck on one puzzle.</summary>
        public const int SolvedToAdvance = 8;
        /// <summary>Levels open beyond those already solved in the same world.</summary>
        public const int OpenAhead = 3;

        public readonly List<Level> Levels;
        public int WorldCount { get { return Levels.Count / LevelsPerWorld; } }

        public Campaign(List<Level> levels)
        {
            if (levels.Count == 0 || levels.Count % LevelsPerWorld != 0)
                throw new ArgumentException("The campaign needs whole worlds of " + LevelsPerWorld + " levels");
            Levels = levels;
        }

        public int SolvedInWorld(Progress p, int world)
        {
            int n = 0;
            for (int i = 0; i < LevelsPerWorld; i++)
                if (p.Stars(Levels[world * LevelsPerWorld + i].Id) > 0) n++;
            return n;
        }

        public int StarsInWorld(Progress p, int world)
        {
            int n = 0;
            for (int i = 0; i < LevelsPerWorld; i++) n += p.Stars(Levels[world * LevelsPerWorld + i].Id);
            return n;
        }

        public int TotalStars(Progress p)
        {
            int n = 0;
            for (int w = 0; w < WorldCount; w++) n += StarsInWorld(p, w);
            return n;
        }

        public int TotalSolved(Progress p)
        {
            int n = 0;
            for (int w = 0; w < WorldCount; w++) n += SolvedInWorld(p, w);
            return n;
        }

        public bool WorldOpen(Progress p, int world)
        {
            return world == 0 || SolvedInWorld(p, world) > 0 || SolvedInWorld(p, world - 1) >= SolvedToAdvance;
        }

        public bool LevelOpen(Progress p, int index)
        {
            int world = index / LevelsPerWorld;
            if (p.Stars(Levels[index].Id) > 0) return true;
            return WorldOpen(p, world) && index % LevelsPerWorld < SolvedInWorld(p, world) + OpenAhead;
        }

        /// <summary>First open level without stars, or -1 when everything is solved.</summary>
        public int NextToPlay(Progress p)
        {
            for (int i = 0; i < Levels.Count; i++)
                if (p.Stars(Levels[i].Id) == 0 && LevelOpen(p, i)) return i;
            return -1;
        }
    }

    /// <summary>Puzzle of the day, chosen from the date alone: no network.</summary>
    public static class Daily
    {
        private static readonly DateTime Epoch = new DateTime(2024, 1, 1);

        public static int DayNumber(DateTime date) { return (int)(date.Date - Epoch).TotalDays; }
        public static DateTime DateOf(int day) { return Epoch.AddDays(day); }

        /// <summary>Goes through the whole pool, then through its mirror images, then starts again.</summary>
        public static Level Pick(IList<Level> pool, int day)
        {
            int cycle = pool.Count * 2;
            int i = ((day % cycle) + cycle) % cycle;
            var level = pool[i % pool.Count];
            return i < pool.Count ? level : level.Mirrored(level.Id + "m");
        }
    }
}
