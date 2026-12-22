// Huddle Up - builds the whole uGUI hierarchy from code.
// The editor setup (Assets/HuddleUp/Editor/HuddleUpSetup.cs) calls Build() once and saves the result into the scene;
// GameController calls it at runtime only if the scene has no UI (a safety net).
// Layout: a fixed 1080 x 1920 frame centred on the canvas. Positions are frame pixels from the top-left corner
// (x right, y down), the same numbers the web version uses.
using UnityEngine;
using UnityEngine.UI;

namespace HuddleUp
{
    public static class UIBuilder
    {
        public const float FrameW = 1080f, FrameH = 1920f;
        static GameAssets A;

        public static UIRefs Build(Canvas canvas, GameAssets assets)
        {
            A = assets;
            var ui = new UIRefs { canvas = canvas };
            var canvasRT = (RectTransform)canvas.transform;

            var bg = Img("Background", canvasRT, A.background, Color.white);
            Stretch(bg.rectTransform);
            bg.raycastTarget = false;
            var fitter = bg.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = FrameW / FrameH;

            BuildSnow(ui, Frame("Snow", canvasRT));
            ui.root = Frame("GameRoot", canvasRT);
            BuildHuddle(ui);
            var chrome = RT("Chrome", ui.root);
            Stretch(chrome);
            ui.chrome = chrome.gameObject.AddComponent<CanvasGroup>();
            BuildHud(ui, chrome);
            BuildScorePanel(ui, chrome);
            BuildBottom(ui, chrome);
            BuildBanner(ui);

            BuildTitle(ui, canvasRT);
            BuildPerk(ui, canvasRT);
            BuildOver(ui, canvasRT);
            BuildHatch(ui, canvasRT);
            BuildAlbum(ui, canvasRT);
            BuildTutorial(ui, canvasRT);
            BuildTooltip(ui, canvasRT);

            ui.fxLayer = Frame("FxLayer", canvasRT);
            return ui;
        }

        // ----------------------------------------------------------------------------- snow
        static void BuildSnow(UIRefs ui, RectTransform layer)
        {
            ui.snow = layer.gameObject.AddComponent<SnowField>();
            ui.snow.flakes = new Image[60];
            for (int i = 0; i < ui.snow.flakes.Length; i++)
            {
                var f = Img("Flake" + i, layer, A.particle, new Color(1, 1, 1, 0.5f + i % 5 * 0.1f));
                f.raycastTarget = false;
                float s = 12 + i % 7 * 3;
                AtC(f.rectTransform, i * 397 % 1080, i * 761 % 1920, s, s);
                ui.snow.flakes[i] = f;
            }
        }

        // ----------------------------------------------------------------------------- the huddle
        static void BuildHuddle(UIRefs ui)
        {
            var touch = Img("Huddle", ui.root, null, new Color(0, 0, 0, 0));      // invisible, catches presses
            At(touch.rectTransform, 0, 380, 1080, 1060);
            var b = touch.gameObject.AddComponent<HuddleBoard>();
            ui.board = b;
            b.assets = A;
            b.origin = Point("Origin", touch.rectTransform, GameData.CX, GameData.CY - 380);
            var under = Point("Under", touch.rectTransform, GameData.CX, GameData.CY - 380);
            b.penguinLayer = Point("Penguins", touch.rectTransform, GameData.CX, GameData.CY - 380);
            var over = Point("Marks", touch.rectTransform, GameData.CX, GameData.CY - 380);
            for (int c = 0; c < GameData.Cells; c++)
            {
                b.glows[c] = Centred("Glow" + c, under, A.glow, PenguinView.CellPos(c) + new Vector2(0, -10), 300, 290);
                b.glows[c].enabled = false;
            }
            for (int c = 0; c < GameData.Cells; c++) b.mats[c] = Centred("Mat" + c, under, A.mat, PenguinView.CellPos(c) + new Vector2(0, -74), 176, 117);
            for (int i = 0; i < GameData.Cells; i++) b.penguins[i] = BuildPenguin(b.penguinLayer, i);
            for (int c = 0; c < GameData.Cells; c++)
            {
                b.chillMarks[c] = Centred("Chill" + c, over, A.chill, PenguinView.CellPos(c) + new Vector2(0, 118), 62, 62);
                b.chillTexts[c] = Txt("Text", b.chillMarks[c].transform, A.font, "-2", 30, Color.white, TextAnchor.MiddleCenter);
                Stretch(b.chillTexts[c].rectTransform);
                b.chillMarks[c].gameObject.SetActive(false);
            }
            for (int i = 2; i >= 0; i--)
            {
                b.moveArrows[i] = Centred("Move" + i, over, i == 0 ? A.path : A.pathOut, Vector2.zero, 120, 64);
                b.moveArrows[i].enabled = false;
            }
            b.windArrow = Centred("WindArrow", over, A.wind, Vector2.zero, 126, 101);
            b.windArrow.enabled = false;
        }

