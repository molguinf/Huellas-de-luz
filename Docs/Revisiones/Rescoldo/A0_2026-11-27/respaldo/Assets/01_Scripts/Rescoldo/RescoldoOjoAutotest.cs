using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using HuellasDeLuz.CameraSystem;
using HuellasDeLuz.Player;
using UnityEngine;

namespace HuellasDeLuz.Rescoldo
{
    /// <summary>
    /// Prueba en partida de la vista de llegada (El Ojo), con la física real del controlador y la cámara de juego.
    /// Argumento: -rescoldotest [-report ruta] [-fotos carpeta]. Solo mide lo que existe: el suelo del Ojo, el paseo
    /// alrededor, el salto, el límite provisional y lo que ve la cámara de juego.
    /// </summary>
    public class RescoldoOjoAutotest : MonoBehaviour
    {
        public const string ClaveMenu = "RescoldoOjoAutotest.Menu";
        static string reportPath = "Docs/Revisiones/Rescoldo/Ojo/prueba_en_partida.txt", dirFotos = "Docs/Revisiones/Rescoldo/Ojo/Juego";
        readonly StringBuilder log = new StringBuilder();
        readonly List<string> fallos = new List<string>();
        readonly List<float> frames = new List<float>();
        PlayerController player;
        bool terminado;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Preparar()
        {
            string[] args = Environment.GetCommandLineArgs();
            bool desdeMenu = false;
#if UNITY_EDITOR
            desdeMenu = UnityEditor.SessionState.GetBool(ClaveMenu, false);
            UnityEditor.SessionState.EraseBool(ClaveMenu);
#endif
            if (Array.IndexOf(args, "-rescoldotest") < 0 && !desdeMenu)
                return;
            LlegadaRescoldo.Saltar = true;
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-report") reportPath = args[i + 1];
                if (args[i] == "-fotos") dirFotos = args[i + 1];
            }
            Application.runInBackground = true;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            var go = new GameObject("RescoldoOjoAutotest");
            DontDestroyOnLoad(go);
            go.AddComponent<RescoldoOjoAutotest>();
        }

        void Say(string s)
        {
            log.AppendLine(s);
            Debug.Log("RESCOLDO_TEST " + s);
        }

        void Fallo(string s)
        {
            fallos.Add(s);
            Say("FALLO " + s);
        }

        void Comprobar(bool bien, string s)
        {
            if (bien) Say("ok    " + s);
            else Fallo(s);
        }

        void OnEnable() => Application.logMessageReceived += AlRegistrar;
        void OnDisable() => Application.logMessageReceived -= AlRegistrar;

