// Star Path - one asset that holds every sprite, sound and font the game uses.
// Assets/StarPath/Editor/StarPathSetup.cs fills it in automatically (Assets/StarPath/Resources/StarPathAssets.asset).
using UnityEngine;

namespace StarPath
{
    [CreateAssetMenu(menuName = "Star Path/Game Assets", fileName = "StarPathAssets")]
    public class GameAssets : ScriptableObject
    {
        [Header("Fonts")]
        public Font uiFont;
        public Font titleFont;

        [Header("Sprites")]
        public Sprite background, logo, panel, panelDark, button, card, seaStrip, canoe, cloud, halo, ring, line,
                      particle, sparkle, nightIcon, skyIcon;
        [Tooltip("gold, teal, coral, violet")]
        public Sprite[] stars = new Sprite[GameData.Colours];
        [Tooltip("Same order as GameData.Islands")]
        public Sprite[] islands = new Sprite[8];
        [Tooltip("Same order as GameData.Charms / CharmId")]
        public Sprite[] charms = new Sprite[14];

        [Header("Audio")]
        public AudioClip link, unlink, click, tick, invalid, score, pure, sail, sky, charm, island, lost, win, music;

        public Sprite Star(int colour) => stars != null && colour >= 0 && colour < stars.Length ? stars[colour] : null;
        public Sprite Island(int i) => islands != null && i >= 0 && i < islands.Length ? islands[i] : null;
        public Sprite Charm(CharmId id) => charms != null && (int)id < charms.Length ? charms[(int)id] : null;
    }
}
