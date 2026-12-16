using Formicarium.Simulation;
using UnityEngine;

namespace Formicarium.Game
{
    /// <summary>Dark acrylic look with amber accents.</summary>
    public static class Palette
    {
        public static readonly Color Background = Hex(0x0B0908);
        public static readonly Color Acrylic = Hex(0x1A1410);
        public static readonly Color Substrate = Hex(0x231B16);
        public static readonly Color CavityEdge = Hex(0x3A2A1E);
        public static readonly Color CavityCore = Hex(0x5C4430);
        public static readonly Color ArenaTop = Hex(0x0F0C0A);
        public static readonly Color ArenaBottom = Hex(0x1E1713);
        public static readonly Color Sand = Hex(0x4E3B28);
        public static readonly Color SandTop = Hex(0x7A5A38);
        public static readonly Color Amber = Hex(0xF2A541);
        public static readonly Color AmberDim = Hex(0xB9772B);
        public static readonly Color AmberRim = Hex(0xC27A32);

        public static readonly Color AntBody = Hex(0x150C08);
        public static readonly Color AntHead = Hex(0x3A1A0E);
        public static readonly Color AntLegs = Hex(0x24140D);
        public static readonly Color QueenBody = Hex(0x2A150C);
        public static readonly Color Seed = Hex(0xD9A35B);
        public static readonly Color SeedDark = Hex(0x8C5A26);
        public static readonly Color Brood = Hex(0xF1E6CF);
        public static readonly Color Pupa = Hex(0xE3CFA6);

        public static readonly Color Panel = new Color(0.07f, 0.055f, 0.045f, 0.9f);
        public static readonly Color PanelEdge = Hex(0x3A2A1C);
        public static readonly Color Text = Hex(0xEDE3D6);
        public static readonly Color Muted = Hex(0xA89886);
        public static readonly Color Good = Hex(0xA8C46B);
        public static readonly Color Warning = Hex(0xF2A541);
        public static readonly Color Danger = Hex(0xE0533A);
        public static readonly Color Water = Hex(0x6FA8C9);
        public static readonly Color Heat = Hex(0xFF6A1A);

        public static Color ForMood(ColonyMood mood) => mood switch
        {
            ColonyMood.Thriving => Good,
            ColonyMood.Content => Text,
            ColonyMood.Stressed => Warning,
            _ => Danger
        };

        public static Color Hex(int rgb, float alpha = 1f) =>
            new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, alpha);
    }
}
