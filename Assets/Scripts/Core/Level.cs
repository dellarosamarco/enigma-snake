using System;
using System.Collections.Generic;
using System.Text;

namespace EnigmaSnake.Core
{
    public enum Dir { Up = 0, Right = 1, Down = 2, Left = 3 }

    /// <summary>Tiles that never change during a level.</summary>
    public enum Tile : byte { Empty, Wall, Spike, Plate, Gate, Orb, Exit }

    /// <summary>Immutable description of a puzzle. Row 0 is the top row; cell = y * Width + x.</summary>
    /// <remarks>
    /// Text symbols: '.' empty, '#' wall, '^' spikes, 'p' plate, 'G' gate, 'g' gravity orb, 'E' exit,
    /// 'o' fruit, 'x' sour berry, '=' cracked brick, 'B' crate, '1' snake head, '2'..'9' rest of the body.
    /// </remarks>
    public sealed class Level
    {
        // Limits that let a whole state fit into two 64 bit words (see StateKey).
        public const int MaxCells = 255;
        public const int MaxLength = 24;
        public const int MaxFruits = 8;
        public const int MaxSours = 4;
        public const int MaxFragile = 16;
        public const int MaxCrates = 3;

        public readonly string Id;
        public readonly int Width;
        public readonly int Height;
        public readonly Tile[] Tiles;
        public readonly int[] Fruits;
        public readonly int[] Sours;
        public readonly int[] Fragiles;
        public readonly int[] Crates;
        public readonly int[] Plates;
        public readonly int[] Snake;
        public readonly int Exit;

        // cell -> index into Fruits / Sours / Fragiles, or -1
        internal readonly sbyte[] FruitAt;
        internal readonly sbyte[] SourAt;
        internal readonly sbyte[] FragileAt;

        /// <summary>Best number of moves, proven by the solver. 0 when unknown.</summary>
        public int Par;
        /// <summary>One optimal solution, as a string of U R D L.</summary>
        public string Solution = "";

        public Level(string id, IList<string> rows)
        {
            Id = id ?? "";
            if (rows == null || rows.Count == 0) throw new FormatException(Id + ": empty level");
            Height = rows.Count;
            Width = rows[0].Length;
            int cells = Width * Height;
            if (Width == 0 || cells > MaxCells) throw new FormatException(Id + ": bad size");

            Tiles = new Tile[cells];
            FruitAt = Filled(cells);
            SourAt = Filled(cells);
            FragileAt = Filled(cells);
            var fruits = new List<int>();
            var sours = new List<int>();
            var fragiles = new List<int>();
            var crates = new List<int>();
            var plates = new List<int>();
            var body = new SortedDictionary<int, int>();
            Exit = -1;

            for (int y = 0; y < Height; y++)
            {
                if (rows[y].Length != Width) throw new FormatException(Id + ": row " + y + " has a different width");
                for (int x = 0; x < Width; x++)
                {
                    int c = y * Width + x;
                    char ch = rows[y][x];
                    switch (ch)
                    {
                        case '.': break;
                        case '#': Tiles[c] = Tile.Wall; break;
                        case '^': Tiles[c] = Tile.Spike; break;
                        case 'p': Tiles[c] = Tile.Plate; plates.Add(c); break;
                        case 'G': Tiles[c] = Tile.Gate; break;
                        case 'g': Tiles[c] = Tile.Orb; break;
                        case 'E':
                            if (Exit >= 0) throw new FormatException(Id + ": two exits");
                            Tiles[c] = Tile.Exit; Exit = c; break;
                        case 'o': FruitAt[c] = (sbyte)fruits.Count; fruits.Add(c); break;
                        case 'x': SourAt[c] = (sbyte)sours.Count; sours.Add(c); break;
                        case '=': FragileAt[c] = (sbyte)fragiles.Count; fragiles.Add(c); break;
                        case 'B': crates.Add(c); break;
                        default:
                            if (ch < '1' || ch > '9') throw new FormatException(Id + ": unknown symbol '" + ch + "'");
                            if (body.ContainsKey(ch - '1')) throw new FormatException(Id + ": repeated snake part");
                            body[ch - '1'] = c;
                            break;
                    }
                }
            }

            if (Exit < 0) throw new FormatException(Id + ": no exit");
            if (body.Count < 2) throw new FormatException(Id + ": the snake needs at least two parts");
            Snake = new int[body.Count];
            int i = 0;
            foreach (var part in body)
            {
                if (part.Key != i) throw new FormatException(Id + ": gap in the snake");
                Snake[i] = part.Value;
                if (i > 0 && !Adjacent(Snake[i - 1], Snake[i])) throw new FormatException(Id + ": broken snake");
                i++;
            }
            if (fruits.Count > MaxFruits || sours.Count > MaxSours || fragiles.Count > MaxFragile || crates.Count > MaxCrates
                || body.Count + fruits.Count > MaxLength)
                throw new FormatException(Id + ": too many objects");

            Fruits = fruits.ToArray();
            Sours = sours.ToArray();
            Fragiles = fragiles.ToArray();
            Crates = crates.ToArray();
            Plates = plates.ToArray();
        }

