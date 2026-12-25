using System;
using System.Collections.Generic;

namespace EnigmaSnake.Core
{
    public enum SolveStatus { Solved, Unsolvable, LimitReached }

    public sealed class SolveResult
    {
        public SolveStatus Status;
        /// <summary>A shortest solution, when Status is Solved.</summary>
        public List<Dir> Path = new List<Dir>();
        public int StatesVisited;
    }

    /// <summary>
    /// Breadth-first search over every reachable position. It returns a shortest solution, or proves
    /// that none exists. No position is skipped by a heuristic.
    /// </summary>
    public sealed class Solver
    {
        private readonly Level level;
        private readonly int limit;
        private StateKey[] keys = new StateKey[1024];
        private int[] parents = new int[1024];
        private byte[] moves = new byte[1024];
        private int[] table = new int[4096];
        private int count;

        public Solver(Level level, int limit = 400000)
        {
            this.level = level;
            this.limit = limit;
        }

        public SolveResult Solve(State from)
        {
            var result = new SolveResult();
            if (from.Won) { result.Status = SolveStatus.Solved; return result; }
            if (from.Dead) { result.Status = SolveStatus.Unsolvable; return result; }

            count = 0;
            Array.Clear(table, 0, table.Length);
            Add(StateKey.Pack(level, from), -1, 0);
            var current = from.Clone();
            var next = from.Clone();

            for (int i = 0; i < count; i++)
            {
                keys[i].Unpack(level, current);
                for (int d = 0; d < 4; d++)
                {
                    next.CopyFrom(current);
                    if (Rules.Step(level, next, (Dir)d) == StepEvents.None || next.Dead) continue;
                    if (next.Won)
                    {
                        result.Status = SolveStatus.Solved;
                        result.StatesVisited = count;
                        result.Path.Add((Dir)d);
                        for (int n = i; parents[n] >= 0; n = parents[n]) result.Path.Add((Dir)moves[n]);
                        result.Path.Reverse();
                        return result;
                    }
                    if (Add(StateKey.Pack(level, next), i, (byte)d) && count > limit)
                    {
                        result.Status = SolveStatus.LimitReached;
                        result.StatesVisited = count;
                        return result;
                    }
                }
            }
            result.Status = SolveStatus.Unsolvable;
            result.StatesVisited = count;
            return result;
        }

        private bool Add(StateKey key, int parent, byte move)
        {
            int mask = table.Length - 1;
            int slot = key.GetHashCode() & mask;
            while (table[slot] != 0)
            {
                if (keys[table[slot] - 1].Equals(key)) return false;
                slot = (slot + 1) & mask;
            }
            if (count == keys.Length)
            {
                Array.Resize(ref keys, count * 2);
                Array.Resize(ref parents, count * 2);
                Array.Resize(ref moves, count * 2);
            }
            keys[count] = key;
            parents[count] = parent;
            moves[count] = move;
            count++;
            table[slot] = count;
            if (count * 2 > table.Length) Rehash();
            return true;
        }

        private void Rehash()
        {
            table = new int[table.Length * 2];
            int mask = table.Length - 1;
            for (int i = 0; i < count; i++)
            {
                int slot = keys[i].GetHashCode() & mask;
                while (table[slot] != 0) slot = (slot + 1) & mask;
                table[slot] = i + 1;
            }
        }
    }
}
