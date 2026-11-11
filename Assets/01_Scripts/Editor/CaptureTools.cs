using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using HuellasDeLuz.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HuellasDeLuz.EditorTools
{
    /// <summary>
    /// Capturas de una escena desde la línea de comandos (revisión visual en modo batch).
    /// Uso: -executeMethod HuellasDeLuz.EditorTools.CaptureTools.Capture -scene Assets/x.unity -out carpeta
    ///      -shot nombre:px,py,pz:tx,ty,tz  (repetible)  -restore x,y,z,radio  -warm 0.5  -fog r,g,b,densidad  -fov 55
    /// </summary>
    public static class CaptureTools
    {
        public static void Capture()
        {
            string[] args = Environment.GetCommandLineArgs();
            string scene = null, output = "Temp/Capturas";
            const int width = 1280, height = 720;
            var shots = new List<string>();
            float fov = 58f;
            int sphere = -1;
            Vector4? restore = null;
            float warm = 0f;
            float[] fog = { 0.21f, 0.26f, 0.34f, 0.0052f };
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-scene") scene = args[i + 1];
                else if (args[i] == "-out") output = args[i + 1];
                else if (args[i] == "-shot") shots.Add(args[i + 1]);
                else if (args[i] == "-fov") fov = F(args[i + 1]);
                else if (args[i] == "-warm") warm = F(args[i + 1]);
                else if (args[i] == "-fog") fog = Array.ConvertAll(args[i + 1].Split(','), F);
                else if (args[i] == "-restore")
                {
                    float[] v = Array.ConvertAll(args[i + 1].Split(','), F);
                    restore = new Vector4(v[0], v[1], v[2], v[3]);
                }
            }
            if (scene != null)
                EditorSceneManager.OpenScene(scene, OpenSceneMode.Single);
            Directory.CreateDirectory(output);

            RestorationField.Clear();
            if (restore.HasValue)
                RestorationField.SetSphere(ref sphere, restore.Value, restore.Value.w);
            Shader.SetGlobalVector("_HL_HeightFog", new Vector4(-22f, -70f, 0.92f, 0f));
            Shader.SetGlobalVector("_HL_Wind", new Vector4(1f, 0.3f, 0.7f, 0f));

            var color = new Color(fog[0], fog[1], fog[2]);
            RenderSettings.fog = true;
            RenderSettings.fogColor = color;
            RenderSettings.fogDensity = fog[3];
            Color ambient = Color.Lerp(color, Color.white, 0.3f - warm * 0.1f) * Mathf.Lerp(1.15f, 0.8f, warm);
            RenderSettings.ambientSkyColor = ambient;
            RenderSettings.ambientEquatorColor = ambient * 0.72f;
            RenderSettings.ambientGroundColor = ambient * 0.34f;
            if (RenderSettings.skybox != null)
                RenderSettings.skybox.SetFloat("_Warm", warm);
            if (RenderSettings.sun != null)
            {
                RenderSettings.sun.color = Color.Lerp(new Color(0.8f, 0.86f, 1f), new Color(1f, 0.85f, 0.66f), warm);
                RenderSettings.sun.intensity = Mathf.Lerp(1.05f, 1.25f, warm);
            }

            var go = new GameObject("CapturaTemporal");
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.farClipPlane = 1800f;
            cam.nearClipPlane = 0.15f;
            cam.fieldOfView = fov;
            cam.enabled = false;
            UniversalAdditionalCameraData data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

            foreach (string shot in shots)
            {
                string[] parts = shot.Split(':');
                go.transform.position = Parse(parts[1]);
                go.transform.rotation = Quaternion.LookRotation(Parse(parts[2]) - go.transform.position);
                Render(cam, Path.Combine(output, parts[0] + ".png"), width, height);
            }
            UnityEngine.Object.DestroyImmediate(go);
        }

        public static void Render(Camera cam, string path, int width, int height)
        {
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(tex);
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
            Debug.Log("Captura: " + path);
        }

        static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);

        static Vector3 Parse(string s)
        {
            string[] c = s.Split(',');
            return new Vector3(F(c[0]), F(c[1]), F(c[2]));
        }
    }
}
