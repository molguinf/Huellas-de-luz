using System;
using System.IO;
using HuellasDeLuz.Rescoldo;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace HuellasDeLuz.EditorTools
{
    /// <summary>
    /// Capturas de revisión de la vista de llegada (El Ojo), en modo batch y sin Play Mode.
    /// Uso: -executeMethod HuellasDeLuz.EditorTools.RescoldoCapturas.Capturar -out carpeta
    /// La foto «llegada» usa la cámara de llegada de la escena; las demás son vistas de revisión de escala y lectura.
    /// </summary>
    public static class RescoldoCapturas
    {
        [MenuItem("Huellas de Luz/Mundo 2/Capturas de revisión de El Ojo")]
        static void CapturarDesdeMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                Capturar();
        }

        public static void Capturar()
        {
            string output = "Docs/Revisiones/Rescoldo/Ojo";
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-out") output = args[i + 1];
            Directory.CreateDirectory(output);
            EditorSceneManager.OpenScene(RescoldoBuilder.ScenePath, OpenSceneMode.Single);
            UnityEngine.Object.FindAnyObjectByType<AtmosferaRescoldo>().Publicar();
            foreach (ParticleSystem ps in UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))
            {
                Camera main = Camera.main;
                ps.transform.position = main.transform.position + Vector3.up * 8f;
                ps.Simulate(18f, true, true);
            }

            var go = new GameObject("CapturaTemporal");
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.farClipPlane = 6000f;
            cam.nearClipPlane = 0.15f;
            cam.enabled = false;
            UniversalAdditionalCameraData data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

            Vector3 ojo = RescoldoMapa.Ojo;
            Vector3 ojos = ojo + Vector3.up * 1.55f;
            var llegada = GameObject.Find("CM Llegada");
            if (llegada != null)
            {
                CinemachineCamera cm = llegada.GetComponent<CinemachineCamera>();
                Foto(cam, output, "01_llegada", llegada.transform.position, llegada.transform.position + llegada.transform.forward, cm.Lens.FieldOfView);
            }
            Foto(cam, output, "02_ojos_hacia_la_fragua", ojos, new Vector3(0f, 70f, 0f), 60f);
            Foto(cam, output, "03_ojos_hacia_la_escala", ojos, RescoldoMapa.Escalon_Roto - new Vector3(0f, 40f, 0f), 60f);
            Foto(cam, output, "04_tele_escala_rota", ojos, RescoldoMapa.Escalon_Roto + new Vector3(-20f, 10f, 0f), 13f);
            Foto(cam, output, "05_tele_puerta", ojos, RescoldoMapa.Puerta_Alba + Vector3.up * 6f, 7f);
            Foto(cam, output, "06_guardian", ojo + new Vector3(-3f, 1.5f, -6f), RescoldoMapa.Guardian_Llegada + Vector3.up * 2f, 50f);
            Foto(cam, output, "07_llano_y_sentados", ojo + new Vector3(4f, 1.7f, 6f), RescoldoMapa.Llano + Vector3.up * 1f, 55f);
            Foto(cam, output, "08_hacia_el_sur_brecha", ojos, RescoldoMapa.Brecha, 60f);
            Foto(cam, output, "09_escala_general", new Vector3(30f, 420f, -520f), new Vector3(20f, 90f, 40f), 50f);
            Foto(cam, output, "10_ojo_cerca", ojo + new Vector3(5f, 2.4f, -6f), ojo + Vector3.up * 0.6f, 50f);
            UnityEngine.Object.DestroyImmediate(go);
            Debug.Log("RESCOLDO capturas en " + Path.GetFullPath(output));
            if (Application.isBatchMode)
                EditorApplication.Exit(0);
        }

        static void Foto(Camera cam, string dir, string nombre, Vector3 desde, Vector3 hacia, float fov)
        {
            cam.transform.SetPositionAndRotation(desde, Quaternion.LookRotation(hacia - desde, Vector3.up));
            cam.fieldOfView = fov;
            CaptureTools.Render(cam, Path.Combine(dir, nombre + ".png"), 1280, 720);
        }
    }
}
