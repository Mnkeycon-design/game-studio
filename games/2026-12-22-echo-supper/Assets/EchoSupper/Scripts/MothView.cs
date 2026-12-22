// Echo Supper - one moth on screen: flutter, bob, the startled look, fuzz and the decoy tail.
using UnityEngine;
using UnityEngine.UI;

namespace EchoSupper
{
    public class MothView : MonoBehaviour
    {
        static readonly float[] Sizes = { 0.62f, 0.70f, 0.72f };

        public GameAssets assets;
        public RectTransform body;
        public Image shadow, tail, wings, fuzz, alert;
        [HideInInspector] public int id = -1;
        [HideInInspector] public Vector2 pos;            // frame pixels, y down
        [HideInInspector] public float size = 1f, spin;
        public MothType Type { get; private set; }
        public bool Alert { get; private set; }

        RectTransform rt;
        RectTransform Rect => rt ? rt : (rt = (RectTransform)transform);

        public void Set(Moth m)
        {
            id = m.id;
            Look(m.type, m.fuzzy, m.tail);
        }
        public void Look(MothType type, bool fuzzy, bool hasTail)
        {
            Type = type;
            fuzz.enabled = fuzzy;
            tail.enabled = hasTail;
            size = 1f;
            spin = 0f;
            SetAlert(false);
        }
        public void SetAlert(bool on)
        {
            Alert = on;
            alert.enabled = on;
            wings.sprite = on ? assets.mothsAlert[(int)Type] : assets.moths[(int)Type];
        }
        public void DropTail() { tail.enabled = false; }

        void LateUpdate() { Apply(Time.unscaledTime); }

        public void Apply(float t)
        {
            float ph = id * 1.7f % 6.28f, k = Mathf.Max(0.001f, size) * Sizes[(int)Type];
            float flap = 0.86f + 0.14f * Mathf.Sin(t * (Alert ? 26f : 9f) + ph);
            float tilt = Mathf.Sin(t * 1.4f + ph) * 0.07f + (Alert ? Mathf.Sin(t * 40f) * 0.06f : 0f) + spin;
            Rect.anchoredPosition = new Vector2(pos.x, -pos.y - Mathf.Sin(t * 2.1f + ph) * 5f);
            body.localScale = new Vector3(k * flap, k, 1f);
            body.localRotation = Quaternion.Euler(0, 0, -tilt * Mathf.Rad2Deg);
            shadow.rectTransform.localScale = Vector3.one * k;
        }
    }
}