        void AlRegistrar(string texto, string pila, LogType tipo)
        {
            if (tipo == LogType.Exception && !terminado)
            {
                Fallo("Excepción: " + texto + " | " + pila.Replace("\n", " / "));
                Terminar();
            }
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(dirFotos);
            if (!string.IsNullOrEmpty(reportPath))
                Directory.CreateDirectory(Path.GetDirectoryName(reportPath));
            float t0 = Time.realtimeSinceStartup;
            while (player == null && Time.realtimeSinceStartup - t0 < 20f)
            {
                player = FindAnyObjectByType<PlayerController>();
                yield return null;
            }
            if (player == null)
            {
                Fallo("no hay protagonista en la escena");
                Terminar();
                yield break;
            }
            player.AutomationActive = true;
            yield return Esperar(2.0f);
            Vector3 inicio = player.transform.position;
            Comprobar(player.IsGrounded, $"de pie al llegar, en {inicio}");
            Comprobar(Mathf.Abs(inicio.y - RescoldoMapa.Ojo.y) < 1.2f, $"apoyada en el suelo del Ojo (y = {inicio.y:0.00} m)");

            // Fotos con la cámara de juego, tal como la verá quien juegue: hacia el norte, mirando arriba y alrededor.
            yield return Foto("juego_norte", 0f, 4f);
            yield return Foto("juego_norte_arriba", 0f, -10f);
            yield return Foto("juego_guardian", 60f, 6f);
            yield return Foto("juego_llano", -45f, 8f);
            yield return Foto("juego_sur", 180f, 8f);
            OrbitCameraInput.Instancia?.Soltar();

            // Paseo corriendo en cuatro direcciones: el suelo sostiene y no hay atascos.
            foreach ((string nombre, Vector2 dir) in new[] { ("norte", Vector2.up), ("este", Vector2.right), ("sur", Vector2.down), ("oeste", Vector2.left) })
            {
                Vector3 a = player.transform.position;
                float minY = a.y, enSuelo = 0f, total = 0f;
                player.AutomationMove = dir;
                player.AutomationSprint = true;
                float fin = Time.time + 3f;
                while (Time.time < fin)
                {
                    yield return null;
                    minY = Mathf.Min(minY, player.transform.position.y);
                    total += Time.deltaTime;
                    if (player.IsGrounded) enSuelo += Time.deltaTime;
                }
                player.AutomationMove = Vector2.zero;
                yield return Esperar(0.6f);
                Vector3 b = player.transform.position;
                float d = Vector3.Distance(new Vector3(a.x, 0, a.z), new Vector3(b.x, 0, b.z));
                Comprobar(d > 15f, $"corre hacia el {nombre}: {d:0.0} m en 3 s (a 7 m/s serían ~21 m)");
                Comprobar(minY > -1.5f, $"hacia el {nombre} no atraviesa el suelo (mínimo y = {minY:0.00})");
                Comprobar(enSuelo / total > 0.9f, $"hacia el {nombre} pisa suelo el {100f * enSuelo / total:0} % del tiempo");
            }

            // Salto en el sitio: la altura real del salto sobre este suelo.
            yield return Esperar(0.5f);
            float y0 = player.transform.position.y, cima = y0;
            player.AutomationJump();
            float finSalto = Time.time + 1.2f;
            while (Time.time < finSalto)
            {
                yield return null;
                cima = Mathf.Max(cima, player.transform.position.y);
            }
            Comprobar(Mathf.Abs(cima - y0 - player.JumpHeight) < 0.2f, $"salto en el sitio: sube {cima - y0:0.00} m (el controlador dice {player.JumpHeight} m)");

            // Límite provisional: correr 25 s hacia la Fragua no la saca de la zona construida.
            Comprobar(player.IsGrounded, "apoyada despues del salto");
            for (int intento = 0; intento < 3; intento++)
            {
                float baseY = player.transform.position.y;
                float alto = baseY;
                player.AutomationJump();
                float hasta = Time.time + 1.5f;
                while (Time.time < hasta)
                {
                    yield return null;
                    alto = Mathf.Max(alto, player.transform.position.y);
                }
                Comprobar(alto - baseY > 1.1f && player.IsGrounded &&
                    Mathf.Abs(player.transform.position.y - baseY) < 0.12f,
                    $"salto repetido {intento + 1}: despega y aterriza sin hundirse");
            }

            LimiteDeVista limite = player.GetComponent<LimiteDeVista>();
            player.AutomationMove = Vector2.up;
            player.AutomationSprint = true;
            yield return Esperar(25f);
            player.AutomationMove = Vector2.zero;
            if (limite != null)
            {
                Vector3 d = player.transform.position - limite.Centro;
                d.y = 0f;
                Comprobar(d.magnitude <= limite.Radio + 0.6f, $"el límite provisional la retiene: a {d.magnitude:0.0} m del Ojo (radio {limite.Radio} m)");
            }

            // Rendimiento en reposo, con la cámara de juego hacia el norte. En modo batch la GPU no presenta en pantalla:
            // la cifra sirve para comparar, no como medida definitiva del equipo objetivo.
            OrbitCameraInput.Instancia?.Guiar(0f, 4f);
            frames.Clear();
            float finFps = Time.time + 8f;
            while (Time.time < finFps)
            {
                yield return null;
                frames.Add(Time.unscaledDeltaTime);
            }
            Terminar();
        }

        IEnumerator Esperar(float s)
        {
            float fin = Time.time + s;
            while (Time.time < fin)
                yield return null;
        }

        IEnumerator Foto(string nombre, float yaw, float pitch)
        {
            OrbitCameraInput.Instancia?.Guiar(yaw, pitch, 0f, 0f, 8f);
            yield return Esperar(2.5f);
            Camera cam = Camera.main;
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(dirFotos, nombre + ".png"), tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            Destroy(tex);
            rt.Release();
            Destroy(rt);
            Say($"foto {nombre}: cámara en {cam.transform.position}, mirando {cam.transform.forward}");
        }

        void Terminar()
        {
            if (terminado)
                return;
            terminado = true;
            if (frames.Count > 30)
            {
                frames.Sort();
                double total = 0;
                foreach (float f in frames) total += f;
                Say($"Rendimiento en reposo (modo batch, orientativo): media {frames.Count / total:0.0} FPS, 1 % peor {1f / frames[(int)(frames.Count * 0.99f)]:0.0} FPS");
            }
            Say(fallos.Count == 0 ? "RESULTADO: todo correcto" : $"RESULTADO: {fallos.Count} fallos");
            foreach (string f in fallos) Say(" - " + f);
            if (!string.IsNullOrEmpty(reportPath))
                File.WriteAllText(reportPath, log.ToString());
#if UNITY_EDITOR
            LlegadaRescoldo.Saltar = false;
            if (Application.isBatchMode)
                UnityEditor.EditorApplication.Exit(fallos.Count == 0 ? 0 : 3);
            else
                UnityEditor.EditorApplication.isPlaying = false;
#endif
        }
    }
}
