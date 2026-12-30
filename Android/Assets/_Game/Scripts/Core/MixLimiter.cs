using UnityEngine;

namespace BoneClan
{
    /// Sits on the audio listener, after every sound: turns loud moments down smoothly, so the sum never clips.
    [RequireComponent(typeof(AudioListener))]
    public class MixLimiter : MonoBehaviour
    {
        [Range(0.3f, 1f)] public float ceiling = 0.89f;            // -1 dB
        public float release = 0.16f;
        /// Loudest sample before and after, since the last Reset (tests).
        public static float In, Out, Least = 1f; float gain = 1f; int rate = 48000;
        void Awake() { rate = AudioSettings.outputSampleRate; }
        public static void Reset() { In = Out = 0f; Least = 1f; }

        void OnAudioFilterRead(float[] data, int channels)
        {
            // the whole block is known before it is heard, so the gain can come down before the loud sample
            float peak = 0f; for (int k = 0; k < data.Length; k++) { float v = data[k] < 0f ? -data[k] : data[k]; if (v > peak) peak = v; }
            int frames = data.Length / channels; float want = peak > ceiling ? ceiling / peak : 1f, from = gain, to = want < gain ? want : Mathf.Min(want, gain + frames / (release * rate)); int ramp = want < gain ? Mathf.Min(frames, 48) : frames; float o = Out;
            for (int f = 0; f < frames; f++)
            {
                float g = f < ramp ? from + (to - from) * f / ramp : to; for (int c = 0; c < channels; c++) { float v = data[f * channels + c] * g; if (v > ceiling) v = ceiling; else if (v < -ceiling) v = -ceiling; data[f * channels + c] = v; if (v > o) o = v; else if (-v > o) o = -v; }
            }
            gain = to; if (peak > In) In = peak; Out = o; if (to < Least) Least = to;
        }
    }
}
