// Spice Caravan - pure scoring logic (no Unity objects), so it is easy to unit test.
// Score = (dish base coins + values of scoring dice + coin bonuses) x (dish mult + mult bonuses) x (mult multipliers)
using System.Collections.Generic;

namespace SpiceCaravan
{
    /// <summary>One card trigger, shown to the player during the cook animation.</summary>
    public struct CardTrigger
    {
        public int cardSlot;     // index in the owned-card list
        public string label;     // e.g. "+4 Mult" or "x2 Mult"
        public int addCoins;     // applied in order during the cook animation
        public float addMult;
        public float mulMult;    // 1 = no change
        public CardTrigger(int slot, string l, int coins = 0, float add = 0f, float mul = 1f)
        { cardSlot = slot; label = l; addCoins = coins; addMult = add; mulMult = mul; }
    }

    public class ScoreResult
    {
        public Dish dish;
        public bool[] scoring = new bool[GameData.DiceCount]; // which dice count toward the dish
        public int baseCoins;    // dish base coins
        public int diceCoins;    // sum of scoring dice values
        public int bonusCoins;   // from cards
        public float mult;       // final mult after all cards
        public int baseMult;
        public List<CardTrigger> triggers = new List<CardTrigger>();
        public int Coins => baseCoins + diceCoins + bonusCoins;
        public int Total => (int)(Coins * mult);
    }

    /// <summary>Context of the cook being scored (needed by some cards).</summary>
    public struct CookContext
    {
        public int rerollsLeft;
        public bool lastCookInTown;
    }

    public static class ScoreCalculator
    {
        /// <summary>Finds the best dish for five faces and marks which dice score.</summary>
        public static Dish Evaluate(int[] faces, bool[] scoringOut)
        {
            int[] counts = new int[6];
            foreach (int f in faces) counts[f]++;

            int maxCount = 0, maxFace = -1, distinct = 0;
            for (int f = 0; f < 6; f++)
            {
                if (counts[f] > 0) distinct++;
                if (counts[f] > maxCount || (counts[f] == maxCount && counts[f] > 0 && f > maxFace)) { maxCount = counts[f]; maxFace = f; }
            }
            int pairs = 0;
            for (int f = 0; f < 6; f++) if (counts[f] == 2) pairs++;

            for (int i = 0; i < faces.Length; i++) scoringOut[i] = false;

            if (maxCount == 5) { MarkAll(scoringOut); return Dish.SultansBanquet; }
            if (maxCount == 4) { MarkFace(faces, maxFace, scoringOut); return Dish.SaffronFeast; }
            if (maxCount == 3 && pairs == 1) { MarkAll(scoringOut); return Dish.RoyalBiryani; }
            if (distinct == 5) { MarkAll(scoringOut); return Dish.CaravanMedley; }
            if (maxCount == 3) { MarkFace(faces, maxFace, scoringOut); return Dish.Pilaf; }
            if (pairs == 2)
            {
                for (int f = 0; f < 6; f++) if (counts[f] == 2) MarkFace(faces, f, scoringOut);
                return Dish.TwinKebabs;
            }
            if (pairs == 1)
            {
                for (int f = 5; f >= 0; f--) if (counts[f] == 2) { MarkFace(faces, f, scoringOut); break; }
                return Dish.SpicedChai;
            }
            // Flatbread: only the single highest die scores.
            int best = 0;
            for (int i = 1; i < faces.Length; i++) if (faces[i] > faces[best]) best = i;
            scoringOut[best] = true;
            return Dish.Flatbread;
        }

        static void MarkAll(bool[] s) { for (int i = 0; i < s.Length; i++) s[i] = true; }
        static void MarkFace(int[] faces, int face, bool[] s) { for (int i = 0; i < faces.Length; i++) if (faces[i] == face) s[i] = true; }

        /// <summary>Full score with caravan cards applied in order: additive first, then multipliers.</summary>
        public static ScoreResult Score(int[] faces, IList<CardId> cards, CookContext ctx)
        {
            var r = new ScoreResult();
            r.dish = Evaluate(faces, r.scoring);
            DishDef d = GameData.Dishes[(int)r.dish];
            r.baseCoins = d.baseCoins;
            r.baseMult = d.baseMult;

            int scoringCount = 0, pepper = 0, chili = 0;
            bool saffron = false;
            for (int i = 0; i < faces.Length; i++)
            {
                if (!r.scoring[i]) continue;
                scoringCount++;
                r.diceCoins += GameData.SpiceValue(faces[i]);
                if (faces[i] == (int)Spice.Pepper) pepper++;
                if (faces[i] == (int)Spice.Chili) chili++;
                if (faces[i] == (int)Spice.Saffron) saffron = true;
            }

            float addMult = 0f;
            // Pass 1: additive cards.
            for (int s = 0; s < cards.Count; s++)
            {
                switch (cards[s])
                {
                    case CardId.ClayOven: addMult += 4; r.triggers.Add(new CardTrigger(s, "+4 Mult", 0, 4)); break;
                    case CardId.CopperPot: r.bonusCoins += 25; r.triggers.Add(new CardTrigger(s, "+25 Coins", 25)); break;
                    case CardId.PepperTrader:
                        if (pepper > 0) { r.bonusCoins += 12 * pepper; r.triggers.Add(new CardTrigger(s, "+" + (12 * pepper) + " Coins", 12 * pepper)); }
                        break;
                    case CardId.TwinFlutes:
                        if (r.dish == Dish.SpicedChai || r.dish == Dish.TwinKebabs) { addMult += 8; r.triggers.Add(new CardTrigger(s, "+8 Mult", 0, 8)); }
                        break;
                    case CardId.RoadMap:
                        if (r.dish == Dish.CaravanMedley) { addMult += 10; r.triggers.Add(new CardTrigger(s, "+10 Mult", 0, 10)); }
                        break;
                    case CardId.PatientCook:
                        if (ctx.rerollsLeft > 0) { addMult += 3 * ctx.rerollsLeft; r.triggers.Add(new CardTrigger(s, "+" + (3 * ctx.rerollsLeft) + " Mult", 0, 3 * ctx.rerollsLeft)); }
                        break;
                    case CardId.ChiliFire:
                        if (chili > 0) { addMult += 3 * chili; r.triggers.Add(new CardTrigger(s, "+" + (3 * chili) + " Mult", 0, 3 * chili)); }
                        break;
                }
            }
            float mult = d.baseMult + addMult;
            // Pass 2: multiplier cards, in the order the player owns them.
            for (int s = 0; s < cards.Count; s++)
            {
                switch (cards[s])
                {
                    case CardId.SaffronGuild:
                        if (saffron) { mult *= 2f; r.triggers.Add(new CardTrigger(s, "x2 Mult", 0, 0, 2f)); }
                        break;
                    case CardId.FeastDrum:
                        if (r.dish == Dish.RoyalBiryani || r.dish == Dish.SaffronFeast || r.dish == Dish.SultansBanquet) { mult *= 2f; r.triggers.Add(new CardTrigger(s, "x2 Mult", 0, 0, 2f)); }
                        break;
                    case CardId.LastLamp:
                        if (ctx.lastCookInTown) { mult *= 2f; r.triggers.Add(new CardTrigger(s, "x2 Mult", 0, 0, 2f)); }
                        break;
                    case CardId.CardamomCharm:
                        if (scoringCount == GameData.DiceCount) { mult *= 1.5f; r.triggers.Add(new CardTrigger(s, "x1.5 Mult", 0, 0, 1.5f)); }
                        break;
                }
            }
            r.mult = mult;
            return r;
        }
    }
}