        public static PenguinView BuildPenguin(RectTransform parent, int i)
        {
            var rt = RT("Penguin" + i, parent);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = Vector2.zero;
            var v = rt.gameObject.AddComponent<PenguinView>();
            v.assets = A;
            v.select = Centred("Select", rt, A.select, new Vector2(0, -4), 196, 196);
            v.select.enabled = false;
            v.body = RT("Body", rt);
            v.body.anchorMin = v.body.anchorMax = v.body.pivot = new Vector2(0.5f, 0.5f);
            v.body.sizeDelta = Vector2.zero;
            v.penguin = Centred("Sprite", v.body, A.penguinOk, new Vector2(0, 95.2f), 168, 201.6f);
            v.egg = Centred("Egg", v.body, A.eggs[1], new Vector2(0, 27.2f), 58, 69.6f);
            v.badge = Centred("Warmth", v.body, A.badge, new Vector2(0, 88), 52, 52);
            v.warmText = Txt("Text", v.badge.transform, A.font, "4", 29, GameData.Ink, TextAnchor.MiddleCenter);
            Stretch(v.warmText.rectTransform);
            v.Place(Mathf.Min(i, GameData.Cells - 1));
            return v;
        }

        // ----------------------------------------------------------------------------- HUD
        static void BuildHud(UIRefs ui, RectTransform chrome)
        {
            var hud = Panel("Hud", chrome, A.panel, 24, 24, 1032, 156);
            ui.winterText = Label("Winter", hud, "Winter 1", 46, GameData.Ink, TextAnchor.MiddleLeft, 38, 20, 320, 60);
            for (int g = 0; g < GameData.Gusts; g++)
            {
                ui.pips[g] = Img("Gust" + g, hud, A.pip, GameData.PipNext);
                AtC(ui.pips[g].rectTransform, 54 + g * 31 + g / 4 * 16, 108, 29, 29);
            }
            var egg = Img("EggIcon", hud, A.eggs[1], Color.white);
            ui.eggIcon = egg.rectTransform;
            AtC(ui.eggIcon, 510, 76, 66, 79);
            ui.eggText = Label("Eggs", hud, "19", 60, GameData.Ink, TextAnchor.MiddleLeft, 556, 22, 110, 74);
            ui.quotaText = Label("Quota", hud, "save 12", 27, GameData.Soft, TextAnchor.MiddleLeft, 556, 94, 160, 36);
            Label("ScoreLabel", hud, "Score", 27, GameData.Soft, TextAnchor.MiddleRight, 640, 20, 236, 36);
            ui.scoreText = Label("Score", hud, "0", 52, GameData.Ink, TextAnchor.MiddleRight, 640, 56, 236, 66);
            ui.muteBtn = Btn("Mute", hud, "\u266a", 50, GameData.Teal, 908, 28, 96, 96, out _);
            ui.muteSlash = Img("Off", ui.muteBtn.transform, null, GameData.Coral);
            ui.muteSlash.raycastTarget = false;
            AtC(ui.muteSlash.rectTransform, 48, 43, 70, 9);
            ui.muteSlash.rectTransform.localRotation = Quaternion.Euler(0, 0, 48);
        }

