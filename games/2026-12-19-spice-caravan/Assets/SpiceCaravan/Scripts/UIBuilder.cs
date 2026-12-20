// Spice Caravan - builds the whole uGUI hierarchy from code.
// The editor setup (Assets/SpiceCaravan/Editor/SpiceCaravanSetup.cs) calls Build() once and saves the result into the scene,
// and GameController calls it at runtime only if the scene has no UI (a safety net).
// Reference resolution is 1080 x 1920 portrait; CanvasScaler "Expand" keeps it all on screen.
using UnityEngine;
using UnityEngine.UI;

namespace SpiceCaravan
{
    public static class UIBuilder
    {
        static GameAssets A;
        static Font uiFont, titleFont;

        /// <summary>Unity 2022.3's built-in fallback font (Arial.ttf was renamed in 2022.2).</summary>
        public static Font FallbackFont() => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // =====================================================================================
        public static UIRefs Build(Canvas canvas, GameAssets assets)
        {
            A = assets;
            uiFont = A.uiFont ? A.uiFont : FallbackFont();
            titleFont = A.titleFont ? A.titleFont : uiFont;
            var ui = new UIRefs { canvas = canvas };
            var canvasRT = (RectTransform)canvas.transform;

            // Background fills the screen, cropping to keep its aspect.
            var bg = Img("Background", canvasRT, A.background, Color.white);
            Stretch(bg.rectTransform);
            var fitter = bg.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = 1080f / 1920f;
            bg.raycastTarget = false;

            ui.root = RT("GameRoot", canvasRT);
            Stretch(ui.root);

            BuildHud(ui);
            BuildDishPanel(ui);
            BuildBoard(ui);
            ui.dishPanel.SetAsLastSibling(); // so the big score slam draws over the card row

            // Overlays (in draw order).
            BuildTownClear(ui, canvasRT);
            BuildRaid(ui, canvasRT);
            BuildBazaar(ui, canvasRT);
            BuildGameOver(ui, canvasRT);
            BuildTitle(ui, canvasRT);
            BuildRecipeBook(ui, canvasRT);
            BuildTooltip(ui, canvasRT);
            BuildTutorial(ui, canvasRT);

            ui.fxLayer = RT("FxLayer", canvasRT);
            Stretch(ui.fxLayer);
            return ui;
        }

        // ----------------------------------------------------------------------------- HUD
        static void BuildHud(UIRefs ui)
        {
            var hud = Img("Hud", ui.root, A.panel, Color.white, true).rectTransform;
            Place(hud, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -36), new Vector2(-60, 330));

            ui.townName = Txt("TownName", hud, "Chang'an", 58, GameData.Ink, TextAnchor.MiddleLeft, true);
            Place(ui.townName.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(44, -26), new Vector2(560, 80));
            ui.townCount = Txt("TownCount", hud, "Town 1 of 8", 34, new Color32(150, 100, 60, 255), TextAnchor.MiddleLeft);
            Place(ui.townCount.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(46, -96), new Vector2(420, 46));

            ui.muteBtn = Btn("MuteBtn", hud, "SOUND\nON", GameData.Teal, 26, out ui.muteLabel);
            Place((RectTransform)ui.muteBtn.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -26), new Vector2(150, 110));

            // Progress bar toward this town's target.
            ui.progressBar = Img("ProgressBar", hud, A.panelDark, Color.white, true).rectTransform;
            Place(ui.progressBar, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(-70, 76));
            var fill = Img("Fill", ui.progressBar, A.button, GameData.SaffronCol, true);
            ui.progressFill = fill.rectTransform;
            ui.progressFill.anchorMin = new Vector2(0, 0); ui.progressFill.anchorMax = new Vector2(0.02f, 1);
            ui.progressFill.offsetMin = new Vector2(8, 8); ui.progressFill.offsetMax = new Vector2(-8, -8);
            ui.progressText = Txt("ProgressText", ui.progressBar, "0 / 300", 36, Color.white, TextAnchor.MiddleCenter);
            Stretch(ui.progressText.rectTransform);
            Outlined(ui.progressText);

