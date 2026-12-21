// Star Path - tiny PlayerPrefs wrapper for the meta loop: best score, furthest island, runs played,
// the island logbook and settings. Every key starts with "sp_" so games sharing one project don't clash.
using UnityEngine;

namespace StarPath
{
    public static class SaveData
    {
        const string KBest = "sp_best", KBestIsland = "sp_best_island", KRuns = "sp_runs", KMute = "sp_mute",
                     KTut = "sp_tutorial", KLog = "sp_log_";

        public static int BestScore { get => PlayerPrefs.GetInt(KBest, 0); set => PlayerPrefs.SetInt(KBest, value); }
        /// <summary>Most islands reached in one voyage (0 to 8).</summary>
        public static int BestIsland { get => PlayerPrefs.GetInt(KBestIsland, 0); set => PlayerPrefs.SetInt(KBestIsland, value); }
        public static int RunsPlayed { get => PlayerPrefs.GetInt(KRuns, 0); set => PlayerPrefs.SetInt(KRuns, value); }
        public static bool Muted { get => PlayerPrefs.GetInt(KMute, 0) == 1; set => PlayerPrefs.SetInt(KMute, value ? 1 : 0); }
        public static bool TutorialSeen { get => PlayerPrefs.GetInt(KTut, 0) == 1; set => PlayerPrefs.SetInt(KTut, value ? 1 : 0); }

        /// <summary>How many times the canoe has landed on an island.</summary>
        public static int IslandCount(int island) => PlayerPrefs.GetInt(KLog + island, 0);

        /// <summary>Records a landing. Returns true the first time ever (a new logbook page).</summary>
        public static bool RecordIsland(int island)
        {
            int n = IslandCount(island) + 1;
            PlayerPrefs.SetInt(KLog + island, n);
            return n == 1;
        }

        public static int IslandsFound()
        {
            int n = 0;
            for (int i = 0; i < GameData.Islands.Length; i++) if (IslandCount(i) > 0) n++;
            return n;
        }

        public static void Save() => PlayerPrefs.Save();
    }
}
