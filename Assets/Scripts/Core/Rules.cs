using System;
using System.Collections.Generic;

namespace EnigmaSnake.Core
{
    [Flags]
    public enum StepEvents
    {
        None = 0,
        Moved = 1,
        Ate = 2,
        AteSour = 4,
        Pushed = 8,
        Flipped = 16,
        Fell = 32,
        Broke = 64,
        GateChanged = 128,
        Died = 256,
        Won = 512
    }

    /// <summary>
    /// The rules of the game. The board, the hints and the level generator all use this one
    /// implementation, so a level that the solver proves solvable is solvable in the game.
    /// </summary>
    public static class Rules
    {
        /// <summary>Plays one move on <paramref name="s"/>. Returns None, with the state untouched, when the move is blocked.</summary>
        /// <param name="frames">Optional: receives a copy of the state after the move and after every fall of one cell.</param>
        public static StepEvents Step(Level level, State s, Dir dir, List<State> frames = null)
        {
            if (s.Dead || s.Won) return StepEvents.None;
            int target = level.Next(s.Body[0], dir);
            if (target < 0) return StepEvents.None;

            bool gateWasOpen = GateOpen(level, s);
            Tile tile = level.Tiles[target];
            if (tile == Tile.Wall || tile == Tile.Spike) return StepEvents.None;
            if (HasFragile(level, s, target)) return StepEvents.None;

            bool fruit = HasFruit(level, s, target);
            bool sour = HasSour(level, s, target);
            if (sour && s.Length <= 2) return StepEvents.None;

            // The tail moves away during the step, so its cell is free, unless the snake grows or would swap with its neck.
            for (int i = 0; i < s.Length; i++)
                if (s.Body[i] == target && !(i == s.Length - 1 && i > 1)) return StepEvents.None;

            int crate = s.CrateAt(target);
            if (tile == Tile.Gate && !gateWasOpen && crate < 0 && !s.SnakeAt(target)) return StepEvents.None;
            int crateTo = -1;
            if (crate >= 0)
            {
                crateTo = level.Next(target, dir);
                if (crateTo < 0 || !FreeForCrate(level, s, crateTo, gateWasOpen)) return StepEvents.None;
            }

            // From here on the move is legal.
            var ev = StepEvents.Moved;
            int loaded = LoadedFragiles(level, s, s.GravityUp);
            bool gravityBefore = s.GravityUp;

            if (crate >= 0) { s.Crates[crate] = crateTo; ev |= StepEvents.Pushed; }
            if (fruit) { s.Fruits &= ~(1 << level.FruitAt[target]); s.Length++; ev |= StepEvents.Ate; }
            if (sour) { s.Sours &= ~(1 << level.SourAt[target]); s.Length--; ev |= StepEvents.AteSour; }
            for (int i = s.Length - 1; i > 0; i--) s.Body[i] = s.Body[i - 1];
            s.Body[0] = target;
            if (tile == Tile.Orb) { s.GravityUp = !s.GravityUp; ev |= StepEvents.Flipped; }
            if (frames != null) frames.Add(s.Clone());

            if (!CheckWin(level, s))
            {
                ev |= Settle(level, s, frames);
                if (!s.Dead && !s.Won)
                {
                    int broken = loaded & s.Fragiles & ~LoadedFragiles(level, s, gravityBefore);
                    if (broken != 0)
                    {
                        s.Fragiles &= ~broken;
                        ev |= StepEvents.Broke;
                        if (frames != null) frames.Add(s.Clone());
                        ev |= Settle(level, s, frames);
                    }
                }
            }

            if (s.Won) ev |= StepEvents.Won;
            if (s.Dead) ev |= StepEvents.Died;
            if (GateOpen(level, s) != gateWasOpen) ev |= StepEvents.GateChanged;
            return ev;
        }

        /// <summary>True when nothing would fall. Every level must start settled.</summary>
        public static bool IsSettled(Level level, State s)
        {
            int all = 1;
            for (int i = 0; i < s.Crates.Length; i++) if (s.Crates[i] >= 0) all |= 1 << (i + 1);
            return Supported(level, s) == all;
        }

        public static bool ExitOpen(State s) { return s.Fruits == 0; }

        /// <summary>Gates are open while something presses at least one plate.</summary>
        public static bool GateOpen(Level level, State s)
        {
            foreach (int p in level.Plates)
                if (s.SnakeAt(p) || s.CrateAt(p) >= 0) return true;
            return false;
        }

