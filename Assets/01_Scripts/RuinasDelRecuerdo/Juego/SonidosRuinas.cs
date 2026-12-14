using System.Collections.Generic;
using HuellasDeLuz.UI;
using UnityEngine;

namespace HuellasDeLuz.Ruinas
{
    /// <summary>
    /// Sonidos propios de los ecos y de los relojes, sintetizados al cargar (sin archivos ni licencias): un brillo que sube al
    /// recordar, dos notas que bajan para el aviso de los 8 s, un soplo al desvanecerse, el tic de una aguja, la campana
    /// del reloj central y un acorde grave para lo que queda restaurado. Los efectos comunes (voz, pista, error) siguen
    /// saliendo de AudioDirector.
    /// </summary>
    public class SonidosRuinas : MonoBehaviour
    {
        const int Frecuencia = 44100;
        static SonidosRuinas instancia;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        AudioSource fuente;

        void Awake()
        {
            instancia = this;
            fuente = gameObject.AddComponent<AudioSource>();
            fuente.playOnAwake = false;
            fuente.spatialBlend = 0f;
            clips["eco"] = Crear("Ruinas_Eco", 1.6f, (t, d) => Brillo(t, d, 520f, 1040f) * 0.22f);
            clips["aviso"] = Crear("Ruinas_Aviso", 0.9f, (t, d) => (Nota(t, 0f, 0.4f, 784f) + Nota(t, 0.42f, 0.45f, 587f)) * 0.2f);
            clips["desvanece"] = Crear("Ruinas_Desvanece", 1.2f, (t, d) => Brillo(t, d, 900f, 380f) * 0.12f);
            clips["tic"] = Crear("Ruinas_Tic", 0.18f, (t, d) => Mathf.Sin(t * 2f * Mathf.PI * 1800f) * Mathf.Exp(-t * 60f) * 0.35f);
            clips["campana"] = Crear("Ruinas_Campana", 4.5f, (t, d) => Campana(t, 392f) * 0.3f);
            clips["sello"] = Crear("Ruinas_Sello", 3.5f, (t, d) => (Campana(t, 196f) * 0.6f + Campana(t, 294f) * 0.4f) * 0.28f);
            clips["revision"] = Crear("Ruinas_Revision", 0.8f, (t, d) => Nota(t, 0f, 0.7f, 330f) * 0.18f);
            // El agua que vuelve a correr: un murmullo (ruido filtrado que respira) y, al unirse un tramo, tres notas que suben.
            clips["agua"] = Murmullo("Ruinas_Agua", 3.2f);
            clips["union"] = Crear("Ruinas_Union", 2.6f, (t, d) => (Nota(t, 0f, 1.8f, 523f) * 0.8f + Nota(t, 0.16f, 1.8f, 659f) * 0.7f
                + Nota(t, 0.32f, 2f, 784f) * 0.6f + Campana(Mathf.Max(0f, t - 0.32f), 1568f) * 0.08f) * 0.16f);
        }

        /// <summary>Agua corriendo: ruido blanco por dos filtros paso bajo, con un pulso lento de corriente.</summary>
        static AudioClip Murmullo(string nombre, float duracion)
        {
            int n = Mathf.CeilToInt(duracion * Frecuencia);
            var m = new float[n];
            var azar = new System.Random(311);
            float a = 0f, b = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Frecuencia;
                float r = (float)azar.NextDouble() * 2f - 1f;
                a += (r - a) * 0.09f;
                b += (a - b) * 0.25f;
                float pulso = 0.75f + 0.25f * Mathf.Sin(t * 2f * Mathf.PI * 1.3f) * Mathf.Sin(t * 2f * Mathf.PI * 0.37f);
                float envolvente = Mathf.Clamp01(t / 0.6f) * Mathf.Clamp01((duracion - t) / 0.9f);
                m[i] = (a - b * 0.6f) * 1.6f * pulso * envolvente;
            }
            AudioClip clip = AudioClip.Create(nombre, n, 1, Frecuencia, false);
            clip.SetData(m, 0);
            return clip;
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
