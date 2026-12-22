// Echo Supper - tiny PlayerPrefs wrapper. Every key starts with "es_" so games sharing one project don't clash.
using UnityEngine;

namespace EchoSupper
{
    public static class SaveData
    {
        const string KBest = "es_best", KReach = "es_reach", KRuns = "es_runs", KMute = "es_mute", KTut = "es_tut", KBat = "es_bat";

        public static int BestScore { get => PlayerPrefs.GetInt(KBest, 0); set => PlayerPrefs.SetInt(KBest, value); }
        /// <summary>The furthest night reached; 8 means all seven were finished.</summary>
        public static int Reach { get => PlayerPrefs.GetInt(KReach, 0); set => PlayerPrefs.SetInt(KReach, value); }
        public static int Runs { get => PlayerPrefs.GetInt(KRuns, 0); set => PlayerPrefs.SetInt(KRuns, value); }
        public static int Bat { get => PlayerPrefs.GetInt(KBat, 0); set => PlayerPrefs.SetInt(KBat, value); }
        public static bool Muted { get => PlayerPrefs.GetInt(KMute, 0) == 1; set => PlayerPrefs.SetInt(KMute, value ? 1 : 0); }
        public static bool TutorialSeen { get => PlayerPrefs.GetInt(KTut, 0) == 1; set => PlayerPrefs.SetInt(KTut, value ? 1 : 0); }

        public static bool Unlocked(int bat) => Reach >= GameData.Bats[bat].unlock;
        public static void Save() => PlayerPrefs.Save();
    }
}
