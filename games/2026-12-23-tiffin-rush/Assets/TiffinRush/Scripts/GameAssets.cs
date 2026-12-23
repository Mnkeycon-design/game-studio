// Tiffin Rush - one asset that holds every sprite, sound and font the game uses.
// Editor/TiffinRushSetup.cs fills it in (Assets/TiffinRush/Resources/TiffinRushAssets.asset).
using UnityEngine;

namespace TiffinRush
{
    public enum Pose { Idle, Worry, Cheer, Ride }

    [CreateAssetMenu(menuName = "Tiffin Rush/Game Assets", fileName = "TiffinRushAssets")]
    public class GameAssets : ScriptableObject
    {
        [Header("Fonts")]
        public Font fontSign;                          // Yatra One, after the hand-painted signs of Mumbai's local railway
        public Font fontText;                          // Mukta Bold

        [Header("Street and screens")]
        public Sprite street, logo, train, cart, sign, bike, chai, rays, clock, handMinute, handHour, meterBg, meterFill, coin;
        [Header("Nine-slice pieces")]
        public Sprite panel, board, button, tag, pill;
        [Header("White pieces, tinted from the palette")]
        public Sprite badge, ring, petal, puff, chevron, tick, raindrop;
        [Header("Icons")]
        public Sprite soundOn, soundOff, pause, postmark, stampEmpty, starSilver, starGold;
        [Tooltip("Plain, double and golden tiffins, four colours each")]
        public Sprite[] boxes = new Sprite[12];
        [Tooltip("Idle, worry, cheer and ride for each dabbawala in turn")]
        public Sprite[] people = new Sprite[12];
        public Sprite[] stamps = new Sprite[12], helps = new Sprite[10];

        [Header("Audio")]
        public AudioClip flick, landHeavy, send, coinUp, topple, creak, order, stamp, click, tickTock, horn, whistle, win, fed, lose, chaiPour, unlock, ride, music;
        public AudioClip[] lands = new AudioClip[3];
        [Tooltip("One note per step of the multiplier, climbing D major pentatonic so it always fits the music")]
        public AudioClip[] links = new AudioClip[8];

        public Sprite BoxSprite(Box b) => boxes[(int)b.kind * 4 + b.colour];
        public Sprite Person(int who, Pose pose) => people[who * 4 + (int)pose];
    }
}
