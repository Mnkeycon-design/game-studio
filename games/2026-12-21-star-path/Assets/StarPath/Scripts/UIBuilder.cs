// Star Path - builds the whole uGUI hierarchy from code.
// The editor setup (Assets/StarPath/Editor/StarPathSetup.cs) calls Build() once and saves the result into the scene,
// and GameController calls it at runtime only if the scene has no UI (a safety net).
// Layout: a fixed 1080 x 1920 "frame" centred on the canvas. Positions below are in frame pixels from the
// top-left corner (x right, y down), the same numbers the web version uses.
using UnityEngine;
using UnityEngine.UI;

namespace StarPath
{
    public static class UIBuilder
    {
        static GameAssets A;
        static Font uiFont, titleFont;

        /// <summary>Unity's built-in fallback font (Arial.ttf was renamed LegacyRuntime.ttf in 2022.2).</summary>
        public static Font FallbackFont() => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        public const float FrameW = 1080f, FrameH = 1920f;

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
            fitter.aspectRatio = FrameW / FrameH;
            bg.raycastTarget = false;

            ui.frame = Frame("Frame", canvasRT);
            ui.root = RT("GameRoot", ui.frame);
            Stretch(ui.root);

            BuildHud(ui);
            BuildSea(ui);
            BuildScorePanel(ui);
            BuildBoard(ui);
            BuildCharmBar(ui);
            BuildBanner(ui);

            BuildArrive(ui, canvasRT);
            BuildPick(ui, canvasRT);
            BuildOver(ui, canvasRT);
            BuildTitle(ui, canvasRT);
            BuildBook(ui, canvasRT);
            BuildTutorial(ui, canvasRT);
            BuildTooltip(ui, canvasRT);

            ui.fxLayer = RT("FxLayer", canvasRT);
            Stretch(ui.fxLayer);
            return ui;
        }

        // ----------------------------------------------------------------------------- HUD
        static void BuildHud(UIRefs ui)
        {
            var hud = Panel("Hud", ui.root, false, 30, 30, 1020, 200);
            ui.islandNum = Txt("IslandNum", hud, "ISLAND 1 OF 8", 34, GameData.Teal, TextAnchor.MiddleLeft);
            At(ui.islandNum.rectTransform, 40, 28, 600, 44); Outlined(ui.islandNum);
            ui.islandName = Txt("IslandName", hud, "Reef Atoll", 62, GameData.Cream, TextAnchor.MiddleLeft, true);
            At(ui.islandName.rectTransform, 38, 70, 640, 76); Outlined(ui.islandName);
            var sl = Txt("ScoreLabel", hud, "SCORE", 30, GameData.Soft, TextAnchor.MiddleRight);
            At(sl.rectTransform, 600, 30, 230, 40);
            ui.scoreText = Txt("Score", hud, "0", 52, GameData.Gold, TextAnchor.MiddleRight);
            At(ui.scoreText.rectTransform, 560, 74, 270, 64); Outlined(ui.scoreText);
            for (int n = 0; n < ui.moons.Length; n++)
            {
                ui.moons[n] = Img("Moon" + n, hud, A.nightIcon, Color.white);
                ui.moons[n].preserveAspect = true;
                AtC(ui.moons[n].rectTransform, 62 + n * 64, 166, 54, 54);
            }
            ui.nightsText = Txt("Nights", hud, "6 nights left", 30, GameData.Soft, TextAnchor.MiddleLeft);
            At(ui.nightsText.rectTransform, 470, 146, 360, 40);
            ui.muteBtn = Btn("MuteBtn", hud, "ON", GameData.Teal, 34, out ui.muteLabel);
            At((RectTransform)ui.muteBtn.transform, 870, 20, 130, 110);
            var snd = Txt("SoundLabel", hud, "SOUND", 22, GameData.Soft, TextAnchor.MiddleCenter);
            At(snd.rectTransform, 870, 140, 130, 32);
        }

