using System;
using UnityEngine;

namespace HuellasDeLuz.World
{
    /// <summary>
    /// Sonidos provisionales sintetizados por código (sin archivos de audio externos ni licencias):
    /// campanilla por símbolo correcto, sonido de error y acorde de restauración.
    /// Se sustituirán por el audio definitivo en la etapa 14.
    /// </summary>
    public static class ProceduralSfx
    {
        const int SampleRate = 44100;
        static readonly float[] ChimeNotes = { 523.25f, 659.25f, 783.99f };                       // Do5, Mi5, Sol5
        static readonly float[] ChordNotes = { 261.63f, 329.63f, 392f, 493.88f, 523.25f, 659.25f, 783.99f };

        static readonly AudioClip[] chimes = new AudioClip[3];
        static AudioClip error;
        static AudioClip restoration;
        static AudioClip shift;

        /// <summary>Campanilla ascendente: un tono más agudo en cada paso correcto.</summary>
        public static AudioClip Chime(int step)
        {
            step = Mathf.Clamp(step, 0, ChimeNotes.Length - 1);
            if (chimes[step] == null)
            {
                float f = ChimeNotes[step];
                chimes[step] = Create($"Campanilla_{step}", 1.6f, t =>
                    Attack(t, 0.004f) * 0.35f * (Sine(f, t) * Mathf.Exp(-3f * t)
                                                  + 0.45f * Sine(f * 2f, t) * Mathf.Exp(-5f * t)
                                                  + 0.2f * Sine(f * 3.01f, t) * Mathf.Exp(-8f * t)));
            }
            return chimes[step];
        }

        /// <summary>Dos tonos graves y disonantes que descienden.</summary>
        public static AudioClip Error()
        {
            if (error == null)
            {
                error = Create("Error", 0.8f, t =>
                {
                    float first = 0.5f * (Sine(196f, t) + Sine(207.65f, t)) * Mathf.Exp(-4f * t);
                    float second = t > 0.18f ? 0.6f * Sine(146.83f, t - 0.18f) * Mathf.Exp(-5f * (t - 0.18f)) : 0f;
                    return Attack(t, 0.01f) * 0.3f * (first + second);
                });
            }
            return error;
        }

        /// <summary>Arpegio luminoso sobre un bordón que crece y se desvanece.</summary>
        public static AudioClip Restoration()
        {
            if (restoration == null)
            {
                const float length = 5.5f;
                restoration = Create("Restauracion", length, t =>
                {
                    float s = 0f;
                    for (int i = 0; i < ChordNotes.Length; i++)
                    {
                        float start = i * 0.14f;
                        if (t < start)
                            continue;
                        float lt = t - start;
                        s += Attack(lt, 0.02f) * (0.16f * Sine(ChordNotes[i], lt) * Mathf.Exp(-0.8f * lt)
                                                  + 0.05f * Sine(ChordNotes[i] * 2f, lt) * Mathf.Exp(-1.6f * lt));
                    }
                    float swell = Mathf.Sin(Mathf.Clamp01(t / length) * Mathf.PI);
                    s += swell * 0.12f * (Sine(130.81f, t) + 0.5f * Sine(196f, t));
                    return s;
                });
            }
            return restoration;
        }

        /// <summary>Retumbo grave con brillo ascendente: las islas se sueltan y se recolocan.</summary>
        public static AudioClip Shift()
        {
            if (shift == null)
            {
                const float length = 4.5f;
                var noise = new System.Random(4242);
                float smoothed = 0f;
                shift = Create("Reconfiguracion", length, t =>
                {
                    // Ruido filtrado (paso bajo simple) para el retumbo de la roca.
                    smoothed += ((float)noise.NextDouble() * 2f - 1f - smoothed) * 0.02f;
                    float envelope = Attack(t, 0.4f) * Mathf.Clamp01((length - t) / 1.5f);
                    float rumble = (smoothed * 3f + 0.4f * Sine(55f, t) + 0.25f * Sine(82.4f + 6f * t, t)) * envelope;
                    float shimmer = 0.08f * Sine(660f + 120f * t, t) * Mathf.Clamp01(t - 1f) * envelope;
                    return 0.5f * rumble + shimmer;
                });
            }
            return shift;
        }

        static float Sine(float frequency, float t) => Mathf.Sin(2f * Mathf.PI * frequency * t);

        static float Attack(float t, float attackTime) => t < attackTime ? t / attackTime : 1f;

        static AudioClip Create(string name, float seconds, Func<float, float> sample)
        {
            int count = Mathf.CeilToInt(seconds * SampleRate);
            var data = new float[count];
            float peak = 0f;
            for (int i = 0; i < count; i++)
            {
                data[i] = sample(i / (float)SampleRate);
                peak = Mathf.Max(peak, Mathf.Abs(data[i]));
            }

            // Normaliza para evitar saturación y suaviza el final.
            float gain = peak > 0.9f ? 0.9f / peak : 1f;
            int fade = Mathf.Min(count, SampleRate / 20);
            for (int i = 0; i < count; i++)
            {
                float tail = i >= count - fade ? (count - i) / (float)fade : 1f;
                data[i] *= gain * tail;
            }

            AudioClip clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
