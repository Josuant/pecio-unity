// Pecio — hace sonar el sintetizador (Synth) en Unity: va junto al AudioListener y suma el sonido a la mezcla en
// OnAudioFilterRead (hilo de audio). El juego le pide efectos, el viento, si está bajo el agua y el estado de la música.
using Pecio.Audio.Logic;
using UnityEngine;

namespace Pecio.Audio
{
    [RequireComponent(typeof(AudioListener))]
    public sealed class AudioDirector : MonoBehaviour
    {
        [SerializeField, Range(0, 1)] float volume = 1;

        Synth synth;
        float[] scratch;

        public bool Muted => synth != null && synth.Muted;

        void Awake()
        {
            synth = new Synth(AudioSettings.outputSampleRate, System.Environment.TickCount);
        }

        public void Play(Sfx s) => synth?.Play(s);
        public void Wind(double v) => synth?.Wind(v);
        public void Under(bool under) => synth?.Under(under);
        public void SetMood(Mood m) => synth?.SetMood(m);
        public bool ToggleMute() => synth != null && synth.ToggleMute();

        void OnAudioFilterRead(float[] data, int channels)
        {
            if (synth == null) return;
            if (scratch == null || scratch.Length != data.Length) scratch = new float[data.Length];
            synth.Render(scratch, channels);
            float v = volume;
            for (int i = 0; i < data.Length; i++) data[i] += scratch[i] * v;
        }
    }
}
