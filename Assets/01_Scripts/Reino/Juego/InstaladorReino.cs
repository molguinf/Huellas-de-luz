using UnityEngine;
using UnityEngine.SceneManagement;

namespace HuellasDeLuz.Reino
{
    /// <summary>
    /// Al cargar Mundo5_ReinoDeLosPerritos crea el objeto «Reino_Juego» (progreso, interfaz y sesión). La escena aprobada
    /// no se modifica ni se guarda: los acertijos se conectan en memoria a los objetos del inventario. Así la lógica no
    /// depende de reconstruir la escena con ReinoBuilder ni de tener el editor libre para instalarla.
    /// </summary>
    public static class InstaladorReino
    {
        /// <summary>Para herramientas: desactiva la instalación (por ejemplo, el recorrido de capturas de ReinoBuilder).</summary>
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
            if (Desactivado || escena.name != ProgresoReino.Escena) return;
            if (Object.FindAnyObjectByType<SesionReino>() != null) return;
            var go = new GameObject("Reino_Juego");
            SceneManager.MoveGameObjectToScene(go, escena);
            go.SetActive(false);
            go.AddComponent<ProgresoReino>();
            go.AddComponent<HudReino>();
            go.AddComponent<SesionReino>();
            go.SetActive(true);
        }
    }
}
