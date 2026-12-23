// Huddle Up - one penguin on screen: body with a mood, the egg on its feet, and its warmth on the chest.
using UnityEngine;
using UnityEngine.UI;

namespace HuddleUp
{
    public class PenguinView : MonoBehaviour
    {
        public GameAssets assets;
        public RectTransform body;           // everything that bobs and hops (pivot at the feet)
        public Image penguin, egg, badge, select;
        public Text warmText;

        /// <summary>The cell this penguin stands in (or is walking to).</summary>
        [HideInInspector] public int cell;
        /// <summary>Position in the huddle layer (y up).</summary>
        [HideInInspector] public Vector2 pos;
        [HideInInspector] public float hop, shake, size = 1f;
        public int Warm { get; private set; }

        RectTransform rt;
        RectTransform Rect => rt ? rt : (rt = (RectTransform)transform);

        /// <summary>Where a cell sits in the huddle layer (origin at the middle penguin, y up).</summary>
        public static Vector2 CellPos(int c) => new Vector2(GameData.DX * (Hex.Q[c] + Hex.R[c] * 0.5f), -GameData.DY * Hex.R[c]);

        public void Place(int c) { cell = c; pos = CellPos(c); hop = 0f; Apply(); }

        public void SetWarm(int warm)
        {
            Warm = warm;
            penguin.sprite = assets.Penguin(warm);
            badge.color = GameData.WarmColours[Mathf.Clamp(warm, 0, GameData.MaxWarm)];
            warmText.text = warm.ToString();
        }

        public void SetEgg(Egg e)
        {
            egg.enabled = e != Egg.None;
            if (e != Egg.None) egg.sprite = assets.EggSprite(e);
        }

        public void ShowFrozenEgg() { egg.enabled = true; egg.sprite = assets.eggFrozen; }

        /// <summary>The coral ring around the chosen penguin (or, softly pulsing, the hint).</summary>
        public void SetSelected(bool on, float alpha = 1f)
        {
            select.enabled = on;
            select.color = new Color(1, 1, 1, alpha);
        }

        void Update()
        {
            shake = Mathf.Max(0f, shake - Time.unscaledDeltaTime * 2.6f);
            Apply();
        }

        void Apply()
        {
            float t = Time.unscaledTime, x = 0f;
            if (shake > 0f) x = Mathf.Sin(t * 70f) * 7f * shake;                     // hit by the wind
            else if (Warm <= 1) x = Mathf.Sin(t * 34f + cell) * 1.6f;               // shivering
            Rect.anchoredPosition = pos;
            body.anchoredPosition = new Vector2(x, -86f + hop);
            float s = Mathf.Max(0.01f, size);
            body.localScale = new Vector3(s, s * (1f + Mathf.Sin(t * 2.2f + cell * 1.3f) * 0.009f), 1f);
        }
    }
}
