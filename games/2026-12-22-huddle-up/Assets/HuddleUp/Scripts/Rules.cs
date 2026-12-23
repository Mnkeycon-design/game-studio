// Huddle Up - the rules, with no Unity drawing code: the huddle, the shuffle, gusts, body heat, scoring, perks, hatching.
// Kept separate so it can be tested on its own. WebPreview/logic.js mirrors it line for line, including the random
// numbers, so one seed plays the same storm in both.
using System;
using System.Collections.Generic;

namespace HuddleUp
{
    [Serializable]
    public struct Gust
    {
        /// <summary>The side the wind comes from: 0 E, 1 SE, 2 SW, 3 W, 4 NW, 5 NE.</summary>
        public int from;
        public bool howl;
    }

    /// <summary>One gust's score: warmth of the biggest warm group x Mult x perk multipliers.</summary>
    public class GustScore
    {
        public List<int> group = new List<int>();
        public int points, mult, xmult = 1, total;
        /// <summary>Perks that changed this score (their slots wiggle).</summary>
        public readonly List<PerkId> notes = new List<PerkId>();
    }

    /// <summary>Everything that happened in one turn, in order, for the animation.</summary>
    public class TurnResult
    {
        public int[] path, afterMove, chill, afterWind, afterHeat;
        public readonly List<int> frozen = new List<int>(), saved = new List<int>();
        public GustScore score;
        /// <summary>True when the wind drops after this gust and a perk can be picked.</summary>
        public bool calm;
        /// <summary>Set by Forecast only: the state after the turn.</summary>
        public RunState state;
    }

    public struct Hatched { public int cell, chick; }

    /// <summary>The hexagon of 19 places: 0 is the middle, 1-6 the inner ring, 7-18 the outer ring.</summary>
    public static class Hex
    {
        // E, SE, SW, W, NW, NE in axial coordinates (r grows downwards)
        public static readonly int[,] Dirs = { { 1, 0 }, { 0, 1 }, { -1, 1 }, { -1, 0 }, { 0, -1 }, { 1, -1 } };
        public static readonly int[] Q = new int[GameData.Cells], R = new int[GameData.Cells], Ring = new int[GameData.Cells];
        /// <summary>Neigh[cell, dir] is the next cell on that side, or -1 for open snow.</summary>
        public static readonly int[,] Neigh = new int[GameData.Cells, 6];

        static Hex()
        {
            int n = 1;
            for (int ring = 1; ring <= 2; ring++)
            {
                int q = Dirs[4, 0] * ring, r = Dirs[4, 1] * ring;
                for (int side = 0; side < 6; side++)
                    for (int k = 0; k < ring; k++)
                    {
                        Q[n] = q; R[n] = r; Ring[n] = ring; n++;
                        q += Dirs[side, 0]; r += Dirs[side, 1];
                    }
            }
            for (int i = 0; i < GameData.Cells; i++)
                for (int d = 0; d < 6; d++) Neigh[i, d] = CellAt(Q[i] + Dirs[d, 0], R[i] + Dirs[d, 1]);
        }

        static int CellAt(int q, int r)
        {
            for (int i = 0; i < GameData.Cells; i++) if (Q[i] == q && R[i] == r) return i;
            return -1;
        }
    }

    /// <summary>One winter (run) of 12 gusts.</summary>
    public class RunState
    {
        public uint seed;
        public int winter, turn, score, bestGust, chances, lost;
        public bool over, won;
        public int[] warm = new int[GameData.Cells], id = new int[GameData.Cells];
        public Egg[] egg = new Egg[GameData.Cells];
        public Gust[] gusts = new Gust[GameData.Gusts];
        public List<PerkId> perks = new List<PerkId>();

        RunState() { }

        public RunState(uint seed, int winter)
        {
            this.seed = seed;
            this.winter = Math.Max(1, winter);
            for (int i = 0; i < GameData.Cells; i++) { id[i] = i; egg[i] = Egg.Plain; warm[i] = 3 + Range(3); }
            // one golden and three speckled eggs always start on the cold outer ring
            var outer = new List<int>();
            for (int i = 7; i < GameData.Cells; i++) outer.Add(i);
            for (int k = 0; k < 4; k++)
            {
                int j = Range(outer.Count);
                egg[outer[j]] = k == 0 ? Egg.Golden : Egg.Speckled;
                outer.RemoveAt(j);
            }
            // the wind: never the same side twice in a row; howling gusts from gust 3 on
            int last = -1;
            for (int g = 0; g < GameData.Gusts; g++)
            {
                int d = Range(last < 0 ? 6 : 5);
                if (last >= 0 && d >= last) d++;
                gusts[g].from = d;
                last = d;
            }
            int howls = GameData.HowlCount(this.winter);
            while (howls > 0)
            {
                int g = 2 + Range(GameData.Gusts - 2);
                if (!gusts[g].howl) { gusts[g].howl = true; howls--; }
            }
        }

