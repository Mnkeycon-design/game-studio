// Tiffin Rush - the game loop: title, trains, flicks, deliveries, chai breaks, the stamp book and the end of the day.
// Rules live in Rules.cs (RunState). This class turns their results into animation and sound.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace TiffinRush
{
    public class GameController : MonoBehaviour
    {
        public GameAssets assets;
        public UIRefs ui;
        public Juice juice;
        public AudioManager audioManager;

        [Header("Tuning")]
        [Tooltip("Seconds a flicked box is in the air.")] public float flightTime = 0.3f;
        [Tooltip("Seconds left when the clock starts to hurry.")] public float hurryAt = 10f;

        public enum Screen { Title, Play, Chai, Over }
        public enum Phase { Arrive, Play, Ring }
        public Screen Current { get; private set; }
        public Phase Now { get; private set; }
        public RunState Run { get; private set; }

        class Flight { public BoxView view; public Box box; public int lane; public float t; public double off; public Vector2 from; }
        class Tumbler { public BoxView view; public Vector2 p, v; public float r, spin, t; }

        readonly List<Flight> flights = new List<Flight>();
        readonly List<Tumbler> tumblers = new List<Tumbler>();
        readonly Stack<BoxView> spareBoxes = new Stack<BoxView>();
        readonly List<int> back = new List<int>();
        readonly Dictionary<CanvasGroup, Coroutine> fades = new Dictionary<CanvasGroup, Coroutine>();
        readonly float[] enter = new float[3], rideTime = new float[3];
        readonly bool[] wantSend = new bool[3], lit = new bool[3];
        readonly float[] creak = new float[3];
        static readonly Bike[] TitleLoads = MakeTitleLoads();

        float shownTips, shownScore, meterPop, bannerTime = 99f, bannerHold = 2f, toastTime = 99f, playTime;
        int lastTick;
        bool startAfterTutorial;
        int[] stampsBefore;

        /// <summary>True while the player may flick a box.</summary>
        public bool CanFlick => Current == Screen.Play && Now == Phase.Play && !GameTime.paused;
        public int InFlight(int lane) { int n = 0; foreach (var f in flights) if (f.lane == lane) n++; return n; }
        public bool IsShowing(CanvasGroup g) => g != null && g.blocksRaycasts;

        // ------------------------------------------------------------------ setup
        void Awake()
        {
            Application.targetFrameRate = 60;
            GameTime.paused = false;                     // statics survive when domain reload is off
            if (assets == null) assets = Resources.Load<GameAssets>("TiffinRushAssets");
            if (ui == null || ui.root == null) BuildRuntimeScene();
            if (juice == null) juice = gameObject.AddComponent<Juice>();
            WireJuice(juice, ui, assets);
            if (audioManager == null) audioManager = FindAnyObjectByType<AudioManager>();
            ui.platform.controller = this;
        }

        public static void WireJuice(Juice j, UIRefs ui, GameAssets a)
        {
            j.assets = a;
            j.fxLayer = ui.fxLayer;
            j.shakeTarget = ui.root;
            j.flash = ui.flash;
        }

        /// <summary>Safety net: if the scene was not built by the editor setup, build the UI now.</summary>
        void BuildRuntimeScene()
        {
            var go = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(UIBuilder.FrameW, UIBuilder.FrameH);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            if (FindAnyObjectByType<EventSystem>() == null) new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            ui = UIBuilder.Build(go.GetComponent<Canvas>(), assets);
        }

        void Start()
        {
            ui.playBtn.onClick.AddListener(() => { Click(); StartRun(); });
            ui.albumBtn.onClick.AddListener(() => { Click(); ShowAlbum(); });
            ui.howBtn.onClick.AddListener(() => { Click(); ShowTutorial(false); });
            ui.titleMuteBtn.onClick.AddListener(ToggleMute);
            ui.muteBtn.onClick.AddListener(ToggleMute);
            ui.tutBtn.onClick.AddListener(CloseTutorial);
            ui.albumBack.onClick.AddListener(() => { Click(); Show(ui.album, false); });
            ui.pauseBtn.onClick.AddListener(() => { if (CanFlick) { Click(); Pause(); } });
            ui.pauseContinue.onClick.AddListener(() => { Click(); GameTime.paused = false; Show(ui.pause, false); });
            ui.pauseRestart.onClick.AddListener(() => { Click(); StartRun(); });
            ui.pauseMenu.onClick.AddListener(() => { Click(); ShowTitle(); });
            ui.overAgain.onClick.AddListener(() => { Click(); StartRun(); });
            ui.overAlbum.onClick.AddListener(() => { Click(); ShowAlbum(); });
            ui.overMenu.onClick.AddListener(() => { Click(); ShowTitle(); });
            for (int i = 0; i < 3; i++)
            {
                int n = i;
                ui.tags[i].touch.onClick.AddListener(() => { if (CanFlick) SendBike(n); });
                ui.helps[i].button.onClick.AddListener(() => PickHelp(n));
            }
            RefreshMute();
            ShowTitle();
        }

        // A phone call or a swipe home stops the clock, so nobody loses a train to it.
        void OnApplicationPause(bool gone) { if (gone && CanFlick) Pause(); }
        void OnApplicationFocus(bool focused) { if (!focused && !Application.isEditor && CanFlick) Pause(); }

        // ------------------------------------------------------------------ small helpers
        void Sfx(AudioClip clip, float volume = 1f, float pitch = 1f) { if (audioManager != null) audioManager.Play(clip, volume, pitch); }
        void Click() => Sfx(assets.click, 0.8f);
        void Duck(float s) { if (audioManager != null) audioManager.Duck(s); }
        static string N(double v) => ((long)Math.Round(v)).ToString("N0", CultureInfo.InvariantCulture);
        static IEnumerator Later(float seconds, Action act) { yield return Ease.Wait(seconds); act(); }
        void After(float seconds, Action act) { StartCoroutine(Later(seconds, act)); }

        void Show(CanvasGroup g, bool on)
        {
            if (g.blocksRaycasts == on && Mathf.Approximately(g.alpha, on ? 1f : 0f)) return;
            g.blocksRaycasts = g.interactable = on;
            if (on) g.transform.SetAsLastSibling();
            if (fades.TryGetValue(g, out var running) && running != null) StopCoroutine(running);
            fades[g] = StartCoroutine(Fade(g, on ? 1f : 0f));
        }
        static IEnumerator Fade(CanvasGroup g, float to)           // screens fade on real time, also while the game is paused
        {
            float from = g.alpha;
            for (float t = 0f; t < 1f; t += Mathf.Min(0.05f, Time.unscaledDeltaTime) / 0.2f) { g.alpha = Mathf.Lerp(from, to, t); yield return null; }
            g.alpha = to;
        }
        void ShowOnly(CanvasGroup g) { foreach (var o in new[] { ui.title, ui.chai, ui.over, ui.album, ui.pause, ui.tutorial }) Show(o, o == g); }

        void ToggleMute() { if (audioManager != null) audioManager.ToggleMute(); RefreshMute(); Click(); }
        void RefreshMute() { ui.muteIcon.sprite = ui.titleMuteIcon.sprite = SaveData.Muted ? assets.soundOff : assets.soundOn; }
        void Helper(string s) { ui.platform.helper.text = s; }
        void Banner(string title, string sub, float hold) { ui.bannerTitle.text = title; ui.bannerSub.text = sub; bannerHold = hold; bannerTime = 0f; }

        void Pause()
        {
            ui.platform.CancelPress();
            GameTime.paused = true;
            int n = Run.help.Count;
            float h = 640f + n * 78f;
            ui.pausePanel.sizeDelta = new Vector2(820f, h);
            ui.pausePanel.anchoredPosition = new Vector2(130f, -(960f - h / 2f));
            ui.pauseButtons.anchoredPosition = new Vector2(0f, -(170f + n * 78f));
            for (int i = 0; i < ui.pauseRows.Length; i++)
            {
                ui.pauseRows[i].root.SetActive(i < n);
                if (i >= n) continue;
                ui.pauseRows[i].icon.sprite = assets.helps[Run.help[i]];
                ui.pauseRows[i].text.text = GameData.Helps[Run.help[i]].text;
            }
            Show(ui.pause, true);
        }

        // ------------------------------------------------------------------ title, how to play, stamp book
        static Bike[] MakeTitleLoads()
        {
            int[][] loads = { new[] { 2, 1, 2, 2, 0, 3 }, new[] { 1, 6, 1, 5, 1, 4, 3, 4 }, new[] { 0, 2, 3, 3 } };       // colour, number, ...
            var all = new Bike[3];
            for (int l = 0; l < 3; l++)
            {
                all[l] = new Bike { stop = l };
                for (int i = 0; i < loads[l].Length; i += 2)
                    all[l].boxes.Add(new Box { colour = loads[l][i], number = loads[l][i + 1], kind = l == 1 && i == 6 ? BoxKind.Golden : BoxKind.Plain, off = i % 4 == 0 ? -0.1 : 0.14 });
            }
            return all;
        }

        public void ShowTitle()
        {
            StopRun();
            Run = null;
            Current = Screen.Title;
            ui.play.alpha = 0f;
            ui.play.blocksRaycasts = false;
            int got = 0;
            foreach (int n in SaveData.Stamps) if (n > 0) got++;
            ui.albumLabel.text = "Stamp book  " + got + "/12";
            ui.titleBest.text = SaveData.BestScore > 0 ? "Best score " + N(SaveData.BestScore) : "";
            for (int i = 0; i < 3; i++) ui.titleBikes[i].ShowParked(TitleLoads[i].boxes);
            ShowOnly(ui.title);
        }

        void ShowTutorial(bool thenPlay)
        {
            startAfterTutorial = thenPlay;
            ui.tutLabel.text = thenPlay ? "Let's go" : "Got it";
            if (thenPlay) GameTime.paused = true;
            Show(ui.tutorial, true);
        }
        void CloseTutorial()
        {
            Click();
            SaveData.TutorialSeen = true;
            SaveData.Save();
            Show(ui.tutorial, false);
            if (startAfterTutorial) GameTime.paused = false;
            startAfterTutorial = false;
        }

        void ShowAlbum()
        {
            var st = SaveData.Stamps;
            for (int l = 0; l < 3; l++) ui.lineTicks[l].enabled = GameData.LineDone(st, l);
            for (int i = 0; i < ui.stamps.Length; i++)
            {
                int n = st[i], lv = GameData.StampLevel(n);
                var s = ui.stamps[i];
                s.picture.sprite = n > 0 ? assets.stamps[i] : assets.stampEmpty;
                s.picture.rectTransform.localRotation = Quaternion.Euler(0, 0, n > 0 ? (i * 7 % 5 - 2) * -0.7f : 0f);
                s.order.enabled = n == 0;
                s.star.enabled = lv > 1;
                s.star.sprite = lv == 3 ? assets.starGold : assets.starSilver;
                s.count.text = n == 0 ? "Not yet" : lv == 3 ? n + " orders" : n + " of " + GameData.StampAt[lv] + " for " + (lv == 1 ? "silver" : "gold");
            }
            Show(ui.album, true);
        }

        // ------------------------------------------------------------------ a day
        void StopRun()
        {
            StopAllCoroutines();
            foreach (var g in new[] { ui.title, ui.chai, ui.over, ui.album, ui.pause, ui.tutorial }) g.alpha = g.blocksRaycasts ? 1f : 0f;   // finish any half-done fade
            fades.Clear();
            GameTime.paused = false;
            foreach (var f in flights) Recycle(f.view);
            foreach (var t in tumblers) Recycle(t.view);
            flights.Clear(); tumblers.Clear();
            foreach (var r in ui.riders) r.gameObject.SetActive(false);
            for (int l = 0; l < 3; l++) { rideTime[l] = 99f; enter[l] = 1f; wantSend[l] = lit[l] = false; creak[l] = 0f; }
            juice.Clear();
            ui.platform.CancelPress();
            ui.train.gameObject.SetActive(false);
            bannerTime = toastTime = 99f;
            if (audioManager != null) audioManager.Rush(false);
        }

        public void StartRun() => StartRun((uint)Environment.TickCount * 2654435761u);
        public void StartRun(uint seed)
        {
            stampsBefore = SaveData.Stamps;
            Run = new RunState(seed, stampsBefore);
            SaveData.Runs++;
            shownScore = 0f;
            BeginTrain();
            if (!SaveData.TutorialSeen) ShowTutorial(true);
        }

        void BeginTrain()
        {
            StopRun();
            Current = Screen.Play;
            Now = Phase.Arrive;
            shownTips = 0f;
            lastTick = 99;
            ui.play.alpha = 1f;
            ui.play.blocksRaycasts = true;
            ui.trainText.text = "Train " + Run.train;
            ui.platform.news.text = Run.Data.note;
            ui.rainShade.gameObject.SetActive(Run.Data.limit < 1);
            foreach (var b in ui.bikes) { b.ResetSway(); b.gameObject.SetActive(true); }
            ShowOnly(null);
            Banner("Train " + Run.train, Run.Data.note, 2f);
            Helper(Run.train == 1 ? "Flick the box onto a bike" : "The clock starts with your first flick");
            StartCoroutine(TrainPasses());
        }

        IEnumerator TrainPasses()
        {
            Sfx(assets.horn, 0.7f);
            Duck(1.2f);
            ui.train.gameObject.SetActive(true);
            StartCoroutine(Ease.Tween(1.35f, k => ui.train.anchoredPosition = new Vector2(Mathf.Lerp(-1300f, 1300f, Ease.InOut(k) * 0.6f + k * 0.4f), -1130f), Ease.Linear));
            After(0.25f, () => Sfx(assets.ride, 0.9f));
            yield return Ease.Wait(0.95f);
            Now = Phase.Play;
            ui.platform.Pop();
            Sfx(assets.whistle, 0.6f);
            yield return Ease.Wait(0.45f);
            ui.train.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ boxes
        BoxView Lend() { var v = spareBoxes.Count > 0 ? spareBoxes.Pop() : UIBuilder.BuildBox(ui.fxLayer, assets, "Moving"); return v; }
        void Recycle(BoxView v) { v.Hide(); spareBoxes.Push(v); }
        static Vector2 InFrame(Vector2 p) => new Vector2(p.x - UIBuilder.FrameW / 2f, UIBuilder.FrameH / 2f - p.y);

        public void Flick(double dx, double dy)
        {
            var a = RunState.AimAt(dx, dy);
            if (!a.ok || !CanFlick) return;
            if (!Run.Open(a.lane) || wantSend[a.lane] || InFlight(a.lane) + Run.bikes[a.lane].boxes.Count >= RunState.Max)
            {
                ui.platform.Refuse();
                Sfx(assets.creak, 0.5f);
                Helper("That bike is out. Pick another");
                return;
            }
            var box = Run.Take();
            var v = Lend();
            v.transform.SetParent(ui.fxLayer, false);
            v.Show(box);
            flights.Add(new Flight { view = v, box = box, lane = a.lane, off = a.off, from = new Vector2(GameData.HomeX + Mathf.Clamp((float)dx, -60f, 60f) * 0.4f, GameData.HomeY + Mathf.Clamp((float)dy, -160f, 0f) * 0.5f) });
            ui.platform.Pop();
            Sfx(assets.flick, 0.7f, Random.Range(0.95f, 1.05f));
            if (!ui.platform.helper.text.StartsWith("Tap", StringComparison.Ordinal)) Helper("");
        }

        void Land(Flight f)
        {
            Recycle(f.view);
            int l = f.lane;
            var b = Run.bikes[l];
            float top = GameData.Crate - BikeView.StackHeight(b.boxes);
            var r = Run.Land(l, f.box, f.off);
            if (r.fell) { Spill(l); return; }
            bool heavy = f.box.kind == BoxKind.Double;
            var at = new Vector2(GameData.LaneX[l] + (float)f.off * GameData.Spread, top - 30f);
            ui.bikes[l].Bump((float)f.off);
            Sfx(heavy ? assets.landHeavy : assets.lands[Random.Range(0, assets.lands.Length)], 0.8f, Random.Range(0.96f, 1.04f));
            juice.Burst(at + new Vector2(0, 34), 5, assets.puff, 190f, 40f, GameData.Paper);
            juice.Shake(heavy ? 0.25f : 0.1f);
            var c = Run.CountUp(b);
            if (r.add > 0)
            {
                var col = r.link == 2 ? GameData.Sky : GameData.BoxColours[f.box.colour];
                Sfx(assets.links[Mathf.Clamp(c.mult - 1, 1, assets.links.Length) - 1], 0.75f);
                juice.FloatText("+" + r.add + " mult", at + new Vector2(0, -40), 44 + Mathf.Min(4, r.add) * 6, r.link == 3 ? GameData.Marigold : r.link == 1 ? GameData.Paper : GameData.Sky);
                juice.Burst(at, 4 + r.add * 3, assets.petal, 380f, 160f, col);
                juice.Ring(at + new Vector2(0, 20), col, 240f, 0.4f);
            }
            if (c.met && !lit[l]) { Sfx(assets.order, 0.55f); ui.bikes[l].SetMood(Pose.Cheer, 0.9f); }
            if (r.full)
            {
                juice.FloatText("Full!", new Vector2(GameData.LaneX[l], at.y - 70f), 60, GameData.Marigold);
                After(0.25f, () => { if (Now == Phase.Play && Run.bikes[l].boxes.Count >= RunState.Max) SendBike(l); });
            }
            else if (wantSend[l]) SendBike(l);
            if (Run.train == 1 && Run.sent == 0 && ui.platform.helper.text == "" && b.boxes.Count >= 2) Helper("Tap a bike to send it off");
        }

        void Spill(int l)
        {
            var b = Run.bikes[l];
            float side = b.lean < 0 ? -1f : 1f;
            for (int i = 0; i < b.boxes.Count; i++)
            {
                float a = 0f;
                // the last box was never drawn on the stack, so it starts just above it
                var p = i < b.boxes.Count - 1 ? ui.bikes[l].BoxAt(i, out a) : new Vector2(GameData.LaneX[l] + (float)b.boxes[i].off * GameData.Spread, GameData.Crate - BikeView.StackHeight(b.boxes) + 34f);
                var v = Lend();
                v.transform.SetParent(ui.tumbleLayer, false);
                v.Show(b.boxes[i]);
                tumblers.Add(new Tumbler { view = v, p = p, r = a, v = new Vector2(side * Random.Range(120f, 380f), -Random.Range(180f, 440f)), spin = Random.Range(-0.3f, 0.7f) * 9f * side });
            }
            Run.Spill(l);
            wantSend[l] = false;
            ui.bikes[l].ResetSway();
            ui.bikes[l].SetMood(Pose.Worry, 2.4f);
            Sfx(assets.topple);
            Duck(0.8f);
            AudioManager.Haptic(true);
            juice.Shake(1f);
            juice.FloatText("Tipped over!", new Vector2(Mathf.Clamp(GameData.TagX[l], 200f, 880f), 740f), 58, GameData.Paper);
        }

        public void SendBike(int l, bool last = false)
        {
            var b = Run.bikes[l];
            if (b.state != BikeState.Ready || b.boxes.Count == 0) return;
            if (InFlight(l) > 0) { wantSend[l] = true; return; }
            var load = new List<Box>(b.boxes);
            float top = GameData.Crate - BikeView.StackHeight(load);
            var d = Run.Send(l);
            var c = d.count;
            wantSend[l] = lit[l] = false;
            if (ui.platform.helper.text.StartsWith("Tap", StringComparison.Ordinal)) Helper("");
            ui.riders[l].StartRide(load, ui.bikes[l].Angle);
            rideTime[l] = 0f;
            ui.bikes[l].ResetSway();
            enter[l] = 0f;
            Sfx(assets.send, 0.5f);
            Sfx(assets.ride, 0.8f);
            After(0.12f, () => Sfx(assets.coinUp, 0.7f));

            float big = Mathf.Clamp(56f + c.total * 0.06f, 60f, 130f), y = Mathf.Clamp(top - 70f, 420f, 900f);
            juice.FloatText("+" + N(c.total), new Vector2(Mathf.Clamp(GameData.LaneX[l], 200f, 880f), y), big, c.met ? GameData.Marigold : GameData.Paper);
            if (c.met)
            {
                juice.FloatText("Order met  x" + c.x.ToString("0.#", CultureInfo.InvariantCulture), new Vector2(Mathf.Clamp(GameData.TagX[l], 210f, 870f), y + big * 0.75f), 44, GameData.Paper, 0.08f);
                juice.Ring(new Vector2(GameData.LaneX[l], 900f), GameData.Marigold, 620f, 0.6f);
                juice.Burst(new Vector2(GameData.LaneX[l], y + 60f), 26, assets.petal, 560f, 220f, GameData.Marigold, GameData.Vermilion, GameData.Paper);
            }
            else juice.Burst(new Vector2(GameData.LaneX[l], y + 60f), 10, assets.petal, 560f, 220f, GameData.Marigold);
            if (c.total >= 400) { juice.Flash(0.5f); juice.Shake(0.5f); AudioManager.Haptic(true); }
            juice.Coins(new Vector2(GameData.LaneX[l], y + 120f), new Vector2(60f + 960f * Mathf.Clamp01((float)Run.tips / Run.goal), 292f), Mathf.Clamp(Mathf.RoundToInt(c.total / 30f), 3, 12));
            StartCoroutine(AddUp(Run.tips, Run.score));

            if (c.met) { SaveData.Stamps = Run.stamps; SaveData.Save(); }
            if (d.stamp > 0) StartCoroutine(StampToast(d.stop, d.stamp));
            if (!last && Now == Phase.Play && Run.tips >= Run.goal) StartCoroutine(CloseTrain(true));
        }

        IEnumerator AddUp(int tips, int score)
        {
            yield return Ease.Wait(0.5f);
            meterPop = 1f;
            float t0 = shownTips, s0 = shownScore;
            yield return Ease.Tween(0.45f, k => { shownTips = Mathf.Max(shownTips, Mathf.Lerp(t0, tips, k)); shownScore = Mathf.Max(shownScore, Mathf.Lerp(s0, score, k)); });
        }

        IEnumerator StampToast(int stop, int level)
        {
            yield return Ease.Wait(0.35f);
            ui.toastStamp.sprite = assets.stamps[stop];
            ui.toastStar.enabled = level > 1;
            ui.toastStar.sprite = level == 3 ? assets.starGold : assets.starSilver;
            ui.toastText.text = level == 1 ? "New stamp!" : level == 2 ? "Silver stamp!" : "Gold stamp!";
            toastTime = 0f;
            yield return Ease.Wait(0.25f);
            Sfx(assets.stamp, 0.9f);
            juice.Shake(0.35f);
        }

        // ------------------------------------------------------------------ the end of a train
        /// <summary>The goal is met, or the clock says one: every loaded bike leaves, then the train is counted.</summary>
        IEnumerator CloseTrain(bool goal)
        {
            Now = Phase.Ring;
            ui.platform.CancelPress();
            Helper("");
            if (audioManager != null) audioManager.Rush(false);
            if (!goal) { Sfx(assets.horn, 0.6f); Banner("1 PM!", "Last bikes away", 1.1f); }
            yield return Ease.Wait(goal ? 0.35f : 0.5f);
            while (flights.Count > 0) yield return null;
            for (int l = 0; l < 3; l++)
            {
                if (Run.bikes[l].state != BikeState.Ready || Run.bikes[l].boxes.Count == 0) continue;
                SendBike(l, true);
                yield return Ease.Wait(0.28f);
            }
            yield return Ease.Wait(1.15f);
            Run.Finish();
            shownTips = Run.tips;
            if (!Run.cleared) { EndDay(); yield break; }

            Sfx(Run.won ? assets.fed : assets.win);
            Duck(Run.won ? 3f : 1.8f);
            juice.Flash(0.6f);
            juice.Shake(0.4f);
            foreach (var b in ui.bikes) b.SetMood(Pose.Cheer, 3f);
            juice.Burst(new Vector2(540, 700), 60, assets.petal, 1000f, 320f, GameData.Marigold, GameData.Vermilion, GameData.Paper, GameData.Sky);
            int spare = (int)Math.Floor(Run.time);
            Banner(Run.won ? "Everyone is fed!" : "Lunch is served", Run.bonus > 0 ? "+" + Run.bonus + " for " + spare + (spare == 1 ? " second to spare" : " seconds to spare") : "Just in time", 2f);
            yield return Ease.Wait(0.4f);
            float s0 = shownScore;
            yield return Ease.Tween(0.7f, k => shownScore = Mathf.Lerp(s0, Run.score, k));
            yield return Ease.Wait(1f);
            if (Run.won) EndDay(); else ShowChai();
        }

        void ShowChai()
        {
            Current = Screen.Chai;
            Run.Deal();
            for (int i = 0; i < 3; i++)
            {
                var h = GameData.Helps[Run.offer[i]];
                ui.helps[i].icon.sprite = assets.helps[Run.offer[i]];
                ui.helps[i].name.text = h.name;
                ui.helps[i].text.text = h.text;
            }
            var next = GameData.Trains[Run.train];
            ui.nextTitle.text = "Next: train " + (Run.train + 1) + " of " + GameData.Trains.Length;
            ui.nextGoal.text = "Earn " + N(next.goal) + " in tips";
            ui.nextNote.text = next.note;
            ui.chaiScore.text = "Score " + N(Run.score);
            for (int i = 0; i < ui.ownedBacks.Length; i++)
            {
                bool on = i < Run.help.Count;
                ui.ownedBacks[i].gameObject.SetActive(on);
                if (!on) continue;
                ui.ownedBacks[i].rectTransform.anchoredPosition = new Vector2(540f + (i - (Run.help.Count - 1) / 2f) * 116f, -1795f);
                ui.ownedIcons[i].sprite = assets.helps[Run.help[i]];
            }
            Sfx(assets.chaiPour, 0.8f);
            ShowOnly(ui.chai);
        }
        void PickHelp(int i)
        {
            if (Current != Screen.Chai || Run.offer == null) return;
            Sfx(assets.order, 0.8f);
            Run.Pick(i);
            BeginTrain();
        }

        void EndDay()
        {
            int old = SaveData.BestScore;
            bool best = Run.score > old;
            if (best) SaveData.BestScore = Run.score;
            SaveData.Save();
            Current = Screen.Over;
            bannerTime = toastTime = 99f;
            bool won = Run.won;
            ui.overBack.color = won ? GameData.Sun : GameData.Sea;
            ui.overRays.color = won ? GameData.SunRay : GameData.SeaRay;
            ui.overTitle.text = won ? "Everyone is fed!" : "The bell beat us";
            ui.overDetail.text = won ? "Six trains, and nobody missed lunch" : "Train " + Run.train + " needed " + N(Run.goal - Run.tips) + " more in tips";
            for (int i = 0; i < 3; i++) ui.overPeople[i].sprite = assets.Person(i, won || (i == 1 && best && old > 0) ? Pose.Cheer : Pose.Idle);
            ui.newBest.SetActive(best && old > 0);
            ui.overBest.text = "Best " + N(SaveData.BestScore);
            ui.overFed.text = Run.fed.ToString();
            ui.overOrders.text = Run.orders.ToString();
            ui.overLoad.text = N(Run.best);
            ui.overAgainLabel.text = won ? "Play again" : "Try again";
            int got = 0, line = -1;
            foreach (int n in Run.stamps) if (n > 0) got++;
            for (int l = 2; l >= 0; l--) if (GameData.LineDone(Run.stamps, l) && !GameData.LineDone(stampsBefore, l)) line = l;
            ui.overStamps.text = line < 0 ? got + " of 12 stamps in the book" : "";
            ui.overLine.gameObject.SetActive(line >= 0);
            if (line >= 0)
            {
                ui.overLine.color = GameData.LineColours[line];
                ui.overLineText.text = GameData.Lines[line].name + " complete: " + GameData.Lines[line].text;
                After(1f, () => Sfx(assets.unlock, 0.9f));
            }
            if (!won) { Sfx(assets.lose, 0.8f); Duck(1.8f); }
            ShowOnly(ui.over);
            int total = Run.score;
            StartCoroutine(Ease.Tween(0.9f, k => ui.overScore.text = N(total * k)));
        }

        // ------------------------------------------------------------------ things that move every frame
        void Update()
        {
            float dt = GameTime.Delta;
            playTime += dt;
            float real = Time.unscaledTime;
            if (Current == Screen.Title) AnimateTitle(real, Mathf.Min(0.05f, Time.unscaledDeltaTime));
            if (IsShowing(ui.tutorial)) AnimateTutorial(real);
            if (IsShowing(ui.album)) ui.albumRays.localRotation = Quaternion.Euler(0, 0, -real * 1.7f);
            if (Current == Screen.Chai) { ui.chaiRays.localRotation = Quaternion.Euler(0, 0, -real * 1.7f); ui.chaiGlass.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(real * 1.4f) * 1.7f); }
            if (Current == Screen.Over)
            {
                ui.overRays.rectTransform.localRotation = Quaternion.Euler(0, 0, -real * 1.7f);
                for (int i = 0; i < 3; i++) ui.overPeople[i].rectTransform.anchoredPosition = new Vector2(300 + i * 240, -600f - Mathf.Sin(real * 2f + i) * 4f);
            }
            if (Run == null || Current == Screen.Title) return;
            if (Current == Screen.Play && Now == Phase.Play && dt > 0f) TickClock(dt);
            MoveBoxes(dt);
            MoveBikes(dt);
            DrawBoard(dt);
            DrawPopups(dt);
            if (ui.rainShade.gameObject.activeSelf) DrawRain();
        }

        void TickClock(float dt)
        {
            Run.Tick(dt, back);
            foreach (int l in back) if (enter[l] < 1f) { int lane = l; StartCoroutine(Ease.Tween(0.45f, k => enter[lane] = k, Ease.Linear)); }
            int s = (int)Math.Ceiling(Run.time);
            if (Run.running && s <= hurryAt && s != lastTick && s > 0)
            {
                if (lastTick > hurryAt && audioManager != null) audioManager.Rush(true);
                lastTick = s;
                Sfx(assets.tickTock, 0.9f, s <= 3 ? 1.25f : 1f);
            }
            if (Run.time <= 0) StartCoroutine(CloseTrain(false));
        }

        void MoveBoxes(float dt)
        {
            for (int i = 0; i < flights.Count; i++)
            {
                var f = flights[i];
                f.t += dt;
                if (f.t >= flightTime) { flights.RemoveAt(i--); Land(f); continue; }
                float k = f.t / flightTime, top = GameData.Crate - BikeView.StackHeight(Run.bikes[f.lane].boxes) - GameData.BoxHeight(f.box.kind) / 2f;
                var p = new Vector2(Mathf.Lerp(f.from.x, GameData.LaneX[f.lane] + (float)f.off * GameData.Spread, k), Mathf.Lerp(f.from.y, top, k) - Mathf.Sin(k * Mathf.PI) * 130f);
                f.view.Set(InFrame(p), (1f - k) * (float)f.off * 0.8f + Mathf.Sin(k * Mathf.PI) * 0.2f, Mathf.Lerp(1.55f, 1f, k));
            }
            for (int i = tumblers.Count - 1; i >= 0; i--)
            {
                var t = tumblers[i];
                t.t += dt;
                if (t.t >= 1.4f) { Recycle(t.view); tumblers.RemoveAt(i); continue; }
                t.v.y += 2300f * dt;
                t.p += t.v * dt;
                t.r += t.spin * dt;
                if (t.p.y > GameData.Ground - 30f && t.v.y > 0f) { t.p.y = GameData.Ground - 30f; t.v.y *= -0.42f; t.v.x *= 0.7f; t.spin *= 0.5f; }
                t.view.Set(InFrame(t.p), t.r, 1f, t.t > 1.1f ? Mathf.Clamp01(1f - (t.t - 1.1f) / 0.3f) : 1f);
            }
        }

        void MoveBikes(float dt)
        {
            for (int l = 0; l < 3; l++)
            {
                var b = Run.bikes[l];
                var c = Run.CountUp(b);
                var v = ui.bikes[l];
                bool here = b.state != BikeState.Away;
                if (v.gameObject.activeSelf != here) v.gameObject.SetActive(here);
                if (here) { v.Place(enter[l]); v.Refresh(Run, c, dt, playTime); }
                lit[l] = b.state == BikeState.Ready && c.met;
                ui.tags[l].Refresh(Run, c, playTime);
                if (here && b.state == BikeState.Ready && b.boxes.Count > 0 && Mathf.Abs(v.Lean) > BikeView.Hot)
                {
                    creak[l] -= dt;
                    if (creak[l] <= 0f) { creak[l] = 1.4f; Sfx(assets.creak, 0.35f); }
                }
                else creak[l] = 0f;
                if (!ui.riders[l].gameObject.activeSelf) continue;
                rideTime[l] += dt;
                if (rideTime[l] >= 1.15f) ui.riders[l].gameObject.SetActive(false); else ui.riders[l].Ride(rideTime[l]);
            }
            bool queue = Current == Screen.Play && Now != Phase.Ring;
            ui.platform.sign.SetActive(toastTime > 2.6f);
            ui.platform.Refresh(Run, queue, queue && (Now == Phase.Play || !ui.train.gameObject.activeSelf), dt, playTime);
        }

        void DrawBoard(float dt)
        {
            float t = (float)Run.time, m = 60f - t;
            bool hot = Run.running && t <= hurryAt;
            ui.scoreText.text = N(shownScore);
            ui.minuteHand.localRotation = Quaternion.Euler(0, 0, -m * 6f);
            ui.hourHand.localRotation = Quaternion.Euler(0, 0, -(12f + m / 60f) * 30f);
            ui.countdown.enabled = hot;
            if (hot) ui.countdown.text = Mathf.CeilToInt(t).ToString();
            ui.clock.localRotation = Quaternion.Euler(0, 0, hot ? Mathf.Sin(playTime * 40f) * 1.7f : 0f);
            ui.clock.localScale = Vector3.one * (hot ? 1f + 0.04f * Mathf.Abs(Mathf.Sin(playTime * 6f)) : 1f);
            meterPop = Mathf.Max(0f, meterPop - dt * 4f);
            ui.meter.localScale = new Vector3(1f, 1f + meterPop * 0.16f, 1f);
            ui.meterFill.fillAmount = Mathf.Clamp01(shownTips / Run.goal);
            ui.meterText.text = N(shownTips) + " / " + N(Run.goal);
        }

        void DrawPopups(float dt)
        {
            bannerTime += dt;
            PopIn(ui.banner, bannerTime < 0.25f ? Ease.Back(bannerTime / 0.25f) : bannerTime > bannerHold - 0.25f ? 1f - (bannerTime - bannerHold + 0.25f) / 0.25f : 1f);
            toastTime += dt;
            PopIn(ui.toast, toastTime < 0.25f ? Ease.Back(toastTime / 0.25f) : toastTime > 2.3f ? 1f - (toastTime - 2.3f) / 0.25f : 1f);
            ui.toastMark.enabled = toastTime > 0.25f;
        }
        static void PopIn(CanvasGroup g, float k)
        {
            g.alpha = k > 0f ? 1f : 0f;
            if (k > 0f) g.transform.localScale = new Vector3(k, k, 1f);
        }

        void DrawRain()
        {
            for (int i = 0; i < ui.rain.Length; i++)
            {
                float y = Mathf.Repeat(i * 733 % 1500 + playTime * (1250 + i * 97 % 500), 1480f) - 60f;
                ui.rain[i].anchoredPosition = new Vector2(Mathf.Repeat(i * 397 % 1180 + 60f - y * 0.12f, 1180f) - 50f, y < 1400f ? -y : 100f);
            }
        }

        void AnimateTitle(float t, float dt)
        {
            ui.logo.anchoredPosition = new Vector2(540, -300f - Mathf.Sin(t * 1.6f) * 6f);
            ui.logo.localRotation = Quaternion.Euler(0, 0, -Mathf.Sin(t * 0.8f) * 0.5f);
            for (int i = 0; i < 3; i++) ui.titleBikes[i].Sway(TitleLoads[i].boxes, Mathf.Sin(t * 1.3f + i * 2f) * 0.07f, Mathf.Sin(t * 0.7f + i * 2.1f) > 0.75f ? Pose.Cheer : Pose.Idle, t);
        }

        void AnimateTutorial(float t)
        {
            float k = Mathf.Repeat(t * 0.8f, 1f);
            ui.tutArrow.color = GameData.Alpha(GameData.Paper, 0.5f + 0.5f * Mathf.Sin(t * 5f));
            ui.tutFlick.Set(new Vector2(245f, -(526f - Ease.Out(k) * 70f)), 0f, 1.1f, k > 0.8f ? 1f - (k - 0.8f) * 5f : 1f);
            float a = Mathf.Sin(t * 1.6f) * 0.16f;
            for (int i = 0; i < 3; i++) { float m = i * 60f + 34f; ui.tutStack[i].Set(new Vector2(245f + Mathf.Sin(a) * m * 1.4f, -(1132f - m)), a, 0.9f); }
        }
    }
}
