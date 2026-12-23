// Star Path - the rules, with no Unity drawing code: the sky, chains, scoring, nights, islands and charms.
// Kept separate so it can be unit tested and so the web version (logic.js) can mirror it line for line.
using System;
using System.Collections.Generic;

namespace StarPath
{
    [Serializable]
    public struct Star
    {
        public int colour;   // 0 gold, 1 teal, 2 coral, 3 violet
        public int kind;     // 0 dim, 1 bright, 2 blazing
        public int id;       // unique per spawned star (lets views animate new stars)
    }

    /// <summary>The score of one chain: Points x Mult x XMult = miles.</summary>
    public class ChainScore
    {
        public int points, mult, xmult = 1, miles, sameLinks;
        public bool valid, pure, rainbow;
        public string label = "";
        /// <summary>Charms that changed this score (their slots wiggle).</summary>
        public readonly List<CharmId> notes = new List<CharmId>();
    }

    public class PlayResult
    {
        public ChainScore score;
        public bool reached, lost;
        public int bonus;            // score bonus for unused nights when landing
        public List<int> removed;    // cells that got new stars
    }

    /// <summary>One voyage (run) from the first island to Dawn Harbour.</summary>
    public class RunState
    {
        public int island, miles, score, nightsLeft, nightsUsed, freshSkies, chainsAtIsland, bestChain;
        public bool over, won;
        public readonly List<CharmId> charms = new List<CharmId>();
        public readonly Star[] board = new Star[GameData.Cells];
        public readonly bool[] clouds = new bool[GameData.Cells];
        readonly Random rnd;
        int nextId = 1;

        public RunState(int seed)
        {
            rnd = new Random(seed);
            StartIsland();
        }

        public IslandInfo Island => GameData.Islands[island];
        public bool Has(CharmId id) => charms.Contains(id);
        public float Rand() => (float)rnd.NextDouble();

        // ------------------------------------------------------------------ setup
        Star RandomStar()
        {
            float r = Rand();
            int kind = r < GameData.KindWeights[0] ? 0 : (r < GameData.KindWeights[0] + GameData.KindWeights[1] ? 1 : 2);
            return new Star { colour = rnd.Next(GameData.Colours), kind = kind, id = nextId++ };
        }

        int CloudCount() => Math.Max(0, Island.clouds - (Has(CharmId.ClearSky) ? 2 : 0));

        void RollClouds()
        {
            Array.Clear(clouds, 0, clouds.Length);
            int n = CloudCount(), placed = 0;
            while (placed < n)
            {
                int i = rnd.Next(GameData.Cells);
                if (!clouds[i]) { clouds[i] = true; placed++; }
            }
        }

        void FillBoard()
        {
            for (int i = 0; i < GameData.Cells; i++) board[i] = RandomStar();
            RollClouds();
        }

        void StartIsland()
        {
            miles = 0;
            nightsLeft = GameData.Nights + (Has(CharmId.SwellReader) ? 1 : 0);
            nightsUsed = 0;
            chainsAtIsland = 0;
            freshSkies = GameData.FreshSkies + (Has(CharmId.ClearSky) ? 1 : 0);
            FillBoard();
        }

        // ------------------------------------------------------------------ chains
        public static int Col(int i) => i % GameData.Cols;
        public static int Row(int i) => i / GameData.Cols;
        public static bool Adjacent(int a, int b) => a != b && Math.Abs(Col(a) - Col(b)) <= 1 && Math.Abs(Row(a) - Row(b)) <= 1;

        /// <summary>Can cell i be added to the end of the chain? (8-way neighbours, no repeats, no clouds, at most 8 stars)</summary>
        public bool CanExtend(List<int> chain, int i)
        {
            if (i < 0 || i >= GameData.Cells || clouds[i]) return false;
            if (chain.Count >= GameData.MaxChain || chain.Contains(i)) return false;
            return chain.Count == 0 || Adjacent(chain[chain.Count - 1], i);
        }

