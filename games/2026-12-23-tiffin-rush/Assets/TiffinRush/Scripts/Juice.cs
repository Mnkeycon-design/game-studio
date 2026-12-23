// Tiffin Rush - game feel: the game clock, easing, tweens, shake, flash, floating text, rings, petals and flying coins (pooled).
// No tween package. Everything runs on GameTime, so a pause freezes it all at once.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TiffinRush
{
    /// <summary>Unscaled time that stops while the game is paused. A long hitch counts as 1/20 s, so nobody loses a train to it.</summary>
    public static class GameTime
    {
        public static bool paused;
        public static float Delta => paused ? 0f : Mathf.Min(0.05f, Time.unscaledDeltaTime);
    }

    public static class Ease
    {
        public static float Linear(float t) => t;
        public static float In(float t) => t * t;
        public static float Out(float t) { t = 1f - t; return 1f - t * t * t; }
        public static float InOut(float t) => t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;
        public static float Back(float t) => 1f + 2.70158f * Mathf.Pow(t - 1f, 3f) + 1.70158f * Mathf.Pow(t - 1f, 2f);

        /// <summary>Runs apply(eased t) from 0 to 1 over duration, on game time.</summary>
        public static IEnumerator Tween(float duration, Action<float> apply, Func<float, float> ease = null)
        {
            ease = ease ?? Out;
            for (float t = 0f; t < 1f; t += GameTime.Delta / Mathf.Max(0.0001f, duration))
            {
                apply(ease(t));
                yield return null;
            }
            apply(1f);
        }
        public static IEnumerator Wait(float seconds) { for (float t = 0f; t < seconds; t += GameTime.Delta) yield return null; }
    }

    /// <summary>Feel layer. One instance lives on the GameController object. Positions are frame pixels (x right, y down).</summary>
    public class Juice : MonoBehaviour
    {
        public GameAssets assets;
        public RectTransform fxLayer;        // above the street, below the screens
        public RectTransform shakeTarget;    // the game root, not the canvas
        public Image flash;

        [Header("Tunables")]
        public float shakeAmplitude = 14f;
        public float gravity = 900f;

        class Particle { public Image img; public RectTransform rt; public Vector2 p, v; public float t, life, size, spin; public Color color; public bool coin; public Vector2 from, to; }
        class Floater { public Text text; public RectTransform rt; public Vector2 p; public float t; public Color color; }

        readonly Stack<Particle> spare = new Stack<Particle>();
        readonly List<Particle> live = new List<Particle>();
        readonly List<Floater> floats = new List<Floater>();
        float shake, flashA;

        public static Vector2 At(Vector2 p) => new Vector2(p.x, -p.y);

        void Update()
        {
            float dt = GameTime.Delta;
            if (shakeTarget != null && shake > 0f)
            {
                shake = Mathf.Max(0f, shake - dt * 2.4f);
                shakeTarget.anchoredPosition = shake > 0f && !GameTime.paused ? UnityEngine.Random.insideUnitCircle * shakeAmplitude * shake : Vector2.zero;
            }
            if (flash != null && flash.enabled)
            {
                flashA = Mathf.Max(0f, flashA - dt * 2f);
                flash.color = GameData.Alpha(GameData.Cream, flashA * 0.5f);
                flash.enabled = flashA > 0f;
            }
            for (int i = live.Count - 1; i >= 0; i--) if (!Move(live[i], dt)) { Release(live[i]); live.RemoveAt(i); }
            for (int i = floats.Count - 1; i >= 0; i--) if (!Move(floats[i], dt)) { Destroy(floats[i].rt.gameObject); floats.RemoveAt(i); }
        }

        /// <summary>Clears everything in the air, between screens.</summary>
        public void Clear()
        {
            foreach (var p in live) Release(p);
            foreach (var f in floats) Destroy(f.rt.gameObject);
            live.Clear(); floats.Clear();
            shake = flashA = 0f;
            if (shakeTarget != null) shakeTarget.anchoredPosition = Vector2.zero;
            if (flash != null) flash.enabled = false;
        }

        public void Shake(float strength) { shake = Mathf.Max(shake, strength); }
        public void Flash(float strength) { flashA = strength; if (flash != null) flash.enabled = true; }

        // ---------------------------------------------------------------- floating text
        public void FloatText(string text, Vector2 p, float size, Color color, float delay = 0f)
        {
            var t = UIBuilder.Line("Float", fxLayer, assets.fontSign, true, text, p.x, p.y, Mathf.RoundToInt(size), color, TextAnchor.MiddleCenter);
            UIBuilder.Outlined(t, GameData.Ink, Mathf.Max(3f, size * 0.09f));
            t.enabled = delay <= 0f;
            floats.Add(new Floater { text = t, rt = t.rectTransform, p = t.rectTransform.anchoredPosition, t = -delay, color = color });
        }
        static bool Move(Floater f, float dt)
        {
            const float Life = 1.05f;
            f.t += dt;
            if (f.t < 0f) return true;
            float k = f.t / Life;
            if (k >= 1f) return false;
            f.text.enabled = true;
            f.rt.localScale = Vector3.one * (k < 0.14f ? Mathf.Max(0f, Ease.Back(k / 0.14f)) : 1f);
            f.rt.anchoredPosition = f.p + new Vector2(0, 80f * Ease.Out(k));
            f.text.color = GameData.Alpha(f.color, k < 0.7f ? 1f : 1f - (k - 0.7f) / 0.3f);
            return true;
        }

        // ---------------------------------------------------------------- pooled sprites
        Particle Get(Sprite sprite, Color color, Vector2 at, float size, float life)
        {
            Particle p;
            if (spare.Count > 0) p = spare.Pop();
            else { p = new Particle { img = UIBuilder.Pic("Fx", fxLayer, null, Color.white) }; p.rt = p.img.rectTransform; }
            p.img.gameObject.SetActive(true);
            p.img.enabled = true;
            p.rt.SetAsLastSibling();
            p.img.sprite = sprite;
            p.img.color = p.color = color;
            p.rt.localScale = Vector3.one;
            p.rt.localRotation = Quaternion.identity;
            p.p = at; p.v = Vector2.zero; p.t = 0f; p.life = life; p.size = size; p.spin = 0f; p.coin = false;
            UIBuilder.AtC(p.rt, at.x, at.y, size, size);
            live.Add(p);
            return p;
        }
        void Release(Particle p) { p.img.gameObject.SetActive(false); spare.Push(p); }

        bool Move(Particle p, float dt)
        {
            p.t += dt;
            if (p.t >= p.life) return false;
            if (p.t < 0f) return true;
            float k = p.t / p.life;
            if (p.coin)
            {
                p.img.enabled = true;
                var at = Vector2.Lerp(p.from, p.to, Ease.In(k)) - new Vector2(0, Mathf.Sin(k * Mathf.PI) * 60f);
                p.rt.anchoredPosition = At(at);
                return true;
            }
            if (p.spin == 0f)                                                     // a ring: it only grows and fades
            {
                float s = 40f + p.size * Ease.Out(k);
                p.rt.sizeDelta = new Vector2(s, s);
                p.img.color = GameData.Alpha(p.color, 1f - k);
                return true;
            }
            p.v.y += gravity * dt;
            p.v.x *= 1f - 1.4f * dt;
            p.p += p.v * dt;
            p.rt.anchoredPosition = At(p.p);
            p.rt.localRotation = Quaternion.Euler(0, 0, (p.spin + p.t * 6f) * -Mathf.Rad2Deg);
            p.rt.localScale = Vector3.one * (1f - k * 0.4f);
            p.img.color = GameData.Alpha(p.color, 1f - k * k);
            return true;
        }

        public void Ring(Vector2 p, Color color, float size, float duration)
        {
            Get(assets.ring, color, p, size, duration).rt.sizeDelta = new Vector2(40, 40);
        }
        public void Burst(Vector2 at, int count, Sprite sprite, float speed, float up, params Color[] colors)
        {
            for (int i = 0; i < count; i++)
            {
                float a = UnityEngine.Random.Range(0.01f, Mathf.PI * 2f), v = speed * UnityEngine.Random.Range(0.3f, 1f);
                var p = Get(sprite, colors[i % colors.Length], at, UnityEngine.Random.Range(14f, 34f), UnityEngine.Random.Range(0.5f, 1f));
                p.v = new Vector2(Mathf.Cos(a) * v, Mathf.Sin(a) * v - up);
                p.spin = a;
            }
        }
        /// <summary>Tips fly from the load to the meter.</summary>
        public void Coins(Vector2 from, Vector2 to, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var p = Get(assets.coin, Color.white, from + new Vector2(UnityEngine.Random.Range(-80f, 80f), UnityEngine.Random.Range(-80f, 80f)), 52f, 0.5f);
                p.coin = true; p.from = p.p; p.to = to; p.t = -0.1f - i * 0.035f;
                p.img.enabled = false;
            }
        }
    }
}
