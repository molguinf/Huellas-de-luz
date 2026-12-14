using System.Collections.Generic;
using System.IO;
using System.Linq;
using HuellasDeLuz.Viaje;
using HuellasDeLuz.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HuellasDeLuz.EditorTools.Viaje
{
    /// <summary>
    /// Prepara lo común del viaje entre mundos:
    ///  · el Guardián compartido (Resources/Huellas/Guardian/Guardian.prefab): el mismo Alma_Guardian.fbx con el mismo
    ///    material de las almas (M_Orilla_Alma) y el mismo movimiento (SoulMotion) que en la Bahía, sin copiar el modelo;
    ///  · las escenas de los mundos en la compilación, en el orden del viaje, sin quitar ni reordenar las que ya estaban.
    ///   Unity.exe -batchmode -projectPath . -executeMethod HuellasDeLuz.EditorTools.Viaje.ViajePreparacion.Batch -quit
    /// </summary>
    public static class ViajePreparacion
    {
        const string Modelo = "Assets/04_Models/Orilla/Alma_Guardian.fbx";
        const string Material = "Assets/03_Materials/Orilla/M_Orilla_Alma.mat";
        const string Prefab = "Assets/Resources/Huellas/Guardian/Guardian.prefab";

        [MenuItem("Tools/Huellas/Preparar viaje entre mundos")]
        public static void Preparar()
        {
            Guardian();
            Escenas();
            AssetDatabase.SaveAssets();
        }

        public static void Batch()
        {
            Preparar();
            EditorApplication.Exit(0);
        }

        static void Guardian()
        {
            var modelo = AssetDatabase.LoadAssetAtPath<GameObject>(Modelo);
            var material = AssetDatabase.LoadAssetAtPath<Material>(Material);
            if (modelo == null || material == null)
            {
                Debug.LogError("VIAJE falta el modelo o el material del Guardián: " + Modelo + " / " + Material);
                return;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(Prefab));
            var raiz = new GameObject("Guardian");
            // Igual que BahiaBuilder.Soul: raíz que gira hacia la protagonista y el modelo dentro, girado media vuelta.
            var m = (GameObject)PrefabUtility.InstantiatePrefab(modelo);
            PrefabUtility.UnpackPrefabInstance(m, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            m.name = "Alma_Guardian";
            m.transform.SetParent(raiz.transform, false);
            m.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            foreach (Renderer r in m.GetComponentsInChildren<Renderer>())
            {
                r.sharedMaterial = material;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            foreach (Collider c in m.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            var mov = raiz.AddComponent<SoulMotion>();
            var so = new SerializedObject(mov);
            so.FindProperty("model").objectReferenceValue = m.transform;
            so.FindProperty("bob").floatValue = 0.02f;
            so.FindProperty("lookDistance").floatValue = 7f;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(raiz, Prefab);
            Object.DestroyImmediate(raiz);
            Debug.Log("VIAJE Guardián compartido: " + Prefab);
        }

        static void Escenas()
        {
            var lista = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (Mundo mundo in Mundos.Todos)
            {
                string ruta = "Assets/00_Scenes/" + mundo.Escena + ".unity";
                if (!File.Exists(ruta)) { Debug.Log("VIAJE sin escena todavía: " + mundo.Nombre + " (" + ruta + ")"); continue; }
                EditorBuildSettingsScene e = lista.FirstOrDefault(s => s.path == ruta);
                if (e == null) { lista.Add(new EditorBuildSettingsScene(ruta, true)); Debug.Log("VIAJE escena añadida a la compilación: " + ruta); }
                else if (!e.enabled) { e.enabled = true; Debug.Log("VIAJE escena activada: " + ruta); }
            }
            EditorBuildSettings.scenes = lista.ToArray();
        }
    }
}
