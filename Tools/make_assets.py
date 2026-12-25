#!/usr/bin/env python3
"""Draws every picture and synthesises every sound of the game. Needs Pillow, numpy and ffmpeg.
Nothing is downloaded and no font is used. Usage: python3 Tools/make_assets.py [art] [audio]"""
import math
import os
import random
import subprocess
import sys

import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ART = os.path.join(ROOT, "Assets", "Resources", "Art")
AUDIO = os.path.join(ROOT, "Assets", "Resources", "Audio")
ICON = os.path.join(ROOT, "Assets", "Icon")
INK = (42, 34, 51, 255)
WHITE = (255, 255, 255, 255)
GOLD = (255, 201, 60, 255)
SNAKE = (255, 203, 61, 255)
K = 4  # everything is drawn four times larger, then reduced


class Pic:
    """A square picture with coordinates from 0 to 100."""

    def __init__(self, size=128, w=100.0, h=100.0, back=(0, 0, 0, 0)):
        self.s = size * K / w
        self.out = (size, round(size * h / w))
        self.im = Image.new("RGBA", (self.out[0] * K, self.out[1] * K), back)
        self.d = ImageDraw.Draw(self.im)

    def p(self, pts):
        return [(x * self.s, y * self.s) for x, y in pts]

    def poly(self, pts, c):
        self.d.polygon(self.p(pts), fill=c)

    def circle(self, x, y, r, c):
        s = self.s
        self.d.ellipse([(x - r) * s, (y - r) * s, (x + r) * s, (y + r) * s], fill=c)

    def oval(self, x0, y0, x1, y1, c):
        s = self.s
        self.d.ellipse([x0 * s, y0 * s, x1 * s, y1 * s], fill=c)

    def box(self, x0, y0, x1, y1, r, c, corners=None):
        s = self.s
        self.d.rounded_rectangle([x0 * s, y0 * s, x1 * s - 1, y1 * s - 1], r * s, fill=c, corners=corners)

    def line(self, pts, w, c):
        self.d.line(self.p(pts), fill=c, width=round(w * self.s), joint="curve")
        for x, y in (pts[0], pts[-1]):
            self.circle(x, y, w / 2, c)

    def arc(self, x, y, r, a0, a1, w, c):
        n = 40
        self.line([(x + r * math.cos(math.radians(a0 + (a1 - a0) * i / n)),
                    y + r * math.sin(math.radians(a0 + (a1 - a0) * i / n))) for i in range(n + 1)], w, c)

    def paste(self, other):
        self.im.alpha_composite(other)
        self.d = ImageDraw.Draw(self.im)

    def small(self):
        # Premultiplied, so that no dark edge appears around the shapes.
        a = self.im.getchannel("A")
        rgb = [ImageChops.multiply(self.im.getchannel(c), a).resize(self.out, Image.BOX) for c in "RGB"]
        sa = a.resize(self.out, Image.BOX)
        arr = np.stack([np.asarray(x, np.float32) for x in rgb], -1)
        al = np.asarray(sa, np.float32)[..., None]
        col = np.where(al > 0, arr * 255 / np.maximum(al, 1), 255)
        return Image.fromarray(np.concatenate([np.clip(col, 0, 255), al], -1).astype(np.uint8), "RGBA")

    def save(self, name, folder=ART):
        self.small().save(os.path.join(folder, name + ".png"))


def grey(v, a=255):
    return (v, v, v, a)


def star_points(cx, cy, r, inner=0.5, n=5):
    return [(cx + (r if i % 2 == 0 else r * inner) * math.sin(math.pi * i / n),
             cy - (r if i % 2 == 0 else r * inner) * math.cos(math.pi * i / n)) for i in range(2 * n)]


# ------------------------------------------------------------------ board

def walls():
    """wall_0..15: bits 1 up, 2 right, 4 down, 8 left are set where another wall touches. Grey: the game tints them."""
    for m in range(16):
        up, right, down, left = m & 1, m & 2, m & 4, m & 8
        corners = (not up and not left, not up and not right, not down and not right, not down and not left)
        p = Pic()
        p.box(0, 0, 100, 100, 22, grey(150), corners)
        inner = [0 if left else 6, 0 if up else 6, 100 if right else 94, 100 if down else 90]
        p.box(*inner, 18, grey(225), corners)
        rng = random.Random(m)
        for _ in range(5):
            x, y, r = rng.uniform(22, 78), rng.uniform(30, 78), rng.uniform(4, 8)
            p.box(x - r, y - r * .6, x + r, y + r * .6, 3, grey(rng.choice((205, 242))))
        p.save("wall_%d" % m)