            // Stat chips: gold, guards, cooks, rerolls.
            float y = -252, w = 230, x0 = 36;
            ui.goldText = Chip(hud, "Gold", A.coin, new Vector2(x0, y), w, out ui.goldIcon);
            ui.guardText = Chip(hud, "Guards", A.camelGuard, new Vector2(x0 + w + 8, y), w, out ui.guardIcon);
            RectTransform dummy;
            ui.cooksText = Chip(hud, "Cooks", A.bowl, new Vector2(x0 + (w + 8) * 2, y), w, out dummy);
            ui.rerollsText = Chip(hud, "Rerolls", A.dieBlank, new Vector2(x0 + (w + 8) * 3, y), w, out dummy);
        }

        static Text Chip(RectTransform parent, string name, Sprite icon, Vector2 pos, float width, out RectTransform iconRT)
        {
            var chip = Img(name + "Chip", parent, A.panelDark, Color.white, true).rectTransform;
            Place(chip, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 0.5f), pos, new Vector2(width, 96));
            var ic = Img("Icon", chip, icon, Color.white);
            ic.preserveAspect = true;
            iconRT = ic.rectTransform;
            Place(iconRT, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(70, 70));
            var t = Txt("Value", chip, "0", 40, Color.white, TextAnchor.MiddleLeft);
            Place(t.rectTransform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0, 0.5f), new Vector2(94, 0), new Vector2(-100, 0));
            t.rectTransform.offsetMin = new Vector2(92, 0); t.rectTransform.offsetMax = new Vector2(-10, 0);
            return t;
        }

        // ----------------------------------------------------------------------------- dish panel
        static void BuildDishPanel(UIRefs ui)
        {
            var p = Img("DishPanel", ui.root, A.panelDark, Color.white, true).rectTransform;
            ui.dishPanel = p;
            Place(p, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -396), new Vector2(960, 270));
            ui.dishName = Txt("DishName", p, "Roll the dice!", 60, GameData.Gold, TextAnchor.MiddleCenter, true);
            Place(ui.dishName.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -18), new Vector2(-40, 80));
            Outlined(ui.dishName);
            ui.dishRule = Txt("DishRule", p, "", 30, new Color32(200, 205, 235, 255), TextAnchor.MiddleCenter);
            Place(ui.dishRule.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -96), new Vector2(-40, 44));

            var coinsBox = Img("CoinsBox", p, A.button, GameData.Teal, true).rectTransform;
            Place(coinsBox, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(1, 0), new Vector2(-50, 26), new Vector2(330, 110));
            ui.coinsText = Txt("Coins", coinsBox, "0", 54, Color.white, TextAnchor.MiddleCenter);
            Stretch(ui.coinsText.rectTransform); Outlined(ui.coinsText);
            var x = Txt("Times", p, "x", 64, GameData.Gold, TextAnchor.MiddleCenter, true);
            Place(x.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(100, 100));
            var multBox = Img("MultBox", p, A.button, GameData.ChiliCol, true).rectTransform;
            Place(multBox, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(50, 26), new Vector2(330, 110));
            ui.multText = Txt("Mult", multBox, "0", 54, Color.white, TextAnchor.MiddleCenter);
            Stretch(ui.multText.rectTransform); Outlined(ui.multText);

            ui.bigScore = Txt("BigScore", p, "", 120, GameData.Gold, TextAnchor.MiddleCenter, true);
            // Sits just under the dish panel (over the card row) so it never hides the dish name or coins x mult.
            Place(ui.bigScore.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(900, 200));
            var o = ui.bigScore.gameObject.AddComponent<Outline>(); o.effectColor = GameData.Ink; o.effectDistance = new Vector2(7, -7);
            ui.bigScore.raycastTarget = false;
            ui.bigScore.gameObject.SetActive(false);
        }

        // ----------------------------------------------------------------------------- board
        static void BuildBoard(UIRefs ui)
        {
            // Owned caravan cards (small) - tap for a tooltip.
            var row = RT("CardRow", ui.root);
            Place(row, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -700), new Vector2(960, 250));
            var label = Txt("CardRowLabel", row, "CARAVAN CARDS", 26, GameData.Cream, TextAnchor.MiddleLeft);
            Place(label.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(0, 40));
            Outlined(label);
            for (int i = 0; i < GameData.MaxCards; i++)
            {
                var c = BuildCard(row, "OwnedCard" + i, new Vector2(170, 240), false);
                Place((RectTransform)c.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(i * 197f, 0), new Vector2(170, 240));
                c.gameObject.SetActive(false);
                ui.ownedCards[i] = c;
            }

            // Dice row.
            var diceRow = RT("DiceRow", ui.root);
            Place(diceRow, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 690), new Vector2(1000, 220));
            for (int i = 0; i < GameData.DiceCount; i++)
            {
                var d = BuildDie(diceRow, "Die" + i);
                Place((RectTransform)d.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((i - 2) * 198f, 0), new Vector2(184, 184));
                ui.dice[i] = d;
            }

            ui.hintText = Txt("Hint", ui.root, "Tap dice to hold them, then reroll the rest", 36, GameData.Cream, TextAnchor.MiddleCenter);
            Place(ui.hintText.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 520), new Vector2(1000, 60));
            Outlined(ui.hintText);

            ui.rerollBtn = Btn("RerollBtn", ui.root, "REROLL (2)", GameData.Teal, 52, out ui.rerollLabel);
            Place((RectTransform)ui.rerollBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(1, 0), new Vector2(-14, 250), new Vector2(450, 180));
            ui.cookBtn = Btn("CookBtn", ui.root, "COOK!", GameData.SaffronCol, 64, out ui.cookLabel);
            Place((RectTransform)ui.cookBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(14, 250), new Vector2(450, 180));
        }

        /// <summary>A spice die: slot (button) > body (moves) > face + held ring + label.</summary>
        public static DieView BuildDie(RectTransform parent, string name)
        {
            var slot = RT(name, parent);
            var hit = slot.gameObject.AddComponent<Image>();
            hit.color = new Color(1, 1, 1, 0);   // invisible hit area so taps land even mid-animation
            var dv = slot.gameObject.AddComponent<DieView>();
            dv.button = slot.gameObject.AddComponent<Button>();
            dv.button.transition = Selectable.Transition.None;
            dv.body = RT("Body", slot);
            Stretch(dv.body);
            dv.face = Img("Face", dv.body, A.dieFaces[0], Color.white);
            Stretch(dv.face.rectTransform);
            dv.face.raycastTarget = false;
            dv.heldRing = Img("HeldRing", dv.body, A.dieHeld, Color.white);
            Stretch(dv.heldRing.rectTransform);
            dv.heldRing.rectTransform.offsetMin = new Vector2(-10, -10); dv.heldRing.rectTransform.offsetMax = new Vector2(10, 10);
            dv.heldRing.raycastTarget = false;
            dv.heldRing.enabled = false;
            dv.heldLabel = Txt("HeldLabel", dv.body, "HELD", 30, Color.white, TextAnchor.MiddleCenter);
            Place(dv.heldLabel.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 0), new Vector2(0, 4), new Vector2(180, 44));
            dv.heldLabel.color = GameData.Teal;
            var o = dv.heldLabel.gameObject.AddComponent<Outline>(); o.effectColor = Color.white; o.effectDistance = new Vector2(3, -3);
            dv.heldLabel.enabled = false;
            return dv;
        }

        /// <summary>A caravan card. Large cards show description and price.</summary>
        public static CardView BuildCard(RectTransform parent, string name, Vector2 size, bool large)
        {
            var root = RT(name, parent);
            root.sizeDelta = size;
            var cv = root.gameObject.AddComponent<CardView>();
            cv.group = root.gameObject.AddComponent<CanvasGroup>();
            cv.frame = root.gameObject.AddComponent<Image>();
            cv.frame.sprite = A.card;
            cv.button = root.gameObject.AddComponent<Button>();
            cv.button.transition = Selectable.Transition.None;

            float k = size.x / 300f;
            cv.icon = Img("Icon", root, null, Color.white);
            cv.icon.preserveAspect = true;
            cv.icon.raycastTarget = false;
            Place(cv.icon.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -62 * k), new Vector2(160 * k, 160 * k));
            cv.title = Txt("Title", root, "Card", large ? 34 : 24, GameData.Ink, TextAnchor.MiddleCenter, large);
            Place(cv.title.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -228 * k), new Vector2(-24 * k, large ? 52 : 60));
            if (large)
            {
                cv.desc = Txt("Desc", root, "", 26, new Color32(110, 70, 40, 255), TextAnchor.UpperCenter);
                Place(cv.desc.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -278), new Vector2(-40, 70));
                var tag = Img("PriceTag", root, A.button, GameData.Gold, true).rectTransform;
                Place(tag, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(190, 62));
                cv.price = Txt("Price", tag, "5 gold", 32, GameData.Ink, TextAnchor.MiddleCenter);
                Stretch(cv.price.rectTransform);
                cv.price.raycastTarget = false;
            }
            return cv;
        }

        // ----------------------------------------------------------------------------- overlays
        static CanvasGroup Overlay(string name, RectTransform parent, out RectTransform panel, Vector2 panelSize, bool dark = true)
        {
            var root = RT(name, parent);
            Stretch(root);
            var dim = root.gameObject.AddComponent<Image>();
            dim.color = new Color(0.08f, 0.05f, 0.12f, 0.72f);
            var g = root.gameObject.AddComponent<CanvasGroup>();
            panel = Img("Panel", root, dark ? A.panelDark : A.panel, Color.white, true).rectTransform;
            Place(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, panelSize);
            root.gameObject.SetActive(false);
            return g;
        }

        static void BuildTitle(UIRefs ui, RectTransform parent)
        {
            var root = RT("Title", parent);
            Stretch(root);
            var dim = root.gameObject.AddComponent<Image>();
            dim.color = new Color(0.12f, 0.08f, 0.2f, 0.35f);
            ui.title = root.gameObject.AddComponent<CanvasGroup>();

            var logo = Img("Logo", root, A.logo, Color.white);
            logo.preserveAspect = true;
            ui.logo = logo.rectTransform;
            Place(ui.logo, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -170), new Vector2(940, 400));
            var camel = Img("TitleCamel", root, A.camel, Color.white);
            camel.preserveAspect = true;
            Place(camel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-120, 60), new Vector2(520, 430));
            var die = Img("TitleDie", root, A.dieFaces[5], Color.white);
            Place(die.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(250, -40), new Vector2(240, 240));
            die.rectTransform.localRotation = Quaternion.Euler(0, 0, -12);
            var tag = Txt("Tagline", root, "Roll spices. Cook dishes. Cross the Silk Road.", 38, GameData.Cream, TextAnchor.MiddleCenter);
            Place(tag.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -570), new Vector2(1000, 60));
            Outlined(tag);

            Text l;
            ui.playBtn = Btn("PlayBtn", root, "PLAY", GameData.SaffronCol, 80, out l);
            Place((RectTransform)ui.playBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 470), new Vector2(560, 200));
            ui.bookBtn = Btn("BookBtn", root, "RECIPE BOOK", GameData.Teal, 44, out l);
            Place((RectTransform)ui.bookBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 300), new Vector2(560, 140));
            ui.bestText = Txt("Best", root, "Best: 0", 40, GameData.Gold, TextAnchor.MiddleCenter, true);
            Place(ui.bestText.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 205), new Vector2(1000, 60));
            Outlined(ui.bestText);
            ui.recipesText = Txt("Recipes", root, "Recipes found: 0 / 8", 32, GameData.Cream, TextAnchor.MiddleCenter);
            Place(ui.recipesText.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 150), new Vector2(1000, 50));
            Outlined(ui.recipesText);
        }

        static void BuildTownClear(UIRefs ui, RectTransform parent)
        {
            RectTransform p;
            ui.townClear = Overlay("TownClear", parent, out p, new Vector2(900, 760));
            var bowl = Img("Bowl", p, A.bowl, Color.white); bowl.preserveAspect = true;
            Place(bowl.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(260, 210));
            ui.clearTitle = Txt("Title", p, "Chang'an is fed!", 62, GameData.Gold, TextAnchor.MiddleCenter, true);
            Place(ui.clearTitle.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -130), new Vector2(-60, 90));
            Outlined(ui.clearTitle);
            ui.clearBody = Txt("Body", p, "", 38, Color.white, TextAnchor.UpperCenter);
            Place(ui.clearBody.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -240), new Vector2(-80, 300));
            Text l;
            ui.clearContinue = Btn("Continue", p, "HIT THE ROAD", GameData.SaffronCol, 48, out l);
            Place((RectTransform)ui.clearContinue.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 50), new Vector2(560, 150));
        }

        static void BuildRaid(UIRefs ui, RectTransform parent)
        {
            RectTransform p;
            ui.raid = Overlay("Raid", parent, out p, new Vector2(980, 1500));
            ui.raidTitle = Txt("Title", p, "Bandits on the road!", 60, GameData.ChiliCol, TextAnchor.MiddleCenter, true);
            Place(ui.raidTitle.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(-60, 90));
            var o = ui.raidTitle.gameObject.AddComponent<Outline>(); o.effectColor = Color.white; o.effectDistance = new Vector2(3, -3);

            var bandit = Img("Bandit", p, A.bandit, Color.white); bandit.preserveAspect = true;
            ui.bandit = bandit.rectTransform;
            Place(ui.bandit, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-200, -140), new Vector2(250, 300));
            var guard = Img("GuardCamel", p, A.camelGuard, Color.white); guard.preserveAspect = true;
            ui.guardCamel = guard.rectTransform;
            Place(ui.guardCamel, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(180, -150), new Vector2(340, 290));

            ui.wheelGroup = RT("WheelGroup", p);
            Place(ui.wheelGroup, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(720, 800));
            ui.wheel = ui.wheelGroup.gameObject.AddComponent<RaidWheel>();
            var w = Img("Wheel", ui.wheelGroup, A.wheel, Color.white);
            ui.wheel.wheel = w.rectTransform;
            Place(w.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -30), new Vector2(700, 700));
            var ptr = Img("Pointer", ui.wheelGroup, A.wheelPointer, Color.white); ptr.preserveAspect = true;
            ui.wheel.pointer = ptr.rectTransform;
            Place(ptr.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 0.85f), new Vector2(0, -40), new Vector2(110, 140));

            ui.raidResult = Txt("Result", p, "", 40, Color.white, TextAnchor.MiddleCenter);
            Place(ui.raidResult.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 230), new Vector2(-80, 120));
            Text l;
            ui.spinBtn = Btn("SpinBtn", p, "SPIN!", GameData.ChiliCol, 60, out l);
            Place((RectTransform)ui.spinBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(500, 160));
            ui.raidContinue = Btn("Continue", p, "ON TO THE BAZAAR", GameData.SaffronCol, 44, out l);
            Place((RectTransform)ui.raidContinue.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(620, 160));
        }

        static void BuildBazaar(UIRefs ui, RectTransform parent)
        {
            RectTransform p;
            ui.bazaar = Overlay("Bazaar", parent, out p, new Vector2(1020, 1460), false);
            ui.bazaarTitle = Txt("Title", p, "Bazaar", 62, GameData.ChiliCol, TextAnchor.MiddleCenter, true);
            Place(ui.bazaarTitle.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(-60, 90));
            ui.bazaarGold = Txt("Gold", p, "Gold: 0", 44, GameData.Ink, TextAnchor.MiddleCenter, true);
            Place(ui.bazaarGold.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -130), new Vector2(-60, 60));
            for (int i = 0; i < 3; i++)
            {
                var c = BuildCard(p, "Offer" + i, new Vector2(300, 430), true);
                Place((RectTransform)c.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2((i - 1) * 318f, -210), new Vector2(300, 430));
                ui.offers[i] = c;
            }
            var guardRow = Img("GuardOffer", p, A.panelDark, Color.white, true).rectTransform;
            Place(guardRow, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -680), new Vector2(940, 230));
            var gimg = Img("Camel", guardRow, A.camelGuard, Color.white); gimg.preserveAspect = true;
            Place(gimg.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(230, 200));
            var gtxt = Txt("Text", guardRow, "Guard Camel\nStops one bandit raid", 34, Color.white, TextAnchor.MiddleLeft);
            Place(gtxt.rectTransform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0, 0.5f), Vector2.zero, Vector2.zero);
            gtxt.rectTransform.offsetMin = new Vector2(260, 10); gtxt.rectTransform.offsetMax = new Vector2(-270, -10);
            ui.guardBuy = Btn("BuyGuard", guardRow, "4 gold", GameData.Gold, 40, out ui.guardPrice);
            ui.guardPrice.color = GameData.Ink;
            Place((RectTransform)ui.guardBuy.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-24, 0), new Vector2(240, 130));

            ui.bazaarInfo = Txt("Info", p, "", 34, GameData.Ink, TextAnchor.MiddleCenter);
            Place(ui.bazaarInfo.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 250), new Vector2(-80, 160));
            Text l;
            ui.leaveBtn = Btn("Leave", p, "RIDE ON", GameData.SaffronCol, 56, out l);
            Place((RectTransform)ui.leaveBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(560, 160));
        }

        static void BuildGameOver(UIRefs ui, RectTransform parent)
        {
            RectTransform p;
            ui.gameOver = Overlay("GameOver", parent, out p, new Vector2(920, 1000));
            ui.goTitle = Txt("Title", p, "Out of coin!", 66, GameData.ChiliCol, TextAnchor.MiddleCenter, true);
            Place(ui.goTitle.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -50), new Vector2(-60, 100));
            var o = ui.goTitle.gameObject.AddComponent<Outline>(); o.effectColor = Color.white; o.effectDistance = new Vector2(3, -3);
            ui.goBody = Txt("Body", p, "", 40, Color.white, TextAnchor.UpperCenter);
            Place(ui.goBody.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -180), new Vector2(-80, 300));
            ui.goBest = Txt("Best", p, "", 40, GameData.Gold, TextAnchor.MiddleCenter, true);
            Place(ui.goBest.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -500), new Vector2(-80, 60));
            var nb = Img("NewBest", p, A.button, GameData.ChiliCol, true);
            ui.newBest = nb.rectTransform;
            Place(ui.newBest, new Vector2(1, 1), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-110, -30), new Vector2(260, 90));
            ui.newBest.localRotation = Quaternion.Euler(0, 0, -14);
            var nbt = Txt("Label", ui.newBest, "NEW BEST!", 36, Color.white, TextAnchor.MiddleCenter, true);
            Stretch(nbt.rectTransform);
            Text l;
            ui.retryBtn = Btn("Retry", p, "RIDE AGAIN", GameData.SaffronCol, 56, out l);
            Place((RectTransform)ui.retryBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 220), new Vector2(560, 160));
            ui.menuBtn = Btn("Menu", p, "MENU", GameData.Teal, 44, out l);
            Place((RectTransform)ui.menuBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(400, 130));
        }

        static void BuildRecipeBook(UIRefs ui, RectTransform parent)
        {
            RectTransform p;
            ui.recipeBook = Overlay("RecipeBook", parent, out p, new Vector2(1000, 1600), false);
            var t = Txt("Title", p, "Recipe Book", 64, GameData.ChiliCol, TextAnchor.MiddleCenter, true);
            Place(t.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(-60, 90));
            for (int i = 0; i < 8; i++)
            {
                int col = i % 2, rowI = i / 2;
                var cell = RT("Dish" + i, p);
                Place(cell, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(col == 0 ? -225 : 225, -150 - rowI * 300), new Vector2(430, 290));
                ui.bookBowls[i] = Img("Bowl", cell, A.bowlEmpty, Color.white);
                ui.bookBowls[i].preserveAspect = true;
                Place(ui.bookBowls[i].rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(200, 160));
                ui.bookNames[i] = Txt("Name", cell, GameData.Dishes[i].name, 32, GameData.Ink, TextAnchor.MiddleCenter, true);
                Place(ui.bookNames[i].rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -160), new Vector2(0, 50));
                ui.bookCounts[i] = Txt("Count", cell, "", 26, new Color32(130, 90, 60, 255), TextAnchor.MiddleCenter);
                Place(ui.bookCounts[i].rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -208), new Vector2(0, 70));
            }
            Text l;
            ui.bookClose = Btn("Close", p, "CLOSE", GameData.Teal, 48, out l);
            Place((RectTransform)ui.bookClose.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 50), new Vector2(420, 140));
        }

        static void BuildTooltip(UIRefs ui, RectTransform parent)
        {
            RectTransform p;
            ui.tooltip = Overlay("Tooltip", parent, out p, new Vector2(760, 380), false);
            ui.tipClose = p.parent.gameObject.AddComponent<Button>();
            ui.tipClose.transition = Selectable.Transition.None;
            ui.tipTitle = Txt("Title", p, "", 52, GameData.ChiliCol, TextAnchor.MiddleCenter, true);
            Place(ui.tipTitle.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(-60, 80));
            ui.tipDesc = Txt("Desc", p, "", 40, GameData.Ink, TextAnchor.MiddleCenter);
            Place(ui.tipDesc.rectTransform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -30), new Vector2(-80, -160));
            var hint = Txt("TapHint", p, "tap anywhere to close", 26, new Color32(150, 110, 80, 255), TextAnchor.MiddleCenter);
            Place(hint.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(0, 40));
        }

        static void BuildTutorial(UIRefs ui, RectTransform parent)
        {
            RectTransform p;
            ui.tutorial = Overlay("Tutorial", parent, out p, new Vector2(900, 900), false);
            ui.tutBtn = p.parent.gameObject.AddComponent<Button>();
            ui.tutBtn.transition = Selectable.Transition.None;
            var t = Txt("Title", p, "How to cook", 60, GameData.ChiliCol, TextAnchor.MiddleCenter, true);
            Place(t.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(-60, 90));
            ui.tutText = Txt("Body", p,
                "1. Tap dice to HOLD the spices you like.\n2. REROLL the rest (twice per cook).\n3. COOK to score: matching spices make better dishes.\n4. Reach the town's target before your cooks run out.\n5. Spend gold on caravan cards and guard camels.",
                36, GameData.Ink, TextAnchor.UpperLeft);
            Place(ui.tutText.rectTransform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(-100, -240));
            var hint = Txt("TapHint", p, "tap to start cooking", 30, new Color32(150, 110, 80, 255), TextAnchor.MiddleCenter);
            Place(hint.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(0, 50));
        }

        // ============================================================================= helpers
        public static RectTransform RT(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5; // UI
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.5f);
        }

        /// <summary>Anchors and sizes a RectTransform. size is sizeDelta (negative = inset when stretched).</summary>
        public static void Place(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.pivot = pivot;
            rt.sizeDelta = size; rt.anchoredPosition = pos;
        }

        public static Image Img(string name, Transform parent, Sprite sprite, Color color, bool sliced = false)
        {
            var rt = RT(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            if (sliced && sprite != null) img.type = Image.Type.Sliced;
            return img;
        }

        public static Text Txt(string name, Transform parent, string text, int size, Color color, TextAnchor align, bool title = false)
        {
            var rt = RT(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = title ? titleFont : uiFont;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = Mathf.Max(14, size / 2);
            t.resizeTextMaxSize = size;
            t.raycastTarget = false;
            return t;
        }

        static void Outlined(Text t)
        {
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = GameData.Ink;
            o.effectDistance = new Vector2(3, -3);
        }

        public static Button Btn(string name, Transform parent, string label, Color color, int fontSize, out Text labelText)
        {
            var img = Img(name, parent, A.button, color, true);
            var b = img.gameObject.AddComponent<Button>();
            var colors = b.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 1f, 1f, 1f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            colors.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.6f);
            b.colors = colors;
            b.targetGraphic = img;
            labelText = Txt("Label", img.transform, label, fontSize, Color.white, TextAnchor.MiddleCenter, true);
            Stretch(labelText.rectTransform);
            labelText.rectTransform.offsetMin = new Vector2(16, 18);
            labelText.rectTransform.offsetMax = new Vector2(-16, -8);
            Outlined(labelText);
            return b;
        }
    }
}
