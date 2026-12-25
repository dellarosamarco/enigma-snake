using System;
using System.Collections.Generic;
using EnigmaSnake.Core;

namespace EnigmaSnake.Tools
{
    public sealed class Analysis
    {
        public bool Solvable;
        public int Length;
        public int States;
        /// <summary>Share of the reachable positions from which the exit can still be reached.</summary>
        public double Alive;
        public int Turns;
        /// <summary>Steps of the solution where another legal move leads to a dead end.</summary>
        public int Traps;
        public StepEvents Events;
        public string Path = "";
    }

    /// <summary>Walks the full graph of positions to measure how hard a level is. Only the generator needs this.</summary>
    public static class Explorer
    {
        /// <summary>Returns null when the level has more than maxStates positions.</summary>
        public static Analysis Run(Level level, int maxStates)
        {
            var start = State.Start(level);
            if (!Rules.IsSettled(level, start)) return null;
            var index = new Dictionary<StateKey, int>();
            var keys = new List<StateKey>();
            var parent = new List<int>();
            var parentMove = new List<byte>();
            var edges = new List<int>(); // 4 per node: target, -1 blocked, -2 dead, -3 win

            void Add(StateKey k, int p, int m)
            {
                index[k] = keys.Count;
                keys.Add(k); parent.Add(p); parentMove.Add((byte)m);
            }

            Add(StateKey.Pack(level, start), -1, 0);
            var cur = start.Clone();
            var next = start.Clone();
            int winNode = -1, winMove = 0;
            for (int i = 0; i < keys.Count; i++)
            {
                keys[i].Unpack(level, cur);
                for (int d = 0; d < 4; d++)
                {
                    next.CopyFrom(cur);
                    if (Rules.Step(level, next, (Dir)d) == StepEvents.None) { edges.Add(-1); continue; }
                    if (next.Dead) { edges.Add(-2); continue; }
                    if (next.Won)
                    {
                        if (winNode < 0) { winNode = i; winMove = d; }
                        edges.Add(-3);
                        continue;
                    }
                    var k = StateKey.Pack(level, next);
                    if (!index.TryGetValue(k, out int t))
                    {
                        t = keys.Count;
                        if (t >= maxStates) return null;
                        Add(k, i, d);
                    }
                    edges.Add(t);
                }
            }

            var a = new Analysis { States = keys.Count };
            if (winNode < 0) return a;
            a.Solvable = true;

            // Backwards from the wins: which positions are still alive?
            int n = keys.Count;
            var head = new int[n + 1];
            foreach (int t in edges) if (t >= 0) head[t + 1]++;
            for (int i = 0; i < n; i++) head[i + 1] += head[i];
            var fill = (int[])head.Clone();
            var rev = new int[head[n]];
            for (int e = 0; e < edges.Count; e++) if (edges[e] >= 0) rev[fill[edges[e]]++] = e / 4;
            var alive = new bool[n];
            var queue = new Queue<int>();
            for (int e = 0; e < edges.Count; e++)
                if (edges[e] == -3 && !alive[e / 4]) { alive[e / 4] = true; queue.Enqueue(e / 4); }
            int aliveCount = 0;
            while (queue.Count > 0)
            {
                int q = queue.Dequeue();
                aliveCount++;
                for (int r = head[q]; r < head[q + 1]; r++)
                    if (!alive[rev[r]]) { alive[rev[r]] = true; queue.Enqueue(rev[r]); }
            }
            a.Alive = aliveCount / (double)n;

            var nodes = new List<int> { winNode };
            var path = new List<Dir> { (Dir)winMove };
            for (int i = winNode; parent[i] >= 0; i = parent[i]) { path.Add((Dir)parentMove[i]); nodes.Add(parent[i]); }
            path.Reverse();
            nodes.Reverse();
            a.Length = path.Count;
            a.Path = Moves.ToText(path);
            for (int i = 0; i < path.Count; i++)
            {
                if (i > 0 && path[i] != path[i - 1]) a.Turns++;
                for (int d = 0; d < 4; d++)
                {
                    int t = edges[nodes[i] * 4 + d];
                    if (t == -2 || (t >= 0 && !alive[t])) { a.Traps++; break; }
                }
            }
            var s = State.Start(level);
            foreach (var m in path) a.Events |= Rules.Step(level, s, m);
            return a;
        }
    }
}
