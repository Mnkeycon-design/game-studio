// Tiffin Rush - builds the whole uGUI hierarchy from code.
// The editor setup (Editor/TiffinRushSetup.cs) calls Build() once and saves the result into the scene;
// GameController calls it at runtime only if the scene has no UI (a safety net).
// Layout: a fixed 1080 x 1920 frame centred on the canvas. Numbers are frame pixels from the top-left corner
// (x right, y down), the same ones the web version uses.
using UnityEngine;
using UnityEngine.UI;

namespace TiffinRush
{
    public static class UIBuilder
    {
        public const float FrameW = 1080f, FrameH = 1920f;
        const TextAnchor L = TextAnchor.MiddleLeft, C = TextAnchor.MiddleCenter, R = TextAnchor.MiddleRight;
        static GameAssets A;

        public static UIRefs Build(Canvas canvas, GameAssets assets)
        {
            A = assets;
            var ui = new UIRefs { canvas = canvas };
            var canvasRT = (RectTransform)canvas.transform;
            // ink fills whatever a tall or wide screen shows past the frame, and the platform carries on below it
            Stretch(Pic("Fill", canvasRT, null, GameData.Ink).rectTransform);
            ui.root = Frame("GameRoot", canvasRT);
            AtC(Pic("PlatformBelow", ui.root, null, new Color(0.18f, 0.18f, 0.455f)).rectTransform, 540, 2210, FrameW + 40, 600);
            AtC(Pic("Street", ui.root, A.street, Color.white).rectTransform, 540, 960, FrameW + 16, FrameH + 28);

            BuildPlay(ui);
            BuildBannerAndToast(ui);
            ui.flash = Pic("Flash", canvasRT, null, GameData.Alpha(GameData.Cream, 0f));
            Stretch(ui.flash.rectTransform);
            ui.flash.enabled = false;

            BuildTitle(ui, canvasRT);
            BuildAlbum(ui, canvasRT);
            BuildChai(ui, canvasRT);
            BuildOver(ui, canvasRT);
            BuildPause(ui, canvasRT);
            BuildTutorial(ui, canvasRT);
            return ui;
        }

        // ----------------------------------------------------------------------------- the street, bikes and platform
        static void BuildPlay(UIRefs ui)
        {
            var layer = Frame("Play", ui.root);
            ui.play = layer.gameObject.AddComponent<CanvasGroup>();
            var riders = Frame("Riders", layer);
            for (int i = 2; i >= 0; i--) { ui.riders[i] = BuildBike(riders, i, "Rider"); ui.riders[i].gameObject.SetActive(false); }
            var bikes = Frame("Bikes", layer);
            for (int i = 0; i < 3; i++) ui.bikes[i] = BuildBike(bikes, i, "Bike");
            ui.tumbleLayer = Frame("Tumble", layer);

            ui.rainShade = Pic("RainShade", layer, null, new Color(0.137f, 0.235f, 0.47f, 0.16f));
            At(ui.rainShade.rectTransform, -10, -10, FrameW + 20, 1434);
            var rain = Frame("Rain", ui.rainShade.rectTransform);
            At(rain, 10, 10, FrameW, 1424);
            for (int i = 0; i < ui.rain.Length; i++)
            {
                ui.rain[i] = Pic("Drop" + i, rain, A.raindrop, GameData.Alpha(Color.white, 0.55f)).rectTransform;
                AtC(ui.rain[i], 0, -100, 8, 46);
                ui.rain[i].localRotation = Quaternion.Euler(0, 0, -7f);
            }

            for (int i = 0; i < 3; i++) ui.tags[i] = BuildTag(layer, i);
            ui.train = Pic("Train", layer, A.train, Color.white).rectTransform;
            At(ui.train, -1300, 1130, 1244, 314);
            ui.train.gameObject.SetActive(false);
            BuildTopBoard(ui, layer);
            BuildPlatform(ui, layer);
        }

        public static BoxView BuildBox(Transform parent, GameAssets assets, string name = "Box")
        {
            var rt = RT(name, parent);
            Place(rt, Vector2.zero, 0, 0);
            var v = rt.gameObject.AddComponent<BoxView>();
            v.assets = assets;
            v.rt = rt;
            v.group = Quiet(rt);
            v.group.alpha = 1f;
            v.body = Pic("Body", rt, assets.boxes[0], Color.white);
            Place(v.body.rectTransform, Vector2.zero, 156, 74);
            v.number = Line("Number", rt, assets.fontSign, true, "1", 0, 6, 40, GameData.Ink, C);
            return v;
        }
        /// <summary>A box placed with frame pixels instead of around its parent's centre.</summary>
        static BoxView FrameBox(RectTransform parent, string name)
        {
            var b = BuildBox(parent, A, name);
            b.rt.anchorMin = b.rt.anchorMax = new Vector2(0, 1);
            return b;
        }

