// Star Path - fixed game data: board size, star values, the eight islands, the fourteen charms and the palette.
// The web version (WebPreview/index.html) uses the same numbers, so both play the same.
using UnityEngine;

namespace StarPath
{
    /// <summary>Same order as GameData.Charms and the charm_N sprites.</summary>
    public enum CharmId
    {
        Frigatebird = 0, SongOfTheSun = 1, SongOfTheSea = 2, SongOfTheReef = 3, SongOfTheNight = 4,
        CowrieCompass = 5, SwellReader = 6, ShortPaddle = 7, StarCompass = 8, RainbowWake = 9,
        KeenEye = 10, MorningStar = 11, NavigatorsChant = 12, ClearSky = 13
    }

    public struct IslandInfo
    {
        public string name;
        public int target;   // miles needed to land
        public int clouds;   // cells hidden by cloud each night
        public IslandInfo(string n, int t, int c) { name = n; target = t; clouds = c; }
    }

    public struct CharmInfo
    {
        public CharmId id;
        public string name, desc;
        public CharmInfo(CharmId i, string n, string d) { id = i; name = n; desc = d; }
    }

    public static class GameData
    {
        public const int Cols = 5, Rows = 6, Cells = Cols * Rows, Colours = 4;
        public const int MinChain = 3, MaxChain = 8, MaxCharms = 5, Nights = 6, FreshSkies = 1;
        public const float CellSize = 170f;

        public static readonly string[] ColourNames = { "gold", "teal", "coral", "violet" };
        /// <summary>Points for a dim, bright and blazing star.</summary>
        public static readonly int[] KindPoints = { 5, 10, 20 };
        public static readonly float[] KindWeights = { 0.6f, 0.3f, 0.1f };
        /// <summary>Drawn size of each kind, as a fraction of a cell.</summary>
        public static readonly float[] KindScale = { 0.6f, 0.78f, 0.96f };

        // Island names are descriptive and original: no real or sacred place names are used.
        public static readonly IslandInfo[] Islands =
        {
            new IslandInfo("Reef Atoll", 600, 0),
            new IslandInfo("Palm Isle", 1000, 1),
            new IslandInfo("Turtle Bay", 1600, 2),
            new IslandInfo("Fire Mountain", 2400, 2),
            new IslandInfo("Whale Pass", 3400, 3),
            new IslandInfo("Bird Rock", 4800, 3),
            new IslandInfo("Misty Peaks", 7000, 4),
            new IslandInfo("Dawn Harbour", 10000, 4),
        };

        public static readonly CharmInfo[] Charms =
        {
            new CharmInfo(CharmId.Frigatebird, "Frigatebird", "Chains of 6 or more stars get +3 Mult."),
            new CharmInfo(CharmId.SongOfTheSun, "Song of the Sun", "+10 points for each gold star."),
            new CharmInfo(CharmId.SongOfTheSea, "Song of the Sea", "+10 points for each teal star."),
            new CharmInfo(CharmId.SongOfTheReef, "Song of the Reef", "+10 points for each coral star."),
            new CharmInfo(CharmId.SongOfTheNight, "Song of the Night", "+10 points for each violet star."),
            new CharmInfo(CharmId.CowrieCompass, "Cowrie Compass", "The first chain at each island scores x2."),
            new CharmInfo(CharmId.SwellReader, "Swell Reader", "+1 night at every island."),
            new CharmInfo(CharmId.ShortPaddle, "Short Paddle", "Chains of 3 or 4 stars get +4 Mult."),
            new CharmInfo(CharmId.StarCompass, "Star Compass", "Pure constellations score x3 instead of x2."),
            new CharmInfo(CharmId.RainbowWake, "Rainbow Wake", "A chain with all four colours scores x2."),
            new CharmInfo(CharmId.KeenEye, "Keen Eye", "Blazing stars are worth 40 points, not 20."),
            new CharmInfo(CharmId.MorningStar, "Morning Star", "The last night at each island scores x3."),
            new CharmInfo(CharmId.NavigatorsChant, "Navigator's Chant", "+1 Mult for each charm you hold."),
            new CharmInfo(CharmId.ClearSky, "Clear Sky", "2 fewer clouds, and +1 fresh sky per island."),
        };

        // ------------------------------------------------------------------ palette
        public static readonly Color Ink = new Color32(20, 22, 48, 255);
        public static readonly Color Cream = new Color32(250, 244, 226, 255);
        public static readonly Color Soft = new Color32(196, 205, 236, 255);
        public static readonly Color Muted = new Color32(125, 130, 176, 255);
        public static readonly Color Gold = new Color32(255, 204, 74, 255);
        public static readonly Color Teal = new Color32(64, 224, 204, 255);
        public static readonly Color Coral = new Color32(255, 112, 112, 255);
        public static readonly Color Violet = new Color32(184, 136, 255, 255);
        public static readonly Color Orange = new Color32(224, 150, 58, 255);
        public static readonly Color Indigo = new Color32(74, 90, 176, 255);
        public static readonly Color SeaBlue = new Color32(42, 127, 184, 255);
        public static readonly Color Slate = new Color32(85, 90, 133, 255);
        public static readonly Color PointsBox = new Color32(31, 143, 134, 255);
        public static readonly Color MultBox = new Color32(196, 80, 90, 255);
        public static readonly Color[] StarColours = { Gold, Teal, Coral, Violet };

        /// <summary>Pentatonic steps: each new link plays one note higher.</summary>
        public static readonly int[] Penta = { 0, 2, 4, 7, 9, 12, 14, 16, 19, 21 };
        public static float LinkPitch(int n) => Mathf.Pow(2f, Penta[Mathf.Clamp(n, 0, Penta.Length - 1)] / 12f);
    }
}
