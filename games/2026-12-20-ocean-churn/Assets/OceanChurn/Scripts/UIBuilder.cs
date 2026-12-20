// Ocean Churn - builds the whole uGUI hierarchy from code.
// The editor setup (Assets/OceanChurn/Editor/OceanChurnSetup.cs) calls Build() once and saves the result into the scene,
// and GameController calls it at runtime only if the scene has no UI (a safety net).
// Reference resolution is 1080 x 1920 portrait; CanvasScaler "Expand" keeps it all on screen.
using UnityEngine;
using UnityEngine.UI;

namespace OceanChurn
{
    public static class UIBuilder
    {
        static GameAssets A;
        static Font uiFont, titleFont;
        static readonly Color Cream = new Color32(250, 246, 234, 255);
        static readonly Color Soft = new Color32(196, 206, 236, 255);

        /// <summary>Unity 2022.3's built-in fallback font (Arial.ttf was renamed in 2022.2).</summary>
        public static Font FallbackFont() => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        static readonly Vector2 Top = new Vector2(0.5f, 1);
        static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);
        static readonly Vector2 Bottom = new Vector2(0.5f, 0);

        // =====================================================================================
        public static UIRefs Build(Canvas canvas, GameAssets assets)
        {
            A = assets;
            uiFont = A.uiFont ? A.uiFont : FallbackFont();
            titleFont = A.titleFont ? A.titleFont : uiFont;
            var ui = new UIRefs { canvas = canvas };
            var canvasRT = (RectTransform)canvas.transform;

            var bg = Img("Background", canvasRT, A.background, Color.white);
            Stretch(bg.rectTransform);
            var fitter = bg.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = 1080f / 1920f;
            bg.raycastTarget = false;

            ui.root = RT("GameRoot", canvasRT);
            Stretch(ui.root);

            BuildStage(ui);      // mountain + rope behind the reels
            BuildHud(ui);
            BuildHaulPanel(ui);
            BuildMachine(ui);
            BuildBoonsAndButtons(ui);
            BuildBanner(ui);
            ui.haulPanel.SetAsLastSibling(); // the big gain text draws over the stage

            BuildTideClear(ui, canvasRT);
            BuildBoonPick(ui, canvasRT);
            BuildGameOver(ui, canvasRT);
            BuildTitle(ui, canvasRT);
            BuildBook(ui, canvasRT);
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
            Place(hud, new Vector2(0, 1), new Vector2(1, 1), Top, new Vector2(0, -36), new Vector2(-60, 300));

            ui.tideName = Txt("TideName", hud, "Tide 1 of 8", 56, GameData.Ink, TextAnchor.MiddleLeft, true);
            Place(ui.tideName.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(44, -22), new Vector2(620, 74));
            ui.tideGoal = Txt("TideGoal", hud, "Raise Chandra, the Moon", 32, GameData.Teal, TextAnchor.MiddleLeft);
            Place(ui.tideGoal.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(46, -94), new Vector2(700, 44));

            ui.muteBtn = Btn("MuteBtn", hud, "SOUND\nON", GameData.Teal, 26, out ui.muteLabel);
            Place((RectTransform)ui.muteBtn.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-28, -24), new Vector2(150, 110));

            ui.progressBar = Img("ProgressBar", hud, A.panelDark, Color.white, true).rectTransform;
            Place(ui.progressBar, new Vector2(0, 1), new Vector2(1, 1), Top, new Vector2(0, -146), new Vector2(-70, 72));
            var fill = Img("Fill", ui.progressBar, A.button, GameData.Gold, true);
            ui.progressFill = fill.rectTransform;
            ui.progressFill.anchorMin = new Vector2(0, 0); ui.progressFill.anchorMax = new Vector2(0.02f, 1);
            ui.progressFill.offsetMin = new Vector2(8, 8); ui.progressFill.offsetMax = new Vector2(-8, -8);
            var drop = Img("NectarIcon", ui.progressBar, A.nectar, Color.white);
            drop.preserveAspect = true;
            Place(drop.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Mid, new Vector2(10, 4), new Vector2(84, 84));
            ui.progressText = Txt("ProgressText", ui.progressBar, "0 / 200 nectar", 34, Color.white, TextAnchor.MiddleCenter);
            Stretch(ui.progressText.rectTransform);
            Outlined(ui.progressText);