        // ----------------------------------------------------------------------------- warmth x mult = score
        static void BuildScorePanel(UIRefs ui, RectTransform chrome)
        {
            var p = Panel("ScorePanel", chrome, A.panelDark, 60, 192, 960, 170);
            ui.label = Label("Label", p, "", 34, GameData.Cream, TextAnchor.MiddleCenter, 40, 14, 880, 48);
            ui.points = Box(p, "Points", GameData.PointsBox, 36, 230);
            Label("Times", p, "x", 40, Color.white, TextAnchor.MiddleCenter, 266, 76, 48, 60);
            ui.mult = Box(p, "Mult", GameData.MultBox, 314, 200);
            ui.xmultSign = Label("Times2", p, "x", 40, Color.white, TextAnchor.MiddleCenter, 514, 76, 48, 60).rectTransform;
            ui.xmult = Box(p, "PerkMult", GameData.Plum, 560, 120);
            ui.xmultBox = (RectTransform)ui.xmult.transform.parent;
            ui.equalsSign = Label("Equals", p, "=", 42, Color.white, TextAnchor.MiddleCenter, 526, 76, 48, 60).rectTransform;
            ui.total = Label("Total", p, "0", 60, GameData.Gold, TextAnchor.MiddleCenter, 635, 66, 230, 80);
            ui.helper = Label("Helper", chrome, "", 32, GameData.Soft, TextAnchor.MiddleCenter, 60, 1438, 960, 48);
        }

        static Text Box(RectTransform p, string name, Color col, float x, float w)
        {
            var b = Img(name, p, A.button, col, true);
            At(b.rectTransform, x, 70, w, 82);
            var t = Txt("Text", b.transform, A.font, "0", 46, Color.white, TextAnchor.MiddleCenter);
            Stretch(t.rectTransform);
            t.rectTransform.offsetMin = new Vector2(0, 10);
            return t;
        }

        // ----------------------------------------------------------------------------- next gust, perks, rules
        static void BuildBottom(UIRefs ui, RectTransform chrome)
        {
            var p = Panel("Bottom", chrome, A.panel, 40, 1530, 1000, 260);
            Label("NextLabel", p, "Next gust", 30, GameData.Soft, TextAnchor.MiddleCenter, 30, 20, 240, 44);
            ui.nextArrow = Img("NextArrow", p, A.wind, Color.white);
            AtC(ui.nextArrow.rectTransform, 150, 142, 112, 90);
            ui.nextText = Label("NextText", p, "normal", 26, GameData.Soft, TextAnchor.MiddleCenter, 30, 208, 240, 36);
            Label("PerksLabel", p, "Perks", 30, GameData.Soft, TextAnchor.MiddleCenter, 320, 20, 240, 44);
            for (int k = 0; k < 2; k++)
            {
                var slot = Img("PerkSlot" + k, p, A.badge, new Color(0.89f, 0.93f, 0.98f, 0.45f));
                AtC(slot.rectTransform, 365 + k * 150, 142, 134, 134);
                ui.perkSlots[k] = MakeButton(slot);
                ui.perkHints[k] = Txt("Hint", slot.transform, A.font, "gust " + (k + 1) * 4, 24, GameData.Soft, TextAnchor.MiddleCenter);
                Stretch(ui.perkHints[k].rectTransform);
                ui.perkIcons[k] = Img("Icon", slot.transform, null, Color.white);
                ui.perkIcons[k].raycastTarget = false;
                Stretch(ui.perkIcons[k].rectTransform);
                ui.perkIcons[k].enabled = false;
            }
            Label("RulesLabel", p, "Each gust", 30, GameData.Soft, TextAnchor.MiddleCenter, 660, 20, 250, 44);
            string[] names = { "In the wind", "Second row", "Out of the wind", "In the middle" }, vals = { "-2", "-1", "+1", "+2" };
            Color[] cols = { GameData.Ice, GameData.Ice, new Color32(224, 138, 30, 255), new Color32(255, 106, 46, 255) };
            for (int i = 0; i < 4; i++)
            {
                var row = RT("Rule" + i, p);
                At(row, 620, 70 + i * 42, 344, 48);
                ui.legendRows[i] = row;
                Label("Name", row, names[i], 28, GameData.Ink, TextAnchor.MiddleLeft, 0, 0, 270, 48);
                var v = Label("Value", row, vals[i], 34, cols[i], TextAnchor.MiddleRight, 244, 0, 100, 48);
                if (i == 0) ui.legendFront = v;
            }
        }

        static void BuildBanner(UIRefs ui)
        {
            var p = Panel("Banner", ui.root, A.panelDark, 170, 805, 740, 240);
            ui.banner = p.gameObject.AddComponent<CanvasGroup>();
            ui.banner.blocksRaycasts = false;
            ui.banner.interactable = false;
            ui.banner.alpha = 0f;
            ui.bannerTitle = Label("Title", p, "", 84, Color.white, TextAnchor.MiddleCenter, 30, 28, 680, 110);
            ui.bannerSub = Label("Sub", p, "", 42, GameData.Cream, TextAnchor.MiddleCenter, 40, 138, 660, 60);
        }

