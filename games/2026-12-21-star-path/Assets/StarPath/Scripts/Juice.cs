// Star Path - game feel: easing curves, tweens, screen shake, pops, floating text and UI particles.
// No external tween package: everything is a coroutine on unscaled time.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace StarPath
{
    public static class Ease
    {
        public static float Linear(float t) => t;
        public static float OutCubic(float t) { t = 1f - t; return 1f - t * t * t; }
        public static float InOutCubic(float t) => t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;
        public static float OutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
        }
        public static float OutElastic(float t)
        {
            const float c4 = (2f * Mathf.PI) / 3f;
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            return Mathf.Pow(2f, -10f * t) * Mathf.Sin((t * 10f - 0.75f) * c4) + 1f;
        }
        public static float OutQuart(float t) { t = 1f - t; return 1f - t * t * t * t; }

        /// <summary>Runs apply(eased t) from 0 to 1 over duration, on unscaled time.</summary>
        public static IEnumerator Tween(float duration, Action<float> apply, Func<float, float> ease = null)
        {
            ease = ease ?? OutCubic;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / Mathf.Max(0.0001f, duration))
            {
                apply(ease(t));
                yield return null;
            }
            apply(1f);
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
        [Tooltip("Shaken by ScreenShake (the gameplay root, not the canvas).")]
        public RectTransform shakeTarget;
        public GameAssets assets;

        [Header("Tunables")]
        public float popScale = 1.22f;
        public float popDuration = 0.18f;
        public float shakeAmplitude = 22f;

        readonly Stack<Image> particlePool = new Stack<Image>();
        Coroutine shakeRoutine;
        Vector2 shakeBase;

        public static Juice Instance { get; private set; }
        void Awake() { Instance = this; if (shakeTarget) shakeBase = shakeTarget.anchoredPosition; }

        // ---------------------------------------------------------------- pops & shake
        public void Pop(Transform t, float scale = -1f, float duration = -1f)
        {
            if (t == null) return;
            StartCoroutine(PopRoutine(t, scale < 0 ? popScale : scale, duration < 0 ? popDuration : duration));
        }

        IEnumerator PopRoutine(Transform t, float scale, float dur)
        {
            Vector3 baseScale = Vector3.one;
            yield return Ease.Tween(dur * 0.4f, k => { if (t) t.localScale = baseScale * Mathf.Lerp(1f, scale, k); }, Ease.OutCubic);
            yield return Ease.Tween(dur * 0.6f, k => { if (t) t.localScale = baseScale * Mathf.LerpUnclamped(scale, 1f, k); }, Ease.OutBack);
            if (t) t.localScale = baseScale;
        }

        public void ScreenShake(float strength = 1f, float duration = 0.25f)
        {
            if (shakeTarget == null) return;
            if (shakeRoutine != null) { StopCoroutine(shakeRoutine); shakeTarget.anchoredPosition = shakeBase; }
            shakeRoutine = StartCoroutine(ShakeRoutine(strength * shakeAmplitude, duration));
        }

        IEnumerator ShakeRoutine(float amp, float dur)
        {
            shakeBase = shakeTarget.anchoredPosition;
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                float k = 1f - t / dur;
                shakeTarget.anchoredPosition = shakeBase + UnityEngine.Random.insideUnitCircle * amp * k;
                yield return null;
            }
            shakeTarget.anchoredPosition = shakeBase;
            shakeRoutine = null;
        }

        /// <summary>Wobbles a transform's rotation (used when a card triggers).</summary>
        public void Wiggle(Transform t, float degrees = 10f, float duration = 0.35f)
        {
            if (t == null) return;
            StartCoroutine(Ease.Tween(duration, k =>
            {
                if (t) t.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(k * Mathf.PI * 4f) * degrees * (1f - k));
            }, Ease.Linear));
        }

        // ---------------------------------------------------------------- floating text
        /// <summary>Text that rises ~90 units and fades out over 0.8 s, then destroys itself.</summary>
        public void FloatText(string text, Vector3 worldPos, Color color, int size = 56)
        {
            if (fxLayer == null) return;
            var go = new GameObject("FloatText", typeof(RectTransform));
            go.transform.SetParent(fxLayer, false);
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(600, 120);
            rt.position = worldPos;
            var txt = go.AddComponent<Text>();
            txt.font = assets && assets.uiFont ? assets.uiFont : UIBuilder.FallbackFont();
            txt.fontSize = size;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = color;
            txt.text = text;
            txt.raycastTarget = false;
            var o = go.AddComponent<Outline>();
            o.effectColor = GameData.Ink;
            o.effectDistance = new Vector2(4, -4);
            StartCoroutine(FloatRoutine(rt, txt));
        }

        IEnumerator FloatRoutine(RectTransform rt, Text txt)
        {
            Vector2 start = rt.anchoredPosition;
            Color c = txt.color;
            rt.localScale = Vector3.zero;
            yield return Ease.Tween(0.15f, k => rt.localScale = Vector3.one * k, Ease.OutBack);
            yield return Ease.Tween(0.65f, k =>
            {
                rt.anchoredPosition = start + new Vector2(0, 90f * k);
                txt.color = new Color(c.r, c.g, c.b, 1f - k * k);
            }, Ease.OutCubic);
            Destroy(rt.gameObject);
        }

        // ---------------------------------------------------------------- particles
        Image GetParticle()
        {
            Image img;
            if (particlePool.Count > 0) { img = particlePool.Pop(); img.gameObject.SetActive(true); }
            else
            {
                var go = new GameObject("Particle", typeof(RectTransform));
                go.transform.SetParent(fxLayer, false);
                img = go.AddComponent<Image>();
                img.raycastTarget = false;
            }
            img.transform.SetAsLastSibling();
            return img;
        }

        void Release(Image img) { img.gameObject.SetActive(false); particlePool.Push(img); }

        /// <summary>Radial burst of count palette-colored sparks around a point.</summary>
        public void Burst(Vector3 worldPos, int count, Color color, bool sparkles = false, float speed = 420f)
        {
            if (fxLayer == null) return;
            for (int i = 0; i < count; i++)
            {
                var img = GetParticle();
                img.sprite = sparkles && assets ? assets.sparkle : (assets ? assets.particle : null);
                img.color = Color.Lerp(color, Color.white, UnityEngine.Random.Range(0f, 0.35f));
                var rt = img.rectTransform;
                float size = UnityEngine.Random.Range(18f, 42f);
                rt.sizeDelta = new Vector2(size, size);
                rt.position = worldPos;
                Vector2 dir = UnityEngine.Random.insideUnitCircle.normalized * UnityEngine.Random.Range(0.4f, 1f) * speed;
                StartCoroutine(ParticleRoutine(img, dir, UnityEngine.Random.Range(0.45f, 0.8f)));
            }
        }

        IEnumerator ParticleRoutine(Image img, Vector2 velocity, float life)
        {
            var rt = img.rectTransform;
            Vector2 p = rt.anchoredPosition;
            Color c = img.color;
            for (float t = 0; t < life; t += Time.unscaledDeltaTime)
            {
                float dt = Time.unscaledDeltaTime;
                velocity += new Vector2(0, -900f) * dt;   // a little gravity
                p += velocity * dt;
                rt.anchoredPosition = p;
                float k = t / life;
                img.color = new Color(c.r, c.g, c.b, 1f - k);
                rt.localScale = Vector3.one * (1f - k * 0.6f);
                rt.localRotation = Quaternion.Euler(0, 0, t * 360f);
                yield return null;
            }
            Release(img);
        }

        /// <summary>Starlight flies along a curve from one point to another (stars to the canoe); onEach fires as each lands.</summary>
        public void FlyLights(Vector3[] from, Color[] colours, Vector3 to, Action onEach)
        {
            if (fxLayer == null) return;
            for (int i = 0; i < from.Length; i++) StartCoroutine(LightRoutine(from[i], to, colours[i], i * 0.04f, onEach));
        }

        IEnumerator LightRoutine(Vector3 from, Vector3 to, Color colour, float delay, Action onEach)
        {
            yield return Ease.Wait(delay);
            var img = GetParticle();
            img.sprite = assets ? assets.sparkle : null;
            img.color = Color.Lerp(colour, Color.white, 0.3f);
            var rt = img.rectTransform;
            rt.sizeDelta = new Vector2(56, 56);
            float s = fxLayer.lossyScale.x;
            Vector3 mid = Vector3.Lerp(from, to, 0.5f) + new Vector3(UnityEngine.Random.Range(-150f, 150f), 160f, 0) * s;
            yield return Ease.Tween(0.6f, k =>
            {
                Vector3 a = Vector3.Lerp(from, mid, k), b = Vector3.Lerp(mid, to, k);
                rt.position = Vector3.Lerp(a, b, k);
                rt.localScale = Vector3.one * Mathf.Lerp(1.1f, 0.5f, k);
                rt.localRotation = Quaternion.Euler(0, 0, k * 360f);
            }, Ease.InOutCubic);
            Release(img);
            onEach?.Invoke();
        }

        /// <summary>Fullscreen flash in the given colour (alpha 0.55 to 0 over 0.12 s).</summary>
        public void Flash(Color color)
        {
            if (fxLayer == null) return;
            var go = new GameObject("Flash", typeof(RectTransform));
            go.transform.SetParent(fxLayer, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            var img = go.AddComponent<Image>();
            img.raycastTarget = false;
            StartCoroutine(FlashRoutine(img, color));
        }

        IEnumerator FlashRoutine(Image img, Color c)
        {
            yield return Ease.Tween(0.18f, k => img.color = new Color(c.r, c.g, c.b, 0.55f * (1f - k)), Ease.OutCubic);
            Destroy(img.gameObject);
        }
    }
}
