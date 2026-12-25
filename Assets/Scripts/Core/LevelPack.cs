using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace EnigmaSnake.Core
{
    /// <summary>Reads and writes level files: "@ id par solution", then the rows, then a blank line. '//' starts a comment.</summary>
    public static class LevelPack
    {
        public static List<Level> Parse(string text)
        {
            var levels = new List<Level>();
            string header = null;
            var rows = new List<string>();
            foreach (var raw in (text ?? "").Split('\n'))
            {
                string line = raw.Trim();
                if (line.StartsWith("//", StringComparison.Ordinal)) continue;
                if (line.Length == 0 || line[0] == '@')
                {
                    Flush(levels, ref header, rows);
                    if (line.Length > 0) header = line;
                }
                else rows.Add(line);
            }
            Flush(levels, ref header, rows);
            return levels;
        }

        private static void Flush(List<Level> levels, ref string header, List<string> rows)
        {
            if (header != null)
            {
                var parts = header.Substring(1).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length != 3) throw new FormatException("Bad level header: " + header);
                levels.Add(new Level(parts[0], rows)
                {
                    Par = int.Parse(parts[1], CultureInfo.InvariantCulture),
                    Solution = parts[2]
                });
            }
            else if (rows.Count > 0) throw new FormatException("Rows without a header: " + rows[0]);
            header = null;
            rows.Clear();
        }

        public static string Write(IEnumerable<Level> levels, string comment)
        {
            var sb = new StringBuilder("// " + comment + "\n\n");
            foreach (var l in levels)
            {
                sb.Append("@ ").Append(l.Id).Append(' ').Append(l.Par.ToString(CultureInfo.InvariantCulture)).Append(' ').Append(l.Solution).Append('\n');
                foreach (var row in l.ToRows()) sb.Append(row).Append('\n');
                sb.Append('\n');
            }
            return sb.ToString();
        }
    }
}