        // ----------------------------------------------------------------------------- screens
        /// <summary>A full-screen dim layer with a 1080 x 1920 content area.</summary>
        static CanvasGroup Overlay(string name, RectTransform parent, float dim, out RectTransform content)
        {
            var bg = Img(name, parent, null, new Color(0.086f, 0.141f, 0.29f, dim));
            Stretch(bg.rectTransform);
            var cg = bg.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 0f; cg.blocksRaycasts = false; cg.interactable = false;
            content = Frame("Content", bg.rectTransform);
            return cg;
        }

        static void BuildTitle(UIRefs ui, RectTransform parent)
        {
            ui.title = Overlay("Title", parent, 0f, out var c);
            var logo = Img("Logo", c, A.logo, Color.white);
            logo.preserveAspect = true;
            ui.logo = logo.rectTransform;
            AtC(ui.logo, 540, 330, 900, 394);
            Label("Tagline", c, "Shuffle the penguins, save the eggs", 40, GameData.Ink, TextAnchor.MiddleCenter, 60, 560, 960, 60);
            AtC(Img("Glow", c, A.glow, Color.white).rectTransform, 540, 1000, 900, 640);
            int[,] spots = { { 300, 900, 210 }, { 780, 900, 210 }, { 540, 880, 220 }, { 200, 1040, 240 }, { 880, 1040, 240 }, { 400, 1050, 260 }, { 690, 1050, 260 }, { 540, 1130, 300 } };
            for (int i = 0; i < 8; i++)
            {
                var s = i == 3 ? A.penguinCold : i == 0 || i == 1 || i == 4 ? A.penguinOk : A.penguinWarm;
                AtC(Img("Penguin" + i, c, s, Color.white).rectTransform, spots[i, 0], spots[i, 1], spots[i, 2], spots[i, 2] * 1.2f);
            }
            AtC(Img("EggGolden", c, A.eggs[3], Color.white).rectTransform, 540, 1272, 100, 120);
            AtC(Img("EggSpeckled", c, A.eggs[2], Color.white).rectTransform, 400, 1172, 78, 94);
            AtC(Img("EggPlain", c, A.eggs[1], Color.white).rectTransform, 690, 1172, 78, 94);
            ui.playBtn = Btn("Play", c, "Play winter 1", 62, GameData.Coral, 210, 1390, 660, 170, out ui.playLabel);
            ui.albumBtn = Btn("Album", c, "Album 0/12", 42, GameData.Ice, 210, 1590, 420, 120, out ui.albumLabel);
            ui.titleMuteBtn = Btn("Sound", c, "\u266a on", 42, GameData.Teal, 650, 1590, 220, 120, out ui.titleMuteLabel);
            ui.bestText = Label("Best", c, "Best score 0", 38, GameData.Ink, TextAnchor.MiddleCenter, 60, 1736, 960, 58);
        }

        static void BuildTutorial(UIRefs ui, RectTransform parent)
        {
            ui.tutorial = Overlay("Tutorial", parent, 0.55f, out var c);
            Panel("Panel", c, A.panel, 80, 420, 920, 1080);
            Label("Title", c, "Keep the eggs warm", 62, GameData.Ink, TextAnchor.MiddleCenter, 130, 455, 820, 90);
            AtC(Img("Wind", c, A.wind, Color.white).rectTransform, 210, 640, 150, 120);
            AtC(Img("Cold", c, A.penguinCold, Color.white).rectTransform, 210, 830, 128, 154);
            AtC(Img("Move", c, A.path, Color.white).rectTransform, 210, 930, 96, 48);
            AtC(Img("Glow", c, A.glow, Color.white).rectTransform, 210, 1050, 210, 210);
            AtC(Img("Warm1", c, A.penguinWarm, Color.white).rectTransform, 170, 1050, 100, 120);
            AtC(Img("Warm2", c, A.penguinWarm, Color.white).rectTransform, 250, 1056, 100, 120);
            AtC(Img("Egg1", c, A.eggs[2], Color.white).rectTransform, 175, 1225, 74, 89);
            AtC(Img("Egg2", c, A.eggs[3], Color.white).rectTransform, 250, 1225, 74, 89);
            string[] lines =
            {
                "The arrow shows where the next gust hits. The front penguins lose warmth.",
                "Tap a penguin to bring it into the warm middle. The others in line step out.",
                "Touching penguins with 4+ warmth score: warmth x group size.",
                "At 0 warmth an egg freezes. Survive 12 gusts to hatch the special eggs.",
            };
            float[] ys = { 575, 775, 975, 1155 };
            for (int i = 0; i < 4; i++) Para("Line" + i, c, lines[i], 33, GameData.Ink, 330, ys[i], 620, 150);
            ui.tutBtn = Btn("GotIt", c, "Got it", 52, GameData.Coral, 310, 1350, 460, 120, out _);
        }

