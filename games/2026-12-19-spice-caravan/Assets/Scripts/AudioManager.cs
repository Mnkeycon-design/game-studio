// Spice Caravan - sound effects, music loop and haptics in one place.
using UnityEngine;

namespace SpiceCaravan
{
    public class AudioManager : MonoBehaviour
    {
        public AudioSource sfx;
        public AudioSource music;
        public GameAssets assets;

        public static AudioManager Instance { get; private set; }

        void Awake()
        {
            Instance = this;
            if (sfx == null) sfx = gameObject.AddComponent<AudioSource>();
            if (music == null) music = gameObject.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            music.playOnAwake = false;
            music.loop = true;
            music.volume = 0.35f;
            ApplyMute();
        }

        void Start()
        {
            if (assets != null && assets.music != null && !music.isPlaying)
            {
                music.clip = assets.music;
                music.Play();
            }
        }

        public void ApplyMute()
        {
            bool m = SaveData.Muted;
            sfx.mute = m;
            music.mute = m;
        }

        public void ToggleMute()
        {
            SaveData.Muted = !SaveData.Muted;
            SaveData.Save();
            ApplyMute();
        }

        /// <summary>Plays a one-shot with a small random pitch so repeats don't sound robotic.</summary>
        public void Play(AudioClip clip, float volume = 1f, float pitchJitter = 0.05f)
        {
            if (clip == null || sfx == null) return;
            sfx.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            sfx.PlayOneShot(clip, volume);
        }

        /// <summary>Pitched play for rising counters (pitch climbs with each tick).</summary>
        public void PlayPitched(AudioClip clip, float pitch, float volume = 1f)
        {
            if (clip == null || sfx == null) return;
            sfx.pitch = pitch;
            sfx.PlayOneShot(clip, volume);
        }

        /// <summary>Haptic hook. Unity's built-in API has one strength; swap in a native plugin for light/heavy taps.</summary>
        public static void Haptic(bool strong = false)
        {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            if (!SaveData.Muted && strong) Handheld.Vibrate();
#endif
        }
    }
}
