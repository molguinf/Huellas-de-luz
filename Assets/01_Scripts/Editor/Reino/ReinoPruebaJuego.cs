using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using ProgresoReino = global::HuellasDeLuz.Reino.ProgresoReino;

namespace HuellasDeLuz.EditorTools.Reino
{
    /// <summary>
    /// Lanzador de la prueba en modo juego de El Reino de los Perritos (ReinoAutotest). Por línea de comandos, con el editor cerrado
    /// (sin -batchmode: la prueba dibuja y hace capturas):
    ///   Unity.exe -projectPath . -executeMethod HuellasDeLuz.EditorTools.Reino.ReinoPruebaJuego.Recorrido -reino-autotest
    ///   Unity.exe -projectPath . -executeMethod HuellasDeLuz.EditorTools.Reino.ReinoPruebaJuego.Recarga -reino-autotest -reino-recarga
    /// Usa solo reino_autotest.json: nunca toca la partida real ni los guardados de otros mundos.
    /// </summary>
    public static class ReinoPruebaJuego
    {
        public static void Recorrido()
        {
            ExigirAislamiento();
            ProgresoReino.BorrarArchivos();
            Abrir();
        }

        /// <summary>Empieza en el valle con A0 resuelto (-reino-autotest -reino-desde-a1).</summary>
        public static void DesdeA1() => Sembrar("reino.cp.valle", "reino.llegada", "reino.a0.luz1", "reino.a0.luz2", "reino.a0.luz3", "reino.a0.completado");

        /// <summary>Empieza en el jardín con A0 y A1 resueltos (-reino-autotest -reino-desde-a2).</summary>
        public static void DesdeA2() => Sembrar("reino.cp.jardin", "reino.llegada", "reino.a0.luz1", "reino.a0.luz2", "reino.a0.luz3", "reino.a0.completado",
            "reino.a1.fragmento1", "reino.a1.fragmento2", "reino.a1.fragmento3", "reino.a1.soporte1", "reino.a1.soporte2", "reino.a1.soporte3",
            "reino.a1.puente_visto", "reino.a1.completado");

        /// <summary>Empieza ante el arco del prado con los tres acertijos resueltos (-reino-autotest -reino-desde-final).</summary>
        public static void DesdeFinal() => Sembrar("reino.cp.arco", "reino.llegada", "reino.a0.luz1", "reino.a0.luz2", "reino.a0.luz3", "reino.a0.completado",
            "reino.a1.fragmento1", "reino.a1.fragmento2", "reino.a1.fragmento3", "reino.a1.soporte1", "reino.a1.soporte2", "reino.a1.soporte3",
            "reino.a1.puente_visto", "reino.a1.completado", "reino.a2.flor1", "reino.a2.flor2", "reino.a2.flor3", "reino.a2.completado");

        static void Sembrar(string punto, params string[] banderas)
        {
            ExigirAislamiento();
            ProgresoReino.BorrarArchivos();
            var e = new HuellasDeLuz.Reino.EstadoReino();
            foreach (string b in banderas) e.banderas.Add(b);
            e.puntoSeguro = punto;
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(ProgresoReino.Ruta));
            System.IO.File.WriteAllText(ProgresoReino.Ruta, UnityEngine.JsonUtility.ToJson(e, true));
            Abrir();
        }

        public static void Recarga()
        {
            ExigirAislamiento();
            Abrir();
        }

        static void ExigirAislamiento()
        {
            if (!ProgresoReino.EnPrueba)
                throw new InvalidOperationException("La prueba de El Reino requiere -reino-autotest (guardado aislado).");
        }

        static void Abrir()
        {
            EditorSceneManager.OpenScene(ReinoBuilder.ScenePath);
            EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
        }
    }
}
