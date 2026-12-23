// Huddle Up - tuning, text and colours. The web version (WebPreview/logic.js) uses the same numbers.
using UnityEngine;

namespace HuddleUp
{
    /// <summary>What a penguin carries on its feet.</summary>
    public enum Egg { None = 0, Plain = 1, Speckled = 2, Golden = 3 }

    /// <summary>Perks, in the same order as GameData.Perks and the perk_N sprites.</summary>
    public enum PerkId
    {
        ToastyMiddle, ThickFeathers, LeeSide, BigHuddle, GoldenGlow, SpeckledSong,
        StormDancers, BellySlide, SecondChance, FishSupper, NoOneCold, FinalPush
    }

    public struct PerkInfo
    {
        public string name, desc;
        public PerkInfo(string n, string d) { name = n; desc = d; }
    }

    public struct ChickInfo
    {
        public string name;
        /// <summary>Hatch chance in percent, within its own egg type.</summary>
        public int weight;
        public ChickInfo(string n, int w) { name = n; weight = w; }
    }

    public static class GameData
    {
        public const int Cells = 19, Gusts = 12, Storm = 4, MaxWarm = 6, Toasty = 4, MaxPerks = 2, ChickCount = 12, FirstGolden = 9;

        // Eggs to save and howling gusts for winters 1 to 8. Later winters keep the last values.
        static readonly int[] Quotas = { 12, 12, 13, 13, 14, 14, 14, 15 };
        static readonly int[] Howls = { 1, 2, 2, 3, 3, 4, 5, 5 };
        public static int Quota(int winter) => Quotas[Mathf.Clamp(winter, 1, 8) - 1];
        public static int HowlCount(int winter) => Howls[Mathf.Clamp(winter, 1, 8) - 1];

        /// <summary>End-of-winter bonus for each saved egg: none, plain, speckled, golden.</summary>
        public static readonly int[] EggValue = { 0, 100, 300, 1000 };

        public static readonly PerkInfo[] Perks =
        {
            new PerkInfo("Toasty Middle",  "x2 while the middle seven are all in the warm group."),
            new PerkInfo("Thick Feathers", "Howling gusts chill the front row 1 less."),
            new PerkInfo("Lee Side",       "Outer penguins out of the wind warm +1 more."),
            new PerkInfo("Big Huddle",     "+5 Mult when the warm group is 10 or more."),
            new PerkInfo("Golden Glow",    "x2 while a golden egg is in the warm group."),
            new PerkInfo("Speckled Song",  "+2 Mult for each speckled egg in the warm group."),
            new PerkInfo("Storm Dancers",  "Howling gusts score x3."),
            new PerkInfo("Belly Slide",    "Penguins you push outwards warm +2."),
            new PerkInfo("Second Chance",  "The next 3 eggs that would freeze are saved."),
            new PerkInfo("Fish Supper",    "Everyone warms +2 right now."),
            new PerkInfo("No One Cold",    "x2 while no penguin is at 0 warmth."),
            new PerkInfo("Final Push",     "The last gust of each storm scores x3."),
        };

        /// <summary>Speckled eggs hatch chicks 0 to 8, golden eggs hatch 9 to 11.</summary>
        public static readonly ChickInfo[] Chicks =
        {
            new ChickInfo("Pebble", 20),  new ChickInfo("Snowdrop", 20), new ChickInfo("Cocoa", 18),
            new ChickInfo("Puddle", 12),  new ChickInfo("Freckles", 10), new ChickInfo("Mittens", 8),
            new ChickInfo("Tuft", 6),     new ChickInfo("Swirl", 4),     new ChickInfo("Blossom", 2),
            new ChickInfo("Ember", 50),   new ChickInfo("Aurora", 35),   new ChickInfo("Starlight", 15),
        };

        // ------------------------------------------------------------------ board layout (frame pixels, y down)
        public const float CX = 540, CY = 925, DX = 166, DY = 148;

        // ------------------------------------------------------------------ palette
        public static readonly Color Ink = new Color32(22, 36, 74, 255), Soft = new Color32(90, 111, 156, 255), Cream = new Color32(255, 226, 168, 255),
            Coral = new Color32(255, 111, 89, 255), Amber = new Color32(255, 166, 61, 255), Gold = new Color32(255, 201, 60, 255), Ice = new Color32(63, 159, 208, 255),
            Teal = new Color32(31, 156, 154, 255), Plum = new Color32(122, 92, 192, 255), Slate = new Color32(169, 180, 204, 255),
            PointsBox = new Color32(255, 138, 60, 255), MultBox = new Color32(63, 127, 216, 255), Preview = new Color32(207, 227, 255, 255),
            Danger = new Color32(255, 141, 124, 255), PipDone = new Color32(169, 187, 214, 255), PipHowl = new Color32(165, 131, 236, 255),
            PipNext = new Color32(127, 205, 240, 255), Frost = new Color32(168, 218, 242, 255), WarmSpark = new Color32(255, 196, 106, 255);

        /// <summary>Badge colour for warmth 0 to 6.</summary>
        public static readonly Color[] WarmColours =
        {
            new Color32(95, 169, 214, 255), new Color32(125, 187, 224, 255), new Color32(169, 201, 218, 255), new Color32(233, 211, 160, 255),
            new Color32(255, 198, 92, 255), new Color32(255, 166, 61, 255), new Color32(255, 127, 63, 255),
        };
    }
}
