// Huddle Up - drifting snow behind the huddle. It leans with the coming wind and rushes when a gust hits.
using UnityEngine;
using UnityEngine.UI;

namespace HuddleUp
{
    public class SnowField : MonoBehaviour
    {
        public Image[] flakes;
        [Tooltip("How fast the snow drifts, in frame pixels per second (y down).")]
        public Vector2 wind = new Vector2(-40, 70);

        Vector2 current = new Vector2(-40, 70);
        Vector2 gust;
        float gustTime;

        /// <summary>Snow rushes in this direction (y down) for a moment.</summary>
        public void Rush(Vector2 velocity, float seconds) { gust = velocity; gustTime = seconds; }

        void Update()
        {
            if (flakes == null) return;
            float dt = Time.unscaledDeltaTime;
            gustTime -= dt;
            current = Vector2.Lerp(current, gustTime > 0f ? gust : wind, Mathf.Min(1f, dt * 6f));
            for (int i = 0; i < flakes.Length; i++)
            {
                var rt = flakes[i].rectTransform;
                float depth = 0.4f + (i * 37 % 90) / 100f;
                Vector2 p = rt.anchoredPosition;
                p.x = Mathf.Repeat(p.x + (current.x * depth + Mathf.Sin(Time.unscaledTime + i) * 14f) * dt, UIBuilder.FrameW);
                p.y = -Mathf.Repeat(-p.y + current.y * depth * dt, UIBuilder.FrameH);
                rt.anchoredPosition = p;
            }
        }
    }
}
