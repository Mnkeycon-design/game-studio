// Echo Supper - the game loop: title, aiming, the call played back, nights, the two-card draft and the end screen.
// Rules live in Rules.cs (RunState). This class turns their results into animation and sound.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace EchoSupper
{
    public class GameController : MonoBehaviour
    {
        public GameAssets assets;
        public UIRefs ui;
        public Juice juice;
        public AudioManager audioManager;

        [Header("Tuning")]
        [Tooltip("Seconds the game holds its breath on every catch.")]
        public float hitStop = 0.035f;

        enum State { Title, Play, Draft, Over }
        State state = State.Title;

        public RunState Run { get; private set; }
        public bool Busy { get; private set; }
        /// <summary>True while the player may aim.</summary>
        public bool CanAim => state == State.Play && Run != null && !Run.over && !Busy && !Showing(ui.tutorial) && !Showing(ui.pause) && !Showing(ui.tip);
        public string ScreenName => state.ToString();

        int batSel, chosen = -1;
        int[] offer;
        float shownFood, shownScore, bannerTime = 99f, tallyTime = 99f, meterPop, stop, titleTime;
        readonly List<int> joined = new List<int>();             // bats unlocked during this run
        readonly Dictionary<CanvasGroup, Coroutine> fades = new Dictionary<CanvasGroup, Coroutine>();

        struct Cue { public float time; public Action act; }

        // ------------------------------------------------------------------ setup
        void Awake()
        {
            Application.targetFrameRate = 60;
            if (assets == null) assets = Resources.Load<GameAssets>("EchoSupperAssets");
            if (ui == null || ui.root == null) BuildRuntimeScene();
            if (juice == null) juice = gameObject.AddComponent<Juice>();
            WireJuice(juice, ui, assets);
            if (audioManager == null) audioManager = FindAnyObjectByType<AudioManager>();
            ui.cave.controller = this;
        }

        public static void WireJuice(Juice j, UIRefs ui, GameAssets a)
        {
            j.assets = a;
            j.fxLayer = ui.fxLayer;
            j.ringLayer = ui.ringLayer;
            j.shakeTarget = ui.root;
            j.flash = ui.flash;
            j.cave = ui.background;
        }

        /// <summary>Safety net: if the scene was not built by the editor setup, build the UI now.</summary>
        void BuildRuntimeScene()
        {
            var go = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(UIBuilder.FrameW, UIBuilder.FrameH);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            if (FindAnyObjectByType<EventSystem>() == null) new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            ui = UIBuilder.Build(canvas, assets);
        }

        void Start()
        {
            batSel = Mathf.Clamp(SaveData.Bat, 0, GameData.Bats.Length - 1);
            if (!SaveData.Unlocked(batSel)) batSel = 0;
            ui.pauseBtn.onClick.AddListener(() => { if (state == State.Play && !Busy) { Click(); Show(ui.pause, true); } });
            ui.pauseContinue.onClick.AddListener(() => { Click(); Show(ui.pause, false); });
            ui.pauseRestart.onClick.AddListener(() => { Click(); StartRun(); });
            ui.pauseMenu.onClick.AddListener(() => { Click(); ShowTitle(); });
            ui.muteBtn.onClick.AddListener(ToggleMute);
            ui.titleMuteBtn.onClick.AddListener(ToggleMute);
            ui.playBtn.onClick.AddListener(() => { if (SaveData.Unlocked(batSel)) { Click(); StartRun(); } else Sfx(assets.tail, 0.5f); });
            ui.howBtn.onClick.AddListener(() => { Click(); Show(ui.tutorial, true); });
            ui.prevBtn.onClick.AddListener(() => ChooseBat(-1));
            ui.nextBtn.onClick.AddListener(() => ChooseBat(1));
            ui.tutBtn.onClick.AddListener(() => { Click(); SaveData.TutorialSeen = true; SaveData.Save(); Show(ui.tutorial, false); });
            ui.tipClose.onClick.AddListener(() => Show(ui.tip, false));
            ui.takeBtn.onClick.AddListener(TakeCard);
            ui.overMain.onClick.AddListener(() => { Click(); StartRun(); });
            ui.overMenu.onClick.AddListener(() => { Click(); ShowTitle(); });
            for (int k = 0; k < 2; k++) { int n = k; ui.cards[k].button.onClick.AddListener(() => ChooseCard(n)); }
            for (int i = 0; i < 6; i++)
            {
                int n = i;
                ui.mineSlots[i].onClick.AddListener(() => ShowTip(n, false));
                ui.theirSlots[i].onClick.AddListener(() => ShowTip(n, true));
            }
            RefreshMute();
            ShowTitle();
        }

        // ------------------------------------------------------------------ small helpers
        void Sfx(AudioClip clip, float volume = 1f, float pitch = 1f) { if (audioManager != null) audioManager.Play(clip, volume, pitch); }
        void Click() => Sfx(assets.click, 0.8f);
        static string N(float v) => Mathf.RoundToInt(v).ToString("N0", CultureInfo.InvariantCulture);
        static bool Showing(CanvasGroup g) => g != null && g.blocksRaycasts;

        public void SetHelper(string text, Color color) { ui.helper.text = text; ui.helper.color = color; }

        void Show(CanvasGroup g, bool on)
        {
            if (g == null || (g.blocksRaycasts == on && Mathf.Approximately(g.alpha, on ? 1f : 0f))) return;
            g.blocksRaycasts = on;
            g.interactable = on;
            if (on) g.transform.SetAsLastSibling();
            if (fades.TryGetValue(g, out var running) && running != null) StopCoroutine(running);
            float from = g.alpha, to = on ? 1f : 0f;
            fades[g] = StartCoroutine(Ease.Tween(0.2f, k => g.alpha = Mathf.Lerp(from, to, k)));
        }
        void ShowOnly(CanvasGroup g)
        {
            foreach (var o in new[] { ui.title, ui.draft, ui.over, ui.pause, ui.tip, ui.tutorial }) Show(o, o == g);
        }

        void ToggleMute() { if (audioManager != null) audioManager.ToggleMute(); RefreshMute(); Click(); }
        void RefreshMute() { ui.muteIcon.sprite = ui.titleMuteIcon.sprite = SaveData.Muted ? assets.soundOff : assets.soundOn; }

        // ------------------------------------------------------------------ title
        void ShowTitle()
        {
            StopRun();
            Run = null;
            state = State.Title;
            ui.chrome.alpha = 0f;
            ui.chrome.blocksRaycasts = false;
            int[] types = { 1, 2, 0 };
            for (int i = 0; i < 3; i++) { ui.titleMoths[i].id = i + 1; ui.titleMoths[i].Look((MothType)types[i], false, false); ui.titleMoths[i].size = 1.25f; }
            ui.bestText.text = SaveData.BestScore > 0 ? "Best score " + N(SaveData.BestScore) : "";
            RefreshBat();
            ShowOnly(ui.title);
        }
        void ChooseBat(int step)
        {
            batSel = (batSel + step + GameData.Bats.Length) % GameData.Bats.Length;
            Sfx(assets.tick, 0.9f);
            RefreshBat();
            juice.Pop(ui.titleBat, 1.06f, 0.2f);
        }
        void RefreshBat()
        {
            var b = GameData.Bats[batSel];
            bool ok = SaveData.Unlocked(batSel);
            ui.batName.text = ok ? b.name : "???";
            ui.batDesc.text = ok ? b.kind + ": " + b.desc : b.how + " to meet this bat";
            ui.playLabel.text = ok ? "Play" : "Locked";
            ui.playBtn.targetGraphic.color = ok ? GameData.Apricot : GameData.Soft;
            ui.titleLock.enabled = !ok;
            ui.titleBatImg.color = ok ? Color.white : GameData.Wine;
            ui.titleBatImg.sprite = assets.Bat(batSel, Mood.Idle);
        }

        // ------------------------------------------------------------------ a run
        void StopRun()
        {
            StopAllCoroutines();
            fades.Clear();
            Busy = false;
            stop = 0f;
            bannerTime = tallyTime = 99f;
            ui.cave.CancelPress();
            ui.cave.ClearCall();
            ui.cave.ClearMoths();
        }

        public void StartRun() => StartRun((uint)Environment.TickCount * 2654435761u);
        public void StartRun(uint seed)
        {
            StopRun();
            joined.Clear();
            Run = new RunState(seed, batSel);
            SaveData.Bat = batSel;
            SaveData.Runs++;
            shownScore = 0f;
            ui.cave.bat.Show(batSel);
            ui.headIcon.sprite = ui.mineHead.sprite = assets.heads[batSel];
            ui.mineName.text = GameData.Bats[batSel].name;
            for (int k = 0; k < 2; k++) ui.cards[k].batHead.sprite = assets.heads[batSel];
            ui.chrome.alpha = 1f;
            ui.chrome.blocksRaycasts = true;
            BeginNight();
            if (!SaveData.TutorialSeen) Show(ui.tutorial, true);
        }

        void BeginNight()
        {
            state = State.Play;
            Busy = false;
            shownFood = Run.food;
            if (SaveData.Reach < Run.night) RaiseReach(Run.night);
            ui.cave.ShowNight(Run);
            for (int i = 0; i < ui.cave.Live.Count; i++) StartCoroutine(PopIn(ui.cave.Live[i], i * 0.03f));
            ShowBanner("Night " + Run.night, "Eat " + Run.goal + " in " + Run.calls + " calls");
            SetHelper("Drag to aim, let go to call", GameData.Cream);
            ShowOnly(null);
            RefreshHud();
        }

        void RaiseReach(int night)
        {
            var had = new bool[GameData.Bats.Length];
            for (int i = 0; i < had.Length; i++) had[i] = SaveData.Unlocked(i);
            SaveData.Reach = night;
            for (int i = 0; i < had.Length; i++) if (!had[i] && SaveData.Unlocked(i)) joined.Add(i);
            SaveData.Save();
        }

        IEnumerator PopIn(MothView m, float delay)
        {
            m.size = 0f;
            yield return Ease.Wait(delay);
            yield return Ease.Tween(0.4f, k => m.size = k, Ease.OutBack);
        }

        void ShowBanner(string title, string sub) { ui.bannerTitle.text = title; ui.bannerSub.text = sub; bannerTime = 0f; }

        void RefreshHud()
        {
            ui.nightText.text = "Night " + Run.night;
            ui.bouncesText.text = Run.MaxBounces + " bounces";
            int all = Run.calls + Run.callsMade;
            for (int i = 0; i < ui.callPips.Length; i++)
            {
                ui.callPips[i].gameObject.SetActive(i < all);
                ui.callPips[i].color = i < Run.calls ? GameData.Mint : GameData.Alpha(GameData.Plum, 0.55f);
                ui.callPips[i].transform.localScale = Vector3.one;
            }
            Slots(Run.mine, ui.mineSlots, ui.mineIcons, ui.mineRings);
            Slots(Run.theirs, ui.theirSlots, ui.theirIcons, ui.theirRings);
        }
        void Slots(List<int> list, Button[] slots, Image[] icons, Image[] rings)
        {
            for (int i = 0; i < slots.Length; i++)
            {
                bool on = i < list.Count;
                slots[i].interactable = on;
                slots[i].targetGraphic.color = on ? GameData.Slot : GameData.SlotEmpty;
                slots[i].transform.localScale = Vector3.one * (on ? 1f : 0.37f);
                icons[i].enabled = rings[i].enabled = on;
                if (on) icons[i].sprite = assets.traits[list[i]];
            }
        }

        void ShowTip(int slot, bool moths)
        {
            var list = moths ? Run.theirs : Run.mine;
            if (state != State.Play || slot >= list.Count) return;
            Click();
            var t = GameData.Traits[list[slot]];
            ui.tipIcon.sprite = assets.traits[list[slot]];
            ui.tipRing.color = moths ? GameData.Clay : GameData.Mint;
            ui.tipName.text = t.name;
            ui.tipDesc.text = moths ? t.moth : t.bat;
            Show(ui.tip, true);
        }

        // ------------------------------------------------------------------ the call
        public void OnAimStart() { bannerTime = 99f; }
        public void OnAimCancelled() { SetHelper("Drag to aim, let go to call", GameData.Cream); }

        public void SendCall(double dx, double dy)
        {
            if (!CanAim) return;
            Busy = true;
            SetHelper("", GameData.Cream);
            var types = new Dictionary<int, MothType>();
            foreach (var m in Run.moths) types[m.id] = m.type;
            StartCoroutine(CallRoutine(Run.Call(dx, dy), types));
        }

        IEnumerator CallRoutine(CallResult res, Dictionary<int, MothType> types)
        {
            var cave = ui.cave;
            RefreshHud();
            juice.Pop(ui.callPips[Run.calls].transform, 1.7f, 0.3f);
            Sfx(assets.call, 0.8f);
            cave.bat.SetMood(Mood.Call, 0.5f);
            cave.bat.Pop();
            juice.Ring(GameData.Mouth, GameData.Cream, 180, 0.45f);

            // every sound and catch gets its moment on the path, then the path is played
            var starts = new List<float>();
            var cues = new List<Cue>();
            float at = 0f;
            for (int i = 0; i < res.legs.Count; i++)
            {
                var l = res.legs[i];
                starts.Add(at);
                foreach (var h in res.hits) if (h.leg == i) { var hit = h; cues.Add(new Cue { time = at + (float)h.t / CaveView.CallSpeed, act = () => OnHit(hit, types[hit.id]) }); }
                at += (float)l.len / CaveView.CallSpeed;
                if (l.hit == Surface.End) continue;
                int n = i + 1, mult = res.legs[i + 1].mult;
                cues.Add(new Cue { time = at, act = () => OnBounce(l, n, mult) });
            }
            float end = at;
            int next = 0;
            for (float t = 0f; t < end; )
            {
                if (stop > 0f) stop -= Time.unscaledDeltaTime; else t += Time.unscaledDeltaTime;
                while (next < cues.Count && cues[next].time <= t) cues[next++].act();
                cave.DrawCall(res.legs, starts, t, 1f, t < end);
                yield return null;
            }
            while (next < cues.Count) cues[next++].act();
            StartCoroutine(FadeCall(res.legs, starts, end));
            yield return Ease.Wait(0.35f);

            // the tally: food, then any multiplier for the whole call
            if (res.total > 0)
            {
                yield return ShowTally(res);
                float f0 = shownFood, s0 = shownScore, f1 = Run.food, s1 = Run.score - res.bonus, last = 0f;
                meterPop = 1f;
                yield return Ease.Tween(0.5f, k =>
                {
                    shownFood = Mathf.Lerp(f0, f1, k);
                    shownScore = Mathf.Lerp(s0, s1, k);
                    if (k - last > 0.12f) { last = k; Sfx(assets.tick, 0.5f, 0.8f + 0.5f * k); }
                });
            }
            else
            {
                bool heard = false;
                foreach (var h in res.hits) heard |= h.kind == HitKind.Startle;
                juice.FloatText(heard ? "They heard you!" : "Missed", new Vector2(540, 900), GameData.Cream, 60);
                cave.bat.SetMood(Mood.Sad, 0.8f);
                yield return Ease.Wait(0.55f);
            }

            if (res.done) yield return NightDone(res);
            else if (Run.over) EndRun();
            else yield return ClimbUp(res);
        }

        IEnumerator FadeCall(List<Leg> legs, List<float> starts, float end)
        {
            yield return Ease.Tween(0.5f, k => ui.cave.DrawCall(legs, starts, end, 1f - k, false), Ease.Linear);
            ui.cave.ClearCall();
        }

        void OnBounce(Leg l, int n, int mult)
        {
            var p = new Vector2(GameData.PX(l.x1), GameData.PY(l.y1));
            bool rock = l.hit == Surface.Rock;
            Sfx(assets.echo[Mathf.Min(assets.echo.Length, n) - 1], 0.85f);
            if (rock) Sfx(assets.crystalPing, 0.5f);
            juice.Ripple(p, 0.5f + n * 0.1f);
            juice.Ring(p, rock ? GameData.Lilac : GameData.Mint, 300 + n * 60, 0.7f);
            juice.Ring(p, GameData.Cream, 160, 0.4f);
            juice.FloatText("x" + mult, new Vector2(Mathf.Clamp(p.x, 110, 970), Mathf.Clamp(p.y, 470, 1520)), GameData.Mint, 54 + Mathf.Min(6, mult) * 8);
            juice.Burst(p, 6, rock ? GameData.Lilac : GameData.Apricot, assets.particle, 260);
            juice.Shake(0.12f + n * 0.05f);
        }

        void OnHit(Hit h, MothType type)
        {
            var m = ui.cave.Find(h.id);
            if (m == null) return;
            if (h.kind == HitKind.Startle) { m.SetAlert(true); Sfx(assets.startle, 0.5f, Random.Range(0.95f, 1.07f)); return; }
            if (h.kind == HitKind.Tail)
            {
                m.DropTail();
                Sfx(assets.tail, 0.7f);
                juice.FloatText("tail!", m.pos + new Vector2(0, -50), GameData.Lilac, 40);
                juice.Burst(m.pos + new Vector2(0, 40), 6, GameData.Lilac);
                return;
            }
            bool gold = type == MothType.Gold;
            stop = hitStop;
            Sfx(assets.munch[Random.Range(0, assets.munch.Length)], 0.7f, Random.Range(0.95f, 1.1f));
            if (gold) Sfx(assets.gold, 0.7f);
            AudioManager.Haptic(gold);
            juice.Burst(m.pos, gold ? 16 : 9, gold ? GameData.Gold : type == MothType.Plump ? GameData.Apricot : GameData.Cream);
            if (gold) juice.Burst(m.pos, 5, Color.white, assets.sparkle, 260);
            juice.FloatText("+" + CaveView.Num(h.food), m.pos + new Vector2(0, -30), gold ? GameData.Gold : GameData.Cream, 46 + Mathf.Min(30, (int)h.food));
            StartCoroutine(FlyToMouth(m));
        }

        /// <summary>The caught moth is pulled back along the echo into the bat's mouth.</summary>
        IEnumerator FlyToMouth(MothView m)
        {
            m.id = -1;                                            // no longer part of the night
            m.SetAlert(false);
            Vector2 from = m.pos;
            float side = from.x < 540 ? 1f : -1f;
            yield return Ease.Tween(0.42f, k =>
            {
                float e = k * k;
                m.pos = Vector2.Lerp(from, GameData.Mouth, e) + new Vector2(side * Mathf.Sin(k * Mathf.PI) * 60f, 0);
                m.size = 1f - 0.75f * e;
                m.spin = side * k * 5f;
            }, Ease.Linear);
            ui.cave.Remove(m);
            ui.cave.bat.SetMood(Mood.Happy, 0.5f);
            ui.cave.bat.Pop(0.7f);
        }

        IEnumerator ShowTally(CallResult res)
        {
            bool times = res.times != 1;
            ui.tally.color = res.times < 1 ? GameData.Dim : res.total >= 60 ? GameData.Gold : GameData.Cream;
            ui.tally.fontSize = Mathf.Min(190, 110 + (int)(res.total * 0.7f));
            ui.tally.text = times ? CaveView.Num(res.food) + " x" + res.times.ToString("0.##", CultureInfo.InvariantCulture) : "+" + res.total;
            ui.tallySub.text = res.caught >= 3 ? res.caught + " in one call" : "";
            tallyTime = 0f;
            yield return Ease.Wait(0.35f);
            if (!times) yield break;
            Sfx(res.times > 1 ? assets.cardPick : assets.mothCard, 0.6f);
            ui.tally.text = "+" + res.total;
            juice.Pop(ui.tally.transform, 1.2f, 0.2f);
        }

        IEnumerator ClimbUp(CallResult res)
        {
            if (res.moves.Count > 0) Sfx(assets.climb, 0.6f);
            foreach (var mv in res.moves)
            {
                var m = ui.cave.Find(mv.id);
                if (m == null) continue;
                m.SetAlert(false);
                StartCoroutine(MoveMoth(m, m.pos, CaveView.CellPos(mv.c, mv.to), 0.36f, Random.Range(0f, 0.08f)));
            }
            foreach (var ex in res.escaped)
            {
                var m = ui.cave.Find(ex.id);
                if (m == null) continue;
                Sfx(assets.escape, 0.5f);
                m.SetAlert(false);
                juice.FloatText("got away", m.pos + new Vector2(0, -20), GameData.Dim, 34);
                StartCoroutine(Leave(m, new Vector2((540 - m.pos.x) * 0.5f, -230), true));
            }
            foreach (var a in res.added)
            {
                var m = ui.cave.Spawn(a);
                m.size = 0.3f;
                StartCoroutine(Ease.Tween(0.45f, k => m.size = 0.3f + 0.7f * k, Ease.OutBack));
                StartCoroutine(MoveMoth(m, m.pos + new Vector2(0, 170), m.pos, 0.45f, 0f));
            }
            yield return Ease.Wait(0.46f);
            Busy = false;
            SetHelper(Run.calls == 1 ? "Last call tonight" : "", GameData.Cream);
        }
        static IEnumerator MoveMoth(MothView m, Vector2 from, Vector2 to, float time, float delay)
        {
            m.pos = from;
            if (delay > 0f) yield return Ease.Wait(delay);
            yield return Ease.Tween(time, k => m.pos = Vector2.LerpUnclamped(from, to, k), Ease.OutBack);
        }
        IEnumerator Leave(MothView m, Vector2 by, bool shrink)
        {
            Vector2 from = m.pos;
            yield return Ease.Tween(0.7f, k => { m.pos = from + by * k; if (shrink) m.size = 1f - k; }, Ease.InOutCubic);
            ui.cave.Remove(m);
        }

        // ------------------------------------------------------------------ between nights
        IEnumerator NightDone(CallResult res)
        {
            Sfx(assets.full);
            if (audioManager != null) audioManager.Duck();
            AudioManager.Haptic(true);
            ui.cave.bat.SetMood(Mood.Happy, 3f);
            ui.cave.bat.Pop();
            juice.Flash();
            juice.Shake(0.3f);
            juice.Burst(GameData.Mouth, 26, GameData.Gold, assets.sparkle, 620);
            juice.Ring(GameData.Mouth, GameData.Gold, 900, 0.9f);
            juice.Ripple(GameData.Mouth, 1f);
            foreach (var m in new List<MothView>(ui.cave.Live)) if (m.id >= 0) StartCoroutine(Leave(m, new Vector2(m.pos.x < 540 ? -700 : 700, -200), false));
            int spare = Run.calls;
            ShowBanner(Run.won ? "Full moon!" : "Belly full!", res.bonus > 0 ? "+" + res.bonus + " for " + spare + (spare > 1 ? " spare calls" : " spare call") : "Just in time");
            float s0 = shownScore;
            if (res.bonus > 0) { yield return Ease.Wait(0.5f); yield return Ease.Tween(0.6f, k => shownScore = Mathf.Lerp(s0, Run.score, k)); yield return Ease.Wait(0.65f); }
            else yield return Ease.Wait(1.75f);
            if (Run.won) EndRun(); else ShowDraft();
        }

        void ShowDraft()
        {
            state = State.Draft;
            Busy = false;
            bannerTime = 99f;
            offer = Run.Offer();
            chosen = -1;
            ui.draftTitle.text = "Night " + Run.night + " done";
            for (int k = 0; k < 2; k++)
            {
                var t = GameData.Traits[offer[k]];
                ui.cards[k].icon.sprite = assets.traits[offer[k]];
                ui.cards[k].name.text = t.name;
                ui.cards[k].batText.text = t.bat;
                ui.cards[k].mothText.text = t.moth;
            }
            RefreshDraft();
            Sfx(assets.cardPick, 0.6f);
            ShowOnly(ui.draft);
        }
        void ChooseCard(int k)
        {
            if (state != State.Draft) return;
            chosen = k;
            Sfx(assets.echo[k], 0.6f);
            juice.Pop(ui.cards[k].button.transform, 1.02f, 0.15f);
            RefreshDraft();
        }
        /// <summary>Lights the two halves that will count: the bat side of your card and the moth side of the other.</summary>
        void RefreshDraft()
        {
            for (int k = 0; k < 2; k++)
            {
                bool mine = chosen == k, other = chosen >= 0 && !mine;
                var c = ui.cards[k];
                c.takeGlow.SetActive(mine);
                c.giveGlow.SetActive(other);
                c.batRow.alpha = other ? 0.28f : 1f;
                c.mothRow.alpha = mine ? 0.28f : 1f;
                c.batBack.color = mine ? GameData.RowLit : GameData.Row;
                c.mothBack.color = other ? GameData.RowLit : GameData.Row;
            }
            ui.takeBtn.gameObject.SetActive(chosen >= 0);
            ui.draftHint.gameObject.SetActive(chosen < 0);
            if (chosen >= 0) ui.takeLabel.text = "Take " + GameData.Traits[offer[chosen]].name;
            bool skinny = Run.They(Trait.Cheeks) || (chosen >= 0 && offer[1 - chosen] == (int)Trait.Cheeks);
            ui.draftGoal.text = "Next goal: " + RunState.GoalFor(Run.night + 1, Run.bat, skinny) + " food";
        }
        void TakeCard()
        {
            if (state != State.Draft || chosen < 0) return;
            Sfx(assets.cardPick);
            StartCoroutine(Later(0.12f, () => Sfx(assets.mothCard, 0.7f)));
            Run.Pick(chosen);
            BeginNight();
        }
        static IEnumerator Later(float seconds, Action act) { yield return Ease.Wait(seconds); act(); }

        // ------------------------------------------------------------------ the end
        void EndRun()
        {
            state = State.Over;
            Busy = false;
            bannerTime = 99f;
            if (Run.won && SaveData.Reach < 8) RaiseReach(8);
            int old = SaveData.BestScore;
            bool best = Run.score > old;
            if (best) SaveData.BestScore = Run.score;
            SaveData.Save();
            var bat = GameData.Bats[Run.bat];
            ui.overTitle.text = Run.won ? "Seven full bellies!" : "Still hungry";
            ui.overDisc.color = Run.won ? GameData.Apricot : GameData.Dim;
            ui.overBat.sprite = assets.Bat(Run.bat, Run.won ? Mood.Happy : Mood.Sad);
            ui.overDetail.text = Run.won ? "You fed " + bat.name + " all the way to full moon" : "Night " + Run.night + " needed " + Mathf.Max(1, Run.goal - Run.food) + " more food";
            ui.overBest.text = "Best " + N(Mathf.Max(old, Run.score));
            ui.overStats.text = Run.eaten + " moths eaten, best call " + Run.bestCall;
            ui.overMainLabel.text = Run.won ? "Play again" : "Try again";
            ui.newBest.gameObject.SetActive(best && old > 0);
            ui.joinPanel.SetActive(joined.Count > 0);
            if (joined.Count > 0)
            {
                int last = joined[joined.Count - 1];
                var names = new List<string>();
                foreach (int j in joined) names.Add(GameData.Bats[j].name);
                ui.joinBat.sprite = assets.Bat(last, Mood.Happy);
                ui.joinTitle.text = names.Count > 1 ? string.Join(", ", names.GetRange(0, names.Count - 1).ToArray()) + " and " + names[names.Count - 1] + " join you!" : names[0] + " joins you!";
                ui.joinDesc.text = names.Count > 1 ? "Pick a bat on the menu" : GameData.Bats[last].desc;
                StartCoroutine(Later(1.1f, () => Sfx(assets.unlock)));
            }
            Sfx(Run.won ? assets.win : assets.lose);
            if (audioManager != null) audioManager.Duck(1.8f);
            ShowOnly(ui.over);
            int total = Run.score;
            StartCoroutine(Ease.Tween(0.9f, k => ui.overScore.text = N(total * k)));
        }

        // ------------------------------------------------------------------ things that move every frame
        void Update()
        {
            float dt = Time.unscaledDeltaTime, t = Time.unscaledTime;
            Card(ui.banner, ref bannerTime, dt, 0.25f, 1.35f, 0.25f);
            Card(ui.tallyGroup, ref tallyTime, dt, 0.2f, 1.0f, 0.2f);
            if (Run != null)
            {
                ui.scoreText.text = N(shownScore);
                ui.foodText.text = Mathf.FloorToInt(shownFood + 0.01f) + " / " + Run.goal;
                float full = Mathf.Clamp01(shownFood / Mathf.Max(1, Run.goal));
                ui.meterFill.fillAmount = full;
                ui.cave.bat.fullness = full;
                meterPop = Mathf.Max(0f, meterPop - dt * 4f);
                ui.meter.localScale = new Vector3(1f, 1f + meterPop * 0.14f, 1f);
            }
            if (Showing(ui.title)) AnimateTitle(t, dt);
            if (Showing(ui.tutorial)) AnimateTutorial(t);
        }

        /// <summary>Pops a group in, holds it and shrinks it away.</summary>
        static void Card(CanvasGroup g, ref float time, float dt, float inTime, float hold, float outTime)
        {
            float k = time < inTime ? Ease.OutBack(time / inTime) : time > hold ? 1f - (time - hold) / outTime : 1f;
            bool on = time < hold + outTime && k > 0f;
            g.alpha = on ? 1f : 0f;
            if (on) g.transform.localScale = new Vector3(k, k, 1f);
            time += dt;
        }

        void AnimateTitle(float t, float dt)
        {
            titleTime += dt;
            ui.rays.localRotation = Quaternion.Euler(0, 0, -t * 3.5f);
            ui.titleBat.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 1.1f) * 2.9f);
            float c = titleTime % 5f;
            if (SaveData.Unlocked(batSel)) ui.titleBatImg.sprite = assets.Bat(batSel, c > 4.2f ? Mood.Call : c > 3.4f ? Mood.Happy : Mood.Idle);
            float[] xs = { 210, 890, 880 }, ys = { 1050, 700, 1090 };
            for (int i = 0; i < 3; i++) ui.titleMoths[i].pos = new Vector2(xs[i] + Mathf.Sin(t * 0.7f + i * 2f + 2f) * 30f, ys[i] + Mathf.Cos(t * 0.9f + i + 1f) * 24f);
        }

        static readonly Vector2[] Lesson = { new Vector2(540, 560), new Vector2(956, 720), new Vector2(420, 916), new Vector2(180, 828) };
        /// <summary>A small worked example: the direct piece startles, the echo catches.</summary>
        void AnimateTutorial(float t)
        {
            float cyc = t % 3.2f / 2.2f;
            ui.tutRibbon.Clear();
            for (int i = 0; i < 3; i++)
            {
                float k = Mathf.Clamp01(cyc * 3f - i);
                if (k <= 0f) continue;
                Vector2 b = Vector2.Lerp(Lesson[i], Lesson[i + 1], k);
                if (i == 0) ui.tutRibbon.Dashes(Lesson[0], b, 10f, 4f, 24f, 0f, GameData.Cream, GameData.Cream); else ui.tutRibbon.Line(Lesson[i], b, 12f, GameData.Mint);
            }
            var m = ui.tutMothA;
            if (m.id != 1) { m.id = 1; m.Look(MothType.Small, false, false); m.pos = new Vector2(752, 640); ui.tutMothB.id = 2; ui.tutMothB.Look(MothType.Plump, false, false); ui.tutMothB.pos = new Vector2(690, 816); }
            if (m.Alert != cyc > 0.17f) m.SetAlert(cyc > 0.17f);
            ui.tutMothB.gameObject.SetActive(cyc < 0.5f);
            ui.tutFood.enabled = cyc >= 0.5f;
            ui.tutBadges[0].gameObject.SetActive(cyc > 0.33f);
            ui.tutBadges[1].gameObject.SetActive(cyc > 0.67f);
        }
    }
}
