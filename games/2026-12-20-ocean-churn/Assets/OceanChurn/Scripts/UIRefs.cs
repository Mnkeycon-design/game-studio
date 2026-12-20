// Ocean Churn - every UI reference the GameController needs, filled in by UIBuilder.
using System;
using UnityEngine;
using UnityEngine.UI;

namespace OceanChurn
{
    [Serializable]
    public class UIRefs
    {
        public Canvas canvas;
        public RectTransform root;      // gameplay root (shaken by screen shake)
        public RectTransform fxLayer;   // floating text / particles, above everything

        [Header("HUD")]
        public Text tideName, tideGoal, progressText, pullsText, shieldText;
        public RectTransform progressBar, progressFill, pullsChip, venomChip, shieldChip;
        public Image[] venomSlots = new Image[GameData.VenomLimit];
        public Button muteBtn; public Text muteLabel;

        [Header("Haul panel")]
        public RectTransform haulPanel, comboBadge;
        public Text matchLabel, coinsText, multText, comboText, haulText, bigGain;

        [Header("Churning stage")]
        public RectTransform mandara, rope, machine;
        public ReelView[] reels = new ReelView[GameData.ReelCount];

        [Header("Boons and buttons")]
        public BoonView[] ownedBoons = new BoonView[GameData.MaxBoons];
        public Text boonsEmpty;
        public Button churnBtn, bankBtn;
        public Text churnLabel, bankLabel, hintText;
        public RectTransform banner; public Text bannerTitle, bannerSub;

        [Header("Title")]
        public CanvasGroup title;
        public Button playBtn, bookBtn;
        public Text bestText, treasuresText;
        public RectTransform logo, titleArt;

        [Header("Tide cleared")]
        public CanvasGroup tideClear;
        public Image clearIcon;
        public Text clearTitle, clearBody;
        public Button clearContinue; public Text clearContinueLabel;

        [Header("Boon pick")]
        public CanvasGroup boonPick;
        public BoonView[] offers = new BoonView[3];
        public Text pickTitle, pickInfo;
        public Button skipBtn;

        [Header("Game over / victory")]
        public CanvasGroup gameOver;
        public Image goIcon;
        public Text goTitle, goBody, goBest;
        public RectTransform newBest;
        public Button retryBtn, menuBtn;

        [Header("Treasure book")]
        public CanvasGroup book;
        public Image[] bookIcons = new Image[8];
        public Text[] bookNames = new Text[8];
        public Text[] bookCounts = new Text[8];
        public Text bookFooter;
        public Button bookClose;

        [Header("Tooltip & tutorial")]
        public CanvasGroup tooltip;
        public Text tipTitle, tipDesc;
        public Button tipClose;
        public CanvasGroup tutorial;
        public Text tutText;
        public Button tutBtn;
    }
}