        // ------------------------------------------------------------------ random numbers (mulberry32, same as the web version)
        uint Next()
        {
            unchecked
            {
                seed += 0x6D2B79F5u;
                uint t = seed;
                t = (t ^ (t >> 15)) * (t | 1u);
                t ^= t + (t ^ (t >> 7)) * (t | 61u);
                return t ^ (t >> 14);
            }
        }
        int Range(int n) => (int)(Next() % (uint)n);

        // ------------------------------------------------------------------ helpers
        public bool Has(PerkId p) => perks.Contains(p);
        public int Quota => GameData.Quota(winter);
        public Gust Current => gusts[Math.Min(turn, GameData.Gusts - 1)];

        public int EggCount()
        {
            int n = 0;
            for (int i = 0; i < GameData.Cells; i++) if (egg[i] != Egg.None) n++;
            return n;
        }

        /// <summary>How much each cell is chilled by a gust: the front penguin of every row takes the wind,
        /// and a howling gust also reaches the one behind.</summary>
        public int[] Chill(Gust gust)
        {
            var res = new int[GameData.Cells];
            for (int i = 0; i < GameData.Cells; i++)
            {
                int front = Hex.Neigh[i, gust.from];
                if (front < 0) res[i] = gust.howl ? (Has(PerkId.ThickFeathers) ? 2 : 3) : 2;
                else if (gust.howl && Hex.Neigh[front, gust.from] < 0) res[i] = 1;
            }
            return res;
        }

        /// <summary>The cells a tap moves, from the tapped cell to the middle. The tapped penguin goes to the middle
        /// and each of the others steps one place out.</summary>
        public int[] Path(int i)
        {
            if (i == 0) return new[] { 0 };
            if (Hex.Ring[i] == 1) return new[] { i, 0 };
            int pick = -1;
            for (int n = 1; n <= 6; n++)            // the warmer of the inner neighbours takes the cold spot
            {
                bool touches = false;
                for (int d = 0; d < 6; d++) if (Hex.Neigh[i, d] == n) touches = true;
                if (touches && (pick < 0 || warm[n] > warm[pick])) pick = n;
            }
            return new[] { i, pick, 0 };
        }

        int[] Shuffle(int i)
        {
            int[] p = Path(i);
            int w = warm[p[0]], d = id[p[0]];
            Egg e = egg[p[0]];
            for (int k = 0; k < p.Length - 1; k++)
            {
                warm[p[k]] = Math.Min(GameData.MaxWarm, warm[p[k + 1]] + (Has(PerkId.BellySlide) ? 2 : 0));
                egg[p[k]] = egg[p[k + 1]];
                id[p[k]] = id[p[k + 1]];
            }
            warm[0] = w; egg[0] = e; id[0] = d;
            return p;
        }

        /// <summary>Biggest group of touching penguins with 4+ warmth.</summary>
        public static List<int> WarmGroup(int[] warm)
        {
            var seen = new bool[GameData.Cells];
            var best = new List<int>();
            for (int i = 0; i < GameData.Cells; i++)
            {
                if (seen[i] || warm[i] < GameData.Toasty) continue;
                var group = new List<int> { i };
                seen[i] = true;
                for (int k = 0; k < group.Count; k++)
                    for (int d = 0; d < 6; d++)
                    {
                        int n = Hex.Neigh[group[k], d];
                        if (n >= 0 && !seen[n] && warm[n] >= GameData.Toasty) { seen[n] = true; group.Add(n); }
                    }
                if (group.Count > best.Count) best = group;
            }
            return best;
        }

        GustScore Score(int gustIndex)
        {
            var res = new GustScore { group = WarmGroup(warm) };
            res.mult = res.group.Count;
            int speckled = 0, inner = 0, coldest = GameData.MaxWarm;
            bool golden = false;
            foreach (int i in res.group)
            {
                res.points += warm[i];
                if (egg[i] == Egg.Speckled) speckled++;
                if (egg[i] == Egg.Golden) golden = true;
                if (i < 7) inner++;
            }
            for (int i = 0; i < GameData.Cells; i++) coldest = Math.Min(coldest, warm[i]);
            if (res.group.Count >= 10 && Has(PerkId.BigHuddle)) { res.mult += 5; res.notes.Add(PerkId.BigHuddle); }
            if (speckled > 0 && Has(PerkId.SpeckledSong)) { res.mult += 2 * speckled; res.notes.Add(PerkId.SpeckledSong); }
            if (inner == 7 && Has(PerkId.ToastyMiddle)) { res.xmult *= 2; res.notes.Add(PerkId.ToastyMiddle); }
            if (golden && Has(PerkId.GoldenGlow)) { res.xmult *= 2; res.notes.Add(PerkId.GoldenGlow); }
            if (gusts[gustIndex].howl && Has(PerkId.StormDancers)) { res.xmult *= 3; res.notes.Add(PerkId.StormDancers); }
            if (coldest >= 1 && Has(PerkId.NoOneCold)) { res.xmult *= 2; res.notes.Add(PerkId.NoOneCold); }
            if (gustIndex % GameData.Storm == GameData.Storm - 1 && Has(PerkId.FinalPush)) { res.xmult *= 3; res.notes.Add(PerkId.FinalPush); }
            res.total = res.points * res.mult * res.xmult;
            return res;
        }

