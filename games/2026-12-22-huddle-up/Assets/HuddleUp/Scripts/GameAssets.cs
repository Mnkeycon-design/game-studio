// Huddle Up - one asset that holds every sprite, sound and font the game uses.
// Assets/HuddleUp/Editor/HuddleUpSetup.cs fills it in automatically (Assets/HuddleUp/Resources/HuddleUpAssets.asset).
using UnityEngine;

namespace HuddleUp
{
    [CreateAssetMenu(menuName = "Huddle Up/Game Assets", fileName = "HuddleUpAssets")]
    public class GameAssets : ScriptableObject
    {
        [Header("Font")]
        public Font font;

        [Header("Screens")]
        public Sprite background, logo, panel, panelDark, button, card, pip;
        [Header("Huddle")]
        public Sprite penguinWarm, penguinOk, penguinCold, glow, mat, matWarm, select, badge, chill, wind, windHowl, path, pathOut;
        [Tooltip("none (empty), plain, speckled, golden")]
        public Sprite[] eggs = new Sprite[4];
        public Sprite eggFrozen;
        [Header("Effects")]
        public Sprite streak, particle, sparkle, heart, rays;
        [Header("Collections")]
        [Tooltip("Same order as GameData.Perks")]
        public Sprite[] perks = new Sprite[12];
        [Tooltip("Same order as GameData.Chicks")]
        public Sprite[] chicks = new Sprite[12];

        [Header("Audio")]
        public AudioClip shuffle, click, tick, windClip, howl, chillClip, freeze, warm, score, big, perk, calm, hatch, chick, win, lose, music;

        public Sprite EggSprite(Egg e) => e == Egg.None ? null : eggs[(int)e];
        public Sprite Penguin(int warmth) => warmth >= GameData.Toasty ? penguinWarm : warmth <= 1 ? penguinCold : penguinOk;
        public Sprite Perk(PerkId id) => perks[(int)id];
    }
}
