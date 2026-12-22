// Huddle Up - the huddle: touch input, draw order, the warm-group glow, chill marks, wind arrow and move arrows.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HuddleUp
{
    /// <summary>Sits on an invisible Image that covers the huddle. Press a penguin to preview, slide to change, let go to choose.</summary>
    public class HuddleBoard : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public GameController controller;
        public GameAssets assets;
        [Tooltip("Zero-size layer whose origin is the middle of the huddle.")]
        public RectTransform origin;
        public RectTransform penguinLayer;
        [Tooltip("Penguins by id (not by cell).")]
        public PenguinView[] penguins = new PenguinView[GameData.Cells];
        public Image[] glows = new Image[GameData.Cells], mats = new Image[GameData.Cells];
        public Image[] chillMarks = new Image[GameData.Cells];
        public Text[] chillTexts = new Text[GameData.Cells];
        [Tooltip("0: tapped penguin going in. 1 and 2: penguins stepping out.")]
        public Image[] moveArrows = new Image[3];
        public Image windArrow;

        /// <summary>Screen step (y up) towards each wind side, in Hex.Dirs order.</summary>
        public static Vector2 SideStep(int d) => new Vector2(GameData.DX * (Hex.Dirs[d, 0] + Hex.Dirs[d, 1] * 0.5f), -GameData.DY * Hex.Dirs[d, 1]);

        public int Pressed { get; private set; } = -1;
        float pulse;
        bool windVisible;
        Vector2 windBase, windDir;
        readonly bool[] risky = new bool[GameData.Cells];
        readonly int[] shownWarm = new int[GameData.Cells];
        List<int> group = new List<int>();

        // ------------------------------------------------------------------ input
        int CellAt(PointerEventData e)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(origin, e.position, e.pressEventCamera, out Vector2 p)) return -1;
            int best = -1;
            float bd = 98f;
            for (int i = 0; i < GameData.Cells; i++)
            {
                Vector2 c = PenguinView.CellPos(i);
                float d = new Vector2(p.x - c.x, (p.y - c.y - 14f) * 0.95f).magnitude;
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }

        public void OnPointerDown(PointerEventData e) { if (controller.CanPlay) Press(CellAt(e)); }
        public void OnDrag(PointerEventData e) { if (controller.CanPlay) Press(CellAt(e)); }
        public void OnPointerUp(PointerEventData e)
        {
            int i = Pressed;
            Press(-1);
            if (i >= 0 && controller.CanPlay && CellAt(e) == i) controller.Choose(i);
        }

        void Press(int i)
        {
            if (i == Pressed) return;
            Pressed = i;
            controller.OnPressChanged(i);
        }

        public void CancelPress() { Pressed = -1; }

        // ------------------------------------------------------------------ views
        public PenguinView At(int cell)
        {
            foreach (var p in penguins) if (p.cell == cell) return p;
            return null;
        }

        /// <summary>Shows a run exactly as the rules have it.</summary>
        public void Sync(RunState run)
        {
            for (int c = 0; c < GameData.Cells; c++)
            {
                var p = penguins[run.id[c]];
                p.Place(c);
                p.SetWarm(run.warm[c]);
                p.SetEgg(run.egg[c]);
            }
            SortByDepth();
        }

        public void SetWarmth(int[] warm) { foreach (var p in penguins) p.SetWarm(warm[p.cell]); }

        /// <summary>Penguins lower on the screen are drawn in front.</summary>
        public void SortByDepth()
        {
            var list = new List<PenguinView>(penguins);
            list.Sort((a, b) => a.pos.y != b.pos.y ? b.pos.y.CompareTo(a.pos.y) : a.pos.x.CompareTo(b.pos.x));
            for (int i = 0; i < list.Count; i++) list[i].transform.SetSiblingIndex(i);
        }

        public void Pulse() { pulse = 1f; }

        /// <summary>The coming gust: the big arrow and a mark on every penguin it will chill.
        /// Red marks are eggs that would freeze. Pass null to hide everything.</summary>
        public void ShowGust(RunState run, TurnResult preview)
        {
            windVisible = run != null;
            windArrow.enabled = windVisible;
            int[] chill = run != null ? run.Chill(run.Current) : null;
            for (int c = 0; c < GameData.Cells; c++)
            {
                bool on = chill != null && chill[c] > 0;
                chillMarks[c].gameObject.SetActive(on);
                risky[c] = false;
                if (!on) continue;
                int warm = preview != null ? preview.afterMove[c] : run.warm[c];
                bool hasEgg = preview != null ? preview.state.egg[c] != Egg.None || preview.frozen.Contains(c) : run.egg[c] != Egg.None;
                risky[c] = hasEgg && warm - chill[c] <= 0;
                chillMarks[c].sprite = risky[c] ? assets.badge : assets.chill;
                chillMarks[c].color = risky[c] ? GameData.Danger : Color.white;
                chillTexts[c].text = "-" + chill[c];
                chillTexts[c].color = risky[c] ? GameData.Ink : Color.white;
            }
            if (!windVisible) return;
            int from = run.Current.from;
            bool howl = run.Current.howl;
            Vector2 dir = SideStep(from).normalized;
            float far = from == 0 || from == 3 ? 474f : from < 3 ? 500f : 520f;
            windBase = dir * far + new Vector2(0, 14f);
            windDir = -dir;
            windArrow.sprite = howl ? assets.windHowl : assets.wind;
            windArrow.rectTransform.sizeDelta = howl ? new Vector2(144, 115) : new Vector2(126, 101);
            windArrow.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(windDir.y, windDir.x) * Mathf.Rad2Deg);
        }

        /// <summary>Arrows for the move a tap would make. Pass null to hide them.</summary>
        public void ShowMove(int[] path)
        {
            for (int i = 0; i < moveArrows.Length; i++) moveArrows[i].enabled = false;
            if (path == null || path.Length < 2) return;
            for (int k = path.Length - 1; k > 0; k--) SetArrow(moveArrows[k], path[k], path[k - 1], 0.72f);
            SetArrow(moveArrows[0], path[0], 0, path.Length > 2 ? 0.66f : 0.86f);
        }

        static void SetArrow(Image img, int a, int b, float length)
        {
            Vector2 A = PenguinView.CellPos(a), B = PenguinView.CellPos(b), d = B - A;
            float l = d.magnitude;
            var rt = img.rectTransform;
            rt.anchoredPosition = (A + B) * 0.5f + new Vector2(0, 20f) + new Vector2(d.y, -d.x) / l * 27f;
            rt.sizeDelta = new Vector2(l * length, 64f);
            rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            img.enabled = true;
        }

        // ------------------------------------------------------------------ per frame
        void Update()
        {
            float t = Time.unscaledTime;
            pulse = Mathf.Max(0f, pulse - Time.unscaledDeltaTime * 1.8f);
            bool changed = false;
            foreach (var p in penguins)
                if (shownWarm[p.cell] != p.Warm) { shownWarm[p.cell] = p.Warm; changed = true; }
            if (changed) group = RunState.WarmGroup(shownWarm);
            float s = 1f + pulse * 0.25f + Mathf.Sin(t * 3f) * 0.03f;
            for (int c = 0; c < GameData.Cells; c++)
            {
                bool on = group.Count > 1 && group.Contains(c);
                glows[c].enabled = on;
                glows[c].rectTransform.localScale = Vector3.one * s;
                mats[c].sprite = on ? assets.matWarm : assets.mat;
                if (risky[c]) chillMarks[c].rectTransform.anchoredPosition = PenguinView.CellPos(c) + new Vector2(0, 118f + Mathf.Sin(t * 9f) * 4f);
            }
            if (windVisible) windArrow.rectTransform.anchoredPosition = windBase + windDir * Mathf.Sin(t * 5f) * 9f;
        }
    }
}
