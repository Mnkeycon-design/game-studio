// Spice Caravan - the game loop.
// Run = up to 8 towns. Each town: reach the coin target within a few cooks.
// Each cook: roll 5 spice dice, hold & reroll twice, then cook the best dish.
// Between towns: maybe a bandit raid (wheel, blocked by guard camels), then the bazaar.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SpiceCaravan
{
    public class GameController : MonoBehaviour
    {
        public GameAssets assets;
        public UIRefs ui;
        public Juice juice;
        public AudioManager audioManager;

        enum Phase { Title, Cooking, Busy, Overlay }
        Phase phase = Phase.Title;

        // ---- run state ----
        int town, cooksLeft, rerollsLeft, cookedThisTown, gold, guards, runScore, cookPenaltyNextTown;
        readonly List<CardId> cards = new List<CardId>();
        readonly int[] faces = new int[GameData.DiceCount];
        readonly CardId[] offerIds = new CardId[3];
        bool victory;

        // =====================================================================================
        void Awake()
        {
            if (assets == null) assets = Resources.Load<GameAssets>("SpiceCaravanAssets");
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
            for (int i = 0; i < ui.dice.Length; i++)
            {
                ui.dice[i].Init(assets, OnDieTapped);
                faces[i] = (i + 1) % 6;
                ui.dice[i].SetFace(faces[i]);
            }
            foreach (var g in AllOverlays()) { g.gameObject.SetActive(false); g.alpha = 0; }
            RefreshMuteLabel();
            ShowTitle();
        }

        IEnumerable<CanvasGroup> AllOverlays()
        {
            yield return ui.title; yield return ui.townClear; yield return ui.raid; yield return ui.bazaar;
            yield return ui.gameOver; yield return ui.recipeBook; yield return ui.tooltip; yield return ui.tutorial;
        }

        void Update()
        {
            float t = Time.unscaledTime;
            // Idle life: the logo breathes on the title, the Cook button pulses when it's the only move left.
            if (phase == Phase.Title && ui.logo) ui.logo.localScale = Vector3.one * (1f + Mathf.Sin(t * 2.2f) * 0.025f);
            if (ui.cookBtn)
            {
                bool pulse = phase == Phase.Cooking && rerollsLeft == 0;
                ui.cookBtn.transform.localScale = pulse ? Vector3.one * (1f + Mathf.Sin(t * 6f) * 0.04f) : Vector3.one;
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
            Wire(ui.bookBtn, ShowRecipeBook);
            Wire(ui.bookClose, () => HideOverlay(ui.recipeBook));
            Wire(ui.muteBtn, () => { audioManager?.ToggleMute(); RefreshMuteLabel(); });
            Wire(ui.rerollBtn, OnReroll, false);
            Wire(ui.cookBtn, OnCook, false);
            Wire(ui.clearContinue, AfterTownCleared);
            Wire(ui.spinBtn, OnSpin);
            Wire(ui.raidContinue, () => { HideOverlay(ui.raid); ShowBazaar(); });
            Wire(ui.guardBuy, OnBuyGuard, false);
            Wire(ui.leaveBtn, OnLeaveBazaar);
            Wire(ui.retryBtn, () => { HideOverlay(ui.gameOver); StartRun(); });
            Wire(ui.menuBtn, () => { HideOverlay(ui.gameOver); ShowTitle(); });
            Wire(ui.tipClose, () => HideOverlay(ui.tooltip));
            Wire(ui.tutBtn, () =>
            {
                SaveData.TutorialSeen = true; SaveData.Save();
                HideOverlay(ui.tutorial);
                BeginTown(0);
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

        // ------------------------------------------------------------------------------ title
        void ShowTitle()
        {
            phase = Phase.Title;
            int bestTown = SaveData.BestTown;
            string furthest = bestTown > 0 ? "  -  furthest: " + GameData.Towns[Mathf.Clamp(bestTown - 1, 0, GameData.Towns.Length - 1)].name : "";
            ui.bestText.text = "Best: " + SaveData.BestScore + " coins" + furthest;
            ui.recipesText.text = "Recipes found: " + SaveData.RecipesFound() + " / " + GameData.Dishes.Length;
            ShowOverlay(ui.title);
        }

        void ShowRecipeBook()
        {
            for (int i = 0; i < GameData.Dishes.Length; i++)
            {
                int n = SaveData.DishCount((Dish)i);
                ui.bookBowls[i].sprite = n > 0 ? assets.bowl : assets.bowlEmpty;
                ui.bookNames[i].text = n > 0 ? GameData.Dishes[i].name : "???";
                ui.bookCounts[i].text = GameData.Dishes[i].rule + (n > 0 ? "\nCooked " + n + "x" : "");
            }
            ShowOverlay(ui.recipeBook);
        }

        // ------------------------------------------------------------------------------ run flow
        void StartRun()
        {
            HideOverlay(ui.title);
            gold = GameData.StartGold;
            guards = 0;
            runScore = 0;
            cookPenaltyNextTown = 0;
            victory = false;
            cards.Clear();
            RefreshOwnedCards();
            SaveData.RunsPlayed++;
            SaveData.Save();
            if (!SaveData.TutorialSeen) { phase = Phase.Overlay; ShowOverlay(ui.tutorial); }
            else BeginTown(0);
        }

        void BeginTown(int t)
        {
            town = t;
            cooksLeft = Mathf.Max(1, GameData.CooksPerTown + Count(CardId.NightMarket) - cookPenaltyNextTown);
            cookPenaltyNextTown = 0;
            cookedThisTown = 0;
            RefreshHud();
            SetProgress(0f, true);
            juice.FloatText("Welcome to " + GameData.Towns[t].name + "!", ui.dishPanel.position, GameData.Gold, 64);
            StartCoroutine(NewCook());
        }

        int Count(CardId id) { int n = 0; foreach (var c in cards) if (c == id) n++; return n; }

        IEnumerator NewCook()
        {
            phase = Phase.Busy;
            rerollsLeft = GameData.RerollsPerCook + Count(CardId.OasisWell);
            foreach (var d in ui.dice) { d.SetHeld(false); d.SetDim(false); }
            RefreshHud();
            yield return RollDice(true);
            phase = Phase.Cooking;
            RefreshHud();
        }

        IEnumerator RollDice(bool all)
        {
            Sfx(assets.roll);
            AudioManager.Haptic();
            var routines = new List<Coroutine>();
            for (int i = 0; i < ui.dice.Length; i++)
            {
                var d = ui.dice[i];
                if (!all && d.Held) continue;
                faces[i] = Random.Range(0, 6);
                d.SetDim(false);
                routines.Add(StartCoroutine(d.Roll(faces[i], 0.45f + i * 0.06f)));
            }
            foreach (var r in routines) yield return r;
            UpdatePreview();
        }

        /// <summary>Shows which dish the current dice make (before cards), and dims dice that don't count.</summary>
        void UpdatePreview()
        {
            var scoring = new bool[GameData.DiceCount];
            Dish dish = ScoreCalculator.Evaluate(faces, scoring);
            DishDef def = GameData.Dishes[(int)dish];
            int coins = def.baseCoins;
            for (int i = 0; i < faces.Length; i++)
            {
                if (scoring[i]) coins += GameData.SpiceValue(faces[i]);
                ui.dice[i].SetDim(!scoring[i]);
            }
            if (ui.dishName.text != def.name) juice.Pop(ui.dishName.transform, 1.15f, 0.2f);
            ui.dishName.text = def.name;
            ui.dishRule.text = def.rule;
            ui.coinsText.text = coins.ToString();
            ui.multText.text = def.baseMult.ToString();
        }

        // ------------------------------------------------------------------------------ input
        void OnDieTapped(DieView d)
        {
            if (phase != Phase.Cooking) return;
            if (rerollsLeft <= 0) { ui.hintText.text = "No rerolls left - tap COOK!"; juice.Pop(ui.cookBtn.transform); return; }
            d.SetHeld(!d.Held);
            Sfx(assets.hold, 0.8f);
            RefreshHud();
        }

        void OnReroll()
        {
            if (phase != Phase.Cooking) return;
            if (rerollsLeft <= 0) { juice.Wiggle(ui.rerollBtn.transform); return; }
            bool anyFree = false;
            foreach (var d in ui.dice) if (!d.Held) anyFree = true;
            if (!anyFree) { ui.hintText.text = "Release a die to reroll it"; juice.Wiggle(ui.rerollBtn.transform); return; }
            Sfx(assets.click, 0.7f);
            rerollsLeft--;
            StartCoroutine(RerollRoutine());
        }

        IEnumerator RerollRoutine()
        {
            phase = Phase.Busy;
            RefreshHud();
            yield return RollDice(false);
            phase = Phase.Cooking;
            if (rerollsLeft == 0) foreach (var d in ui.dice) d.SetHeld(false, true);
            RefreshHud();
        }

        void OnCook()
        {
            if (phase != Phase.Cooking) return;
            StartCoroutine(CookRoutine());
        }

        // ------------------------------------------------------------------------------ the cook (scoring show)
        IEnumerator CookRoutine()
        {
            phase = Phase.Busy;
            var ctx = new CookContext { rerollsLeft = rerollsLeft, lastCookInTown = cooksLeft == 1 };
            ScoreResult r = ScoreCalculator.Score(faces, cards, ctx);
            cooksLeft--;
            foreach (var d in ui.dice) d.SetHeld(false, true);
            RefreshHud();

            DishDef def = GameData.Dishes[(int)r.dish];
            Sfx(assets.cook);
            AudioManager.Haptic(true);
            ui.dishName.text = def.name;
            ui.dishRule.text = def.rule;
            juice.Pop(ui.dishPanel, 1.06f, 0.25f);
            int coins = r.baseCoins;
            float mult = r.baseMult;
            ui.coinsText.text = coins.ToString();
            ui.multText.text = FormatMult(mult);
            for (int i = 0; i < faces.Length; i++) ui.dice[i].SetDim(!r.scoring[i]);
            yield return Ease.Wait(0.3f);

            // 1. Each scoring die adds its value.
            float pitch = 1f;
            for (int i = 0; i < faces.Length; i++)
            {
                if (!r.scoring[i]) continue;
                int v = GameData.SpiceValue(faces[i]);
                coins += v;
                ui.coinsText.text = coins.ToString();
                juice.Pop(ui.dice[i].body, 1.25f, 0.2f);
                juice.Pop(ui.coinsText.transform, 1.2f, 0.15f);
                juice.FloatText("+" + v, ui.dice[i].transform.position + Vector3.up * 110f * ui.canvas.transform.lossyScale.y, GameData.SpiceColors[faces[i]], 60);
                juice.Burst(ui.dice[i].transform.position, 8, GameData.SpiceColors[faces[i]]);
                if (audioManager) audioManager.PlayPitched(assets.tick, pitch, 0.8f);
                pitch += 0.08f;
                yield return Ease.Wait(0.16f);
            }

            // 2. Caravan cards fire in order.
            foreach (var trig in r.triggers)
            {
                coins += trig.addCoins;
                mult = (mult + trig.addMult) * trig.mulMult;
                var cv = ui.ownedCards[trig.cardSlot];
                juice.Wiggle(cv.transform, 12f, 0.4f);
                juice.Pop(cv.transform, 1.18f, 0.2f);
                Color col = trig.addCoins > 0 ? (Color)GameData.Teal : (Color)GameData.ChiliCol;
                juice.FloatText(trig.label, cv.transform.position + Vector3.up * 150f * ui.canvas.transform.lossyScale.y, col, 46);
                ui.coinsText.text = coins.ToString();
                ui.multText.text = FormatMult(mult);
                juice.Pop(trig.addCoins > 0 ? ui.coinsText.transform : ui.multText.transform, 1.25f, 0.18f);
                Sfx(assets.cardSfx, 0.8f);
                yield return Ease.Wait(0.32f);
            }

            // 3. The total slams in.
            int total = r.Total;
            ui.bigScore.gameObject.SetActive(true);
            ui.bigScore.text = total.ToString();
            var bs = ui.bigScore.rectTransform;
            yield return Ease.Tween(0.3f, k => bs.localScale = Vector3.one * Mathf.LerpUnclamped(2.2f, 1f, k), Ease.OutBack);
            float strength = Mathf.Clamp01(total / (float)GameData.Towns[town].target) * 1.2f + 0.3f;
            juice.ScreenShake(strength, 0.3f);
            juice.Burst(bs.position, 26, GameData.Gold, true, 650f);
            Sfx(assets.coinSfx);
            AudioManager.Haptic(true);
            if (SaveData.RecordDish(r.dish))
            {
                yield return Ease.Wait(0.2f);
                juice.Flash(GameData.Gold);
                Sfx(assets.levelUp);
                juice.FloatText("New recipe: " + def.name + "!", ui.dishPanel.position + Vector3.down * 160f * ui.canvas.transform.lossyScale.y, Color.white, 52);
            }
            yield return Ease.Wait(0.45f);

            // 4. Coins fly into the town's pot (progress bar).
            int coinsToFly = Mathf.Clamp(total / 25, 4, 16);
            int arrived = 0;
            juice.FlyCoins(bs.position, ui.progressBar.position, coinsToFly, () =>
            {
                arrived++;
                if (audioManager) audioManager.PlayPitched(assets.tick, 1f + arrived * 0.04f, 0.5f);
            });
            int before = cookedThisTown;
            cookedThisTown += total;
            runScore += total;
            int target = GameData.Towns[town].target;
            yield return Ease.Tween(0.7f, k =>
            {
                int shown = Mathf.RoundToInt(Mathf.Lerp(before, cookedThisTown, k));
                ui.progressText.text = shown + " / " + target;
                SetProgress(Mathf.Lerp(before, cookedThisTown, k) / target, true);
            });
            juice.Pop(ui.progressBar, 1.05f, 0.2f);
            ui.bigScore.gameObject.SetActive(false);
            foreach (var d in ui.dice) d.SetDim(false);
            RefreshHud();
            yield return Ease.Wait(0.2f);

            // 5. What next?
            if (cookedThisTown >= target) TownCleared();
            else if (cooksLeft <= 0) GameOver();
            else StartCoroutine(NewCook());
        }

        static string FormatMult(float m) => (Mathf.Abs(m - Mathf.Round(m)) < 0.01f) ? Mathf.RoundToInt(m).ToString() : m.ToString("0.#");

        // ------------------------------------------------------------------------------ town cleared
        void TownCleared()
        {
            phase = Phase.Overlay;
            int target = GameData.Towns[town].target;
            bool lastTown = town == GameData.Towns.Length - 1;
            SaveProgress(town + 1);

            int baseGold = GameData.TownGoldBase;
            int unusedGold = cooksLeft * GameData.GoldPerUnusedCook;
            int overkill = Mathf.Clamp(Mathf.FloorToInt(((float)cookedThisTown / target - 1f) / 0.25f), 0, 4);
            int purse = Count(CardId.SilkPurse) * 4;
            int earned = baseGold + unusedGold + overkill + purse;
            gold += earned;

            Sfx(lastTown ? assets.win : assets.levelUp);
            juice.Flash(GameData.Gold);
            juice.Burst(ui.dishPanel.position, 40, GameData.SaffronCol, true, 800f);
            juice.FlyCoins(ui.dishPanel.position, ui.goldIcon.position, Mathf.Min(earned, 12), () => Sfx(assets.tick, 0.4f));

            if (lastTown)
            {
                victory = true;
                GameOver();
                return;
            }
            ui.clearTitle.text = GameData.Towns[town].name + " is fed!";
            string body = "Cooked " + cookedThisTown + " / " + target + "\n\n" +
                          "Town reward: +" + baseGold + " gold\n" +
                          (unusedGold > 0 ? "Unused cooks: +" + unusedGold + " gold\n" : "") +
                          (overkill > 0 ? "Generous portions: +" + overkill + " gold\n" : "") +
                          (purse > 0 ? "Silk Purse: +" + purse + " gold\n" : "");
            ui.clearBody.text = body;
            RefreshHud();
            ShowOverlay(ui.townClear);
        }

        void AfterTownCleared()
        {
            HideOverlay(ui.townClear);
            if (Random.value < GameData.RaidChance(town)) ShowRaid();
            else ShowBazaar();
        }

        // ------------------------------------------------------------------------------ raid
        void ShowRaid()
        {
            phase = Phase.Overlay;
            bool guarded = guards > 0;
            ui.raidTitle.text = "Bandits on the road!";
            ui.raidResult.text = guarded ? "" : "Spin the wheel to see what they take...";
            ui.wheelGroup.gameObject.SetActive(!guarded);
            ui.spinBtn.gameObject.SetActive(!guarded);
            ui.raidContinue.gameObject.SetActive(false);
            ui.guardCamel.gameObject.SetActive(guarded);
            ShowOverlay(ui.raid);
            Sfx(assets.banditSfx);
            AudioManager.Haptic(true);
            StartCoroutine(SlideIn(ui.bandit, -700f));
            if (guarded) StartCoroutine(GuardRoutine());
        }

        IEnumerator SlideIn(RectTransform rt, float fromX)
        {
            Vector2 end = rt.anchoredPosition;
            if (Mathf.Abs(end.x) > 600f) end.x = -200f; // reset if a previous chase moved it away
            rt.anchoredPosition = new Vector2(fromX, end.y);
            yield return Ease.Tween(0.4f, k => rt.anchoredPosition = new Vector2(Mathf.LerpUnclamped(fromX, end.x, k), end.y), Ease.OutBack);
        }

        IEnumerator GuardRoutine()
        {
            guards--;
            RefreshHud();
            yield return SlideIn(ui.guardCamel, 900f);
            yield return Ease.Wait(0.3f);
            Sfx(assets.guard);
            juice.ScreenShake(0.6f, 0.2f);
            juice.Burst(ui.bandit.position, 20, new Color32(233, 184, 114, 255), false, 500f);
            // bandit runs off to the left
            Vector2 p = ui.bandit.anchoredPosition;
            yield return Ease.Tween(0.45f, k => ui.bandit.anchoredPosition = new Vector2(Mathf.Lerp(p.x, -900f, k), p.y + Mathf.Sin(k * Mathf.PI * 3) * 20f), Ease.InOutCubic);
            ui.bandit.anchoredPosition = p;
            ui.raidResult.text = "Your guard camel chased them off!\n(" + guards + " guard" + (guards == 1 ? "" : "s") + " left)";
            juice.Pop(ui.raidResult.transform);
            ui.raidContinue.gameObject.SetActive(true);
        }

        void OnSpin()
        {
            ui.spinBtn.gameObject.SetActive(false);
            int result = Random.Range(0, 6);
            StartCoroutine(ui.wheel.Spin(result, 3.2f, () => ApplyRaid((GameData.RaidResult)result)));
        }

        void ApplyRaid(GameData.RaidResult res)
        {
            string text = GameData.RaidText[(int)res];
            bool hurt = true;
            switch (res)
            {
                case GameData.RaidResult.HalfGold: gold -= gold / 2; break;
                case GameData.RaidResult.LoseThreeGold: gold = Mathf.Max(0, gold - 3); break;
                case GameData.RaidResult.LoseCard:
                    if (cards.Count == 0) { text = "They searched for caravan cards but found none!"; hurt = false; }
                    else
                    {
                        int i = Random.Range(0, cards.Count);
                        text = "The bandits stole your " + GameData.Card(cards[i]).name + "!";
                        cards.RemoveAt(i);
                        RefreshOwnedCards();
                    }
                    break;
                case GameData.RaidResult.LoseCook: cookPenaltyNextTown = 1; break;
                default: hurt = false; break;
            }
            ui.raidResult.text = text;
            juice.Pop(ui.raidResult.transform, 1.2f, 0.25f);
            if (hurt) { Sfx(assets.lose, 0.7f); juice.ScreenShake(0.8f, 0.3f); AudioManager.Haptic(true); }
            else { Sfx(assets.coinSfx); juice.Burst(ui.wheel.transform.position, 24, GameData.Teal, true); }
            RefreshHud();
            ui.raidContinue.gameObject.SetActive(true);
        }

        // ------------------------------------------------------------------------------ bazaar
        void ShowBazaar()
        {
            phase = Phase.Overlay;
            var pool = new List<CardId>();
            foreach (var def in GameData.Cards) if (!cards.Contains(def.id)) pool.Add(def.id);
            for (int i = 0; i < 3; i++)
            {
                if (pool.Count == 0) { ui.offers[i].Hide(); continue; }
                int pick = Random.Range(0, pool.Count);
                offerIds[i] = pool[pick];
                pool.RemoveAt(pick);
                int slot = i;
                ui.offers[i].Show(offerIds[i], assets, cv => OnBuyCard(slot), GameData.Card(offerIds[i]).cost);
            }
            int next = town + 1;
            ui.bazaarTitle.text = "Bazaar of " + GameData.Towns[town].name;
            ui.bazaarInfo.text = "Next: " + GameData.Towns[next].name + " - target " + GameData.Towns[next].target +
                                 "\nBandit risk on the next road: " + Mathf.RoundToInt(GameData.RaidChance(next) * 100) + "%";
            RefreshBazaar();
            ShowOverlay(ui.bazaar);
        }

        void RefreshBazaar()
        {
            ui.bazaarGold.text = "Gold: " + gold;
            for (int i = 0; i < 3; i++)
                if (ui.offers[i].gameObject.activeSelf)
                    ui.offers[i].SetAffordable(gold >= GameData.Card(offerIds[i]).cost && cards.Count < GameData.MaxCards);
            ui.guardPrice.text = guards >= GameData.MaxGuards ? "MAX" : GameData.GuardCost + " gold";
            ui.guardBuy.interactable = guards < GameData.MaxGuards;
            RefreshHud();
        }

        void OnBuyCard(int slot)
        {
            var cv = ui.offers[slot];
            CardDef def = GameData.Card(offerIds[slot]);
            if (cards.Count >= GameData.MaxCards) { juice.FloatText("Caravan is full!", cv.transform.position, GameData.ChiliCol); juice.Wiggle(cv.transform); return; }
            if (gold < def.cost) { juice.FloatText("Not enough gold", cv.transform.position, GameData.ChiliCol); juice.Wiggle(cv.transform); Sfx(assets.hold); return; }
            gold -= def.cost;
            cards.Add(def.id);
            Sfx(assets.cardSfx);
            juice.Burst(cv.transform.position, 24, GameData.Gold, true);
            juice.FloatText(def.name + "!", cv.transform.position, GameData.Teal, 48);
            StartCoroutine(BuyAnim(cv));
            RefreshOwnedCards();
            juice.Pop(ui.ownedCards[cards.Count - 1].transform, 1.3f, 0.3f);
            RefreshBazaar();
        }

        IEnumerator BuyAnim(CardView cv)
        {
            yield return Ease.Tween(0.25f, k => cv.transform.localScale = Vector3.one * (1f - k), Ease.OutCubic);
            cv.Hide();
            cv.transform.localScale = Vector3.one;
        }

        void OnBuyGuard()
        {
            if (guards >= GameData.MaxGuards) return;
            if (gold < GameData.GuardCost) { juice.FloatText("Not enough gold", ui.guardBuy.transform.position, GameData.ChiliCol); juice.Wiggle(ui.guardBuy.transform); Sfx(assets.hold); return; }
            gold -= GameData.GuardCost;
            guards++;
            Sfx(assets.guard);
            juice.Pop(ui.guardBuy.transform, 1.2f, 0.2f);
            juice.Burst(ui.guardBuy.transform.position, 18, GameData.Teal, true);
            RefreshBazaar();
        }

        void OnLeaveBazaar()
        {
            HideOverlay(ui.bazaar);
            BeginTown(town + 1);
        }

        // ------------------------------------------------------------------------------ game over / victory
        void SaveProgress(int townsCleared)
        {
            if (townsCleared > SaveData.BestTown) SaveData.BestTown = townsCleared;
            SaveData.Save();
        }

        void GameOver()
        {
            phase = Phase.Overlay;
            bool newBest = runScore > SaveData.BestScore;
            if (newBest) SaveData.BestScore = runScore;
            SaveProgress(victory ? GameData.Towns.Length : town);
            SaveData.Save();

            if (victory)
            {
                ui.goTitle.text = "You reached " + GameData.Towns[GameData.Towns.Length - 1].name + "!";
                ui.goTitle.color = GameData.Gold;
                ui.goBody.text = "Your caravan fed all " + GameData.Towns.Length + " towns of the Silk Road.\n\nCoins cooked: " + runScore + "\nCaravan cards: " + cards.Count;
            }
            else
            {
                Sfx(assets.lose);
                ui.goTitle.text = "The caravan stops in " + GameData.Towns[town].name;
                ui.goTitle.color = GameData.ChiliCol;
                ui.goBody.text = "You cooked " + cookedThisTown + " of the " + GameData.Towns[town].target + " coins it needed.\n\nTowns fed: " + town + " / " + GameData.Towns.Length + "\nCoins cooked: " + runScore;
            }
            ui.goBest.text = "Best: " + SaveData.BestScore + " coins";
            ui.newBest.gameObject.SetActive(newBest);
            ShowOverlay(ui.gameOver);
            if (newBest) StartCoroutine(NewBestRoutine());
        }

        IEnumerator NewBestRoutine()
        {
            yield return Ease.Wait(0.35f);
            juice.Pop(ui.newBest, 1.4f, 0.35f);
            juice.Burst(ui.newBest.position, 30, GameData.Gold, true, 700f);
            Sfx(assets.win);
        }

        // ------------------------------------------------------------------------------ HUD
        void RefreshHud()
        {
            if (town >= GameData.Towns.Length) return;
            ui.townName.text = GameData.Towns[town].name;
            ui.townCount.text = "Town " + (town + 1) + " of " + GameData.Towns.Length;
            ui.goldText.text = gold.ToString();
            ui.guardText.text = guards.ToString();
            ui.cooksText.text = cooksLeft.ToString();
            ui.rerollsText.text = rerollsLeft.ToString();
            ui.progressText.text = cookedThisTown + " / " + GameData.Towns[town].target;

            int free = 0;
            foreach (var d in ui.dice) if (!d.Held) free++;
            ui.rerollLabel.text = rerollsLeft > 0 ? "REROLL " + free + " (" + rerollsLeft + ")" : "NO REROLLS";
            ui.rerollBtn.interactable = phase == Phase.Cooking && rerollsLeft > 0;
            ui.cookBtn.interactable = phase == Phase.Cooking;
            ui.cookLabel.text = cooksLeft == 1 && phase == Phase.Cooking ? "LAST COOK!" : "COOK!";
            if (phase == Phase.Cooking)
                ui.hintText.text = rerollsLeft > 0 ? "Tap dice to hold them, then reroll the rest" : "Cook your dish!";
            else if (phase == Phase.Busy) ui.hintText.text = "";
        }

        void SetProgress(float f, bool instant)
        {
            f = Mathf.Clamp01(f);
            ui.progressFill.anchorMax = new Vector2(Mathf.Max(0.04f, f), 1f);
        }

        void RefreshOwnedCards()
        {
            for (int i = 0; i < ui.ownedCards.Length; i++)
            {
                if (i < cards.Count)
                {
                    int slot = i;
                    ui.ownedCards[i].Show(cards[i], assets, cv => ShowTooltip(cards[slot]));
                }
                else ui.ownedCards[i].Hide();
            }
        }

        void ShowTooltip(CardId id)
        {
            if (phase == Phase.Busy) return;
            CardDef def = GameData.Card(id);
            ui.tipTitle.text = def.name;
            ui.tipDesc.text = def.desc;
            ShowOverlay(ui.tooltip);
        }
    }
}
