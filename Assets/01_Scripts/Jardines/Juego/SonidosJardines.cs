using System.Collections.Generic;
using HuellasDeLuz.UI;
using UnityEngine;

namespace HuellasDeLuz.Jardines
{
    /// <summary>
    /// Sonidos propios de Los Jardines, sintetizados al cargar (sin archivos ni licencias): la estela de ayuda, la nota
    /// de cada brote, el crujido del crecimiento, la campanilla de los lirios, el agua que vuelve, el acorde de cada
    /// semilla y el despertar del árbol. Los efectos comunes (voz, pista, error, checkpoint) siguen en AudioDirector.
    /// </summary>
    public class SonidosJardines : MonoBehaviour
    {
        const int Frecuencia = 44100;
        static SonidosJardines instancia;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        AudioSource fuente;

        void Awake()
        {
            instancia = this;
            fuente = gameObject.AddComponent<AudioSource>();
            fuente.playOnAwake = false;
            fuente.spatialBlend = 0f;
            clips["eco"] = Crear("Jardines_Estela", 1.6f, (t, d) => Brillo(t, d, 520f, 1040f) * 0.2f);
            clips["brote"] = Crear("Jardines_Brote", 2.2f, (t, d) => (Nota(t, 0f, 1.2f, 523f) + Nota(t, 0.18f, 1.2f, 659f) + Nota(t, 0.36f, 1.6f, 784f)) * 0.16f);
            clips["crecer"] = Crear("Jardines_Crecer", 3.5f, (t, d) => Brillo(t, d, 196f, 392f) * 0.14f + Ruido(t) * 0.05f * Mathf.Sin(t / d * Mathf.PI));
            clips["lirio"] = Crear("Jardines_Lirio", 2.8f, (t, d) => (Campana(t, 587f) * 0.5f + Campana(t, 880f) * 0.3f) * 0.22f);
            clips["agua"] = Crear("Jardines_Agua", 4f, (t, d) => Ruido(t) * 0.16f * Mathf.Sin(t / d * Mathf.PI) * (0.7f + 0.3f * Mathf.Sin(t * 9f)));
            clips["semilla"] = Crear("Jardines_Semilla", 3.5f, (t, d) => (Campana(t, 330f) * 0.5f + Campana(t, 495f) * 0.35f + Campana(t, 660f) * 0.2f) * 0.24f);
            clips["despertar"] = Crear("Jardines_Despertar", 9f, (t, d) => (Nota2(t, 0f, 8.5f, 196f) + Nota2(t, 1.2f, 7.3f, 247f) + Nota2(t, 2.4f, 6.2f, 294f) + Nota2(t, 3.6f, 5f, 392f)) * 0.12f);
            clips["revision"] = Crear("Jardines_Revision", 0.8f, (t, d) => Nota(t, 0f, 0.7f, 330f) * 0.18f);
        }

        void OnDestroy()
        {
            foreach (AudioClip c in clips.Values) if (c != null) Destroy(c);
            if (instancia == this) instancia = null;
        }

        public static void Tocar(string nombre, float volumen = 1f)
        {
            if (instancia == null || !instancia.clips.TryGetValue(nombre, out AudioClip c)) return;
            instancia.fuente.PlayOneShot(c, volumen * GameSettings.EffectsVolume);
        }

        static AudioClip Crear(string nombre, float duracion, System.Func<float, float, float> onda)
        {
            int n = Mathf.CeilToInt(duracion * Frecuencia);
            var m = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Frecuencia;
                float envolvente = Mathf.Clamp01(t / 0.01f) * Mathf.Clamp01((duracion - t) / 0.05f);
                m[i] = onda(t, duracion) * envolvente;
            }
            AudioClip clip = AudioClip.Create(nombre, n, 1, Frecuencia, false);
            clip.SetData(m, 0);
            return clip;
        }

        static float Nota(float t, float inicio, float largo, float f)
        {
            float u = t - inicio;
            if (u < 0f || u > largo) return 0f;
            return (Mathf.Sin(u * 2f * Mathf.PI * f) + 0.3f * Mathf.Sin(u * 4f * Mathf.PI * f)) * Mathf.Exp(-u * 4f) * Mathf.Clamp01(u / 0.01f);
        }

        static uint semillaRuido = 22695477u;
        static float Ruido(float t)
        {
            semillaRuido = semillaRuido * 1664525u + 1013904223u;
            return ((semillaRuido >> 9) / 8388608f) * 2f - 1f;
        }

        /// <summary>Nota larga y suave (entra y sale despacio): para el despertar del árbol.</summary>
        static float Nota2(float t, float inicio, float largo, float f)
        {
            float u = t - inicio;
            if (u < 0f || u > largo) return 0f;
            float env = Mathf.Sin(Mathf.Clamp01(u / largo) * Mathf.PI);
            return (Mathf.Sin(u * 2f * Mathf.PI * f) + 0.25f * Mathf.Sin(u * 4f * Mathf.PI * f) + 0.1f * Mathf.Sin(u * 6f * Mathf.PI * f)) * env;
        }

        static float Brillo(float t, float d, float f0, float f1)
        {
            float k = t / d;
            float f = Mathf.Lerp(f0, f1, k);
            float fase = t * 2f * Mathf.PI * f;
            return (Mathf.Sin(fase) + 0.5f * Mathf.Sin(fase * 1.5f) + 0.25f * Mathf.Sin(fase * 2.01f)) * Mathf.Sin(k * Mathf.PI);
        }

        static float Campana(float t, float f)
        {
            float a = Mathf.Sin(t * 2f * Mathf.PI * f) * Mathf.Exp(-t * 0.9f);
            a += 0.5f * Mathf.Sin(t * 2f * Mathf.PI * f * 2.76f) * Mathf.Exp(-t * 1.6f);
            a += 0.25f * Mathf.Sin(t * 2f * Mathf.PI * f * 5.4f) * Mathf.Exp(-t * 3f);
            return a;
        }
    }
}