def caps():
    """cap_0..3: the lighter top of a wall. Bit 1: another wall on the right, bit 2: on the left."""
    for m in range(4):
        right, left = m & 1, m & 2
        p = Pic()
        p.box(0, 0, 100, 26, 20, grey(255), (not left, not right, False, False))
        for i in range(5):
            x = i * 20
            p.box(x, 14, x + 20, 36 + (i * 7 + 3) % 11, 9, grey(255))
        p.box(0 if left else 10, 5, 100 if right else 90, 11, 3, (255, 255, 255, 255))
        im = p.small()
        shade = Image.new("L", im.size, 255)
        ImageDraw.Draw(shade).rectangle([0, im.size[1] * 0.2, im.size[0], im.size[1]], fill=226)
        rgb = Image.merge("RGB", [shade] * 3)
        rgb.putalpha(im.getchannel("A"))
        rgb.save(os.path.join(ART, "cap_%d.png" % m))


def spike():
    p = Pic()
    for r, c in ((49, INK), (41, (205, 62, 84, 255))):
        p.poly(star_points(50, 50, r, 0.56, 10), c)
    p.circle(50, 50, 24, (150, 34, 62, 255))
    p.circle(50, 50, 18, (232, 98, 112, 255))
    p.circle(44, 43, 5, (255, 190, 195, 255))
    p.save("spike")


def crate():
    p = Pic()
    p.box(1, 1, 99, 99, 12, INK)
    p.box(6, 6, 94, 94, 8, (150, 94, 48, 255))
    p.box(17, 17, 83, 83, 3, (190, 128, 70, 255))
    for y in (33.5, 50, 66.5):
        p.line([(18, y), (82, y)], 1.6, (140, 86, 44, 255))
    p.line([(22, 78), (78, 22)], 13, (120, 72, 36, 255))
    p.line([(22, 78), (78, 22)], 9, (214, 152, 90, 255))
    for x in (11.5, 88.5):
        for y in (11.5, 88.5):
            p.circle(x, y, 3.2, (255, 220, 150, 255))
    p.save("crate")


def brick():
    p = Pic()
    p.box(1, 1, 99, 99, 14, (92, 76, 66, 255))
    p.box(6, 5, 94, 92, 11, (214, 192, 158, 255))
    p.box(6, 5, 94, 24, 11, (236, 218, 188, 255))
    crack = (92, 76, 66, 255)
    p.line([(30, 5), (38, 26), (28, 44), (44, 60), (38, 92)], 4.5, crack)
    p.line([(44, 60), (66, 52), (74, 66), (94, 62)], 4, crack)
    p.line([(66, 52), (62, 30), (76, 18)], 3.5, crack)
    p.line([(28, 44), (6, 50)], 3.5, crack)
    p.save("brick")


def plate_gate():
    p = Pic()
    p.box(8, 84, 92, 100, 6, INK)
    p.box(16, 76, 84, 94, 7, INK)
    p.box(20, 80, 80, 90, 4, (88, 224, 236, 255))
    p.box(24, 81, 76, 84, 1.5, (210, 252, 255, 255))
    p.save("plate")
    for opened in (False, True):
        p = Pic()
        frame, bar = ((36, 72, 92, 255), (88, 224, 236, 255)) if not opened else ((36, 72, 92, 150), (88, 224, 236, 90))
        if not opened:
            p.box(1, 1, 99, 99, 10, INK)
            p.box(5, 5, 95, 95, 7, frame)
            for x in (20, 40, 60, 80):
                p.box(x - 5.5, 9, x + 5.5, 91, 5, (20, 44, 60, 255))
                p.box(x - 4, 10, x + 4, 90, 4, bar)
            p.box(8, 44, 92, 56, 5, (20, 44, 60, 255))
            p.box(9, 46, 91, 54, 4, (150, 240, 246, 255))
        else:
            for x0, x1 in ((1, 11), (89, 99)):
                p.box(x0, 1, x1, 99, 4, frame)
            for x in (20, 40, 60, 80):
                p.box(x - 4, 1, x + 4, 11, 3, bar)
                p.box(x - 4, 89, x + 4, 99, 3, bar)
        p.save("gate_open" if opened else "gate")


