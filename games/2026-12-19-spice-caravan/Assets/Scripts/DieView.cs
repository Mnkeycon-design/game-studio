// Spice Caravan - one spice die: shows a face, toggles "held" on tap, animates rolling.
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SpiceCaravan
{
    public class DieView : MonoBehaviour
    {
        public Image face;          // the die face sprite
        public Image heldRing;      // turquoise ring shown when held
        public Text heldLabel;      // small "HELD" tag
        public Button button;
        public RectTransform body;  // child that moves/rotates so the layout slot stays put

        public int Face { get; private set; }
        public bool Held { get; private set; }
        public bool Scoring { get; set; }

        GameAssets assets;
        Action<DieView> onTap;
        const float HeldLift = 34f;

        public void Init(GameAssets a, Action<DieView> tapHandler)
        {
            assets = a;
            onTap = tapHandler;
            if (button != null)
            {
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => onTap?.Invoke(this));
            }
            SetHeld(false, false);
        }

        public void SetFace(int f)
        {
            Face = f;
            if (face != null && assets != null) face.sprite = assets.dieFaces[f];
        }

        public void SetHeld(bool held, bool animate = true)
        {
            Held = held;
            if (heldRing) heldRing.enabled = held;
            if (heldLabel) heldLabel.enabled = held;
            if (body == null) return;
            if (!animate || !gameObject.activeInHierarchy) { body.anchoredPosition = new Vector2(0, held ? HeldLift : 0); return; }
            StopAllCoroutines();
            float from = body.anchoredPosition.y, to = held ? HeldLift : 0f;
            StartCoroutine(Ease.Tween(0.16f, k => body.anchoredPosition = new Vector2(0, Mathf.LerpUnclamped(from, to, k)), Ease.OutBack));
            Juice.Instance?.Pop(body, 1.12f, 0.16f);
        }

        /// <summary>Dims a die that doesn't count toward the current dish.</summary>
        public void SetDim(bool dim)
        {
            if (face) face.color = dim ? new Color(0.72f, 0.66f, 0.6f, 1f) : Color.white;
        }

        /// <summary>Tumbles through random faces, then lands on finalFace with a squash pop.</summary>
        public IEnumerator Roll(int finalFace, float duration)
        {
            if (body == null) { SetFace(finalFace); yield break; }
            float t = 0f, nextSwap = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                if (t >= nextSwap)
                {
                    SetFace(UnityEngine.Random.Range(0, 6));
                    nextSwap = t + Mathf.Lerp(0.04f, 0.11f, t / duration);  // slows down as it settles
                }
                float k = 1f - t / duration;
                body.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 40f) * 18f * k);
                body.anchoredPosition = new Vector2(Mathf.Sin(t * 31f) * 10f * k, Mathf.Abs(Mathf.Sin(t * 18f)) * 40f * k);
                yield return null;
            }
            body.localRotation = Quaternion.identity;
            body.anchoredPosition = Vector2.zero;
            SetFace(finalFace);
            // landing squash
            yield return Ease.Tween(0.07f, k => body.localScale = new Vector3(Mathf.Lerp(1f, 1.15f, k), Mathf.Lerp(1f, 0.85f, k), 1f), Ease.OutCubic);
            yield return Ease.Tween(0.18f, k => body.localScale = new Vector3(Mathf.LerpUnclamped(1.15f, 1f, k), Mathf.LerpUnclamped(0.85f, 1f, k), 1f), Ease.OutBack);
            body.localScale = Vector3.one;
        }
    }
}
