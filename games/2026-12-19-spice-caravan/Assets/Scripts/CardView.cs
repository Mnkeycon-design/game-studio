// Spice Caravan - a caravan card, used for owned cards (small) and bazaar offers (with a price).
using System;
using UnityEngine;
using UnityEngine.UI;

namespace SpiceCaravan
{
    public class CardView : MonoBehaviour
    {
        public Image frame;
        public Image icon;
        public Text title;
        public Text desc;        // hidden on small owned cards
        public Text price;       // bazaar only
        public Button button;
        public CanvasGroup group;

        public CardId Id { get; private set; }

        public void Show(CardId id, GameAssets assets, Action<CardView> onTap, int? cost = null)
        {
            Id = id;
            CardDef def = GameData.Card(id);
            gameObject.SetActive(true);
            if (icon) icon.sprite = assets ? assets.CardIcon(id) : null;
            if (title) title.text = def.name;
            if (desc) desc.text = def.desc;
            if (price)
            {
                price.gameObject.SetActive(cost.HasValue);
                if (cost.HasValue) price.text = cost.Value + " gold";
            }
            if (button)
            {
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => onTap?.Invoke(this));
            }
            SetAffordable(true);
            transform.localRotation = Quaternion.identity;
            transform.localScale = Vector3.one;
        }

        public void SetAffordable(bool ok)
        {
            if (group) group.alpha = ok ? 1f : 0.55f;
            if (price) price.color = ok ? (Color)GameData.Ink : (Color)GameData.ChiliCol;
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
