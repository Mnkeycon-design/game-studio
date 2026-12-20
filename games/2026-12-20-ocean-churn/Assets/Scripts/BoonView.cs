// Ocean Churn - a boon card, used for owned boons (small, tap for a tooltip) and the boon pick (large).
using System;
using UnityEngine;
using UnityEngine.UI;

namespace OceanChurn
{
    public class BoonView : MonoBehaviour
    {
        public Image frame;
        public Image icon;
        public Text title;
        public Text desc;        // large cards only
        public Button button;
        public CanvasGroup group;

        public BoonId Id { get; private set; }

        public void Show(BoonId id, GameAssets assets, Action<BoonView> onTap)
        {
            Id = id;
            BoonDef def = GameData.Boon(id);
            gameObject.SetActive(true);
            if (icon) icon.sprite = assets ? assets.BoonIcon(id) : null;
            if (title) title.text = def.name;
            if (desc) desc.text = def.desc;
            if (button)
            {
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => onTap?.Invoke(this));
            }
            if (group) group.alpha = 1f;
            transform.localRotation = Quaternion.identity;
            transform.localScale = Vector3.one;
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
