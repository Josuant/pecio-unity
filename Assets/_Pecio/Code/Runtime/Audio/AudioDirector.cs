// Pecio — hace sonar el sintetizador (Synth) en Unity: va junto al AudioListener y suma el sonido a la mezcla en
// OnAudioFilterRead (hilo de audio). El juego le pide efectos, el viento, si está bajo el agua y el estado de la música.
// Si hay una canción grabada suena en bucle en lugar de la melodía del sintetizador: entera («music») o separada en
// instrumentos («stems», una carpeta de Audio/Music), que entran y salen según el momento (MusicMix). Bajo el agua se
// apaga con un filtro (como hacía el prototipo con su música) y N la silencia también.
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
        [Tooltip("La canción separada en instrumentos (Drums, Bass, Guitar…): suenan a la vez y MusicMix decide cuánto cada uno. Si hay, manda sobre «music».")]
        [SerializeField] AudioClip[] stems;
        [SerializeField, Range(0, 1)] float musicVolume = 0.32f;
        [Tooltip("La música del combate con el kraken (Audio/Combat): entra en lugar de la canción y vuelve a empezar en cada pelea.")]
        [SerializeField] AudioClip combatMusic;
        [SerializeField, Range(0, 1.5f)] float combatVolume = 1.1f;

        // una fuente por capa (o una sola, la canción entera): todas arrancan a la vez y se igualan si se descompasan
        AudioSource[] sources;
        AudioLowPassFilter[] filters;
        Stem[] kinds;
        float[] gains;
        readonly double[] targets = new double[MusicMix.Count];
        bool layered, started;
        float cutoff = 22000, cutoffTarget = 22000, master;

        Synth synth;
        float[] scratch;
        AudioSource combat;
        float combatGain, combatTarget;

        public bool Muted => synth != null && synth.Muted;

        void Awake()
        {
            synth = new Synth(AudioSettings.outputSampleRate, System.Environment.TickCount);
            if (combatMusic != null)
            {
                var go = new GameObject("Música · combate");
                go.transform.SetParent(transform, false);
                combat = go.AddComponent<AudioSource>();
                combat.clip = combatMusic; combat.loop = true; combat.spatialBlend = 0; combat.playOnAwake = false; combat.volume = 0;
            }
            var clips = new System.Collections.Generic.List<AudioClip>();
            foreach (var c in stems ?? new AudioClip[0]) if (c != null) clips.Add(c);
            layered = clips.Count > 1;
            if (clips.Count == 0 && music != null) clips.Add(music);
            if (clips.Count == 0) return;
            synth.ExternalMusic = true;
            sources = new AudioSource[clips.Count]; filters = new AudioLowPassFilter[clips.Count];
            kinds = new Stem[clips.Count]; gains = new float[clips.Count];
            for (int i = 0; i < clips.Count; i++)
            {
                var go = new GameObject(layered ? "Música · " + clips[i].name : "Música");
                go.transform.SetParent(transform, false);
                var src = go.AddComponent<AudioSource>();
                src.clip = clips[i]; src.loop = true; src.spatialBlend = 0; src.playOnAwake = false; src.volume = 0;
                sources[i] = src;
                filters[i] = go.AddComponent<AudioLowPassFilter>();
                filters[i].cutoffFrequency = cutoff;
                kinds[i] = layered ? MusicMix.StemOf(clips[i].name) : Stem.Other;
            }
            for (int i = 0; i < targets.Length; i++) targets[i] = 1;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (combat != null)
            {
                // entra rápido y se va despacio; si estaba callada, vuelve a empezar desde el principio
                combatGain = Mathf.MoveTowards(combatGain, combatTarget * (Muted ? 0 : 1), dt / (combatTarget > combatGain ? 0.6f : 2.5f));
                if (combatGain > 0 && !combat.isPlaying) { combat.time = 0; combat.Play(); }
                if (combatGain <= 0 && combat.isPlaying) combat.Stop();
                combat.volume = combatGain * musicVolume * combatVolume * volume;
            }
            if (sources == null || !started) return;
            cutoff = Mathf.Lerp(cutoff, cutoffTarget, 1 - Mathf.Exp(-dt / 0.8f));
            master = Mathf.MoveTowards(master, Muted ? 0 : 1, dt / 3f); // la entrada del principio y el silencio de N
            int lead = sources[0].timeSamples;
            for (int i = 0; i < sources.Length; i++)
            {
                float want = (float)targets[(int)kinds[i]];
                gains[i] = Mathf.MoveTowards(gains[i], want, dt / (float)MusicMix.FadeSeconds(kinds[i]));
                sources[i].volume = gains[i] * master * musicVolume * volume;
                filters[i].cutoffFrequency = cutoff;
                // las capas, al compás de la primera (si alguna se va más de 30 ms)
                if (i > 0 && sources[i].isPlaying && Mathf.Abs(sources[i].timeSamples - lead) > sources[i].clip.frequency * 0.03f
                    && lead < sources[i].clip.samples) sources[i].timeSamples = lead;
            }
        }

        public void Play(Sfx s) => synth?.Play(s);
        public void Wind(double v) => synth?.Wind(v);
        public void Under(bool under) => synth?.Under(under);
        public void SetMood(Mood m)
        {
            synth?.SetMood(m);
            combatTarget = (float)MusicMix.CombatGain(m);
            if (sources == null) return;
            if (!started)
            {
                // arranca con el primer estado, como la del sintetizador; todas en el mismo instante
                started = true;
                double at = AudioSettings.dspTime + 0.25;
                foreach (var s in sources) s.PlayScheduled(at);
            }
            if (layered)
            {
                MusicMix.Gains(m, targets);
                cutoffTarget = (float)MusicMix.Cutoff(m);
            }
            else
            {
                // la canción entera: los cortes del filtro del prototipo, y de noche un poco más baja
                cutoffTarget = m.Under && m.Depth > 14 ? 500 : m.Under ? 1100 : 22000;
                targets[(int)Stem.Other] = m.Night ? 0.75 : 1;
            }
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