        /// <summary>Points = star values (+ charms). Mult = 1 + stars past the third + same-colour links (+ charms).
        /// A pure constellation (4+ stars, one colour) is x2. Miles = Points x Mult x XMult.</summary>
        public ChainScore Score(List<int> chain)
        {
            var res = new ChainScore();
            int len = chain.Count;
            res.valid = len >= GameData.MinChain;
            if (len == 0) return res;
            int colourMask = 0;
            bool anyBlazing = false;
            for (int k = 0; k < len; k++)
            {
                Star st = board[chain[k]];
                int p = GameData.KindPoints[st.kind];
                if (st.kind == 2) { anyBlazing = true; if (Has(CharmId.KeenEye)) p = 40; }
                if (Has((CharmId)(1 + st.colour))) p += 10;
                res.points += p;
                colourMask |= 1 << st.colour;
                if (k > 0 && st.colour == board[chain[k - 1]].colour) res.sameLinks++;
            }
            int colourCount = 0;
            for (int c = 0; c < GameData.Colours; c++) if ((colourMask & (1 << c)) != 0) colourCount++;
            res.mult = 1 + Math.Max(0, len - 3) + res.sameLinks;
            res.pure = len >= 4 && colourCount == 1;
            res.rainbow = colourCount == GameData.Colours;
            if (len >= 6 && Has(CharmId.Frigatebird)) { res.mult += 3; res.notes.Add(CharmId.Frigatebird); }
            if ((len == 3 || len == 4) && Has(CharmId.ShortPaddle)) { res.mult += 4; res.notes.Add(CharmId.ShortPaddle); }
            if (Has(CharmId.NavigatorsChant)) { res.mult += charms.Count; res.notes.Add(CharmId.NavigatorsChant); }
            if (res.pure) res.xmult *= Has(CharmId.StarCompass) ? 3 : 2;
            if (res.rainbow && Has(CharmId.RainbowWake)) { res.xmult *= 2; res.notes.Add(CharmId.RainbowWake); }
            if (chainsAtIsland == 0 && Has(CharmId.CowrieCompass)) { res.xmult *= 2; res.notes.Add(CharmId.CowrieCompass); }
            if (nightsLeft == 1 && Has(CharmId.MorningStar)) { res.xmult *= 3; res.notes.Add(CharmId.MorningStar); }
            for (int c = 0; c < GameData.Colours; c++)
                if ((colourMask & (1 << c)) != 0 && Has((CharmId)(1 + c))) res.notes.Add((CharmId)(1 + c));
            if (res.pure && Has(CharmId.StarCompass)) res.notes.Add(CharmId.StarCompass);
            if (anyBlazing && Has(CharmId.KeenEye)) res.notes.Add(CharmId.KeenEye);
            res.miles = res.valid ? res.points * res.mult * res.xmult : 0;

            if (!res.valid) res.label = len + (len == 1 ? " star" : " stars") + ": link at least 3";
            else if (res.pure) res.label = "Pure " + GameData.ColourNames[board[chain[0]].colour] + " constellation!";
            else if (res.rainbow) res.label = "Rainbow chain!";
            else res.label = len + "-star chain";
            return res;
        }

        /// <summary>Sails one night by the chain: adds miles, refills the linked stars and rerolls the clouds.</summary>
        public PlayResult Play(List<int> chain)
        {
            var sc = Score(chain);
            if (!sc.valid) return null;
            miles += sc.miles;
            score += sc.miles;
            bestChain = Math.Max(bestChain, sc.miles);
            nightsLeft--;
            nightsUsed++;
            chainsAtIsland++;
            var res = new PlayResult { score = sc, removed = new List<int>(chain) };
            foreach (int i in chain) board[i] = RandomStar();
            RollClouds();
            res.reached = miles >= Island.target;
            res.lost = !res.reached && nightsLeft <= 0;
            if (res.reached) { res.bonus = nightsLeft * 25 * (island + 1); score += res.bonus; }
            if (res.lost) over = true;
            if (res.reached && island == GameData.Islands.Length - 1) { over = true; won = true; }
            return res;
        }

        /// <summary>Rerolls the whole sky without spending a night.</summary>
        public bool FreshSky()
        {
            if (freshSkies <= 0) return false;
            freshSkies--;
            FillBoard();
            return true;
        }

        /// <summary>Three different charms the player doesn't hold yet.</summary>
        public List<CharmId> Offers()
        {
            var pool = new List<CharmId>();
            foreach (var c in GameData.Charms) if (!Has(c.id)) pool.Add(c.id);
            var outList = new List<CharmId>();
            while (outList.Count < 3 && pool.Count > 0)
            {
                int k = rnd.Next(pool.Count);
                outList.Add(pool[k]);
                pool.RemoveAt(k);
            }
            return outList;
        }

        /// <summary>Takes a charm (null = skip; the oldest is replaced when the bag is full) and sets sail for the next island.</summary>
        public void PickCharm(CharmId? id)
        {
            if (id.HasValue)
            {
                if (charms.Count >= GameData.MaxCharms) charms.RemoveAt(0);
                charms.Add(id.Value);
            }
            island++;
            StartIsland();
        }

        /// <summary>Best chain the beam search can find (used for the idle hint).</summary>
        public List<int> BestChain(int beam = 40)
        {
            var frontier = new List<List<int>>();
            for (int i = 0; i < GameData.Cells; i++) if (!clouds[i]) frontier.Add(new List<int> { i });
            List<int> best = null;
            int bestMiles = -1;
            for (int depth = 1; depth < GameData.MaxChain && frontier.Count > 0; depth++)
            {
                var next = new List<KeyValuePair<int, List<int>>>();
                foreach (var ch in frontier)
                {
                    int last = ch[ch.Count - 1];
                    for (int dr = -1; dr <= 1; dr++)
                        for (int dc = -1; dc <= 1; dc++)
                        {
                            int c = Col(last) + dc, r = Row(last) + dr;
                            if (c < 0 || c >= GameData.Cols || r < 0 || r >= GameData.Rows) continue;
                            int i = r * GameData.Cols + c;
                            if (!CanExtend(ch, i)) continue;
                            var n = new List<int>(ch) { i };
                            int m = Score(n).miles;
                            next.Add(new KeyValuePair<int, List<int>>(m, n));
                            if (n.Count >= GameData.MinChain && m > bestMiles) { bestMiles = m; best = n; }
                        }
                }
                next.Sort((a, b) => b.Key != a.Key ? b.Key.CompareTo(a.Key) : b.Value.Count.CompareTo(a.Value.Count));
                frontier.Clear();
                for (int k = 0; k < next.Count && k < beam; k++) frontier.Add(next[k].Value);
            }
            return best;
        }
    }
}
