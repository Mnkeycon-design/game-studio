// Star Path - a slot in the charm bar under the sky.
using UnityEngine;
using UnityEngine.UI;

namespace StarPath
{
    /// <summary>One of the five charm slots under the sky. Tap to read what the charm does.</summary>
    public class CharmSlot : MonoBehaviour
    {
        public Image icon, frame;
        public Button button;
        public CharmId? charm;
        float wiggle;

        public void Set(GameAssets assets, CharmId? id)
        {
            charm = id;
            icon.enabled = id.HasValue;
            if (id.HasValue) icon.sprite = assets.Charm(id.Value);
            button.interactable = id.HasValue;
        }

        /// <summary>Called when the charm changed a chain's score.</summary>
        public void Wiggle() { wiggle = 1f; }

        void Update()
        {
            wiggle = Mathf.Max(0f, wiggle - Time.unscaledDeltaTime * 2f);
            icon.rectTransform.localScale = Vector3.one * (1f + 0.2f * wiggle);
            icon.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(wiggle * 18f) * 14f * wiggle);
        }
    }
}
