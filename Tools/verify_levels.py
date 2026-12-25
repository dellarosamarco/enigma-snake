#!/usr/bin/env python3
"""Second opinion on the levels: the rules written again, from the text of docs/GAME.md and not from the C# code.
Plays every stored solution and requires a win on the last move, not before. Usage: python3 Tools/verify_levels.py"""
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
STEP = {"U": (0, -1), "R": (1, 0), "D": (0, 1), "L": (-1, 0)}


class Lost(Exception):
    pass


class Board:
    def __init__(self, rows):
        self.w, self.h = len(rows[0]), len(rows)
        cells = {(x, y): ch for y, row in enumerate(rows) for x, ch in enumerate(row)}

        def every(ch):
            return {p for p, c in cells.items() if c == ch}
        self.wall, self.spike, self.plate, self.gate, self.orb = map(every, "#^pGg")
        self.fruit, self.sour, self.brick = map(every, "ox=")
        self.crates = sorted(every("B"))
        self.exit = every("E").pop()
        self.snake = [p for _, p in sorted((c, p) for p, c in cells.items() if c.isdigit())]
        self.g = 1
        if self.fall():
            raise ValueError("does not start at rest")

    def inside(self, p):
        return 0 <= p[0] < self.w and 0 <= p[1] < self.h

    def closed(self):
        things = set(self.snake) | set(self.crates)
        return set() if self.plate & things else self.gate - things

    def solid(self):
        return self.wall | self.closed() | self.fruit | self.sour | self.brick

    def won(self):
        return not self.fruit and self.snake[0] == self.exit

    def fall(self):
        """Lets things fall. Returns True when something moved."""
        moved = False
        while not self.won():
            # Take away, again and again, whatever touches something still: what is left falls.
            still = self.solid()
            falling = [set(self.snake)] + [{c} for c in self.crates]
            again = True
            while again:
                again = False
                for group in falling:
                    if any((x, y + self.g) in still and (x, y + self.g) not in group for x, y in group):
                        falling.remove(group)
                        still |= group
                        again = True
                        break
            if not falling:
                break
            moved = True
            down = set().union(*falling)
            self.crates = [(x, y + self.g) if (x, y) in down else (x, y) for x, y in self.crates]
            self.crates = [c for c in self.crates if self.inside(c)]
            if self.snake[0] in down:
                self.snake = [(x, y + self.g) for x, y in self.snake]
                if any(not self.inside(p) or p in self.spike for p in self.snake):
                    raise Lost
        return moved

    def loaded(self, g):
        things = set(self.snake) | set(self.crates)
        return {(x, y) for x, y in self.brick if (x, y - g) in things}

    def move(self, m):
        dx, dy = STEP[m]
        x, y = self.snake[0]
        to = (x + dx, y + dy)
        assert self.inside(to), "out of the board"
        assert to not in self.wall | self.spike | self.brick | self.closed(), "blocked"
        assert to not in self.snake[:-1] and (to != self.snake[-1] or len(self.snake) > 2), "own body"
        before, g = self.loaded(self.g), self.g
        if to in self.crates:
            beyond = (to[0] + dx, to[1] + dy)
            assert self.inside(beyond) and beyond not in self.solid() | set(self.snake) | set(self.crates), "crate blocked"
            self.crates[self.crates.index(to)] = beyond
        keep = len(self.snake)
        if to in self.fruit:
            self.fruit.remove(to)
            keep += 1
        elif to in self.sour:
            assert keep > 2, "too short"
            self.sour.remove(to)
            keep -= 1
        self.snake = ([to] + self.snake)[:keep]
        if to in self.orb:
            self.g = -self.g
        self.fall()
        if not self.won():
            gone = (before & self.brick) - self.loaded(g)
            if gone:
                self.brick -= gone
                self.fall()


def main():
    count = 0
    for name in ("levels.txt", "daily.txt"):
        with open(os.path.join(ROOT, "Assets", "Resources", "Levels", name)) as f:
            blocks = f.read().split("@ ")[1:]
        for block in blocks:
            head, *rows = block.split()
            par, solution, rows = int(rows[0]), rows[1], rows[2:]
            try:
                board = Board(rows)
                assert len(solution) == par, "par"
                for i, m in enumerate(solution):
                    assert not board.won(), "already won"
                    board.move(m)
                assert board.won(), "not won"
            except (AssertionError, Lost, ValueError) as e:
                sys.exit("%s %s: %s" % (name, head, repr(e)))
            count += 1
    print("%d levels: every stored solution wins." % count)


if __name__ == "__main__":
    main()
