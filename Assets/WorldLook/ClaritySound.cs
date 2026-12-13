using UnityEngine;

[RequireComponent(typeof(AudioSource)), DisallowMultipleComponent]
public sealed class ClaritySound : MonoBehaviour
{
    private static volatile float lowDelta, highDelta;
    private readonly float[] low = new float[8], body = new float[8];
    private float lowRate, bodyRate;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetLevels() => SetLevel(0f);

    public static void SetLevel(float level)
    {
        level = Mathf.Clamp(level, 0f, 3f);
        lowDelta = Mathf.Pow(.7f, level) - 1f;
        highDelta = .10f * level;
    }

    private void Awake()
    {
        float rate = Mathf.Max(1, AudioSettings.outputSampleRate);
        lowRate = 1f - Mathf.Exp(-2f * Mathf.PI * 200f / rate);
        bodyRate = 1f - Mathf.Exp(-2f * Mathf.PI * 2800f / rate);
    }

    // Keep both filters warm at L0. The audio thread only touches managed samples.
    private void OnAudioFilterRead(float[] data, int channels)
    {
        if (channels <= 0 || channels > low.Length) return;
        float bass = lowDelta, treble = highDelta;
        for (int i = 0; i < data.Length;)
        {
            for (int c = 0; c < channels; c++, i++)
            {
                float sample = data[i];
                low[c] += lowRate * (sample - low[c]);
                body[c] += bodyRate * (sample - body[c]);
                data[i] = sample + bass * low[c] + treble * (sample - body[c]);
            }
        }
    }
}