        private static sbyte[] Filled(int n)
        {
            var a = new sbyte[n];
            for (int i = 0; i < n; i++) a[i] = -1;
            return a;
        }

        public bool Adjacent(int a, int b)
        {
            int dx = Math.Abs(a % Width - b % Width), dy = Math.Abs(a / Width - b / Width);
            return dx + dy == 1;
        }

        /// <summary>Neighbouring cell, or -1 outside the board.</summary>
        public int Next(int cell, Dir d)
        {
            switch (d)
            {
                case Dir.Up: return cell >= Width ? cell - Width : -1;
                case Dir.Down: return cell < Width * (Height - 1) ? cell + Width : -1;
                case Dir.Left: return cell % Width > 0 ? cell - 1 : -1;
                default: return cell % Width < Width - 1 ? cell + 1 : -1;
            }
        }

        public bool Has(Tile t)
        {
            return Array.IndexOf(Tiles, t) >= 0;
        }

        public string[] ToRows()
        {
            var g = new char[Tiles.Length];
            const string symbols = ".#^pGgE";
            for (int c = 0; c < g.Length; c++) g[c] = symbols[(int)Tiles[c]];
            foreach (int c in Fruits) g[c] = 'o';
            foreach (int c in Sours) g[c] = 'x';
            foreach (int c in Fragiles) g[c] = '=';
            foreach (int c in Crates) g[c] = 'B';
            for (int i = 0; i < Snake.Length; i++) g[Snake[i]] = (char)('1' + i);
            var rows = new string[Height];
            for (int y = 0; y < Height; y++) rows[y] = new string(g, y * Width, Width);
            return rows;
        }

        /// <summary>Left-right mirror image. The rules are symmetric, so par stays the same.</summary>
        public Level Mirrored(string id)
        {
            var rows = ToRows();
            for (int y = 0; y < rows.Length; y++)
            {
                var a = rows[y].ToCharArray();
                Array.Reverse(a);
                rows[y] = new string(a);
            }
            var sb = new StringBuilder(Solution.Length);
            foreach (char ch in Solution) sb.Append(ch == 'L' ? 'R' : ch == 'R' ? 'L' : ch);
            return new Level(id, rows) { Par = Par, Solution = sb.ToString() };
        }
    }

    public static class Moves
    {
        private const string Letters = "URDL";
        public static char ToChar(Dir d) { return Letters[(int)d]; }

        public static Dir FromChar(char c)
        {
            int i = Letters.IndexOf(c);
            if (i < 0) throw new FormatException("Unknown move '" + c + "'");
            return (Dir)i;
        }

        public static string ToText(IEnumerable<Dir> moves)
        {
            var sb = new StringBuilder();
            foreach (var m in moves) sb.Append(ToChar(m));
            return sb.ToString();
        }
    }
}
