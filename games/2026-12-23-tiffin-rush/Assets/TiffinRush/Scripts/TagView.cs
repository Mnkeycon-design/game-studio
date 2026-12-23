// Tiffin Rush - the card under a bike: the neighbourhood, its order, how far along the load is, and Send.
using UnityEngine;
using UnityEngine.UI;

namespace TiffinRush
{
    public class TagView : MonoBehaviour
    {
        public GameAssets assets;
        public int lane;
        public RectTransform rt;
        public Image back, line, payFill, sendImage;
        public Text stop, progress, pay, order, sendText, busyText;
        public GameObject ready, busy;
        public Button touch;                          // the whole lane, from the stack down to this card
        public RectTransform busyFill;
        public Image busyFillImage;

        const float BusyWidth = 250f;

        public void Refresh(RunState run, Count c, float time)
        {
            var b = run.bikes[lane];
            bool isReady = b.state == BikeState.Ready;
            if (ready.activeSelf != isReady) { ready.SetActive(isReady); busy.SetActive(!isReady); }
            rt.localScale = Vector3.one * (isReady && c.met ? 1f + Mathf.Sin(time * 7f) * 0.012f : 1f);
            if (!isReady)
            {
                back.color = GameData.Grey;
                busyText.text = b.state == BikeState.Away ? "On the way" : "Sorting it out";
                float k = b.duration > 0 ? 1f - (float)(b.timer / b.duration) : 1f;
                busyFill.sizeDelta = new Vector2(Mathf.Max(16f, BusyWidth * k), 16f);
                busyFillImage.color = b.state == BikeState.Away ? GameData.Teal : GameData.Vermilion;
                return;
            }
            var s = GameData.Stops[b.stop];
            bool any = b.boxes.Count > 0;
            back.color = c.met ? GameData.Lit : GameData.Paper;
            line.color = GameData.LineColours[s.line];
            stop.text = s.name;
            order.text = s.order;
            progress.text = any ? Mathf.Min(c.have, c.need) + "/" + c.need : "";
            progress.color = c.met ? GameData.Teal : GameData.Soft;
            pay.text = "x" + (s.pays + (run.Has(Help.KindNotes) ? 1 : 0)).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
            payFill.color = c.met ? GameData.Teal : GameData.Vermilion;
            sendImage.color = !any ? GameData.Grey : c.met ? GameData.Teal : GameData.Marigold;
            sendText.text = any ? "Send " + c.total.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) : "Load me up";
            sendText.color = !any ? GameData.Soft : c.met ? GameData.Paper : GameData.Ink;
        }
    }
}
