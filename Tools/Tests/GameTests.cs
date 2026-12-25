using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using EnigmaSnake.Core;
using Xunit;

namespace EnigmaSnake.Tests
{
    public class GameTests
    {
        private static List<Level> Read(string name)
        {
            return LevelPack.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Levels", name)));
        }

        private static readonly List<Level> Levels = Read("levels.txt");
        private static readonly List<Level> Dailies = Read("daily.txt");

        [Fact]
        public void PackIsComplete()
        {
            Assert.Equal(96, Levels.Count);
            Assert.Equal(183, Dailies.Count);
            Assert.Equal(279, Levels.Concat(Dailies).Select(l => string.Join("\n", l.ToRows())).Distinct().Count());
            for (int i = 0; i < Levels.Count; i++) Assert.Equal((i / 12 + 1) + "-" + (i % 12 + 1), Levels[i].Id);
            Assert.All(Levels.Concat(Dailies), l => Assert.True(l.Width <= 10 && l.Height <= 10));
        }

        [Fact]
        public void EveryLevelIsSolvableAndParIsTheProvenMinimum()
        {
            Parallel.ForEach(Levels.Concat(Dailies), l =>
            {
                Assert.True(Rules.IsSettled(l, State.Start(l)), l.Id);
                var r = new Solver(l).Solve(State.Start(l));
                Assert.True(r.Status == SolveStatus.Solved, l.Id);
                Assert.True(r.Path.Count == l.Par, l.Id);
            });
        }

        [Fact]
        public void StoredSolutionsWinInTheGameAndMirrored()
        {
            foreach (var l in Levels.Concat(Dailies).Concat(Dailies.Select(d => d.Mirrored("m"))))
            {
                var g = new GameSession(l);
                foreach (char c in l.Solution)
                {
                    Assert.False(g.Current.Won, l.Id);
                    var ev = g.Move(Moves.FromChar(c));
                    Assert.True(ev != StepEvents.None && !ev.HasFlag(StepEvents.Died), l.Id);
                }
                Assert.True(g.Current.Won, l.Id);
                Assert.Equal(l.Par, g.MoveCount);
            }
        }

        [Fact]
        public void EachWorldIntroducesItsMechanic()
        {
            var needs = new Func<Level, bool>[]
            {
                l => l.Fruits.Length > 0, l => l.Has(Tile.Spike), l => l.Crates.Length > 0, l => l.Sours.Length > 0,
                l => l.Fragiles.Length > 0, l => l.Has(Tile.Gate) && l.Plates.Length > 0, l => l.Has(Tile.Orb)
            };
            for (int w = 1; w < needs.Length; w++)
                for (int i = 0; i < 12; i++)
                {
                    Assert.True(needs[w](Levels[w * 12 + i]), Levels[w * 12 + i].Id);
                    for (int later = w + 1; later < needs.Length; later++)
                        Assert.False(needs[later](Levels[w * 12 + i]), Levels[w * 12 + i].Id);
                }
        }

        [Fact]
        public void PackedStateSurvivesARoundTrip()
        {
            var rng = new Random(1);
            foreach (var l in Levels)
            {
                var s = State.Start(l);
                for (int i = 0; i < 200; i++)
                {
                    var n = s.Clone();
                    if (Rules.Step(l, n, (Dir)rng.Next(4)) == StepEvents.None || n.Dead || n.Won) continue;
                    s = n;
                    var k = StateKey.Pack(l, s);
                    var back = s.Clone();
                    k.Unpack(l, back);
                    Assert.Equal(k, StateKey.Pack(l, back));
                    Assert.Equal(s.Body.Take(s.Length), back.Body.Take(back.Length));
                }
            }
        }

        [Fact]
        public void HintsAlwaysLeadToTheExitEvenFromADeadEnd()
        {
            int deadEnds = 0;
            Parallel.ForEach(Levels, (l, _, index) =>
            {
                var rng = new Random((int)index);
                var g = new GameSession(l);
                for (int i = 0; i < 40 && !g.Current.Won; i++) g.Move((Dir)rng.Next(4));
                if (g.Current.Won) return;
                var h = HintFinder.Find(l, g.Snapshot());
                Assert.NotNull(h);
                if (h.Undo > 0) System.Threading.Interlocked.Increment(ref deadEnds);
                for (int i = 0; i < h.Undo; i++) Assert.True(g.Undo());
                foreach (var d in h.Path) g.Move(d);
                Assert.True(g.Current.Won, l.Id);
            });
            Assert.True(deadEnds > 0);
        }

        [Fact]
        public void UnsolvableLevelIsRecognised()
        {
            var l = new Level("t", new[] { "E#...", "##...", ".321.", "#####" });
            Assert.Equal(SolveStatus.Unsolvable, new Solver(l).Solve(State.Start(l)).Status);
        }

