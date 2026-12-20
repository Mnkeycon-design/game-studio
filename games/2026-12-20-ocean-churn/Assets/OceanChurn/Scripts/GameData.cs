// Ocean Churn - all tuning numbers, symbols, boons and tides in one place.
// Theme: the Samudra Manthan, the churning of the cosmic ocean of milk. Treasures rise from the sea,
// and so does the Halahala poison. Everything here is plain data so balance can be tuned without
// touching the game loop.
using UnityEngine;

namespace OceanChurn
{
    public enum Sym { Pearl, Conch, Moon, Lotus, Gem, Elephant, Cow, Amrita, Poison }

    public enum BoonId
    {
        MandaraPeak, VasukiCoil, KurmaShell, PearlDiver, ConchCall, Moonlight, LotusBloom,
        AiravataMarch, KamadhenuGift, DhanvantariPot, WishTree, MilkTide, SteadyChurn, KaustubhaGlow
    }

    public struct SymDef
    {
        public string name, shortName;
        public int value, weight;
        public SymDef(string name, string shortName, int value, int weight)
        { this.name = name; this.shortName = shortName; this.value = value; this.weight = weight; }
    }

    public struct BoonDef
    {
        public BoonId id;
        public string name, desc, icon;
        public BoonDef(BoonId id, string name, string desc, string icon)
        { this.id = id; this.name = name; this.desc = desc; this.icon = icon; }
    }

    public struct TideDef
    {
        public int target;
        public string treasure, risen, icon;
        public TideDef(int target, string treasure, string risen, string icon)
        { this.target = target; this.treasure = treasure; this.risen = risen; this.icon = icon; }
    }

    public static class GameData
    {
        // ---------------------------------------------------------------- art bible palette
        // Style: flat vector, thick ink outlines, night sky over a milky sea, gold for rewards,
        // purple and toxic green only for the poison.
        public static readonly Color32 Ink = new Color32(30, 24, 62, 255);
        public static readonly Color32 Night = new Color32(22, 26, 70, 255);
        public static readonly Color32 Teal = new Color32(30, 148, 160, 255);
        public static readonly Color32 Foam = new Color32(244, 246, 238, 255);
        public static readonly Color32 Gold = new Color32(248, 198, 70, 255);
        public static readonly Color32 GoldDark = new Color32(200, 132, 38, 255);
        public static readonly Color32 LotusPink = new Color32(238, 112, 152, 255);
        public static readonly Color32 Poison = new Color32(110, 52, 160, 255);
        public static readonly Color32 Toxic = new Color32(140, 230, 90, 255);
        public static readonly Color32 Coral = new Color32(240, 108, 82, 255);
        public static readonly Color32 Leaf = new Color32(70, 168, 96, 255);
        public static readonly Color32 Muted = new Color32(110, 120, 160, 255);

        // ---------------------------------------------------------------- run tuning
        public const int ReelCount = 3;
        public const int PullsPerTide = 10;      // rope pulls (spins) per tide
        public const int VenomLimit = 3;         // the third poison ends the haul
        public const float ComboStep = 0.5f;     // combo grows this much after each clean churn
        public const int MaxBoons = 5;           // picking a 6th replaces the oldest
        public const int LeftoverPullBonus = 25; // score per unused pull, times the tide number

        // ---------------------------------------------------------------- symbols
        // Weights are out of their sum (113). Poison lands on about 1 reel in 9.
        public static readonly SymDef[] Symbols =
        {
            new SymDef("Pearl", "Pearl", 4, 26),
            new SymDef("Conch", "Conch", 6, 22),
            new SymDef("Moon", "Moon", 10, 16),
            new SymDef("Lotus", "Lotus", 14, 13),
            new SymDef("Kaustubha Gem", "Gem", 20, 9),
            new SymDef("Airavata", "Elephant", 30, 6),
            new SymDef("Kamadhenu", "Cow", 15, 5),          // wild: joins any match
            new SymDef("Amrita", "Amrita", 50, 3),          // three Amrita: the jackpot
            new SymDef("Halahala", "Poison", 0, 13),
        };

        public const int PairMult = 2;
        public const int TripleMult = 5;
        public const int AmritaTripleMult = 12;

        // ---------------------------------------------------------------- boons (Balatro-style modifiers)
        public static readonly BoonDef[] Boons =
        {
            new BoonDef(BoonId.MandaraPeak, "Mandara Peak", "+2 rope pulls each tide", "icon_mountain"),
            new BoonDef(BoonId.VasukiCoil, "Vasuki's Coil", "Combo grows +0.75 per churn (not +0.5)", "icon_serpent"),
            new BoonDef(BoonId.KurmaShell, "Kurma's Shell", "Each tide, block the first poison", "icon_tortoise"),
            new BoonDef(BoonId.PearlDiver, "Pearl Diver", "+8 coins for each Pearl", "sym_0"),
            new BoonDef(BoonId.ConchCall, "Conch Call", "+3 Mult on any pair", "sym_1"),
            new BoonDef(BoonId.Moonlight, "Moonlight", "x2 when a Moon lands", "sym_2"),
            new BoonDef(BoonId.LotusBloom, "Lotus Bloom", "+2 Mult for each Lotus", "sym_3"),
            new BoonDef(BoonId.AiravataMarch, "Airavata's March", "+6 Mult on any triple", "sym_5"),
            new BoonDef(BoonId.KamadhenuGift, "Kamadhenu's Gift", "+4 Mult for each wild cow", "sym_6"),
            new BoonDef(BoonId.DhanvantariPot, "Dhanvantari's Pot", "Amrita lands 2.5x as often", "icon_kalash"),
            new BoonDef(BoonId.WishTree, "Wish Tree", "+25% nectar when you bank", "icon_tree"),
            new BoonDef(BoonId.MilkTide, "Milk Tide", "+15 coins on every churn", "icon_wave"),
            new BoonDef(BoonId.SteadyChurn, "Steady Churn", "Combo starts at x2 after a bank", "icon_rope"),
            new BoonDef(BoonId.KaustubhaGlow, "Kaustubha Glow", "x1.5 when a Gem lands", "sym_4"),
        };

        public static BoonDef Boon(BoonId id) => Boons[(int)id];

        // ---------------------------------------------------------------- tides (levels)
        // Clearing a tide raises one of the treasures of the Samudra Manthan (the collection meta).
        public static readonly TideDef[] Tides =
        {
            new TideDef(200, "Chandra, the Moon", "The Moon rose from the milky sea!", "sym_2"),
            new TideDef(400, "Kamadhenu", "Kamadhenu, the wish-granting cow, rose!", "sym_6"),
            new TideDef(700, "Airavata", "Airavata, the white elephant, rose!", "sym_5"),
            new TideDef(1100, "Uchchaihshravas", "Uchchaihshravas, the white horse, rose!", "icon_horse"),
            new TideDef(1650, "Kalpavriksha", "Kalpavriksha, the wish-granting tree, rose!", "icon_tree"),
            new TideDef(2400, "Kaustubha", "The Kaustubha gem rose, shining!", "sym_4"),
            new TideDef(3400, "Lakshmi's Lotus", "Goddess Lakshmi rose upon a lotus!", "sym_3"),
            new TideDef(4800, "Amrita", "Dhanvantari rose carrying the Amrita!", "sym_7"),
        };
    }
}