        // ------------------------------------------------------------------ a turn
        /// <summary>One turn: shuffle, then the gust, then body heat, then the score.</summary>
        public TurnResult Play(int i)
        {
            if (over) return null;
            var res = new TurnResult { path = Shuffle(i) };
            res.afterMove = (int[])warm.Clone();
            res.chill = Chill(gusts[turn]);
            for (int c = 0; c < GameData.Cells; c++)
            {
                warm[c] = Math.Max(0, warm[c] - res.chill[c]);
                if (warm[c] == 0 && egg[c] != Egg.None)
                {
                    if (chances > 0) { chances--; warm[c] = 2; res.saved.Add(c); }
                    else { egg[c] = Egg.None; lost++; res.frozen.Add(c); }
                }
            }
            res.afterWind = (int[])warm.Clone();
            for (int c = 0; c < GameData.Cells; c++)
            {
                int heat = c == 0 ? 2 : (res.chill[c] == 0 ? 1 : 0);
                if (Hex.Ring[c] == 2 && res.chill[c] == 0 && Has(PerkId.LeeSide)) heat++;
                warm[c] = Math.Min(GameData.MaxWarm, warm[c] + heat);
            }
            res.afterHeat = (int[])warm.Clone();
            res.score = Score(turn);
            score += res.score.total;
            bestGust = Math.Max(bestGust, res.score.total);
            turn++;
            if (EggCount() < Quota) { over = true; won = false; }
            else if (turn >= GameData.Gusts) { over = true; won = true; }
            else res.calm = turn % GameData.Storm == 0;
            return res;
        }

        public RunState Copy()
        {
            return new RunState
            {
                seed = seed, winter = winter, turn = turn, score = score, bestGust = bestGust, chances = chances, lost = lost, over = over, won = won,
                warm = (int[])warm.Clone(), id = (int[])id.Clone(), egg = (Egg[])egg.Clone(), gusts = gusts, perks = new List<PerkId>(perks),
            };
        }

        /// <summary>What would happen if the player tapped cell i (nothing changes).</summary>
        public TurnResult Forecast(int i)
        {
            var c = Copy();
            var res = c.Play(i);
            res.state = c;
            return res;
        }

        // ------------------------------------------------------------------ perks, hatching, bonus
        /// <summary>Three different perks the player doesn't have yet.</summary>
        public List<PerkId> Offers()
        {
            var pool = new List<PerkId>();
            for (int p = 0; p < GameData.Perks.Length; p++) if (!Has((PerkId)p)) pool.Add((PerkId)p);
            var res = new List<PerkId>();
            while (res.Count < 3) { int j = Range(pool.Count); res.Add(pool[j]); pool.RemoveAt(j); }
            return res;
        }

        public void PickPerk(PerkId p)
        {
            perks.Add(p);
            if (p == PerkId.SecondChance) chances += 3;
            if (p == PerkId.FishSupper) for (int c = 0; c < GameData.Cells; c++) warm[c] = Math.Min(GameData.MaxWarm, warm[c] + 2);
        }

        /// <summary>Hatches the saved golden and speckled eggs into chicks for the album.</summary>
        public List<Hatched> Hatch()
        {
            var res = new List<Hatched>();
            for (int pass = (int)Egg.Golden; pass >= (int)Egg.Speckled; pass--)
                for (int i = 0; i < GameData.Cells; i++)
                {
                    if ((int)egg[i] != pass) continue;
                    bool golden = pass == (int)Egg.Golden;
                    int c = golden ? GameData.FirstGolden : 0, to = golden ? GameData.ChickCount : GameData.FirstGolden;
                    int roll = Range(100);
                    while (c < to - 1 && roll >= GameData.Chicks[c].weight) { roll -= GameData.Chicks[c].weight; c++; }
                    res.Add(new Hatched { cell = i, chick = c });
                }
            return res;
        }

        public int EggBonus()
        {
            int n = 0;
            for (int i = 0; i < GameData.Cells; i++) n += GameData.EggValue[(int)egg[i]];
            return n;
        }

        // ------------------------------------------------------------------ hint
        static readonly int[] Worth = { 0, 1, 3, 6 };

        double Value(TurnResult o)
        {
            var st = o.state;
            int[] next = st.turn < GameData.Gusts ? st.Chill(st.gusts[st.turn]) : null;
            double v = 0;
            for (int i = 0; i < GameData.Cells; i++)
            {
                if (st.egg[i] == Egg.None) continue;
                int w = Worth[(int)st.egg[i]];
                v += w * 100;
                int left = st.warm[i] - (next != null ? next[i] : 0);
                if (left <= 0) v -= w * 45;
                v += Math.Min(st.warm[i], 4) * 3 * (st.egg[i] == Egg.Plain ? 1 : 1.5);
            }
            return v + o.score.total * 0.02;
        }

        /// <summary>A good move for the idle hint: looks at this gust and the next one, which are both on screen.</summary>
        public int BestMove()
        {
            int best = 0;
            double bv = double.MinValue;
            for (int i = 0; i < GameData.Cells; i++)
            {
                double v = Value(Forecast(i));
                if (v > bv) { bv = v; best = i; }
            }
            return best;
        }
    }
}