        // ----------------------------------------------------------------------------- sea strip
        static void BuildSea(UIRefs ui)
        {
            var sea = Img("Sea", ui.root, A.seaStrip, Color.white);
            ui.sea = sea.rectTransform;
            At(ui.sea, 40, 250, 1000, 250);
            ui.fromIsland = Img("FromIsland", ui.sea, null, new Color(1, 1, 1, 0.8f));
            ui.fromIsland.preserveAspect = true;
            AtC(ui.fromIsland.rectTransform, 70, 150, 140, 140);
            ui.toIsland = Img("ToIsland", ui.sea, A.Island(0), Color.white);
            ui.toIsland.preserveAspect = true;
            AtC(ui.toIsland.rectTransform, 920, 145, 170, 170);
            var canoe = Img("Canoe", ui.sea, A.canoe, Color.white);
            canoe.preserveAspect = true;
            ui.canoe = canoe.rectTransform;
            AtC(ui.canoe, 150, 140, 190, 190);
            ui.milesText = Txt("Miles", ui.sea, "0 / 600 miles", 40, GameData.Cream, TextAnchor.MiddleCenter);
            AtC(ui.milesText.rectTransform, 500, 40, 800, 56); Outlined(ui.milesText);
        }

        // ----------------------------------------------------------------------------- points x mult = miles
        static void BuildScorePanel(UIRefs ui)
        {
            var p = Panel("ScorePanel", ui.root, true, 40, 520, 1000, 180);
            ui.scorePanel = p;
            ui.chainLabel = Txt("ChainLabel", p, "Drag through 3+ touching stars", 42, GameData.Gold, TextAnchor.MiddleCenter);
            AtC(ui.chainLabel.rectTransform, 500, 48, 940, 56); Outlined(ui.chainLabel);
            var pb = Img("PointsBox", p, A.button, GameData.PointsBox, true);
            At(pb.rectTransform, 50, 88, 250, 80);
            ui.pointsText = Txt("Points", pb.transform, "0", 48, Color.white, TextAnchor.MiddleCenter);
            Stretch(ui.pointsText.rectTransform); ui.pointsText.rectTransform.offsetMin = new Vector2(0, 8); Outlined(ui.pointsText);
            var x = Txt("Times", p, "x", 48, GameData.Gold, TextAnchor.MiddleCenter);
            AtC(x.rectTransform, 330, 126, 60, 60); Outlined(x);
            var mb = Img("MultBox", p, A.button, GameData.MultBox, true);
            At(mb.rectTransform, 360, 88, 250, 80);
            ui.multText = Txt("Mult", mb.transform, "0", 48, Color.white, TextAnchor.MiddleCenter);
            Stretch(ui.multText.rectTransform); ui.multText.rectTransform.offsetMin = new Vector2(0, 8); Outlined(ui.multText);
            var xb = Img("XMultBadge", p, A.button, GameData.Gold, true);
            ui.xmultBadge = xb.rectTransform;
            At(ui.xmultBadge, 560, 70, 90, 56);
            ui.xmultText = Txt("XMult", ui.xmultBadge, "x2", 32, GameData.Ink, TextAnchor.MiddleCenter);
            Stretch(ui.xmultText.rectTransform); ui.xmultText.rectTransform.offsetMin = new Vector2(0, 6);
            var eq = Txt("Equals", p, "=", 48, GameData.Gold, TextAnchor.MiddleCenter);
            AtC(eq.rectTransform, 660, 126, 60, 60); Outlined(eq);
            ui.milesResult = Txt("MilesResult", p, "0", 58, GameData.Gold, TextAnchor.MiddleCenter);
            AtC(ui.milesResult.rectTransform, 820, 120, 300, 70); Outlined(ui.milesResult);
            var ml = Txt("MilesLabel", p, "miles", 24, GameData.Soft, TextAnchor.MiddleCenter);
            AtC(ml.rectTransform, 820, 166, 200, 30);
        }

