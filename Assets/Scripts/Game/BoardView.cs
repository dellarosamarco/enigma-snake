using System.Collections;
using System.Collections.Generic;
using EnigmaSnake.Core;
using UnityEngine;

namespace EnigmaSnake
{
    /// <summary>Draws a level with sprites. It only shows states of the core logic and never decides anything.</summary>
    public sealed class BoardView : MonoBehaviour
    {
        private Level level;
        private Theme theme;
        private Transform tiles;
        private Transform things;

        private readonly List<SpriteRenderer> fruits = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> sours = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> fragiles = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> crates = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> gates = new List<SpriteRenderer>();
        private SpriteRenderer exit;
        private SpriteRenderer head;
        private SpriteRenderer hint;
        private Dir? hintDir;

        // One set per part of the body: dark outline, fill, joints towards the next part, spot.
        private readonly List<SpriteRenderer> outline = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> fill = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> outlineJoint = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> fillJoint = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> spots = new List<SpriteRenderer>();
        private readonly Vector2[] points = new Vector2[Level.MaxLength + 1];

        private struct Bit { public SpriteRenderer R; public Vector2 V; public float Life; public float Size; }
        private readonly List<Bit> bits = new List<Bit>();

        private State shown;
        private float shake;
        private Vector3 home;

        public static BoardView Create(Level level, Theme theme)
        {
            var v = new GameObject("Board").AddComponent<BoardView>();
            v.level = level;
            v.theme = theme;
            v.Build();
            return v;
        }

        /// <summary>Fits the board into a rectangle given in world units.</summary>
        public void Fit(Rect area)
        {
            float cell = Mathf.Min(area.width / (level.Width + 0.5f), area.height / (level.Height + 0.5f));
            // Small boards do not get giant cells.
            cell = Mathf.Min(cell, area.width / 7.5f);
            transform.localScale = new Vector3(cell, cell, 1);
            home = new Vector3(area.center.x, area.center.y, 0);
            transform.position = home;
        }

        private Vector2 Pos(int cell)
        {
            return new Vector2(cell % level.Width - (level.Width - 1) / 2f, (level.Height - 1) / 2f - cell / level.Width);
        }

        private static SpriteRenderer Make(Transform parent, string sprite, int order, Color color, Vector2 pos, float size)
        {
            var r = new GameObject(sprite).AddComponent<SpriteRenderer>();
            r.transform.SetParent(parent, false);
            r.transform.localPosition = pos;
            r.transform.localScale = new Vector3(size, size, 1);
            r.sprite = Art.Get(sprite);
            r.color = color;
            r.sortingOrder = order;
            return r;
        }

        private bool Wall(int x, int y)
        {
            return x >= 0 && y >= 0 && x < level.Width && y < level.Height && level.Tiles[y * level.Width + x] == Tile.Wall;
        }

