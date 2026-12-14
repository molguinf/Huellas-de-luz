using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using ProgresoJardines = global::HuellasDeLuz.Jardines.ProgresoJardines;

namespace HuellasDeLuz.EditorTools.Jardines
{
    /// <summary>
    /// Lanzador de la prueba en modo juego de Los Jardines (JardinesAutotest). Por línea de comandos, con el editor cerrado
    /// (sin -batchmode: la prueba dibuja y hace capturas):
    ///   Unity.exe -projectPath . -executeMethod HuellasDeLuz.EditorTools.Jardines.JardinesPruebaJuego.Recorrido -jardines-autotest
    ///   Unity.exe -projectPath . -executeMethod HuellasDeLuz.EditorTools.Jardines.JardinesPruebaJuego.Recarga -jardines-autotest -jardines-recarga
    /// Usa solo jardines_autotest.json: nunca toca la partida real ni los guardados de otros mundos.
    /// </summary>
    public static class JardinesPruebaJuego
    {
        public static void Recorrido()
        {
            ExigirAislamiento();
            ProgresoJardines.BorrarArchivos();
            Abrir();
        }

        /// <summary>
        /// Empieza en el cañón con A0 resuelto (partida sembrada en el archivo de prueba), para repetir A1–A2 sin volver a
        /// recorrer el bosque. Úsese con -jardines-autotest -jardines-desde-a1.
        /// </summary>
        public static void DesdeA1()
        {
            ExigirAislamiento();
            ProgresoJardines.BorrarArchivos();
            var e = new HuellasDeLuz.Jardines.EstadoJardines();
            foreach (string b in new[] { "jardines.llegada", "jardines.zona.z1", "jardines.zona.z2", "jardines.a0.olmo", "jardines.a0.brote1",
                "jardines.a0.brote2", "jardines.a0.brote3", "jardines.a0.completado" })
                e.banderas.Add(b);
            e.puntoSeguro = "jardines.cp.desfiladero";
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(ProgresoJardines.Ruta));
            System.IO.File.WriteAllText(ProgresoJardines.Ruta, UnityEngine.JsonUtility.ToJson(e, true));
            Abrir();
        }

        public static void Recarga()
        {
            ExigirAislamiento();
            Abrir();
        }

        static void ExigirAislamiento()
        {
            if (!ProgresoJardines.EnPrueba)
                throw new InvalidOperationException("La prueba de los Jardines requiere -jardines-autotest (guardado aislado).");
        }

        static void Abrir()
        {
            EditorSceneManager.OpenScene(JardinesBuilder.ScenePath);
            EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
        }
    }
}
