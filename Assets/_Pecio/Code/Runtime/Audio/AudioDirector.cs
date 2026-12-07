// Pecio — hace sonar el sintetizador (Synth) en Unity: va junto al AudioListener y suma el sonido a la mezcla en
// OnAudioFilterRead (hilo de audio). El juego le pide efectos, el viento, si está bajo el agua y el estado de la música.
// Si hay una canción grabada («music», la de Suno), suena en bucle en lugar de la melodía del sintetizador: bajo el
// agua se apaga con un filtro (como hacía el prototipo con su música), de noche baja un poco y N la silencia también.
using Pecio.Audio.Logic;
using UnityEngine;

namespace Pecio.Audio
{
    [RequireComponent(typeof(AudioListener))]
    public sealed class AudioDirector : MonoBehaviour
    {
        [SerializeField, Range(0, 1)] float volume = 1;
        [Tooltip("Canción de fondo en bucle; sin ella, la melodía del sintetizador.")]
        [SerializeField] AudioClip music;
        [SerializeField, Range(0, 1)] float musicVolume = 0.32f;

        AudioSource musicSource;
        AudioLowPassFilter musicFilter;
        float cutoff = 22000, cutoffTarget = 22000, gain, gainTarget = 1;

        Synth synth;
        float[] scratch;

        public bool Muted => synth != null && synth.Muted;

        void Awake()
        {
            synth = new Synth(AudioSettings.outputSampleRate, System.Environment.TickCount);
            if (music == null) return;
            synth.ExternalMusic = true;
            var go = new GameObject("Música");
            go.transform.SetParent(transform, false);
            musicSource = go.AddComponent<AudioSource>();
            musicSource.clip = music; musicSource.loop = true; musicSource.spatialBlend = 0; musicSource.playOnAwake = false;
            musicSource.volume = 0;
            musicFilter = go.AddComponent<AudioLowPassFilter>();
            musicFilter.cutoffFrequency = cutoff;
        }

        void Update()
        {
            if (musicSource == null) return;
            float dt = Time.unscaledDeltaTime;
            // los mismos cortes que el filtro de la música del sintetizador: 3200 fuera, 900 bajo el agua, 420 en lo hondo
            cutoff = Mathf.Lerp(cutoff, cutoffTarget, 1 - Mathf.Exp(-dt / 0.8f));
            gain = Mathf.MoveTowards(gain, Muted ? 0 : gainTarget, dt / 4f);
            musicFilter.cutoffFrequency = cutoff;
            musicSource.volume = gain * musicVolume * volume;
        }

        public void Play(Sfx s) => synth?.Play(s);
        public void Wind(double v) => synth?.Wind(v);
        public void Under(bool under) => synth?.Under(under);
        public void SetMood(Mood m)
        {
            synth?.SetMood(m);
            if (musicSource == null) return;
            if (!musicSource.isPlaying) musicSource.Play(); // arranca con el primer estado, como la del sintetizador
            cutoffTarget = m.Under && m.Depth > 14 ? 500 : m.Under ? 1100 : 22000;
            gainTarget = m.Night ? 0.75f : 1f;
        }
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
