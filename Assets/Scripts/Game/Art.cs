using System.Collections.Generic;
using UnityEngine;

namespace EnigmaSnake
{
    /// <summary>
    /// Sprites from Resources/Art. A missing file is replaced by a simple shape drawn here, so the
    /// game always runs. Every sprite is one unit wide, whatever the size of its file.
    /// </summary>
    public static class Art
    {
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        private static Font font;

        /// <summary>Names of the files that were asked for and not found.</summary>
        public static readonly HashSet<string> Missing = new HashSet<string>();

        public static Font Font
        {
            get
            {
                if (font == null) font = Resources.Load<Font>("Fonts/Main");
                if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }

        public static Sprite Get(string name)
        {
            Sprite s;
            if (Cache.TryGetValue(name, out s) && s != null) return s;
            var tex = Resources.Load<Texture2D>("Art/" + name);
            if (tex == null)
            {
                Missing.Add(name);
                tex = Placeholder(name);
            }
            // Panels and buttons stretch in the middle: their corners take 3/8 of the image.
            float b = name == "panel" || name == "button" ? tex.width * 0.375f : 0f;
            s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width, 0,
                SpriteMeshType.FullRect, new Vector4(b, b, b, b));
            s.name = name;
            Cache[name] = s;
            return s;
        }

        private static Texture2D Placeholder(string name)
        {
            const int n = 64;
            Color c = PlaceholderColor(name);
            bool square = name.StartsWith("wall") || name == "square" || name == "crate" || name == "brick" || name.StartsWith("gate")
                || name.StartsWith("bg") || name.StartsWith("cap");
            bool rounded = name == "panel" || name == "button";
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = name };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n * 2 - 1, v = (y + 0.5f) / n * 2 - 1, a;
                    if (name.StartsWith("cap")) a = v > 0.7f ? 1 : 0;
                    else if (name == "arrow") a = u > -0.6f && Mathf.Abs(v) < (0.7f - u) * 0.6f ? 1 : 0;
                    else if (name == "plate") a = v < -0.7f ? 1 : 0;
                    else if (square) a = 1;
                    else if (rounded)
                    {
                        float dx = Mathf.Max(Mathf.Abs(u) - 0.4f, 0), dy = Mathf.Max(Mathf.Abs(v) - 0.4f, 0);
                        a = Mathf.Clamp01((0.58f - Mathf.Sqrt(dx * dx + dy * dy)) * n / 2);
                    }
                    else a = Mathf.Clamp01((0.95f - Mathf.Sqrt(u * u + v * v)) * n / 2);
                    c.a = a;
                    px[y * n + x] = c;
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        private static Color PlaceholderColor(string name)
        {
            switch (name)
            {
                case "spike": return Theme.Rgb(0xC0394B);
                case "fruit": return Theme.Rgb(0xE8435A);
                case "sour": return Theme.Rgb(0x8BC34A);
                case "crate": return Theme.Rgb(0xA9713F);
                case "brick": return Theme.Rgb(0xC9B79C);
                case "plate": return Theme.Rgb(0x4DD0E1);
                case "gate": return Theme.Rgb(0x2A7F8F);
                case "gate_open": return new Color(0.2f, 0.6f, 0.7f, 0.25f);
                case "orb": return Theme.Rgb(0xE05BC0);
                case "exit": return Theme.Rgb(0x7B5CFF);
                case "exit_closed": return Theme.Rgb(0x6D6680);
                case "star": return Theme.Gold;
                case "star_empty": return new Color(0, 0, 0, 0.2f);
                case "logo": return Theme.Snake;
                default: return Color.white;
            }
        }
    }
}
