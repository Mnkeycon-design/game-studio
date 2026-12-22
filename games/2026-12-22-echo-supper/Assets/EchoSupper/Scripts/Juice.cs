// Echo Supper - game feel: easing, tweens, shake, flash, pops, floating text, rings and particles (pooled).
// No tween package: everything runs on unscaled time.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EchoSupper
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

    /// <summary>Feel layer. One instance lives on the GameController object. Positions are frame pixels (x right, y down).</summary>
    public class Juice : MonoBehaviour
    {
        const int Ripples = 4;

        public GameAssets assets;
        public RectTransform fxLayer;        // text and particles, above the cave
        public RectTransform ringLayer;      // rings, on the cave wall behind the moths
        public RectTransform shakeTarget;    // the game root, not the canvas
        public Image flash;
        public Image cave;

        [Header("Tunables")]
        public float shakeAmplitude = 16f;
        public float rippleSpeed = 620f;

        readonly Stack<Image> pool = new Stack<Image>();
        readonly Vector4[] ripples = new Vector4[Ripples];
        static readonly int[] RippleIds = { Shader.PropertyToID("_Ripple0"), Shader.PropertyToID("_Ripple1"), Shader.PropertyToID("_Ripple2"), Shader.PropertyToID("_Ripple3") };
        int nextRipple;
        float shake, flashA;
        Material caveMat;

        public static Vector2 At(Vector2 p) => new Vector2(p.x, -p.y);

        void Start()
        {
            // the ripple shader is a bonus: without it the cave is simply a still picture
            if (cave != null && assets != null && assets.caveShader != null && assets.caveShader.isSupported)
            {
                caveMat = new Material(assets.caveShader) { hideFlags = HideFlags.DontSave };
                cave.material = caveMat;
            }
        }

        void OnDestroy() { if (caveMat != null) Destroy(caveMat); }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (shakeTarget != null && shake > 0f)
            {
                shake = Mathf.Max(0f, shake - dt * 2.2f);
                shakeTarget.anchoredPosition = shake > 0f ? UnityEngine.Random.insideUnitCircle * shakeAmplitude * shake : Vector2.zero;
            }
            if (flash != null && flashA > 0f)
            {
                flashA = Mathf.Max(0f, flashA - dt * 1.25f);
                flash.color = GameData.Alpha(GameData.Gold, flashA);
                flash.enabled = flashA > 0f;
            }
            if (caveMat == null) return;
            for (int i = 0; i < Ripples; i++)
            {
                if (ripples[i].w <= 0f) continue;
                ripples[i].z += rippleSpeed * dt;
                ripples[i].w = Mathf.Max(0f, ripples[i].w - dt * 1.1f);
                caveMat.SetVector(RippleIds[i], ripples[i]);
            }
        }

        public void Shake(float strength) { shake = Mathf.Max(shake, strength); }
        public void Flash(float strength = 0.25f) { flashA = strength; }

        /// <summary>A ripple through the cave wall (shader) plus a drawn ring.</summary>
        public void Ripple(Vector2 p, float strength)
        {
            ripples[nextRipple] = new Vector4(p.x, p.y, 0f, Mathf.Clamp01(strength));
            nextRipple = (nextRipple + 1) % Ripples;
        }

        public void Pop(Transform t, float scale = 1.2f, float duration = 0.2f)
        {
            if (t != null) StartCoroutine(Ease.Tween(duration, k => { if (t) t.localScale = Vector3.one * (1f + (scale - 1f) * Mathf.Sin(k * Mathf.PI)); }, Ease.Linear));
        }

        // ---------------------------------------------------------------- floating text
        public void FloatText(string text, Vector2 p, Color color, int size)
        {
            if (fxLayer == null) return;
            var txt = UIBuilder.Txt("FloatText", fxLayer, assets ? assets.fontHeavy : null, text, size, color, TextAnchor.MiddleCenter);
            UIBuilder.AtC(txt.rectTransform, p.x, p.y, 700, size * 1.7f);
            UIBuilder.Outlined(txt, GameData.Ink, Mathf.Max(3f, size * 0.07f));
            StartCoroutine(FloatRoutine(txt));
        }

        IEnumerator FloatRoutine(Text txt)
        {
            var rt = txt.rectTransform;
            Vector2 start = rt.anchoredPosition;
            Color c = txt.color;
            yield return Ease.Tween(0.95f, k =>
            {
                rt.localScale = Vector3.one * Mathf.Clamp01(k / 0.15f);
                rt.anchoredPosition = start + new Vector2(0, 70f * Ease.OutCubic(k));
                txt.color = GameData.Alpha(c, k < 0.7f ? 1f : 1f - (k - 0.7f) / 0.3f);
            }, Ease.Linear);
            Destroy(rt.gameObject);
        }

        // ---------------------------------------------------------------- pooled sprites
        Image Get(RectTransform layer, Sprite sprite, Color color)
        {
            Image img;
            if (pool.Count > 0) { img = pool.Pop(); img.gameObject.SetActive(true); }
            else { img = UIBuilder.Img("Fx", layer, null, Color.white); img.raycastTarget = false; }
            img.transform.SetParent(layer, false);
            img.sprite = sprite;
            img.color = color;
            img.transform.localScale = Vector3.one;
            img.transform.localRotation = Quaternion.identity;
            return img;
        }
        void Release(Image img) { img.gameObject.SetActive(false); pool.Push(img); }

        public void Ring(Vector2 p, Color color, float size, float duration)
        {
            if (ringLayer == null || assets == null) return;
            var img = Get(ringLayer, assets.ring, color);
            UIBuilder.AtC(img.rectTransform, p.x, p.y, 40, 40);
            StartCoroutine(RingRoutine(img, color, size, duration));
        }
        IEnumerator RingRoutine(Image img, Color c, float size, float duration)
        {
            yield return Ease.Tween(duration, k =>
            {
                float s = 40f + size * Ease.OutCubic(k);
                img.rectTransform.sizeDelta = new Vector2(s, s);
                img.color = GameData.Alpha(c, (1f - k) * 0.9f);
            }, Ease.Linear);
            Release(img);
        }

        /// <summary>A burst of wing dust (or any sprite) around a point.</summary>
        public void Burst(Vector2 p, int count, Color color, Sprite sprite = null, float speed = 380f)
        {
            if (fxLayer == null || assets == null) return;
            for (int i = 0; i < count; i++)
            {
                var img = Get(fxLayer, sprite != null ? sprite : assets.scale, color);
                float size = UnityEngine.Random.Range(14f, 34f), a = UnityEngine.Random.Range(0f, Mathf.PI * 2f), v = speed * UnityEngine.Random.Range(0.3f, 1f);
                UIBuilder.AtC(img.rectTransform, p.x, p.y, size, size);
                StartCoroutine(ParticleRoutine(img, new Vector2(Mathf.Cos(a) * v, Mathf.Sin(a) * v + 60f), UnityEngine.Random.Range(0.5f, 1f), a));
            }
        }
        IEnumerator ParticleRoutine(Image img, Vector2 velocity, float life, float spin)
        {
            var rt = img.rectTransform;
            Vector2 p = rt.anchoredPosition;
            Color c = img.color;
            for (float t = 0; t < life; t += Time.unscaledDeltaTime)
            {
                float dt = Time.unscaledDeltaTime, k = t / life;
                velocity.y -= 520f * dt;
                velocity.x *= 1f - 1.4f * dt;
                p += velocity * dt;
                rt.anchoredPosition = p;
                rt.localRotation = Quaternion.Euler(0, 0, (spin + t * 5f) * Mathf.Rad2Deg);
                rt.localScale = Vector3.one * (1f - k * 0.5f);
                img.color = GameData.Alpha(c, c.a * (1f - k));
                yield return null;
            }
            Release(img);
        }
    }
}
