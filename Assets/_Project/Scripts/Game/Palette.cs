using UnityEngine;

namespace Formicarium.Game
{
    /// <summary>Colours taken from the approved mockups (Claude design canvas "Гра про мурах").</summary>
    public static class Palette
    {
        // screens
        public static readonly Color BackgroundCentre = Hex(0x241D16);
        public static readonly Color Background = Hex(0x14110D);
        public static readonly Color Card = Hex(0x201B15);
        public static readonly Color CardBorder = Hex(0x3A3127);
        public static readonly Color CardSelected = Hex(0x3A2E1C);
        public static readonly Color AlertCard = Hex(0x2B2116);
        public static readonly Color Shadow = Hex(0x0A0806);
        public static readonly Color Track = Hex(0x2A231B);
        public static readonly Color Text = Hex(0xF3EDE3);
        public static readonly Color Muted = Hex(0xB5A994);
        public static readonly Color Soft = Hex(0xD9CFBF);
        public static readonly Color Amber = Hex(0xE9A441);
        public static readonly Color DarkText = Hex(0x1A140E);
        public static readonly Color Ink = Hex(0x2B2219);
        public static readonly Color Ok = Hex(0x8FD18A);
        public static readonly Color Danger = Hex(0xE0533A);
        public static readonly Color Orange = Hex(0xE9772C);
        public static readonly Color Blue = Hex(0x4A9BD1);
        public static readonly Color Green = Hex(0x7FA33F);
        public static readonly Color WaterButton = Hex(0x8FC8EA);
        public static readonly Color WaterText = Hex(0x10202B);
        public static readonly Color WinterFill = Hex(0x1C2C36);
        public static readonly Color WinterText = Hex(0xBFE2F7);
        public static readonly Color IdealZone = Hex(0x3F6B35);
        public static readonly Color CleanValue = Hex(0xF08A5D);
        public static readonly Color EasyGreen = Hex(0x5E8A3A);
        public static readonly Color LockedBorder = Hex(0x5A4C3C);
        public static readonly Color StartCard = Hex(0xF3E6CC);
        public static readonly Color LatinText = Hex(0x6B5A48);

        // map labels
        public static readonly Color PillDefault = Hex(0xFFF8EA);
        public static readonly Color PillHighlight = Hex(0xFFE7B0);
        public static readonly Color PillWater = Hex(0xDDF0FB);
        public static readonly Color PillLeftovers = Hex(0xFFE1D6);

        // formicarium
        public static readonly Color Cream = Hex(0xF5EDDF);
        public static readonly Color TraySide = Hex(0xB9B3A8);
        public static readonly Color TrayTop = Hex(0xEDEAE3);
        public static readonly Color Glass = Hex(0xDDEFF7);
        public static readonly Color GlassLid = Hex(0xEAF6FB);
        public static readonly Color Hole = Hex(0x3B2412);
        public static readonly Color WaterEmpty = Hex(0xD8ECF5);
        public static readonly Color Water = Hex(0x8FC8EA);
        public static readonly Color ScrewLight = Hex(0xFFFFFF);
        public static readonly Color ScrewMid = Hex(0xC9CDD2);
        public static readonly Color ScrewDark = Hex(0x7F868E);
        public static readonly Color ScrewSlot = Hex(0x5C636B);
        public static readonly Color Vent = Hex(0x8A9AA3);

        // ants and food
        public static readonly Color AntBody = Hex(0x2A1A10);
        public static readonly Color AntThorax = Hex(0x3A2416);
        public static readonly Color AntOutline = Hex(0x120B06);
        public static readonly Color AntLegs = Hex(0x1E140D);
        public static readonly Color AntHighlight = Hex(0x6E4C34);
        public static readonly Color Mandible = Hex(0xA9763C);
        public static readonly Color QueenStripe = Hex(0x4A3020);
        public static readonly Color QueenHighlight = Hex(0x7A5539);
        public static readonly Color BigAnt = Hex(0x2E1C11);
        public static readonly Color Seed = Hex(0xD9A95C);
        public static readonly Color SeedLight = Hex(0xE6BD75);
        public static readonly Color SeedEdge = Hex(0x6B4A26);
        public static readonly Color Crumb = Hex(0xE6C690);
        public static readonly Color CrumbEdge = Hex(0xB9935C);
        public static readonly Color Egg = Hex(0xFFFDF6);
        public static readonly Color EggEdge = Hex(0xB9A88E);
        public static readonly Color Larva = Hex(0xFFF7E8);
        public static readonly Color LarvaEdge = Hex(0xC4B08F);
        public static readonly Color Pupa = Hex(0xF1DDB4);
        public static readonly Color PupaEdge = Hex(0xA9895A);
        public static readonly Color Cricket = Hex(0x7A5A2E);
        public static readonly Color CricketHead = Hex(0x5A3F1E);
        public static readonly Color Honey = Hex(0xF2B33D);
        public static readonly Color HoneyShine = Hex(0xFFF4CF);

        public static Color Hex(int rgb, float alpha = 1f) =>
            new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, alpha);

        public static Color WithAlpha(this Color c, float a) => new Color(c.r, c.g, c.b, a);
    }
}