        static BikeView BuildBike(RectTransform parent, int lane, string name)
        {
            var rt = RT(name + lane, parent);
            AtC(rt, GameData.LaneX[lane], GameData.Crate, 0, 0);
            var v = rt.gameObject.AddComponent<BikeView>();
            v.assets = A; v.lane = lane; v.rt = rt;
            v.group = Quiet(rt);
            v.group.alpha = 1f;
            Centred("Shadow", rt, A.badge, new Vector2(-20, -177), 330, 34).color = GameData.Alpha(GameData.Ink, 0.18f);
            v.person = Centred("Person", rt, A.Person(lane, Pose.Idle), new Vector2(-158, 25), 200, 420);
            v.personRT = v.person.rectTransform;
            Centred("Bicycle", rt, A.bike, new Vector2(0, -76), 260, 232);

            v.level = RT("Level", rt).gameObject;
            var lv = (RectTransform)v.level.transform;
            Place(lv, new Vector2(0, -26), 0, 0);
            PillShape("Rim", lv, Vector2.zero, 124, 20, GameData.Ink);
            v.levelFill = PillShape("Fill", lv, Vector2.zero, 114, 12, GameData.Sky);
            Centred("Middle", lv, null, Vector2.zero, 4, 18).color = GameData.Ink;
            var dot = Centred("Dot", lv, A.badge, Vector2.zero, 28, 28);
            dot.color = GameData.Ink;
            Centred("DotFill", dot.transform, A.badge, Vector2.zero, 20, 20).color = GameData.Marigold;
            v.levelDot = dot.rectTransform;
            v.level.SetActive(false);

            for (int i = 0; i < v.boxes.Length; i++) { v.boxes[i] = BuildBox(rt, A, "Box" + i); v.boxes[i].gameObject.SetActive(false); }
            for (int i = 0; i < v.chips.Length; i++)
            {
                v.chips[i] = RT("Chip" + i, rt);
                Place(v.chips[i], Vector2.zero, 0, 0);
                Centred("Rim", v.chips[i], A.badge, Vector2.zero, 50, 50).color = GameData.Ink;
                v.chipFills[i] = Centred("Fill", v.chips[i], A.badge, Vector2.zero, 41, 41);
                v.chipTexts[i] = Line("Text", v.chips[i], A.fontSign, true, "+1", 0, 0, 25, GameData.Ink, C);
                v.chips[i].gameObject.SetActive(false);
            }
            v.pill = PillShape("Pill", rt, Vector2.zero, 190, 54, GameData.Ink).rectTransform;
            v.pillText = Fit(Line("Text", v.pill, A.fontSign, true, "", 95, 27, 36, GameData.Marigold, C), 164);
            v.pill.gameObject.SetActive(false);
            return v;
        }

        static TagView BuildTag(RectTransform parent, int lane)
        {
            const float W = 340, H = 212;
            var rt = RT("Tag" + lane, parent);
            AtC(rt, GameData.TagX[lane], 1200 + H / 2, W, H);
            var v = rt.gameObject.AddComponent<TagView>();
            v.assets = A; v.lane = lane; v.rt = rt;
            v.back = Img("Back", rt, A.tag, GameData.Paper, 34);
            v.back.raycastTarget = false;
            At(v.back.rectTransform, 0, 0, W, H);

            var ready = Child("Ready", rt, W, H);
            v.ready = ready.gameObject;
            v.line = Pic("Line", ready, null, GameData.Vermilion);
            At(v.line.rectTransform, 7, 18, 11, 96);
            v.stop = Fit(T("Stop", ready, "", 30, 36, 38, GameData.Ink, L), 165);
            v.progress = T("Progress", ready, "", 250, 37, 29, GameData.Soft, R, false);
            AtC(Pic("PayRim", ready, A.badge, GameData.Ink).rectTransform, W - 40, 30, 84, 84);
            v.payFill = Pic("Pay", ready, A.badge, GameData.Vermilion);
            AtC(v.payFill.rectTransform, W - 40, 30, 72, 72);
            v.pay = Fit(T("PayText", ready, "x2", W - 40, 29, 34, GameData.Paper, C), 60);
            v.order = Para("Order", ready, "", 31, GameData.Ink, 30, 76, 272, 30);
            v.sendImage = Img("Send", ready, A.button, GameData.Marigold, 38);
            v.sendImage.raycastTarget = false;
            At(v.sendImage.rectTransform, 14, 124, W - 28, 80);
            v.sendText = Fit(T("SendText", ready, "", W / 2, 159, 42, GameData.Ink, C), W - 70);

            var busy = Child("Busy", rt, W, H);
            v.busy = busy.gameObject;
            v.busyText = T("Text", busy, "On the way", W / 2, 74, 40, GameData.Soft, C);
            var rim = Img("Rim", busy, A.pill, GameData.Ink, 13);
            At(rim.rectTransform, 40, 122, W - 80, 26);
            v.busyFillImage = Img("Fill", busy, A.pill, GameData.Teal, 8);
            rim.raycastTarget = v.busyFillImage.raycastTarget = false;
            v.busyFill = v.busyFillImage.rectTransform;
            At(v.busyFill, 45, 127, 250, 16);
            v.busy.SetActive(false);

            var touch = Img("Touch" + lane, parent, null, new Color(0, 0, 0, 0));     // invisible: the whole lane sends the bike
            At(touch.rectTransform, GameData.TagX[lane] - 176, 420, 352, 994);
            v.touch = MakeButton(touch);
            v.touch.transition = Selectable.Transition.None;
            return v;
        }

