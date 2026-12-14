using UnityEngine;
using UnityEngine.SceneManagement;

namespace HuellasDeLuz.Ruinas
{
    /// <summary>
    /// Al cargar Mundo3_RuinasDelRecuerdo crea el objeto «Ruinas_Juego» (progreso, interfaz y sesión). La escena aprobada
    /// no se modifica ni se guarda: los acertijos se conectan en memoria a los objetos del inventario. Así la lógica no
    /// depende de reconstruir la escena con RuinasBuilder ni de tener el editor libre para instalarla.
    /// </summary>
    public static class InstaladorRuinas
    {
        /// <summary>Para herramientas: desactiva la instalación (por ejemplo, el recorrido de capturas de RuinasBuilder).</summary>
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
            if (Desactivado || escena.name != ProgresoRuinas.Escena) return;
            if (Object.FindAnyObjectByType<SesionRuinas>() != null) return;
            var go = new GameObject("Ruinas_Juego");
            SceneManager.MoveGameObjectToScene(go, escena);
            go.SetActive(false);
            go.AddComponent<ProgresoRuinas>();
            go.AddComponent<HudRuinas>();
            go.AddComponent<SesionRuinas>();
            go.SetActive(true);
        }
    }
}