def orb():
    p = Pic()
    p.circle(50, 50, 48, (240, 139, 200, 70))
    p.circle(50, 50, 39, INK)
    p.circle(50, 50, 34, (206, 72, 172, 255))
    p.circle(50, 46, 28, (240, 139, 200, 255))
    for s in (1, -1):  # one arrow up, one arrow down
        x = 50 - 11 * s
        p.poly([(x - 10, 50 - 3 * s), (x + 10, 50 - 3 * s), (x, 50 - 20 * s)], WHITE)
        p.box(x - 3.5, min(50 - 4 * s, 50 + 15 * s), x + 3.5, max(50 - 4 * s, 50 + 15 * s), 2, WHITE)
    p.save("orb")


def exits():
    for name, cols in (("exit", [(74, 40, 160), (123, 92, 255), (176, 150, 255), (240, 232, 255)]),
                       ("exit_closed", [(60, 54, 72), (98, 92, 114), (128, 122, 144), (84, 78, 98)])):
        p = Pic()
        p.circle(50, 50, 48, INK)
        p.circle(50, 50, 43, cols[0] + (255,))
        for arm in range(3):
            pts = []
            for i in range(40):
                a = math.radians(arm * 120 + i * 7.5)
                r = 39 - i * 0.8
                pts.append((50 + r * math.cos(a), 50 + r * math.sin(a)))
            for i, (x, y) in enumerate(pts):
                p.circle(x, y, 6.5 - i * 0.12, cols[1 + (i > 20)] + (255,))
        p.circle(50, 50, 11, cols[3] + (255,))
        if name == "exit_closed":
            p.box(33, 46, 67, 74, 6, INK)
            p.arc(50, 46, 11, 180, 360, 6, INK)
            p.box(37, 50, 63, 70, 3, (190, 184, 204, 255))
            p.circle(50, 60, 4.5, INK)
        p.save(name)


def fruit():
    p = Pic()
    for g, a, b, c in ((0, INK, INK, INK), (5, (214, 48, 72, 255), (232, 67, 90, 255), None)):
        p.oval(8 + g, 26 + g, 62 - g, 92 - g, a)
        p.oval(38 + g, 26 + g, 92 - g, 92 - g, a)
        if c is None:
            p.oval(16, 32, 60, 80, b)
            p.oval(44, 32, 84, 78, b)
    p.line([(50, 38), (53, 14)], 9, INK)
    p.line([(50, 38), (53, 14)], 4, (150, 94, 48, 255))
    for g, c in ((0, INK), (4, (108, 192, 74, 255))):
        p.poly([(54 + g, 22), (66, 7 + g), (90 - g * 1.6, 8 + g * .8), (78, 24 - g)], c)
    p.oval(22, 40, 34, 56, (255, 180, 186, 255))
    p.save("fruit")


def sour():
    p = Pic()
    for x, y in ((32, 62), (66, 64), (50, 40)):
        p.circle(x, y, 27, INK)
    for x, y in ((32, 62), (66, 64), (50, 40)):
        p.circle(x, y, 22, (128, 184, 50, 255))
        p.circle(x - 3, y - 4, 16, (170, 218, 84, 255))
    for x in (41, 59):
        p.circle(x, 46, 3.6, INK)
    p.arc(50, 64, 9, 205, 335, 4, INK)
    p.line([(50, 18), (58, 6)], 7, INK)
    p.save("sour")


def simple():
    p = Pic(); p.circle(50, 50, 49.5, WHITE); p.save("circle")
    p = Pic(16, back=WHITE); p.save("square")
    # Head seen from above, looking to the right.
    p = Pic(192)
    p.oval(6, 5, 98, 95, INK)
    p.oval(12, 11, 92, 89, SNAKE)
    p.oval(20, 18, 74, 60, (255, 221, 112, 255))
    for y in (27, 73):
        p.circle(60, y, 18, INK)
        p.circle(60, y, 14, WHITE)
        p.circle(66, y, 7.5, INK)
        p.circle(68.5, y - 3, 2.6, WHITE)
    for y in (44, 56):
        p.circle(85, y, 2.2, INK)
    p.save("head")
    p = Pic()
    for g, c in ((0, INK), (7, WHITE)):
        p.poly([(10 + g, 32 + g * .8), (46 + g * .3, 32 + g * .8), (46 + g * .3, 6 + g * 2), (96 - g * 1.5, 50), (46 + g * .3, 94 - g * 2), (46 + g * .3, 68 - g * .8), (10 + g, 68 - g * .8)], c)
    p.save("arrow")


