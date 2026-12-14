using System;
using System.IO;
using HuellasDeLuz.Rescoldo;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HuellasDeLuz.EditorTools
{
    public static class RescoldoA1Instalacion
    {
        const string Materiales = "Assets/03_Materials/Rescoldo/";

        public static void MedirAcceso()
        {
            EditorSceneManager.OpenScene(RescoldoBuilder.ScenePath);
            Physics.SyncTransforms();
            var baseRampa = SendaRescoldo.Punto(SendaRescoldo.DistanciaPieCeldas + 0.8f);
            var cima = RescoldoMapa.Celdas_Pie + new Vector3(-3f, 0f, -1.9f);
            for (int i = 0; i <= 16; i++)
            {
                Vector3 p = Vector3.Lerp(baseRampa, cima, i / 16f);
                p.y = Mathf.Lerp(0.25f, 6f, i / 16f);
                foreach (Collider c in Physics.OverlapCapsule(p + Vector3.up * 0.39f, p + Vector3.up * 1.43f, 0.36f, ~0, QueryTriggerInteraction.Ignore))
                    Debug.Log($"SONDA A1 {p} · {c.name}");
                if (SendaRescoldo.Suelo(p, null, out Vector3 suelo)) Debug.Log($"SUELO A1 {p} · {suelo.y:F2}");
            }
        }

        public static void AbrirPrueba()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-rescoldo-a1-test") < 0)
                throw new InvalidOperationException("La prueba requiere su archivo de guardado aislado.");
            foreach (string sufijo in new[] { "", ".bak", ".tmp" })
            {
                string prueba = Path.Combine(Application.persistentDataPath, "rescoldo_a1_autotest.json" + sufijo);
                if (File.Exists(prueba)) File.Delete(prueba);
            }
            RescoldoA0Instalacion.AbrirDemostracion();
        }

        [MenuItem("Huellas de luz/Rescoldo/Instalar Las Celdas")]
        public static void Instalar()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var escena = EditorSceneManager.OpenScene(RescoldoBuilder.ScenePath);
            if (UnityEngine.Object.FindAnyObjectByType<A1Celdas>() != null) return;
            var sesion = UnityEngine.Object.FindAnyObjectByType<RescoldoSesion>();
            var raiz = new GameObject("A1 - Los contrapesos de Las Celdas");
            RescoldoBuilder.Set(raiz.AddComponent<A1Celdas>(),
                ("sesion", sesion),
                ("piedra", Material("Arte/M_RescoldoArte_Piedra.mat")),
                ("hierro", Material("Arte/M_RescoldoArte_Metal.mat")),
                ("madera", Material("Arte/M_RescoldoArte_Tela.mat")),
                ("ceniza", Material("M_Rescoldo_Ceniza.mat")),
                ("alma", Material("M_Rescoldo_Alma.mat")));
            EditorSceneManager.MarkSceneDirty(escena);
            if (!EditorSceneManager.SaveScene(escena)) throw new InvalidOperationException("No se pudo guardar Las Celdas.");
        }

        static Material Material(string ruta)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(Materiales + ruta);
            if (m == null) throw new InvalidOperationException("Falta un material de Las Celdas: " + ruta);
            return m;
        }
    }
}
