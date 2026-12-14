using System.Collections;
using HuellasDeLuz.UI;
using UnityEngine;

namespace HuellasDeLuz.Reino
{
    /// <summary>
    /// Integración de la música del final, preparada para el tema original aprobado (que todavía no está en el proyecto).
    /// No inventa ninguna pista: si los archivos no existen, el reencuentro suena solo con el ambiente y queda anotado
    /// en la consola. Los archivos esperados (Resources/Huellas/Musica/):
    ///  · Reino_Fragmento     — variación muy suave de la melodía para la llegada al prado (opcional).
    ///  · Reencuentro_Tema    — LA MELODÍA COMPLETA. Es la primera vez que suena entera en todo el juego.
    ///                          Empieza cuando aparece la figura en el horizonte; su clímax debe caer en el abrazo
    ///                          (marca «Abrazo» de la línea de tiempo de Docs/Mundo6/SECUENCIA_FINAL.md).
    ///  · Reencuentro_Suave   — versión suave para el paseo final y los créditos.
    /// El volumen sigue las fases del reencuentro (crece con la carrera, cumbre en el abrazo) × volumen de música.
    /// </summary>
    public class MusicaReencuentro : MonoBehaviour
    {
        public const string Carpeta = "Huellas/Musica/";
        public enum Fase { Silencio, Llegada, Aparicion, Carrera, Abrazo, Despues, Creditos, Fin }

        AudioSource a, b;
        AudioClip fragmento, tema, suave;
        Fase fase = Fase.Silencio;
        float volA, volB, metaA, metaB;
        float tope = 1f;

        public bool TemaDisponible => tema != null;
        public Fase Actual => fase;
        public float TiempoTema => a != null && a.clip == tema && a.isPlaying ? a.time : -1f;

        void Awake()
        {
            fragmento = Resources.Load<AudioClip>(Carpeta + "Reino_Fragmento");
            tema = Resources.Load<AudioClip>(Carpeta + "Reencuentro_Tema");
            // La canción aprobada del reencuentro: Assets/05_Audio/Background songs/Reencuentro (CancionesDelViaje).
            Audio.CancionesDelViaje canciones = Audio.CancionesDelViaje.Cargar();
            if (canciones != null && canciones.reencuentro != null)
            {
                tema = canciones.reencuentro;
                tope = canciones.volumenReencuentro;
            }
            suave = Resources.Load<AudioClip>(Carpeta + "Reencuentro_Suave");
            if (tema == null)
                Debug.Log("REINO música: falta Resources/" + Carpeta + "Reencuentro_Tema (tema original completo, pendiente). El reencuentro suena solo con el ambiente.");
            a = Fuente("Musica_A");
            b = Fuente("Musica_B");
        }

        AudioSource Fuente(string nombre)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.volume = 0f;
            return s;
        }

        void Poner(AudioSource s, AudioClip clip, bool bucle)
        {
            if (clip == null || s.clip == clip && s.isPlaying) return;
            s.clip = clip;
            s.loop = bucle;
            s.time = 0f;
            s.Play();
        }

        public void Ir(Fase f)
        {
            fase = f;
            switch (f)
            {
                case Fase.Llegada: Poner(b, fragmento, true); metaB = 0.35f; metaA = 0f; break;
                case Fase.Aparicion:
                    // La canción del Reino se apaga y empieza la del reencuentro.
                    Audio.AudioDirector.QuitarFondo(true);
                    Poner(a, tema, false); metaA = 0.45f; metaB = 0f;
                    break;
                case Fase.Carrera: metaA = 0.78f; metaB = 0f; break;
                case Fase.Abrazo: metaA = 1f; break;
                case Fase.Despues: metaA = 0.85f; break;
                case Fase.Creditos:
                    // Si el tema completo ya terminó (o no existe), entra la versión suave.
                    if (suave != null) { Poner(b, suave, true); metaB = 0.65f; metaA = a.isPlaying ? 0.5f : 0f; }
                    break;
                case Fase.Fin: metaA = 0f; metaB = 0f; break;
                default: metaA = 0f; metaB = 0f; break;
            }
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float vel = fase == Fase.Fin ? 0.12f : 0.22f;
            volA = Mathf.MoveTowards(volA, metaA, dt * vel);
            volB = Mathf.MoveTowards(volB, metaB, dt * vel);
            float m = GameSettings.MusicVolume * tope;
            a.volume = volA * m;
            b.volume = volB * m;
            // Cuando el tema completo acaba durante el paseo, la versión suave toma el relevo sin hueco.
            if (fase >= Fase.Despues && fase < Fase.Fin && tema != null && a.clip == tema && !a.isPlaying && suave != null && !b.isPlaying)
            {
                Poner(b, suave, true);
                metaB = 0.65f;
            }
        }
    }
}
