// Echo Supper - the cave: catches the finger, draws the aim line and the call, and owns the moths and crystals.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EchoSupper
{
    public class CaveView : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, IInitializePotentialDragHandler
    {
        public const float CallSpeed = 17f;          // field cells per second

        public GameAssets assets;
        [HideInInspector] public GameController controller;
        public RectTransform frame;                  // 1080 x 1920, used to turn touches into frame pixels
        public RectTransform mothLayer;
        public EchoRibbon callRibbon, aimRibbon;
        public BatView bat;
        public Image moon;
        public Image[] crystals = new Image[3];
        public Image[] aimRings = new Image[16];
        public Text[] aimFoods = new Text[16];
        public Image[] aimAlerts = new Image[8];
        public Image[] multBadges = new Image[8];
        public Text[] multTexts = new Text[8];
        public RectTransform[] dust = new RectTransform[0];

        readonly List<MothView> live = new List<MothView>();
        readonly Stack<MothView> spare = new Stack<MothView>();
        int finger = int.MinValue;
        bool hasAim;
        Vector2 aim;
        CallResult preview;                          // traced when the finger moves, not every frame

        // ------------------------------------------------------------------ input
        public void OnInitializePotentialDrag(PointerEventData e) { e.useDragThreshold = false; }
        public void OnPointerDown(PointerEventData e)
        {
            if (finger != int.MinValue || !controller.CanAim) return;
            finger = e.pointerId;
            controller.OnAimStart();
            Aim(e);
        }
        public void OnDrag(PointerEventData e) { if (e.pointerId == finger) Aim(e); }
        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId != finger) return;
            finger = int.MinValue;
            bool send = hasAim && controller.CanAim;
            var d = aim;
            HideAim();
            if (send) controller.SendCall(d.x, d.y); else controller.OnAimCancelled();
        }
        void OnDisable() { finger = int.MinValue; }

        void Aim(PointerEventData e)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(frame, e.position, e.pressEventCamera, out var local)) return;
            var p = new Vector2(local.x + 540f, 960f - local.y);
            if (p.y < GameData.FY - 10f) { HideAim(); controller.SetHelper("Let go up here to cancel", GameData.Cream); return; }
            float dx = (p.x - GameData.PX(RunState.BX)) / GameData.U, dy = (p.y - GameData.PY(RunState.BY)) / GameData.U;
            aim = new Vector2(dx, Mathf.Max(dy, 0.12f * Mathf.Abs(dx), 0.05f));
            preview = controller.Run.Trace(aim.x, aim.y);
            hasAim = true;
        }

        public void CancelPress() { finger = int.MinValue; HideAim(); }

        // ------------------------------------------------------------------ aim line
        void HideAim()
        {
            hasAim = false;
            bat.lean = 0f;
            aimRibbon.Clear();
            foreach (var r in aimRings) r.gameObject.SetActive(false);
            foreach (var a in aimAlerts) a.enabled = false;
            foreach (var b in multBadges) b.gameObject.SetActive(false);
        }

        static Vector2 P(double x, double y) => new Vector2(GameData.PX(x), GameData.PY(y));

        void Update()
        {
            float t = Time.unscaledTime, dt = Time.unscaledDeltaTime;
            for (int i = 0; i < dust.Length; i++)
            {
                var p = dust[i].anchoredPosition;
                p.y += (7f + i % 5 * 4f) * dt;
                p.x += Mathf.Sin(t * 0.5f + i) * 15f * dt;
                if (p.y > -GameData.FY) p.y -= GameData.FH;
                dust[i].anchoredPosition = p;
            }
            if (hasAim) DrawAim(t);
        }

        void DrawAim(float t)
        {
            var run = controller.Run;
            var res = preview;
            int sight = run.Sight;
            bat.lean = Mathf.Clamp(-aim.x / Mathf.Max(1f, Mathf.Abs(aim.x) + Mathf.Abs(aim.y)) * 0.3f, -0.22f, 0.22f);
            aimRibbon.Clear();
            Color faint = GameData.Alpha(GameData.Cream, 0.75f);
            for (int i = 0; i < res.legs.Count && i <= sight + 1; i++)
            {
                var l = res.legs[i];
                Vector2 a = P(l.x0, l.y0), b = P(l.x1, l.y1);
                if (i == 0) { a.y += 56f; aimRibbon.Dashes(a, b, 10f, 4f, 26f, t * 90f, faint, faint); }
                else if (i <= sight) aimRibbon.Dashes(a, b, 12f, 22f, 20f, t * 90f, GameData.Mint, GameData.Mint);
                else                                                 // past what the bat can hear: a hint that it goes on
                {
                    b = Vector2.Lerp(a, b, Mathf.Min(1f, 0.9f / Mathf.Max(0.01f, (float)l.len)));
                    aimRibbon.Dashes(a, b, 12f, 22f, 20f, t * 90f, GameData.Alpha(GameData.Mint, 0.7f), GameData.Alpha(GameData.Mint, 0f));
                }
            }
            for (int i = 0; i < multBadges.Length; i++)
            {
                bool on = i <= sight && i < res.legs.Count - 1;
                multBadges[i].gameObject.SetActive(on);
                if (!on) continue;
                var p = P(res.legs[i].x1, res.legs[i].y1);
                UIBuilder.AtC(multBadges[i].rectTransform, Mathf.Clamp(p.x, GameData.FX + 42, GameData.FX + GameData.FW - 42), Mathf.Clamp(p.y, GameData.FY + 42, GameData.FY + GameData.FH - 42), 74, 74);
                multTexts[i].text = "x" + res.legs[i + 1].mult;
            }
            int rings = 0, alerts = 0, caught = 0;
            double food = 0;
            foreach (var h in res.hits)
            {
                var m = Find(h.id);
                if (m == null) continue;
                if (h.kind == HitKind.Startle)
                {
                    if (alerts < aimAlerts.Length) { aimAlerts[alerts].enabled = true; UIBuilder.AtC(aimAlerts[alerts].rectTransform, m.pos.x + 46, m.pos.y - 48, 38, 48); alerts++; }
                    continue;
                }
                if (h.leg > sight || rings >= aimRings.Length) continue;
                var r = aimRings[rings];
                float s = 132f + Mathf.Sin(t * 8f) * 6f;
                r.gameObject.SetActive(true);
                r.color = h.kind == HitKind.Tail ? GameData.Lilac : GameData.Mint;
                UIBuilder.AtC(r.rectTransform, m.pos.x, m.pos.y, s, s);
                aimFoods[rings].rectTransform.anchoredPosition = new Vector2(66, m.pos.y > 1480f ? 8f : -124f);   // above the bottom row, where the bounce badges sit
                aimFoods[rings].text = h.kind == HitKind.Catch ? "+" + Num(h.food) : "";
                if (h.kind == HitKind.Catch) { caught++; food += h.food; }
                rings++;
            }
            for (int i = rings; i < aimRings.Length; i++) aimRings[i].gameObject.SetActive(false);
            for (int i = alerts; i < aimAlerts.Length; i++) aimAlerts[i].enabled = false;
            controller.SetHelper(caught > 0 ? "You can hear " + caught + (caught > 1 ? " moths" : " moth") + ", worth " + Num(food)
                : alerts > 0 ? "Straight at them? They'll hear it" : "Bounce it off a wall first", GameData.Mint);
        }

        /// <summary>12 or 12.5: halves only show when there are some.</summary>
        public static string Num(double v) => v % 1 == 0 ? ((int)v).ToString() : v.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);

        // ------------------------------------------------------------------ the call
        /// <summary>Draws the call as it is after 'time' seconds. starts[i] is when leg i begins.</summary>
        public void DrawCall(List<Leg> legs, List<float> starts, float time, float alpha, bool front)
        {
            callRibbon.Clear();
            for (int i = 0; i < legs.Count; i++)
            {
                if (time < starts[i]) break;
                var l = legs[i];
                float k = Mathf.Min(1f, (time - starts[i]) * CallSpeed / Mathf.Max(0.001f, (float)l.len));
                Vector2 a = P(l.x0, l.y0), b = Vector2.Lerp(a, P(l.x1, l.y1), k);
                Color c = i == 0 ? GameData.Cream : GameData.Mint;
                float w = i == 0 ? 10f : 14f + Mathf.Min(6, l.mult) * 3f;
                callRibbon.Line(a, b, w * 2.4f, GameData.Alpha(c, 0.22f * alpha));
                callRibbon.Line(a, b, w * 0.6f, GameData.Alpha(c, 0.9f * alpha));
                if (k >= 1f || !front) continue;
                Vector2 d = (P(l.x1, l.y1) - a).normalized;          // the wave front: three arcs facing the way it travels
                float ang = Mathf.Atan2(d.y, d.x);
                for (int q = 0; q < 3; q++) callRibbon.Arc(b - d * (40f + q * 26f), 52f, ang, 0.75f, 11f - q * 3f, GameData.Alpha(c, 1f - q * 0.3f));
            }
        }
        public void ClearCall() { callRibbon.Clear(); }

        // ------------------------------------------------------------------ moths and crystals
        public MothView Find(int id) { foreach (var m in live) if (m.id == id) return m; return null; }
        public IReadOnlyList<MothView> Live => live;
        public static Vector2 CellPos(int c, int r) => P(c + 0.5, r + 0.5);

        public MothView Spawn(Moth m)
        {
            var v = spare.Count > 0 ? spare.Pop() : UIBuilder.BuildMoth(mothLayer, assets);
            v.gameObject.SetActive(true);
            v.Set(m);
            v.pos = CellPos(m.c, m.r);
            live.Add(v);
            return v;
        }
        public void Remove(MothView v)
        {
            if (!live.Remove(v)) return;
            v.gameObject.SetActive(false);
            spare.Push(v);
        }
        public void ClearMoths() { for (int i = live.Count - 1; i >= 0; i--) Remove(live[i]); }

        public void ShowNight(RunState run)
        {
            for (int i = 0; i < crystals.Length; i++)
            {
                bool on = i < run.rocks.Count;
                crystals[i].gameObject.SetActive(on);
                if (on) { var p = CellPos(run.rocks[i].c, run.rocks[i].r); UIBuilder.AtC(crystals[i].rectTransform, p.x, p.y, 146, 146); }
            }
            moon.sprite = assets.moons[run.night - 1];
            ClearMoths();
            foreach (var m in run.moths) Spawn(m).size = 0f;
        }
    }
}