        static void BuildTopBoard(UIRefs ui, RectTransform p)
        {
            Panel("Board", p, A.board, 20, 18, 1040, 160, 30);
            ui.trainText = T("Train", p, "Train 1", 58, 68, 58, GameData.Cream, L);
            T("Of", p, "of " + GameData.Trains.Length, 60, 128, 34, GameData.Dim, L, false);
            AtC(Pic("Coin", p, A.coin, Color.white).rectTransform, 200, 128, 44, 44);
            ui.scoreText = Fit(T("Score", p, "0", 232, 128, 38, GameData.Marigold, L), 165);
            ui.pauseBtn = Round("Pause", p, A.pause, 862, 98, 48, out _);
            ui.muteBtn = Round("Mute", p, A.soundOn, 982, 98, 48, out ui.muteIcon);

            // one second of play is one minute on this clock, and lunch is at one
            ui.clock = RT("Clock", p);
            AtC(ui.clock, 540, 128, 238, 238);
            Stretch(Pic("Face", ui.clock, A.clock, Color.white).rectTransform);
            ui.hourHand = Hand("Hour", ui.clock, A.handHour, 18, 54);
            ui.minuteHand = Hand("Minute", ui.clock, A.handMinute, 18, 82);
            Centred("Pin", ui.clock, A.badge, new Vector2(0, 2), 22, 22).color = GameData.Ink;
            ui.countdown = T("Countdown", ui.clock, "", 119, 119, 96, GameData.Vermilion, C);
            Outlined(ui.countdown, GameData.Paper, 7f);
            ui.countdown.enabled = false;

            ui.meter = Pic("Meter", p, A.meterBg, Color.white).rectTransform;
            AtC(ui.meter, 540, 292, 980, 78);
            ui.meterFill = Pic("Fill", ui.meter, A.meterFill, Color.white);
            AtC(ui.meterFill.rectTransform, 490, 39, 960, 58);
            ui.meterFill.type = Image.Type.Filled;
            ui.meterFill.fillMethod = Image.FillMethod.Horizontal;
            ui.meterFill.fillAmount = 0f;
            ui.meterText = T("Tips", ui.meter, "0 / 300", 490, 37, 42, GameData.Paper, C);
            Outlined(ui.meterText, GameData.Ink, 4f);
        }
        static RectTransform Hand(string name, RectTransform clock, Sprite s, float w, float h)
        {
            var rt = Centred(name, clock, s, new Vector2(0, 2), w, h).rectTransform;
            rt.pivot = new Vector2(0.5f, 8f / h);
            return rt;
        }