        [Fact]
        public void UndoRestartAndDeath()
        {
            var l = new Level("t", new[] { "E...", "21..", "##.." });
            var g = new GameSession(l);
            var start = StateKey.Pack(l, g.Current);
            Assert.False(g.Undo());
            g.Move(Dir.Right);
            var one = StateKey.Pack(l, g.Current);
            Assert.True(g.Move(Dir.Right).HasFlag(StepEvents.Died));
            Assert.Equal(one, StateKey.Pack(l, g.Current));
            Assert.Equal(1, g.MoveCount);
            Assert.True(g.Undo());
            Assert.Equal(start, StateKey.Pack(l, g.Current));
            g.Replay("RRX");
            Assert.Equal("R", g.PlayedText);
            g.Restart();
            Assert.Equal(0, g.MoveCount);
            Assert.Equal(start, StateKey.Pack(l, g.Current));
        }

        [Fact]
        public void UnlockingNeverBlocksThePlayer()
        {
            var c = new Campaign(Levels);
            var p = new Progress();
            Assert.True(c.LevelOpen(p, 0) && c.LevelOpen(p, 2) && !c.LevelOpen(p, 3) && !c.WorldOpen(p, 1));
            // Someone who never manages the hardest four of each world still reaches the last world.
            for (int w = 0; w < 8; w++)
                for (int i = 0; i < 8; i++)
                {
                    Assert.True(c.LevelOpen(p, w * 12 + i));
                    p.RecordLevel(Levels[w * 12 + i].Id, 99, 10, false);
                }
            Assert.Equal(64, c.TotalSolved(p));
            Assert.Equal(8, c.NextToPlay(p));
            foreach (var l in Levels) p.RecordLevel(l.Id, l.Par, l.Par, false);
            Assert.Equal(-1, c.NextToPlay(p));
            Assert.Equal(288, c.TotalStars(p));
        }

        [Fact]
        public void StarsAndHints()
        {
            Assert.Equal(3, Progress.StarsFor(10, 10, false));
            Assert.Equal(2, Progress.StarsFor(10, 10, true));
            Assert.Equal(2, Progress.StarsFor(12, 10, false));
            Assert.Equal(1, Progress.StarsFor(13, 10, false));
            var p = new Progress();
            Assert.False(p.RecordLevel("a", 14, 10, false));
            Assert.True(p.RecordLevel("a", 10, 10, false));
            Assert.False(p.RecordLevel("a", 10, 10, false));
            p.RecordLevel("a", 20, 10, false);
            Assert.Equal(3, p.Stars("a"));
            Assert.Equal(10, p.Best("a"));
            Assert.Equal(6, p.Hints);
            for (int i = 0; i < 6; i++) Assert.True(p.UseHint());
            Assert.False(p.UseHint());
        }

        [Fact]
        public void SaveRoundTripAndDamage()
        {
            var p = new Progress { Music = false, Pad = true, Hints = 7 };
            p.RecordLevel("3-4", 12, 10, false);
            p.RecordDaily(700);
            p.MarkTip("crate");
            p.ResumeId = "3-5";
            p.ResumeMoves = "RRU";
            var q = Progress.Load(p.Save());
            Assert.Equal(p.Save(), q.Save());
            Assert.True(!q.Music && q.Sounds && q.Pad && q.TipSeen("crate") && q.DailyDone(700));
            Assert.Equal("3-5 RRU", q.ResumeId + " " + q.ResumeMoves);
            Assert.Null(Progress.Load(p.Save().Substring(0, 60)));
            Assert.Null(Progress.Load("rubbish"));
            Assert.Null(Progress.Load(""));
            q.ResetLevels();
            Assert.True(q.Stars("3-4") == 0 && !q.Music);
        }

        [Fact]
        public void DailyPuzzle()
        {
            int today = Daily.DayNumber(new DateTime(2027, 2, 28, 23, 59, 0));
            Assert.Equal(today + 1, Daily.DayNumber(new DateTime(2027, 3, 1)));
            Assert.Equal(new DateTime(2027, 2, 28), Daily.DateOf(today));
            var seen = new HashSet<string>();
            for (int d = 0; d < 366; d++) seen.Add(string.Join("\n", Daily.Pick(Dailies, today + d).ToRows()));
            Assert.Equal(366, seen.Count);
            Assert.NotNull(Daily.Pick(Dailies, -5));
            var p = new Progress();
            p.RecordDaily(today - 1);
            p.RecordDaily(today - 2);
            Assert.Equal(2, p.Streak(today));
            p.RecordDaily(today);
            Assert.Equal(3, p.Streak(today));
            Assert.Equal(0, p.Streak(today + 2));
        }
    }
}