        // ----------------------------------------------------------------------------- the sky board
        static void BuildBoard(UIRefs ui)
        {
            float w = GameData.Cols * GameData.CellSize, h = GameData.Rows * GameData.CellSize;
            var boardImg = Img("Board", ui.root, null, new Color(0, 0, 0, 0));   // invisible, catches drags
            var brt = boardImg.rectTransform;
            brt.anchorMin = brt.anchorMax = new Vector2(0, 1);
            brt.pivot = new Vector2(0.5f, 1f);
            brt.sizeDelta = new Vector2(w, h);
            brt.anchoredPosition = new Vector2(115 + w / 2f, -720);
            var board = boardImg.gameObject.AddComponent<StarBoard>();
            board.lineSprite = A.line;
            board.lineLayer = RT("Lines", brt);
            Stretch(board.lineLayer);
            board.lineLayer.pivot = new Vector2(0.5f, 1f);
            ui.board = board;
            var starLayer = RT("Stars", brt);
            Stretch(starLayer);
            starLayer.pivot = new Vector2(0.5f, 1f);
            for (int i = 0; i < GameData.Cells; i++) ui.stars[i] = BuildStar(starLayer, i);
        }

        public static StarView BuildStar(RectTransform parent, int i)
        {
            var rt = RT("Star" + i, parent);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(GameData.CellSize, GameData.CellSize);
            rt.anchoredPosition = StarBoard.CellLocal(i);
            var v = rt.gameObject.AddComponent<StarView>();
            v.halo = Centered(Img("Halo", rt, A.halo, Color.white), 150);
            v.ring = Centered(Img("Ring", rt, A.ring, Color.white), GameData.CellSize);
            v.star = Centered(Img("Star", rt, A.Star(i % 4), Color.white), 120);
            v.cloud = Centered(Img("Cloud", rt, A.cloud, Color.white), GameData.CellSize * 1.08f);
            v.halo.raycastTarget = v.ring.raycastTarget = v.star.raycastTarget = v.cloud.raycastTarget = false;
            v.ring.enabled = false;
            v.Init(A, i);
            return v;
        }

        static Image Centered(Image img, float size)
        {
            var r = img.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
            r.sizeDelta = new Vector2(size, size);
            r.anchoredPosition = Vector2.zero;
            return img;
        }

        // ----------------------------------------------------------------------------- charms + fresh sky
        static void BuildCharmBar(UIRefs ui)
        {
            for (int k = 0; k < GameData.MaxCharms; k++)
            {
                var bg = Img("CharmSlot" + k, ui.root, A.panelDark, Color.white, true);
                At(bg.rectTransform, 50 + k * 132, 1770, 120, 120);
                var slot = bg.gameObject.AddComponent<CharmSlot>();
                slot.frame = bg;
                slot.button = bg.gameObject.AddComponent<Button>();
                slot.button.targetGraphic = bg;
                slot.icon = Img("Icon", bg.transform, null, Color.white);
                slot.icon.preserveAspect = true;
                slot.icon.raycastTarget = false;
                AtC(slot.icon.rectTransform, 60, 60, 104, 104);
                slot.icon.enabled = false;
                ui.slots[k] = slot;
            }
            ui.skyBtn = Btn("FreshSkyBtn", ui.root, "", GameData.SeaBlue, 32, out _);
            At((RectTransform)ui.skyBtn.transform, 720, 1770, 320, 120);
            var icon = Img("Icon", ui.skyBtn.transform, A.skyIcon, Color.white);
            icon.preserveAspect = true; icon.raycastTarget = false;
            AtC(icon.rectTransform, 60, 52, 76, 76);
            var l = Txt("Title", ui.skyBtn.transform, "Fresh sky", 32, Color.white, TextAnchor.MiddleCenter);
            AtC(l.rectTransform, 200, 36, 220, 44); Outlined(l);
            ui.skyCount = Txt("Count", ui.skyBtn.transform, "1 left", 26, GameData.Cream, TextAnchor.MiddleCenter);
            AtC(ui.skyCount.rectTransform, 200, 78, 220, 36);
        }