        static void BuildPlatform(UIRefs ui, RectTransform p)
        {
            var touch = Img("Platform", p, null, new Color(0, 0, 0, 0));              // invisible, catches the flicking finger
            At(touch.rectTransform, 0, GameData.PlatformY, FrameW, FrameH - GameData.PlatformY + 400);
            var v = touch.gameObject.AddComponent<PlatformView>();
            ui.platform = v;
            v.assets = A;
            v.frame = ui.root;
            var f = Frame("PlatformArt", p);
            v.sign = RT("Sign", f).gameObject;
            var sign = (RectTransform)v.sign.transform;
            AtC(sign, 196, 1690, 340, 260);
            Stretch(Pic("Board", sign, A.sign, Color.white).rectTransform);
            v.news = Para("News", sign, "", 34, GameData.Ink, 170, 68, 280, 38, true);
            AtC(Pic("Cart", f, A.cart, Color.white).rectTransform, 742, GameData.CartY + 50, 660, 176);
            v.nextLabel = T("Next", f, "Next", 880, 1566, 34, GameData.Dim, C, false);
            for (int i = 0; i < v.chevrons.Length; i++) { v.chevrons[i] = Pic("Chevron" + i, f, A.chevron, GameData.Marigold); AtC(v.chevrons[i].rectTransform, GameData.HomeX, 1590, 84, 60); }
            v.next2 = FrameBox(f, "Next2");
            v.next1 = FrameBox(f, "Next1");
            for (int i = 0; i < v.dots.Length; i++)
            {
                v.dots[i] = Pic("Dot" + i, f, A.badge, GameData.Ink);
                AtC(v.dots[i].rectTransform, 0, 0, 24, 24);
                v.dotFills[i] = Centred("Fill", v.dots[i].transform, A.badge, Vector2.zero, 16, 16);
            }
            v.ghost = FrameBox(f, "Ghost");
            v.tipWarning = T("TipWarning", f, "Will tip!", 0, 0, 40, GameData.Vermilion, C);
            Outlined(v.tipWarning, GameData.Paper, 3f);
            v.hand = FrameBox(f, "Hand");
            v.helper = T("Helper", f, "", 540, 1500, 38, GameData.Cream, C, false);
            for (int i = 0; i < v.helpBacks.Length; i++)
            {
                v.helpBacks[i] = Pic("Help" + i, f, A.badge, GameData.Cream);
                AtC(v.helpBacks[i].rectTransform, 74 + i * 96, 1868, 86, 86);
                v.helpIcons[i] = Centred("Icon", v.helpBacks[i].transform, A.helps[0], Vector2.zero, 64, 64);
            }
        }

        static void BuildBannerAndToast(UIRefs ui)
        {
            var g = RT("Toast", ui.root);
            AtC(g, 190, 1640, 0, 0);
            ui.toast = Quiet(g);
            var card = RT("Card", g);
            Place(card, Vector2.zero, 0, 0);
            card.localRotation = Quaternion.Euler(0, 0, 3.5f);
            ui.toastStamp = Centred("Stamp", card, A.stamps[0], new Vector2(0, 10), 190, 228);
            ui.toastStar = Centred("Star", card, A.starSilver, new Vector2(80, 104), 76, 76);
            ui.toastMark = Centred("Postmark", card, A.postmark, new Vector2(56, -60), 130, 130);
            ui.toastMark.color = GameData.Alpha(Color.white, 0.8f);
            ui.toastMark.rectTransform.localRotation = Quaternion.Euler(0, 0, -17f);
            ui.toastText = Line("Text", g, A.fontSign, true, "", 0, 142, 44, GameData.Marigold, C);
            Outlined(ui.toastText, GameData.Ink, 4f);

            ui.fxLayer = Frame("FxLayer", ui.root);

            var b = RT("Banner", ui.root);
            AtC(b, 540, 660, 860, 270);
            ui.banner = Quiet(b);
            var back = Panel("Back", b, A.panel, 0, 0, 860, 270, 44);
            ui.bannerTitle = Fit(T("Title", back, "", 430, 99, 104, GameData.Vermilion, C), 780);
            ui.bannerSub = Fit(T("Sub", back, "", 430, 201, 42, GameData.Ink, C, false), 780);
        }

        // ----------------------------------------------------------------------------- screens
        static CanvasGroup Quiet(RectTransform rt)
        {
            var g = rt.gameObject.AddComponent<CanvasGroup>();
            g.alpha = 0f; g.blocksRaycasts = false; g.interactable = false;
            return g;
        }
        /// <summary>A full-screen colour with a 1080 x 1920 content area. It blocks touches to whatever is behind it.</summary>
        static CanvasGroup Overlay(string name, RectTransform parent, Color color, out RectTransform content)
        {
            var bg = Img(name, parent, null, color);
            Stretch(bg.rectTransform);
            content = Frame("Content", bg.rectTransform);
            return Quiet(bg.rectTransform);
        }
        static RectTransform Rays(RectTransform c, Color color)
        {
            var r = Pic("Rays", c, A.rays, color).rectTransform;
            AtC(r, 540, 800, 2900, 2900);
            return r;
        }

