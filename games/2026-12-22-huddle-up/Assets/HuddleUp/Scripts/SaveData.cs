// Huddle Up - tiny PlayerPrefs wrapper: best score, winter reached, the chick album and settings.
// Every key starts with "hu_" so games sharing one project don't clash.
using UnityEngine;

namespace HuddleUp
{
    public static class SaveData
    {
        const string KBest = "hu_best", KWinter = "hu_winter", KRuns = "hu_runs", KMute = "hu_mute", KTut = "hu_tut", KChick = "hu_chick_";

        public static int BestScore { get => PlayerPrefs.GetInt(KBest, 0); set => PlayerPrefs.SetInt(KBest, value); }
        /// <summary>The winter the next run plays (1 = first).</summary>
        public static int Winter { get => PlayerPrefs.GetInt(KWinter, 1); set => PlayerPrefs.SetInt(KWinter, value); }
        public static int Runs { get => PlayerPrefs.GetInt(KRuns, 0); set => PlayerPrefs.SetInt(KRuns, value); }
        public static bool Muted { get => PlayerPrefs.GetInt(KMute, 0) == 1; set => PlayerPrefs.SetInt(KMute, value ? 1 : 0); }
        public static bool TutorialSeen { get => PlayerPrefs.GetInt(KTut, 0) == 1; set => PlayerPrefs.SetInt(KTut, value ? 1 : 0); }

        public static int ChickCount(int chick) => PlayerPrefs.GetInt(KChick + chick, 0);

        /// <summary>Adds a hatched chick to the album. Returns true the first time ever.</summary>
        public static bool AddChick(int chick)
        {
            int n = ChickCount(chick) + 1;
            PlayerPrefs.SetInt(KChick + chick, n);
            return n == 1;
        }

        public static int ChicksFound()
        {
            int n = 0;
            for (int i = 0; i < GameData.ChickCount; i++) if (ChickCount(i) > 0) n++;
            return n;
        }

        public static void Save() => PlayerPrefs.Save();
    }
}
