// Huddle Up - references to every UI element the controller needs. UIBuilder fills this in.
using System;
using UnityEngine;
using UnityEngine.UI;

namespace HuddleUp
{
    [Serializable]
    public class PerkCardRefs { public Button button; public Image icon; public Text name, desc; }

    [Serializable]
    public class HatchSlotRefs { public RectTransform root; public Image rays, egg, chick; public Text name; public RectTransform newBadge; }

    [Serializable]
    public class AlbumCellRefs { public Image icon; public Text name, count; }

    [Serializable]
    public class UIRefs
    {
        public Canvas canvas;
        public RectTransform root, fxLayer;
        public SnowField snow;
        public HuddleBoard board;
        [Tooltip("HUD, score and bottom panels: faded out behind the other screens.")]
        public CanvasGroup chrome;

        [Header("HUD")]
        public Text winterText, eggText, quotaText, scoreText;
        public RectTransform eggIcon;
        public Image[] pips = new Image[GameData.Gusts];
        public Button muteBtn;
        public Image muteSlash;

        [Header("Score panel")]
        public Text label, points, mult, xmult, total;
        public RectTransform xmultBox, xmultSign, equalsSign;
        public Text helper;

        [Header("Bottom panel")]
        public Image nextArrow;
        public Text nextText;
        public Button[] perkSlots = new Button[2];
        public Image[] perkIcons = new Image[2];
        public Text[] perkHints = new Text[2];
        public RectTransform[] legendRows = new RectTransform[4];
        public Text legendFront;

        [Header("Banner")]
        public CanvasGroup banner;
        public Text bannerTitle, bannerSub;

        [Header("Screens")]
        public CanvasGroup title, tutorial, tooltip, perk, over, hatch, album;
        public RectTransform logo;
        public Button playBtn, albumBtn, titleMuteBtn, tutBtn, tipClose;
        public Text playLabel, albumLabel, titleMuteLabel, bestText;
        public Image tipIcon;
        public Text tipName, tipDesc;
        public PerkCardRefs[] cards = new PerkCardRefs[3];
        public Text perkInfo;
        public Text overTitle, overEggs, overDetail, overScore, overBest, overMainLabel;
        public GameObject overWinArt, overLoseArt;
        public Image overEgg;
        public RectTransform newBest;
        public Button overMain, overMenu;
        public Text hatchTitle, hatchAlbum;
        public HatchSlotRefs[] hatchSlots = new HatchSlotRefs[4];
        public Button hatchNext, hatchAlbumBtn;
        public Text albumCount;
        public AlbumCellRefs[] albumCells = new AlbumCellRefs[GameData.ChickCount];
        public Button albumClose;
    }
}
