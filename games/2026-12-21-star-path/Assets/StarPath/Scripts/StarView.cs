// Star Path - one cell of the sky: the star, its halo (blazing stars), the selection ring and a cloud.
using UnityEngine;
using UnityEngine.UI;

namespace StarPath
{
    public class StarView : MonoBehaviour
    {
        public Image halo, ring, star, cloud;
        public int index;

        GameAssets assets;
        Star data;
        bool clouded, selected;
        float appear = 1f, pop, cloudAlpha, cloudTarget, appearDelay;
        bool appearing;

        public RectTransform Rect => (RectTransform)transform;

        public void Init(GameAssets a, int i) { assets = a; index = i; }

        /// <summary>Shows a star. animate = grow in after delay seconds (new stars).</summary>
        public void Set(Star s, bool isClouded, bool animate, float delay = 0f)
        {
            data = s;
            clouded = isClouded;
            cloudTarget = isClouded ? 1f : 0f;
            if (assets != null) star.sprite = assets.Star(s.colour);
            halo.enabled = s.kind == 2;
            if (animate) { appear = 0f; appearing = true; appearDelay = delay; }
        }

        /// <summary>Hides the star (it has just been sailed by) until Set(..., animate: true).</summary>
        public void Hide() { appear = 0f; appearing = false; }

        public void SetCloud(bool on, bool instant)
        {
            clouded = on;
            cloudTarget = on ? 1f : 0f;
            if (instant) cloudAlpha = cloudTarget;
        }

        public void SetSelected(bool on) { if (on && !selected) pop = 1f; selected = on; }
        public void Pop() { pop = 1f; }

        void Update()
        {
            float dt = Time.unscaledDeltaTime, t = Time.unscaledTime;
            if (appearing)
            {
                if (appearDelay > 0f) appearDelay -= dt;
                else { appear = Mathf.Min(1f, appear + dt / 0.35f); if (appear >= 1f) appearing = false; }
            }
            pop = Mathf.Max(0f, pop - dt * 5f);
            cloudAlpha = Mathf.MoveTowards(cloudAlpha, cloudTarget, dt * 2.5f);

            float k = appearing ? Ease.OutBack(appear) : appear;
            float twinkle = 1f + 0.04f * Mathf.Sin(t * 2.5f + index * 1.7f);
            float size = GameData.CellSize * GameData.KindScale[data.kind] * twinkle * (1f + 0.25f * pop) * (selected ? 1.08f : 1f) * Mathf.Max(0f, k);
            star.rectTransform.sizeDelta = new Vector2(size, size);
            star.color = new Color(1, 1, 1, clouded ? 0.35f : 1f);
            if (halo.enabled)
            {
                halo.rectTransform.sizeDelta = new Vector2(size * 1.25f, size * 1.25f);
                halo.rectTransform.localRotation = Quaternion.Euler(0, 0, t * 23f);
                halo.color = new Color(1, 1, 1, 0.55f + 0.25f * Mathf.Sin(t * 3f + index));
            }
            ring.enabled = selected;
            cloud.color = new Color(1, 1, 1, cloudAlpha * 0.95f);
            cloud.enabled = cloudAlpha > 0.01f;
            cloud.rectTransform.anchoredPosition = new Vector2(Mathf.Sin(t + index) * 6f, 0);
        }
    }
}