        private void Build()
        {
            tiles = new GameObject("Tiles").transform;
            tiles.SetParent(transform, false);
            things = new GameObject("Things").transform;
            things.SetParent(transform, false);

            // The frame shows where the board ends: the head cannot leave it.
            var frame = Make(tiles, "panel", 1, new Color(1, 1, 1, 0.22f), Vector2.zero, 1);
            frame.drawMode = SpriteDrawMode.Sliced;
            frame.size = new Vector2(level.Width + 0.4f, level.Height + 0.4f);

            for (int c = 0; c < level.Tiles.Length; c++)
            {
                int x = c % level.Width, y = c / level.Width;
                Vector2 p = Pos(c);
                if ((x + y) % 2 == 0) Make(tiles, "square", 2, new Color(1, 1, 1, 0.05f), p, 1);
                switch (level.Tiles[c])
                {
                    case Tile.Wall:
                        int mask = (Wall(x, y - 1) ? 1 : 0) | (Wall(x + 1, y) ? 2 : 0) | (Wall(x, y + 1) ? 4 : 0) | (Wall(x - 1, y) ? 8 : 0);
                        // A hair larger than the cell, so that no gap shows between two tiles.
                        Make(tiles, "wall_" + mask, 5, theme.Wall, p, 1.005f);
                        if ((mask & 1) == 0) Make(tiles, "cap_" + ((mask & 2) / 2 | (mask & 8) / 4), 6, theme.Cap, p, 1.005f);
                        break;
                    case Tile.Spike: Make(tiles, "spike", 7, Color.white, p, 1); break;
                    case Tile.Plate: Make(tiles, "plate", 7, Color.white, p, 1); break;
                    case Tile.Orb: Make(tiles, "orb", 7, Color.white, p, 0.9f); break;
                    case Tile.Gate: gates.Add(Make(tiles, "gate", 8, Color.white, p, 1)); break;
                    case Tile.Exit: exit = Make(tiles, "exit", 7, Color.white, p, 1.1f); break;
                }
            }
            foreach (int c in level.Fruits) fruits.Add(Make(things, "fruit", 12, Color.white, Pos(c), 0.86f));
            foreach (int c in level.Sours) sours.Add(Make(things, "sour", 12, Color.white, Pos(c), 0.86f));
            foreach (int c in level.Fragiles) fragiles.Add(Make(things, "brick", 9, Color.white, Pos(c), 1));
            foreach (int c in level.Crates) crates.Add(Make(things, "crate", 14, Color.white, Pos(c), 0.98f));

            for (int i = 0; i < Level.MaxLength + 1; i++)
            {
                outline.Add(Make(things, "circle", 20, Theme.Ink, Vector2.zero, 1));
                outlineJoint.Add(Make(things, "square", 20, Theme.Ink, Vector2.zero, 1));
                Color c = i % 2 == 0 ? Theme.Snake : Theme.SnakeAlt;
                fill.Add(Make(things, "circle", 22, c, Vector2.zero, 1));
                fillJoint.Add(Make(things, "square", 21, c, Vector2.zero, 1));
                spots.Add(Make(things, "circle", 23, new Color(1, 1, 1, 0.35f), Vector2.zero, 0.2f));
            }
            head = Make(things, "head", 25, Color.white, Vector2.zero, 1.05f);
            hint = Make(things, "arrow", 40, Color.white, Vector2.zero, 0.7f);
            hint.enabled = false;
        }

        public void Show(State s) { Show(s, s, 1); }

        /// <summary>Shows the moment between two states that follow each other.</summary>
        public void Show(State a, State b, float t)
        {
            shown = b;
            for (int i = 0; i < fruits.Count; i++) fruits[i].enabled = (b.Fruits >> i & 1) != 0;
            for (int i = 0; i < sours.Count; i++) sours[i].enabled = (b.Sours >> i & 1) != 0;
            for (int i = 0; i < fragiles.Count; i++) fragiles[i].enabled = (b.Fragiles >> i & 1) != 0;
            for (int i = 0; i < crates.Count; i++)
            {
                bool there = a.Crates[i] >= 0;
                crates[i].enabled = there && (b.Crates[i] >= 0 || t < 1);
                if (!there) continue;
                Vector2 from = Pos(a.Crates[i]);
                Vector2 to = b.Crates[i] >= 0 ? Pos(b.Crates[i]) : from + (b.GravityUp ? Vector2.up : Vector2.down);
                crates[i].transform.localPosition = Vector2.Lerp(from, to, t);
            }
            bool open = Rules.GateOpen(level, b);
            foreach (var g in gates) g.sprite = Art.Get(open ? "gate_open" : "gate");
            exit.sprite = Art.Get(Rules.ExitOpen(b) ? "exit" : "exit_closed");

            // When the snake leaves the board the logic stops at the edge: let the picture fall one more cell.
            Vector2 drop = Vector2.zero;
            if (b.Dead && a != b && a.Body[0] == b.Body[0]) drop = (b.GravityUp ? Vector2.up : Vector2.down) * t;
            for (int i = 0; i < b.Length; i++)
            {
                int from = i < a.Length ? a.Body[i] : a.Body[a.Length - 1];
                points[i] = Vector2.Lerp(Pos(from), Pos(b.Body[i]), t) + drop;
            }
            DrawSnake(b.Length, b.Length > 1 ? Pos(b.Body[0]) - Pos(b.Body[1]) : Vector2.right);
        }

        private static float Thickness(int i, int length)
        {
            return Mathf.Lerp(0.8f, 0.58f, length <= 1 ? 0 : i / (float)(length - 1));
        }

