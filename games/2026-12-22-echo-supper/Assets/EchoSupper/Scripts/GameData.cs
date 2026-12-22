// Echo Supper - the tables designers tune: goals, trait cards, bats, field layout and the one colour palette.
using UnityEngine;

namespace EchoSupper
{
    /// <summary>Same order as GameData.Traits, the trait_N sprites and WebPreview/logic.js.</summary>
    public enum Trait { Voice, Ears, Fur, Wings, Size, Tail, Crystal, Sweet, Eyes, Cheeks, Swarm, Early }

    /// <summary>A card with two sides: what it does for the bat, and what it does for the moths.</summary>
    public struct TraitInfo { public string name, bat, moth; public TraitInfo(string n, string b, string m) { name = n; bat = b; moth = m; } }

    public class BatInfo { public string name, kind, desc, how; public int calls, bounces, sight, unlock; public double reach, goal; }

    public static class GameData
    {
        /// <summary>Food needed on each night.</summary>
        public static readonly int[] Goals = { 40, 80, 115, 145, 175, 210, 250 };

        public static readonly TraitInfo[] Traits =
        {
            new TraitInfo("Loud Voice", "Your call bounces 1 more time", "They jam your call: 1 less bounce"),
            new TraitInfo("Big Ears", "The aim line shows 2 more echoes", "A startled moth warns the ones beside it"),
            new TraitInfo("Soft Fur", "A direct call no longer startles moths", "Fuzzy moths appear. Each one eats a bounce"),
            new TraitInfo("Quick Wings", "1 more call every night", "They climb 2 rows after every third call"),
            new TraitInfo("Growth Spurt", "You catch moths from 30% further away", "Slim moths: your reach is 20% smaller"),
            new TraitInfo("Long Tail", "A bounce off the floor counts twice", "Decoy tails: some moths need two catches"),
            new TraitInfo("Crystal Friend", "A bounce off a crystal counts 3 times", "Moths beside a crystal are worth half"),
            new TraitInfo("Sweet Tooth", "Golden moths are worth double", "Golden moths climb 2 rows at a time"),
            new TraitInfo("Night Eyes", "Your last call each night scores double", "Your first call each night scores half"),
            new TraitInfo("Full Cheeks", "Food over the goal carries to the next night", "Skinny moths: the goal is 10% higher"),
            new TraitInfo("Swarm", "Catch 4 or more in one call: +50% food", "They spread out: fewer moths in new rows"),
            new TraitInfo("Early Riser", "The first bounce counts twice", "They start each night one row higher"),
        };

        /// <summary>unlock: the night to reach (8 = finish all seven).</summary>
        public static readonly BatInfo[] Bats =
        {
            new BatInfo { name = "Pip", kind = "Little brown bat", desc = "5 calls, 4 bounces", calls = 5, bounces = 4, reach = 1, sight = 2, goal = 1, unlock = 0, how = "" },
            new BatInfo { name = "Nana", kind = "Horseshoe bat", desc = "4 calls, but 5 bounces", calls = 4, bounces = 5, reach = 1, sight = 2, goal = 1, unlock = 3, how = "Reach night 3" },
            new BatInfo { name = "Gus", kind = "Big brown bat", desc = "Reaches 25% further, 3 bounces", calls = 5, bounces = 3, reach = 1.25, sight = 2, goal = 1, unlock = 5, how = "Reach night 5" },
            new BatInfo { name = "Dot", kind = "Spotted bat", desc = "Sees 2 more echoes, goals 20% higher", calls = 5, bounces = 4, reach = 1, sight = 4, goal = 1.2, unlock = 8, how = "Finish all 7 nights" },
        };

        // ------------------------------------------------------------------ the cave on screen (1080 x 1920 frame, y down)
        public const float FX = 50, FY = 330, U = 140, FW = 980, FH = 1260;
        public static float PX(double x) => FX + (float)x * U;
        public static float PY(double y) => FY + (float)y * U;
        /// <summary>Where moths go when eaten.</summary>
        public static readonly Vector2 Mouth = new Vector2(540, 466);

        // ------------------------------------------------------------------ palette: a cut-paper cave at dusk.
        // Mint belongs to sound alone, so the player can always find the echo.
        public static readonly Color Ink = Hex(0x241029), Wine = Hex(0x3b1538), Plum = Hex(0x6a2450), Clay = Hex(0xb5475a), Apricot = Hex(0xf59b62), Cream = Hex(0xfff1d6),
            Mint = Hex(0x7cf2c8), Gold = Hex(0xffcb45), Lilac = Hex(0xb79bff), Soft = Hex(0x8a5a6e), Dim = Hex(0xc9a0a8), Slot = Hex(0x542347), SlotEmpty = Hex(0x4a1f43),
            Row = new Color(0.086f, 0.031f, 0.102f, 0.45f), RowLit = new Color(1f, 0.945f, 0.839f, 0.16f), Shade = Hex(0x1c0a20), White = Hex(0xffffff);

        static Color Hex(int v) => new Color32((byte)(v >> 16), (byte)(v >> 8), (byte)v, 255);
        public static Color Alpha(Color c, float a) => new Color(c.r, c.g, c.b, a);
    }
}
