using System;
using System.Collections.Generic;
using System.IO;
using HuellasDeLuz.Jardines;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static HuellasDeLuz.Jardines.MundoJardines;

namespace HuellasDeLuz.EditorTools.Jardines
{
    /// <summary>
    /// Capturas de revisión visual del Mundo 4 desde puntos de vista fijos (en el editor, sin entrar en juego).
    /// La carpeta de salida se pasa con -capturas &lt;ruta&gt; (por defecto Docs/Mundo4/capturas).
    /// </summary>
    public static class JardinesCapturas
    {
        public static void BatchConstruirYCapturar()
        {
            try
            {
                JardinesBuilder.Build();
                JardinesPlano.Plano();
                Capturar();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError("JARDINES fallo: " + e);
                EditorApplication.Exit(1);
            }
        }

        public static void BatchCapturar()
        {
            try
            {
                EditorSceneManager.OpenScene(JardinesBuilder.ScenePath);
                Capturar();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError("JARDINES fallo: " + e);
                EditorApplication.Exit(1);
            }
        }

        static string Carpeta()
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < args.Length; i++)
                if (args[i] == "-capturas") return args[i + 1];
            return "Docs/Mundo4/capturas";
        }

        static Vector3 Ojo(float x, float z, float alto = 1.7f) => Suelo(x, z) + Vector3.up * alto;

        public static readonly List<(string id, Vector3 desde, Vector3 hacia)> Vistas = new List<(string, Vector3, Vector3)>
        {
            ("01_llegada", Ojo(0f, -46f, 2.2f), Ojo(-2f, -10f, 9f)),
            ("02_bosque", Ojo(3f, 30f, 2f), Ojo(-2f, 66f, 7f)),
            ("03_copas", Ojo(-4f, 66f, 1.6f), Ojo(4f, 86f, 26f)),
            ("04_brote1", Ojo(-3f, 134f, 2.2f), Ojo(-15f, 127f, 1f)),
            ("05_mirador", Ojo(38f, 162f, 1.8f), new Vector3(110f, -15f, 176f)),
            ("06_arroyo", Ojo(-2f, 166f, 2f), Ojo(0f, 190f, 2f)),
            ("07_muro", Ojo(1f, 200f, 2f), Ojo(0f, 214f, 2.5f)),
            ("08_canon_entrada", Ojo(1f, 236f, 2f), Ojo(6f, 290f, 10f)),
            ("09_canon_medio", Ojo(4f, 318f, 2f), Ojo(-3f, 372f, 14f)),
            ("10_cabecera", Ojo(-2.5f, 360f, 2f), new Vector3(-5f, 28f, 398f)),
            ("11_cornisa", new Vector3(CaraCanon(345f, 1) - 0.4f, 28.8f, 345f), new Vector3(-8f, 14f, 320f)),
            ("12_manantial", new Vector3(21f, CotaManantial + 1.8f, 409f), new Vector3(2f, 46f, 426f)),
            ("13_balsa", new Vector3(-21.5f, CotaBalsa + 1.8f, 414f), new Vector3(-5f, 36f, 396f)),
            ("14_grieta", Ojo(5.2f, 411f, 1.9f), Ojo(1f, 440f, 6f)),
            ("15_corazon", Ojo(0f, 455f, 2f), new Vector3(0f, 34f, 505f)),
            ("16_corazon_lado", Ojo(-30f, 474f, 2f), new Vector3(0f, 26f, 505f)),
            ("17_contemplacion", Ojo(0f, 557f, 1.9f), new Vector3(0f, -20f, 720f)),
            ("18_aereo_sur", new Vector3(30f, 180f, -160f), new Vector3(0f, 0f, 200f)),
            ("19_aereo_norte", new Vector3(-60f, 160f, 340f), new Vector3(0f, 20f, 500f)),
            ("20_norte_alto", new Vector3(0f, 60f, 540f), new Vector3(0f, -40f, 800f)),
            ("21_mirador_borde", Ojo(44.5f, 162f, 1.8f), new Vector3(120f, -20f, 170f)),
        };

        public static void Capturar()
        {
            string dir = Carpeta();
            Directory.CreateDirectory(dir);
            var perfil = new System.Text.StringBuilder("JARDINES perfil z=162: ");
            for (float x = 38f; x <= 64f; x += 2f) perfil.Append($"{x:0}:{Altura(x, 162f):0.0} ");
            perfil.Append(" | perfil x=0: ");
            for (float z = 540f; z <= 600f; z += 5f) perfil.Append($"{z:0}:{Altura(0f, z):0.0} ");
            Debug.Log(perfil.ToString());
            var cam = Camera.main;
            if (cam == null) throw new InvalidOperationException("no hay cámara principal");
            var brain = cam.GetComponent<CinemachineBrain>();
            if (brain != null) brain.enabled = false;
            var atmo = UnityEngine.Object.FindAnyObjectByType<AtmosferaJardines>();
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
                    Debug.Log($"JARDINES vista {v.id}: el centro mira a «{hit.collider.name}» ({hit.collider.transform.parent?.name}) a {hit.distance:0.0} m, en {hit.point}");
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
            Debug.Log($"JARDINES {Vistas.Count} capturas en {dir}");
        }
    }
}
