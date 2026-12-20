// Ocean Churn - one asset that holds every sprite, sound and font the game uses.
// Assets/OceanChurn/Editor/OceanChurnSetup.cs fills it in automatically (Assets/OceanChurn/Resources/OceanChurnAssets.asset).
using UnityEngine;

namespace OceanChurn
{
    [CreateAssetMenu(menuName = "Ocean Churn/Game Assets", fileName = "OceanChurnAssets")]
    public class GameAssets : ScriptableObject
    {
        [Header("Fonts")]
        public Font uiFont;
        public Font titleFont;

        [Header("Sprites")]
        public Sprite background, logo, panel, panelDark, button, card, reelWindow, payline;
        [Tooltip("Same order as the Sym enum (Pearl ... Poison)")]
        public Sprite[] symbols = new Sprite[9];
        public Sprite mandara, rope, nectar, venomOn, venomOff, particle, sparkle, bubble, horse, tree, tortoise;
        [Tooltip("Same order as GameData.Boons")]
        public Sprite[] boonIcons = new Sprite[14];
        [Tooltip("Same order as GameData.Tides")]
        public Sprite[] treasureIcons = new Sprite[8];

        [Header("Audio")]
        public AudioClip churn, reelTick, reelStop, click, coin, pair, triple, bank, poison, halahala, shield,
                         boon, combo, win, lose, levelUp, jackpot, music;

        public Sprite Symbol(Sym s) => symbols != null && (int)s < symbols.Length ? symbols[(int)s] : null;
        public Sprite BoonIcon(BoonId id) => boonIcons != null && (int)id < boonIcons.Length ? boonIcons[(int)id] : null;
    }
}
