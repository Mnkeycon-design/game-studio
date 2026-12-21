// Star Path - every UI reference the GameController needs, filled in by UIBuilder.
using System;
using UnityEngine;
using UnityEngine.UI;

namespace StarPath
{
    [Serializable]
    public class UIRefs
    {
        public Canvas canvas;
        public RectTransform frame;     // fixed 1080 x 1920 layout area, centred on the screen
        public RectTransform root;      // gameplay root inside the frame (shaken by screen shake)
        public RectTransform fxLayer;   // floating text / particles, above everything

        [Header("HUD")]
        public Text islandNum, islandName, scoreText, nightsText;
        public Image[] moons = new Image[GameData.Nights + 2];
        public Button muteBtn; public Text muteLabel;

        [Header("Sea strip")]
        public RectTransform canoe, sea;
        public Image fromIsland, toIsland;
        public Text milesText;

        [Header("Score panel")]
        public Text chainLabel, pointsText, multText, milesResult, xmultText;
        public RectTransform xmultBadge, scorePanel;

        [Header("Board")]
        public StarBoard board;
        public StarView[] stars = new StarView[GameData.Cells];

        [Header("Charms and fresh sky")]
        public CharmSlot[] slots = new CharmSlot[GameData.MaxCharms];
        public Button skyBtn; public Text skyCount;

        [Header("Banner")]
        public CanvasGroup banner; public Text bannerTitle, bannerSub;

        [Header("Title")]
        public CanvasGroup title;
        public Button playBtn, bookBtn;
        public Text bestText, logText;
        public RectTransform logo, titleCanoe;
        public Image[] titleStars = new Image[5];

        [Header("Tutorial & tooltip")]
        public CanvasGroup tutorial; public Button tutBtn;
        public CanvasGroup tooltip; public Image tipIcon; public Text tipName, tipDesc; public Button tipClose;

        [Header("Island reached")]
        public CanvasGroup arrive;
        public Image arriveIcon;
        public Text arriveName, arriveBonus, arriveScore;
        public RectTransform arriveNew;
        public Button arriveBtn;

        [Header("Charm pick")]
        public CanvasGroup pick;
        public Text pickInfo;
        public CharmCard[] offers = new CharmCard[3];
        public Button skipBtn;

        [Header("Game over / home")]
        public CanvasGroup over;
        public Image overIcon;
        public Text overTitle, overBody, overIslands, overScore, overBestChain, overBest;
        public RectTransform newBest;
        public Button retryBtn, menuBtn;

        [Header("Logbook")]
        public CanvasGroup book;
        public Image[] bookIcons = new Image[8];
        public Text[] bookNames = new Text[8];
        public Text[] bookCounts = new Text[8];
        public Text bookFooter;
        public Button bookClose;
    }
}