        static void BuildTooltip(UIRefs ui, RectTransform parent)
        {
            ui.tooltip = Overlay("Tooltip", parent, 0.45f, out var c);
            ui.tipClose = ui.tooltip.gameObject.AddComponent<Button>();             // tap anywhere to close
            ui.tipClose.transition = Selectable.Transition.None;
            Panel("Card", c, A.card, 150, 1080, 780, 330).GetComponent<Image>().raycastTarget = false;
            ui.tipIcon = Img("Icon", c, null, Color.white);
            ui.tipIcon.raycastTarget = false;
            AtC(ui.tipIcon.rectTransform, 270, 1235, 170, 170);
            ui.tipName = Label("Name", c, "", 44, GameData.Ink, TextAnchor.MiddleLeft, 380, 1140, 510, 60);
            ui.tipDesc = Para("Desc", c, "", 32, GameData.Soft, 380, 1212, 500, 150);
        }

        static void BuildPerk(UIRefs ui, RectTransform parent)
        {
            ui.perk = Overlay("PerkPick", parent, 0.62f, out var c);
            Label("Title", c, "The wind drops", 78, Color.white, TextAnchor.MiddleCenter, 60, 280, 960, 100);
            Label("Sub", c, "Pick a perk for the next storm", 40, GameData.Cream, TextAnchor.MiddleCenter, 60, 390, 960, 60);
            for (int k = 0; k < 3; k++)
            {
                var card = Img("Card" + k, c, A.card, Color.white, true);
                At(card.rectTransform, 90, 500 + k * 330, 900, 300);
                var r = new PerkCardRefs { button = MakeButton(card) };
                r.icon = Img("Icon", card.transform, null, Color.white);
                r.icon.raycastTarget = false;
                AtC(r.icon.rectTransform, 155, 146, 210, 210);
                r.name = Label("Name", card.rectTransform, "", 52, GameData.Ink, TextAnchor.MiddleLeft, 300, 54, 560, 70);
                r.desc = Para("Desc", card.rectTransform, "", 36, GameData.Soft, 300, 130, 560, 130);
                ui.cards[k] = r;
            }
            ui.perkInfo = Label("Info", c, "", 38, Color.white, TextAnchor.MiddleCenter, 60, 1516, 960, 58);
        }

