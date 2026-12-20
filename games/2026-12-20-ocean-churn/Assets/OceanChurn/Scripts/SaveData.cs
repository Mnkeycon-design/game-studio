// Ocean Churn - tiny PlayerPrefs wrapper for the meta loop:
// best score, furthest tide, runs played, the treasure collection and settings.
using UnityEngine;

namespace OceanChurn
{
    public static class SaveData
    {
        const string KBest = "oc_best", KTide = "oc_tide", KRuns = "oc_runs", KMute = "oc_mute",
                     KTut = "oc_tutorial", KTreasure = "oc_treasure_", KJackpots = "oc_jackpots";

        public static int BestScore { get => PlayerPrefs.GetInt(KBest, 0); set => PlayerPrefs.SetInt(KBest, value); }
        /// <summary>Most tides cleared in one run (0 to 8).</summary>
        public static int BestTide { get => PlayerPrefs.GetInt(KTide, 0); set => PlayerPrefs.SetInt(KTide, value); }
        public static int RunsPlayed { get => PlayerPrefs.GetInt(KRuns, 0); set => PlayerPrefs.SetInt(KRuns, value); }
        public static int Jackpots { get => PlayerPrefs.GetInt(KJackpots, 0); set => PlayerPrefs.SetInt(KJackpots, value); }
        public static bool Muted { get => PlayerPrefs.GetInt(KMute, 0) == 1; set => PlayerPrefs.SetInt(KMute, value ? 1 : 0); }
        public static bool TutorialSeen { get => PlayerPrefs.GetInt(KTut, 0) == 1; set => PlayerPrefs.SetInt(KTut, value ? 1 : 0); }

        /// <summary>How many times a treasure has risen (one per tide cleared).</summary>
        public static int TreasureCount(int tide) => PlayerPrefs.GetInt(KTreasure + tide, 0);

        /// <summary>Records a risen treasure. Returns true the first time it ever rises.</summary>
        public static bool RecordTreasure(int tide)
        {
            int n = TreasureCount(tide) + 1;
            PlayerPrefs.SetInt(KTreasure + tide, n);
            return n == 1;
        }

        public static int TreasuresFound()
        {
            int n = 0;
            for (int i = 0; i < GameData.Tides.Length; i++) if (TreasureCount(i) > 0) n++;
            return n;
        }

        public static void Save() => PlayerPrefs.Save();
    }
}
