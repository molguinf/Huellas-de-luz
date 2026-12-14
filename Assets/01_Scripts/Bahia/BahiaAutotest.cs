using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using HuellasDeLuz.Interaction;
using HuellasDeLuz.Player;
using HuellasDeLuz.Save;
using HuellasDeLuz.World;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>
    /// Juega la Bahía con física real, moviendo a la protagonista con la misma entrada que un jugador.
    /// Si algo se atasca lo anota y sigue, para ver todos los fallos en una pasada. Argumento: -bahiatest.
    /// </summary>
    public partial class BahiaAutotest : MonoBehaviour
    {
        static string reportPath;
        static string prueba = "partida";
        static int desde = 0;
        static bool rapido = false;
        static string partes = "protagonista,personajes,agua,bancos,campanas,descenso,interfaz";

        readonly List<string> fallos = new List<string>();
        readonly StringBuilder log = new StringBuilder();
        readonly List<float> frames = new List<float>();
        readonly Dictionary<string, List<float>> porEtapa = new Dictionary<string, List<float>>();
        string etapa = "inicio";
        Vector3 previo;
        float siguienteAviso;
        float inicio;
        bool terminado;
        readonly float limiteTotal = 2700f;
        PlayerController player;
        PlayerInteractor interactor;
        GameHUD hud;
        RegresoDeMarea regreso;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Preparar()
        {
            string[] args = Environment.GetCommandLineArgs();
            if (Array.IndexOf(args, "-bahiatest") < 0)
                return;
            for (int i = 0; i < args.Length; i++)
            {
                if (i == args.Length - 1) { if (args[i] == "-rapido") rapido = true; break; }
                if (args[i] == "-report") reportPath = args[i + 1];
                if (args[i] == "-prueba") prueba = args[i + 1];
                if (args[i] == "-desde") desde = int.Parse(args[i + 1]);
                if (args[i] == "-rapido") rapido = true;
                if (args[i] == "-partes") partes = args[i + 1];
            }
            Application.runInBackground = true;
            // Sin renderizar irían a más de mil fotogramas: la física no se parecería a una partida real.
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            SaveSystem.FileName = "bahia_test.json";
            SaveSystem.Delete();
            GameState.NewGame(GameState.DefaultSeed);
            Mundo1Sequences.SkipPresentation = true;
            var go = new GameObject("BahiaAutotest");
            DontDestroyOnLoad(go);
            go.AddComponent<BahiaAutotest>();
        }

        void OnEnable() => Application.logMessageReceived += AlRegistrar;
        void OnDisable() => Application.logMessageReceived -= AlRegistrar;

        // Una excepción no debe dejar la prueba colgada: se anota y se termina.
        void AlRegistrar(string texto, string pila, LogType tipo)
        {
            if (tipo == LogType.Exception && !terminado && pila.Contains("HuellasDeLuz"))
            {
                Fallo("Excepción: " + texto + " | " + pila.Replace("\n", " / "));
                Terminar();
            }
        }

        void Update()
        {
            if (!terminado && Time.realtimeSinceStartup - inicio > limiteTotal && inicio > 0f)
            {
                Fallo("La prueba superó el tiempo máximo");
                Terminar();
            }
            Time.timeScale = 1f;
            frames.Add(Time.unscaledDeltaTime);
            if (!porEtapa.TryGetValue(etapa, out List<float> l))
                porEtapa[etapa] = l = new List<float>();
            l.Add(Time.unscaledDeltaTime);
        }

        // Tras todos los Update: medido en Update, el orden respecto al de la protagonista podía juntar dos pasos en uno.
        void LateUpdate()
        {
            if (player != null)
            {
                Vector3 ahora = player.transform.position;
                float h = Plano(ahora - previo) / Mathf.Max(Time.deltaTime, 0.001f);
                if (h > 14f && Time.time > siguienteAviso && !terminado)
                {
                    siguienteAviso = Time.time + 0.4f;
                    Say($"    rápido: {h:0.0} m/s en {ahora}, desde {previo}, dt {Time.deltaTime * 1000f:0.0} ms, fotograma {Time.frameCount}, suelo {player.IsGrounded}, guiada {player.Guiada}, vel cc {player.GetComponent<CharacterController>().velocity}, mover {player.AutomationMove}, regresos {regreso.Regresos}");
                }
                previo = ahora;
            }
        }

        void Say(string t)
        {
            string line = $"[{Time.realtimeSinceStartup - inicio,7:0.0}s] {t}";
            log.AppendLine(line);
            Debug.Log("BAHIA " + line);
        }

        void Etapa(string nombre)
        {
            etapa = nombre;
            Say("--- " + nombre);
        }

        void Fallo(string t)
        {
            fallos.Add(t);
            Say("FALLO: " + t);
            // Tres fallos seguidos ya son una cadena: no aporta seguir.
            if (fallos.Count >= 3)
                Terminar();
        }

        void Comprobar(bool ok, string t)
        {
            if (ok) Say("ok: " + t);
            else Fallo(t);
        }

        IEnumerator Start()
        {
            inicio = Time.realtimeSinceStartup;
            yield return new WaitForSeconds(1.5f);
            player = FindAnyObjectByType<PlayerController>();
            interactor = player.GetComponent<PlayerInteractor>();
            regreso = player.GetComponent<RegresoDeMarea>();
            hud = FindAnyObjectByType<GameHUD>();
            player.AutomationActive = true;
            // La prueba comparte teclado con quien use el equipo: ninguna tecla debe pausarla.
            UI.PauseMenu pausa = FindAnyObjectByType<UI.PauseMenu>();
            if (pausa != null)
                pausa.enabled = false;
            Say($"escena lista en {player.transform.position}; hud {hud != null}, interactor {interactor != null}, regreso {regreso != null}");
            yield return Partida();
            Terminar();
        }

        void Terminar()
        {
            if (terminado)
                return;
            terminado = true;
            if (frames.Count > 30)
            {
                var ord = new List<float>(frames);
                ord.Sort();
                double total = 0;
                foreach (float f in frames) total += f;
                Say($"Rendimiento: media {frames.Count / total:0.0} FPS, 1 % peor {1f / ord[(int)(ord.Count * 0.99f)]:0.0} FPS, resolución {Screen.width}x{Screen.height}");
                foreach (KeyValuePair<string, List<float>> e in porEtapa)
                {
                    if (e.Value.Count < 20) continue;
                    double s = 0;
                    foreach (float f in e.Value) s += f;
                    Say($"  {e.Key}: {e.Value.Count / s:0.0} FPS");
                }
            }
            Say(fallos.Count == 0 ? "RESULTADO: todo correcto" : $"RESULTADO: {fallos.Count} fallos");
            foreach (string f in fallos) Say(" - " + f);
            if (!string.IsNullOrEmpty(reportPath))
                File.WriteAllText(reportPath, log.ToString());
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(fallos.Count == 0 ? 0 : 3);
#else
            Application.Quit(fallos.Count == 0 ? 0 : 3);
#endif
        }

        // ------------------------------------------------------------------ Andar

        /// <summary>Camina por los puntos en orden. Salta si se atasca; lo anota si no avanza.</summary>
        IEnumerator Andar(IList<Vector3> puntos, string nombre, bool correr = true, float tolerancia = 2.2f, bool saltarAtascos = true)
        {
            int atascos = 0;
            for (int i = 0; i < puntos.Count; i++)
            {
                Vector3 meta = puntos[i];
                float limite = Time.time + Mathf.Max(14f, Plano(meta - player.transform.position) / 2f);
                float mejor = float.MaxValue, cuandoMejor = Time.time;
                while (Plano(meta - player.transform.position) > tolerancia)
                {
                    while (hud.IsDialogueOpen || interactor.Suspended)
                    {
                        player.AutomationMove = Vector2.zero;
                        if (hud.IsDialogueOpen) interactor.AutomationPress();
                        yield return new WaitForSeconds(0.3f);
                    }
                    Vector3 d = meta - player.transform.position;
                    d.y = 0f;
                    d.Normalize();
                    player.AutomationMove = new Vector2(d.x, d.z);
                    player.AutomationSprint = correr;
                    float dist = Plano(meta - player.transform.position);
                    if (dist < mejor - 0.3f)
                    {
                        mejor = dist;
                        cuandoMejor = Time.time;
                    }
                    if (saltarAtascos && Time.time - cuandoMejor > 1.2f)
                    {
                        player.AutomationJump();
                        cuandoMejor = Time.time;
                        atascos++;
                        Say($"  atasco en {player.transform.position} hacia {meta}: {Delante()}");
                    }
                    if (Time.time > limite)
                    {
                        Vector3 frente = (meta - player.transform.position).normalized;
                        string choca = Physics.Raycast(player.transform.position + Vector3.up, frente, out RaycastHit golpe, 5f) ? $"{golpe.collider.name} a {golpe.distance:0.0} m, normal {golpe.normal}" : "nada";
                        bool suelo = Physics.Raycast(player.transform.position + Vector3.up, Vector3.down, out RaycastHit abajo, 30f);
                        Fallo($"{nombre}: no se llega al punto {i} {meta}; está en {player.transform.position}, delante {choca}, suelo {(suelo ? abajo.collider.name + " a " + abajo.distance.ToString("0.0") : "ninguno")}");
                        player.AutomationMove = Vector2.zero;
                        yield break;
                    }
                    yield return null;
                }
            }
            player.AutomationMove = Vector2.zero;
            Say($"{nombre}: recorrido en {player.transform.position}, saltos por atasco {atascos}, regresos {regreso.Regresos}");
        }

        string Delante()
        {
            Say($"    resbala {player.Resbalando}, suelo {player.IsGrounded}, entrada {player.InputEnabled}, mover {player.AutomationMove}, vel {player.GetComponent<CharacterController>().velocity}, regresos {regreso.Regresos}");
            Vector3 f = player.transform.forward;
            return Physics.Raycast(player.transform.position + Vector3.up * 0.4f, f, out RaycastHit g, 2f) ? $"{g.collider.name} a {g.distance:0.0} m, normal {g.normal}" : "nada";
        }

        static float Plano(Vector3 v)
        {
            v.y = 0f;
            return v.magnitude;
        }

        IEnumerator Teletransporte(Vector3 p)
        {
            player.Teleport(p + Vector3.up * 0.3f, Quaternion.identity);
            yield return new WaitForSeconds(0.4f);
        }
    }
}
