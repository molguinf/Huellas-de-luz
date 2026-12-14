using HuellasDeLuz.Bahia;
using HuellasDeLuz.Save;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace HuellasDeLuz.EditorTools
{
    [InitializeOnLoad]
    public static class BahiaPruebaFaroMenu
    {
        static BahiaPruebaFaroMenu()
        {
            EditorApplication.playModeStateChanged += estado =>
            {
                if (estado == PlayModeStateChange.EnteredEditMode && SaveSystem.FileName == PruebaDesdeFaro.Archivo)
                    SaveSystem.FileName = "partida.json";
            };
        }

        [MenuItem("Huellas de Luz/Mundo 1/Probar desde el faro")]
        public static void Abrir()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            EditorSceneManager.OpenScene(BahiaBuilder.ScenePath);
            SessionState.SetBool(PruebaDesdeFaro.Solicitud, true);
            EditorApplication.isPlaying = true;
        }
    }
}
