using HuellasDeLuz.Quests;
using HuellasDeLuz.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HuellasDeLuz.Bahia
{
    /// <summary>
    /// Ajustes de jugabilidad de la Bahía que se aplican al cargar la escena, sin reconstruirla:
    /// las flores de los caminos y el paso de Alba, la jardinera, cuando lleva el agua hacia el árbol.
    /// </summary>
    public static class MejorasBahia
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Iniciar()
        {
            SceneManager.sceneLoaded -= AlCargar;
            SceneManager.sceneLoaded += AlCargar;
            AlCargar(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        static void AlCargar(Scene escena, LoadSceneMode modo)
        {
            if (escena.name != BahiaGuion.Escena || Object.FindAnyObjectByType<FloresDeLaBahia>() != null)
                return;
            var go = new GameObject("Mejoras_Bahia");
            SceneManager.MoveGameObjectToScene(go, escena);
            go.AddComponent<FloresDeLaBahia>();

            // Alba caminaba a 2,6 m/s y se paraba en cada punto hasta que llegabas: era aburrido esperarla.
            // Ahora va a paso ligero y sigue andando mientras la protagonista esté cerca.
            foreach (SoulGuide g in Object.FindObjectsByType<SoulGuide>(FindObjectsSortMode.None))
            {
                if (g.StartFlag != BahiaIds.AlbaMet)
                    continue;
                g.Speed = Mathf.Max(g.Speed, 6f);
                g.WakeDistance = Mathf.Max(g.WakeDistance, 22f);
            }
        }
    }
}
