// Tiffin Rush - sound effects, the music loop (with a duck under the big stings) and haptics in one place.
// Volumes go through sfxGain and musicGain, ready to be replaced by an AudioMixer.
using UnityEngine;

namespace TiffinRush
{
    public class AudioManager : MonoBehaviour
    {
        const int Voices = 6;
        public AudioSource sfx;          // the first voice; the rest are added at runtime
        public AudioSource music;
        public GameAssets assets;
        [Range(0, 1)] public float sfxGain = 1f, musicGain = 0.32f;

        AudioSource[] voices;            // several sources, so one sound's pitch never bends another
        int next;
        float duck;

        void Awake()
        {
            if (sfx == null) sfx = gameObject.AddComponent<AudioSource>();
            if (music == null) music = gameObject.AddComponent<AudioSource>();
            voices = new AudioSource[Voices];
            voices[0] = sfx;
            for (int i = 1; i < Voices; i++) voices[i] = gameObject.AddComponent<AudioSource>();
            foreach (var v in voices) { v.playOnAwake = false; v.spatialBlend = 0f; }
            music.playOnAwake = false;
            music.loop = true;
            music.spatialBlend = 0f;
            ApplyMute();
        }

        void Start()
        {
            if (assets == null || assets.music == null || music.isPlaying) return;
            music.clip = assets.music;
            music.Play();
        }

        void Update()
        {
            duck = Mathf.Max(0f, duck - Time.unscaledDeltaTime);
            float want = musicGain * (duck > 0f ? 0.38f : 1f);
            music.volume = Mathf.MoveTowards(music.volume, want, Time.unscaledDeltaTime * 0.8f);
        }

        /// <summary>Lowers the music for a moment so a sting can be heard.</summary>
        public void Duck(float seconds = 1.1f) { duck = seconds; }

        /// <summary>The last ten seconds of a train play a little faster.</summary>
        public void Rush(bool on) { if (music != null) music.pitch = on ? 1.08f : 1f; }

        public void ApplyMute()
        {
            bool m = SaveData.Muted;
            foreach (var v in voices) v.mute = m;
            music.mute = m;
        }

        public void ToggleMute()
        {
            SaveData.Muted = !SaveData.Muted;
            SaveData.Save();
            ApplyMute();
        }

        public void Play(AudioClip clip, float volume = 1f, float pitch = 1f)
        {
            if (clip == null || voices == null) return;
            var v = voices[next];
            next = (next + 1) % Voices;
            v.pitch = pitch;
            v.PlayOneShot(clip, volume * sfxGain);
        }

        /// <summary>Haptic hook. Unity's built-in API has one strength; swap in a native plugin for light and heavy taps.</summary>
        public static void Haptic(bool strong = false)
        {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            if (!SaveData.Muted && strong) Handheld.Vibrate();
#endif
        }
    }
}