# ------------------------------------------------------------------ interface

def interface():
    p = Pic(128); p.box(0, 0, 100, 100, 34, WHITE); p.save("panel")
    p = Pic(128)
    p.box(0, 0, 100, 100, 34, grey(190))
    p.box(0, 0, 100, 93, 33, WHITE)
    p.save("button")
    for name, fill, line in (("star", GOLD, (190, 120, 10, 255)), ("star_empty", (42, 34, 51, 60), (42, 34, 51, 90))):
        p = Pic()
        p.poly(star_points(50, 54, 50, 0.52), line)
        p.poly(star_points(50, 54, 41, 0.52), fill)
        if name == "star":
            p.poly(star_points(47, 49, 22, 0.52), (255, 228, 140, 255))
        p.save(name)

    def icon(name, draw):
        q = Pic(128)
        draw(q)
        q.save("icon_" + name)

    W, N = WHITE, (0, 0, 0, 0)
    icon("play", lambda q: (q.poly([(26, 16), (84, 50), (26, 84)], W), q.line([(26, 16), (84, 50), (26, 84), (26, 16)], 10, W)))
    icon("pause", lambda q: (q.box(20, 14, 42, 86, 8, W), q.box(58, 14, 80, 86, 8, W)))
    icon("back", lambda q: (q.line([(56, 16), (22, 50), (56, 84)], 14, W), q.line([(24, 50), (84, 50)], 14, W)))
    icon("restart", lambda q: (q.arc(50, 52, 32, -20, 250, 12, W), q.poly([(66, 22), (92, 20), (84, 50)], W)))
    icon("undo", lambda q: (q.arc(54, 58, 26, -90, 90, 13, W), q.line([(54, 32), (28, 32)], 13, W), q.line([(54, 84), (30, 84)], 13, W), q.poly([(34, 8), (34, 56), (6, 32)], W)))
    icon("hint", lambda q: (q.circle(50, 38, 29, W), q.box(36, 58, 64, 76, 4, W), q.box(38, 80, 62, 92, 6, W), q.line([(42, 44), (50, 34), (58, 44)], 5, (0, 0, 0, 110))))
    icon("home", lambda q: (q.poly([(50, 10), (94, 50), (6, 50)], W), q.box(20, 46, 80, 88, 5, W), q.box(42, 60, 58, 88, 2, N)))
    icon("levels", lambda q: [q.box(12 + 28 * i, 12 + 28 * j, 32 + 28 * i, 32 + 28 * j, 5, W) for i in range(3) for j in range(3)])
    icon("lock", lambda q: (q.arc(50, 42, 20, 180, 360, 11, W), q.box(18, 42, 82, 90, 9, W), q.circle(50, 62, 8, N), q.box(46, 62, 54, 78, 3, N)))
    icon("check", lambda q: q.line([(16, 54), (40, 78), (84, 24)], 16, W))
    icon("calendar", lambda q: (q.box(12, 18, 88, 90, 9, W), q.box(20, 40, 80, 82, 3, N), q.box(28, 8, 38, 28, 4, W), q.box(62, 8, 72, 28, 4, W), q.poly(star_points(50, 62, 18, .5), W)))
    icon("music", lambda q: (q.oval(12, 66, 42, 90, W), q.oval(54, 58, 84, 82, W), q.box(34, 18, 42, 78, 2, W), q.box(76, 10, 84, 70, 2, W), q.poly([(34, 18), (84, 10), (84, 28), (34, 36)], W)))
    icon("sound", lambda q: (q.box(8, 36, 30, 64, 4, W), q.poly([(24, 40), (52, 14), (52, 86), (24, 60)], W), q.arc(52, 50, 18, -45, 45, 8, W), q.arc(52, 50, 34, -45, 45, 8, W)))
    icon("pad", lambda q: (q.box(36, 8, 64, 92, 8, W), q.box(8, 36, 92, 64, 8, W), q.circle(50, 50, 9, N)))

    def gear(q):
        for i in range(8):
            a = math.pi * i / 4
            q.line([(50, 50), (50 + 38 * math.cos(a), 50 + 38 * math.sin(a))], 15, W)
        q.circle(50, 50, 31, W)
        q.circle(50, 50, 13, N)
    icon("settings", gear)