        static void BuildTitle(UIRefs ui, RectTransform parent)
        {
            ui.title = Overlay("Title", parent, new Color(0, 0, 0, 0), out var c);
            for (int i = 0; i < 3; i++) ui.titleBikes[i] = BuildBike(c, i, "TitleBike");
            ui.logo = Pic("Logo", c, A.logo, Color.white).rectTransform;
            AtC(ui.logo, 540, 300, 960, 448);
            Fit(T("Tagline", c, "Stack them. Match them. Feed Mumbai by one.", 540, 1262, 44, GameData.Ink, C, false), 1000);
            ui.playBtn = Btn("Play", c, "Play", 92, GameData.Marigold, 190, 1310, 700, 176, out _);
            ui.albumBtn = Btn("Album", c, "", 50, GameData.Cream, 110, 1530, 560, 130, out ui.albumLabel);
            ui.titleMuteBtn = Btn("Sound", c, "", 40, GameData.Cream, 700, 1530, 270, 130, out _);
            ui.titleMuteIcon = Pic("Icon", ui.titleMuteBtn.transform, A.soundOn, Color.white);
            AtC(ui.titleMuteIcon.rectTransform, 135, 58, 76, 76);
            ui.howBtn = Btn("How", c, "How to play", 46, GameData.Lilac, 110, 1690, 860, 116, out _);
            ui.titleBest = T("Best", c, "", 540, 1862, 42, GameData.Cream, C, false);
        }

        static void BuildTutorial(UIRefs ui, RectTransform parent)
        {
            ui.tutorial = Overlay("Tutorial", parent, GameData.Alpha(GameData.Ink, 0.78f), out var c);
            Panel("Panel", c, A.panel, 60, 180, 960, 1560, 48);
            T("Title", c, "How to deliver lunch", 540, 280, 74, GameData.Vermilion, C);
            string[] top = { "Flick a box up onto a bike.", "Match colours or number runs.", "Keep the stack balanced.", "Tap a bike to send it." };
            string[] low = { "Drag first if you want to aim.", "Every match in a row pays more.", "Lean too far and it tips over.", "Meet its order to earn a stamp." };
            Color[] cols = { GameData.Vermilion, GameData.Teal, GameData.Violet, GameData.Marigold };
            for (int i = 0; i < 4; i++)
            {
                float y = 460 + i * 290;
                var rim = Img("Rim" + i, c, A.pill, GameData.Ink, 27);
                At(rim.rectTransform, 107, y - 121, 276, 242);
                var tile = Img("Tile" + i, c, A.pill, cols[i], 22);
                At(tile.rectTransform, 113, y - 115, 264, 230);
                Fit(T("Top" + i, c, top[i], 415, y - 30, 43, GameData.Ink, L, false), 570);
                Fit(T("Low" + i, c, low[i], 415, y + 36, 36, GameData.Soft, L, false), 570);
            }
            ui.tutArrow = Pic("Arrow", c, A.chevron, GameData.Paper);
            AtC(ui.tutArrow.rectTransform, 245, 390, 70, 50);
            ui.tutFlick = FrameBox(c, "Flicked");
            Demo(ui.tutFlick, 1, 3, 245, 526, 1.1f);
            for (int i = 0; i < 3; i++) Demo(FrameBox(c, "Match" + i), i == 2 ? 1 : 0, i + 2, 225, 816 - i * 66, 1f);
            for (int i = 0; i < 2; i++)
            {
                float y = 783 - i * 66;
                AtC(Pic("ChipRim" + i, c, A.badge, GameData.Ink).rectTransform, 318, y, 58, 58);
                AtC(Pic("Chip" + i, c, A.badge, i == 0 ? GameData.Marigold : GameData.Sky).rectTransform, 318, y, 48, 48);
                T("ChipText" + i, c, "+2", 317, y, 28, GameData.Ink, C);
            }
            int[] colour = { 3, 2, 0 }, number = { 5, 1, 6 };
            for (int i = 0; i < 3; i++) { ui.tutStack[i] = FrameBox(c, "Balance" + i); Demo(ui.tutStack[i], colour[i], number[i], 245, 1098 - i * 60, 0.9f); }
            var send = Img("Send", c, A.button, GameData.Teal, 40);
            send.raycastTarget = false;
            At(send.rectTransform, 135, 1320, 220, 92);
            T("SendText", c, "Send 96", 245, 1360, 42, GameData.Paper, C);
            AtC(Pic("PayRim", c, A.badge, GameData.Ink).rectTransform, 245, 1268, 86, 86);
            AtC(Pic("Pay", c, A.badge, GameData.Vermilion).rectTransform, 245, 1268, 72, 72);
            T("PayText", c, "x2", 245, 1267, 38, GameData.Paper, C);
            ui.tutBtn = Btn("GotIt", c, "Got it", 60, GameData.Marigold, 290, 1570, 500, 134, out ui.tutLabel);
        }
        static void Demo(BoxView v, int colour, int number, float x, float y, float scale)
        {
            v.Show(new Box { colour = colour, number = number });
            v.Set(new Vector2(x, -y), 0f, scale);
        }

