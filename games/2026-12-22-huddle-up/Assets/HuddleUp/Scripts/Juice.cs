// Huddle Up - game feel: easing curves, tweens, screen shake, pops, floating text, particles and gust streaks.
// No tween package: everything is a coroutine on unscaled time.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HuddleUp
{
    public static class Ease
    {
        public static float Linear(float t) => t;
        public static float OutCubic(float t) { t = 1f - t; return 1f - t * t * t; }
        public static float InOutCubic(float t) => t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;
        public static float OutBack(float t) => 1f + 2.70158f * Mathf.Pow(t - 1f, 3f) + 1.70158f * Mathf.Pow(t - 1f, 2f);

        /// <summary>Runs apply(eased t) from 0 to 1 over duration, on unscaled time.</summary>
        public static IEnumerator Tween(float duration, Action<float> apply, Func<float, float> ease = null)
        {
            ease = ease ?? OutCubic;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / Mathf.Max(0.0001f, duration))
            {
                apply(ease(t));
                yield return null;
            }
            apply(ease(1f));
        }

        public static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime) yield return null;
        }
    }

    /// <summary>Feel layer. One instance lives on the GameController object.</summary>
    public class Juice : MonoBehaviour
    {
        [Tooltip("Parent for floating text and particles (top of the canvas).")]
        public RectTransform fxLayer;
        [Tooltip("Shaken by Shake (the gameplay root, not the canvas).")]
        public RectTransform shakeTarget;
        public GameAssets assets;

        [Header("Tunables")]
        public float popScale = 1.2f;
        public float popDuration = 0.2f;
        public float shakeAmplitude = 18f;

        readonly Stack<Image> pool = new Stack<Image>();
        float shake;
        Vector2 shakeBase;

        void Awake() { if (shakeTarget) shakeBase = shakeTarget.anchoredPosition; }

        void Update()
        {
            if (shakeTarget == null || shake <= 0f) return;
            shake = Mathf.Max(0f, shake - Time.unscaledDeltaTime * 2.4f);
            shakeTarget.anchoredPosition = shake > 0f ? shakeBase + UnityEngine.Random.insideUnitCircle * shakeAmplitude * shake : shakeBase;
        }

        /// <summary>Screen shake. Strength 1 is strong; it fades in under half a second.</summary>
        public void Shake(float strength) { shake = Mathf.Max(shake, strength); }

        public void Pop(Transform t, float scale = -1f, float duration = -1f)
        {
            if (t == null) return;
            float s = scale < 0 ? popScale : scale, d = duration < 0 ? popDuration : duration;
            StartCoroutine(Ease.Tween(d, k => { if (t) t.localScale = Vector3.one * (1f + (s - 1f) * Mathf.Sin(k * Mathf.PI)); }, Ease.Linear));
        }

        /// <summary>Wobbles a transform's rotation (a perk that helped the score).</summary>
        public void Wiggle(Transform t, float degrees = 14f, float duration = 0.6f)
        {
            if (t == null) return;
            StartCoroutine(Ease.Tween(duration, k => { if (t) t.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(k * Mathf.PI * 6f) * degrees * (1f - k)); }, Ease.Linear));
        }

        // ---------------------------------------------------------------- floating text
        /// <summary>Text that pops in, rises 70 units and fades out, then destroys itself.</summary>
        public void FloatText(string text, Vector3 worldPos, Color color, int size)
        {
            if (fxLayer == null) return;
            var txt = UIBuilder.Txt("FloatText", fxLayer, assets ? assets.font : null, text, size, color, TextAnchor.MiddleCenter);
            var rt = txt.rectTransform;
            rt.sizeDelta = new Vector2(700, size * 1.6f);
            rt.position = worldPos;
            UIBuilder.Outlined(txt, GameData.Ink, 4f);
            StartCoroutine(FloatRoutine(rt, txt));
        }

        IEnumerator FloatRoutine(RectTransform rt, Text txt)
        {
            Vector2 start = rt.anchoredPosition;
            Color c = txt.color;
            yield return Ease.Tween(0.95f, k =>
            {
                rt.localScale = Vector3.one * Mathf.Clamp01(k / 0.15f);
                rt.anchoredPosition = start + new Vector2(0, 70f * Ease.OutCubic(k));
                txt.color = new Color(c.r, c.g, c.b, k < 0.7f ? 1f : 1f - (k - 0.7f) / 0.3f);
            }, Ease.Linear);
            Destroy(rt.gameObject);
        }

        // ---------------------------------------------------------------- particles
        Image Get(Sprite sprite, Color color)
        {
            Image img;
            if (pool.Count > 0) { img = pool.Pop(); img.gameObject.SetActive(true); }
            else { img = UIBuilder.Img("Particle", fxLayer, null, Color.white); img.raycastTarget = false; }
            img.sprite = sprite;
            img.color = color;
            img.transform.localScale = Vector3.one;
            img.transform.localRotation = Quaternion.identity;
            return img;
        }

        void Release(Image img) { img.gameObject.SetActive(false); pool.Push(img); }

        /// <summary>A radial burst of small sprites around a point.</summary>
        public void Burst(Vector3 worldPos, int count, Color color, Sprite sprite = null, float speed = 420f)
        {
            if (fxLayer == null) return;
            for (int i = 0; i < count; i++)
            {
                var img = Get(sprite ? sprite : (assets ? assets.particle : null), color);
                float size = UnityEngine.Random.Range(16f, 40f);
                img.rectTransform.sizeDelta = new Vector2(size, size);
                img.rectTransform.position = worldPos;
                float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f), v = speed * UnityEngine.Random.Range(0.3f, 1f);
                StartCoroutine(ParticleRoutine(img, new Vector2(Mathf.Cos(a) * v, Mathf.Sin(a) * v + 80f), UnityEngine.Random.Range(0.45f, 0.9f)));
            }
        }

        IEnumerator ParticleRoutine(Image img, Vector2 velocity, float life)
        {
            var rt = img.rectTransform;
            Vector2 p = rt.anchoredPosition;
            Color c = img.color;
            for (float t = 0; t < life; t += Time.unscaledDeltaTime)
            {
                float dt = Time.unscaledDeltaTime, k = t / life;
                velocity.y -= 700f * dt;                 // a little gravity
                p += velocity * dt;
                rt.anchoredPosition = p;
                rt.localScale = Vector3.one * (1f - k * 0.5f);
                img.color = new Color(c.r, c.g, c.b, c.a * (1f - k));
                yield return null;
            }
            Release(img);
        }

        // ---------------------------------------------------------------- the gust
        /// <summary>White streaks that rush across the huddle. dir is the way the wind blows (canvas units, y up).</summary>
        public void Gust(Vector3 centre, Vector2 dir, bool howl)
        {
            if (fxLayer == null || assets == null) return;
            dir = dir.normalized;
            var side = new Vector2(-dir.y, dir.x);
            float scale = fxLayer.lossyScale.x, angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            int n = howl ? 34 : 20;
            for (int i = 0; i < n; i++)
            {
                var img = Get(assets.streak, Color.white);
                img.rectTransform.sizeDelta = new Vector2((howl ? 330f : 240f) + i % 3 * 70f, 20f);
                img.rectTransform.localRotation = Quaternion.Euler(0, 0, angle);
                float s = ((i * 97) % n / (float)n - 0.5f) * 1150f, d = -950f + (i * 53 % 17) / 17f * 700f;
                StartCoroutine(StreakRoutine(img, centre + (Vector3)(side * s + dir * d) * scale, (Vector3)(dir * 1500f * scale), howl ? 1f : 0.75f));
            }
        }

        IEnumerator StreakRoutine(Image img, Vector3 from, Vector3 travel, float life)
        {
            yield return Ease.Tween(life, k =>
            {
                img.rectTransform.position = from + travel * k;
                img.color = new Color(1, 1, 1, Mathf.Sin(k * Mathf.PI) * 0.9f);
            }, Ease.Linear);
            Release(img);
        }
    }
}
