// Spice Caravan - one asset that holds every sprite, sound and font the game uses.
// Assets/SpiceCaravan/Editor/SpiceCaravanSetup.cs fills it in automatically (Assets/SpiceCaravan/Resources/SpiceCaravanAssets.asset).
using UnityEngine;

namespace SpiceCaravan
{
    [CreateAssetMenu(menuName = "Spice Caravan/Game Assets", fileName = "SpiceCaravanAssets")]
    public class GameAssets : ScriptableObject
    {
        [Header("Fonts")]
        public Font uiFont;
        public Font titleFont;

        [Header("Sprites")]
        public Sprite background;
        public Sprite logo;
        public Sprite panel, panelDark, button, card;
        public Sprite[] dieFaces = new Sprite[6];
        public Sprite dieHeld, dieBlank;
        public Sprite[] spiceIcons = new Sprite[6];
        public Sprite coin, particle, sparkle, bowl, bowlEmpty;
        public Sprite camel, camelGuard, bandit, wheel, wheelPointer;
        [Tooltip("Same order as GameData.Cards")]
        public Sprite[] cardIcons = new Sprite[14];

        [Header("Audio")]
        public AudioClip roll, hold, click, coinSfx, tick, cook, cardSfx, wheelTick, banditSfx, guard, win, lose, levelUp, music;

        public Sprite CardIcon(CardId id)
        {
            int i = (int)id;
            return cardIcons != null && i < cardIcons.Length ? cardIcons[i] : null;
        }
    }
}