        static void BuildChai(UIRefs ui, RectTransform parent)
        {
            ui.chai = Overlay("ChaiBreak", parent, GameData.Sun, out var c);
            ui.chaiRays = Rays(c, GameData.SunRay);
            ui.chaiGlass = Pic("Glass", c, A.chai, Color.white).rectTransform;
            AtC(ui.chaiGlass, 180, 190, 180, 270);
            T("Title", c, "Chai break", 620, 140, 118, GameData.Vermilion, C);
            T("Sub", c, "Take one helper for the rest of the day", 620, 246, 42, GameData.Ink, C, false);
            Color[] disc = { GameData.Sky, GameData.Peach, GameData.Lilac };
            for (int i = 0; i < 3; i++)
            {
                var r = new HelpRow();
                var img = Img("Help" + i, c, A.panel, Color.white, 48);
                At(img.rectTransform, 70, 350 + i * 330, 940, 300);
                r.button = MakeButton(img);
                var t = img.rectTransform;
                AtC(Pic("Rim", t, A.badge, GameData.Ink).rectTransform, 160, 150, 212, 212);
                AtC(Pic("Disc", t, A.badge, disc[i]).rectTransform, 160, 150, 194, 194);
                r.icon = Pic("Icon", t, A.helps[i], Color.white);
                AtC(r.icon.rectTransform, 160, 150, 158, 158);
                r.name = Fit(T("Name", t, "", 300, 100, 66, GameData.Ink, L), 590);
                r.text = Para("Text", t, "", 42, GameData.Soft, 300, 176, 580, 46);
                ui.helps[i] = r;
            }
            Panel("Next", c, A.board, 70, 1370, 940, 250, 34);
            ui.nextTitle = T("NextTitle", c, "", 540, 1430, 50, GameData.Marigold, C);
            ui.nextGoal = T("NextGoal", c, "", 540, 1498, 44, GameData.Cream, C, false);
            ui.nextNote = Fit(T("NextNote", c, "", 540, 1562, 38, GameData.Dim, C, false), 860);
            ui.chaiScore = T("Score", c, "", 540, 1690, 46, GameData.Ink, C);
            for (int i = 0; i < 5; i++)
            {
                ui.ownedBacks[i] = Pic("Owned" + i, c, A.badge, GameData.Ink);
                AtC(ui.ownedBacks[i].rectTransform, 540, 1795, 104, 104);
                Centred("Disc", ui.ownedBacks[i].transform, A.badge, Vector2.zero, 92, 92).color = GameData.Cream;
                ui.ownedIcons[i] = Centred("Icon", ui.ownedBacks[i].transform, A.helps[0], Vector2.zero, 76, 76);
            }
        }

        static void BuildAlbum(UIRefs ui, RectTransform parent)
        {
            ui.album = Overlay("StampBook", parent, GameData.Sea, out var c);
            ui.albumRays = Rays(c, GameData.SeaRay);
            T("Title", c, "Stamp book", 540, 96, 92, GameData.Vermilion, C);
            T("Sub", c, "Meet a neighbourhood's order to earn its stamp", 540, 176, 38, GameData.Ink, C, false);
            for (int l = 0; l < 3; l++)
            {
                float y = 224 + l * 492;
                Panel("Line" + l, c, A.panel, 34, y, 1012, 476, 44);
                var strip = Img("Strip", c, A.pill, GameData.LineColours[l], 16);
                strip.raycastTarget = false;
                At(strip.rectTransform, 62, y + 26, 956, 74);
                T("Name", c, GameData.Lines[l].name, 88, y + 62, 44, GameData.Paper, L);
                Fit(T("Perk", c, GameData.Lines[l].text, 994, y + 63, 30, GameData.Paper, R, false), 520);
                ui.lineTicks[l] = Pic("Tick", c, A.tick, GameData.Paper);
                AtC(ui.lineTicks[l].rectTransform, 448, y + 62, 46, 46);
                for (int j = 0; j < 4; j++)
                {
                    int i = l * 4 + j;
                    float x = 168 + j * 248;
                    var s = new StampSlot { picture = Pic("Stamp" + i, c, A.stampEmpty, Color.white) };
                    AtC(s.picture.rectTransform, x, y + 246, 200, 240);
                    s.order = Para("Order", c, GameData.Stops[i].order, 27, GameData.Soft, x, y + 220, 152, 31, true);
                    s.star = Pic("Star", c, A.starSilver, Color.white);
                    AtC(s.star.rectTransform, x + 82, y + 146, 70, 70);
                    T("Stop", c, GameData.Stops[i].name, x, y + 396, 34, GameData.Ink, C);
                    s.count = T("Count", c, "", x, y + 436, 25, GameData.Soft, C, false);
                    ui.stamps[i] = s;
                }
            }
            ui.albumBack = Btn("Back", c, "Back", 56, GameData.Marigold, 340, 1734, 400, 124, out _);
        }

