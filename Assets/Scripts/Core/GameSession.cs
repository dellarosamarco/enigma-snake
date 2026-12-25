using System.Collections.Generic;

namespace EnigmaSnake.Core
{
    /// <summary>One attempt at a level: current position, unlimited undo and hints.</summary>
    public sealed class GameSession
    {
        public readonly Level Level;
        private readonly List<State> history = new List<State>();
        private readonly List<Dir> played = new List<Dir>();

        public State Current { get; private set; }
        public int MoveCount { get { return played.Count; } }
        public bool CanUndo { get { return history.Count > 0 && !Current.Won; } }
        public bool HintUsed { get; private set; }
        public string PlayedText { get { return Moves.ToText(played); } }

        public GameSession(Level level)
        {
            Level = level;
            Current = State.Start(level);
        }

        /// <summary>
        /// Plays a move. A deadly move is reported (and its frames can be shown), but the position
        /// stays the one before it, so a mistake never costs the whole attempt.
        /// </summary>
        public StepEvents Move(Dir dir, List<State> frames = null)
        {
            var next = Current.Clone();
            var ev = Rules.Step(Level, next, dir, frames);
            if (ev == StepEvents.None || next.Dead) return ev;
            history.Add(Current);
            played.Add(dir);
            Current = next;
            return ev;
        }

        public bool Undo()
        {
            if (!CanUndo) return false;
            Current = history[history.Count - 1];
            history.RemoveAt(history.Count - 1);
            played.RemoveAt(played.Count - 1);
            return true;
        }

        public void Restart()
        {
            history.Clear();
            played.Clear();
            Current = State.Start(Level);
        }

        /// <summary>Plays saved moves again. Stops at the first one that is not valid.</summary>
        public void Replay(string moves)
        {
            foreach (char c in moves)
            {
                if ("URDL".IndexOf(c) < 0 || Current.Won) return;
                var ev = Move(Moves.FromChar(c));
                if (ev == StepEvents.None || (ev & StepEvents.Died) != 0) return;
            }
        }

        public void MarkHintUsed() { HintUsed = true; }

        /// <summary>All positions of this attempt, oldest first, the current one last. Safe to read on another thread.</summary>
        public List<State> Snapshot()
        {
            return new List<State>(history) { Current };
        }
    }

    public sealed class Hint
    {
        /// <summary>How many moves must be undone before the level can be solved again.</summary>
        public int Undo;
        /// <summary>Shortest solution from there.</summary>
        public List<Dir> Path = new List<Dir>();
    }

    public static class HintFinder
    {
        /// <summary>
        /// Shortest way out of the current position, or how far to go back when it is a dead end.
        /// Null when the search limit was reached (it never happens with the levels in the game).
        /// </summary>
        public static Hint Find(Level level, IList<State> positions, int limit = 400000)
        {
            var solver = new Solver(level, limit);
            int last = positions.Count - 1;
            var r = solver.Solve(positions[last]);
            if (r.Status == SolveStatus.Solved) return new Hint { Path = r.Path };
            if (r.Status == SolveStatus.LimitReached) return null;

            // After a dead end every later position is a dead end too: binary search for the last good one.
            int good = -1, bad = last;
            SolveResult goodResult = null;
            while (bad - good > 1)
            {
                int mid = (good + bad) / 2;
                r = solver.Solve(positions[mid]);
                if (r.Status == SolveStatus.LimitReached) return null;
                if (r.Status == SolveStatus.Solved) { good = mid; goodResult = r; }
                else bad = mid;
            }
            return goodResult == null ? null : new Hint { Undo = last - good, Path = goodResult.Path };
        }
    }
}
