// Tiffin Rush - one bicycle with its dabbawala and the stack on the carrier. The stack is a springy pendulum
// that settles where the load leans, so a bad throw swings before it stays crooked.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TiffinRush
{
    public class BikeView : MonoBehaviour
    {
        public const float Hot = 0.68f;              // how close to tipping counts as danger

        public GameAssets assets;
        public int lane;
        public RectTransform rt;
        public CanvasGroup group;
        public Image person;
        public RectTransform personRT;
        public BoxView[] boxes = new BoxView[RunState.Max];
        public RectTransform[] chips = new RectTransform[RunState.Max];
        public Image[] chipFills = new Image[RunState.Max];
        public Text[] chipTexts = new Text[RunState.Max];
        public GameObject level;
        public Image levelFill;
        public RectTransform levelDot, pill;
        public Text pillText;

        [Header("Feel")]
        public float stiffness = 90f, damping = 9f, swing = 0.2f;

        float angle, velocity, pop, moodTime;
        Pose mood;
        bool riding;
        readonly Vector2[] at = new Vector2[RunState.Max];
        readonly float[] turn = new float[RunState.Max];

        public float Lean { get; private set; }      // -1 to 1: the share of the limit used
        public float Angle => angle;

        public void ResetSway() { angle = velocity = pop = 0f; }
        public void Bump(float off) { velocity += off * 2.4f; pop = 1f; }
        public void SetMood(Pose p, float seconds) { mood = p; moodTime = seconds; }

        /// <summary>enter runs from 0 (far down the street) to 1 (at the kerb).</summary>
        public void Place(float enter)
        {
            float k = Ease.Out(enter);
            rt.anchoredPosition = new Vector2(Mathf.Lerp(GameData.VanishX, GameData.LaneX[lane], k), -Mathf.Lerp(GameData.VanishY, GameData.Crate, k));
            rt.localScale = Vector3.one * Mathf.Lerp(0.35f, 1f, k);
            group.alpha = Mathf.Min(1f, enter * 3f);
        }

        /// <summary>Boxes above the carrier, in the bike's own units (y up from the deck).</summary>
        void Bend(List<Box> list, float a)
        {
            float h = 0f;
            for (int i = 0; i < list.Count; i++)
            {
                float hh = GameData.BoxHeight(list[i].kind), m = h + hh / 2f, bend = a * (0.55f + m / 700f);
                at[i] = new Vector2((float)list[i].off * GameData.Spread + Mathf.Sin(bend) * m, Mathf.Cos(bend) * m);
                turn[i] = bend;
                h += hh - 2f;
            }
        }
        public static float StackHeight(List<Box> list)
        {
            float h = 0f;
            foreach (var b in list) h += GameData.BoxHeight(b.kind) - 2f;
            return h;
        }
        /// <summary>Where box i is now, in frame pixels.</summary>
        public Vector2 BoxAt(int i, out float a) { a = turn[i]; return new Vector2(GameData.LaneX[lane] + at[i].x, GameData.Crate - at[i].y); }

        public void Refresh(RunState run, Count count, float dt, float time)
        {
            var bike = run.bikes[lane];
            int n = bike.boxes.Count;
            Lean = n > 0 ? Mathf.Clamp((float)(bike.lean / run.Limit(n)), -1f, 1f) : 0f;
            bool hot = Mathf.Abs(Lean) > Hot;
            float want = n == 0 ? 0f : Lean * swing + (hot ? Mathf.Sin(time * 9f + lane) * 0.018f : Mathf.Sin(time * 2f + lane) * 0.004f);
            velocity += ((want - angle) * stiffness - velocity * damping) * dt;
            angle = Mathf.Clamp(angle + velocity * dt, -0.32f, 0.32f);
            pop = Mathf.Max(0f, pop - dt * 6f);
            moodTime -= dt;

            var pose = moodTime > 0f ? mood : hot && bike.state == BikeState.Ready ? Pose.Worry : Pose.Idle;
            person.sprite = assets.Person(lane, pose);
            personRT.anchoredPosition = new Vector2(-158f, -(GameData.Ground - GameData.Crate - 200f) - Mathf.Sin(time * 2.2f + lane * 2f) * 1.5f);

            Bend(bike.boxes, angle);
            for (int i = 0; i < boxes.Length; i++)
            {
                if (i < n) { boxes[i].Show(bike.boxes[i]); boxes[i].Set(at[i], turn[i], i == n - 1 ? 1f + pop * 0.1f : 1f); } else boxes[i].Hide();
                bool link = i > 0 && i < n && count.links[i] != 0;
                if (chips[i].gameObject.activeSelf != link) chips[i].gameObject.SetActive(link);
                if (!link) continue;
                chips[i].anchoredPosition = (at[i] + at[i - 1]) / 2f + new Vector2(lane == 2 ? -88f : 88f, 0f);
                int c = bike.boxes[i].colour;
                chipFills[i].color = count.links[i] == 3 ? GameData.Marigold : count.links[i] == 1 ? GameData.BoxColours[c] : GameData.Sky;
                chipTexts[i].text = "+" + count.adds[i];
                chipTexts[i].color = count.links[i] == 1 && c != 1 ? GameData.Paper : GameData.Ink;
            }

            bool any = n > 0;
            if (level.activeSelf != any) { level.SetActive(any); pill.gameObject.SetActive(any); }
            if (!any) return;
            levelFill.color = hot ? GameData.Vermilion : GameData.Sky;
            levelDot.anchoredPosition = new Vector2(Lean * 50f, 0f);
            float top = at[n - 1].y + GameData.BoxHeight(bike.boxes[n - 1].kind) / 2f + 40f;
            pill.anchoredPosition = new Vector2(Mathf.Clamp(at[n - 1].x, 100f - GameData.LaneX[lane], 980f - GameData.LaneX[lane]), Mathf.Min(top, GameData.Crate - 400f));
            pillText.text = count.coins + " x " + count.mult;
            pillText.color = count.mult > 1 ? GameData.Marigold : GameData.Paper;
        }

        // ---------------------------------------------------------------- parked on the title screen
        public void ShowParked(List<Box> load)
        {
            for (int i = 0; i < boxes.Length; i++) if (i < load.Count) boxes[i].Show(load[i]); else boxes[i].Hide();
        }
        public void Sway(List<Box> load, float a, Pose pose, float time)
        {
            person.sprite = assets.Person(lane, pose);
            personRT.anchoredPosition = new Vector2(-158f, 25f - Mathf.Sin(time * 2.2f + lane * 2f) * 1.5f);
            Bend(load, a);
            for (int i = 0; i < load.Count; i++) boxes[i].Set(at[i], turn[i]);
        }

        // ---------------------------------------------------------------- riding away: a second copy of the view, seen from behind
        public void StartRide(List<Box> load, float a)
        {
            gameObject.SetActive(true);
            person.sprite = assets.Person(lane, Pose.Ride);
            personRT.anchoredPosition = new Vector2(0f, 56f);
            Bend(load, a);
            for (int i = 0; i < boxes.Length; i++)
            {
                chips[i].gameObject.SetActive(false);
                if (i < load.Count) { boxes[i].Show(load[i]); boxes[i].Set(at[i], turn[i]); } else boxes[i].Hide();
            }
            level.SetActive(false);
            pill.gameObject.SetActive(false);
        }
        public void Ride(float t)
        {
            const float Time = 1.15f;
            float k = Ease.In(Mathf.Min(1f, t / Time)) * 0.7f + 0.3f * t / Time, s = Mathf.Lerp(1f, 0.16f, k);
            rt.localScale = Vector3.one * s;
            rt.anchoredPosition = new Vector2(Mathf.Lerp(GameData.LaneX[lane], GameData.VanishX + (lane - 1) * 40f, k) + Mathf.Sin(t * 16f) * 5f * s, -(Mathf.Lerp(GameData.Crate, GameData.VanishY - 28f, k) - Mathf.Abs(Mathf.Sin(t * 14f)) * 5f));
            group.alpha = t > 1f ? Mathf.Clamp01(1f - (t - 1f) / 0.15f) : 1f;
        }
    }
}
