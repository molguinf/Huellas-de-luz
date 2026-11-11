using System.Text;
using HuellasDeLuz.Procedural;
using HuellasDeLuz.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HuellasDeLuz.EditorTools
{
    /// <summary>Pruebas por línea de comandos: partida completa en Play Mode y validación de semillas.</summary>
    public static class Mundo1Tests
    {
        /// <summary>Abre el mundo y entra en Play Mode; Mundo1Autotest toma el control con -autotest.</summary>
        public static void RunPlaythrough()
        {
            EditorSceneManager.OpenScene(Mundo1Builder.WorldScenePath);
            EditorApplication.isPlaying = true;
        }

        /// <summary>Comprueba que cada semilla da ruta y muros válidos en todos los estados del mundo.</summary>
        [MenuItem("Huellas de Luz/Mundo 1/Validar semillas")]
        public static void ValidateSeeds()
        {
            EditorSceneManager.OpenScene(Mundo1Builder.WorldScenePath);
            var route = Object.FindAnyObjectByType<SkyRoute>();
            const int tested = 200;
            int okRoute = 0, okMaze = 0;
            var detail = new StringBuilder();
            for (int seed = 1; seed <= tested; seed++)
            {
                if (route.TryLayout(seed, 0, out _, null) && route.TryLayout(seed, 1, out _, null))
                    okRoute++;
                else
                    detail.AppendLine($"  Ruta sin solución con la semilla {seed}");

                bool maze = true;
                for (int stage = 0; stage <= 3; stage++)
                {
                    MazeLayout layout = MazeLayoutGenerator.Generate(6, 4, RuinMaze.SeedFor(seed, stage), 0.3f);
                    maze &= layout.ReachableFrom(2, 0) == 24;
                }
                if (maze)
                    okMaze++;
            }
            var report = new StringBuilder();
            route.TryLayout(7, 0, out _, report);
            route.TryLayout(7, 1, out _, report);
            Debug.Log($"VALIDACION rutas {okRoute}/{tested}, muros {okMaze}/{tested}\n{detail}\nSemilla 7:\n{report}");
        }

        /// <summary>Genera la build de Windows en Builds/Mundo1.</summary>
        public static void BatchBuildPlayer()
        {
            var options = new BuildPlayerOptions
            {
                scenes = new[] { Mundo1Builder.MenuScenePath, Mundo1Builder.WorldScenePath },
                locationPathName = "Builds/Mundo1/HuellasDeLuz.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"BUILD {report.summary.result}, errores {report.summary.totalErrors}, tamaño {report.summary.totalSize / (1024 * 1024)} MB, {report.summary.totalTime}");
            EditorApplication.Exit(report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 2);
        }

        public static void BatchValidateSeeds()
        {
            ValidateSeeds();
            EditorApplication.Exit(0);
        }
    }
}
