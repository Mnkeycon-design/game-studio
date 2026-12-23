// Echo Supper - references to every UI element the controller needs. UIBuilder fills this in.
using System;
using UnityEngine;
using UnityEngine.UI;

namespace EchoSupper
{
    [Serializable]
    public class CardRefs { public Button button; public GameObject takeGlow, giveGlow; public Image icon, batHead; public Text name, batText, mothText; public CanvasGroup batRow, mothRow; public Image batBack, mothBack; }

    [Serializable]
    public class UIRefs
    {
        public Canvas canvas;
        public RectTransform root, ringLayer, fxLayer;
        public Image background, flash;
        public CaveView cave;

        [Header("HUD")]
        public CanvasGroup chrome;
        public Text nightText, nightOf, scoreText, foodText, bouncesText, helper;
        public Image headIcon, meterFill, muteIcon;
        public RectTransform meter;
        public Button pauseBtn, muteBtn;
        public Image[] callPips = new Image[7];

        [Header("Traits")]
        public Image mineHead;
        public Text mineName;
        public Button[] mineSlots = new Button[6], theirSlots = new Button[6];
        public Image[] mineIcons = new Image[6], theirIcons = new Image[6], mineRings = new Image[6], theirRings = new Image[6];

        [Header("Banner and tally")]
        public CanvasGroup banner;
        public Text bannerTitle, bannerSub, tally, tallySub;
        public CanvasGroup tallyGroup;

        [Header("Title")]
        public CanvasGroup title;
        public RectTransform titleBat, rays;
        public Image titleBatImg, titleLock, titleMuteIcon;
        public MothView[] titleMoths = new MothView[3];
        public Text batName, batDesc, playLabel, bestText;
        public Button playBtn, howBtn, titleMuteBtn, prevBtn, nextBtn;

        [Header("Other screens")]
        public CanvasGroup tutorial, draft, over, pause, tip;
        public Button tutBtn, takeBtn, overMain, overMenu, pauseContinue, pauseRestart, pauseMenu, tipClose;
        public EchoRibbon tutRibbon;
        public MothView tutMothA, tutMothB;
        public Text tutFood;
        public Image[] tutBadges = new Image[2];
        public Text draftTitle, draftHint, draftGoal, takeLabel;
        public CardRefs[] cards = new CardRefs[2];
        public Text overTitle, overDetail, overScore, overBest, overStats, overMainLabel;
        public Image overBat, overDisc;
        public RectTransform newBest;
        public GameObject joinPanel;
        public Image joinBat;
        public Text joinTitle, joinDesc;
        public Image tipIcon, tipRing;
        public Text tipName, tipDesc;
    }
}
