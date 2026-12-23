// Tiffin Rush - the platform: catches the flick, shows the box in hand and the next two on the handcart,
// and draws the dotted path while the finger aims.
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TiffinRush
{
    public class PlatformView : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, IInitializePotentialDragHandler
    {
        public GameAssets assets;
        [HideInInspector] public GameController controller;
        public RectTransform frame;                   // 1080 x 1920, used to turn touches into frame pixels
        public BoxView hand, next1, next2, ghost;
        public Image[] dots = new Image[11], dotFills = new Image[11], chevrons = new Image[3];
        public Text helper, nextLabel, tipWarning, news;
        public GameObject sign;
        public Image[] helpBacks = new Image[5], helpIcons = new Image[5];

        int finger = int.MinValue;
        Vector2 down, drag;
        bool moved;
        float pop = 1f, wobble;

        public void Pop() { pop = 0f; }
        public void Refuse() { wobble = 1f; }
        public void CancelPress() { finger = int.MinValue; moved = false; }

        // ------------------------------------------------------------------ input
        public void OnInitializePotentialDrag(PointerEventData e) { e.useDragThreshold = false; }
        public void OnPointerDown(PointerEventData e)
        {
            if (finger != int.MinValue || !controller.CanFlick || !ToFrame(e, out down)) return;
            finger = e.pointerId;
            drag = Vector2.zero;
            moved = false;
        }
        public void OnDrag(PointerEventData e)
        {
            if (e.pointerId != finger || !ToFrame(e, out var p)) return;
            drag = p - down;
            if (drag.magnitude > 14f) moved = true;
        }
        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId != finger) return;
            if (ToFrame(e, out var p)) drag = p - down;
            CancelPress();
            if (controller.CanFlick) controller.Flick(drag.x, drag.y);
        }
        void OnDisable() { CancelPress(); }
        bool ToFrame(PointerEventData e, out Vector2 p)
        {
            bool ok = RectTransformUtility.ScreenPointToLocalPointInRectangle(frame, e.position, e.pressEventCamera, out var local);
            p = new Vector2(local.x + UIBuilder.FrameW / 2f, UIBuilder.FrameH / 2f - local.y);
            return ok;
        }

        // ------------------------------------------------------------------ drawing
        static Vector2 OnCart(float x, Box b, float scale) => new Vector2(x, -(GameData.CartY - (b.kind == BoxKind.Double ? 51f : 37f) * scale));

        public void Refresh(RunState run, bool showQueue, bool showHand, float dt, float time)
        {
            pop = Mathf.Min(1f, pop + dt / 0.25f);
            wobble = Mathf.Max(0f, wobble - dt * 4f);
            nextLabel.enabled = showQueue;
            if (showQueue) { next1.Show(run.queue[1]); next1.Set(OnCart(822f, run.queue[1], 1f), 0f); next2.Show(run.queue[2]); next2.Set(OnCart(968f, run.queue[2], 0.82f), 0f, 0.82f, 0.9f); }
            else { next1.Hide(); next2.Hide(); }

            bool aiming = showHand && moved && finger != int.MinValue;
            var box = run.queue[0];
            if (showHand)
            {
                float k = Mathf.Max(0f, Ease.Back(pop));
                var p = new Vector2(GameData.HomeX + Mathf.Sin(time * 60f) * wobble * 14f, GameData.HomeY - (box.kind == BoxKind.Double ? 22f : 0f) + (1f - k) * 30f);
                if (aiming) p += new Vector2(Mathf.Clamp(drag.x, -90f, 90f) * 0.4f, Mathf.Clamp(drag.y, -200f, 40f) * 0.4f);
                hand.Show(box);
                hand.Set(new Vector2(p.x, -p.y), aiming ? Mathf.Clamp(drag.x / 900f, -0.2f, 0.2f) : 0f, 1.55f * (0.6f + 0.4f * k));
                DrawAim(run, box, p, aiming, time);
            }
            else { hand.Hide(); DrawAim(run, box, Vector2.zero, false, time); }

            for (int i = 0; i < chevrons.Length; i++)
            {
                bool on = showHand && !aiming && !run.running;
                chevrons[i].enabled = on;
                float a = Mathf.Repeat(time * 1.4f + i / 3f, 1f);
                chevrons[i].rectTransform.anchoredPosition = new Vector2(GameData.HomeX, -(1590f - a * 120f));
                chevrons[i].color = GameData.Alpha(GameData.Marigold, Mathf.Sin(a * Mathf.PI) * 0.9f);
            }
            for (int i = 0; i < helpBacks.Length; i++)
            {
                bool on = i < run.help.Count;
                helpBacks[i].enabled = helpIcons[i].enabled = on;
                if (on) helpIcons[i].sprite = assets.helps[run.help[i]];
            }
        }

        void DrawAim(RunState run, Box box, Vector2 from, bool on, float time)
        {
            var a = on ? RunState.AimAt(drag.x, drag.y) : default(Aim);
            bool open = a.ok && run.Open(a.lane), bad = open && run.WouldFall(a.lane, box, a.off);
            Vector2 to = Vector2.zero;
            if (a.ok) to = new Vector2(GameData.LaneX[a.lane] + (float)a.off * GameData.Spread, GameData.Crate - (open ? BikeView.StackHeight(run.bikes[a.lane].boxes) : 0f) - GameData.BoxHeight(box.kind) / 2f);
            from.y -= 60f;
            for (int i = 0; i < dots.Length; i++)
            {
                dots[i].enabled = dotFills[i].enabled = a.ok;
                if (!a.ok) continue;
                float k = (i + 1 + Mathf.Repeat(time * 3f, 1f)) / 12f;
                dots[i].rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(from.x, to.x, k), -(Mathf.Lerp(from.y, to.y, k) - Mathf.Sin(k * Mathf.PI) * 60f));
                dotFills[i].color = !open ? GameData.Dim : bad ? GameData.Vermilion : GameData.Paper;
            }
            if (open) { ghost.Show(box); ghost.Set(new Vector2(to.x, -to.y), 0f, 1f, 0.55f); } else ghost.Hide();
            tipWarning.enabled = bad;
            if (bad) tipWarning.rectTransform.anchoredPosition = new Vector2(to.x, -(to.y - 60f));
        }
    }
}
