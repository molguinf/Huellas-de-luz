using UnityEngine;
using UnityEngine.SceneManagement;

namespace HuellasDeLuz.Jardines
{
    /// <summary>
    /// Al cargar Mundo4_JardinesDeLasAlmas crea el objeto «Jardines_Juego» (progreso, interfaz y sesión). La escena aprobada
    /// no se modifica ni se guarda: los acertijos se conectan en memoria a los objetos del inventario. Así la lógica no
    /// depende de reconstruir la escena con JardinesBuilder ni de tener el editor libre para instalarla.
    /// </summary>
    public static class InstaladorJardines
    {
        /// <summary>Para herramientas: desactiva la instalación (por ejemplo, el recorrido de capturas de JardinesBuilder).</summary>
        public static bool Desactivado;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Preparar()
        {
            Desactivado = false;
            SceneManager.sceneLoaded -= AlCargar;
            SceneManager.sceneLoaded += AlCargar;
        }

        static void AlCargar(Scene escena, LoadSceneMode modo)
        {
            if (Desactivado || escena.name != ProgresoJardines.Escena) return;
            if (Object.FindAnyObjectByType<SesionJardines>() != null) return;
            var go = new GameObject("Jardines_Juego");
            SceneManager.MoveGameObjectToScene(go, escena);
            go.SetActive(false);
            go.AddComponent<ProgresoJardines>();
            go.AddComponent<HudJardines>();
            go.AddComponent<SesionJardines>();
            go.SetActive(true);
        }
    }
}
