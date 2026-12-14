using System.IO;
using HuellasDeLuz.CameraSystem;
using HuellasDeLuz.Player;
using HuellasDeLuz.Rescoldo;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HuellasDeLuz.EditorTools
{
    /// <summary>Instalador incremental: abre y guarda solo Mundo2_Rescoldo; nunca llama a RescoldoBuilder.Build.</summary>
    public static class RescoldoInterfazSetup
    {
        [MenuItem("Huellas de Luz/Mundo 2/Instalar interfaz y sesion propia")]
        public static void DesdeMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Instalar();
        }
        static T Componente<T>(GameObject go) where T : Component => go.GetComponent<T>() ?? go.AddComponent<T>();
        static void Referencia(Object objeto, string propiedad, Object valor)
        {
            var so = new SerializedObject(objeto);
            so.FindProperty(propiedad).objectReferenceValue = valor;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        public static void Instalar()
        {
            var scene = EditorSceneManager.OpenScene(RescoldoBuilder.ScenePath);
            PlayerController player = Object.FindAnyObjectByType<PlayerController>();
            GameObject guardian = GameObject.Find("Guardian_Llegada");
            if (player == null || guardian == null) throw new System.InvalidOperationException("Falta la protagonista o el Guardian de la escena existente.");
            Transform sistemas = GameObject.Find("Sistemas").transform;
            Transform encontrado = sistemas.Find("Rescoldo_Juego");
            GameObject raiz = encontrado != null ? encontrado.gameObject : new GameObject("Rescoldo_Juego");
            raiz.transform.SetParent(sistemas, false);
            Componente<ProgresoRescoldo>(raiz);
            Componente<RescoldoHUD>(raiz);
            RescoldoSesion sesion = Componente<RescoldoSesion>(raiz);
            Referencia(sesion, "protagonista", player);
            Referencia(sesion, "llegada", Object.FindAnyObjectByType<LlegadaRescoldo>());
            Referencia(sesion, "orbita", Object.FindAnyObjectByType<OrbitCameraInput>());
            Componente<DialogoRescoldo>(guardian);
            Transform punto = raiz.transform.Find("CP_Ojo_Rescoldo");
            if (punto == null) { punto = new GameObject("CP_Ojo_Rescoldo").transform; punto.SetParent(raiz.transform, false); }
            var limite = new SerializedObject(player.GetComponent<LimiteDeVista>());
            punto.SetPositionAndRotation(limite.FindProperty("aparicion").vector3Value, player.transform.rotation);
            PuntoSeguroCeniza checkpoint = Componente<PuntoSeguroCeniza>(punto.gameObject);
            Referencia(checkpoint, "sesion", sesion);
            RegresoDeCeniza regreso = Componente<RegresoDeCeniza>(player.gameObject);
            Referencia(regreso, "sesion", sesion); Referencia(regreso, "inicioSeguro", punto);
            CursorLock cursor = Object.FindAnyObjectByType<CursorLock>();
            if (cursor != null)
            {
                var so = new SerializedObject(cursor); so.FindProperty("managed").boolValue = true; so.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("RESCOLDO_UI_INSTALADA: escena existente, prefab y assets compartidos intactos.");
        }
        public static void InstalarYProbar()
        {
            // Solo archivos de pruebas, nunca el estado real ni partida.json.
            foreach (string sufijo in new[] { "", ".bak", ".tmp" })
            {
                string p = Path.Combine(Application.persistentDataPath, "rescoldo_ui_autotest.json" + sufijo);
                if (File.Exists(p)) File.Delete(p);
            }
            Instalar();
            EditorApplication.isPlaying = true;
        }
        public static void Probar()
        {
            EditorSceneManager.OpenScene(RescoldoBuilder.ScenePath);
            EditorApplication.isPlaying = true;
        }
    }
}
