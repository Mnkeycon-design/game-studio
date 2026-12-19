// Spice Caravan - every UI reference the GameController needs, filled in by UIBuilder.
using System;
using UnityEngine;
using UnityEngine.UI;

namespace SpiceCaravan
{
    [Serializable]
    public class UIRefs
    {
        public Canvas canvas;
        public RectTransform root;      // gameplay root (shaken by screen shake)
        public RectTransform fxLayer;   // floating text / particles, above everything

        [Header("HUD")]
        public Text townName, townCount, progressText, goldText, guardText, cooksText, rerollsText;
        public RectTransform progressFill, progressBar, goldIcon, guardIcon;
        public Button muteBtn; public Text muteLabel;

        [Header("Dish panel")]
        public RectTransform dishPanel;
        public Text dishName, dishRule, coinsText, multText, bigScore;

        [Header("Board")]
        public CardView[] ownedCards = new CardView[GameData.MaxCards];
        public DieView[] dice = new DieView[GameData.DiceCount];
        public Button rerollBtn, cookBtn;
        public Text rerollLabel, cookLabel, hintText;

        [Header("Title")]
        public CanvasGroup title;
        public Button playBtn, bookBtn;
        public Text bestText, recipesText;
        public RectTransform logo;

        [Header("Town cleared")]
        public CanvasGroup townClear;
        public Text clearTitle, clearBody;
        public Button clearContinue;

        [Header("Raid")]
        public CanvasGroup raid;
        public RectTransform bandit, guardCamel, wheelGroup;
        public RaidWheel wheel;
        public Text raidTitle, raidResult;
        public Button spinBtn, raidContinue;

        [Header("Bazaar")]
        public CanvasGroup bazaar;
        public CardView[] offers = new CardView[3];
        public Button guardBuy; public Text guardPrice;
        public Text bazaarTitle, bazaarGold, bazaarInfo;
        public Button leaveBtn;

        [Header("Game over / victory")]
        public CanvasGroup gameOver;
        public Text goTitle, goBody, goBest;
        public RectTransform newBest;
        public Button retryBtn, menuBtn;

        [Header("Recipe book")]
        public CanvasGroup recipeBook;
        public Image[] bookBowls = new Image[8];
        public Text[] bookNames = new Text[8];
        public Text[] bookCounts = new Text[8];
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
