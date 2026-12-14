using HuellasDeLuz.Quests;
using HuellasDeLuz.Save;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HuellasDeLuz.Audio
{
    /// <summary>
    /// Pone la canción de fondo de cada mundo (CancionesDelViaje), suave:
    ///  · La Bahía: la suya suena desde que la canción vuelve a oírse en toda la bahía (el acertijo de Noa,
    ///    BahiaIds.Cancion) y ya no la cortan los temas de zona.
    ///  · El Rescoldo, Las Ruinas, Los Jardines y El Reino: la suya, desde que se llega.
    ///  · El reencuentro la apaga y pone «Reencuentro» (MusicaReencuentro).
    /// En el menú, la introducción y cualquier otra escena no hay canción de fondo.
    /// </summary>
    public class MusicaDelViaje : MonoBehaviour
    {
        int mundo;
        bool escuchando;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Preparar()
        {
            SceneManager.sceneLoaded -= AlCargar;
            SceneManager.sceneLoaded += AlCargar;
        }

        static void AlCargar(Scene escena, LoadSceneMode modo)
        {
            if (modo != LoadSceneMode.Single)
                return;
            AudioDirector.QuitarFondo(false);
            Viaje.Mundo m = Viaje.Mundos.PorEscena(escena.name);
            if (m == null)
                return;
            var go = new GameObject("Musica_Del_Viaje");
            SceneManager.MoveGameObjectToScene(go, escena);
            go.AddComponent<MusicaDelViaje>().mundo = m.Numero;
        }

        void Start()
        {
            // Un fotograma después de cargar: el director de audio de la escena ya existe.
            if (mundo == 1)
            {
                GameState.FlagSet += AlMarcar;
                escuchando = true;
                if (GameState.Has(BahiaIds.Cancion))
                    Poner();
            }
            else
                Poner();
        }

        void OnDestroy()
        {
            if (escuchando)
                GameState.FlagSet -= AlMarcar;
        }

        void AlMarcar(string bandera)
        {
            if (bandera == BahiaIds.Cancion)
                Poner();
        }

        void Poner()
        {
            CancionesDelViaje c = CancionesDelViaje.Cargar();
            AudioClip clip = c != null ? c.DelMundo(mundo) : null;
            if (clip == null)
            {
                Debug.LogWarning("Música: no se encuentra la canción del mundo " + mundo + " (Resources/" + CancionesDelViaje.Recurso + ").");
                return;
            }
            AudioDirector.PonerFondo("cancion.mundo" + mundo, clip, c.volumenFondo);
        }
    }
}
