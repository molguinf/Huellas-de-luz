using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HuellasDeLuz.EditorTools
{
    public static class RescoldoOrientacionPruebas
    {
        public static void Ejecutar()
        {
            // Solo la partida reservada a tests; no se toca rescoldo_estado_v1.json.
            foreach (string sufijo in new[] { "", ".tmp", ".bak" })
            {
                string p = Path.Combine(Application.persistentDataPath, "rescoldo_ui_autotest.json" + sufijo);
                if (File.Exists(p)) File.Delete(p);
            }
            EditorSceneManager.OpenScene(RescoldoBuilder.ScenePath);
            EditorApplication.isPlaying = true;
        }
    }
}
