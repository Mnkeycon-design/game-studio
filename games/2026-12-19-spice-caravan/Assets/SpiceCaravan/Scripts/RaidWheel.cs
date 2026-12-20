// Spice Caravan - the bandits' raid wheel. Spins with a long ease-out, ticking past each segment.
using System;
using System.Collections;
using UnityEngine;

namespace SpiceCaravan
{
    public class RaidWheel : MonoBehaviour
    {
        public RectTransform wheel;    // rotates
        public RectTransform pointer;  // bounces on each tick
        public int segments = 6;

        /// <summary>Spins to segment `result` (0 = top, clockwise in the art) and calls onDone.</summary>
        public IEnumerator Spin(int result, float duration, Action onDone)
        {
            float segAngle = 360f / segments;
            float start = wheel.localEulerAngles.z % 360f;
            // Unity z rotation is counter-clockwise, so turning +i*segAngle brings clockwise segment i to the top.
            float jitter = UnityEngine.Random.Range(-segAngle * 0.3f, segAngle * 0.3f);
            float target = 360f * 5f + result * segAngle + jitter;
            float end = start + Mathf.Repeat(target - start, 360f) + 360f * 5f;
            int lastTick = Mathf.FloorToInt(start / segAngle);
            yield return Ease.Tween(duration, k =>
            {
                float z = Mathf.Lerp(start, end, k);
                wheel.localEulerAngles = new Vector3(0, 0, z);
                int tick = Mathf.FloorToInt((z + segAngle * 0.5f) / segAngle);
                if (tick != lastTick)
                {
                    lastTick = tick;
                    var am = AudioManager.Instance;
                    if (am && am.assets) am.Play(am.assets.wheelTick, 0.6f, 0.1f);
                    if (pointer) pointer.localRotation = Quaternion.Euler(0, 0, -14f);
                }
                if (pointer) pointer.localRotation = Quaternion.Slerp(pointer.localRotation, Quaternion.identity, 0.25f);
            }, Ease.OutQuart);
            if (pointer) pointer.localRotation = Quaternion.identity;
            onDone?.Invoke();
        }
    }
}
