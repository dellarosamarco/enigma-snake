using System.Collections.Generic;
using EnigmaSnake.Core;
using Xunit;

namespace EnigmaSnake.Tests
{
    public class RulesTests
    {
        private static Level L(params string[] rows) { return new Level("t", rows); }

        private static State Play(Level l, string moves, out StepEvents last)
        {
            var s = State.Start(l);
            last = StepEvents.None;
            foreach (char c in moves)
            {
                last = Rules.Step(l, s, Moves.FromChar(c));
                Assert.NotEqual(StepEvents.None, last);
            }
            return s;
        }

        private static void Blocked(Level l, char move)
        {
            var s = State.Start(l);
            var before = StateKey.Pack(l, s);
            Assert.Equal(StepEvents.None, Rules.Step(l, s, Moves.FromChar(move)));
            Assert.Equal(before, StateKey.Pack(l, s));
        }

        [Fact]
        public void WallsNeckBordersAndSpikesBlock()
        {
            Blocked(L("E...", ".21#", "####"), 'R');
            Blocked(L("E...", ".21.", "####"), 'L');
            Blocked(L("E...", "12..", "####"), 'L');
            Blocked(L("E...", ".21^", "####"), 'R');
        }

        [Fact]
        public void HeadMayFollowTheTail()
        {
            var l = L("E...", ".14.", ".23.", "####");
            var s = Play(l, "R", out _);
            Assert.Equal(6, s.Head);
        }

        [Fact]
        public void SnakeFallsOffALedgeAndIsHeldByOnePart()
        {
            var l = L("E....", "321..", "###..", ".....", "#####");
            var s = Play(l, "R", out var ev);
            Assert.False(ev.HasFlag(StepEvents.Fell));
            s = Play(l, "RR", out ev);
            Assert.False(ev.HasFlag(StepEvents.Fell));
            l = L("E....", ".21..", ".##..", ".....", "#####");
            s = Play(l, "RR", out ev);
            Assert.True(ev.HasFlag(StepEvents.Fell));
            Assert.Equal(3 * 5 + 4, s.Head);
        }

        [Fact]
        public void FallingOutOrOnSpikesKills()
        {
            Play(L("E...", "21..", "##.."), "RR", out var ev);
            Assert.True(ev.HasFlag(StepEvents.Died));
            Play(L("E...", "21..", "##..", "...^", "####"), "RR", out ev);
            Assert.True(ev.HasFlag(StepEvents.Died));
        }

        [Fact]
        public void FruitGrowsHoldsAndOpensTheExit()
        {
            var l = L("....", "21Eo", "####");
            var s = Play(l, "RR", out var ev);
            Assert.True(ev.HasFlag(StepEvents.Ate));
            Assert.False(s.Won);
            Assert.Equal(3, s.Length);
            s = Play(L("...E", "21o.", "####"), "RRU", out ev);
            Assert.True(ev.HasFlag(StepEvents.Won));
            var held = L("E..", "21.", "oo.");
            Assert.True(Rules.IsSettled(held, State.Start(held)));
        }

        [Fact]
        public void SourBerryShortens()
        {
            var s = Play(L("E....", "321x.", "#####"), "R", out var ev);
            Assert.True(ev.HasFlag(StepEvents.AteSour));
            Assert.Equal(2, s.Length);
            Blocked(L("E....", ".21x.", "#####"), 'R');
        }

        [Fact]
        public void CratesArePushedFallAndCarry()
        {
            var l = L("E.....", ".21B..", "####..", "......", "######");
            var s = Play(l, "R", out var ev);
            Assert.True(ev.HasFlag(StepEvents.Pushed | StepEvents.Fell));
            Assert.Equal(3 * 6 + 4, s.Crates[0]);
            Blocked(L("E....", "21BB.", "#####"), 'R');
            Blocked(L("E....", "21B#.", "#####"), 'R');
            // lifted by the head, the crate rests on the snake
            s = Play(L("E...", "....", ".B..", ".1..", ".23.", "####"), "U", out ev);
            Assert.Equal(1 * 4 + 1, s.Crates[0]);
        }

        [Fact]
        public void CrateAndSnakeCannotHoldEachOtherInTheAir()
        {
            // The crate lies on the snake, the snake leaves the ledge: both fall.
            var l = L("E.....", ".B....", "321...", "##....", "......", "######");
            var s = Play(l, "RR", out var ev);
            Assert.True(ev.HasFlag(StepEvents.Fell));
            Assert.False(s.Dead);
        }

        [Fact]
        public void CrateOutOfTheBoardIsGone()
        {
            var s = Play(L("E....", ".21B.", ".###."), "R", out _);
            Assert.Equal(-1, s.Crates[0]);
        }

        [Fact]
        public void CrackedBrickBreaksWhenLeft()
        {
            var l = L("E.....", "321...", "=#####");
            var s = Play(l, "R", out var ev);
            Assert.True(ev.HasFlag(StepEvents.Broke));
            Assert.Equal(0, s.Fragiles);
        }

        [Fact]
        public void PlateOpensGate()
        {
            Blocked(L("E.....", ".21G..", "######"), 'R');
            var l = L("E.....", "21pG..", "######");
            var s = Play(l, "RR", out var ev);
            Assert.Equal(6 + 3, s.Head);
            s = Play(l, "RRR", out ev);
            Assert.True(ev.HasFlag(StepEvents.GateChanged));
        }

        [Fact]
        public void OrbTurnsGravity()
        {
            var l = L("####", "....", "E...", "21g.", "####");
            var s = Play(l, "R", out var ev);
            Assert.True(ev.HasFlag(StepEvents.Flipped | StepEvents.Fell));
            Assert.True(s.GravityUp);
            Assert.Equal(1 * 4 + 2, s.Head);
        }

        [Fact]
        public void ExitAlsoCountsWhileFalling()
        {
            Play(L("....", "21..", "##..", "...E", "####"), "RR", out var ev);
            Assert.True(ev.HasFlag(StepEvents.Won));
            Assert.False(ev.HasFlag(StepEvents.Died));
        }

        [Fact]
        public void FramesDescribeTheWholeMove()
        {
            var l = L("E...", "21..", "##..", "....", "####");
            var frames = new List<State>();
            var s = State.Start(l);
            Rules.Step(l, s, Dir.Right, frames);
            Rules.Step(l, s, Dir.Right, frames);
            Assert.Equal(4, frames.Count); // two moves and a fall of two cells
            Assert.Equal(StateKey.Pack(l, s), StateKey.Pack(l, frames[3]));
        }
    }
}