        static void BuildOver(UIRefs ui, RectTransform parent)
        {
            ui.over = Overlay("GameOver", parent, 0.6f, out var c);
            Panel("Panel", c, A.panel, 90, 300, 900, 1120);
            ui.overTitle = Label("Title", c, "", 66, GameData.Teal, TextAnchor.MiddleCenter, 140, 350, 800, 100);
            var win = RT("WinArt", c); At(win, 0, 0, FrameW, FrameH); ui.overWinArt = win.gameObject;
            AtC(Img("Glow", win, A.glow, Color.white).rectTransform, 540, 640, 520, 460);
            AtC(Img("Left", win, A.penguinWarm, Color.white).rectTransform, 360, 640, 210, 252);
            AtC(Img("Right", win, A.penguinWarm, Color.white).rectTransform, 720, 640, 210, 252);
            AtC(Img("Middle", win, A.penguinWarm, Color.white).rectTransform, 540, 650, 270, 324);
            ui.overEgg = Img("Egg", win, A.eggs[3], Color.white); AtC(ui.overEgg.rectTransform, 540, 770, 88, 106);
            var lose = RT("LoseArt", c); At(lose, 0, 0, FrameW, FrameH); ui.overLoseArt = lose.gameObject;
            AtC(Img("Cold", lose, A.penguinCold, Color.white).rectTransform, 540, 630, 250, 300);
            AtC(Img("Frozen", lose, A.eggFrozen, Color.white).rectTransform, 540, 745, 86, 103);
            ui.overEggs = Label("Eggs", c, "", 42, GameData.Ink, TextAnchor.MiddleCenter, 140, 848, 800, 64);
            ui.overDetail = Label("Detail", c, "", 34, GameData.Soft, TextAnchor.MiddleCenter, 140, 914, 800, 56);
            ui.overScore = Label("Score", c, "0", 104, GameData.Ink, TextAnchor.MiddleCenter, 240, 975, 600, 130);
            var nb = Img("NewBest", c, A.button, GameData.Amber, true);
            ui.newBest = nb.rectTransform;
            AtC(ui.newBest, 850, 985, 200, 76);
            ui.newBest.localRotation = Quaternion.Euler(0, 0, -9);
            var nt = Txt("Text", nb.transform, A.font, "New best!", 30, Color.white, TextAnchor.MiddleCenter);
            Stretch(nt.rectTransform); nt.rectTransform.offsetMin = new Vector2(0, 10);
            ui.overBest = Label("Best", c, "", 32, GameData.Soft, TextAnchor.MiddleCenter, 140, 1104, 800, 52);
            ui.overMain = Btn("Main", c, "", 58, GameData.Coral, 210, 1200, 660, 150, out ui.overMainLabel);
            ui.overMenu = Btn("Menu", c, "Menu", 42, GameData.Ice, 340, 1470, 400, 110, out _);
        }

        static void BuildHatch(UIRefs ui, RectTransform parent)
        {
            ui.hatch = Overlay("Hatch", parent, 0.84f, out var c);
            ui.hatchTitle = Label("Title", c, "", 62, Color.white, TextAnchor.MiddleCenter, 60, 290, 960, 100);
            for (int k = 0; k < ui.hatchSlots.Length; k++)
            {
                var s = new HatchSlotRefs { root = Point("Slot" + k, c, 300 + k % 2 * 480, 660 + k / 2 * 440) };
                s.rays = Centred("Rays", s.root, A.rays, Vector2.zero, 500, 500);
                s.egg = Centred("Egg", s.root, A.eggs[2], new Vector2(0, -20), 170, 204);
                s.chick = Centred("Chick", s.root, null, new Vector2(0, -10), 300, 300);
                s.name = Txt("Name", s.root, A.font, "", 44, Color.white, TextAnchor.MiddleCenter);
                Place(s.name.rectTransform, new Vector2(0, -185), 400, 64);
                var nb = Centred("New", s.root, A.button, new Vector2(115, 135), 150, 70);
                nb.type = Image.Type.Sliced; nb.color = GameData.Coral;
                s.newBadge = nb.rectTransform;
                var t = Txt("Text", nb.transform, A.font, "NEW", 32, Color.white, TextAnchor.MiddleCenter);
                Stretch(t.rectTransform); t.rectTransform.offsetMin = new Vector2(0, 8);
                ui.hatchSlots[k] = s;
            }
            ui.hatchAlbum = Label("AlbumCount", c, "", 40, GameData.Cream, TextAnchor.MiddleCenter, 60, 1350, 960, 60);
            ui.hatchNext = Btn("Next", c, "Next winter", 58, GameData.Coral, 210, 1430, 660, 150, out _);
            ui.hatchAlbumBtn = Btn("Album", c, "Album", 42, GameData.Ice, 340, 1610, 400, 110, out _);
        }

        static void BuildAlbum(UIRefs ui, RectTransform parent)
        {
            ui.album = Overlay("Album", parent, 0.9f, out var c);
            Label("Title", c, "Chick album", 76, Color.white, TextAnchor.MiddleCenter, 60, 80, 960, 100);
            ui.albumCount = Label("Count", c, "", 38, GameData.Cream, TextAnchor.MiddleCenter, 60, 182, 960, 58);
            for (int i = 0; i < GameData.ChickCount; i++)
            {
                var p = Panel("Chick" + i, c, i >= GameData.FirstGolden ? A.card : A.panel, 50 + i % 3 * 332, 270 + i / 3 * 345, 316, 326);
                var r = new AlbumCellRefs { icon = Img("Icon", p, A.chicks[i], Color.white) };
                AtC(r.icon.rectTransform, 158, 130, 210, 210);
                r.name = Label("Name", p, "???", 34, GameData.Ink, TextAnchor.MiddleCenter, 20, 226, 276, 48);
                r.count = Label("Count", p, "", 24, GameData.Soft, TextAnchor.MiddleCenter, 20, 270, 276, 36);
                ui.albumCells[i] = r;
            }
            ui.albumClose = Btn("Back", c, "Back", 48, GameData.Coral, 340, 1690, 400, 120, out _);
        }

