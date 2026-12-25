using UnityEngine;

namespace EnigmaSnake
{
    /// <summary>Colours of a world.</summary>
    public sealed class Theme
    {
        public readonly Color Wall;
        public readonly Color Cap;
        public readonly Color Sky;
        public readonly Color Accent;

        private Theme(int wall, int cap, int sky, int accent)
        {
            Wall = Rgb(wall);
            Cap = Rgb(cap);
            Sky = Rgb(sky);
            Accent = Rgb(accent);
        }

        public static Color Rgb(int hex)
        {
            return new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);
        }

        // Keep the sky colours in step with THEMES in Tools/make_assets.py.
        public static readonly Theme[] All =
        {
            new Theme(0x9A6B4B, 0x6CC04A, 0x8FD3F4, 0x3E9B3A), // meadow
            new Theme(0x5B4A7D, 0x9B7BD1, 0x3B2C5A, 0x8E63D6), // thorns
            new Theme(0xB9784A, 0xF0B35A, 0xF6D7A0, 0xD07A2C), // warehouse
            new Theme(0x4E7D6A, 0xB8D94A, 0xCFE8B0, 0x6E9E2A), // orchard
            new Theme(0x8C7F73, 0xD9C7A5, 0xE8B48A, 0xB5623C), // ruins
            new Theme(0x46607A, 0x6FD3E0, 0x24384D, 0x2A9FB3), // mechanism
            new Theme(0x4A4E8C, 0xF08BC8, 0x1B1C46, 0xC050A0), // orbit
            new Theme(0x3C3A44, 0xF2B632, 0x2A2430, 0xD09018)  // enigma
        };

        public static Theme Of(int world) { return All[Mathf.Clamp(world, 0, All.Length - 1)]; }

        public static readonly Color Ink = Rgb(0x2A2233);
        public static readonly Color Paper = Rgb(0xFFF8EA);
        public static readonly Color Gold = Rgb(0xFFC93C);
        public static readonly Color Quiet = Rgb(0x8B8296);
        public static readonly Color Snake = Rgb(0xFFCB3D);
        public static readonly Color SnakeAlt = Rgb(0xFFB020);
        public static readonly Color Good = Rgb(0x3FAE5A);
        public static readonly Color Bad = Rgb(0xD9483B);
    }
}