            // Chips: pulls left, venom (3 slots), shields
            float y = -248;
            ui.pullsText = Chip(hud, "Pulls", A.BoonIcon(BoonId.SteadyChurn), new Vector2(36, y), 300, out ui.pullsChip);
            ui.venomChip = Img("VenomChip", hud, A.panelDark, Color.white, true).rectTransform;
            Place(ui.venomChip, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(348, y), new Vector2(330, 96));
            var vl = Txt("Label", ui.venomChip, "POISON", 22, GameData.Toxic, TextAnchor.MiddleLeft);
            Place(vl.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(18, 0), new Vector2(110, 40));
            for (int i = 0; i < GameData.VenomLimit; i++)
            {
                ui.venomSlots[i] = Img("Slot" + i, ui.venomChip, A.venomOff, Color.white);
                ui.venomSlots[i].preserveAspect = true;
                Place(ui.venomSlots[i].rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Mid, new Vector2(160 + i * 62, 0), new Vector2(78, 78));
            }
            ui.shieldText = Chip(hud, "Shields", A.tortoise, new Vector2(690, y), 290, out ui.shieldChip);
        }

        static Text Chip(RectTransform parent, string name, Sprite icon, Vector2 pos, float width, out RectTransform chip)
        {
            chip = Img(name + "Chip", parent, A.panelDark, Color.white, true).rectTransform;
            Place(chip, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 0.5f), pos, new Vector2(width, 96));
            var ic = Img("Icon", chip, icon, Color.white);
            ic.preserveAspect = true;
            Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(12, 0), new Vector2(74, 74));
            var t = Txt("Value", chip, "0", 36, Color.white, TextAnchor.MiddleLeft);
            Place(t.rectTransform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0, 0.5f), Vector2.zero, Vector2.zero);
            t.rectTransform.offsetMin = new Vector2(96, 0); t.rectTransform.offsetMax = new Vector2(-10, 0);
            return t;
        }

        // ----------------------------------------------------------------------------- haul panel
        static void BuildHaulPanel(UIRefs ui)
        {
            var p = Img("HaulPanel", ui.root, A.panelDark, Color.white, true).rectTransform;
            ui.haulPanel = p;
            Place(p, Top, Top, Top, new Vector2(0, -352), new Vector2(980, 270));
            ui.matchLabel = Txt("MatchLabel", p, "Pull the rope to churn!", 54, GameData.Gold, TextAnchor.MiddleCenter, true);
            Place(ui.matchLabel.rectTransform, new Vector2(0, 1), new Vector2(1, 1), Top, new Vector2(0, -14), new Vector2(-40, 74));
            Outlined(ui.matchLabel);

            var coinsBox = Img("CoinsBox", p, A.button, GameData.Teal, true).rectTransform;
            Place(coinsBox, Mid, Mid, Mid, new Vector2(-250, -6), new Vector2(270, 96));
            ui.coinsText = Txt("Coins", coinsBox, "0", 50, Color.white, TextAnchor.MiddleCenter);
            Stretch(ui.coinsText.rectTransform); Outlined(ui.coinsText);
            var x = Txt("Times", p, "x", 60, GameData.Gold, TextAnchor.MiddleCenter, true);
            Place(x.rectTransform, Mid, Mid, Mid, new Vector2(-86, -2), new Vector2(60, 90));
            var multBox = Img("MultBox", p, A.button, GameData.Coral, true).rectTransform;
            Place(multBox, Mid, Mid, Mid, new Vector2(78, -6), new Vector2(270, 96));
            ui.multText = Txt("Mult", multBox, "0", 50, Color.white, TextAnchor.MiddleCenter);
            Stretch(ui.multText.rectTransform); Outlined(ui.multText);

            ui.comboBadge = Img("ComboBadge", p, A.button, GameData.LotusPink, true).rectTransform;
            Place(ui.comboBadge, Mid, Mid, Mid, new Vector2(360, -6), new Vector2(200, 120));
            var cl = Txt("ComboLabel", ui.comboBadge, "COMBO", 22, Color.white, TextAnchor.MiddleCenter);
            Place(cl.rectTransform, new Vector2(0, 1), new Vector2(1, 1), Top, new Vector2(0, -8), new Vector2(0, 32));
            Outlined(cl);
            ui.comboText = Txt("Combo", ui.comboBadge, "x1", 46, Color.white, TextAnchor.MiddleCenter, true);
            Place(ui.comboText.rectTransform, new Vector2(0, 0), new Vector2(1, 1), Mid, new Vector2(0, -12), new Vector2(0, -36));
            Outlined(ui.comboText);

            ui.haulText = Txt("Haul", p, "HAUL 0", 42, Cream, TextAnchor.MiddleCenter, true);
            Place(ui.haulText.rectTransform, new Vector2(0, 0), new Vector2(1, 0), Bottom, new Vector2(0, 14), new Vector2(-40, 60));
            Outlined(ui.haulText);

            ui.bigGain = Txt("BigGain", p, "", 120, GameData.Gold, TextAnchor.MiddleCenter, true);
            Place(ui.bigGain.rectTransform, Bottom, Bottom, Top, new Vector2(0, -6), new Vector2(900, 190));
            var o = ui.bigGain.gameObject.AddComponent<Outline>(); o.effectColor = GameData.Ink; o.effectDistance = new Vector2(7, -7);
            ui.bigGain.gameObject.SetActive(false);
        }

        // ----------------------------------------------------------------------------- stage (Mandara + Vasuki rope)
        static void BuildStage(UIRefs ui)
        {
            var m = Img("Mandara", ui.root, A.mandara, Color.white);
            m.preserveAspect = true;
            m.raycastTarget = false;
            ui.mandara = m.rectTransform;
            Place(ui.mandara, Top, Top, new Vector2(0.5f, 0.15f), new Vector2(0, -1040), new Vector2(290, 478));

            var mask = RT("RopeMask", ui.root);
            mask.gameObject.AddComponent<RectMask2D>();
            Place(mask, new Vector2(0, 1), new Vector2(1, 1), Top, new Vector2(0, -808), new Vector2(0, 80));
            var rope = Img("Rope", mask, A.rope, Color.white);
            rope.raycastTarget = false;
            ui.rope = rope.rectTransform;
            Place(ui.rope, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(-180, 0), new Vector2(1440, 80));
        }

        // ----------------------------------------------------------------------------- reels
        static void BuildMachine(UIRefs ui)
        {
            var mach = Img("Machine", ui.root, A.panelDark, Color.white, true).rectTransform;
            ui.machine = mach;
            Place(mach, Top, Top, Top, new Vector2(0, -900), new Vector2(980, 372));
            for (int i = 0; i < GameData.ReelCount; i++)
                ui.reels[i] = BuildReel(mach, "Reel" + i, new Vector2(-306 + i * 306, -2));
            var left = Img("PaylineL", mach, A.payline, Color.white);
            Place(left.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Mid, new Vector2(8, 0), new Vector2(42, 56));
            var right = Img("PaylineR", mach, A.payline, Color.white);
            Place(right.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), Mid, new Vector2(-8, 0), new Vector2(42, 56));
            right.rectTransform.localScale = new Vector3(-1, 1, 1);
        }

        public static ReelView BuildReel(RectTransform parent, string name, Vector2 pos)
        {
            var win = Img(name, parent, A.reelWindow, Color.white);
            Place(win.rectTransform, Mid, Mid, Mid, pos, new Vector2(280, 300));
            var rv = win.gameObject.AddComponent<ReelView>();
            rv.glow = Img("Glow", win.transform, A.particle, Color.clear);
            rv.glow.raycastTarget = false;
            Place(rv.glow.rectTransform, Mid, Mid, Mid, Vector2.zero, new Vector2(300, 300));
            var mask = RT("Mask", win.transform);
            mask.gameObject.AddComponent<RectMask2D>();
            Stretch(mask);
            mask.offsetMin = new Vector2(12, 12); mask.offsetMax = new Vector2(-12, -12);
            rv.strip = RT("Strip", mask);
            Place(rv.strip, Mid, Mid, Mid, Vector2.zero, new Vector2(256, 256));
            rv.cellHeight = 230f;
            for (int i = 0; i < 3; i++)
            {
                rv.cells[i] = Img("Cell" + i, rv.strip, null, Color.white);
                rv.cells[i].preserveAspect = true;
                rv.cells[i].raycastTarget = false;
                Place(rv.cells[i].rectTransform, Mid, Mid, Mid, new Vector2(0, 230f * (1 - i)), new Vector2(220, 220));
            }
            rv.blockedMark = Img("Blocked", win.transform, A.tortoise, Color.white);
            rv.blockedMark.preserveAspect = true;
            Place(rv.blockedMark.rectTransform, Mid, Mid, Mid, new Vector2(70, -80), new Vector2(120, 120));
            rv.blockedMark.gameObject.SetActive(false);
            return rv;
        }

        // ----------------------------------------------------------------------------- boons + buttons
        static void BuildBoonsAndButtons(UIRefs ui)
        {
            var label = Txt("BoonsLabel", ui.root, "BOONS", 28, Cream, TextAnchor.MiddleLeft, true);
            Place(label.rectTransform, Top, Top, Top, new Vector2(-380, -1290), new Vector2(240, 40));
            Outlined(label);
            ui.boonsEmpty = Txt("BoonsEmpty", ui.root, "Clear a tide to choose your first boon", 30, Soft, TextAnchor.MiddleCenter);
            Place(ui.boonsEmpty.rectTransform, Top, Top, Top, new Vector2(0, -1400), new Vector2(900, 60));
            Outlined(ui.boonsEmpty);
            for (int i = 0; i < GameData.MaxBoons; i++)
            {
                ui.ownedBoons[i] = BuildBoon(ui.root, "Boon" + i, new Vector2(170, 244), false);
                var rt = (RectTransform)ui.ownedBoons[i].transform;
                Place(rt, Top, Top, Top, new Vector2(-380 + i * 190, -1334), new Vector2(170, 244));
                ui.ownedBoons[i].Hide();
            }

            ui.hintText = Txt("Hint", ui.root, "Pull the rope to churn the ocean", 34, Cream, TextAnchor.MiddleCenter);
            Place(ui.hintText.rectTransform, Top, Top, Top, new Vector2(0, -1596), new Vector2(1000, 54));
            Outlined(ui.hintText);

            ui.bankBtn = Btn("BankBtn", ui.root, "BANK", GameData.Teal, 56, out ui.bankLabel);
            Place((RectTransform)ui.bankBtn.transform, Top, Top, Top, new Vector2(-262, -1664), new Vector2(400, 170));
            ui.churnBtn = Btn("ChurnBtn", ui.root, "CHURN!", GameData.Gold, 72, out ui.churnLabel);
            Place((RectTransform)ui.churnBtn.transform, Top, Top, Top, new Vector2(212, -1664), new Vector2(520, 170));
        }

        public static BoonView BuildBoon(RectTransform parent, string name, Vector2 size, bool large)
        {
            var root = RT(name, parent);
            root.sizeDelta = size;
            var bv = root.gameObject.AddComponent<BoonView>();
            bv.group = root.gameObject.AddComponent<CanvasGroup>();
            bv.frame = root.gameObject.AddComponent<Image>();
            bv.frame.sprite = A.card;
            bv.button = root.gameObject.AddComponent<Button>();
            bv.button.transition = Selectable.Transition.None;
            float k = size.x / 300f;
            bv.icon = Img("Icon", root, null, Color.white);
            bv.icon.preserveAspect = true;
            bv.icon.raycastTarget = false;
            Place(bv.icon.rectTransform, Top, Top, Top, new Vector2(0, -58 * k), new Vector2(170 * k, 170 * k));
            bv.title = Txt("Title", root, "Boon", large ? 34 : 22, GameData.Ink, TextAnchor.MiddleCenter, large);
            Place(bv.title.rectTransform, new Vector2(0, 1), new Vector2(1, 1), Top, new Vector2(0, -236 * k), new Vector2(-28 * k, large ? 56 : 60));
            if (large)
            {
                bv.desc = Txt("Desc", root, "", 28, GameData.Teal, TextAnchor.UpperCenter);
                Place(bv.desc.rectTransform, new Vector2(0, 1), new Vector2(1, 1), Top, new Vector2(0, -296), new Vector2(-44, 90));
            }
            return bv;
        }

        static void BuildBanner(UIRefs ui)
        {
            ui.banner = RT("Banner", ui.root);
            Place(ui.banner, Top, Top, Mid, new Vector2(0, -1086), new Vector2(1000, 300));
            var bg = Img("Bg", ui.banner, A.panelDark, new Color(1, 1, 1, 0.92f), true);
            Stretch(bg.rectTransform);
            ui.bannerTitle = Txt("Title", ui.banner, "HALAHALA!", 96, GameData.Toxic, TextAnchor.MiddleCenter, true);
            Place(ui.bannerTitle.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 1), Mid, new Vector2(0, -10), new Vector2(-40, 0));
            var o = ui.bannerTitle.gameObject.AddComponent<Outline>(); o.effectColor = GameData.Ink; o.effectDistance = new Vector2(5, -5);
            ui.bannerSub = Txt("Sub", ui.banner, "", 38, Cream, TextAnchor.MiddleCenter);
            Place(ui.bannerSub.rectTransform, new Vector2(0, 0), new Vector2(1, 0.5f), Mid, new Vector2(0, 16), new Vector2(-60, 0));
            ui.banner.gameObject.SetActive(false);
        }

        // ----------------------------------------------------------------------------- overlays
        static CanvasGroup Overlay(string name, RectTransform parent, out RectTransform panel, Vector2 panelSize, bool dark = true)
        {
            var root = RT(name, parent);
            Stretch(root);
            var dim = root.gameObject.AddComponent<Image>();
            dim.color = new Color(0.05f, 0.05f, 0.16f, 0.74f);
            var g = root.gameObject.AddComponent<CanvasGroup>();
            panel = Img("Panel", root, dark ? A.panelDark : A.panel, Color.white, true).rectTransform;
            Place(panel, Mid, Mid, Mid, Vector2.zero, panelSize);
            root.gameObject.SetActive(false);
            return g;
        }

        static void BuildTitle(UIRefs ui, RectTransform parent)
        {
            var root = RT("Title", parent);
            Stretch(root);
            var dim = root.gameObject.AddComponent<Image>();
            dim.color = new Color(0.05f, 0.05f, 0.18f, 0.35f);
            ui.title = root.gameObject.AddComponent<CanvasGroup>();

            var logo = Img("Logo", root, A.logo, Color.white);
            logo.preserveAspect = true;
            ui.logo = logo.rectTransform;
            Place(ui.logo, Top, Top, Top, new Vector2(0, -150), new Vector2(940, 460));
            var art = Img("TitleAmrita", root, A.Symbol(Sym.Amrita), Color.white);
            art.preserveAspect = true;
            ui.titleArt = art.rectTransform;
            Place(ui.titleArt, Mid, Mid, Mid, new Vector2(0, 70), new Vector2(430, 430));
            var cow = Img("TitleCow", root, A.Symbol(Sym.Cow), Color.white); cow.preserveAspect = true;
            Place(cow.rectTransform, Mid, Mid, Mid, new Vector2(-330, -40), new Vector2(240, 240));
            cow.rectTransform.localRotation = Quaternion.Euler(0, 0, 10);
            var moon = Img("TitleMoon", root, A.Symbol(Sym.Moon), Color.white); moon.preserveAspect = true;
            Place(moon.rectTransform, Mid, Mid, Mid, new Vector2(330, 160), new Vector2(220, 220));
            var tag = Txt("Tagline", root, "Churn the sea. Bank the treasure. Beware the poison.", 36, Cream, TextAnchor.MiddleCenter);
            Place(tag.rectTransform, Top, Top, Top, new Vector2(0, -620), new Vector2(1000, 60));
            Outlined(tag);

            Text l;
            ui.playBtn = Btn("PlayBtn", root, "PLAY", GameData.Gold, 84, out l);
            Place((RectTransform)ui.playBtn.transform, Bottom, Bottom, Bottom, new Vector2(0, 470), new Vector2(560, 200));
            ui.bookBtn = Btn("BookBtn", root, "TREASURES", GameData.Teal, 46, out l);
            Place((RectTransform)ui.bookBtn.transform, Bottom, Bottom, Bottom, new Vector2(0, 300), new Vector2(560, 140));
            ui.bestText = Txt("Best", root, "Best: 0", 40, GameData.Gold, TextAnchor.MiddleCenter, true);
            Place(ui.bestText.rectTransform, Bottom, Bottom, Bottom, new Vector2(0, 205), new Vector2(1000, 60));
            Outlined(ui.bestText);
            ui.treasuresText = Txt("Treasures", root, "Treasures raised: 0 / 8", 32, Cream, TextAnchor.MiddleCenter);
            Place(ui.treasuresText.rectTransform, Bottom, Bottom, Bottom, new Vector2(0, 150), new Vector2(1000, 50));
            Outlined(ui.treasuresText);
        }

        static void BuildTideClear(UIRefs ui, RectTransform parent)
        {
            RectTransform p;
            ui.tideClear = Overlay("TideClear", parent, out p, new Vector2(920, 860));
            ui.clearIcon = Img("Icon", p, null, Color.white); ui.clearIcon.preserveAspect = true;
            Place(ui.clearIcon.rectTransform, Top, Top, Mid, new Vector2(0, -30), new Vector2(300, 300));
            ui.clearTitle = Txt("Title", p, "The Moon rose!", 56, GameData.Gold, TextAnchor.MiddleCenter, true);
            Place(ui.clearTitle.rectTransform, new Vector2(0, 1), new Vector2(1, 1), Top, new Vector2(0, -190), new Vector2(-60, 130));
            Outlined(ui.clearTitle);
            ui.clearBody = Txt("Body", p, "", 38, Color.white, TextAnchor.UpperCenter);
            Place(ui.clearBody.rectTransform, new Vector2(0, 1), new Vector2(1, 1), Top, new Vector2(0, -330), new Vector2(-80, 300));
            ui.clearContinue = Btn("Continue", p, "CHOOSE A BOON", GameData.Gold, 46, out ui.clearContinueLabel);
            Place((RectTransform)ui.clearContinue.transform, Bottom, Bottom, Bottom, new Vector2(0, 50), new Vector2(600, 150));
        }

        static void BuildBoonPick(UIRefs ui, RectTransform parent)
        {
            RectTransform p;
            ui.boonPick = Overlay("BoonPick", parent, out p, new Vector2(1020, 1000));
            ui.pickTitle = Txt("Title", p, "Choose a boon", 64, GameData.Gold, TextAnchor.MiddleCenter, true);
            Place(ui.pickTitle.rectTransform, new Vector2(0, 1), new Vector2(1, 1), Top, new Vector2(0, -36), new Vector2(-60, 90));
            Outlined(ui.pickTitle);
            ui.pickInfo = Txt("Info", p, "", 32, Soft, TextAnchor.MiddleCenter);
            Place(ui.pickInfo.rectTransform, new Vector2(0, 1), new Vector2(1, 1), Top, new Vector2(0, -128), new Vector2(-80, 80));
            for (int i = 0; i < 3; i++)
            {
                ui.offers[i] = BuildBoon(p, "Offer" + i, new Vector2(300, 430), true);
                Place((RectTransform)ui.offers[i].transform, Mid, Mid, Mid, new Vector2(-320 + i * 320, -10), new Vector2(300, 430));
            }
            Text l;
            ui.skipBtn = Btn("Skip", p, "SKIP", GameData.Muted, 40, out l);
            Place((RectTransform)ui.skipBtn.transform, Bottom, Bottom, Bottom, new Vector2(0, 46), new Vector2(340, 120));
        }

        static void BuildGameOver(UIRefs ui, RectTransform parent)
        {
            RectTransform p;
            ui.gameOver = Overlay("GameOver", parent, out p, new Vector2(920, 1000));
            ui.goIcon = Img("Icon", p, A.Symbol(Sym.Poison), Color.white); ui.goIcon.preserveAspect = true;
            Place(ui.goIcon.rectTransform, Top, Top, Mid, new Vector2(0, -20), new Vector2(260, 260));
            ui.goTitle = Txt("Title", p, "The sea grew still", 64, GameData.Gold, TextAnchor.MiddleCenter, true);
            Place(ui.goTitle.rectTransform, new Vector2(0, 1), new Vector2(1, 1), Top, new Vector2(0, -160), new Vector2(-60, 110));
            Outlined(ui.goTitle);
            ui.goBody = Txt("Body", p, "", 40, Color.white, TextAnchor.UpperCenter);
            Place(ui.goBody.rectTransform, new Vector2(0, 1), new Vector2(1, 1), Top, new Vector2(0, -290), new Vector2(-80, 230));
            ui.goBest = Txt("Best", p, "", 36, GameData.Gold, TextAnchor.MiddleCenter);
            Place(ui.goBest.rectTransform, new Vector2(0, 1), new Vector2(1, 1), Top, new Vector2(0, -530), new Vector2(-80, 60));
            ui.newBest = Img("NewBest", p, A.button, GameData.LotusPink, true).rectTransform;
            Place(ui.newBest, Top, Top, Mid, new Vector2(300, -110), new Vector2(260, 90));
            ui.newBest.localRotation = Quaternion.Euler(0, 0, -12);
            var nb = Txt("Label", ui.newBest, "NEW BEST!", 36, Color.white, TextAnchor.MiddleCenter, true);
            Stretch(nb.rectTransform); Outlined(nb);
            Text l;
            ui.retryBtn = Btn("Retry", p, "CHURN AGAIN", GameData.Gold, 52, out l);
            Place((RectTransform)ui.retryBtn.transform, Bottom, Bottom, Bottom, new Vector2(0, 200), new Vector2(620, 160));
            ui.menuBtn = Btn("Menu", p, "MENU", GameData.Teal, 40, out l);
            Place((RectTransform)ui.menuBtn.transform, Bottom, Bottom, Bottom, new Vector2(0, 50), new Vector2(360, 120));
        }

        static void BuildBook(UIRefs ui, RectTransform parent)
        {
            RectTransform p;
            ui.book = Overlay("TreasureBook", parent, out p, new Vector2(1000, 1500), false);
            var t = Txt("Title", p, "Treasures of the Ocean", 60, GameData.Ink, TextAnchor.MiddleCenter, true);
            Place(t.rectTransform, new Vector2(0, 1), new Vector2(1, 1), Top, new Vector2(0, -40), new Vector2(-60, 90));
            for (int i = 0; i < 8; i++)
            {
                int col = i % 2, row = i / 2;
                var cell = RT("Treasure" + i, p);
                Place(cell, Top, Top, Top, new Vector2(-230 + col * 460, -150 - row * 280), new Vector2(440, 270));
                ui.bookIcons[i] = Img("Icon", cell, null, Color.white);
                ui.bookIcons[i].preserveAspect = true;
                Place(ui.bookIcons[i].rectTransform, Top, Top, Top, Vector2.zero, new Vector2(170, 170));
                ui.bookNames[i] = Txt("Name", cell, GameData.Tides[i].treasure, 32, GameData.Ink, TextAnchor.MiddleCenter, true);
                Place(ui.bookNames[i].rectTransform, new Vector2(0, 1), new Vector2(1, 1), Top, new Vector2(0, -172), new Vector2(0, 48));
                ui.bookCounts[i] = Txt("Count", cell, "", 26, GameData.Teal, TextAnchor.MiddleCenter);
                Place(ui.bookCounts[i].rectTransform, new Vector2(0, 1), new Vector2(1, 1), Top, new Vector2(0, -218), new Vector2(0, 44));
            }
            ui.bookFooter = Txt("Footer", p, "", 28, GameData.Muted, TextAnchor.MiddleCenter);
            Place(ui.bookFooter.rectTransform, new Vector2(0, 0), new Vector2(1, 0), Bottom, new Vector2(0, 200), new Vector2(-80, 50));
            Text l;
            ui.bookClose = Btn("Close", p, "CLOSE", GameData.Teal, 48, out l);
            Place((RectTransform)ui.bookClose.transform, Bottom, Bottom, Bottom, new Vector2(0, 50), new Vector2(420, 140));
        }

        static void BuildTooltip(UIRefs ui, RectTransform parent)
        {
            RectTransform p;
            ui.tooltip = Overlay("Tooltip", parent, out p, new Vector2(780, 380), false);
            ui.tipClose = p.parent.gameObject.AddComponent<Button>();
            ui.tipClose.transition = Selectable.Transition.None;
            ui.tipTitle = Txt("Title", p, "", 52, GameData.Teal, TextAnchor.MiddleCenter, true);
            Place(ui.tipTitle.rectTransform, new Vector2(0, 1), new Vector2(1, 1), Top, new Vector2(0, -40), new Vector2(-60, 80));
            ui.tipDesc = Txt("Desc", p, "", 40, GameData.Ink, TextAnchor.MiddleCenter);
            Place(ui.tipDesc.rectTransform, new Vector2(0, 0), new Vector2(1, 1), Mid, new Vector2(0, -30), new Vector2(-80, -160));
            var hint = Txt("TapHint", p, "tap anywhere to close", 26, GameData.Muted, TextAnchor.MiddleCenter);
            Place(hint.rectTransform, new Vector2(0, 0), new Vector2(1, 0), Bottom, new Vector2(0, 24), new Vector2(0, 40));
        }

        static void BuildTutorial(UIRefs ui, RectTransform parent)
        {
            RectTransform p;
            ui.tutorial = Overlay("Tutorial", parent, out p, new Vector2(940, 1000), false);
            ui.tutBtn = p.parent.gameObject.AddComponent<Button>();
            ui.tutBtn.transition = Selectable.Transition.None;
            var t = Txt("Title", p, "How to churn", 60, GameData.Teal, TextAnchor.MiddleCenter, true);
            Place(t.rectTransform, new Vector2(0, 1), new Vector2(1, 1), Top, new Vector2(0, -40), new Vector2(-60, 90));
            ui.tutText = Txt("Body", p,
                "1. Tap CHURN to spin the three reels.\n2. Matching treasures score more. The wild cow joins any match.\n3. Every clean churn grows your COMBO.\n4. Tap BANK to turn your haul into nectar.\n5. Three poisons before you bank and the haul is lost!\n6. Fill the nectar bar before your pulls run out.",
                36, GameData.Ink, TextAnchor.UpperLeft);
            Place(ui.tutText.rectTransform, new Vector2(0, 0), new Vector2(1, 1), Mid, new Vector2(0, -10), new Vector2(-100, -240));
            var hint = Txt("TapHint", p, "tap to start churning", 30, GameData.Muted, TextAnchor.MiddleCenter);
            Place(hint.rectTransform, new Vector2(0, 0), new Vector2(1, 0), Bottom, new Vector2(0, 40), new Vector2(0, 50));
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
            colors.highlightedColor = Color.white;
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
