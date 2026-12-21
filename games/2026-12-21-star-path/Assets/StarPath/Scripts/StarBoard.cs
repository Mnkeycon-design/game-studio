// Star Path - the sky board: turns one-thumb drags into a chain of stars and draws the glowing links.
// Uses the EventSystem (pointer down / drag / up), so it works with mouse and touch and with either input system.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StarPath
{
    public class StarBoard : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public GameController controller;
        public RectTransform lineLayer;   // under the stars
        public Sprite lineSprite;

        /// <summary>The chain being drawn (cell indices). Read by the controller for previews.</summary>
        public readonly List<int> chain = new List<int>();
        public bool Dragging { get; private set; }
        /// <summary>A suggested chain drawn as a soft pulsing path when the player is idle.</summary>
        public List<int> hint;

        Vector2 pointerLocal;
        readonly List<Image> segments = new List<Image>();
        int usedSegments;

        RectTransform Rect => (RectTransform)transform;

        /// <summary>Centre of a cell in board-local units (pivot is the top-centre of the board).</summary>
        public static Vector2 CellLocal(int i)
        {
            float half = GameData.Cols * GameData.CellSize * 0.5f;
            return new Vector2(-half + (i % GameData.Cols) * GameData.CellSize + GameData.CellSize * 0.5f,
                               -((i / GameData.Cols) * GameData.CellSize + GameData.CellSize * 0.5f));
        }

        /// <summary>Cell under a board-local point. A small dead zone between cells makes diagonal drags easy.</summary>
        static int CellAt(Vector2 p, bool strict)
        {
            float half = GameData.Cols * GameData.CellSize * 0.5f;
            int c = Mathf.FloorToInt((p.x + half) / GameData.CellSize);
            int r = Mathf.FloorToInt(-p.y / GameData.CellSize);
            if (c < 0 || c >= GameData.Cols || r < 0 || r >= GameData.Rows) return -1;
            int i = r * GameData.Cols + c;
            float d = Vector2.Distance(p, CellLocal(i));
            return d <= GameData.CellSize * (strict ? 0.5f : 0.42f) ? i : -1;
        }

        bool ToLocal(PointerEventData e, out Vector2 local) =>
            RectTransformUtility.ScreenPointToLocalPointInRectangle(Rect, e.position, e.pressEventCamera, out local);

        public void OnPointerDown(PointerEventData e)
        {
            if (controller == null || !controller.CanDraw || !ToLocal(e, out var p)) return;
            pointerLocal = p;
            int i = CellAt(p, true);
            if (i < 0 || controller.Run.clouds[i]) return;
            chain.Clear();
            chain.Add(i);
            Dragging = true;
            hint = null;
            controller.OnChainChanged(true);
        }

        public void OnDrag(PointerEventData e)
        {
            if (!Dragging || !ToLocal(e, out var p)) return;
            pointerLocal = p;
            int i = CellAt(p, false);
            if (i < 0) return;
            if (chain.Count >= 2 && i == chain[chain.Count - 2])
            {
                chain.RemoveAt(chain.Count - 1);       // dragging back undoes the last link
                controller.OnChainChanged(false);
            }
            else if (controller.Run.CanExtend(chain, i))
            {
                chain.Add(i);
                controller.OnChainChanged(true);
            }
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (!Dragging) return;
            Dragging = false;
            controller.OnChainReleased();
        }

        /// <summary>Drops the current chain without playing it (e.g. when a menu opens).</summary>
        public void Cancel() { Dragging = false; chain.Clear(); }

        // ------------------------------------------------------------------ link drawing
        void LateUpdate()
        {
            usedSegments = 0;
            if (chain.Count > 0 && controller != null)
            {
                Color c = GameData.StarColours[controller.Run.board[chain[0]].colour];
                for (int k = 1; k < chain.Count; k++) Link(CellLocal(chain[k - 1]), CellLocal(chain[k]), c, 1f);
                if (Dragging) Link(CellLocal(chain[chain.Count - 1]), pointerLocal, c, 0.6f);
            }
            else if (hint != null && hint.Count > 1)
            {
                float a = 0.25f + 0.2f * Mathf.Sin(Time.unscaledTime * 4f);
                for (int k = 1; k < hint.Count; k++) Link(CellLocal(hint[k - 1]), CellLocal(hint[k]), Color.white, a);
            }
            for (int k = usedSegments; k < segments.Count; k++) segments[k].enabled = false;
        }

        /// <summary>One glowing link: a wide coloured glow with a thin white core on top.</summary>
        void Link(Vector2 a, Vector2 b, Color colour, float alpha)
        {
            Segment(a, b, 34f, new Color(colour.r, colour.g, colour.b, 0.55f * alpha));
            Segment(a, b, 12f, new Color(1f, 1f, 1f, alpha));
        }

        void Segment(Vector2 a, Vector2 b, float width, Color colour)
        {
            Image img;
            if (usedSegments < segments.Count) img = segments[usedSegments];
            else
            {
                var go = new GameObject("Link", typeof(RectTransform));
                go.transform.SetParent(lineLayer, false);
                img = go.AddComponent<Image>();
                img.sprite = lineSprite;
                img.raycastTarget = false;
                var r = img.rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(0.5f, 1f);
                r.pivot = new Vector2(0f, 0.5f);
                segments.Add(img);
            }
            usedSegments++;
            img.enabled = true;
            img.color = colour;
            Vector2 d = b - a;
            var rt = img.rectTransform;
            rt.anchoredPosition = a;
            rt.sizeDelta = new Vector2(d.magnitude, width);
            rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        }
    }
}
