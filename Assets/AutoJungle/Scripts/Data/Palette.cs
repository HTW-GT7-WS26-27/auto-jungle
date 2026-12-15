using UnityEngine;

namespace AutoJungle
{
    /// <summary>Art bible: "Toy animals on a floating mini-golf island under a soft daytime sky. Chunky, rounded, sunny."
    /// Colours are sampled from the Kenney packs. UI colours live in Game.uss and must match.</summary>
    public static class Palette
    {
        public static Color Hex(uint h, float a = 1) => new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f, a);

        public static Color Ink => Hex(0x2B2A4A);
        public static Color Cream => Hex(0xFFF3E0);
        public static Color Grass => Hex(0x5FD08F);
        public static Color Clay => Hex(0xEE9368);
        public static Color Gold => Hex(0xFFCB3D);
        public static Color Red => Hex(0xF0524F);
        public static Color Blue => Hex(0x4C6FE0);
        public static Color Heal => Hex(0x6BE58F);
        public static Color Poison => Hex(0x9AD13C);
        public static Color Shield => Hex(0x8FD3FF);
        public static Color Sun => Hex(0xFFF0D6);

        static readonly uint[] traits = { 0xF2A33C, 0x3FB27F, 0xE07A3F, 0x8E6BE0, 0x3FA7E0, 0x6B7FA8, 0xE0525E, 0x35A897, 0xC05CC7 };
        public static Color Trait(int i) => Hex(traits[i]);
        static readonly uint[] tiers = { 0x8C9BBD, 0x3FB27F, 0x3E8DE0, 0xE0962E };
        public static Color Tier(int tier) => Hex(tiers[tier - 1]);

        // Sky top, horizon, cloud tint, for each act of four battles: day, sunset, night, then endless.
        static readonly uint[,] skies =
        {
            { 0x6FA8EE, 0xB9CDF6, 0xFFFFFF, 0xFFF0D6 }, { 0x7C6FD8, 0xFFB59A, 0xFFE0D0, 0xFFD3A8 },
            { 0x1F2358, 0x5A5FA8, 0x8C93D8, 0xC4D0FF }, { 0x4A1F4E, 0xD8606A, 0xFFA590, 0xFFC0B0 },
        };
        public static Color Sky(int act, int channel) => Hex(skies[Mathf.Clamp(act, 0, 3), channel]);
    }
}