        static void BuildBanner(UIRefs ui)
        {
            var p = Panel("Banner", ui.root, false, 90, 510, 900, 200);
            ui.banner = p.gameObject.AddComponent<CanvasGroup>();
            ui.banner.blocksRaycasts = false;
            ui.bannerTitle = Txt("Title", p, "Island 1 of 8", 36, GameData.Teal, TextAnchor.MiddleCenter);
            AtC(ui.bannerTitle.rectTransform, 450, 52, 800, 44); Outlined(ui.bannerTitle);
            ui.bannerSub = Txt("Sub", p, "Reef Atoll", 70, GameData.Cream, TextAnchor.MiddleCenter, true);
            AtC(ui.bannerSub.rectTransform, 450, 124, 840, 90); Outlined(ui.bannerSub);
            ui.banner.alpha = 0f;
        }

        // ----------------------------------------------------------------------------- overlays
        /// <summary>A full-screen dim layer with a frame-sized content area for the overlay's widgets.</summary>
        static CanvasGroup Overlay(string name, RectTransform parent, float dim, out RectTransform content)
        {
            var bg = Img(name, parent, null, new Color(0.02f, 0.025f, 0.08f, dim));
            Stretch(bg.rectTransform);
            var cg = bg.gameObject.AddComponent<CanvasGroup>();
            content = Frame("Content", bg.rectTransform);
            cg.alpha = 0f; cg.blocksRaycasts = false; cg.interactable = false;
            return cg;
        }

        static void BuildTitle(UIRefs ui, RectTransform parent)
        {
            ui.title = Overlay("Title", parent, 0f, out var c);
            var logo = Img("Logo", c, A.logo, Color.white);
            logo.preserveAspect = true;
            ui.logo = logo.rectTransform;
            AtC(ui.logo, 540, 380, 900, 300);
            var tag = Txt("Tagline", c, "Steer a voyaging canoe by the stars", 40, GameData.Cream, TextAnchor.MiddleCenter);
            AtC(tag.rectTransform, 540, 560, 960, 56);
            int[][] pts = { new[] { 260, 820 }, new[] { 400, 720 }, new[] { 560, 800 }, new[] { 700, 690 }, new[] { 840, 780 } };
            for (int i = 0; i < 5; i++)
            {
                if (i > 0) TitleLink(c, pts[i - 1], pts[i]);
            }
            for (int i = 0; i < 5; i++)
            {
                ui.titleStars[i] = Img("TitleStar" + i, c, A.Star(i % 4), Color.white);
                AtC(ui.titleStars[i].rectTransform, pts[i][0], pts[i][1], 130, 130);
            }
            var canoe = Img("TitleCanoe", c, A.canoe, Color.white);
            canoe.preserveAspect = true;
            ui.titleCanoe = canoe.rectTransform;
            AtC(ui.titleCanoe, 540, 1080, 420, 420);
            var info = Panel("BestPanel", c, true, 190, 1290, 700, 150);
            ui.bestText = Txt("Best", info, "Best score  0", 40, GameData.Gold, TextAnchor.MiddleCenter);
            AtC(ui.bestText.rectTransform, 350, 46, 660, 52); Outlined(ui.bestText);
            ui.logText = Txt("Logbook", info, "Islands in your logbook  0 / 8", 34, GameData.Soft, TextAnchor.MiddleCenter);
            AtC(ui.logText.rectTransform, 350, 104, 660, 44);
            ui.playBtn = Btn("PlayBtn", c, "SET SAIL", GameData.Orange, 64, out _);
            At((RectTransform)ui.playBtn.transform, 290, 1480, 500, 150);
            ui.bookBtn = Btn("LogbookBtn", c, "Logbook", GameData.Indigo, 44, out _);
            At((RectTransform)ui.bookBtn.transform, 340, 1660, 400, 110);
        }

