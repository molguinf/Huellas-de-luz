using System;
using ProgresoRuinas = global::HuellasDeLuz.Ruinas.ProgresoRuinas;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace HuellasDeLuz.EditorTools.Ruinas
{
    /// <summary>
    /// Lanzador de la prueba en modo juego de A0–A2 (RuinasAutotest). Uso por línea de comandos, con el editor cerrado:
    ///   Unity.exe -projectPath . -executeMethod HuellasDeLuz.EditorTools.Ruinas.RuinasPruebaJuego.Recorrido -ruinas-autotest
    ///   Unity.exe -projectPath . -executeMethod HuellasDeLuz.EditorTools.Ruinas.RuinasPruebaJuego.Recarga -ruinas-autotest -ruinas-recarga
    /// Segunda etapa (A3–A5), continuando la partida que deja Recorrido:
    ///   Unity.exe -projectPath . -executeMethod HuellasDeLuz.EditorTools.Ruinas.RuinasPruebaJuego.Recarga -ruinas-autotest -ruinas-a3a5
    ///   Unity.exe -projectPath . -executeMethod HuellasDeLuz.EditorTools.Ruinas.RuinasPruebaJuego.Recarga -ruinas-autotest -ruinas-a3a5 -ruinas-recarga
    /// Usa solo ruinas_autotest.json: nunca toca la partida real ni los guardados de otros mundos.
    /// </summary>
    public static class RuinasPruebaJuego
    {
        public static void Recorrido()
        {
            ExigirAislamiento();
            ProgresoRuinas.BorrarArchivos();
            Abrir();
        }

        public static void Recarga()
        {
            ExigirAislamiento();
            Abrir();
        }

        static void ExigirAislamiento()
        {
            if (!ProgresoRuinas.EnPrueba)
                throw new InvalidOperationException("La prueba de las Ruinas requiere -ruinas-autotest (guardado aislado).");
        }

        static void Abrir()
        {
            EditorSceneManager.OpenScene(RuinasBuilder.ScenePath);
            EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
        }
    }
}
