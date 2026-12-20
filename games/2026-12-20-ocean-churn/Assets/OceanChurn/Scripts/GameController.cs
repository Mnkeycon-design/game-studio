// Ocean Churn - the game loop.
// Run = up to 8 tides. Each tide: fill the nectar bar before your rope pulls run out.
// Each pull churns three reels. The churn's score joins your HAUL, and every clean churn grows the
// COMBO. BANK turns the haul into nectar. Three Halahala poisons before you bank and the haul is lost.
// After each tide a treasure rises from the ocean and you choose one of three boons.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace OceanChurn
{
    public class GameController : MonoBehaviour
    {
        public GameAssets assets;
        public UIRefs ui;
        public Juice juice;
        public AudioManager audioManager;

        enum Phase { Title, Ready, Busy, Overlay }
        Phase phase = Phase.Title;

        // ---- run state ----
        int tide, pulls, shields, nectar, haul, venom, runScore, bestBefore;
        float combo = 1f;
        bool bankHint;
        readonly List<BoonId> boons = new List<BoonId>();
        readonly BoonId[] offerIds = new BoonId[3];
        readonly Sym[] spun = new Sym[GameData.ReelCount];
        float ropeX;

        // =====================================================================================
        void Awake()
        {
            if (assets == null) assets = Resources.Load<GameAssets>("OceanChurnAssets");
            if (juice == null) juice = GetComponent<Juice>();
            if (juice == null) juice = gameObject.AddComponent<Juice>();
            if (audioManager == null) audioManager = FindObjectOfType<AudioManager>();
            // Safety net: build the UI at runtime if the scene was not set up by the editor script.
            if (ui == null || ui.root == null)
            {
                var canvas = FindObjectOfType<Canvas>();
                if (canvas != null) ui = UIBuilder.Build(canvas, assets);
            }
            juice.assets = assets;
            if (juice.fxLayer == null) juice.fxLayer = ui.fxLayer;
            if (juice.shakeTarget == null) juice.shakeTarget = ui.root;
            Application.targetFrameRate = 60;
        }

        void Start()
        {
            WireButtons();
            Sym[] start = { Sym.Moon, Sym.Amrita, Sym.Lotus };
            for (int i = 0; i < ui.reels.Length; i++) { ui.reels[i].Init(assets); ui.reels[i].SetSymbol(start[i]); }
            foreach (var g in AllOverlays()) { g.gameObject.SetActive(false); g.alpha = 0; }
            if (ui.rope) ropeX = ui.rope.anchoredPosition.x;
            RefreshMuteLabel();
            RefreshBoonRow();
            ShowTitle();
        }

        IEnumerable<CanvasGroup> AllOverlays()
        {
            yield return ui.title; yield return ui.tideClear; yield return ui.boonPick; yield return ui.gameOver;
            yield return ui.book; yield return ui.tooltip; yield return ui.tutorial;
        }

        void Update()
        {
            float t = Time.unscaledTime;
            // Idle life: logo and title art breathe; Mount Mandara bobs on the sea; the main move pulses.
            if (phase == Phase.Title)
            {
                if (ui.logo) ui.logo.localScale = Vector3.one * (1f + Mathf.Sin(t * 2.2f) * 0.025f);
                if (ui.titleArt) ui.titleArt.anchoredPosition = new Vector2(0, 70 + Mathf.Sin(t * 1.6f) * 14f);
            }
            if (ui.mandara && phase != Phase.Busy) ui.mandara.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 1.3f) * 1.5f);
            if (ui.churnBtn)
            {
                bool pulse = phase == Phase.Ready && haul == 0 && !bankHint;
                ui.churnBtn.transform.localScale = pulse ? Vector3.one * (1f + Mathf.Sin(t * 5f) * 0.035f) : Vector3.one;
            }
            if (ui.bankBtn)
            {
                bool pulse = phase == Phase.Ready && (bankHint || venom >= GameData.VenomLimit - 1) && haul > 0;
                ui.bankBtn.transform.localScale = pulse ? Vector3.one * (1f + Mathf.Sin(t * 7f) * 0.05f) : Vector3.one;
            }
        }

        // ------------------------------------------------------------------------------ wiring
        void Wire(Button b, System.Action action, bool sound = true)
        {
            if (b == null) return;
            b.onClick.RemoveAllListeners();
            b.onClick.AddListener(() =>
            {
                if (sound) Sfx(assets.click, 0.7f);
                juice.Pop(b.transform, 1.08f, 0.14f);
                action();
            });
        }

        void WireButtons()
        {
            Wire(ui.playBtn, StartRun);
            Wire(ui.bookBtn, ShowBook);
            Wire(ui.bookClose, () => HideOverlay(ui.book));
            Wire(ui.muteBtn, () => { audioManager?.ToggleMute(); RefreshMuteLabel(); });
            Wire(ui.churnBtn, OnChurn, false);
            Wire(ui.bankBtn, OnBank, false);
            Wire(ui.clearContinue, AfterTideCleared);
            Wire(ui.skipBtn, () => { HideOverlay(ui.boonPick); BeginTide(tide + 1); });
            Wire(ui.retryBtn, () => { HideOverlay(ui.gameOver); StartRun(); });
            Wire(ui.menuBtn, () => { HideOverlay(ui.gameOver); ShowTitle(); });
            Wire(ui.tipClose, () => HideOverlay(ui.tooltip));
            Wire(ui.tutBtn, () =>
            {
                SaveData.TutorialSeen = true; SaveData.Save();
                HideOverlay(ui.tutorial);
                BeginTide(0);
            });
        }

        void Sfx(AudioClip c, float v = 1f) { if (audioManager) audioManager.Play(c, v); }

        void RefreshMuteLabel()
        {
            if (ui.muteLabel) ui.muteLabel.text = SaveData.Muted ? "SOUND\nOFF" : "SOUND\nON";
        }

        // ------------------------------------------------------------------------------ overlays
        void ShowOverlay(CanvasGroup g)
        {
            if (g == null) return;
            g.gameObject.SetActive(true);
            g.transform.SetAsLastSibling();
            ui.fxLayer.SetAsLastSibling();
            var panel = g.transform.Find("Panel");
            StartCoroutine(Ease.Tween(0.22f, k => g.alpha = k));
            if (panel) StartCoroutine(Ease.Tween(0.35f, k => panel.localScale = Vector3.one * Mathf.LerpUnclamped(0.8f, 1f, k), Ease.OutBack));
        }

        void HideOverlay(CanvasGroup g)
        {
            if (g == null || !g.gameObject.activeSelf) return;
            StartCoroutine(HideRoutine(g));
        }

        IEnumerator HideRoutine(CanvasGroup g)
        {
            g.blocksRaycasts = false;
            yield return Ease.Tween(0.15f, k => g.alpha = 1f - k);
            g.gameObject.SetActive(false);
            g.blocksRaycasts = true;
        }

        // ------------------------------------------------------------------------------ title & book
        void ShowTitle()
        {
            phase = Phase.Title;
            int bt = SaveData.BestTide;
            string furthest = bt > 0 ? "  -  " + bt + " tide" + (bt == 1 ? "" : "s") + " cleared" : "";
            ui.bestText.text = "Best: " + SaveData.BestScore + furthest;
            ui.treasuresText.text = "Treasures raised: " + SaveData.TreasuresFound() + " / " + GameData.Tides.Length;
            ShowOverlay(ui.title);
        }

        void ShowBook()
        {
            for (int i = 0; i < GameData.Tides.Length; i++)
            {
                int n = SaveData.TreasureCount(i);
                ui.bookIcons[i].sprite = TreasureIcon(i);
                ui.bookIcons[i].color = n > 0 ? Color.white : new Color(0.1f, 0.1f, 0.25f, 0.55f); // silhouette until raised
                ui.bookNames[i].text = n > 0 ? GameData.Tides[i].treasure : "???";
                ui.bookCounts[i].text = n > 0 ? "raised " + n + "x" : "Clear tide " + (i + 1);
            }
            ui.bookFooter.text = "Amrita jackpots: " + SaveData.Jackpots + "   Runs: " + SaveData.RunsPlayed;
            ShowOverlay(ui.book);
        }

        Sprite TreasureIcon(int i) => assets.treasureIcons != null && i < assets.treasureIcons.Length ? assets.treasureIcons[i] : null;

        // ------------------------------------------------------------------------------ run flow
        void StartRun()
        {
            HideOverlay(ui.title);
            boons.Clear();
            RefreshBoonRow();
            runScore = 0;
            bestBefore = SaveData.BestScore;
            SaveData.RunsPlayed++; SaveData.Save();
            if (!SaveData.TutorialSeen) { phase = Phase.Overlay; ShowOverlay(ui.tutorial); }
            else BeginTide(0);
        }

        void BeginTide(int t)
        {
            tide = t;
            pulls = ChurnScorer.PullsPerTide(boons);
            shields = ChurnScorer.ShieldsPerTide(boons);
            nectar = 0; haul = 0; venom = 0;
            combo = ChurnScorer.ComboStart(boons);
            bankHint = false;
            ui.matchLabel.text = "Pull the rope to churn!";
            ui.coinsText.text = "0"; ui.multText.text = "0";
            SetHint("Pull the rope to churn the ocean");
            RefreshHud(true);
            phase = Phase.Ready;
            juice.Pop(ui.progressBar, 1.06f, 0.3f);
        }

        void SetHint(string s) { if (ui.hintText) ui.hintText.text = s; }

        void RefreshHud(bool instant = false)
        {
            var def = GameData.Tides[tide];
            ui.tideName.text = "Tide " + (tide + 1) + " of " + GameData.Tides.Length;
            ui.tideGoal.text = "Raise " + def.treasure;
            ui.pullsText.text = pulls + (pulls == 1 ? " pull" : " pulls");
            ui.shieldText.text = shields + (shields == 1 ? " shell" : " shells");
            for (int i = 0; i < ui.venomSlots.Length; i++) ui.venomSlots[i].sprite = i < venom ? assets.venomOn : assets.venomOff;
            ui.haulText.text = haul > 0 ? "HAUL " + haul + "  -  bank it to keep it" : "HAUL 0";
            ui.comboText.text = "x" + combo.ToString("0.##");
            SetProgress(nectar, instant);
            ui.bankBtn.interactable = haul > 0;
            ui.bankLabel.text = haul > 0 ? "BANK\n" + ChurnScorer.BankValue(haul, boons) : "BANK";
        }

        Coroutine progressRoutine;
        float shownFill;

        void SetProgress(int value, bool instant)
        {
            int target = GameData.Tides[tide].target;
            float k = Mathf.Clamp01((float)value / target);
            ui.progressText.text = value + " / " + target + " nectar";
            if (progressRoutine != null) StopCoroutine(progressRoutine);
            if (instant) { shownFill = k; ApplyFill(k); return; }
            float from = shownFill;
            progressRoutine = StartCoroutine(Ease.Tween(0.35f, e => { shownFill = Mathf.Lerp(from, k, e); ApplyFill(shownFill); }, Ease.OutCubic));
        }

        void ApplyFill(float k) => ui.progressFill.anchorMax = new Vector2(Mathf.Max(0.04f, k), 1);

        // ------------------------------------------------------------------------------ churn
        void OnChurn()
        {
            if (phase != Phase.Ready || pulls <= 0) return;
            StartCoroutine(ChurnRoutine());
        }

        IEnumerator ChurnRoutine()
        {
            phase = Phase.Busy;
            pulls--;
            bankHint = false;
            RefreshHud();
            juice.Pop(ui.pullsChip, 1.15f, 0.2f);
            Sfx(assets.churn);
            AudioManager.Haptic();
            StartCoroutine(RopePull());
            ui.matchLabel.text = "Churning...";
            ui.coinsText.text = "0"; ui.multText.text = "0";

            for (int i = 0; i < spun.Length; i++) spun[i] = ChurnScorer.RollSymbol(boons);
            int landed = 0;
            float lastTick = 0f;
            for (int i = 0; i < ui.reels.Length; i++)
            {
                int idx = i;
                StartCoroutine(ui.reels[i].Spin(spun[i], 0.5f + 0.28f * i,
                    () =>
                    {
                        if (Time.unscaledTime - lastTick > 0.06f) { lastTick = Time.unscaledTime; Sfx(assets.reelTick, 0.25f); }
                    },
                    () =>
                    {
                        landed++;
                        Sfx(assets.reelStop, 0.8f);
                        juice.Pop(ui.reels[idx].transform, 1.06f, 0.15f);
                    }));
            }
            while (landed < ui.reels.Length) yield return null;

            var r = ChurnScorer.Score(spun, boons, combo, shields);
            yield return RevealRoutine(r);

            if (pulls <= 0)
            {
                yield return Ease.Wait(0.3f);
                if (haul > 0) { SetHint("Out of pulls: your haul is banked"); yield return BankRoutine(); }
                if (nectar >= GameData.Tides[tide].target) { TideCleared(); yield break; }
                GameOver(false);
                yield break;
            }
            int target = GameData.Tides[tide].target;
            if (nectar + ChurnScorer.BankValue(haul, boons) >= target && haul > 0)
            {
                bankHint = true;
                SetHint("Bank now to fill the nectar bar!");
            }
            else if (venom == GameData.VenomLimit - 1 && haul > 0) SetHint("One more poison loses the haul. Bank or risk it?");
            else if (haul > 0) SetHint("Keep churning to grow the combo, or bank");
            else SetHint("Pull the rope to churn the ocean");
            phase = Phase.Ready;
        }

        /// <summary>The rope slides (devas and asuras pulling) and Mount Mandara twists.</summary>
        IEnumerator RopePull()
        {
            if (ui.rope == null) yield break;
            float from = ropeX, to = ropeX + 240f;
            var m = ui.mandara;
            yield return Ease.Tween(0.6f, k =>
            {
                ui.rope.anchoredPosition = new Vector2(Mathf.Lerp(from, to, k), 0);
                if (m)
                {
                    m.localScale = new Vector3(1f - Mathf.Sin(k * Mathf.PI * 3f) * 0.06f, 1f, 1f);
                    m.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(k * Mathf.PI * 2f) * 5f);
                }
            }, Ease.OutCubic);
            ropeX = -180f + Mathf.Repeat(to + 180f, 60f); // the rope pattern repeats every 60 px
            ui.rope.anchoredPosition = new Vector2(ropeX, 0);
            if (m) { m.localScale = Vector3.one; }
        }

        IEnumerator RevealRoutine(ChurnResult r)
        {
            // 1) Poison first: blocked ones show Kurma's shell, the rest fill venom slots.
            for (int i = 0; i < r.reels.Length; i++)
            {
                if (r.reels[i] != Sym.Poison) continue;
                var reel = ui.reels[i];
                if (r.blocked[i])
                {
                    reel.ShowBlocked(true);
                    reel.SetGlow(new Color(0.55f, 1f, 0.6f, 0.8f));
                    Sfx(assets.shield);
                    juice.FloatText("Blocked!", reel.transform.position, GameData.Leaf, 54);
                    juice.Pop(ui.shieldChip, 1.2f, 0.25f);
                }
                else
                {
                    venom++;
                    reel.SetGlow(new Color(0.55f, 1f, 0.35f, 0.9f));
                    Sfx(assets.poison);
                    AudioManager.Haptic(true);
                    juice.ScreenShake(0.6f, 0.25f);
                    juice.Burst(reel.transform.position, 14, GameData.Toxic);
                    int slot = Mathf.Clamp(venom - 1, 0, ui.venomSlots.Length - 1);
                    ui.venomSlots[slot].sprite = assets.venomOn;
                    juice.Pop(ui.venomSlots[slot].transform, 1.5f, 0.3f);
                }
                yield return Ease.Wait(0.28f);
            }
            shields -= r.shieldsUsed;
            RefreshHud();

            // 2) Halahala: the third poison spills the haul.
            if (venom >= GameData.VenomLimit)
            {
                yield return HalahalaRoutine();
                yield break;
            }

            // 3) Score: each scoring reel pops with its coins, then match, boons and combo.
            int coinsShown = 0;
            for (int i = 0; i < r.reels.Length; i++)
            {
                if (!r.scoring[i]) continue;
                int v = GameData.Symbols[(int)r.reels[i]].value;
                coinsShown += v;
                ui.coinsText.text = coinsShown.ToString();
                juice.Pop(ui.reels[i].transform, 1.12f, 0.18f);
                juice.FloatText("+" + v, ui.reels[i].transform.position + Vector3.up * 60f * ui.canvas.transform.lossyScale.y, Color.white, 52);
                if (r.match != Match.None && (r.reels[i] == r.matchSym || r.reels[i] == Sym.Cow))
                    ui.reels[i].SetGlow(r.matchSym == Sym.Amrita && r.match == Match.Triple ? new Color(1f, 0.85f, 0.3f, 0.95f) : new Color(1f, 0.95f, 0.6f, 0.8f));
                Sfx(assets.coin, 0.5f);
                yield return Ease.Wait(0.16f);
            }

            ui.matchLabel.text = r.label;
            juice.Pop(ui.matchLabel.transform, 1.2f, 0.25f);
            ui.multText.text = r.mult.ToString();
            if (r.match == Match.Pair) Sfx(assets.pair);
            else if (r.match == Match.Triple && r.matchSym == Sym.Amrita) Jackpot();
            else if (r.match == Match.Triple) { Sfx(assets.triple); juice.ScreenShake(0.5f, 0.2f); }
            yield return Ease.Wait(0.2f);

            // Boon triggers, left to right, each wiggles its card and shows its bonus.
            for (int i = 0; i < r.firedBoons.Count; i++)
            {
                var view = OwnedView(r.firedBoons[i]);
                if (view != null)
                {
                    juice.Wiggle(view.transform, 12f, 0.4f);
                    juice.Pop(view.transform, 1.18f, 0.22f);
                    juice.FloatText(r.boonNotes[i], view.transform.position + Vector3.up * 140f * ui.canvas.transform.lossyScale.y, GameData.Gold, 44);
                }
                Sfx(assets.boon, 0.5f);
                yield return Ease.Wait(0.22f);
            }
            ui.coinsText.text = r.coins.ToString();
            ui.multText.text = r.xMult > 1.01f ? r.mult + " x" + r.xMult.ToString("0.#") : r.mult.ToString();

            // 4) The gain slams in, multiplied by the combo, and drops into the haul.
            yield return GainSlam(r);
            haul += r.gain;
            if (r.poison == 0)
            {
                combo += ChurnScorer.ComboStep(boons);
                Sfx(assets.combo, 0.6f);
                juice.Pop(ui.comboBadge, 1.3f, 0.3f);
                juice.Burst(ui.comboBadge.position, 10, GameData.LotusPink, true);
            }
            RefreshHud();
            juice.Pop(ui.haulText.transform, 1.15f, 0.2f);
        }

        IEnumerator GainSlam(ChurnResult r)
        {
            var big = ui.bigGain;
            big.gameObject.SetActive(true);
            string comboPart = r.combo > 1.01f ? "  (combo x" + r.combo.ToString("0.##") + ")" : "";
            big.text = "+" + r.gain;
            big.fontSize = r.gain >= 1000 ? 110 : 120;
            big.color = GameData.Gold;
            Sfx(assets.coin);
            if (r.gain > 0) AudioManager.Haptic(r.gain > 400);
            yield return Ease.Tween(0.28f, k => big.transform.localScale = Vector3.one * Mathf.LerpUnclamped(2.2f, 1f, k), Ease.OutBack);
            juice.ScreenShake(Mathf.Clamp(r.gain / 600f, 0.2f, 1.2f), 0.22f);
            juice.Burst(big.transform.position, Mathf.Clamp(r.gain / 30, 8, 30), GameData.Gold, true);
            if (comboPart.Length > 0) juice.FloatText("combo x" + r.combo.ToString("0.##"), ui.comboBadge.position, GameData.LotusPink, 40);
            yield return Ease.Wait(0.35f);
            yield return Ease.Tween(0.2f, k => { big.transform.localScale = Vector3.one * (1f - k); }, Ease.OutCubic);
            big.gameObject.SetActive(false);
        }

        void Jackpot()
        {
            Sfx(assets.jackpot);
            AudioManager.Haptic(true);
            juice.Flash(GameData.Gold);
            juice.ScreenShake(1.4f, 0.5f);
            foreach (var reel in ui.reels) juice.Burst(reel.transform.position, 26, GameData.Gold, true, 620f);
            SaveData.Jackpots++; SaveData.Save();
        }

        IEnumerator HalahalaRoutine()
        {
            Sfx(assets.halahala);
            AudioManager.Haptic(true);
            juice.Flash(GameData.Poison);
            juice.ScreenShake(1.3f, 0.5f);
            ui.banner.gameObject.SetActive(true);
            ui.bannerTitle.text = "HALAHALA!";
            ui.bannerSub.text = haul > 0 ? "The poison spilled your haul of " + haul : "The poison rose from the sea";
            ui.banner.SetAsLastSibling();
            yield return Ease.Tween(0.3f, k => ui.banner.localScale = Vector3.one * Mathf.LerpUnclamped(0.4f, 1f, k), Ease.OutBack);
            foreach (var reel in ui.reels) juice.Burst(reel.transform.position, 16, GameData.Poison, false, 520f);
            // Haul drains away.
            int from = haul;
            yield return Ease.Tween(0.6f, k => ui.haulText.text = "HAUL " + Mathf.RoundToInt(from * (1f - k)), Ease.OutCubic);
            haul = 0; venom = 0;
            combo = ChurnScorer.ComboStart(boons);
            ui.matchLabel.text = "The haul is lost";
            yield return Ease.Wait(0.8f);
            yield return Ease.Tween(0.2f, k => ui.banner.localScale = Vector3.one * (1f - k), Ease.OutCubic);
            ui.banner.gameObject.SetActive(false);
            foreach (var reel in ui.reels) reel.SetGlow(Color.clear);
            RefreshHud();
        }

        // ------------------------------------------------------------------------------ bank
        void OnBank()
        {
            if (phase != Phase.Ready || haul <= 0) return;
            StartCoroutine(BankThenCheck());
        }

        IEnumerator BankThenCheck()
        {
            phase = Phase.Busy;
            yield return BankRoutine();
            if (nectar >= GameData.Tides[tide].target) { TideCleared(); yield break; }
            SetHint("Banked! Pull the rope to churn again");
            phase = Phase.Ready;
        }

        IEnumerator BankRoutine()
        {
            int value = ChurnScorer.BankValue(haul, boons);
            Sfx(assets.bank);
            AudioManager.Haptic(true);
            ui.matchLabel.text = value > haul ? "Banked " + value + " (Wish Tree +25%)" : "Banked " + value + " nectar!";
            int drops = Mathf.Clamp(value / 40, 6, 22);
            int landed = 0;
            juice.FlyCoins(ui.haulText.transform.position, ui.progressBar.position, drops, () =>
            {
                landed++;
                if (audioManager) audioManager.PlayPitched(assets.coin, 0.9f + landed * 0.03f, 0.35f);
            });
            int start = nectar;
            nectar += value;
            runScore += value;
            haul = 0; venom = 0;
            combo = ChurnScorer.ComboStart(boons);
            bankHint = false;
            foreach (var reel in ui.reels) reel.SetGlow(Color.clear);
            yield return Ease.Wait(0.45f);
            int target = GameData.Tides[tide].target;
            yield return Ease.Tween(0.5f, k =>
            {
                int v = Mathf.RoundToInt(Mathf.Lerp(start, nectar, k));
                ui.progressText.text = v + " / " + target + " nectar";
            }, Ease.OutCubic);
            RefreshHud();
            juice.Pop(ui.progressBar, 1.06f, 0.2f);
            juice.Burst(ui.progressFill.position, 12, GameData.Gold, true);
        }

        // ------------------------------------------------------------------------------ tide end
        void TideCleared()
        {
            phase = Phase.Overlay;
            int bonus = pulls * GameData.LeftoverPullBonus * (tide + 1);
            runScore += bonus;
            bool first = SaveData.RecordTreasure(tide);
            SaveProgress(tide + 1);
            var def = GameData.Tides[tide];
            ui.clearIcon.sprite = TreasureIcon(tide);
            ui.clearTitle.text = def.risen;
            ui.clearBody.text = "Nectar: " + nectar + " / " + def.target +
                                (pulls > 0 ? "\nPulls to spare: " + pulls + "  (+" + bonus + ")" : "") +
                                "\nRun score: " + runScore +
                                (first ? "\nNew treasure for your collection!" : "");
            bool last = tide >= GameData.Tides.Length - 1;
            ui.clearContinueLabel.text = last ? "CLAIM THE AMRITA" : "CHOOSE A BOON";
            Sfx(assets.levelUp);
            juice.Flash(GameData.Gold);
            ShowOverlay(ui.tideClear);
            StartCoroutine(TreasureRise());
        }

        IEnumerator TreasureRise()
        {
            var icon = ui.clearIcon.rectTransform;
            Vector2 home = icon.anchoredPosition;
            yield return Ease.Tween(0.6f, k =>
            {
                icon.anchoredPosition = home + new Vector2(0, -140f * (1f - k));
                icon.localScale = Vector3.one * Mathf.LerpUnclamped(0.3f, 1f, k);
            }, Ease.OutBack);
            juice.Burst(icon.position, 34, GameData.Gold, true, 600f);
        }

        void AfterTideCleared()
        {
            HideOverlay(ui.tideClear);
            if (tide >= GameData.Tides.Length - 1) { GameOver(true); return; }
            ShowBoonPick();
        }

        void ShowBoonPick()
        {
            phase = Phase.Overlay;
            var pool = new List<BoonId>();
            foreach (var def in GameData.Boons) if (!boons.Contains(def.id)) pool.Add(def.id);
            for (int i = 0; i < offerIds.Length; i++)
            {
                if (pool.Count == 0) { ui.offers[i].Hide(); continue; }
                int pick = Random.Range(0, pool.Count);
                offerIds[i] = pool[pick];
                pool.RemoveAt(pick);
                int slot = i;
                ui.offers[i].Show(offerIds[i], assets, bv => OnPickBoon(slot));
            }
            ui.pickTitle.text = "Choose a boon";
            ui.pickInfo.text = boons.Count >= GameData.MaxBoons
                ? "Your boons are full: a new one replaces the oldest (leftmost)."
                : "Boons last for the whole run. Next: tide " + (tide + 2) + ", target " + GameData.Tides[tide + 1].target + ".";
            ShowOverlay(ui.boonPick);
        }

        void OnPickBoon(int slot)
        {
            var id = offerIds[slot];
            if (boons.Count >= GameData.MaxBoons) boons.RemoveAt(0);
            boons.Add(id);
            Sfx(assets.boon);
            juice.Burst(ui.offers[slot].transform.position, 20, GameData.Gold, true);
            HideOverlay(ui.boonPick);
            RefreshBoonRow();
            var view = OwnedView(id);
            if (view) juice.Pop(view.transform, 1.3f, 0.35f);
            BeginTide(tide + 1);
        }

        void RefreshBoonRow()
        {
            for (int i = 0; i < ui.ownedBoons.Length; i++)
            {
                if (i < boons.Count) ui.ownedBoons[i].Show(boons[i], assets, ShowTooltip);
                else ui.ownedBoons[i].Hide();
            }
            if (ui.boonsEmpty) ui.boonsEmpty.gameObject.SetActive(boons.Count == 0);
        }

        BoonView OwnedView(BoonId id)
        {
            foreach (var v in ui.ownedBoons) if (v.gameObject.activeSelf && v.Id == id) return v;
            return null;
        }

        void ShowTooltip(BoonView v)
        {
            var def = GameData.Boon(v.Id);
            ui.tipTitle.text = def.name;
            ui.tipDesc.text = def.desc;
            Sfx(assets.click, 0.6f);
            ShowOverlay(ui.tooltip);
        }

        void GameOver(bool won)
        {
            phase = Phase.Overlay;
            int cleared = won ? GameData.Tides.Length : tide;
            SaveProgress(cleared);
            bool newBest = runScore > bestBefore && runScore > 0;
            ui.goIcon.sprite = won ? assets.Symbol(Sym.Amrita) : assets.Symbol(Sym.Poison);
            ui.goTitle.text = won ? "The Amrita is yours!" : "The sea grew still";
            ui.goBody.text = (won ? "All eight treasures rose from the ocean." : "Tide " + (tide + 1) + " needed " + GameData.Tides[tide].target + " nectar.\nYou banked " + nectar + ".") +
                             "\nTides cleared: " + cleared + " of " + GameData.Tides.Length +
                             "\nRun score: " + runScore;
            ui.goBest.text = "Best: " + SaveData.BestScore;
            ui.newBest.gameObject.SetActive(newBest);
            Sfx(won ? assets.win : assets.lose);
            if (won) juice.Flash(GameData.Gold);
            ShowOverlay(ui.gameOver);
            if (newBest) StartCoroutine(Ease.Tween(0.5f, k => ui.newBest.localScale = Vector3.one * Mathf.LerpUnclamped(0f, 1f, k), Ease.OutElastic));
        }

        void SaveProgress(int tidesCleared)
        {
            if (runScore > SaveData.BestScore) SaveData.BestScore = runScore;
            if (tidesCleared > SaveData.BestTide) SaveData.BestTide = tidesCleared;
            SaveData.Save();
        }
    }
}