# Hand made letters: polylines in a box 4 wide and 6 high.
LETTERS = {
    "E": [[(4, 0), (0, 0), (0, 6), (4, 6)], [(0, 3), (3.2, 3)]],
    "N": [[(0, 6), (0, 0), (4, 6), (4, 0)]],
    "I": [[(0, 0), (0, 6)]],
    "G": [[(4, 1), (3, 0), (1, 0), (0, 1), (0, 5), (1, 6), (3, 6), (4, 5), (4, 3.2), (2.4, 3.2)]],
    "M": [[(0, 6), (0, 0), (2.4, 3.4), (4.8, 0), (4.8, 6)]],
    "A": [[(0, 6), (0, 1.4), (1.2, 0), (2.8, 0), (4, 1.4), (4, 6)], [(0, 3.7), (4, 3.7)]],
    "S": [[(4, .8), (3, 0), (1, 0), (0, 1), (0, 2), (1, 3), (3, 3), (4, 4), (4, 5), (3, 6), (1, 6), (0, 5.2)]],
    "K": [[(0, 0), (0, 6)], [(4, 0), (.2, 3.2), (4, 6)]],
}


def word(p, text, cx, top, unit, w, color, dx=0.0, dy=0.0):
    widths = [max(x for l in LETTERS[c] for x, _ in l) for c in text]
    gap = 1.9
    x = cx - (sum(widths) + gap * (len(text) - 1)) * unit / 2
    for c, wd in zip(text, widths):
        for l in LETTERS[c]:
            p.line([(x + a * unit + dx, top + b * unit + dy) for a, b in l], w, color)
        x += (wd + gap) * unit


