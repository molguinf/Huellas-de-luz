using System;
using System.Collections.Generic;
using HuellasDeLuz.UI;
using UnityEngine;

namespace HuellasDeLuz.Reino
{
    /// <summary>
    /// Sonido ambiente de Los Reino, sintetizado al cargar (sin archivos): el rumor del agua en cada cascada y arroyo
    /// (fuentes 3D que se oyen al acercarse; las del acertijo A1 solo suenan cuando su agua corre), un viento suave entre
    /// las copas y pájaros de vez en cuando cerca de la protagonista (menos en el fondo del cañón). Volumen de efectos del
    /// juego (GameSettings). No hay música propia todavía: queda pendiente de la banda sonora del proyecto.
    /// </summary>
    public class AmbienteSonoroReino : MonoBehaviour
    {
        const int Frecuencia = 22050;

        class Fuente { public Transform objeto; public AudioSource audio; public float volumen; public bool condicional; }

        readonly List<Fuente> fuentes = new List<Fuente>();
        readonly List<AudioClip> clips = new List<AudioClip>();
        AudioClip agua, viento;
        readonly List<AudioClip> pajaros = new List<AudioClip>();
        AudioSource fuenteViento, fuentePajaro;
        SesionReino sesion;
        float siguientePajaro;
        System.Random azar = new System.Random(7);

        static readonly (string nombre, float volumen, float alcance, bool condicional)[] Aguas =
        {
            ("Cascada_Terraza", 0.5f, 55f, false), ("Rio", 0.28f, 32f, false), ("Cascada_Este1", 0.6f, 70f, false),
            ("Cascada_Este2", 0.55f, 65f, false), ("Caida_Rio", 0.5f, 60f, false), ("Arroyo_Oeste", 0.22f, 26f, false),
            ("Arroyo_Central", 0.25f, 28f, false), ("Caida_Oeste", 0.3f, 40f, false), ("Caida_Central", 0.3f, 40f, false),
            ("Lago_Jardin", 0.08f, 16f, false), ("A1_Cascada", 0.6f, 70f, true),
        };

        public void Conectar(SesionReino s) => sesion = s;

        void Start()
        {
            agua = Bucle("Reino_Rumor", 6f, RuidoAgua());
            viento = Bucle("Reino_Viento", 8f, RuidoViento());
            for (int i = 0; i < 3; i++) pajaros.Add(Pajaro(i));

            foreach (var a in Aguas)
            {
                Transform t = BuscarHondo(sesion.Raiz, a.nombre);
                if (t == null) continue;
                var go = new GameObject("Sonido_" + a.nombre);
                go.transform.SetParent(transform, false);
                go.transform.position = Centro(t);
                AudioSource src = go.AddComponent<AudioSource>();
                src.clip = agua; src.loop = true; src.playOnAwake = false;
                src.spatialBlend = 1f; src.rolloffMode = AudioRolloffMode.Linear;
                src.minDistance = 3f; src.maxDistance = a.alcance; src.dopplerLevel = 0f;
                src.pitch = 0.85f + 0.3f * (float)azar.NextDouble();
                src.volume = 0f;
                src.time = (float)azar.NextDouble() * 5f;
                src.Play();
                fuentes.Add(new Fuente { objeto = t, audio = src, volumen = a.volumen, condicional = a.condicional });
            }
            fuenteViento = gameObject.AddComponent<AudioSource>();
            fuenteViento.clip = viento; fuenteViento.loop = true; fuenteViento.spatialBlend = 0f; fuenteViento.volume = 0f;
            fuenteViento.Play();
            var p = new GameObject("Sonido_Pajaros");
            p.transform.SetParent(transform, false);
            fuentePajaro = p.AddComponent<AudioSource>();
            fuentePajaro.spatialBlend = 0.85f; fuentePajaro.rolloffMode = AudioRolloffMode.Linear;
            fuentePajaro.minDistance = 4f; fuentePajaro.maxDistance = 45f; fuentePajaro.dopplerLevel = 0f;
            siguientePajaro = Time.time + 3f;
        }

        static Vector3 Centro(Transform t)
        {
            MeshFilter mf = t.GetComponentInChildren<MeshFilter>(true);
            if (mf == null || mf.sharedMesh == null) return t.position;
            return mf.transform.TransformPoint(mf.sharedMesh.bounds.center);
        }

        static Transform BuscarHondo(Transform t, string nombre)
        {
            if (t.name == nombre) return t;
            foreach (Transform h in t) { Transform r = BuscarHondo(h, nombre); if (r != null) return r; }
            return null;
        }

