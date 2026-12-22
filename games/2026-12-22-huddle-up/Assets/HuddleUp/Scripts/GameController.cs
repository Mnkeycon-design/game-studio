// Huddle Up - the game loop: title, 12 gusts, perk picks, the end screen, hatching and the album.
// Rules live in Rules.cs (RunState); this class turns them into screens, animation and sound.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HuddleUp
{
    public class GameController : MonoBehaviour
    {
        public GameAssets assets;
        public UIRefs ui;
        public Juice juice;
        public AudioManager audioManager;

        [Header("Tuning")]
        [Tooltip("Seconds without input before a good move is suggested.")]
        public float hintDelay = 6f;
        [Tooltip("A gust that scores at least this much gets the big celebration.")]
        public int bigGust = 1000;

        enum State { Title, Play, Perk, Over, Hatch, Album }
        State state = State.Title;
        State albumBack = State.Title;

        public RunState Run { get; private set; }
        /// <summary>True while the player may choose a penguin.</summary>
        public bool CanPlay => Run != null && !Run.over && state == State.Play && !busy && !Showing(ui.tutorial) && !Showing(ui.tooltip);

        bool busy;
        float idle, bannerTime = 99f, shownScore;
        int scoreTarget;
        int hint = -1;
        TurnResult preview;
        List<PerkId> offers = new List<PerkId>();
        List<Hatched> hatched = new List<Hatched>();
        readonly List<bool> hatchedFirst = new List<bool>();
        CanvasGroup rootGroup;
        readonly Dictionary<CanvasGroup, Coroutine> fades = new Dictionary<CanvasGroup, Coroutine>();

        // ------------------------------------------------------------------ setup
        void Awake()
        {
            Application.targetFrameRate = 60;
            if (assets == null) assets = Resources.Load<GameAssets>("HuddleUpAssets");
            if (ui == null || ui.root == null) BuildRuntimeScene();
            if (juice == null) juice = gameObject.AddComponent<Juice>();
            juice.assets = assets;
            juice.fxLayer = ui.fxLayer;
            juice.shakeTarget = ui.root;
            if (audioManager == null) audioManager = FindAnyObjectByType<AudioManager>();
            rootGroup = ui.root.GetComponent<CanvasGroup>();
            if (rootGroup == null) rootGroup = ui.root.gameObject.AddComponent<CanvasGroup>();
            ui.board.controller = this;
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
            ui.muteBtn.onClick.AddListener(ToggleMute);
            ui.titleMuteBtn.onClick.AddListener(ToggleMute);
            ui.playBtn.onClick.AddListener(() => { Click(); StartRun(); });
            ui.albumBtn.onClick.AddListener(() => { Click(); ShowAlbum(State.Title); });
            ui.tutBtn.onClick.AddListener(() => { Click(); SaveData.TutorialSeen = true; SaveData.Save(); Show(ui.tutorial, false); });
            ui.tipClose.onClick.AddListener(() => Show(ui.tooltip, false));
            ui.overMain.onClick.AddListener(() => { Click(); if (Run.won && hatched.Count > 0) StartCoroutine(HatchRoutine()); else StartRun(); });
            ui.overMenu.onClick.AddListener(() => { Click(); ShowTitle(); });
            ui.hatchNext.onClick.AddListener(() => { Click(); StartRun(); });
            ui.hatchAlbumBtn.onClick.AddListener(() => { Click(); ShowAlbum(State.Hatch); });
            ui.albumClose.onClick.AddListener(() => { Click(); CloseAlbum(); });
            for (int k = 0; k < ui.cards.Length; k++) { int n = k; ui.cards[k].button.onClick.AddListener(() => TakePerk(n)); }
            for (int k = 0; k < ui.perkSlots.Length; k++) { int n = k; ui.perkSlots[k].onClick.AddListener(() => ShowTooltip(n)); }
            RefreshMute();
            ShowTitle();
        }

        // ------------------------------------------------------------------ screens
        static bool Showing(CanvasGroup g) => g != null && g.blocksRaycasts;

        void Show(CanvasGroup g, bool on)
        {
            if (g == null || (g.blocksRaycasts == on && Mathf.Approximately(g.alpha, on ? 1f : 0f))) return;
            g.blocksRaycasts = on;
            g.interactable = on;
            if (on) { g.transform.SetAsLastSibling(); ui.fxLayer.SetAsLastSibling(); }
            if (fades.TryGetValue(g, out var running) && running != null) StopCoroutine(running);
            float from = g.alpha, to = on ? 1f : 0f;
            fades[g] = StartCoroutine(Ease.Tween(0.2f, k => g.alpha = Mathf.Lerp(from, to, k)));
        }

        void ShowOnly(CanvasGroup g)
        {
            foreach (var o in new[] { ui.title, ui.perk, ui.over, ui.hatch, ui.album, ui.tutorial, ui.tooltip }) Show(o, o == g);
        }

        void ShowTitle()
        {
            state = State.Title;
            rootGroup.alpha = 0f;
            ui.playLabel.text = "Play winter " + SaveData.Winter;
            ui.albumLabel.text = "Album " + SaveData.ChicksFound() + "/12";
            ui.bestText.text = "Best score " + SaveData.BestScore.ToString("N0");
            ShowOnly(ui.title);
        }

        void ShowAlbum(State back)
        {
            albumBack = back;
            state = State.Album;
            ui.albumCount.text = SaveData.ChicksFound() + " of 12 hatched";
            for (int i = 0; i < GameData.ChickCount; i++)
            {
                int n = SaveData.ChickCount(i);
                var cell = ui.albumCells[i];
                cell.icon.color = n > 0 ? Color.white : new Color(GameData.Ink.r, GameData.Ink.g, GameData.Ink.b, 0.28f);   // silhouette until hatched
                cell.name.text = n > 0 ? GameData.Chicks[i].name : "???";
                cell.name.color = n > 0 ? GameData.Ink : GameData.Slate;
                cell.count.text = n > 0 ? "x" + n : i >= GameData.FirstGolden ? "golden egg" : "speckled egg";
            }
            ShowOnly(ui.album);
        }

        void CloseAlbum()
        {
            if (albumBack == State.Hatch) { state = State.Hatch; ShowOnly(ui.hatch); }
            else ShowTitle();
        }

        void ShowTooltip(int slot)
        {
            if (state != State.Play || slot >= Run.perks.Count) return;
            Click();
            var id = Run.perks[slot];
            ui.tipIcon.sprite = assets.Perk(id);
            ui.tipName.text = GameData.Perks[(int)id].name;
            ui.tipDesc.text = GameData.Perks[(int)id].desc;
            Show(ui.tooltip, true);
        }

        void ToggleMute() { audioManager?.ToggleMute(); RefreshMute(); Click(); }

        void RefreshMute()
        {
            bool m = SaveData.Muted;
            ui.muteSlash.enabled = m;
            ((Image)ui.muteBtn.targetGraphic).color = ((Image)ui.titleMuteBtn.targetGraphic).color = m ? GameData.Slate : GameData.Teal;
            ui.titleMuteLabel.text = m ? "\u266a off" : "\u266a on";
        }

        void Click() => audioManager?.Play(assets.click, 0.8f);

        // ------------------------------------------------------------------ a run
        void StartRun()
        {
            StopAllCoroutines();
            fades.Clear();
            Run = new RunState((uint)System.Environment.TickCount * 2654435761u, SaveData.Winter);
            SaveData.Runs++;
            SaveData.Save();
            state = State.Play;
            busy = false;
            shownScore = 0f;
            scoreTarget = 0;
            preview = null;
            rootGroup.alpha = 1f;
            ui.board.CancelPress();
            ui.board.Sync(Run);
            for (int i = 0; i < GameData.Cells; i++) StartCoroutine(PopIn(ui.board.penguins[i], i * 0.02f));
            ShowOnly(null);
            ShowBanner("Winter " + Run.winter, "Save " + Run.Quota + " of 19 eggs");
            SetScore("Tap a penguin to bring it in", 0, 0, 1, 0, false);
            RefreshHud();
            RefreshBoard();
            if (!SaveData.TutorialSeen) Show(ui.tutorial, true);
        }

        IEnumerator PopIn(PenguinView p, float delay)
        {
            p.size = 0f;
            yield return Ease.Wait(delay);
            yield return Ease.Tween(0.4f, k => p.size = k, Ease.OutBack);
            p.size = 1f;
        }

        void ShowBanner(string title, string sub)
        {
            ui.bannerTitle.text = title;
            ui.bannerSub.text = sub;
            bannerTime = 0f;
        }

        void RefreshHud()
        {
            ui.winterText.text = "Winter " + Run.winter;
            int eggs = Run.EggCount();
            ui.eggText.text = eggs.ToString();
            ui.eggText.color = eggs - Run.Quota <= 1 ? GameData.Coral : GameData.Ink;
            ui.quotaText.text = "save " + Run.Quota;
            for (int g = 0; g < GameData.Gusts; g++)
                ui.pips[g].color = g < Run.turn ? GameData.PipDone : Run.gusts[g].howl ? GameData.PipHowl : GameData.PipNext;
            bool hasNext = Run.turn + 1 < GameData.Gusts;
            ui.nextArrow.enabled = hasNext;
            if (hasNext)
            {
                var g = Run.gusts[Run.turn + 1];
                Vector2 d = -HuddleBoard.SideStep(g.from);
                ui.nextArrow.sprite = g.howl ? assets.windHowl : assets.wind;
                ui.nextArrow.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                ui.nextText.text = g.howl ? "howling" : "normal";
                ui.nextText.color = g.howl ? GameData.Plum : GameData.Soft;
            }
            else { ui.nextText.text = "none"; ui.nextText.color = GameData.Soft; }
            for (int k = 0; k < ui.perkIcons.Length; k++)
            {
                bool on = k < Run.perks.Count;
                ui.perkIcons[k].enabled = on;
                ui.perkHints[k].enabled = !on;
                if (on) ui.perkIcons[k].sprite = assets.Perk(Run.perks[k]);
            }
            // the rules box: a howling gust adds a row and hits harder
            bool howl = Run.Current.howl;
            ui.legendFront.text = howl ? (Run.Has(PerkId.ThickFeathers) ? "-2" : "-3") : "-2";
            ui.legendRows[1].gameObject.SetActive(howl);
            float y = 70f;
            for (int i = 0; i < ui.legendRows.Length; i++)
            {
                if (i == 1 && !howl) continue;
                ui.legendRows[i].anchoredPosition = new Vector2(620, -y);
                y += howl ? 42f : 54f;
            }
        }

        void SetScore(string label, int points, int mult, int xmult, int total, bool isPreview, bool danger = false)
        {
            ui.label.text = label;
            ui.label.color = danger ? new Color(1f, 0.7f, 0.65f) : GameData.Cream;
            ui.points.text = points.ToString();
            ui.mult.text = mult.ToString();
            bool x = xmult > 1;
            ui.xmultBox.gameObject.SetActive(x);
            ui.xmultSign.gameObject.SetActive(x);
            ui.xmult.text = xmult.ToString();
            ui.equalsSign.anchoredPosition = new Vector2(x ? 684 : 526, -76);
            ui.total.rectTransform.anchoredPosition = new Vector2(x ? 715 : 635, -66);
            ui.total.text = total.ToString("N0");
            ui.total.color = isPreview ? GameData.Preview : GameData.Gold;
        }

        /// <summary>Wind arrow, chill marks and move arrows for the current press.</summary>
        void RefreshBoard()
        {
            bool live = state == State.Play && !busy && Run != null && !Run.over;
            int pressed = live ? ui.board.Pressed : -1;
            ui.board.ShowGust(live ? Run : null, preview);
            ui.board.ShowMove(pressed >= 0 ? Run.Path(pressed) : null);
            foreach (var p in ui.board.penguins) p.SetSelected(pressed >= 0 && p.cell == pressed);
            ui.helper.text = !live ? "" : pressed >= 0 ? "Let go to choose, slide to change" : "Hold a penguin to see what happens";
        }

        // ------------------------------------------------------------------ input (called by HuddleBoard)
        public void OnPressChanged(int cell)
        {
            idle = 0f;
            hint = -1;
            preview = cell >= 0 && CanPlay ? Run.Forecast(cell) : null;
            if (preview != null)
            {
                audioManager?.Play(assets.tick, 0.5f);
                int f = preview.frozen.Count;
                string s = (cell == 0 ? "Hold still: " : "") + (f == 0 ? "No egg freezes" : f == 1 ? "1 egg would freeze" : f + " eggs would freeze")
                    + ", warm group " + preview.score.group.Count;
                SetScore(s, preview.score.points, preview.score.mult, preview.score.xmult, preview.score.total, true, f > 0);
            }
            else if (!busy) SetScore(TurnLabel(), 0, 0, 1, 0, false);
            RefreshBoard();
        }

        string TurnLabel() => Run.turn == GameData.Gusts - 1 ? "Last gust, hold on!" : Run.Current.howl ? "A howling gust is next" : "Who comes in next?";

        public void Choose(int cell)
        {
            if (!CanPlay) return;
            StartCoroutine(PlayTurn(cell));
        }

        // ------------------------------------------------------------------ one turn
        IEnumerator PlayTurn(int cell)
        {
            busy = true;
            preview = null;
            var board = ui.board;
            var gust = Run.Current;
            var res = Run.Play(cell);
            RefreshBoard();

            // 1) the tapped penguin hops to the middle, the others step out
            audioManager?.Play(assets.shuffle);
            var movers = new PenguinView[res.path.Length];
            for (int k = 0; k < movers.Length; k++) movers[k] = board.At(res.path[k]);
            if (movers.Length > 1) movers[0].transform.SetAsLastSibling();
            yield return Ease.Tween(0.34f, t =>
            {
                float lift = Mathf.Sin(t * Mathf.PI);
                for (int k = 0; k < movers.Length; k++)
                {
                    int to = k == 0 ? 0 : res.path[k - 1];
                    movers[k].pos = Vector2.Lerp(PenguinView.CellPos(res.path[k]), PenguinView.CellPos(to), t);
                    movers[k].hop = lift * (k == 0 && movers.Length > 1 ? 60f : 16f);
                }
            }, Ease.InOutCubic);
            for (int k = 0; k < movers.Length; k++) movers[k].Place(k == 0 ? 0 : res.path[k - 1]);
            board.SortByDepth();
            board.SetWarmth(res.afterMove);
            yield return Ease.Wait(0.08f);

            // 2) the gust: streaks, snow, and the front penguins lose warmth
            Vector2 blow = -HuddleBoard.SideStep(gust.from);
            audioManager?.Play(gust.howl ? assets.howl : assets.windClip, gust.howl ? 0.9f : 0.75f);
            juice.Gust(board.origin.position, blow, gust.howl);
            ui.snow.Rush(new Vector2(blow.x, -blow.y) * (gust.howl ? 9f : 6f), gust.howl ? 1f : 0.75f);
            if (gust.howl) { juice.Shake(0.7f); AudioManager.Haptic(true); }
            yield return Ease.Wait(0.3f);
            float unit = ui.canvas.transform.lossyScale.x;
            foreach (var p in board.penguins)
            {
                int n = res.chill[p.cell];
                if (n == 0) continue;
                p.shake = 1f;
                p.SetWarm(res.afterWind[p.cell]);
                Vector3 head = p.transform.position + new Vector3(0, 108, 0) * unit;
                juice.FloatText("-" + n, head, new Color32(214, 241, 255, 255), 50);
                juice.Burst(head, 4, Color.white, null, 240f);
            }
            audioManager?.Play(assets.chillClip, 0.6f);
            foreach (int c in res.saved)
            {
                var p = board.At(c);
                juice.FloatText("Saved!", p.transform.position + new Vector3(0, 130, 0) * unit, GameData.Coral, 44);
                juice.Burst(p.transform.position, 8, Color.white, assets.heart, 300f);
            }
            string label = res.score.group.Count > 0 ? "Warm group of " + res.score.group.Count : "No one is warm yet";
            if (res.frozen.Count > 0)
            {
                audioManager?.Play(assets.freeze);
                AudioManager.Haptic(true);
                juice.Shake(0.4f);
                juice.Pop(ui.eggIcon, 1.3f, 0.35f);
                foreach (int c in res.frozen)
                {
                    var p = board.At(c);
                    p.ShowFrozenEgg();
                    juice.Burst(p.transform.position + new Vector3(0, -50, 0) * unit, 12, GameData.Frost, null, 360f);
                    StartCoroutine(DropEgg(p));
                }
                label = res.frozen.Count == 1 ? "An egg froze" : res.frozen.Count + " eggs froze";
                SetScore(label, 0, 0, 1, 0, false, true);
            }
            ui.eggText.text = Run.EggCount().ToString();
            yield return Ease.Wait(0.4f);

            // 3) body heat
            audioManager?.Play(assets.warm, 0.45f);
            foreach (var p in board.penguins)
            {
                int w = res.afterHeat[p.cell];
                if (w > p.Warm) juice.Burst(p.transform.position + new Vector3(0, -40, 0) * unit, p.cell == 0 ? 7 : 2, GameData.WarmSpark, null, 170f);
                p.SetWarm(w);
            }
            yield return Ease.Wait(0.28f);

            // 4) the warm group scores
            scoreTarget = Run.score;
            var sc = res.score;
            bool big = sc.total >= bigGust;
            board.Pulse();
            audioManager?.Play(big ? assets.big : assets.score, 0.8f);
            foreach (var id in sc.notes) juice.Wiggle(ui.perkIcons[Run.perks.IndexOf(id)].transform);
            if (sc.total > 0) juice.FloatText("+" + sc.total.ToString("N0"), board.origin.position + new Vector3(0, 445, 0) * unit, big ? GameData.Gold : Color.white, big ? 96 : 72);
            foreach (int c in sc.group) juice.Burst(board.origin.position + (Vector3)PenguinView.CellPos(c) * unit, big ? 5 : 2, GameData.Cream, assets.sparkle, 300f);
            if (big) juice.Shake(0.35f);
            SetScore(label, sc.points, sc.mult, sc.xmult, 0, false, res.frozen.Count > 0);
            yield return Ease.Tween(0.35f, k => ui.total.text = Mathf.RoundToInt(sc.total * k).ToString("N0"));
            yield return Ease.Wait(Run.over ? 0.75f : 0.25f);

            board.SetWarmth(Run.warm);
            if (Run.over) { EndRun(); yield break; }
            if (res.calm) { ShowPerks(); yield break; }
            busy = false;
            RefreshHud();
            SetScore(TurnLabel(), 0, 0, 1, 0, false);
            RefreshBoard();
        }

        IEnumerator DropEgg(PenguinView p)
        {
            yield return Ease.Wait(0.75f);
            p.SetEgg(Egg.None);
        }

        // ------------------------------------------------------------------ perks
        void ShowPerks()
        {
            state = State.Perk;
            RefreshHud();
            offers = Run.Offers();
            for (int k = 0; k < ui.cards.Length; k++)
            {
                var info = GameData.Perks[(int)offers[k]];
                ui.cards[k].icon.sprite = assets.Perk(offers[k]);
                ui.cards[k].name.text = info.name;
                ui.cards[k].desc.text = info.desc;
            }
            ui.perkInfo.text = Run.EggCount() + " eggs warm, " + (GameData.Gusts - Run.turn) + " gusts to go";
            audioManager?.Play(assets.calm, 0.8f);
            Show(ui.perk, true);
        }

        void TakePerk(int k)
        {
            if (state != State.Perk) return;
            var id = offers[k];
            audioManager?.Play(assets.perk);
            Run.PickPerk(id);
            ui.board.SetWarmth(Run.warm);
            state = State.Play;
            busy = false;
            Show(ui.perk, false);
            RefreshHud();
            juice.Wiggle(ui.perkIcons[Run.perks.Count - 1].transform);
            ShowBanner("Storm " + (Run.turn / GameData.Storm + 1) + " of 3", GameData.Perks[(int)id].name);
            SetScore(Run.turn == GameData.Storm ? "The second storm rolls in" : "The last storm rolls in", 0, 0, 1, 0, false);
            RefreshBoard();
        }

        // ------------------------------------------------------------------ the end of a winter
        void EndRun()
        {
            state = State.Over;
            busy = false;
            bool won = Run.won;
            int bonus = won ? Run.EggBonus() : 0, best = SaveData.BestScore, special = 0;
            Run.score += bonus;
            scoreTarget = Run.score;
            shownScore = scoreTarget;
            bool newBest = Run.score > best;
            if (newBest) SaveData.BestScore = Run.score;
            hatched.Clear();
            hatchedFirst.Clear();
            if (won)
            {
                SaveData.Winter = Mathf.Max(SaveData.Winter, Run.winter + 1);
                hatched = Run.Hatch();
                foreach (var h in hatched) hatchedFirst.Add(SaveData.AddChick(h.chick));
                special = hatched.Count;
            }
            SaveData.Save();

            ui.overTitle.text = won ? "Winter " + Run.winter + " survived!" : "Too many eggs froze";
            ui.overTitle.color = won ? GameData.Teal : GameData.Coral;
            ui.overWinArt.SetActive(won);
            ui.overLoseArt.SetActive(!won);
            ui.overEgg.sprite = assets.EggSprite(special > 0 ? Egg.Golden : Egg.Plain);
            ui.overEggs.text = won ? "You saved " + Run.EggCount() + " of 19 eggs" : Run.EggCount() + " left, and winter " + Run.winter + " needs " + Run.Quota;
            ui.overDetail.text = won ? "Egg bonus +" + bonus.ToString("N0") : "You lasted " + Run.turn + " of 12 gusts";
            ui.overScore.text = Run.score.ToString("N0");
            ui.overBest.text = "Best " + Mathf.Max(best, Run.score).ToString("N0") + "   Best gust " + Run.bestGust.ToString("N0");
            ui.newBest.gameObject.SetActive(newBest);
            ui.overMainLabel.text = !won ? "Try again" : special == 0 ? "Next winter" : "Hatch " + special + (special == 1 ? " egg" : " eggs");
            RefreshHud();
            RefreshBoard();
            audioManager?.Play(won ? assets.win : assets.lose);
            AudioManager.Haptic(true);
            Show(ui.over, true);
            juice.Pop(ui.overScore.transform, 1.2f, 0.4f);
            if (won)
            {
                float unit = ui.canvas.transform.lossyScale.x;
                Color[] cols = { GameData.Gold, new Color32(255, 143, 163, 255), new Color32(143, 224, 255, 255) };
                for (int k = 0; k < 6; k++)
                    juice.Burst(ui.root.position + new Vector3(Random.Range(-360f, 360f), Random.Range(0f, 480f), 0) * unit, 22, cols[k % 3], assets.sparkle, 700f);
            }
        }

        static Vector2 HatchPos(int k, int n)
        {
            if (n == 1) return new Vector2(540, 880);
            if (n == 2) return new Vector2(300 + k * 480, 880);
            if (n == 3) return k == 0 ? new Vector2(540, 660) : new Vector2(300 + (k - 1) * 480, 1100);
            return new Vector2(300 + k % 2 * 480, 660 + k / 2 * 440);
        }

        IEnumerator HatchRoutine()
        {
            state = State.Hatch;
            int n = Mathf.Min(hatched.Count, ui.hatchSlots.Length);
            ui.hatchTitle.text = n == 1 ? "Your egg is hatching" : "Your eggs are hatching";
            ui.hatchAlbum.text = "";
            ui.hatchNext.gameObject.SetActive(false);
            ui.hatchAlbumBtn.gameObject.SetActive(false);
            for (int k = 0; k < ui.hatchSlots.Length; k++)
            {
                var s = ui.hatchSlots[k];
                s.root.gameObject.SetActive(k < n);
                if (k >= n) continue;
                Vector2 p = HatchPos(k, n);
                bool golden = hatched[k].chick >= GameData.FirstGolden;
                s.root.anchoredPosition = new Vector2(p.x, -p.y);
                s.rays.enabled = golden;
                s.egg.enabled = true;
                s.egg.sprite = assets.EggSprite(golden ? Egg.Golden : Egg.Speckled);
                s.egg.rectTransform.localRotation = Quaternion.identity;
                s.chick.enabled = false;
                s.name.text = "";
                s.newBadge.gameObject.SetActive(false);
            }
            ShowOnly(ui.hatch);
            yield return Ease.Wait(0.5f);
            for (int k = 0; k < n; k++)
            {
                var s = ui.hatchSlots[k];
                var h = hatched[k];
                bool golden = h.chick >= GameData.FirstGolden;
                audioManager?.Play(assets.hatch, 0.8f);
                yield return Ease.Tween(0.5f, t => s.egg.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 40f) * 9f), Ease.Linear);
                s.egg.enabled = false;
                s.chick.enabled = true;
                s.chick.sprite = assets.chicks[h.chick];
                s.name.text = GameData.Chicks[h.chick].name;
                s.newBadge.gameObject.SetActive(hatchedFirst[k]);
                audioManager?.Play(assets.chick);
                if (golden) audioManager?.Play(assets.big, 0.6f);
                juice.Burst(s.root.position, golden ? 40 : 18, golden ? GameData.Gold : new Color(0.66f, 0.9f, 0.84f), assets.sparkle, golden ? 700f : 460f);
                yield return Ease.Tween(0.35f, t => s.chick.rectTransform.localScale = Vector3.one * t, Ease.OutBack);
            }
            ui.hatchAlbum.text = "Album " + SaveData.ChicksFound() + " of 12";
            ui.hatchNext.gameObject.SetActive(true);
            ui.hatchAlbumBtn.gameObject.SetActive(true);
        }

        // ------------------------------------------------------------------ per frame
        void Update()
        {
            float t = Time.unscaledTime, dt = Time.unscaledDeltaTime;
            if (state == State.Title) ui.logo.anchoredPosition = new Vector2(540, -330 + Mathf.Sin(t * 1.6f) * 8f);
            if (state == State.Hatch)
                foreach (var s in ui.hatchSlots) s.rays.rectTransform.localRotation = Quaternion.Euler(0, 0, -t * 23f);

            // banner: fades in, holds, fades out
            bannerTime += dt;
            ui.banner.alpha = state == State.Play ? Mathf.Clamp01(bannerTime / 0.2f) * Mathf.Clamp01((1.7f - bannerTime) / 0.3f) : 0f;
            if (Run == null) return;

            // panels step aside for the other screens
            ui.chrome.alpha = Mathf.MoveTowards(ui.chrome.alpha, state == State.Play ? 1f : 0f, dt * 6f);
            ui.chrome.blocksRaycasts = state == State.Play;

            // the score counts up
            shownScore = Mathf.MoveTowards(shownScore, scoreTarget, Mathf.Max(200f, Mathf.Abs(scoreTarget - shownScore) * 6f) * dt);
            ui.scoreText.text = Mathf.RoundToInt(shownScore).ToString("N0");
            if (state != State.Play) return;

            // the current gust's pip breathes, and the snow leans with the coming wind
            for (int g = 0; g < GameData.Gusts; g++)
                ui.pips[g].rectTransform.localScale = Vector3.one * (g == Run.turn && !busy ? 1.3f + Mathf.Sin(t * 6f) * 0.1f : 1f);
            Vector2 from = HuddleBoard.SideStep(Run.Current.from);
            ui.snow.wind = new Vector2(-from.x * 0.9f, from.y * 0.6f + 40f);

            // after a few quiet seconds, a soft ring shows a good move
            if (CanPlay && ui.board.Pressed < 0)
            {
                idle += dt;
                if (idle > hintDelay && hint < 0) hint = Run.BestMove();
                if (hint >= 0) foreach (var p in ui.board.penguins) p.SetSelected(p.cell == hint, 0.5f + 0.5f * Mathf.Sin(t * 5f));
            }
            else { idle = 0f; hint = -1; }
        }
    }
}