def snake_shape(p, pts, w0, w1, step=0.25):
    """The body along a line of points, drawn from the tail to the head."""
    dense = []
    for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
        n = max(1, int(math.hypot(x1 - x0, y1 - y0) / step))
        dense += [(x0 + (x1 - x0) * i / n, y0 + (y1 - y0) * i / n) for i in range(n)]
    n = len(dense)
    for extra, dark in ((w0 * .09, True), (0, False)):
        for i in range(n - 1, -1, -1):
            r = (w0 + (w1 - w0) * i / n) / 2 + extra
            p.circle(*dense[i], r, INK if dark else (SNAKE if i // max(1, n // 11) % 2 == 0 else (255, 172, 32, 255)))


def head_at(p, x, y, size, angle):
    head = Image.open(os.path.join(ART, "head.png")).convert("RGBA")
    n = round(size * p.s)
    head = head.resize((n, n), Image.LANCZOS).rotate(angle, Image.BICUBIC, expand=True)
    layer = Image.new("RGBA", p.im.size, (0, 0, 0, 0))
    layer.paste(head, (round(x * p.s - head.width / 2), round(y * p.s - head.height / 2)))
    p.paste(layer)


def curve(f, n=160):
    return [f(i / n) for i in range(n + 1)]


def logo():
    p = Pic(1024, 100, 74)
    word(p, "ENIGMA", 50, 4, 2.7, 6.4, INK, 0, 1)
    word(p, "ENIGMA", 50, 4, 2.7, 3.4, WHITE)
    word(p, "SNAKE", 50, 27, 2.7, 6.4, INK, 0, 1)
    word(p, "SNAKE", 50, 27, 2.7, 3.4, GOLD)
    body = curve(lambda t: (84 - 72 * t, 60 + 5.5 * math.sin(t * 13 + 1.6) * (1 - .3 * t)))
    snake_shape(p, body, 9.5, 5)
    head_at(p, body[0][0] + 2, body[0][1], 13, 10)
    p.save("logo")


def app_icon():
    def back(p):
        for y in range(100):
            t = y / 99
            c = tuple(round(a + (b - a) * t) for a, b in zip((104, 78, 214), (44, 30, 104)))
            p.d.rectangle([0, y * p.s, p.im.width, (y + 1) * p.s], fill=c + (255,))
        for i in range(5):
            for j in range(5):
                if (i + j) % 2 == 0:
                    layer = Image.new("RGBA", p.im.size, (0, 0, 0, 0))
                    s = p.s
                    ImageDraw.Draw(layer).rectangle([i * 20 * s, j * 20 * s, (i + 1) * 20 * s, (j + 1) * 20 * s], fill=(255, 255, 255, 12))
                    p.paste(layer)

    def front(p, k):
        # The snake is curled like a question mark; the fruit is the dot.
        def at(x, y):
            return 50 + (x - 50) * k, 50 + (y - 50) * k
        pts = [at(50 + 21 * math.cos(math.radians(a)), 36 + 19 * math.sin(math.radians(a))) for a in range(190, 401, 4)]
        end = pts[-1]
        pts += [(end[0] + (at(50, 68)[0] - end[0]) * t ** .6, end[1] + (at(50, 68)[1] - end[1]) * t ** 1.3) for t in [i / 12 for i in range(1, 13)]]
        snake_shape(p, pts, 15 * k, 10 * k, .4)
        head_at(p, pts[0][0], pts[0][1] + 2 * k, 23 * k, -80)
        apple = Image.open(os.path.join(ART, "fruit.png")).convert("RGBA")
        n = round(21 * k * p.s)
        layer = Image.new("RGBA", p.im.size, (0, 0, 0, 0))
        x, y = at(50, 86)
        layer.paste(apple.resize((n, n), Image.LANCZOS), (round(x * p.s - n / 2), round(y * p.s - n / 2)))
        p.paste(layer)

    p = Pic(512); back(p); front(p, 0.98); p.small().convert("RGB").save(os.path.join(ICON, "icon.png"))
    p = Pic(432); back(p); p.small().convert("RGB").save(os.path.join(ICON, "icon_background.png"))
    p = Pic(432); front(p, 0.7); p.save("icon_foreground", ICON)


# Keep in step with Theme.cs: sky, two colours of hills, light.
THEMES = [
    ((143, 211, 244), (126, 200, 120), (92, 170, 92), (255, 250, 215)),
    ((59, 44, 90), (78, 56, 118), (46, 32, 76), (190, 150, 240)),
    ((246, 215, 160), (226, 172, 108), (196, 134, 78), (255, 246, 220)),
    ((207, 232, 176), (150, 196, 120), (104, 160, 96), (255, 255, 230)),
    ((232, 180, 138), (200, 138, 104), (156, 102, 84), (255, 232, 190)),
    ((36, 56, 77), (48, 78, 102), (28, 44, 62), (110, 210, 224)),
    ((27, 28, 70), (52, 46, 110), (24, 22, 58), (240, 170, 220)),
    ((42, 36, 48), (64, 54, 68), (30, 26, 36), (242, 182, 50)),
]


def backgrounds():
    w, h = 1080, 2400
    for i, (sky, far, near, light) in enumerate(THEMES):
        rng = random.Random(100 + i)
        ramp = np.linspace(0, 1, h)[:, None]
        top = np.array(sky, np.float32)
        low = top * .72 + np.array(light, np.float32) * .28
        rows = (top + (low - top) * ramp).astype(np.uint8)
        im = Image.fromarray(np.broadcast_to(rows[:, None, :], (h, w, 3)).copy(), "RGB")
        layer = Image.new("RGBA", (w, h), (0, 0, 0, 0))
        d = ImageDraw.Draw(layer)
        if i in (1, 6, 7):  # night: stars
            for _ in range(130):
                x, y, r = rng.uniform(0, w), rng.uniform(0, h * .8), rng.choice((2, 3, 3, 5))
                d.ellipse([x - r, y - r, x + r, y + r], fill=light + (rng.randint(60, 170),))
        elif i == 5:  # wheels
            for _ in range(7):
                x, y, r = rng.uniform(0, w), rng.uniform(0, h * .8), rng.uniform(80, 220)
                for a in range(12):
                    q = a * math.pi / 6
                    d.line([(x, y), (x + r * 1.15 * math.cos(q), y + r * 1.15 * math.sin(q))], fill=far + (120,), width=round(r * .2))
                d.ellipse([x - r, y - r, x + r, y + r], fill=far + (120,))
                d.ellipse([x - r * .55, y - r * .55, x + r * .55, y + r * .55], fill=sky + (255,))
        else:  # clouds
            for _ in range(7):
                x, y, s = rng.uniform(0, w), rng.uniform(80, h * .7), rng.uniform(.6, 1.4)
                for dx, dy, r in ((-90, 10, 50), (-30, -15, 70), (45, -5, 60), (100, 15, 42)):
                    d.ellipse([x + (dx - r) * s, y + (dy - r) * s, x + (dx + r) * s, y + (dy + r) * s], fill=light + (90,))
        im.paste(layer, (0, 0), layer)
        d = ImageDraw.Draw(im)
        for color, base, amp in ((far, .74, 90), (near, .86, 70)):
            f1, f2 = rng.uniform(.004, .007), rng.uniform(.012, .018)
            ph = rng.uniform(0, 6)
            pts = [(x, h * base + amp * math.sin(x * f1 + ph) + amp * .3 * math.sin(x * f2 + ph * 2)) for x in range(0, w + 8, 8)]
            d.polygon(pts + [(w, h), (0, h)], fill=color)
        im.save(os.path.join(ART, "bg_%d.png" % (i + 1)))


# ------------------------------------------------------------------ sound

RATE = 44100


def t_axis(sec):
    return np.arange(int(sec * RATE)) / RATE


def env(n, attack=.005, curve_=4.0):
    t = np.arange(n) / n
    return np.minimum(1, np.arange(n) / (attack * RATE)) * np.exp(-curve_ * t) * np.minimum(1, (1 - t) * 20)


def glide(f0, f1, sec, shape="sine", decay=4.0):
    t = t_axis(sec)
    f = f0 * (f1 / f0) ** (t / sec)
    ph = 2 * np.pi * np.cumsum(f) / RATE
    s = np.sin(ph)
    if shape == "soft":
        s = s + .35 * np.sin(2 * ph) + .15 * np.sin(3 * ph)
    elif shape == "square":
        s = np.tanh(4 * s) * .6
    return s * env(len(s), curve_=decay)


def noise(sec, low, high, seed, decay=5.0):
    n = int(sec * RATE)
    spec = np.fft.rfft(np.random.default_rng(seed).standard_normal(n))
    f = np.fft.rfftfreq(n, 1 / RATE)
    spec *= (f > low) & (f < high)
    s = np.fft.irfft(spec, n)
    return s / (np.abs(s).max() + 1e-9) * env(n, .002, decay)


def mix(*parts):
    """parts: (start in seconds, volume, signal)"""
    n = max(int(a * RATE) + len(s) for a, _, s in parts)
    out = np.zeros(n)
    for a, v, s in parts:
        i = int(a * RATE)
        out[i:i + len(s)] += v * s
    return out


def write(name, s, peak=.8):
    s = s / (np.abs(s).max() + 1e-9) * peak
    raw = (s * 32767).astype("<i2").tobytes()
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "s16le", "-ar", str(RATE), "-ac", "1", "-i", "-",
                    "-c:a", "libvorbis", "-q:a", "4", "-map_metadata", "-1", os.path.join(AUDIO, name + ".ogg")], input=raw, check=True)


