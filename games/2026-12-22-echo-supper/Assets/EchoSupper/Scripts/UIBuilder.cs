// Echo Supper - builds the whole uGUI hierarchy from code.
// The editor setup (Editor/EchoSupperSetup.cs) calls Build() once and saves the result into the scene;
// GameController calls it at runtime only if the scene has no UI (a safety net).
// Layout: a fixed 1080 x 1920 frame centred on the canvas. Numbers are frame pixels from the top-left corner
// (x right, y down), the same ones the web version uses.
using UnityEngine;
using UnityEngine.UI;

namespace EchoSupper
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
            var fill = Img("Rock", canvasRT, null, GameData.Ink);           // the rock carries on past the frame on tall or wide screens
            Stretch(fill.rectTransform);
            fill.raycastTarget = false;

            ui.root = Frame("GameRoot", canvasRT);
            ui.background = Img("Cave", ui.root, A.cave, Color.white);
            Stretch(ui.background.rectTransform);
            ui.background.raycastTarget = false;
            BuildCave(ui);
            ui.fxLayer = Frame("FxLayer", ui.root);
            BuildTallyAndBanner(ui);
            ui.flash = Img("Flash", canvasRT, null, GameData.Alpha(GameData.Gold, 0f));
            Stretch(ui.flash.rectTransform);
            ui.flash.raycastTarget = false;
            ui.flash.enabled = false;

            BuildTitle(ui, canvasRT);
            BuildDraft(ui, canvasRT);
            BuildOver(ui, canvasRT);
            BuildPause(ui, canvasRT);
            BuildTip(ui, canvasRT);
            BuildTutorial(ui, canvasRT);
            return ui;
        }

        // ----------------------------------------------------------------------------- the cave and HUD
        static void BuildCave(UIRefs ui)
        {
            var layer = Frame("Play", ui.root);
            ui.chrome = layer.gameObject.AddComponent<CanvasGroup>();
            var touch = Img("Touch", layer, null, new Color(0, 0, 0, 0));    // invisible, catches the aiming finger
            At(touch.rectTransform, 0, GameData.FY, 1080, 1360);
            var cave = touch.gameObject.AddComponent<CaveView>();
            ui.cave = cave;
            cave.assets = A;
            cave.frame = ui.root;

            AtC(Pic("MoonGlow", layer, A.glow, GameData.Alpha(Color.white, 0.28f)).rectTransform, 540, 480, 620, 560);
            cave.moon = Pic("Moon", layer, A.moons[0], Color.white);
            AtC(cave.moon.rectTransform, 540, 520, 250, 250);
            cave.dust = new RectTransform[24];
            for (int i = 0; i < cave.dust.Length; i++)
            {
                var d = Pic("Dust" + i, layer, A.particle, GameData.Alpha(GameData.Cream, 0.10f + i % 4 * 0.05f));
                float s = 5 + i % 4 * 2;
                AtC(d.rectTransform, 70 + i * 389 % 940, GameData.FY + 20 + i * 523 % 1220, s, s);
                cave.dust[i] = d.rectTransform;
            }
            var mask = RT("RingMask", layer);                              // rings stay inside the cave
            At(mask, GameData.FX, GameData.FY, GameData.FW, GameData.FH);
            mask.gameObject.AddComponent<RectMask2D>();
            ui.ringLayer = RT("Rings", mask);
            At(ui.ringLayer, -GameData.FX, -GameData.FY, FrameW, FrameH);
            for (int i = 0; i < 3; i++) { cave.crystals[i] = Pic("Crystal" + i, layer, A.crystal, Color.white); cave.crystals[i].gameObject.SetActive(false); }
            cave.callRibbon = Ribbon("CallRibbon", layer);
            cave.mothLayer = Frame("Moths", layer);
            cave.aimRibbon = Ribbon("AimRibbon", layer);
            for (int i = 0; i < cave.aimRings.Length; i++)
            {
                var r = Pic("AimRing" + i, layer, A.ring, GameData.Mint);
                cave.aimRings[i] = r;
                cave.aimFoods[i] = T("Food", r.rectTransform, "", 66, 124, 34, GameData.Mint, TextAnchor.MiddleCenter);
                Outlined(cave.aimFoods[i], GameData.Ink, 3f);
                r.gameObject.SetActive(false);
            }
            for (int i = 0; i < cave.aimAlerts.Length; i++) { cave.aimAlerts[i] = Pic("AimAlert" + i, layer, A.alert, Color.white); cave.aimAlerts[i].enabled = false; }
            for (int i = 0; i < cave.multBadges.Length; i++)
            {
                var b = Pic("Mult" + i, layer, A.badge, GameData.Ink);
                AtC(b.rectTransform, 540, 900, 74, 74);
                var ring = Pic("Ring", b.transform, A.badgeRing, GameData.Mint);
                Stretch(ring.rectTransform);
                cave.multBadges[i] = b;
                cave.multTexts[i] = T("Text", b.rectTransform, "x1", 37, 37, 36, GameData.Mint, TextAnchor.MiddleCenter);
                b.gameObject.SetActive(false);
            }
            var batRT = RT("Bat", layer);
            AtC(batRT, 540, GameData.FY - 8, 0, 0);
            var bat = batRT.gameObject.AddComponent<BatView>();
            bat.assets = A;
            bat.image = Pic("Sprite", batRT, A.Bat(0, Mood.Idle), Color.white);
            var irt = bat.image.rectTransform;
            irt.anchorMin = irt.anchorMax = new Vector2(0.5f, 0.5f);
            irt.pivot = new Vector2(0.5f, 1f);
            irt.sizeDelta = new Vector2(172, 183);
            irt.anchoredPosition = Vector2.zero;
            cave.bat = bat;

            BuildHud(ui, layer);
        }

        public static MothView BuildMoth(RectTransform parent, GameAssets assets)
        {
            var rt = RT("Moth", parent);
            AtC(rt, 0, 0, 0, 0);
            var v = rt.gameObject.AddComponent<MothView>();
            v.assets = assets;
            v.shadow = Centred("Shadow", rt, assets.particle, new Vector2(6, -20), 200, 126);
            v.shadow.color = GameData.Alpha(GameData.Shade, 0.28f);
            v.body = RT("Body", rt);
            Place(v.body, Vector2.zero, 0, 0);
            v.tail = Centred("Tail", v.body, assets.mothTail, new Vector2(0, -30), 240, 260);
            v.wings = Centred("Wings", v.body, assets.moths[0], Vector2.zero, 240, 200);
            v.fuzz = Centred("Fuzz", v.body, assets.mothFuzz, Vector2.zero, 240, 200);
            v.alert = Centred("Alert", rt, assets.alert, new Vector2(50, 52), 32, 40);
            v.tail.enabled = v.fuzz.enabled = v.alert.enabled = false;
            return v;
        }

        static void BuildHud(UIRefs ui, RectTransform p)
        {
            ui.nightText = T("Night", p, "Night 1", 50, 72, 62, GameData.Cream, TextAnchor.MiddleLeft);
            Outlined(ui.nightText, GameData.Ink, 4f);
            ui.nightOf = T("Of", p, "of " + RunState.Nights, 272, 80, 36, GameData.Dim, TextAnchor.MiddleLeft, false);
            ui.scoreText = T("Score", p, "0", 790, 72, 56, GameData.Gold, TextAnchor.MiddleRight);
            ui.pauseBtn = Round("Pause", p, 868, 72, 92, GameData.Plum);
            AtC(Pic("L", ui.pauseBtn.transform, null, Color.white).rectTransform, 36.5f, 46, 11, 34);
            AtC(Pic("R", ui.pauseBtn.transform, null, Color.white).rectTransform, 55.5f, 46, 11, 34);
            ui.muteBtn = Round("Mute", p, 980, 72, 92, GameData.Plum);
            ui.muteIcon = Pic("Icon", ui.muteBtn.transform, A.soundOn, Color.white);
            AtC(ui.muteIcon.rectTransform, 46, 46, 54, 54);

            var meter = Pic("Meter", p, A.meterBg, Color.white);
            ui.meter = meter.rectTransform;
            AtC(ui.meter, 540, 186, 980, 92);
            ui.meterFill = Pic("Fill", ui.meter, A.meterFill, Color.white);
            AtC(ui.meterFill.rectTransform, 490, 46, 964, 64);
            ui.meterFill.type = Image.Type.Filled;
            ui.meterFill.fillMethod = Image.FillMethod.Horizontal;
            ui.meterFill.fillAmount = 0f;
            ui.headIcon = Pic("Head", ui.meter, A.heads[0], Color.white);
            AtC(ui.headIcon.rectTransform, 52, 42, 112, 112);
            ui.foodText = T("Food", ui.meter, "0 / 40", 510, 46, 50, GameData.Cream, TextAnchor.MiddleCenter);
            Outlined(ui.foodText, GameData.Ink, 4f);
            T("Unit", ui.meter, "food", 946, 46, 32, GameData.Cream, TextAnchor.MiddleRight, false);

            T("CallsLabel", p, "Calls", 50, 276, 36, GameData.Dim, TextAnchor.MiddleLeft, false);
            for (int i = 0; i < ui.callPips.Length; i++) { ui.callPips[i] = Pic("Call" + i, p, A.callPip, GameData.Mint); AtC(ui.callPips[i].rectTransform, 180 + i * 68, 276, 56, 56); }
            ui.bouncesText = T("Bounces", p, "4 bounces", 1030, 276, 36, GameData.Dim, TextAnchor.MiddleRight, false);
            ui.helper = T("Helper", p, "", 540, 1642, 38, GameData.Cream, TextAnchor.MiddleCenter, false);

            Traits(p, "Mine", 50, A.heads[0], "Pip", GameData.Mint, ui.mineSlots, ui.mineIcons, ui.mineRings, out ui.mineHead, out ui.mineName);
            Traits(p, "Theirs", 550, A.headMoth, "Moths", GameData.Gold, ui.theirSlots, ui.theirIcons, ui.theirRings, out _, out _);
        }

        static void Traits(RectTransform parent, string name, float x, Sprite headSprite, string who, Color col, Button[] slots, Image[] icons, Image[] rings, out Image head, out Text label)
        {
            var p = Panel(name, parent, A.panelDark, x, 1692, 480, 190);
            head = Pic("Head", p, headSprite, Color.white);
            AtC(head.rectTransform, 54, 42, 74, 74);
            label = T("Name", p, who, 98, 42, 38, col, TextAnchor.MiddleLeft);
            for (int i = 0; i < 6; i++)
            {
                slots[i] = Round("Slot" + i, p, 56 + i * 73.5f, 128, 70, GameData.Slot);
                rings[i] = Pic("Ring", slots[i].transform, A.badgeRing, col);
                Stretch(rings[i].rectTransform);
                icons[i] = Pic("Icon", slots[i].transform, null, Color.white);
                AtC(icons[i].rectTransform, 35, 35, 56, 56);
            }
        }

        static void BuildTallyAndBanner(UIRefs ui)
        {
            var g = RT("Tally", ui.root);
            AtC(g, 540, 1000, 0, 0);
            ui.tallyGroup = Quiet(g);
            ui.tally = T("Total", g, "", 0, 0, 150, GameData.Cream, TextAnchor.MiddleCenter);
            Outlined(ui.tally, GameData.Ink, 8f);
            ui.tallySub = T("Sub", g, "", 0, 110, 50, GameData.Mint, TextAnchor.MiddleCenter);
            Outlined(ui.tallySub, GameData.Ink, 4f);

            var b = RT("Banner", ui.root);
            AtC(b, 540, 940, 780, 280);
            ui.banner = Quiet(b);
            var back = Panel("Back", b, A.panelDark, 0, 0, 780, 280);
            ui.bannerTitle = T("Title", back, "", 390, 98, 104, GameData.Cream, TextAnchor.MiddleCenter);
            Outlined(ui.bannerTitle, GameData.Ink, 6f);
            ui.bannerSub = T("Sub", back, "", 390, 202, 48, GameData.Gold, TextAnchor.MiddleCenter, false);
        }
        static CanvasGroup Quiet(RectTransform rt)
        {
            var g = rt.gameObject.AddComponent<CanvasGroup>();
            g.alpha = 0f; g.blocksRaycasts = false; g.interactable = false;
            return g;
        }

        // ----------------------------------------------------------------------------- screens
        /// <summary>A full-screen dim layer with a 1080 x 1920 content area.</summary>
        static CanvasGroup Overlay(string name, RectTransform parent, float dim, out RectTransform content)
        {
            var bg = Img(name, parent, null, GameData.Alpha(GameData.Shade, dim));
            Stretch(bg.rectTransform);
            content = Frame("Content", bg.rectTransform);
            return Quiet(bg.rectTransform);
        }

        static void BuildTitle(UIRefs ui, RectTransform parent)
        {
            ui.title = Overlay("Title", parent, 0.12f, out var c);
            AtC(Pic("Logo", c, A.logo, Color.white).rectTransform, 540, 300, 900, 468);
            var tag = T("Tagline", c, "Bounce your call. Catch your supper.", 540, 566, 46, GameData.Cream, TextAnchor.MiddleCenter);
            Outlined(tag, GameData.Ink, 4f);
            var rays = Pic("Rays", c, A.rays, GameData.Alpha(Color.white, 0.16f));
            ui.rays = rays.rectTransform;
            AtC(ui.rays, 540, 850, 900, 900);
            AtC(Pic("Glow", c, A.glow, GameData.Alpha(Color.white, 0.35f)).rectTransform, 540, 850, 700, 700);
            ui.titleBatImg = Pic("Bat", c, A.Bat(0, Mood.Idle), Color.white);
            ui.titleBat = ui.titleBatImg.rectTransform;
            AtC(ui.titleBat, 540, 650, 440, 467.5f);
            ui.titleBat.pivot = new Vector2(0.5f, 1f);
            ui.titleLock = Pic("Lock", c, A.padlock, Color.white);
            AtC(ui.titleLock.rectTransform, 540, 1010, 90, 90);
            for (int i = 0; i < 3; i++) ui.titleMoths[i] = BuildMoth(c, A);
            ui.prevBtn = Round("Prev", c, 110, 890, 116, GameData.Plum);
            AtC(Pic("Arrow", ui.prevBtn.transform, A.arrow, Color.white).rectTransform, 52, 58, 66, 66);
            ui.nextBtn = Round("Next", c, 970, 890, 116, GameData.Plum);
            var arrow = Pic("Arrow", ui.nextBtn.transform, A.arrow, Color.white).rectTransform;
            AtC(arrow, 64, 58, 66, 66);
            arrow.localRotation = Quaternion.Euler(0, 0, 180);
            var p = Panel("BatPanel", c, A.panel, 190, 1160, 700, 190);
            ui.batName = T("Name", p, "Pip", 350, 52, 62, GameData.Ink, TextAnchor.MiddleCenter);
            ui.batDesc = T("Desc", p, "", 350, 124, 32, GameData.Soft, TextAnchor.MiddleCenter, false);
            ui.playBtn = Btn("Play", c, "Play", 80, GameData.Apricot, 210, 1400, 660, 170, out ui.playLabel);
            ui.howBtn = Btn("How", c, "How to play", 42, GameData.Cream, 210, 1600, 420, 116, out _);
            ui.titleMuteBtn = Btn("Sound", c, "", 42, GameData.Cream, 660, 1600, 210, 116, out _);
            ui.titleMuteIcon = Pic("Icon", ui.titleMuteBtn.transform, A.soundOn, GameData.Ink);
            AtC(ui.titleMuteIcon.rectTransform, 105, 52, 68, 68);
            ui.bestText = T("Best", c, "", 540, 1778, 44, GameData.Cream, TextAnchor.MiddleCenter, false);
        }

        static void BuildTutorial(UIRefs ui, RectTransform parent)
        {
            ui.tutorial = Overlay("Tutorial", parent, 0.72f, out var c);
            Panel("Panel", c, A.panel, 70, 330, 940, 1230);
            T("Title", c, "How to catch supper", 540, 412, 66, GameData.Ink, TextAnchor.MiddleCenter);
            var rim = Img("CaveRim", c, A.button, GameData.Clay, true);
            At(rim.rectTransform, 112, 472, 856, 464);
            var inner = Img("CaveInner", c, A.button, GameData.Slot, true);
            At(inner.rectTransform, 122, 482, 836, 444);
            ui.tutRibbon = Ribbon("Ribbon", c);
            AtC(Pic("Bat", c, A.Bat(0, Mood.Call), Color.white).rectTransform, 540, 548, 120, 127.5f);
            ui.tutMothA = BuildMoth(c, A);
            ui.tutMothB = BuildMoth(c, A);
            ui.tutFood = T("Food", c, "+4", 690, 816, 60, GameData.Mint, TextAnchor.MiddleCenter);
            Outlined(ui.tutFood, GameData.Ink, 4f);
            Vector2[] at = { new Vector2(930, 720), new Vector2(420, 890) };
            for (int i = 0; i < 2; i++)
            {
                ui.tutBadges[i] = Pic("Mult" + i, c, A.badge, GameData.Ink);
                AtC(ui.tutBadges[i].rectTransform, at[i].x, at[i].y, 74, 74);
                T("Text", ui.tutBadges[i].rectTransform, "x" + (i + 1), 37, 37, 36, GameData.Mint, TextAnchor.MiddleCenter);
            }
            string[] lines = { "Drag to aim, let go to call.", "A direct call only startles moths. It has to bounce first.", "Each bounce is worth more: x1, x2, x3.", "Fill the belly before your calls run out." };
            Color[] cols = { GameData.Apricot, GameData.Clay, GameData.Mint, GameData.Gold };
            for (int i = 0; i < 4; i++)
            {
                float y = 988 + i * 104;
                var b = Pic("Dot" + i, c, A.badge, cols[i]);
                AtC(b.rectTransform, 160, y, 62, 62);
                T("N", b.rectTransform, (i + 1).ToString(), 31, 31, 38, GameData.Ink, TextAnchor.MiddleCenter);
                Para("Line" + i, c, lines[i], 39, GameData.Ink, 220, y - (i == 1 ? 21 : 0), 740, 43);
            }
            ui.tutBtn = Btn("GotIt", c, "Got it", 56, GameData.Apricot, 310, 1400, 460, 122, out _);
        }

        static void BuildDraft(UIRefs ui, RectTransform parent)
        {
            ui.draft = Overlay("Draft", parent, 0.91f, out var c);
            ui.draftTitle = T("Title", c, "Night 1 done", 540, 150, 84, GameData.Cream, TextAnchor.MiddleCenter);
            T("Sub", c, "Take one card. The moths get the other.", 540, 246, 46, GameData.Gold, TextAnchor.MiddleCenter, false);
            for (int k = 0; k < 2; k++)
            {
                float y = 330 + k * 600;
                var r = new CardRefs();
                var take = Img("TakeGlow" + k, c, A.button, GameData.Mint, true);
                At(take.rectTransform, 74, y - 14, 932, 580);
                var give = Img("GiveGlow" + k, c, A.button, GameData.Gold, true);
                At(give.rectTransform, 78, y - 10, 924, 572);
                take.raycastTarget = give.raycastTarget = false;
                r.takeGlow = take.gameObject;
                r.giveGlow = give.gameObject;
                var card = Img("Card" + k, c, A.card, Color.white, true);
                At(card.rectTransform, 88, y, 904, 548);
                r.button = MakeButton(card);
                var cr = card.rectTransform;
                AtC(Pic("Disc", cr, A.badge, GameData.Slot).rectTransform, 122, 118, 190, 190);
                r.icon = Pic("Icon", cr, null, Color.white);
                AtC(r.icon.rectTransform, 122, 118, 150, 150);
                r.name = T("Name", cr, "", 242, 118, 74, GameData.Cream, TextAnchor.MiddleLeft);
                r.batRow = Row(cr, "Bat", 222, A.heads[0], "You", GameData.Mint, out r.batHead, out r.batText, out r.batBack);
                r.mothRow = Row(cr, "Moth", 374, A.headMoth, "Moths", GameData.Gold, out _, out r.mothText, out r.mothBack);
                ui.cards[k] = r;
            }
            ui.draftHint = T("Hint", c, "Tap a card to compare", 540, 1640, 42, GameData.Dim, TextAnchor.MiddleCenter, false);
            ui.takeBtn = Btn("Take", c, "", 60, GameData.Mint, 160, 1570, 760, 158, out ui.takeLabel);
            ui.draftGoal = T("Goal", c, "", 540, 1800, 40, GameData.Cream, TextAnchor.MiddleCenter, false);
        }

        static CanvasGroup Row(RectTransform card, string name, float y, Sprite headSprite, string who, Color col, out Image head, out Text text, out Image back)
        {
            back = Img(name + "Row", card, A.button, GameData.Row, true);
            back.raycastTarget = false;
            At(back.rectTransform, 32, y, 840, 138);
            head = Pic("Head", back.transform, headSprite, Color.white);
            AtC(head.rectTransform, 69, 69, 110, 110);
            T("Who", back.rectTransform, who, 142, 34, 34, col, TextAnchor.MiddleLeft);
            text = Para("Text", back.rectTransform, "", 36, GameData.Cream, 142, 72, 684, 38);
            var g = back.gameObject.AddComponent<CanvasGroup>();
            g.blocksRaycasts = false;
            return g;
        }

        static void BuildOver(UIRefs ui, RectTransform parent)
        {
            ui.over = Overlay("GameOver", parent, 0.86f, out var c);
            Panel("Panel", c, A.panel, 90, 270, 900, 1130);
            ui.overTitle = T("Title", c, "", 540, 372, 78, GameData.Ink, TextAnchor.MiddleCenter);
            ui.overDisc = Pic("Disc", c, A.badge, GameData.Apricot);
            AtC(ui.overDisc.rectTransform, 540, 640, 400, 400);
            ui.overBat = Pic("Bat", c, null, Color.white);
            AtC(ui.overBat.rectTransform, 540, 630, 320, 340);
            ui.overDetail = T("Detail", c, "", 540, 884, 42, GameData.Soft, TextAnchor.MiddleCenter, false);
            ui.overScore = T("Score", c, "0", 540, 990, 132, GameData.Ink, TextAnchor.MiddleCenter);
            var nb = Img("NewBest", c, A.button, GameData.Gold, true);
            nb.raycastTarget = false;
            ui.newBest = nb.rectTransform;
            AtC(ui.newBest, 850, 940, 240, 92);
            ui.newBest.localRotation = Quaternion.Euler(0, 0, 8);
            T("Text", ui.newBest, "New best!", 120, 43, 40, GameData.Ink, TextAnchor.MiddleCenter);
            ui.overBest = T("Best", c, "", 540, 1092, 38, GameData.Soft, TextAnchor.MiddleCenter, false);
            ui.overStats = T("Stats", c, "", 540, 1146, 38, GameData.Soft, TextAnchor.MiddleCenter, false);
            ui.overMain = Btn("Main", c, "", 64, GameData.Apricot, 210, 1204, 660, 150, out ui.overMainLabel);
            var join = Panel("Join", c, A.card, 150, 1440, 780, 170);
            ui.joinPanel = join.gameObject;
            ui.joinBat = Pic("Bat", join, null, Color.white);
            AtC(ui.joinBat.rectTransform, 100, 82, 140, 149);
            ui.joinTitle = T("Title", join, "", 200, 54, 44, GameData.Gold, TextAnchor.MiddleLeft);
            ui.joinDesc = T("Desc", join, "", 200, 112, 32, GameData.Cream, TextAnchor.MiddleLeft, false);
            ui.overMenu = Btn("Menu", c, "Menu", 48, GameData.Cream, 340, 1660, 400, 120, out _);
        }

        static void BuildPause(UIRefs ui, RectTransform parent)
        {
            ui.pause = Overlay("Pause", parent, 0.72f, out var c);
            Panel("Panel", c, A.panel, 170, 560, 740, 760);
            T("Title", c, "Paused", 540, 660, 80, GameData.Ink, TextAnchor.MiddleCenter);
            ui.pauseContinue = Btn("Continue", c, "Continue", 58, GameData.Apricot, 250, 760, 580, 140, out _);
            Color pale = Color.Lerp(GameData.Cream, GameData.Apricot, 0.35f);
            ui.pauseRestart = Btn("Restart", c, "Start over", 50, pale, 250, 930, 580, 130, out _);
            ui.pauseMenu = Btn("Menu", c, "Menu", 50, pale, 250, 1090, 580, 130, out _);
        }

        static void BuildTip(UIRefs ui, RectTransform parent)
        {
            ui.tip = Overlay("Tip", parent, 0.45f, out var c);
            ui.tipClose = ui.tip.gameObject.AddComponent<Button>();                 // tap anywhere to close
            ui.tipClose.transition = Selectable.Transition.None;
            Panel("Card", c, A.panel, 110, 1330, 860, 320).GetComponent<Image>().raycastTarget = false;
            ui.tipRing = Pic("Ring", c, A.badgeRing, GameData.Clay);
            AtC(ui.tipRing.rectTransform, 230, 1478, 214, 214);
            ui.tipIcon = Pic("Icon", c, null, Color.white);
            AtC(ui.tipIcon.rectTransform, 230, 1478, 170, 170);
            ui.tipName = T("Name", c, "", 365, 1410, 56, GameData.Ink, TextAnchor.MiddleLeft);
            ui.tipDesc = Para("Desc", c, "", 40, GameData.Soft, 365, 1482, 580, 46);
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

        static EchoRibbon Ribbon(string name, RectTransform parent)
        {
            var r = Frame(name, parent).gameObject.AddComponent<EchoRibbon>();
            r.raycastTarget = false;
            return r;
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
            var img = Pic(name, parent, sprite, Color.white);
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

        /// <summary>An image that never blocks touches.</summary>
        static Image Pic(string name, Transform parent, Sprite sprite, Color color)
        {
            var img = Img(name, parent, sprite, color);
            img.raycastTarget = false;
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

        /// <summary>One line of text. x is its left end, middle or right end, depending on align; y is its middle.</summary>
        static Text T(string name, RectTransform parent, string text, float x, float y, int size, Color color, TextAnchor align, bool heavy = true)
        {
            var t = Txt(name, parent, heavy ? A.fontHeavy : A.fontBold, text, size, color, align);
            var rt = t.rectTransform;
            AtC(rt, x, y, 900, size * 1.7f);
            rt.pivot = new Vector2(align == TextAnchor.MiddleLeft ? 0f : align == TextAnchor.MiddleRight ? 1f : 0.5f, 0.5f);
            return t;
        }

        /// <summary>Wrapped lines, left aligned. y is the middle of the first line, lineHeight the distance to the next.</summary>
        static Text Para(string name, RectTransform parent, string text, int size, Color color, float x, float y, float w, float lineHeight)
        {
            const float Ascent = 1.078f, Line = 1.602f;                  // Baloo 2's own metrics
            var t = Txt(name, parent, A.fontBold, text, size, color, TextAnchor.UpperLeft);
            At(t.rectTransform, x, y - size * (Ascent - 0.29f), w, size * 1.7f);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.lineSpacing = lineHeight / (size * Line);
            return t;
        }

        public static void Outlined(Text t, Color color, float width)
        {
            // two passes at different angles read as a round outline
            var a = t.gameObject.AddComponent<Outline>();
            a.effectColor = color;
            a.effectDistance = new Vector2(width, -width);
            var b = t.gameObject.AddComponent<Outline>();
            b.effectColor = color;
            b.effectDistance = new Vector2(width * 0.4f, -width * 0.4f);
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

        static Button Round(string name, Transform parent, float x, float y, float size, Color color)
        {
            var img = Img(name, parent, A.badge, color);
            AtC(img.rectTransform, x, y, size, size);
            return MakeButton(img);
        }

        static Button Btn(string name, Transform parent, string label, int size, Color color, float x, float y, float w, float h, out Text text)
        {
            var img = Img(name, parent, A.button, color, true);
            At(img.rectTransform, x, y, w, h);
            text = T("Label", img.rectTransform, label, w / 2, h / 2 - 5, size, GameData.Ink, TextAnchor.MiddleCenter);
            return MakeButton(img);
        }
    }
}
