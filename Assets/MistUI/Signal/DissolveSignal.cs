using System;
using System.Collections;
using UnityEngine;

namespace YesterdaysMe
{
    // UI transitions use real time so menus continue animating at timeScale zero.
    public static class DissolveSignal
    {
        public const float PageSeconds = .30f, PauseSeconds = 1.10f, TitleSeconds = 2.20f;
        public static float Tick(float seconds) => Mathf.Floor(seconds * 12f) / 12f;
        public static IEnumerator Play(float duration, Action<float> sample)
        {
            double start = Time.unscaledTimeAsDouble;
            int previous = -1;
            while (Time.unscaledTimeAsDouble - start < duration)
            {
                float age = (float)(Time.unscaledTimeAsDouble - start);
                int frame = Mathf.FloorToInt(age * 12f);
                if (frame != previous)
                {
                    previous = frame;
                    float phase = frame / (12f * duration);
                    // At 300 ms only four beats fit. Reserve the last one for the afterimage.
                    if (duration == PageSeconds && frame == 3) phase = .92f;
                    sample(phase);
                }
                yield return null;
            }
            sample(1f);
        }
    }
}