        public static bool HasFruit(Level l, State s, int cell) { int i = l.FruitAt[cell]; return i >= 0 && (s.Fruits >> i & 1) != 0; }
        public static bool HasSour(Level l, State s, int cell) { int i = l.SourAt[cell]; return i >= 0 && (s.Sours >> i & 1) != 0; }
        public static bool HasFragile(Level l, State s, int cell) { int i = l.FragileAt[cell]; return i >= 0 && (s.Fragiles >> i & 1) != 0; }

        private static bool FreeForCrate(Level level, State s, int cell, bool gateOpen)
        {
            Tile t = level.Tiles[cell];
            if (t == Tile.Wall || (t == Tile.Gate && !gateOpen)) return false;
            return !HasFragile(level, s, cell) && !HasFruit(level, s, cell) && !HasSour(level, s, cell)
                && !s.SnakeAt(cell) && s.CrateAt(cell) < 0;
        }

        private static bool CheckWin(Level level, State s)
        {
            if (s.Fruits == 0 && s.Body[0] == level.Exit) s.Won = true;
            return s.Won;
        }

        /// <summary>Cracked bricks that carry the snake or a crate.</summary>
        private static int LoadedFragiles(Level level, State s, bool gravityUp)
        {
            int mask = 0;
            for (int i = 0; i < level.Fragiles.Length; i++)
            {
                if ((s.Fragiles >> i & 1) == 0) continue;
                int above = level.Next(level.Fragiles[i], gravityUp ? Dir.Down : Dir.Up);
                if (above >= 0 && (s.SnakeAt(above) || s.CrateAt(above) >= 0)) mask |= 1 << i;
            }
            return mask;
        }

        /// <summary>Lets everything without support fall, one cell at a time.</summary>
        private static StepEvents Settle(Level level, State s, List<State> frames)
        {
            var ev = StepEvents.None;
            while (true)
            {
                int supported = Supported(level, s);
                bool snakeFalls = (supported & 1) == 0;
                bool anything = snakeFalls;
                Dir g = s.Gravity;
                for (int i = 0; i < s.Crates.Length; i++)
                {
                    if (s.Crates[i] < 0 || (supported >> (i + 1) & 1) != 0) continue;
                    s.Crates[i] = level.Next(s.Crates[i], g);
                    anything = true;
                }
                if (!anything) return ev;
                ev |= StepEvents.Fell;

                if (snakeFalls)
                {
                    for (int i = 0; i < s.Length; i++)
                        if (level.Next(s.Body[i], g) < 0) s.Dead = true;
                    if (!s.Dead)
                    {
                        for (int i = 0; i < s.Length; i++)
                        {
                            s.Body[i] = level.Next(s.Body[i], g);
                            if (level.Tiles[s.Body[i]] == Tile.Spike) s.Dead = true;
                        }
                    }
                }
                if (frames != null) frames.Add(s.Clone());
                if (s.Dead || CheckWin(level, s)) return ev;
            }
        }

        /// <summary>Bit 0 = snake, bit i + 1 = crate i. Support spreads upwards from the fixed tiles.</summary>
        private static int Supported(Level level, State s)
        {
            bool gateOpen = GateOpen(level, s);
            Dir g = s.Gravity;
            int mask = 0;
            bool changed = true;
            while (changed)
            {
                changed = false;
                if ((mask & 1) == 0)
                {
                    for (int i = 0; i < s.Length; i++)
                    {
                        int below = level.Next(s.Body[i], g);
                        if (below < 0) continue;
                        int c = s.CrateAt(below);
                        if (c >= 0 ? (mask >> (c + 1) & 1) != 0 : !s.SnakeAt(below) && Holds(level, s, below, gateOpen))
                        {
                            mask |= 1;
                            changed = true;
                            break;
                        }
                    }
                }
                for (int k = 0; k < s.Crates.Length; k++)
                {
                    if (s.Crates[k] < 0 || (mask >> (k + 1) & 1) != 0) continue;
                    int below = level.Next(s.Crates[k], g);
                    if (below < 0) continue;
                    int c = s.CrateAt(below);
                    bool held;
                    if (c >= 0) held = (mask >> (c + 1) & 1) != 0;
                    else if (s.SnakeAt(below)) held = (mask & 1) != 0;
                    else held = Holds(level, s, below, gateOpen);
                    if (held) { mask |= 1 << (k + 1); changed = true; }
                }
            }
            return mask;
        }

        private static bool Holds(Level level, State s, int cell, bool gateOpen)
        {
            Tile t = level.Tiles[cell];
            return t == Tile.Wall || (t == Tile.Gate && !gateOpen)
                || HasFragile(level, s, cell) || HasFruit(level, s, cell) || HasSour(level, s, cell);
        }
    }
}
