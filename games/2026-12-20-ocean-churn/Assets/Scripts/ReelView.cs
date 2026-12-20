// Ocean Churn - one reel. A masked window with three stacked symbol images that scroll down
// while spinning; images that leave the bottom wrap to the top with a new random symbol.
// It lands with a small overshoot bounce, then the centre symbol is the result.
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace OceanChurn
{
    public class ReelView : MonoBehaviour
    {
        public RectTransform strip;          // holds the three symbol images
        public Image[] cells = new Image[3]; // top, centre, bottom
        public Image glow;                   // highlight behind the centre cell (match / poison)
        public Image blockedMark;            // Kurma shell shown over a blocked poison
        public float cellHeight = 250f;

        GameAssets assets;
        public bool Spinning { get; private set; }
        public Sym Current { get; private set; }

        public void Init(GameAssets a)
        {
            assets = a;
            for (int i = 0; i < cells.Length; i++)
            {
                var rt = cells[i].rectTransform;
                rt.anchoredPosition = new Vector2(0, cellHeight * (1 - i));
            }
            SetGlow(Color.clear);
            if (blockedMark) blockedMark.gameObject.SetActive(false);
        }

        /// <summary>Shows a symbol in the centre without animation (title screen, new run).</summary>
        public void SetSymbol(Sym s)
        {
            Current = s;
            cells[1].sprite = assets ? assets.Symbol(s) : null;
            cells[0].sprite = assets ? assets.Symbol(RandomDecor()) : null;
            cells[2].sprite = assets ? assets.Symbol(RandomDecor()) : null;
            for (int i = 0; i < cells.Length; i++) cells[i].rectTransform.anchoredPosition = new Vector2(0, cellHeight * (1 - i));
            strip.anchoredPosition = Vector2.zero;
            SetGlow(Color.clear);
            if (blockedMark) blockedMark.gameObject.SetActive(false);
        }

        static Sym RandomDecor() => (Sym)UnityEngine.Random.Range(0, (int)Sym.Poison);

        public void SetGlow(Color c) { if (glow) glow.color = c; }

        public void ShowBlocked(bool on) { if (blockedMark) blockedMark.gameObject.SetActive(on); }

        /// <summary>Spins for duration seconds, then lands on result. onTick fires each time a symbol passes.</summary>
        public IEnumerator Spin(Sym result, float duration, Action onTick, Action onLand)
        {
            Spinning = true;
            SetGlow(Color.clear);
            ShowBlocked(false);
            float speed = 0f, maxSpeed = cellHeight * 22f; // px per second
            float t = 0f, offset = 0f;
            // Accelerate, cruise, then hand off to the landing tween.
            while (t < duration)
            {
                float dt = Time.unscaledDeltaTime;
                t += dt;
                speed = Mathf.Min(maxSpeed, speed + maxSpeed * dt * 6f);
                offset += speed * dt;
                while (offset >= cellHeight)
                {
                    offset -= cellHeight;
                    // shift sprites down by one cell; new random symbol enters at the top
                    cells[2].sprite = cells[1].sprite;
                    cells[1].sprite = cells[0].sprite;
                    cells[0].sprite = assets ? assets.Symbol(RollAny()) : null;
                    onTick?.Invoke();
                }
                strip.anchoredPosition = new Vector2(0, -offset);
                yield return null;
            }
            // Land: the result enters the top cell, then the strip eases down one cell with an overshoot
            // so the result settles in the centre window.
            cells[2].sprite = cells[1].sprite;
            cells[1].sprite = cells[0].sprite;
            cells[0].sprite = assets ? assets.Symbol(result) : null;
            float from = -offset;
            yield return Ease.Tween(0.3f, k => strip.anchoredPosition = new Vector2(0, Mathf.LerpUnclamped(from, -cellHeight, k)), Ease.OutBack);
            // Normalise without a visible jump: shift sprites down one cell and reset the strip.
            cells[2].sprite = cells[1].sprite;
            cells[1].sprite = cells[0].sprite;
            cells[0].sprite = assets ? assets.Symbol(RandomDecor()) : null;
            strip.anchoredPosition = Vector2.zero;
            Current = result;
            Spinning = false;
            onLand?.Invoke();
        }

        static Sym RollAny() => (Sym)UnityEngine.Random.Range(0, GameData.Symbols.Length);
    }
}
