// Tiffin Rush - one lunchbox: the steel tiffin with its painted band and number.
using UnityEngine;
using UnityEngine.UI;

namespace TiffinRush
{
    public class BoxView : MonoBehaviour
    {
        public GameAssets assets;
        public RectTransform rt;
        public Image body;
        public Text number;
        public CanvasGroup group;

        public void Show(Box b)
        {
            gameObject.SetActive(true);
            body.sprite = assets.BoxSprite(b);
            body.rectTransform.sizeDelta = new Vector2(156, b.kind == BoxKind.Double ? 102 : 74);
            number.text = b.number.ToString();
        }
        public void Hide() { if (gameObject.activeSelf) gameObject.SetActive(false); }
        /// <summary>pos in the parent's own units (y up); angle in radians, clockwise.</summary>
        public void Set(Vector2 pos, float angle, float scale = 1f, float alpha = 1f)
        {
            rt.anchoredPosition = pos;
            rt.localRotation = Quaternion.Euler(0, 0, -angle * Mathf.Rad2Deg);
            rt.localScale = Vector3.one * scale;
            group.alpha = alpha;
        }
    }
}
