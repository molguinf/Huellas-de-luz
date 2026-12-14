using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace HuellasDeLuz.EditorTools
{
    /// <summary>Build de Windows con todas las escenas activas de Build Settings: -executeMethod ...ConstruirJuego.Windows -salida carpeta</summary>
    public static class ConstruirJuego
    {
        public static void Windows()
        {
            string salida = "Builds/HuellasDeLuz";
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-salida") salida = args[i + 1];
            string[] escenas = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            BuildReport r = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = escenas,
                locationPathName = System.IO.Path.Combine(salida, "HuellasDeLuz.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            });
            Debug.Log($"CONSTRUIR resultado {r.summary.result} errores {r.summary.totalErrors} tamaño {r.summary.totalSize / 1048576} MB escenas {string.Join(", ", escenas)}");
            EditorApplication.Exit(r.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
