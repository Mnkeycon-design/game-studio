// Spice Caravan - tiny PlayerPrefs wrapper for the meta loop:
// best score, furthest town, runs played, the recipe book and settings.
using UnityEngine;

namespace SpiceCaravan
{
    public static class SaveData
    {
        const string KBest = "sc_best", KTown = "sc_town", KRuns = "sc_runs", KMute = "sc_mute",
                     KTut = "sc_tutorial", KDish = "sc_dish_";

        public static int BestScore { get => PlayerPrefs.GetInt(KBest, 0); set => PlayerPrefs.SetInt(KBest, value); }
        public static int BestTown { get => PlayerPrefs.GetInt(KTown, 0); set => PlayerPrefs.SetInt(KTown, value); }
        public static int RunsPlayed { get => PlayerPrefs.GetInt(KRuns, 0); set => PlayerPrefs.SetInt(KRuns, value); }
        public static bool Muted { get => PlayerPrefs.GetInt(KMute, 0) == 1; set => PlayerPrefs.SetInt(KMute, value ? 1 : 0); }
        public static bool TutorialSeen { get => PlayerPrefs.GetInt(KTut, 0) == 1; set => PlayerPrefs.SetInt(KTut, value ? 1 : 0); }

        /// <summary>How many times a dish has ever been cooked (the recipe book).</summary>
        public static int DishCount(Dish d) => PlayerPrefs.GetInt(KDish + (int)d, 0);

        /// <summary>Records a cooked dish. Returns true the first time it is ever cooked.</summary>
        public static bool RecordDish(Dish d)
        {
            int n = DishCount(d) + 1;
            PlayerPrefs.SetInt(KDish + (int)d, n);
            return n == 1;
        }

        public static int RecipesFound()
        {
            int n = 0;
            for (int i = 0; i < GameData.Dishes.Length; i++) if (DishCount((Dish)i) > 0) n++;
            return n;
        }

        public static void Save() => PlayerPrefs.Save();
    }
}
