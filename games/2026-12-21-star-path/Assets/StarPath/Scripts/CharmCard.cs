// Star Path - an offered charm card on the charm-pick screen.
using UnityEngine;
using UnityEngine.UI;

namespace StarPath
{
    /// <summary>An offered charm on the pick screen.</summary>
    public class CharmCard : MonoBehaviour
    {
        public Image icon;
        public Text nameText, descText;
        public Button takeBtn;
        public CharmId charm;

        public void Set(GameAssets assets, CharmId id)
        {
            charm = id;
            var info = GameData.Charms[(int)id];
            icon.sprite = assets.Charm(id);
            nameText.text = info.name;
            descText.text = info.desc;
            gameObject.SetActive(true);
        }

        void Update()
        {
            icon.rectTransform.anchoredPosition = new Vector2(0, -150 + Mathf.Sin(Time.unscaledTime * 2f + transform.GetSiblingIndex()) * 6f);
        }
    }
}