        static void TitleLink(RectTransform parent, int[] a, int[] b)
        {
            var img = Img("Link", parent, A.line, new Color(0.9f, 0.94f, 1f, 0.8f));
            img.raycastTarget = false;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 0.5f);
            Vector2 pa = new Vector2(a[0], -a[1]), pb = new Vector2(b[0], -b[1]), d = pb - pa;
            rt.anchoredPosition = pa;
            rt.sizeDelta = new Vector2(d.magnitude, 18);
            rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        }

        static void BuildTutorial(UIRefs ui, RectTransform parent)
        {
            ui.tutorial = Overlay("Tutorial", parent, 0.7f, out var c);
            var p = Panel("Panel", c, false, 90, 480, 900, 1020);
            var t = Txt("Title", p, "How to sail", 64, GameData.Gold, TextAnchor.MiddleCenter, true);
            AtC(t.rectTransform, 450, 80, 800, 80); Outlined(t);
            var body = Txt("Body", p,
                "Drag one thumb across 3 to 8 touching stars. Each chain is one night of sailing.\n\n" +
                "Points x Mult = miles. Each star after the third adds +1 Mult, and so does each link between two stars of the same colour.\n\n" +
                "<color=#ffcc4a>4 or more stars of one colour make a pure constellation: x2!</color>\n\n" +
                "<color=#40e0cc>Reach each island before your nights run out.</color>",
                38, GameData.Cream, TextAnchor.UpperCenter);
            body.supportRichText = true;
            body.lineSpacing = 1.15f;
            At(body.rectTransform, 60, 150, 780, 700);
            ui.tutBtn = Btn("GotIt", p, "Let's sail", GameData.Orange, 46, out _);
            At((RectTransform)ui.tutBtn.transform, 250, 880, 400, 110);
        }

        static void BuildTooltip(UIRefs ui, RectTransform parent)
        {
            ui.tooltip = Overlay("Tooltip", parent, 0.55f, out var c);
            ui.tipClose = ui.tooltip.gameObject.AddComponent<Button>();   // tap anywhere to close
            ui.tipClose.transition = Selectable.Transition.None;
            var p = Panel("Panel", c, false, 140, 1300, 800, 420);
            ui.tipIcon = Img("Icon", p, null, Color.white);
            ui.tipIcon.preserveAspect = true;
            AtC(ui.tipIcon.rectTransform, 400, 100, 140, 140);
            ui.tipName = Txt("Name", p, "", 52, GameData.Gold, TextAnchor.MiddleCenter, true);
            AtC(ui.tipName.rectTransform, 400, 210, 740, 66); Outlined(ui.tipName);
            ui.tipDesc = Txt("Desc", p, "", 38, GameData.Cream, TextAnchor.UpperCenter);
            At(ui.tipDesc.rectTransform, 50, 256, 700, 110);
            var hint = Txt("Hint", p, "Tap anywhere to close", 26, GameData.Soft, TextAnchor.MiddleCenter);
            AtC(hint.rectTransform, 400, 380, 700, 36);
        }

        static void BuildArrive(UIRefs ui, RectTransform parent)
        {
            ui.arrive = Overlay("IslandReached", parent, 0.72f, out var c);
            var p = Panel("Panel", c, false, 90, 420, 900, 1000);
            var t = Txt("LandHo", p, "LAND HO!", 44, GameData.Teal, TextAnchor.MiddleCenter);
            AtC(t.rectTransform, 450, 80, 800, 60); Outlined(t);
            ui.arriveIcon = Img("Icon", p, null, Color.white);
            ui.arriveIcon.preserveAspect = true;
            AtC(ui.arriveIcon.rectTransform, 450, 280, 340, 340);
            ui.arriveName = Txt("Name", p, "", 76, GameData.Cream, TextAnchor.MiddleCenter, true);
            AtC(ui.arriveName.rectTransform, 450, 490, 840, 96); Outlined(ui.arriveName);
            var nb = Img("NewBadge", p, A.button, GameData.Gold, true);
            ui.arriveNew = nb.rectTransform;
            AtC(ui.arriveNew, 450, 576, 440, 70);
            var nt = Txt("Text", nb.transform, "New in your logbook!", 32, GameData.Ink, TextAnchor.MiddleCenter);
            Stretch(nt.rectTransform); nt.rectTransform.offsetMin = new Vector2(0, 8);
            ui.arriveBonus = Txt("Bonus", p, "", 38, GameData.Gold, TextAnchor.MiddleCenter);
            AtC(ui.arriveBonus.rectTransform, 450, 670, 840, 52); Outlined(ui.arriveBonus);
            ui.arriveScore = Txt("Score", p, "", 44, GameData.Cream, TextAnchor.MiddleCenter);
            AtC(ui.arriveScore.rectTransform, 450, 740, 840, 56); Outlined(ui.arriveScore);
            ui.arriveBtn = Btn("ChooseCharm", p, "Choose a charm", GameData.Orange, 48, out _);
            At((RectTransform)ui.arriveBtn.transform, 200, 830, 500, 130);
        }

        static void BuildPick(UIRefs ui, RectTransform parent)
        {
            ui.pick = Overlay("CharmPick", parent, 0.8f, out var c);
            var t = Txt("Title", c, "Choose a charm", 72, GameData.Gold, TextAnchor.MiddleCenter, true);
            AtC(t.rectTransform, 540, 360, 1000, 90); Outlined(t);
            ui.pickInfo = Txt("Info", c, "", 34, GameData.Soft, TextAnchor.UpperCenter);
            At(ui.pickInfo.rectTransform, 90, 430, 900, 100);
            for (int k = 0; k < 3; k++)
            {
                var card = Img("Card" + k, c, A.card, Color.white, true);
                At(card.rectTransform, 50 + k * 336, 560, 312, 640);
                var cc = card.gameObject.AddComponent<CharmCard>();
                cc.icon = Img("Icon", card.transform, null, Color.white);
                cc.icon.preserveAspect = true;
                var ir = cc.icon.rectTransform;
                ir.anchorMin = ir.anchorMax = new Vector2(0.5f, 1f); ir.pivot = new Vector2(0.5f, 0.5f);
                ir.sizeDelta = new Vector2(190, 190); ir.anchoredPosition = new Vector2(0, -150);
                cc.nameText = Txt("Name", card.transform, "", 38, GameData.Gold, TextAnchor.MiddleCenter, true);
                AtC(cc.nameText.rectTransform, 156, 320, 280, 100); Outlined(cc.nameText);
                cc.descText = Txt("Desc", card.transform, "", 30, GameData.Cream, TextAnchor.UpperCenter);
                At(cc.descText.rectTransform, 26, 390, 260, 110);
                cc.takeBtn = Btn("Take", card.transform, "Take", GameData.Teal, 42, out _);
                At((RectTransform)cc.takeBtn.transform, 36, 510, 240, 100);
                ui.offers[k] = cc;
            }
            ui.skipBtn = Btn("Skip", c, "Skip", GameData.Slate, 40, out _);
            At((RectTransform)ui.skipBtn.transform, 390, 1300, 300, 100);
        }

        static void BuildOver(UIRefs ui, RectTransform parent)
        {
            ui.over = Overlay("GameOver", parent, 0.8f, out var c);
            var p = Panel("Panel", c, false, 90, 380, 900, 1180);
            ui.overTitle = Txt("Title", p, "LOST AT SEA", 72, GameData.Coral, TextAnchor.MiddleCenter, true);
            AtC(ui.overTitle.rectTransform, 450, 90, 860, 90); Outlined(ui.overTitle);
            ui.overIcon = Img("Icon", p, A.canoe, Color.white);
            ui.overIcon.preserveAspect = true;
            AtC(ui.overIcon.rectTransform, 450, 320, 340, 340);
            ui.overBody = Txt("Body", p, "", 38, GameData.Cream, TextAnchor.MiddleCenter);
            AtC(ui.overBody.rectTransform, 450, 550, 780, 110);
            ui.overIslands = Txt("Islands", p, "", 42, GameData.Soft, TextAnchor.MiddleCenter);
            AtC(ui.overIslands.rectTransform, 450, 650, 800, 56); Outlined(ui.overIslands);
            ui.overScore = Txt("Score", p, "", 64, GameData.Gold, TextAnchor.MiddleCenter);
            AtC(ui.overScore.rectTransform, 450, 730, 800, 80); Outlined(ui.overScore);
            ui.overBestChain = Txt("BestChain", p, "", 34, GameData.Soft, TextAnchor.MiddleCenter);
            AtC(ui.overBestChain.rectTransform, 450, 800, 800, 44);
            ui.overBest = Txt("Best", p, "", 34, GameData.Soft, TextAnchor.MiddleCenter);
            AtC(ui.overBest.rectTransform, 450, 856, 800, 44);
            var nb = Img("NewBest", p, A.button, GameData.Coral, true);
            ui.newBest = nb.rectTransform;
            AtC(ui.newBest, 450, 920, 240, 76);
            ui.newBest.localRotation = Quaternion.Euler(0, 0, 3f);
            var nt = Txt("Text", nb.transform, "NEW BEST!", 34, Color.white, TextAnchor.MiddleCenter);
            Stretch(nt.rectTransform); nt.rectTransform.offsetMin = new Vector2(0, 8); Outlined(nt);
            ui.retryBtn = Btn("Retry", p, "Sail again", GameData.Orange, 46, out _);
            At((RectTransform)ui.retryBtn.transform, 60, 990, 380, 130);
            ui.menuBtn = Btn("Menu", p, "Menu", GameData.Indigo, 46, out _);
            At((RectTransform)ui.menuBtn.transform, 470, 990, 370, 130);
        }

        static void BuildBook(UIRefs ui, RectTransform parent)
        {
            ui.book = Overlay("Logbook", parent, 0.85f, out var c);
            var t = Txt("Title", c, "Logbook", 84, GameData.Gold, TextAnchor.MiddleCenter, true);
            AtC(t.rectTransform, 540, 200, 900, 100); Outlined(t);
            var sub = Txt("Sub", c, "Islands your canoe has reached", 36, GameData.Soft, TextAnchor.MiddleCenter);
            AtC(sub.rectTransform, 540, 290, 900, 50);
            for (int i = 0; i < 8; i++)
            {
                float x = 80 + (i % 2) * 470, y = 360 + (i / 2) * 330;
                var p = Panel("Page" + i, c, true, x, y, 450, 300);
                ui.bookIcons[i] = Img("Icon", p, A.Island(i), Color.white);
                ui.bookIcons[i].preserveAspect = true;
                AtC(ui.bookIcons[i].rectTransform, 225, 120, 190, 190);
                ui.bookNames[i] = Txt("Name", p, "???", 38, GameData.Cream, TextAnchor.MiddleCenter, true);
                AtC(ui.bookNames[i].rectTransform, 225, 238, 420, 50); Outlined(ui.bookNames[i]);
                ui.bookCounts[i] = Txt("Count", p, "not yet", 26, GameData.Soft, TextAnchor.MiddleCenter);
                AtC(ui.bookCounts[i].rectTransform, 225, 276, 420, 34);
            }
            ui.bookFooter = Txt("Footer", c, "", 34, GameData.Soft, TextAnchor.MiddleCenter);
            AtC(ui.bookFooter.rectTransform, 540, 1720, 900, 50);
            ui.bookClose = Btn("Close", c, "Close", GameData.Indigo, 44, out _);
            At((RectTransform)ui.bookClose.transform, 340, 1770, 400, 110);
        }

        // ============================================================================= helpers
        public static RectTransform RT(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5; // UI
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        /// <summary>A fixed 1080 x 1920 area centred in its parent (the canvas keeps it fully visible).</summary>
        static RectTransform Frame(string name, RectTransform parent)
        {
            var rt = RT(name, parent);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(FrameW, FrameH);
            rt.anchoredPosition = Vector2.zero;
            return rt;
        }

        public static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.5f);
        }

        /// <summary>Top-left placement: x right and y down from the parent's top-left corner.</summary>
        public static void At(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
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

        static RectTransform Panel(string name, Transform parent, bool dark, float x, float y, float w, float h)
        {
            var img = Img(name, parent, dark ? A.panelDark : A.panel, Color.white, true);
            At(img.rectTransform, x, y, w, h);
            return img.rectTransform;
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
