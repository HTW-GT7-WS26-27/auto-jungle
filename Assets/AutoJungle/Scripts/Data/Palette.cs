using UnityEngine;

namespace AutoJungle
{
    /// <summary>Art bible: "Toy animals on a floating mini-golf island under a soft daytime sky. Chunky, rounded, sunny."
    /// Colours are sampled from the Kenney packs. UI colours are set on the prefabs in Prefabs/UI.</summary>
    public static class Palette
    {
        public static Color Hex(uint h, float a = 1) => new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f, a);

        public static Color Ink => Hex(0x2B2A4A);
        public static Color Cream => Hex(0xFFF3E0);
        public static Color Grass => Hex(0x5FD08F);
        public static Color Clay => Hex(0xEE9368);
        public static Color Gold => Hex(0xFFCC00);
        public static Color Red => Hex(0xEE2747);
        public static Color Blue => Hex(0x1C9FD7);
        public static Color Heal => Hex(0x6BE58F);
        public static Color Poison => Hex(0x9AD13C);
        public static Color Shield => Hex(0x8FD3FF);
        public static Color Sun => Hex(0xFFF0D6);

        static readonly uint[] traits = { 0xF2A33C, 0x3FB27F, 0xE07A3F, 0x8E6BE0, 0x3FA7E0, 0x6B7FA8, 0xE0525E, 0x35A897, 0xC05CC7 };
        public static Color Trait(int i) => Hex(traits[i]);
        static readonly uint[] tiers = { 0x989AAF, 0x16BB77, 0x1C9FD7, 0xFFCC00 };
        public static Color Tier(int tier) => Hex(tiers[tier - 1]);
        /// <summary>Marks an upgraded animal: its stars and the rings under its feet. One star gets no colour of its own.</summary>
        public static Color Star(int star) => star >= 3 ? Gold : star == 2 ? Hex(0x3FA7E0) : Cream;

        /// <summary>Kenney skyboxes, with the ambient and sun colours that suit each.</summary>
        public static readonly (string Name, uint Ambient, uint Sun)[] Skies =
        {
            ("skybox-day", 0xB9CDF6, 0xFFF0D6), ("skybox-morning", 0xFFD9B8, 0xFFE2BC), ("skybox-night", 0x6F78BC, 0xCDD6FF), ("skybox-alien", 0xE6B8F0, 0xFFD6EC), ("skybox-space", 0x6A62B4, 0xC9CCFF),
        };
        /// <summary>The sky changes after every boss. Endless mode alternates between the last two.</summary>
        public static int SkyFor(int battle) { int act = (battle - 1) / 4; return act < 4 ? act : 3 + (act - 3) % 2; }
    }
}