def note(n):
    return 440 * 2 ** ((n - 69) / 12)


def pluck(n, sec=.5, bright=.4):
    t = t_axis(sec)
    f = note(n)
    s = sum(bright ** k * np.sin(2 * np.pi * f * (k + 1) * t) * np.exp(-t * (4 + 3 * k)) for k in range(5))
    return s * np.minimum(1, t * 300) * np.minimum(1, (sec - t) * 40)


def sounds():
    write("move", glide(300, 380, .07, "soft", 5), .5)
    write("blocked", mix((0, 1, glide(170, 120, .1, "soft"))), .5)
    write("push", mix((0, .7, noise(.16, 100, 900, 1, 4)), (0, .5, glide(130, 100, .16, "soft"))), .7)
    write("eat", mix((0, .8, glide(420, 900, .1, "soft")), (.08, .8, glide(700, 1300, .13, "soft")), (0, .3, noise(.05, 1500, 6000, 2))), .8)
    write("sour", mix((0, .8, glide(800, 380, .2, "square", 3)), (.12, .5, glide(420, 260, .2, "square", 3))), .6)
    write("land", mix((0, 1, glide(150, 60, .14, "soft", 5)), (0, .3, noise(.08, 100, 1200, 3))), .7)
    write("break", mix(*[(i * .035, .8 - i * .1, noise(.12, 300 + 200 * i, 5000, 10 + i, 7)) for i in range(5)]), .7)
    write("flip", mix((0, .7, glide(200, 1100, .35, "soft", 2)), (.05, .4, glide(300, 1650, .35, "sine", 2))), .6)
    write("gate", mix((0, .6, glide(240, 240, .08, "square")), (.09, .6, glide(320, 320, .12, "square")), (0, .3, noise(.2, 200, 1500, 4))), .55)
    write("die", mix((0, .9, glide(520, 110, .4, "square", 2.5)), (0, .3, noise(.15, 200, 2500, 5))), .65)
    write("undo", glide(620, 400, .09, "soft", 4), .5)
    write("click", mix((0, 1, glide(700, 560, .045, "soft", 4))), .5)
    write("hint", mix(*[(i * .07, .6, pluck(n, .5)) for i, n in enumerate((76, 83, 88))]), .6)
    write("star", mix((0, .8, pluck(88, .5)), (.05, .5, pluck(95, .5))), .6)
    write("win", mix(*[(i * .09, .6, pluck(n, .9)) for i, n in enumerate((60, 64, 67, 72, 76, 79))], (.54, .5, pluck(84, 1.2)), (.54, .4, pluck(76, 1.2))), .8)


