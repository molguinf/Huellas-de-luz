using System;
using System.Collections.Generic;
using System.Linq;
using HuellasDeLuz.Rescoldo;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HuellasDeLuz.EditorTools
{
    public static class RescoldoA0Instalacion
    {
        const string Carpeta = "Assets/04_Models/Rescoldo/A0";
        const string Materiales = "Assets/03_Materials/Rescoldo/";

        public static void AbrirDemostracion()
        {
            EditorSceneManager.OpenScene(RescoldoBuilder.ScenePath);
            EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
        }

        [MenuItem("Huellas de luz/Rescoldo/Actualizar recursos de A0")]
        public static void ActualizarRecursos()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var escena = EditorSceneManager.OpenScene(RescoldoBuilder.ScenePath);
            var sesion = Object.FindAnyObjectByType<RescoldoSesion>();
            if (Object.FindAnyObjectByType<A0Amparo>() == null)
                throw new InvalidOperationException("Instala A0 antes de actualizar sus recursos.");
            var llamada = sesion.GetComponent<LlamadaRescoldo>();
            if (llamada == null) llamada = sesion.gameObject.AddComponent<LlamadaRescoldo>();
            ConfigurarLlamada(llamada);
            foreach (var malla in ModeloAmparo.Mallas().Values) GuardarMalla(malla);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(escena);
            if (!EditorSceneManager.SaveScene(escena)) throw new InvalidOperationException("No se pudieron guardar los recursos de A0.");
        }

        static void ConfigurarLlamada(LlamadaRescoldo llamada)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/03_Materials/Prototipo/M_Particula_Luz.mat");
            var audio = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/Huellas/Sonidos/Sfx_Pista.ogg");
            RescoldoBuilder.Set(llamada, ("materialLlamada", material), ("sonidoLlamada", audio));
        }

        [MenuItem("Huellas de luz/Rescoldo/Instalar A0")]
        public static void Instalar()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var escena = EditorSceneManager.OpenScene(RescoldoBuilder.ScenePath);
            if (Object.FindAnyObjectByType<A0Amparo>() != null) return;
            var sesion = Object.FindAnyObjectByType<RescoldoSesion>();
            var llamada = sesion.GetComponent<LlamadaRescoldo>();
            ConfigurarLlamada(llamada != null ? llamada : sesion.gameObject.AddComponent<LlamadaRescoldo>());
            var almas = escena.GetRootGameObjects().Single(g => g.name == "Almas").transform;
            var material = AssetDatabase.LoadAssetAtPath<Material>(Materiales + "M_Rescoldo_Alma.mat");
            var roca = AssetDatabase.LoadAssetAtPath<Material>(Materiales + "M_Rescoldo_Roca.mat");
            var ceniza = AssetDatabase.LoadAssetAtPath<Material>(Materiales + "M_Rescoldo_Ceniza.mat");
            if (!AssetDatabase.IsValidFolder(Carpeta)) AssetDatabase.CreateFolder("Assets/04_Models/Rescoldo", "A0");

            var mallas = ModeloAmparo.Mallas();
            foreach (var k in mallas.Keys.ToArray()) mallas[k] = GuardarMalla(mallas[k]);
            var modelo = ModeloAmparo.Construir(material, mallas);
            RescoldoBuilder.Set(modelo.AddComponent<AmparoAnimacion>(), ("materialCeniza", ceniza));
            modelo.AddComponent<AmparoRescoldo>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(modelo, Carpeta + "/Amparo.prefab");
            Object.DestroyImmediate(modelo);
            var amparo = (GameObject)PrefabUtility.InstantiatePrefab(prefab, almas);
            Physics.SyncTransforms();
            amparo.transform.SetPositionAndRotation(SendaRescoldo.PuntoApoyado(SendaRescoldo.DistanciaAmparo, amparo.transform, 1.3f),
                Quaternion.LookRotation(SendaRescoldo.Direccion(SendaRescoldo.DistanciaAmparo)));
            QuitarFiguraAnterior(almas.Find("Rescoldo_Almas").GetComponent<MeshFilter>());

            var raiz = new GameObject("A0 - La senda de Amparo");
            var umbral = Punto(raiz.transform, "Umbral del Llano", ContenidoRescoldo.CpLlano, SendaRescoldo.DistanciaUmbral);
            var celdas = Punto(raiz.transform, "Pie de las Celdas", ContenidoRescoldo.CpPieCeldas, SendaRescoldo.DistanciaPieCeldas);
            var mojon = new GameObject("Mojón del Umbral");
            mojon.transform.SetParent(raiz.transform);
            mojon.transform.position = SendaRescoldo.PuntoApoyado(SendaRescoldo.DistanciaUmbral, null, 2.65f);
            var (pilar, nucleo) = ModeloAmparo.Mojon();
            Pieza(mojon.transform, GuardarMalla(pilar), roca);
            var brasa = Pieza(mojon.transform, GuardarMalla(nucleo), material);
            var luz = new GameObject("Luz del Umbral");
            luz.transform.SetParent(mojon.transform, false);
            luz.transform.localPosition = Vector3.up * 1.38f;
            var farol = luz.AddComponent<Light>();
            farol.type = LightType.Point;
            farol.range = 7f;
            farol.intensity = 0.35f;
            farol.color = new Color(1f, 0.59f, 0.29f);
            RescoldoBuilder.Set(raiz.AddComponent<A0Amparo>(), ("sesion", sesion), ("amparo", amparo.GetComponent<AmparoRescoldo>()),
                ("umbral", umbral), ("pieCeldas", celdas), ("nucleo", brasa), ("farol", farol));
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(escena);
            if (!EditorSceneManager.SaveScene(escena)) throw new InvalidOperationException("No se pudo guardar A0.");
            Debug.Log("RESCOLDO A0 instalado.");
        }

        static PuntoSeguroCeniza Punto(Transform padre, string nombre, string id, float distancia)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre);
            go.transform.SetPositionAndRotation(SendaRescoldo.PuntoApoyado(distancia, null) + Vector3.up * 0.1f,
                Quaternion.LookRotation(SendaRescoldo.Direccion(distancia)));
            var punto = go.AddComponent<PuntoSeguroCeniza>();
            RescoldoBuilder.Set(punto, ("id", id));
            return punto;
        }

        static GameObject Pieza(Transform padre, Mesh malla, Material material)
        {
            var go = new GameObject(malla.name);
            go.transform.SetParent(padre, false);
            go.AddComponent<MeshFilter>().sharedMesh = malla;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        static Mesh GuardarMalla(Mesh malla)
        {
            string ruta = Carpeta + "/" + malla.name + ".asset";
            var existente = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            if (existente == null) { AssetDatabase.CreateAsset(malla, ruta); return malla; }
            EditorUtility.CopySerialized(malla, existente);
            Object.DestroyImmediate(malla);
            return existente;
        }

        static void QuitarFiguraAnterior(MeshFilter figura)
        {
            Mesh malla = Object.Instantiate(figura.sharedMesh);
            malla.name = "Almas_sin_Amparo_estatica";
            Vector3[] vertices = malla.vertices;
            bool[] retirar = vertices.Select(v =>
            {
                Vector3 d = figura.transform.TransformPoint(v) - RescoldoMapa.Amparo;
                d.y = 0;
                return d.sqrMagnitude < 1.6f * 1.6f;
            }).ToArray();
            for (int sub = 0; sub < malla.subMeshCount; sub++)
            {
                int[] tris = malla.GetTriangles(sub);
                var restantes = new List<int>(tris.Length);
                for (int i = 0; i < tris.Length; i += 3)
                    if (!retirar[tris[i]] || !retirar[tris[i + 1]] || !retirar[tris[i + 2]])
                    { restantes.Add(tris[i]); restantes.Add(tris[i + 1]); restantes.Add(tris[i + 2]); }
                malla.SetTriangles(restantes, sub);
            }
            figura.sharedMesh = GuardarMalla(malla);
        }
    }
}
