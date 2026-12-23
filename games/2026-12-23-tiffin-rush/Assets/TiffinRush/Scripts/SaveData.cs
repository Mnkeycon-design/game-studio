// Tiffin Rush - tiny PlayerPrefs wrapper. Every key starts with "tr_" so games sharing one project don't clash.
using UnityEngine;

namespace TiffinRush
{
    public static class SaveData
    {
        const string KBest = "tr_best", KRuns = "tr_runs", KMute = "tr_mute", KTut = "tr_tut", KStamps = "tr_stamps";

        public static int BestScore { get => PlayerPrefs.GetInt(KBest, 0); set => PlayerPrefs.SetInt(KBest, value); }
        public static int Runs { get => PlayerPrefs.GetInt(KRuns, 0); set => PlayerPrefs.SetInt(KRuns, value); }
        public static bool Muted { get => PlayerPrefs.GetInt(KMute, 0) == 1; set => PlayerPrefs.SetInt(KMute, value ? 1 : 0); }
        public static bool TutorialSeen { get => PlayerPrefs.GetInt(KTut, 0) == 1; set => PlayerPrefs.SetInt(KTut, value ? 1 : 0); }

        /// <summary>Orders met in each of the twelve neighbourhoods, kept as "3,0,1,...".</summary>
        public static int[] Stamps
        {
            get
            {
                var all = new int[GameData.Stops.Length];
                var parts = PlayerPrefs.GetString(KStamps, "").Split(',');
                for (int i = 0; i < all.Length && i < parts.Length; i++) if (int.TryParse(parts[i], out int n)) all[i] = Mathf.Max(0, n);
                return all;
            }
            set => PlayerPrefs.SetString(KStamps, string.Join(",", System.Array.ConvertAll(value, n => n.ToString(System.Globalization.CultureInfo.InvariantCulture))));
        }
        public static void Save() => PlayerPrefs.Save();
    }
}
