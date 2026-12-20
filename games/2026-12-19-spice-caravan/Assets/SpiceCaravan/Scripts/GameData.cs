// Spice Caravan - static game data: spices, dishes, towns and caravan cards.
// All tuning numbers live here so the game can be balanced in one place.
using UnityEngine;

namespace SpiceCaravan
{
    /// <summary>The six spice faces. Face index + 1 is the die's value.</summary>
    public enum Spice { Cardamom = 0, Cumin = 1, Cinnamon = 2, Pepper = 3, Chili = 4, Saffron = 5 }

    /// <summary>Dishes are the "hands" a roll can make, weakest first.</summary>
    public enum Dish { Flatbread = 0, SpicedChai, TwinKebabs, Pilaf, CaravanMedley, RoyalBiryani, SaffronFeast, SultansBanquet }

    /// <summary>Caravan cards: modifiers bought in the bazaar between towns.</summary>
    public enum CardId
    {
        ClayOven, CopperPot, PepperTrader, SaffronGuild, TwinFlutes, FeastDrum, RoadMap,
        PatientCook, LastLamp, OasisWell, NightMarket, SilkPurse, ChiliFire, CardamomCharm
    }

    public struct DishDef
    {
        public string name; public string rule; public int baseCoins; public int baseMult;
        public DishDef(string n, string r, int c, int m) { name = n; rule = r; baseCoins = c; baseMult = m; }
    }

    public struct TownDef
    {
        public string name; public int target;
        public TownDef(string n, int t) { name = n; target = t; }
    }

    public struct CardDef
    {
        public CardId id; public string name; public string desc; public int cost; public string icon;
        public CardDef(CardId i, string n, string d, int c, string ic) { id = i; name = n; desc = d; cost = c; icon = ic; }
    }

    public static class GameData
    {
        // ---- Run rules -------------------------------------------------------------
        public const int DiceCount = 5;
        public const int CooksPerTown = 3;      // "hands" per town
        public const int RerollsPerCook = 2;
        public const int MaxCards = 5;
        public const int MaxGuards = 3;
        public const int StartGold = 3;
        public const int GuardCost = 4;
        public const int TownGoldBase = 3;
        public const int GoldPerUnusedCook = 2;

        /// <summary>Chance bandits ambush on the road after clearing town index t.</summary>
        public static float RaidChance(int clearedTownIndex) => 0.30f + 0.06f * clearedTownIndex;

        // ---- Spices -------------------------------------------------------------
        public static readonly string[] SpiceNames = { "Cardamom", "Cumin", "Cinnamon", "Pepper", "Chili", "Saffron" };
        public static readonly Color32[] SpiceColors =
        {
            new Color32(107, 170, 60, 255), new Color32(201, 161, 90, 255), new Color32(160, 82, 45, 255),
            new Color32(70, 66, 64, 255), new Color32(217, 65, 43, 255), new Color32(242, 140, 10, 255)
        };
        public static int SpiceValue(int face) => face + 1;

        // ---- Dishes -------------------------------------------------------------
        public static readonly DishDef[] Dishes =
        {
            new DishDef("Flatbread",       "No match: best die",     5,  1),
            new DishDef("Spiced Chai",     "A pair",                 10, 2),
            new DishDef("Twin Kebabs",     "Two pairs",              20, 2),
            new DishDef("Pilaf",           "Three of a spice",       30, 3),
            new DishDef("Caravan Medley",  "Five different spices",  35, 4),
            new DishDef("Royal Biryani",   "Three + a pair",         40, 4),
            new DishDef("Saffron Feast",   "Four of a spice",        60, 7),
            new DishDef("Sultan's Banquet","Five of a spice",        100, 12),
        };

        // ---- Towns along the road ---------------------------------------------------
        public static readonly TownDef[] Towns =
        {
            new TownDef("Chang'an", 300), new TownDef("Dunhuang", 450), new TownDef("Kashgar", 650),
            new TownDef("Samarkand", 900), new TownDef("Bukhara", 1250), new TownDef("Merv", 1700),
            new TownDef("Baghdad", 2300), new TownDef("Constantinople", 3000),
        };

        // ---- Caravan cards ------------------------------------------------------------
        public static readonly CardDef[] Cards =
        {
            new CardDef(CardId.ClayOven,      "Clay Oven",      "+4 Mult",                              5, "oven"),
            new CardDef(CardId.CopperPot,     "Copper Pot",     "+25 Coins",                            5, "pot"),
            new CardDef(CardId.PepperTrader,  "Pepper Trader",  "+12 Coins per scoring Pepper",         4, "pepper"),
            new CardDef(CardId.SaffronGuild,  "Saffron Guild",  "x2 Mult if a Saffron scores",          7, "saffron"),
            new CardDef(CardId.TwinFlutes,    "Twin Flutes",    "+8 Mult on Chai or Twin Kebabs",       5, "flute"),
            new CardDef(CardId.FeastDrum,     "Feast Drum",     "x2 Mult on Biryani, Feast or Banquet", 7, "drum"),
            new CardDef(CardId.RoadMap,       "Old Road Map",   "+10 Mult on Caravan Medley",           6, "map"),
            new CardDef(CardId.PatientCook,   "Patient Cook",   "+3 Mult per reroll left",              5, "hourglass"),
            new CardDef(CardId.LastLamp,      "Last Lamp",      "x2 Mult on a town's last cook",        6, "lamp"),
            new CardDef(CardId.OasisWell,     "Oasis Well",     "+1 reroll every cook",                 7, "well"),
            new CardDef(CardId.NightMarket,   "Night Market",   "+1 cook in every town",                8, "moon"),
            new CardDef(CardId.SilkPurse,     "Silk Purse",     "+4 gold after each town",              4, "purse"),
            new CardDef(CardId.ChiliFire,     "Chili Fire",     "+3 Mult per scoring Chili",            5, "chili"),
            new CardDef(CardId.CardamomCharm, "Cardamom Charm", "x1.5 Mult if all 5 dice score",        6, "charm"),
        };

        public static CardDef Card(CardId id) => Cards[(int)id];

        // ---- Raid wheel (order matches the wheel art, segment 0 at the top, clockwise) ----------
        public enum RaidResult { HalfGold, Missed, LoseThreeGold, LoseCard, Missed2, LoseCook }
        public static readonly string[] RaidText =
        {
            "The bandits grabbed half your gold!",
            "They missed! Your caravan rides on.",
            "The bandits snatched 3 gold.",
            "The bandits stole a caravan card!",
            "They missed! Your caravan rides on.",
            "Your cooks were scared: 1 fewer cook in the next town.",
        };

        // ---- Palette (art bible) ------------------------------------------------------
        public static readonly Color32 Ink = new Color32(59, 36, 22, 255);
        public static readonly Color32 Cream = new Color32(255, 243, 220, 255);
        public static readonly Color32 SaffronCol = new Color32(242, 161, 10, 255);
        public static readonly Color32 ChiliCol = new Color32(217, 65, 43, 255);
        public static readonly Color32 Teal = new Color32(31, 138, 138, 255);
        public static readonly Color32 Indigo = new Color32(45, 53, 97, 255);
        public static readonly Color32 Gold = new Color32(255, 201, 74, 255);
    }
}
