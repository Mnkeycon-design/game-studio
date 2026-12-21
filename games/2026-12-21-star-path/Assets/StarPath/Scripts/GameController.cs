// Star Path - the game loop: title, voyage, chains, islands, charm picks, game over and the logbook.
// Rules live in Rules.cs (RunState); this class turns them into screens, animation and sound.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StarPath
{
    public class GameController : MonoBehaviour
    {
        public GameAssets assets;
        public UIRefs ui;
        public Juice juice;
        public AudioManager audioManager;

        [Header("Tuning")]
        [Tooltip("Seconds without input before a suggested chain is shown.")]
        public float hintDelay = 6f;
        [Tooltip("Seconds between each linked star popping when a chain is played.")]
        public float popStep = 0.07f;

        public RunState Run { get; private set; }
        /// <summary>True while the player may draw a chain.</summary>
        public bool CanDraw => Run != null && state == State.Play && !busy && !Showing(ui.tutorial) && !Showing(ui.tooltip);

        enum State { Title, Play, Arrive, Pick, Over, Logbook }
        State state = State.Title;
        bool busy;
        float dispMiles, idle, bannerTime = 99f;
        CanvasGroup rootGroup;
        List<CharmId> offers = new List<CharmId>();
        StarBoard Board => ui.board;

        // ------------------------------------------------------------------ setup
        void Awake()
        {
            Application.targetFrameRate = 60;
            if (assets == null) assets = Resources.Load<GameAssets>("StarPathAssets");
            if (ui == null || ui.root == null) BuildRuntimeScene();
            if (juice == null) juice = gameObject.AddComponent<Juice>();
            if (juice.assets == null) juice.assets = assets;
            if (juice.fxLayer == null) juice.fxLayer = ui.fxLayer;
            if (juice.shakeTarget == null) juice.shakeTarget = ui.root;
            if (audioManager == null) audioManager = FindAnyObjectByType<AudioManager>();
            rootGroup = ui.root.GetComponent<CanvasGroup>();
            if (rootGroup == null) rootGroup = ui.root.gameObject.AddComponent<CanvasGroup>();
            Board.controller = this;
        }

        /// <summary>Safety net: if the scene was not built by the editor setup, build the UI now.</summary>
        void BuildRuntimeScene()
        {
            var canvasGO = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGO.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            if (FindAnyObjectByType<EventSystem>() == null) new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            ui = UIBuilder.Build(canvas, assets);
        }

        void Start()
        {
            WireButtons();
            ShowTitle();
        }

        void WireButtons()
        {
            ui.muteBtn.onClick.AddListener(() => { Click(); audioManager?.ToggleMute(); RefreshMute(); });
            ui.skyBtn.onClick.AddListener(UseFreshSky);
            ui.playBtn.onClick.AddListener(() => { Click(); StartRun(); });
            ui.bookBtn.onClick.AddListener(() => { Click(); ShowLogbook(); });
            ui.bookClose.onClick.AddListener(() => { Click(); ShowTitle(); });
            ui.tutBtn.onClick.AddListener(() => { Click(); SaveData.TutorialSeen = true; SaveData.Save(); Show(ui.tutorial, false); });
            ui.tipClose.onClick.AddListener(() => Show(ui.tooltip, false));
            ui.arriveBtn.onClick.AddListener(() => { Click(); ShowPick(); });
            ui.skipBtn.onClick.AddListener(() => { Click(); PickCharm(null); });
            ui.retryBtn.onClick.AddListener(() => { Click(); StartRun(); });
            ui.menuBtn.onClick.AddListener(() => { Click(); ShowTitle(); });
            for (int k = 0; k < ui.offers.Length; k++)
            {
                var card = ui.offers[k];
                card.takeBtn.onClick.AddListener(() => PickCharm(card.charm));
            }
            for (int k = 0; k < ui.slots.Length; k++)
            {
                var slot = ui.slots[k];
                slot.button.onClick.AddListener(() => { if (slot.charm.HasValue && !Board.Dragging) ShowTooltip(slot.charm.Value); });
            }
        }

        // ------------------------------------------------------------------ screens
        static bool Showing(CanvasGroup g) => g != null && g.alpha > 0.01f && g.blocksRaycasts;

        void Show(CanvasGroup g, bool on)
        {
            if (g == null) return;
            g.blocksRaycasts = on;
            g.interactable = on;
            StartCoroutine(Fade(g, on ? 1f : 0f, 0.22f));
            if (on) g.transform.SetAsLastSibling();
            if (ui.fxLayer) ui.fxLayer.SetAsLastSibling();
        }

        IEnumerator Fade(CanvasGroup g, float to, float dur)
        {
            float from = g.alpha;
            yield return Ease.Tween(dur, k => g.alpha = Mathf.Lerp(from, to, k));
        }

        void HideAllOverlays()
        {
            foreach (var g in new[] { ui.title, ui.arrive, ui.pick, ui.over, ui.book, ui.tutorial, ui.tooltip })
                if (g != null && (g.alpha > 0f || g.blocksRaycasts)) Show(g, false);
        }

        void ShowTitle()
        {
            state = State.Title;
            HideAllOverlays();
            rootGroup.alpha = 0f;
            ui.bestText.text = "Best score  " + SaveData.BestScore;
            ui.logText.text = "Islands in your logbook  " + SaveData.IslandsFound() + " / 8";
            Show(ui.title, true);
            RefreshMute();
        }

        void ShowLogbook()
        {
            state = State.Logbook;
            Show(ui.title, false);
            for (int i = 0; i < 8; i++)
            {
                int n = SaveData.IslandCount(i);
                ui.bookIcons[i].color = n > 0 ? Color.white : new Color(0, 0, 0, 0.5f);   // silhouette until found
                ui.bookNames[i].text = n > 0 ? GameData.Islands[i].name : "???";
                ui.bookNames[i].color = n > 0 ? GameData.Cream : GameData.Muted;
                ui.bookCounts[i].text = n > 0 ? "reached " + n + "x" : "not yet";
            }
            ui.bookFooter.text = SaveData.IslandsFound() + " of 8 found. Voyages: " + SaveData.RunsPlayed;
            Show(ui.book, true);
        }

        void ShowTooltip(CharmId id)
        {
            var info = GameData.Charms[(int)id];
            ui.tipIcon.sprite = assets.Charm(id);
            ui.tipName.text = info.name;
            ui.tipDesc.text = info.desc;
            Show(ui.tooltip, true);
        }

        void RefreshMute()
        {
            bool m = SaveData.Muted;
            ui.muteLabel.text = m ? "OFF" : "ON";
            ((Image)ui.muteBtn.targetGraphic).color = m ? GameData.Slate : GameData.Teal;
        }

        // ------------------------------------------------------------------ voyage
        void StartRun()
        {
            StopAllCoroutines();
            HideAllOverlays();
            Run = new RunState(System.Environment.TickCount);
            SaveData.RunsPlayed++;
            SaveData.Save();
            state = State.Play;
            busy = false;
            rootGroup.alpha = 1f;
            dispMiles = 0f;
            Board.Cancel();
            ShowBoard(true);
            ShowLabel("Drag through 3+ touching stars", 0, 0, 0, 1);
            ShowBanner();
            RefreshHud();
            if (!SaveData.TutorialSeen) Show(ui.tutorial, true);
        }

        void ShowBoard(bool animate)
        {
            for (int i = 0; i < GameData.Cells; i++)
            {
                int c = i % GameData.Cols, r = i / GameData.Cols;
                ui.stars[i].Set(Run.board[i], Run.clouds[i], animate, (c + r) * 0.035f);
                ui.stars[i].SetCloud(Run.clouds[i], true);
                ui.stars[i].SetSelected(false);
            }
        }

        void ShowBanner()
        {
            ui.bannerTitle.text = "Island " + (Run.island + 1) + " of 8";
            ui.bannerSub.text = Run.Island.name;
            bannerTime = 0f;
        }

        void RefreshHud()
        {
            ui.islandNum.text = "ISLAND " + (Run.island + 1) + " OF 8";
            ui.islandName.text = Run.Island.name;
            ui.scoreText.text = Run.score.ToString();
            int total = Run.nightsLeft + Run.nightsUsed;
            for (int n = 0; n < ui.moons.Length; n++)
            {
                ui.moons[n].enabled = n < total;
                ui.moons[n].color = new Color(1, 1, 1, n < Run.nightsUsed ? 0.25f : 1f);
            }
            ui.nightsText.text = Run.nightsLeft + (Run.nightsLeft == 1 ? " night left" : " nights left");
            ui.nightsText.color = Run.nightsLeft <= 1 ? GameData.Coral : GameData.Soft;
            ui.nightsText.rectTransform.anchoredPosition = new Vector2(52 + total * 64, -146);
            ui.toIsland.sprite = assets.Island(Run.island);
            ui.fromIsland.enabled = Run.island > 0;
            if (Run.island > 0) ui.fromIsland.sprite = assets.Island(Run.island - 1);
            for (int k = 0; k < ui.slots.Length; k++) ui.slots[k].Set(assets, k < Run.charms.Count ? Run.charms[k] : (CharmId?)null);
            ui.skyCount.text = Run.freshSkies + " left";
            ui.skyBtn.interactable = Run.freshSkies > 0 && !busy;
        }

        void ShowLabel(string label, int points, int mult, int miles, int xmult)
        {
            ui.chainLabel.text = label;
            ui.pointsText.text = points.ToString();
            ui.multText.text = mult.ToString();
            ui.milesResult.text = miles.ToString();
            ui.xmultBadge.gameObject.SetActive(xmult > 1);
            ui.xmultText.text = "x" + xmult;
        }

        // ------------------------------------------------------------------ chain input (called by StarBoard)
        public void OnChainChanged(bool added)
        {
            idle = 0f;
            Board.hint = null;
            var chain = Board.chain;
            for (int i = 0; i < GameData.Cells; i++) ui.stars[i].SetSelected(chain.Contains(i));
            if (added)
            {
                audioManager?.PlayPitched(assets.link, GameData.LinkPitch(chain.Count - 1), 0.7f);
                if (chain.Count > 1) AudioManager.Haptic(false);
            }
            else audioManager?.Play(assets.unlink, 0.5f);
            var sc = Run.Score(chain);
            ShowLabel(sc.label, sc.points, sc.mult, sc.miles, sc.xmult);
            ui.chainLabel.color = sc.valid ? GameData.Gold : GameData.Soft;
        }

        public void OnChainReleased()
        {
            var chain = new List<int>(Board.chain);
            Board.chain.Clear();
            for (int i = 0; i < GameData.Cells; i++) ui.stars[i].SetSelected(false);
            if (chain.Count >= GameData.MinChain) StartCoroutine(PlayChain(chain));
            else
            {
                if (chain.Count > 0) { audioManager?.Play(assets.invalid, 0.7f); juice.ScreenShake(0.35f, 0.2f); }
                ShowLabel("Link at least 3 stars", 0, 0, 0, 1);
                ui.chainLabel.color = GameData.Soft;
            }
        }

        // ------------------------------------------------------------------ playing a chain
        IEnumerator PlayChain(List<int> chain)
        {
            busy = true;
            ui.skyBtn.interactable = false;
            var colours = new Color[chain.Count];
            var positions = new Vector3[chain.Count];
            int firstColour = Run.board[chain[0]].colour;
            for (int k = 0; k < chain.Count; k++)
            {
                colours[k] = GameData.StarColours[Run.board[chain[k]].colour];
                positions[k] = ui.stars[chain[k]].transform.position;
            }
            float targetBefore = Run.Island.target;
            var res = Run.Play(chain);
            var sc = res.score;
            ShowLabel(sc.label, 0, sc.mult, 0, sc.xmult);

            // 1) each linked star pops; the points count up
            for (int k = 0; k < chain.Count; k++)
            {
                ui.stars[chain[k]].Hide();
                juice.Burst(positions[k], 10, colours[k], true);
                audioManager?.PlayPitched(assets.tick, GameData.LinkPitch(k), 0.6f);
                ui.pointsText.text = Mathf.RoundToInt(sc.points * (k + 1f) / chain.Count).ToString();
                juice.Pop(ui.pointsText.transform.parent, 1.12f);
                yield return Ease.Wait(popStep);
            }
            yield return Ease.Wait(0.1f);

            // 2) charms that helped wiggle, the miles land
            foreach (var id in sc.notes)
            {
                int slot = Run.charms.IndexOf(id);
                if (slot >= 0) ui.slots[slot].Wiggle();
            }
            juice.Pop(ui.multText.transform.parent, 1.25f);
            if (sc.pure)
            {
                audioManager?.Play(assets.pure);
                juice.Flash(GameData.StarColours[firstColour]);
                juice.ScreenShake(0.8f, 0.3f);
                AudioManager.Haptic(true);
            }
            else audioManager?.Play(assets.score);
            ui.milesResult.text = sc.miles.ToString();
            juice.Pop(ui.milesResult.transform, 1.3f);
            juice.FloatText("+" + sc.miles + " miles", ui.milesResult.transform.position,
                sc.pure ? GameData.Gold : GameData.Cream, sc.miles >= 1000 ? 84 : 66);
            yield return Ease.Wait(0.25f);

            // 3) the starlight flies to the canoe, and it sails
            juice.FlyLights(positions, colours, ui.canoe.position, null);
            yield return Ease.Wait(0.5f);
            audioManager?.Play(assets.sail, 0.6f);
            float from = dispMiles, to = res.reached ? targetBefore : Run.miles;
            StartCoroutine(Ease.Tween(0.7f, k => dispMiles = Mathf.Lerp(from, to, k), Ease.InOutCubic));
            for (int i = 0; i < GameData.Cells; i++) ui.stars[i].SetCloud(Run.clouds[i], false);
            for (int k = 0; k < chain.Count; k++) ui.stars[chain[k]].Set(Run.board[chain[k]], Run.clouds[chain[k]], true, k * 0.04f);
            if (!res.reached) RefreshHud();
            else ui.scoreText.text = Run.score.ToString();
            yield return Ease.Wait(0.85f);

            if (res.reached) yield return ReachIsland(res);
            else if (res.lost) EndRun(false);
            else
            {
                busy = false;
                RefreshHud();
                ShowLabel(Run.nightsLeft == 1 ? "Last night! Make it count" : "Pick your next stars", 0, 0, 0, 1);
                ui.chainLabel.color = Run.nightsLeft == 1 ? GameData.Coral : GameData.Gold;
            }
        }

        IEnumerator ReachIsland(PlayResult res)
        {
            int island = Run.island;
            bool first = SaveData.RecordIsland(island);
            SaveData.Save();
            audioManager?.Play(assets.island);
            AudioManager.Haptic(true);
            juice.Burst(ui.toIsland.transform.position, 40, GameData.Gold, true, 700f);
            yield return Ease.Wait(0.6f);
            if (Run.won) { EndRun(true); yield break; }
            state = State.Arrive;
            ui.arriveIcon.sprite = assets.Island(island);
            ui.arriveName.text = GameData.Islands[island].name;
            ui.arriveNew.gameObject.SetActive(first);
            ui.arriveBonus.text = Run.nightsLeft > 0
                ? Run.nightsLeft + (Run.nightsLeft == 1 ? " night" : " nights") + " to spare: +" + res.bonus + " score"
                : "Made it on the last night!";
            ui.arriveScore.text = "Score " + Run.score;
            Show(ui.arrive, true);
            juice.Pop(ui.arriveIcon.transform, 1.15f, 0.4f);
            busy = false;
        }

        void ShowPick()
        {
            state = State.Pick;
            Show(ui.arrive, false);
            offers = Run.Offers();
            for (int k = 0; k < ui.offers.Length; k++)
            {
                if (k < offers.Count) ui.offers[k].Set(assets, offers[k]);
                else ui.offers[k].gameObject.SetActive(false);
            }
            ui.pickInfo.text = Run.charms.Count >= GameData.MaxCharms
                ? "Your bag holds 5. A new charm replaces your oldest: " + GameData.Charms[(int)Run.charms[0]].name + "."
                : "Charms change how your chains score. You can hold 5.";
            Show(ui.pick, true);
        }

        void PickCharm(CharmId? id)
        {
            if (state != State.Pick) return;
            if (id.HasValue) audioManager?.Play(assets.charm); else Click();
            Run.PickCharm(id);
            Show(ui.pick, false);
            state = State.Play;
            dispMiles = 0f;
            ShowBoard(true);
            ShowBanner();
            RefreshHud();
            ShowLabel("Steer for " + Run.Island.name, 0, 0, 0, 1);
            ui.chainLabel.color = GameData.Gold;
        }

        void UseFreshSky()
        {
            if (busy || Run == null || !Run.FreshSky()) return;
            audioManager?.Play(assets.sky);
            Board.Cancel();
            Board.hint = null;
            ShowBoard(true);
            RefreshHud();
            ShowLabel("A fresh sky rises", 0, 0, 0, 1);
        }

        void EndRun(bool won)
        {
            busy = false;
            state = State.Over;
            int best = SaveData.BestScore;
            bool newBest = Run.score > best;
            if (newBest) SaveData.BestScore = Run.score;
            SaveData.BestIsland = Mathf.Max(SaveData.BestIsland, won ? 8 : Run.island);
            SaveData.Save();
            ui.overTitle.text = won ? "HOME AT DAWN!" : "LOST AT SEA";
            ui.overTitle.color = won ? GameData.Gold : GameData.Coral;
            ui.overIcon.sprite = won ? assets.Island(7) : assets.canoe;
            ui.overIcon.rectTransform.localRotation = Quaternion.Euler(0, 0, won ? 0f : -14f);
            ui.overBody.text = won ? "You read every star and reached Dawn Harbour." : "The nights ran out before " + Run.Island.name + ".";
            ui.overIslands.text = "Islands reached  " + (won ? 8 : Run.island) + " / 8";
            ui.overScore.text = "Score  " + Run.score;
            ui.overBestChain.text = "Best chain  " + Run.bestChain + " miles";
            ui.overBest.text = "Best score  " + Mathf.Max(best, Run.score);
            ui.newBest.gameObject.SetActive(newBest);
            audioManager?.Play(won ? assets.win : assets.lost);
            if (won)
            {
                juice.Flash(GameData.Gold);
                for (int k = 0; k < 5; k++)
                    juice.Burst(ui.root.position + new Vector3(Random.Range(-300f, 300f), Random.Range(-300f, 300f), 0) * ui.canvas.transform.lossyScale.x, 30, GameData.StarColours[k % 4], true, 800f);
            }
            Show(ui.over, true);
        }

        void Click() => audioManager?.Play(assets.click, 0.8f);

        // ------------------------------------------------------------------ per frame
        void Update()
        {
            float t = Time.unscaledTime, dt = Time.unscaledDeltaTime;
            if (Run != null && state != State.Title && state != State.Logbook)
            {
                float target = Run.Island.target;
                float p = Mathf.Clamp01(dispMiles / target);
                float bob = Mathf.Sin(t * 2.2f) * 6f;
                ui.canoe.anchoredPosition = new Vector2(150 + p * 660, -140 + bob);
                ui.canoe.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 1.7f) * 2.3f);
                ui.toIsland.rectTransform.anchoredPosition = new Vector2(920, -145 + Mathf.Sin(t * 1.3f) * 2f);
                ui.milesText.text = Mathf.FloorToInt(dispMiles) + " / " + Run.Island.target + " miles";
            }
            // island banner: fades in, holds, fades out (and nearly vanishes while drawing)
            bannerTime += dt;
            float a = bannerTime < 0.3f ? bannerTime / 0.3f : (bannerTime > 1.6f ? Mathf.Max(0f, 1f - (bannerTime - 1.6f) / 0.4f) : 1f);
            ui.banner.alpha = state == State.Play ? (Board.Dragging ? a * 0.15f : a) : 0f;

            if (state == State.Title)
            {
                ui.logo.anchoredPosition = new Vector2(540, -380 + Mathf.Sin(t * 1.5f) * 8f);
                ui.titleCanoe.anchoredPosition = new Vector2(540, -1080 + Mathf.Sin(t * 2f) * 10f);
                ui.titleCanoe.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 1.5f) * 3f);
                for (int i = 0; i < ui.titleStars.Length; i++)
                {
                    float s = 130 + 8 * Mathf.Sin(t * 3 + i);
                    ui.titleStars[i].rectTransform.sizeDelta = new Vector2(s, s);
                }
            }

            // idle hint: after a few quiet seconds, show a good chain as a soft path
            if (CanDraw && !Board.Dragging)
            {
                idle += dt;
                if (idle > hintDelay && Board.hint == null) Board.hint = Run.BestChain(40);
            }
            else idle = 0f;
        }
    }
}
