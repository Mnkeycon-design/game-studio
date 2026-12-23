// Tiffin Rush - references to every UI element the controller needs. UIBuilder fills this in.
using System;
using UnityEngine;
using UnityEngine.UI;

namespace TiffinRush
{
    [Serializable] public class HelpRow { public Button button; public Image icon; public Text name, text; }
    [Serializable] public class StampSlot { public Image picture, star; public Text order, count; }
    [Serializable] public class PauseRow { public GameObject root; public Image icon; public Text text; }

    [Serializable]
    public class UIRefs
    {
        public Canvas canvas;
        public RectTransform root, fxLayer, tumbleLayer;
        public Image flash;

        [Header("Play")]
        public CanvasGroup play;
        public BikeView[] bikes = new BikeView[3], riders = new BikeView[3];
        public TagView[] tags = new TagView[3];
        public PlatformView platform;
        public RectTransform train;
        public Image rainShade;
        public RectTransform[] rain = new RectTransform[46];

        [Header("Top board")]
        public Text trainText, scoreText, meterText, countdown;
        public RectTransform clock, hourHand, minuteHand, meter;
        public Image meterFill, muteIcon;
        public Button pauseBtn, muteBtn;

        [Header("Banner and stamp")]
        public CanvasGroup banner, toast;
        public Text bannerTitle, bannerSub, toastText;
        public Image toastStamp, toastStar, toastMark;

        [Header("Title")]
        public CanvasGroup title;
        public RectTransform logo;
        public BikeView[] titleBikes = new BikeView[3];
        public Button playBtn, albumBtn, titleMuteBtn, howBtn;
        public Text albumLabel, titleBest;
        public Image titleMuteIcon;

        [Header("How to play")]
        public CanvasGroup tutorial;
        public Button tutBtn;
        public Text tutLabel;
        public BoxView tutFlick;
        public BoxView[] tutStack = new BoxView[3];
        public Image tutArrow;

        [Header("Chai break")]
        public CanvasGroup chai;
        public RectTransform chaiGlass, chaiRays;
        public HelpRow[] helps = new HelpRow[3];
        public Text nextTitle, nextGoal, nextNote, chaiScore;
        public Image[] ownedBacks = new Image[5], ownedIcons = new Image[5];

        [Header("Stamp book")]
        public CanvasGroup album;
        public RectTransform albumRays;
        public StampSlot[] stamps = new StampSlot[12];
        public Image[] lineTicks = new Image[3];
        public Button albumBack;

        [Header("End")]
        public CanvasGroup over;
        public Image overBack, overRays;
        public Text overTitle, overDetail, overScore, overBest, overFed, overOrders, overLoad, overStamps, overLineText, overAgainLabel;
        public Image[] overPeople = new Image[3];
        public GameObject newBest;
        public Image overLine;
        public Button overAgain, overAlbum, overMenu;

        [Header("Pause")]
        public CanvasGroup pause;
        public RectTransform pausePanel, pauseButtons;
        public PauseRow[] pauseRows = new PauseRow[5];
        public Button pauseContinue, pauseRestart, pauseMenu;
    }
}
