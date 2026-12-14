using UnityEditor;
using UnityEditor.SceneManagement;

namespace HuellasDeLuz.EditorTools.Intro
{
    /// <summary>
    /// Entrada por línea de comandos de la prueba de la introducción: abre el menú principal y entra en Play Mode;
    /// IntroAutotest (con -introtest) hace el resto. Ver Tools/Intro/probar_intro.sh.
    /// </summary>
    public static class IntroPruebas
    {
        public static void Ejecutar()
        {
            EditorSceneManager.OpenScene("Assets/00_Scenes/Menu_Principal.unity");
            EditorApplication.isPlaying = true;
        }
    }
}
