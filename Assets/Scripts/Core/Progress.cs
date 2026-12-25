using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace EnigmaSnake.Core
{
    /// <summary>Everything that is saved on the phone. Plain text, one "key value" per line.</summary>
    public sealed class Progress
    {
        public const int StartingHints = 5;
        public const int MaxHints = 99;
        private const string Header = "enigma-snake 1";

        private readonly Dictionary<string, int> stars = new Dictionary<string, int>();
        private readonly Dictionary<string, int> best = new Dictionary<string, int>();
        private readonly HashSet<int> dailyDone = new HashSet<int>();
        private readonly HashSet<string> tips = new HashSet<string>();

        public int Hints = StartingHints;
        public bool Music = true;
        public bool Sounds = true;
        public bool Pad;
        public bool EndingSeen;

        /// <summary>Puzzle left half way ("" = none) and the moves played so far, to go on after the app was closed.</summary>
        public string ResumeId = "";
        public string ResumeMoves = "";

        public int Stars(string id) { int v; return stars.TryGetValue(id, out v) ? v : 0; }
        public int Best(string id) { int v; return best.TryGetValue(id, out v) ? v : 0; }

        /// <summary>3 stars for the fewest possible moves, 2 up to 25% more (at least 2 moves), otherwise 1. A hint caps the result at 2.</summary>
        public static int StarsFor(int moves, int par, bool hintUsed)
        {
            int s = moves <= par ? 3 : moves <= par + Math.Max(2, par / 4) ? 2 : 1;
            return hintUsed ? Math.Min(s, 2) : s;
        }

        /// <summary>Records a solved campaign level. Returns true when it earns a new hint (first time with 3 stars).</summary>
        public bool RecordLevel(string id, int moves, int par, bool hintUsed)
        {
            int before = Stars(id), now = StarsFor(moves, par, hintUsed);
            if (now > before) stars[id] = now;
            if (Best(id) == 0 || moves < Best(id)) best[id] = moves;
            return now == 3 && before < 3 && AddHint();
        }

        public bool DailyDone(int day) { return dailyDone.Contains(day); }
        public int DailyCount { get { return dailyDone.Count; } }

        /// <summary>Records a puzzle of the day. Returns true when it earns a new hint (first time for that day).</summary>
        public bool RecordDaily(int day) { return dailyDone.Add(day) && AddHint(); }

        /// <summary>Days in a row up to today, or up to yesterday when today is still to do.</summary>
        public int Streak(int today)
        {
            int d = dailyDone.Contains(today) ? today : today - 1;
            int n = 0;
            while (dailyDone.Contains(d - n)) n++;
            return n;
        }

        private bool AddHint()
        {
            if (Hints >= MaxHints) return false;
            Hints++;
            return true;
        }

        public bool UseHint()
        {
            if (Hints <= 0) return false;
            Hints--;
            return true;
        }

        public bool TipSeen(string tip) { return tips.Contains(tip); }
        public void MarkTip(string tip) { tips.Add(tip); }

        /// <summary>Forgets the levels, not the settings.</summary>
        public void ResetLevels()
        {
            stars.Clear();
            best.Clear();
            dailyDone.Clear();
            tips.Clear();
            ResumeId = ResumeMoves = "";
            Hints = StartingHints;
            EndingSeen = false;
        }

        public string Save()
        {
            var sb = new StringBuilder(Header).Append('\n');
            Line(sb, "hints", Hints);
            Line(sb, "music", Music ? 1 : 0);
            Line(sb, "sounds", Sounds ? 1 : 0);
            Line(sb, "pad", Pad ? 1 : 0);
            Line(sb, "ending", EndingSeen ? 1 : 0);
            foreach (var p in stars) Line(sb, "s:" + p.Key, p.Value);
            foreach (var p in best) Line(sb, "b:" + p.Key, p.Value);
            foreach (int d in dailyDone) Line(sb, "d:" + d.ToString(CultureInfo.InvariantCulture), 1);
            foreach (string t in tips) Line(sb, "t:" + t, 1);
            if (ResumeId.Length > 0 && ResumeMoves.Length > 0) sb.Append("resume:").Append(ResumeId).Append(' ').Append(ResumeMoves).Append('\n');
            sb.Append("end\n");
            return sb.ToString();
        }

        private static void Line(StringBuilder sb, string key, int value)
        {
            sb.Append(key).Append(' ').Append(value.ToString(CultureInfo.InvariantCulture)).Append('\n');
        }

        /// <summary>Returns null when the text is not a complete save, for example after a crash while writing.</summary>
        public static Progress Load(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            var lines = text.Replace("\r", "").Split('\n');
            if (lines[0] != Header || Array.IndexOf(lines, "end") < 0) return null;
            var p = new Progress();
            for (int i = 1; i < lines.Length && lines[i] != "end"; i++)
            {
                int space = lines[i].LastIndexOf(' ');
                int v;
                if (space > 7 && lines[i].StartsWith("resume:", StringComparison.Ordinal))
                {
                    p.ResumeId = lines[i].Substring(7, space - 7);
                    p.ResumeMoves = lines[i].Substring(space + 1);
                    continue;
                }
                if (space <= 0 || !int.TryParse(lines[i].Substring(space + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) continue;
                string key = lines[i].Substring(0, space);
                switch (key)
                {
                    case "hints": p.Hints = Math.Max(0, Math.Min(MaxHints, v)); continue;
                    case "music": p.Music = v != 0; continue;
                    case "sounds": p.Sounds = v != 0; continue;
                    case "pad": p.Pad = v != 0; continue;
                    case "ending": p.EndingSeen = v != 0; continue;
                }
                if (key.Length < 3 || key[1] != ':') continue;
                string rest = key.Substring(2);
                int day;
                switch (key[0])
                {
                    case 's': p.stars[rest] = Math.Max(0, Math.Min(3, v)); break;
                    case 'b': p.best[rest] = Math.Max(0, v); break;
                    case 't': p.tips.Add(rest); break;
                    case 'd':
                        if (int.TryParse(rest, NumberStyles.Integer, CultureInfo.InvariantCulture, out day)) p.dailyDone.Add(day);
                        break;
                }
            }
            return p;
        }
    }
}