        static void BuildOver(UIRefs ui, RectTransform parent)
        {
            ui.over = Overlay("DayOver", parent, GameData.Sea, out var c);
            ui.overBack = ui.over.GetComponent<Image>();
            ui.overRays = Rays(c, GameData.SeaRay).GetComponent<Image>();
            Panel("Panel", c, A.panel, 60, 120, 960, 1290, 48);
            ui.overTitle = T("Title", c, "", 540, 220, 88, GameData.Vermilion, C);
            ui.overDetail = Fit(T("Detail", c, "", 540, 312, 42, GameData.Soft, C, false), 860);
            for (int i = 0; i < 3; i++) { ui.overPeople[i] = Pic("Person" + i, c, A.Person(i, Pose.Idle), Color.white); AtC(ui.overPeople[i].rectTransform, 300 + i * 240, 600, 238, 500); }
            ui.overScore = T("Score", c, "0", 540, 950, 150, GameData.Ink, C);
            var nb = Img("NewBest", c, A.button, GameData.Vermilion, 40);
            nb.raycastTarget = false;
            AtC(nb.rectTransform, 840, 860, 260, 90);
            nb.rectTransform.localRotation = Quaternion.Euler(0, 0, -7f);
            T("Text", nb.rectTransform, "New best!", 130, 41, 42, GameData.Paper, C);
            ui.newBest = nb.gameObject;
            ui.overBest = T("Best", c, "", 540, 1050, 40, GameData.Soft, C, false);
            string[] labels = { "boxes sent", "orders met", "best load" };
            var values = new Text[3];
            for (int i = 0; i < 3; i++) { values[i] = T("Value" + i, c, "0", 230 + i * 310, 1160, 62, GameData.Teal, C); T("Label" + i, c, labels[i], 230 + i * 310, 1218, 34, GameData.Soft, C, false); }
            ui.overFed = values[0]; ui.overOrders = values[1]; ui.overLoad = values[2];
            ui.overStamps = T("Stamps", c, "", 540, 1318, 40, GameData.Ink, C, false);
            ui.overLine = Img("LineDone", c, A.pill, GameData.Vermilion, 20);
            ui.overLine.raycastTarget = false;
            At(ui.overLine.rectTransform, 100, 1270, 880, 100);
            ui.overLineText = Fit(T("Text", ui.overLine.rectTransform, "", 440, 50, 34, GameData.Paper, C, false), 840);
            ui.overAgain = Btn("Again", c, "", 74, GameData.Marigold, 190, 1460, 700, 164, out ui.overAgainLabel);
            ui.overAlbum = Btn("Album", c, "Stamp book", 48, GameData.Cream, 100, 1664, 430, 126, out _);
            ui.overMenu = Btn("Menu", c, "Menu", 48, GameData.Cream, 550, 1664, 430, 126, out _);
        }

        static void BuildPause(UIRefs ui, RectTransform parent)
        {
            ui.pause = Overlay("Pause", parent, GameData.Alpha(GameData.Ink, 0.72f), out var c);
            ui.pausePanel = Panel("Panel", c, A.panel, 130, 640, 820, 640, 48);
            var p = ui.pausePanel;
            T("Title", p, "Paused", 410, 96, 88, GameData.Vermilion, C);
            for (int i = 0; i < 5; i++)
            {
                var root = Child("Row" + i, p, 820, 78);
                At(root, 0, 157 + i * 78, 820, 78);
                var r = new PauseRow { root = root.gameObject, icon = Pic("Icon", root, A.helps[0], Color.white) };
                AtC(r.icon.rectTransform, 84, 39, 62, 62);
                r.text = Fit(T("Text", root, "", 132, 39, 34, GameData.Ink, L, false), 640);
                ui.pauseRows[i] = r;
            }
            ui.pauseButtons = Child("Buttons", p, 820, 440);
            ui.pauseContinue = Btn("Continue", ui.pauseButtons, "Continue", 60, GameData.Marigold, 90, 0, 640, 136, out _);
            ui.pauseRestart = Btn("Restart", ui.pauseButtons, "Start over", 48, GameData.Cream, 90, 152, 640, 122, out _);
            ui.pauseMenu = Btn("Menu", ui.pauseButtons, "Menu", 48, GameData.Cream, 90, 290, 640, 122, out _);
        }

        // ============================================================================= helpers
        /// <summary>Unity's built-in font, used only if a font file is missing.</summary>
        public static Font FallbackFont() => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        static RectTransform RT(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;                                                  // UI
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }
        static RectTransform Frame(string name, RectTransform parent) { var rt = RT(name, parent); Place(rt, Vector2.zero, FrameW, FrameH); return rt; }
        static RectTransform Child(string name, RectTransform parent, float w, float h) { var rt = RT(name, parent); At(rt, 0, 0, w, h); return rt; }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }
        /// <summary>Top-left placement: x right and y down from the parent's top-left corner.</summary>
        static void At(RectTransform rt, float x, float y, float w, float h)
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

