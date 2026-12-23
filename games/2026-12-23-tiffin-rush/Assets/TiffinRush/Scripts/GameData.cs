// Tiffin Rush - every table to tune (trains, neighbourhoods, helpers), the palette and the layout numbers.
using System;
using UnityEngine;

namespace TiffinRush
{
    public enum Order { AtLeast, NumberRun, ColourRow, AllEven, NoColoursTouching, SixOnTop, Straight, RedBoxes, Exactly, AddUp, DoubleMatch }
    public enum Help { ThreePaints, NoOnes, WideCarrier, FastPedals, ColourSense, GoodOrder, PolishedSteel, GoldenLids, EarlyStart, KindNotes }

    /// <summary>goal: tips to earn. away: seconds a bike is gone. limit: how forgiving the stacks are. heavy: chance of a double tiffin.</summary>
    public struct TrainData
    {
        public int goal, seconds; public double away, limit, heavy; public string note;
        public TrainData(int goal, int seconds, double away, double limit, double heavy, string note) { this.goal = goal; this.seconds = seconds; this.away = away; this.limit = limit; this.heavy = heavy; this.note = note; }
    }
    public struct StopData
    {
        public string name, order; public int line, need; public double pays; public Order rule;
        public StopData(string name, int line, Order rule, int need, double pays, string order) { this.name = name; this.line = line; this.rule = rule; this.need = need; this.pays = pays; this.order = order; }
    }
    public struct NamedText { public string name, text; public NamedText(string name, string text) { this.name = name; this.text = text; } }

    public static class GameData
    {
        public static readonly TrainData[] Trains =
        {
            new TrainData(300, 45, 2.6, 1.00, 0.00, "A quiet start"),
            new TrainData(700, 45, 2.6, 1.00, 0.10, "Double tiffins: heavier, worth twice as much"),
            new TrainData(1300, 45, 2.6, 0.80, 0.10, "Rain: stacks topple sooner"),
            new TrainData(2100, 48, 2.6, 1.00, 0.20, "More double tiffins"),
            new TrainData(3100, 48, 4.2, 1.00, 0.12, "Traffic: bikes take longer to come back"),
            new TrainData(4400, 50, 3.4, 0.85, 0.18, "Rain and traffic"),
        };

        // Twelve neighbourhoods on Mumbai's three suburban railway lines. Each one asks for its load in its own way.
        public static readonly StopData[] Stops =
        {
            new StopData("Churchgate", 0, Order.AtLeast, 5, 1.5, "5 or more boxes"),
            new StopData("Bandra", 0, Order.NumberRun, 3, 2, "3 numbers in a run"),
            new StopData("Andheri", 0, Order.ColourRow, 3, 2, "3 of a colour in a row"),
            new StopData("Borivali", 0, Order.AtLeast, 7, 3, "7 or more boxes"),
            new StopData("Byculla", 1, Order.AllEven, 3, 3, "3 or more, all even"),
            new StopData("Matunga", 1, Order.NoColoursTouching, 4, 2, "4 or more, no colours touching"),
            new StopData("Ghatkopar", 1, Order.SixOnTop, 1, 1.5, "A 6 on top"),
            new StopData("Thane", 1, Order.Straight, 4, 2, "4 or more, standing straight"),
            new StopData("Sewri", 2, Order.RedBoxes, 3, 2, "3 or more red boxes"),
            new StopData("Wadala", 2, Order.Exactly, 4, 2, "Exactly 4 boxes"),
            new StopData("Chembur", 2, Order.AddUp, 20, 2, "Numbers add up to 20"),
            new StopData("Vashi", 2, Order.DoubleMatch, 1, 2, "A colour and number match"),
        };
        public static readonly NamedText[] Lines =
        {
            new NamedText("Western line", "3 more seconds on every train"),
            new NamedText("Central line", "Stacks are 10% steadier"),
            new NamedText("Harbour line", "Bikes come back half a second sooner"),
        };
        /// <summary>Chai break: take one of three for the rest of the day. Same order as the Help enum.</summary>
        public static readonly NamedText[] Helps =
        {
            new NamedText("Three paints", "No more violet boxes"),
            new NamedText("No ones", "Boxes are numbered 2 to 6"),
            new NamedText("Wide carrier", "Stacks are 25% steadier"),
            new NamedText("Fast pedals", "Bikes come back a third sooner"),
            new NamedText("Colour sense", "Every colour match adds 1 more mult"),
            new NamedText("Good order", "Every number match adds 1 more mult"),
            new NamedText("Polished steel", "Every box is worth 4 more"),
            new NamedText("Golden lids", "1 box in 6 is golden and worth triple"),
            new NamedText("Early start", "8 more seconds on every train"),
            new NamedText("Kind notes", "Every order pays x1 more"),
        };

        /// <summary>Orders met for a plain, a silver and a gold stamp.</summary>
        public static readonly int[] StampAt = { 1, 4, 10 };
        public static int StampLevel(int n) => n >= StampAt[2] ? 3 : n >= StampAt[1] ? 2 : n >= StampAt[0] ? 1 : 0;
        public static bool LineDone(int[] stamps, int line)
        {
            for (int i = 0; i < Stops.Length; i++) if (Stops[i].line == line && stamps[i] <= 0) return false;
            return true;
        }

        // ---------------------------------------------------------------- layout, in pixels of the 1080 x 1920 frame (y down)
        public static readonly float[] LaneX = { 218, 578, 938 };   // the middle of each carrier
        public static readonly float[] TagX = { 180, 540, 900 };
        public const float HomeX = 578, HomeY = 1654, Reach = 740;  // where the box in hand rests, and how far a flick is projected
        public const float Crate = 1010, Ground = 1185, Spread = 44, PlatformY = 1424, CartY = 1712;
        public const float VanishX = 540, VanishY = 650;
        public static float BoxHeight(BoxKind k) => k == BoxKind.Double ? 96f : 68f;

        // ---------------------------------------------------------------- palette: a matchbox label's inks
        public static readonly Color Ink = Hex(0x23235B), Board = Hex(0x34347F), Cream = Hex(0xFFF1D0), Paper = Hex(0xFFF9EA), Marigold = Hex(0xFFB31A), Vermilion = Hex(0xE8432B),
            Teal = Hex(0x12948A), Violet = Hex(0x7A4FC9), Sky = Hex(0x8FD6CC), Dim = Hex(0xB9B8DC), Soft = Hex(0x5C5C8F), Grey = Hex(0xD9D4C6), Lit = Hex(0xFFD86B), Lilac = Hex(0xC9C7EE), Peach = Hex(0xF7AE93),
            Sun = Hex(0xFFCB5C), SunRay = Hex(0xFFDB84), Sea = Hex(0x8FD6CC), SeaRay = Hex(0xA6E0D7);
        public static readonly Color[] BoxColours = { Vermilion, Marigold, Teal, Violet }, LineColours = { Vermilion, Teal, Violet };
        static Color Hex(int v) => new Color(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f, 1f);
        public static Color Alpha(Color c, float a) { c.a = a; return c; }
    }
}