        private void DrawSnake(int length, Vector2 direction)
        {
            const float line = 0.12f;
            for (int i = 0; i < outline.Count; i++)
            {
                bool on = i < length, joint = i < length - 1;
                outline[i].enabled = fill[i].enabled = on;
                spots[i].enabled = on && i > 0;
                outlineJoint[i].enabled = fillJoint[i].enabled = joint;
                if (!on) continue;
                float w = Thickness(i, length);
                Place(outline[i], points[i], w + line);
                Place(fill[i], points[i], w);
                spots[i].transform.localPosition = points[i];
                if (!joint) continue;
                Vector2 d = points[i + 1] - points[i];
                float wj = Thickness(i + 1, length);
                Joint(outlineJoint[i], points[i], d, wj + line);
                Joint(fillJoint[i], points[i], d, wj);
            }
            head.enabled = length > 0;
            if (length == 0) return;
            head.transform.localPosition = points[0];
            head.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        }

        private static void Place(SpriteRenderer r, Vector2 p, float size)
        {
            r.transform.localPosition = p;
            r.transform.localScale = new Vector3(size, size, 1);
        }

        private static void Joint(SpriteRenderer r, Vector2 from, Vector2 d, float width)
        {
            r.transform.localPosition = from + d / 2;
            r.transform.localScale = new Vector3(d.magnitude, width, 1);
            r.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        }

        /// <summary>The snake slides into the portal, part after part.</summary>
        public IEnumerator EnterExit(State s)
        {
            int n = s.Length;
            var path = new Vector2[n];
            for (int i = 0; i < n; i++) path[i] = Pos(s.Body[i]);
            Vector2 dir = path[0] - path[1];
            float duration = Mathf.Min(0.9f, 0.09f * n);
            for (float time = 0; time < duration; time += Time.deltaTime)
            {
                float shift = time / duration * n;
                int visible = 0;
                for (int i = 0; i < n; i++)
                {
                    float at = i - shift;
                    if (at < 0) continue;
                    int k = Mathf.Min(n - 1, (int)at);
                    points[visible++] = Vector2.Lerp(path[k], path[Mathf.Min(n - 1, k + 1)], at - k);
                }
                DrawSnake(visible, dir);
                head.enabled = visible == n;
                exit.transform.localRotation = Quaternion.Euler(0, 0, -shift * 40);
                yield return null;
            }
            DrawSnake(0, dir);
        }

        public void ShowHint(Dir? d) { hintDir = d; }
        public void Shake() { shake = 0.3f; }

        public void Burst(int cell, Color color, int count)
        {
            if (cell < 0) return;
            for (int i = 0; i < count; i++)
            {
                float a = Random.value * Mathf.PI * 2;
                bits.Add(new Bit
                {
                    R = Make(things, "circle", 35, color, Pos(cell), 0.15f),
                    V = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(1f, 3.2f),
                    Life = Random.Range(0.3f, 0.6f),
                    Size = Random.Range(0.1f, 0.24f)
                });
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime, now = Time.time;
            for (int i = bits.Count - 1; i >= 0; i--)
            {
                var b = bits[i];
                b.Life -= dt;
                if (b.Life <= 0)
                {
                    Destroy(b.R.gameObject);
                    bits.RemoveAt(i);
                    continue;
                }
                b.V += Vector2.down * (5 * dt);
                b.R.transform.localPosition += (Vector3)(b.V * dt);
                float s = b.Size * Mathf.Clamp01(b.Life * 4);
                b.R.transform.localScale = new Vector3(s, s, 1);
                bits[i] = b;
            }

            if (shake > 0) shake -= dt;
            Vector2 jolt = shake > 0 ? Random.insideUnitCircle * (shake * 0.35f * transform.localScale.x) : Vector2.zero;
            transform.position = home + (Vector3)jolt;

            for (int i = 0; i < fruits.Count; i++)
                fruits[i].transform.localPosition = Pos(level.Fruits[i]) + new Vector2(0, Mathf.Sin(now * 2.4f + i) * 0.04f);
            if (shown != null && !shown.Won && Rules.ExitOpen(shown)) exit.transform.localRotation = Quaternion.Euler(0, 0, -now * 50 % 360);

            hint.enabled = hintDir != null && shown != null && !shown.Won;
            if (hint.enabled)
            {
                Vector2 d = hintDir == Dir.Up ? Vector2.up : hintDir == Dir.Down ? Vector2.down : hintDir == Dir.Left ? Vector2.left : Vector2.right;
                hint.transform.localPosition = Pos(shown.Head) + d * (0.95f + 0.12f * Mathf.Sin(now * 7));
                hint.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            }
        }
    }
}