        /// <summary>corner is the drawn size of a nine-slice corner; 0 means the sprite isn't sliced.</summary>
        static Image Img(string name, Transform parent, Sprite sprite, Color color, float corner = 0f)
        {
            var img = RT(name, parent).gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            if (corner > 0f && sprite != null) { img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 48f / corner; }
            return img;
        }
        /// <summary>An image that never blocks touches.</summary>
        public static Image Pic(string name, Transform parent, Sprite sprite, Color color)
        {
            var img = Img(name, parent, sprite, color);
            img.raycastTarget = false;
            return img;
        }
        static Image Centred(string name, Transform parent, Sprite sprite, Vector2 pos, float w, float h)
        {
            var img = Pic(name, parent, sprite, Color.white);
            Place(img.rectTransform, pos, w, h);
            return img;
        }
        static Image PillShape(string name, Transform parent, Vector2 pos, float w, float h, Color color)
        {
            var img = Img(name, parent, A.pill, color, h / 2f);
            img.raycastTarget = false;
            Place(img.rectTransform, pos, w, h);
            return img;
        }
        static RectTransform Panel(string name, Transform parent, Sprite sprite, float x, float y, float w, float h, float corner)
        {
            var img = Img(name, parent, sprite, Color.white, corner);
            At(img.rectTransform, x, y, w, h);
            return img.rectTransform;
        }

        /// <summary>One line of text. x is its left end, middle or right end, depending on align; y is its middle.
        /// Each font sits a little high or low in Unity's line box, so the line is nudged by its own metrics.</summary>
        public static Text Line(string name, Transform parent, Font font, bool signFont, string text, float x, float y, int size, Color color, TextAnchor align)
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
            var rt = t.rectTransform;
            AtC(rt, x, y + size * (signFont ? 0.078f : 0.041f), 960, size * 1.7f);
            rt.pivot = new Vector2(align == L ? 0f : align == R ? 1f : 0.5f, 0.5f);
            return t;
        }
        static Text T(string name, RectTransform parent, string text, float x, float y, int size, Color color, TextAnchor align, bool sign = true)
            => Line(name, parent, sign ? A.fontSign : A.fontText, sign, text, x, y, size, color, align);

        /// <summary>Shrinks a line that would be wider than width.</summary>
        static Text Fit(Text t, float width)
        {
            t.rectTransform.sizeDelta = new Vector2(width, t.fontSize * 1.72f);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = Mathf.Max(10, t.fontSize / 2);
            t.resizeTextMaxSize = t.fontSize;
            return t;
        }
        /// <summary>Wrapped lines, left aligned from x or centred on it. y is the middle of the first line, lineHeight the distance to the next.</summary>
        static Text Para(string name, RectTransform parent, string text, int size, Color color, float x, float y, float w, float lineHeight, bool centred = false)
        {
            const float Ascent = 1.130f, Line1 = 1.662f, Middle = 0.34f;   // Mukta's own metrics
            var t = T(name, parent, text, 0, 0, size, color, centred ? TextAnchor.UpperCenter : TextAnchor.UpperLeft, false);
            At(t.rectTransform, centred ? x - w / 2f : x, y - size * (Ascent - Middle), w, size * 1.7f);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.lineSpacing = lineHeight / (size * Line1);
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
            var nav = b.navigation;
            nav.mode = Navigation.Mode.None;                               // no keyboard focus jumping between buttons
            b.navigation = nav;
            return b;
        }
        static Button Round(string name, Transform parent, Sprite icon, float x, float y, float radius, out Image iconImage)
        {
            var img = Img(name, parent, A.badge, GameData.Ink);
            AtC(img.rectTransform, x, y, radius * 2.1f, radius * 2.1f);
            Centred("Disc", img.transform, A.badge, new Vector2(0, 2), radius * 1.8f, radius * 1.8f).color = GameData.Cream;
            iconImage = Centred("Icon", img.transform, icon, new Vector2(0, 2), radius * 1.15f, radius * 1.15f);
            return MakeButton(img);
        }
        static Button Btn(string name, Transform parent, string label, int size, Color color, float x, float y, float w, float h, out Text text)
        {
            var img = Img(name, parent, A.button, color, 44);
            At(img.rectTransform, x, y, w, h);
            text = Fit(T("Label", img.rectTransform, label, w / 2, h / 2 - 5, size, GameData.Ink, C), w - 50);
            return MakeButton(img);
        }
    }
}
