using System;

namespace EnigmaSnake.Core
{
    /// <summary>Everything that changes while playing a level.</summary>
    public sealed class State
    {
        /// <summary>Snake cells, head first. Only the first Length entries are valid.</summary>
        public readonly int[] Body = new int[Level.MaxLength + 1];
        public int Length;
        /// <summary>Bit i set = fruit i still on the board. Same for the two masks below.</summary>
        public int Fruits;
        public int Sours;
        public int Fragiles;
        /// <summary>Crate cells; -1 when the crate has left the board.</summary>
        public int[] Crates;
        /// <summary>True when gravity pulls upwards.</summary>
        public bool GravityUp;
        public bool Dead;
        public bool Won;

        public int Head { get { return Body[0]; } }
        public Dir Gravity { get { return GravityUp ? Dir.Up : Dir.Down; } }

        private State() { }

        public static State Start(Level level)
        {
            var s = new State
            {
                Length = level.Snake.Length,
                Fruits = (1 << level.Fruits.Length) - 1,
                Sours = (1 << level.Sours.Length) - 1,
                Fragiles = (1 << level.Fragiles.Length) - 1,
                Crates = (int[])level.Crates.Clone()
            };
            Array.Copy(level.Snake, s.Body, s.Length);
            return s;
        }

        public State Clone()
        {
            var s = new State { Crates = new int[Crates.Length] };
            s.CopyFrom(this);
            return s;
        }

        public void CopyFrom(State o)
        {
            Array.Copy(o.Body, Body, o.Length);
            Length = o.Length;
            Fruits = o.Fruits;
            Sours = o.Sours;
            Fragiles = o.Fragiles;
            Array.Copy(o.Crates, Crates, Crates.Length);
            GravityUp = o.GravityUp;
            Dead = o.Dead;
            Won = o.Won;
        }

        public bool SnakeAt(int cell)
        {
            for (int i = 0; i < Length; i++) if (Body[i] == cell) return true;
            return false;
        }

        public int CrateAt(int cell)
        {
            for (int i = 0; i < Crates.Length; i++) if (Crates[i] == cell) return i;
            return -1;
        }
    }

    /// <summary>A state packed into 128 bits, so the solver can remember a lot of them.</summary>
    public struct StateKey : IEquatable<StateKey>
    {
        // A: head cell (8 bits) + direction from each part to the next (2 bits each)
        // B: length 5, fruits 8, sours 4, fragiles 16, gravity 1, crates 3 x 8 (sorted, 255 = gone)
        public ulong A;
        public ulong B;

        public static StateKey Pack(Level level, State s)
        {
            StateKey k;
            ulong a = (ulong)s.Body[0];
            int shift = 8;
            for (int i = 1; i < s.Length; i++, shift += 2)
            {
                int delta = s.Body[i] - s.Body[i - 1];
                ulong d;
                if (delta == -level.Width) d = 0;
                else if (delta == level.Width) d = 2;
                else if (delta == 1) d = 1;
                else d = 3;
                a |= d << shift;
            }
            k.A = a;

            int c0 = 255, c1 = 255, c2 = 255;
            var cr = s.Crates;
            if (cr.Length > 0) c0 = cr[0] & 255;
            if (cr.Length > 1) c1 = cr[1] & 255;
            if (cr.Length > 2) c2 = cr[2] & 255;
            int t;
            if (c0 > c1) { t = c0; c0 = c1; c1 = t; }
            if (c1 > c2) { t = c1; c1 = c2; c2 = t; }
            if (c0 > c1) { t = c0; c0 = c1; c1 = t; }
            k.B = (ulong)(uint)s.Length | (ulong)(uint)s.Fruits << 5 | (ulong)(uint)s.Sours << 13 | (ulong)(uint)s.Fragiles << 17
                | (s.GravityUp ? 1UL : 0UL) << 33 | (ulong)(uint)c0 << 34 | (ulong)(uint)c1 << 42 | (ulong)(uint)c2 << 50;
            return k;
        }

        public void Unpack(Level level, State s)
        {
            s.Length = (int)(B & 31);
            s.Fruits = (int)(B >> 5 & 255);
            s.Sours = (int)(B >> 13 & 15);
            s.Fragiles = (int)(B >> 17 & 0xFFFF);
            s.GravityUp = (B >> 33 & 1) != 0;
            for (int i = 0; i < s.Crates.Length; i++)
            {
                int c = (int)(B >> (34 + 8 * i) & 255);
                s.Crates[i] = c == 255 ? -1 : c;
            }
            int cell = (int)(A & 255);
            s.Body[0] = cell;
            int shift = 8;
            for (int i = 1; i < s.Length; i++, shift += 2)
            {
                switch ((int)(A >> shift & 3))
                {
                    case 0: cell -= level.Width; break;
                    case 1: cell += 1; break;
                    case 2: cell += level.Width; break;
                    default: cell -= 1; break;
                }
                s.Body[i] = cell;
            }
            s.Dead = false;
            s.Won = false;
        }

        public bool Equals(StateKey o) { return A == o.A && B == o.B; }
        public override bool Equals(object o) { return o is StateKey && Equals((StateKey)o); }

        public override int GetHashCode()
        {
            unchecked
            {
                ulong h = A * 0x9E3779B97F4A7C15UL ^ (B + 0x632BE59BD9B4E019UL) * 0xD6E8FEB86659FD93UL;
                h ^= h >> 32;
                h *= 0xD6E8FEB86659FD93UL;
                return (int)(h ^ h >> 29);
            }
        }
    }
}
