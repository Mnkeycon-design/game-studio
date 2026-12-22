// Echo Supper - one asset that holds every sprite, sound, font and shader the game uses.
// Editor/EchoSupperSetup.cs fills it in (Assets/EchoSupper/Resources/EchoSupperAssets.asset).
using UnityEngine;

namespace EchoSupper
{
    public enum Mood { Idle, Call, Happy, Sad }

    [CreateAssetMenu(menuName = "Echo Supper/Game Assets", fileName = "EchoSupperAssets")]
    public class GameAssets : ScriptableObject
    {
        [Header("Fonts and shader")]
        public Font fontHeavy;
        public Font fontBold;
        [Tooltip("Optional: echo ripples on the cave wall. The game falls back to a plain background without it.")]
        public Shader caveShader;

        [Header("Screens")]
        public Sprite cave, logo, panel, panelDark, card, button, meterBg, meterFill;
        [Header("White pieces, tinted from the palette")]
        public Sprite badge, badgeRing, ring, glow, particle, scale, sparkle, rays, callPip, arrow, soundOn, soundOff, padlock;
        [Header("Cave life")]
        public Sprite crystal, alert, mothFuzz, mothTail, headMoth;
        public Sprite[] moths = new Sprite[3], mothsAlert = new Sprite[3], heads = new Sprite[4], moons = new Sprite[7], traits = new Sprite[12];
        [Tooltip("Four moods (idle, call, happy, sad) for each bat in turn")]
        public Sprite[] bats = new Sprite[16];

        [Header("Audio")]
        public AudioClip call, gold, startle, climb, tail, crystalPing, escape, click, tick, cardPick, mothCard, full, win, lose, unlock, music;
        public AudioClip[] munch = new AudioClip[2];
        [Tooltip("One note per bounce, climbing A minor pentatonic so it always fits the music")]
        public AudioClip[] echo = new AudioClip[8];

        public Sprite Bat(int bat, Mood mood) => bats[bat * 4 + (int)mood];
    }
}