        // ============================================================================= helpers
        /// <summary>Unity's built-in font, used only when the game font is missing.</summary>
        public static Font FallbackFont() => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        public static RectTransform RT(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;   // UI
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        /// <summary>A fixed 1080 x 1920 area centred in its parent (the canvas keeps it fully visible).</summary>
        static RectTransform Frame(string name, RectTransform parent)
        {
            var rt = RT(name, parent);
            Place(rt, Vector2.zero, FrameW, FrameH);
            return rt;
        }

        /// <summary>A zero-size layer at (x, y) from the parent's top-left corner; children are placed around it.</summary>
        static RectTransform Point(string name, RectTransform parent, float x, float y)
        {
            var rt = RT(name, parent);
            AtC(rt, x, y, 0, 0);
            return rt;
        }

        public static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        /// <summary>Top-left placement: x right and y down from the parent's top-left corner.</summary>
        public static void At(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(x, -y);
        }

        /// <summary>Centre placement: (cx, cy) from the parent's top-left corner, y down.</summary>
        public static void AtC(RectTransform rt, float cx, float cy, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(cx, -cy);
        }

        /// <summary>Placement around the parent's centre, y up.</summary>
        static void Place(RectTransform rt, Vector2 pos, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = pos;
        }

        static Image Centred(string name, Transform parent, Sprite sprite, Vector2 pos, float w, float h)
        {
            var img = Img(name, parent, sprite, Color.white);
            img.raycastTarget = false;
            Place(img.rectTransform, pos, w, h);
            return img;
        }

        static RectTransform Panel(string name, Transform parent, Sprite sprite, float x, float y, float w, float h)
        {
            var img = Img(name, parent, sprite, Color.white, true);
            At(img.rectTransform, x, y, w, h);
            return img.rectTransform;
        }

        public static Image Img(string name, Transform parent, Sprite sprite, Color color, bool sliced = false)
        {
            var img = RT(name, parent).gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            if (sliced && sprite != null) img.type = Image.Type.Sliced;
            return img;
        }

        public static Text Txt(string name, Transform parent, Font font, string text, int size, Color color, TextAnchor align)
        {
            var t = RT(name, parent).gameObject.AddComponent<Text>();
            t.font = font ? font : FallbackFont();
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        /// <summary>One line of text in a box; it shrinks if it would not fit.</summary>
        static Text Label(string name, RectTransform parent, string text, int size, Color color, TextAnchor align, float x, float y, float w, float h)
        {
            var t = Txt(name, parent, A.font, text, size, color, align);
            At(t.rectTransform, x, y, w, h);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = Mathf.Max(12, size / 2);
            t.resizeTextMaxSize = size;
            return t;
        }

        /// <summary>A few wrapped lines, left aligned.</summary>
        static Text Para(string name, RectTransform parent, string text, int size, Color color, float x, float y, float w, float h)
        {
            var t = Label(name, parent, text, size, color, TextAnchor.UpperLeft, x, y, w, h);
            t.lineSpacing = 1.15f;
            return t;
        }

        public static void Outlined(Text t, Color color, float width)
        {
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = color;
            o.effectDistance = new Vector2(width, -width);
        }

        static Button MakeButton(Image img)
        {
            var b = img.gameObject.AddComponent<Button>();
            var c = b.colors;
            c.normalColor = c.highlightedColor = c.selectedColor = c.disabledColor = Color.white;
            c.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            b.colors = c;
            b.targetGraphic = img;
            return b;
        }

        static Button Btn(string name, Transform parent, string label, int size, Color color, float x, float y, float w, float h, out Text text)
        {
            var img = Img(name, parent, A.button, color, true);
            At(img.rectTransform, x, y, w, h);
            text = Txt("Label", img.transform, A.font, label, size, Color.white, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(12, 12);
            Outlined(text, new Color(0.086f, 0.141f, 0.29f, 0.55f), 3f);
            return MakeButton(img);
        }
    }
}