        void Update()
        {
            if (sesion == null) return;
            float efectos = GameSettings.EffectsVolume;
            float dt = Time.unscaledDeltaTime;
            foreach (Fuente f in fuentes)
            {
                bool suena = !f.condicional || (f.objeto != null && f.objeto.gameObject.activeInHierarchy);
                f.audio.volume = Mathf.MoveTowards(f.audio.volume, suena ? f.volumen * efectos : 0f, dt * 0.25f);
            }
            Vector3 p = sesion.Protagonista.transform.position;
            // Sobre el Gran Puente sopla más el viento de las nubes y apenas hay pájaros; durante el reencuentro todo baja.
            bool canon = p.z < 256f;
            bool final = sesion.Final != null && sesion.Final.EnCurso;
            fuenteViento.volume = Mathf.MoveTowards(fuenteViento.volume, (canon ? 0.17f : 0.1f) * (final ? 0.5f : 1f) * efectos, dt * 0.05f);
            if (Time.time > siguientePajaro && Time.timeScale > 0f)
            {
                siguientePajaro = Time.time + 4f + 7f * (float)azar.NextDouble() * (canon ? 2.5f : 1f);
                float a = (float)azar.NextDouble() * Mathf.PI * 2f, r = 8f + 14f * (float)azar.NextDouble();
                fuentePajaro.transform.position = p + new Vector3(Mathf.Cos(a) * r, 6f + 8f * (float)azar.NextDouble(), Mathf.Sin(a) * r);
                fuentePajaro.pitch = 0.9f + 0.25f * (float)azar.NextDouble();
                fuentePajaro.PlayOneShot(pajaros[azar.Next(pajaros.Count)], 0.35f * efectos);
            }
        }

        void OnDestroy() { foreach (AudioClip c in clips) if (c != null) Destroy(c); }

        // ---------------------------------------------------------------- síntesis

        AudioClip Bucle(string nombre, float segundos, Func<int, float> onda)
        {
            int n = Mathf.CeilToInt(segundos * Frecuencia);
            int fundido = Frecuencia / 2;
            var m = new float[n + fundido];
            for (int i = 0; i < m.Length; i++) m[i] = onda(i);
            // Bucle sin costura: el final se funde con el principio.
            var datos = new float[n];
            for (int i = 0; i < n; i++) datos[i] = m[i];
            for (int i = 0; i < fundido; i++)
            {
                float k = i / (float)fundido;
                datos[i] = m[n + i] * (1f - k) + m[i] * k;
            }
            AudioClip clip = AudioClip.Create(nombre, n, 1, Frecuencia, false);
            clip.SetData(datos, 0);
            clips.Add(clip);
            return clip;
        }

        Func<int, float> RuidoAgua()
        {
            float b0 = 0, b1 = 0, b2 = 0;
            var r = new System.Random(11);
            return i =>
            {
                float w = (float)r.NextDouble() * 2f - 1f;
                b0 = 0.97f * b0 + 0.03f * w;          // grave
                b1 = 0.7f * b1 + 0.3f * w;            // medio
                b2 = w - b2 * 0.2f;                    // siseo
                float t = i / (float)Frecuencia;
                float vaiven = 0.8f + 0.2f * Mathf.Sin(t * 2.1f) * Mathf.Sin(t * 0.7f + 1f);
                return (b0 * 2.2f + b1 * 0.55f + b2 * 0.06f) * 0.5f * vaiven;
            };
        }

        Func<int, float> RuidoViento()
        {
            float b = 0, c = 0;
            var r = new System.Random(23);
            return i =>
            {
                float w = (float)r.NextDouble() * 2f - 1f;
                float t = i / (float)Frecuencia;
                float rafaga = 0.45f + 0.35f * Mathf.Sin(t * 0.9f) + 0.2f * Mathf.Sin(t * 2.3f + 2f);
                float k = Mathf.Lerp(0.985f, 0.94f, rafaga);
                b = k * b + (1f - k) * w;
                c = 0.995f * c + 0.005f * w;
                return (b * 3f + c * 6f) * 0.35f * rafaga;
            };
        }

        AudioClip Pajaro(int tipo)
        {
            float dur = 0.9f + 0.3f * tipo;
            int n = Mathf.CeilToInt(dur * Frecuencia);
            var d = new float[n];
            float fase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Frecuencia;
                float s = 0f;
                // Dos o tres trinos cortos, con la frecuencia que sube y baja.
                int notas = 2 + tipo % 2;
                for (int k = 0; k < notas; k++)
                {
                    float t0 = k * (0.22f + 0.05f * tipo), u = t - t0;
                    if (u < 0f || u > 0.16f) continue;
                    float env = Mathf.Sin(u / 0.16f * Mathf.PI);
                    float f = 2600f + 900f * tipo + 1400f * Mathf.Sin(u / 0.16f * Mathf.PI * (1.5f + tipo * 0.5f));
                    fase += 2f * Mathf.PI * f / Frecuencia;
                    s += Mathf.Sin(fase) * env * env;
                }
                d[i] = s * 0.25f;
            }
            AudioClip clip = AudioClip.Create("Reino_Pajaro" + tipo, n, 1, Frecuencia, false);
            clip.SetData(d, 0);
            clips.Add(clip);
            return clip;
        }
    }
}
