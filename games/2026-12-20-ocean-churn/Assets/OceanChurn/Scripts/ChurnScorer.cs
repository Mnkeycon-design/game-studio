// Ocean Churn - pure scoring rules (no Unity objects), so they are easy to read, test and tune.
// One churn = three reels. Score for the churn:
//   gain = (symbol coins + boon coins) x (match mult + boon mult) x boon x-mults x combo
// Poison (Halahala) scores nothing and adds venom unless a Kurma shell blocks it.
using System.Collections.Generic;
using UnityEngine;

namespace OceanChurn
{
    public enum Match { None, Pair, Triple }

    /// <summary>Everything the UI needs to animate one churn.</summary>
    public class ChurnResult
    {
        public Sym[] reels = new Sym[GameData.ReelCount];
        public bool[] blocked = new bool[GameData.ReelCount]; // poison stopped by a shell
        public bool[] scoring = new bool[GameData.ReelCount]; // symbol counts toward coins
        public int poison;            // poisons that got through (venom added)
        public int shieldsUsed;
        public int coins, mult;
        public float xMult = 1f, combo = 1f;
        public int gain;
        public Match match;
        public Sym matchSym;
        public string label;          // "Pair of Moons", "AMRITA JACKPOT", ...
        public readonly List<string> boonNotes = new List<string>(); // "Moonlight x2" for the trigger pops
        public readonly List<BoonId> firedBoons = new List<BoonId>();
    }

    public static class ChurnScorer
    {
        /// <summary>Picks a symbol by weight. Dhanvantari's Pot makes Amrita more common.</summary>
        public static Sym RollSymbol(IList<BoonId> boons, System.Random rng = null)
        {
            int total = 0;
            for (int i = 0; i < GameData.Symbols.Length; i++) total += Weight((Sym)i, boons);
            int r = rng != null ? rng.Next(total) : Random.Range(0, total);
            for (int i = 0; i < GameData.Symbols.Length; i++)
            {
                r -= Weight((Sym)i, boons);
                if (r < 0) return (Sym)i;
            }
            return Sym.Pearl;
        }

        static int Weight(Sym s, IList<BoonId> boons)
        {
            int w = GameData.Symbols[(int)s].weight;
            if (s == Sym.Amrita && boons.Contains(BoonId.DhanvantariPot)) w = Mathf.RoundToInt(w * 2.5f);
            return w;
        }

        public static ChurnResult Score(Sym[] reels, IList<BoonId> boons, float combo, int shields)
        {
            var r = new ChurnResult();
            r.combo = combo;
            var syms = new List<Sym>();
            for (int i = 0; i < reels.Length; i++)
            {
                r.reels[i] = reels[i];
                if (reels[i] == Sym.Poison)
                {
                    if (shields - r.shieldsUsed > 0) { r.shieldsUsed++; r.blocked[i] = true; }
                    else r.poison++;
                }
                else { syms.Add(reels[i]); r.scoring[i] = true; }
            }

            // ---- match: wild cows join the biggest group
            int wilds = 0, best = 0;
            Sym bestSym = Sym.Cow;
            var counts = new int[GameData.Symbols.Length];
            foreach (var s in syms)
            {
                if (s == Sym.Cow) { wilds++; continue; }
                counts[(int)s]++;
                // ties go to the more valuable symbol
                if (counts[(int)s] > best || (counts[(int)s] == best && GameData.Symbols[(int)s].value > GameData.Symbols[(int)bestSym].value))
                { best = counts[(int)s]; bestSym = s; }
            }
            int group = best + wilds;
            if (best == 0) bestSym = Sym.Cow;
            r.matchSym = bestSym;
            if (group >= 3 && syms.Count == 3) r.match = Match.Triple;
            else if (group >= 2) r.match = Match.Pair;
            else r.match = Match.None;

            int baseMult = r.match == Match.Triple ? (bestSym == Sym.Amrita ? GameData.AmritaTripleMult : GameData.TripleMult)
                         : r.match == Match.Pair ? GameData.PairMult : 1;

            // ---- coins
            int coins = 0;
            foreach (var s in syms) coins += GameData.Symbols[(int)s].value;
            int plusMult = 0;
            float x = 1f;

            // ---- boons fire in the order they were picked (shown left to right)
            foreach (var b in boons)
            {
                switch (b)
                {
                    case BoonId.PearlDiver:
                        { int n = Count(syms, Sym.Pearl); if (n > 0) { coins += 8 * n; Fire(r, b, "+" + 8 * n + " coins"); } break; }
                    case BoonId.MilkTide:
                        coins += 15; Fire(r, b, "+15 coins"); break;
                    case BoonId.ConchCall:
                        if (r.match == Match.Pair) { plusMult += 3; Fire(r, b, "+3 Mult"); } break;
                    case BoonId.LotusBloom:
                        { int n = Count(syms, Sym.Lotus); if (n > 0) { plusMult += 2 * n; Fire(r, b, "+" + 2 * n + " Mult"); } break; }
                    case BoonId.AiravataMarch:
                        if (r.match == Match.Triple) { plusMult += 6; Fire(r, b, "+6 Mult"); } break;
                    case BoonId.KamadhenuGift:
                        if (wilds > 0) { plusMult += 4 * wilds; Fire(r, b, "+" + 4 * wilds + " Mult"); } break;
                    case BoonId.Moonlight:
                        if (Count(syms, Sym.Moon) > 0) { x *= 2f; Fire(r, b, "x2"); } break;
                    case BoonId.KaustubhaGlow:
                        if (Count(syms, Sym.Gem) > 0) { x *= 1.5f; Fire(r, b, "x1.5"); } break;
                }
            }

            r.coins = coins;
            r.mult = baseMult + plusMult;
            r.xMult = x;
            r.gain = Mathf.RoundToInt(coins * r.mult * x * combo);
            r.label = Label(r, syms.Count);
            return r;
        }

        static void Fire(ChurnResult r, BoonId b, string note) { r.firedBoons.Add(b); r.boonNotes.Add(note); }

        static int Count(List<Sym> list, Sym s) { int n = 0; foreach (var x in list) if (x == s) n++; return n; }

        static string Label(ChurnResult r, int scoringCount)
        {
            string n = GameData.Symbols[(int)r.matchSym].shortName;
            if (r.match == Match.Triple && r.matchSym == Sym.Amrita) return "AMRITA JACKPOT!";
            if (r.match == Match.Triple) return "Triple " + n + "!";
            if (r.match == Match.Pair) return "Pair of " + Plural(n);
            if (scoringCount == 0) return r.poison > 0 ? "Poison!" : "Blocked!";
            return "Treasures";
        }

        static string Plural(string n) => n == "Amrita" ? "Amrita" : n == "Conch" ? "Conches" : n + "s";

        /// <summary>Nectar from banking a haul (Wish Tree adds 25%).</summary>
        public static int BankValue(int haul, IList<BoonId> boons) =>
            boons.Contains(BoonId.WishTree) ? Mathf.RoundToInt(haul * 1.25f) : haul;

        public static float ComboStep(IList<BoonId> boons) => boons.Contains(BoonId.VasukiCoil) ? 0.75f : GameData.ComboStep;
        public static float ComboStart(IList<BoonId> boons) => boons.Contains(BoonId.SteadyChurn) ? 2f : 1f;
        public static int PullsPerTide(IList<BoonId> boons) => GameData.PullsPerTide + (boons.Contains(BoonId.MandaraPeak) ? 2 : 0);
        public static int ShieldsPerTide(IList<BoonId> boons) => boons.Contains(BoonId.KurmaShell) ? 1 : 0;
    }
}
