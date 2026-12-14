using System;
using System.Collections.Generic;
using System.IO;
using HuellasDeLuz.Reino;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static HuellasDeLuz.Reino.MundoReino;

namespace HuellasDeLuz.EditorTools.Reino
{
    /// <summary>
    /// Capturas de revisión visual del Mundo 6 desde puntos de vista fijos (en el editor, sin entrar en juego).
    /// La carpeta de salida se pasa con -capturas &lt;ruta&gt; (por defecto Docs/Mundo4/capturas).
    /// </summary>
    public static class ReinoCapturas
    {
        public static void BatchConstruirYCapturar()
        {
            try
            {
                ReinoBuilder.Build();
                ReinoPlano.Plano();
                Capturar();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError("REINO fallo: " + e);
                EditorApplication.Exit(1);
            }
        }

        public static void BatchCapturar()
        {
            try
            {
                EditorSceneManager.OpenScene(ReinoBuilder.ScenePath);
                Capturar();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError("REINO fallo: " + e);
                EditorApplication.Exit(1);
            }
        }

        static string Carpeta()
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < args.Length; i++)
                if (args[i] == "-capturas") return args[i + 1];
            return "Docs/Mundo6/capturas";
        }

        static Vector3 Ojo(float x, float z, float alto = 1.7f) => Suelo(x, z) + Vector3.up * alto;

        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);

        public static readonly List<(string id, Vector3 desde, Vector3 hacia)> Vistas = new List<(string, Vector3, Vector3)>
        {
            ("01_panorama_puente", P(-3.5f, CotaPuente + 2.4f, -22f), P(0f, CotaPuente + 9f, 300f)),
            ("02_puente_lateral", P(-62f, CotaPuente - 4f, 40f), P(0f, CotaPuente - 8f, 120f)),
            ("03_puente_bajo", P(38f, 22f, 70f), P(0f, 34f, 120f)),
            ("04_tablero", P(1.5f, CotaPuente + 1.7f, 60f), P(-8f, CotaPuente + 1.6f, 70f)),
            ("05_balcon_luz2", P(-2f, CotaPuente + 1.7f, 118f), P(8.2f, CotaPuente + 1.6f, 126f)),
            ("06_portal", P(0.5f, CotaPuente + 1.7f, 236f), P(0f, CotaPuente + 5f, 256f)),
            ("07_praderas", Ojo(-4f, 270f, 1.8f), Ojo(-10f, 330f, 2f)),
            ("08_colina_oeste", Ojo(-30f, 324f, 1.8f), Ojo(-58f, 336f, 3f)),
            ("09_arroyo_puentecillo", Ojo(8f, 402f, 1.8f), Ojo(2f, 420f, 1f)),
            ("10_valle_entrada", Ojo(1f, 486f, 2f), Ojo(-4f, 560f, 6f)),
            ("11_templete", Ojo(14f, 568f, 1.8f), Ojo(27f, 560f, 2f)),
            ("12_mirador_terraza", Ojo(-52f, 589f, 1.8f), P(-200f, 20f, 600f)),
            ("13_cascadas_este", Ojo(-2f, 560f, 1.8f), Ojo(40f, 575f, 12f)),
            ("14_puente_estrellas", Ojo(0f, 624f, 1.8f), P(0f, 36f, 670f)),
            ("15_jardin_arbol", Ojo(0f, 694f, 1.8f), P(0f, 48f, 738f)),
            ("16_jardin_lago", Ojo(-20f, 712f, 1.8f), Ojo(-35f, 722f, 0.5f)),
            ("17_arco_glicinas", Ojo(0f, 786f, 1.8f), Ojo(0f, 800f, 3f)),
            ("18_prado", Ojo(0f, 860f, 1.8f), Ojo(0f, 1040f, 2f)),
            ("19_reencuentro", Ojo(-3f, 896f, 1.7f), Ojo(0f, 1040f, 1f)),
            ("20_aereo_sur", P(60f, 160f, -160f), P(0f, 30f, 260f)),
            ("21_aereo_norte", P(-140f, 140f, 560f), P(0f, 30f, 820f)),
            ("22_santuario", P(0f, CotaPuente + 3f, 940f), MundoReino.Santuario + Vector3.up * 60f),
        };

        public static void Capturar()
        {
            string dir = Carpeta();
            Directory.CreateDirectory(dir);
            var cam = Camera.main;
            if (cam == null) throw new InvalidOperationException("no hay cámara principal");
            var brain = cam.GetComponent<CinemachineBrain>();
            if (brain != null) brain.enabled = false;
            var atmo = UnityEngine.Object.FindAnyObjectByType<AtmosferaReino>();
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            cam.fieldOfView = 54f;
            foreach (var v in Vistas)
            {
                cam.transform.SetPositionAndRotation(v.desde, Quaternion.LookRotation(v.hacia - v.desde));
                if (atmo != null)
                {
                    atmo.puntoDeVista = cam.transform;
                    atmo.Publicar();
                }
                Physics.SyncTransforms();
                if (Physics.Raycast(v.desde, (v.hacia - v.desde).normalized, out RaycastHit hit, 2000f, ~0, QueryTriggerInteraction.Ignore))
                    Debug.Log($"REINO vista {v.id}: el centro mira a «{hit.collider.name}» ({hit.collider.transform.parent?.name}) a {hit.distance:0.0} m, en {hit.point}");
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                cam.targetTexture = null;
                File.WriteAllBytes(Path.Combine(dir, v.id + ".jpg"), tex.EncodeToJPG(88));
            }
            UnityEngine.Object.DestroyImmediate(tex);
            rt.Release();
            Debug.Log($"REINO {Vistas.Count} capturas en {dir}");
        }
    }
}