def music(name, tempo, chords, scale, seed, bright, bars):
    """A quiet loop: bass, broken chords and a sparse tune. Tails wrap around, so the loop has no seam."""
    rng = random.Random(seed)
    beat = 60 / tempo
    n = int(bars * 4 * beat * RATE)
    out = np.zeros(n)

    def put(at, vol, s):
        i = int(at * beat * RATE) % n
        idx = (i + np.arange(len(s))) % n
        np.add.at(out, idx, vol * s)

    motif = [(rng.choice(scale), rng.choice((.5, 1, 1, 1.5, 2))) for _ in range(6)]
    for b in range(bars):
        root, kind = chords[b % len(chords)]
        tones = [root, root + kind, root + 7, root + 12]
        put(b * 4, .5, pluck(root - 12, 1.8, .25))
        put(b * 4 + 2.5, .3, pluck(root - 5, 1.2, .25))
        for k, j in enumerate((0, 2, 1, 3, 2, 1, 3, 2)):
            put(b * 4 + k * .5, .2, pluck(tones[j] + 12, .8, bright))
        if b % 4 != 3:
            at = b * 4 + (0 if b % 2 == 0 else 1)
            for deg, length in motif[(b % 2) * 3:(b % 2) * 3 + 3]:
                near = min((x for x in scale), key=lambda x: (min(abs((x - c) % 12) for c in tones), abs(x - deg)))
                put(at, .34, pluck(24 + (near if rng.random() < .5 else deg), 1.3, bright))
                at += length
    echo = np.roll(out, int(beat * .75 * RATE)) * .3 + np.roll(out, int(beat * 1.5 * RATE)) * .12
    write(name, out + echo, .7)


def all_music():
    major = [48, 50, 52, 55, 57, 60, 62]
    minor = [45, 48, 50, 52, 55, 57, 60]
    music("music_menu", 92, [(48, 4), (57, 3), (53, 4), (55, 4)], major, 5, .35, 16)
    music("music_play", 84, [(53, 4), (48, 4), (50, 3), (55, 4), (53, 4), (57, 3), (50, 3), (48, 4)], major, 11, .25, 16)
    music("music_deep", 76, [(45, 3), (53, 4), (50, 3), (52, 3)], minor, 23, .3, 16)


def main():
    what = sys.argv[1:] or ["art", "audio"]
    for folder in (ART, AUDIO, ICON):
        os.makedirs(folder, exist_ok=True)
    if "art" in what:
        for f in (walls, caps, spike, crate, brick, plate_gate, orb, exits, fruit, sour, simple, interface, logo, app_icon, backgrounds):
            f()
    if "audio" in what:
        sounds()
        all_music()


if __name__ == "__main__":
    main()
