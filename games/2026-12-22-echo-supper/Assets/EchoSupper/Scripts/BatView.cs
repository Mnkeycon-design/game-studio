// Echo Supper - the bat: hangs, breathes, leans into the aim, opens wide to call and gets rounder as the belly fills.
using UnityEngine;
using UnityEngine.UI;

namespace EchoSupper
{
    public class BatView : MonoBehaviour
    {
        public GameAssets assets;
        public Image image;                          // pivot at the feet
        [HideInInspector] public int bat;
        [HideInInspector] public float fullness;     // 0..1
        [HideInInspector] public float lean;         // aim lean in radians

        Mood mood = Mood.Idle;
        float moodTime, pop;

        public void Show(int which) { bat = which; mood = Mood.Idle; moodTime = 0f; Refresh(); }
        public void SetMood(Mood m, float seconds) { mood = m; moodTime = seconds; Refresh(); }
        public void Pop(float amount = 1f) { pop = Mathf.Max(pop, amount); }
        void Refresh() { image.sprite = assets.Bat(bat, mood); }

        void Update()
        {
            float dt = Time.unscaledDeltaTime, t = Time.unscaledTime;
            pop = Mathf.Max(0f, pop - dt * 5f);
            if (moodTime > 0f) { moodTime -= dt; if (moodTime <= 0f) { mood = Mood.Idle; Refresh(); } }
            float angle = lean != 0f ? lean : Mathf.Sin(t * 0.9f) * 0.025f;
            var rt = image.rectTransform;
            rt.localRotation = Quaternion.Euler(0, 0, -angle * Mathf.Rad2Deg);
            rt.localScale = new Vector3(1f + fullness * 0.16f + pop * 0.10f, 1f + Mathf.Sin(t * 2.4f) * 0.012f - pop * 0.06f, 1f);
        }
    }
}
