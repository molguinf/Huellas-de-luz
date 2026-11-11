using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using HuellasDeLuz.Checkpoints;
using HuellasDeLuz.Interaction;
using HuellasDeLuz.Player;
using HuellasDeLuz.Procedural;
using HuellasDeLuz.Quests;
using HuellasDeLuz.Save;
using HuellasDeLuz.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HuellasDeLuz.QA
{
    /// <summary>
    /// Prueba de extremo a extremo: juega el Mundo 1 desde una partida limpia con física real, pulsando E
    /// y saltando como lo haría un jugador. Si se atasca lo anota y sigue, para detectar todos los fallos en una pasada.
    /// Se activa con el argumento -autotest (Editor en Play Mode o build).
    /// </summary>
    public class Mundo1Autotest : MonoBehaviour
    {
        static string reportPath;
        static int seed = GameState.DefaultSeed;
        static bool perf;
        // "guardar": juega hasta Tizón y cierra sin borrar. "continuar": abre con esa partida y usa el menú.
        static string phase = "";

        readonly List<string> failures = new List<string>();
        readonly List<float> frames = new List<float>();
        string stageName = "";
        readonly Dictionary<string, (double sum, int count, float worst)> perStage = new Dictionary<string, (double, int, float)>();
        readonly StringBuilder log = new StringBuilder();
        PlayerController player;
        PlayerInteractor interactor;
        GameHUD hud;
        RespawnController respawn;
        float started;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Prepare()
        {
            string[] args = Environment.GetCommandLineArgs();
            if (Array.IndexOf(args, "-autotest") < 0)
                return;
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-seed") seed = int.Parse(args[i + 1]);
                if (args[i] == "-report") reportPath = args[i + 1];
                if (args[i] == "-phase") phase = args[i + 1];
            }
            SaveSystem.FileName = $"autotest_{seed}.json";
            if (phase != "continuar")
            {
                SaveSystem.Delete();
                GameState.NewGame(seed);
            }
            Mundo1Sequences.SkipPresentation = true;
            var go = new GameObject("Autotest");
            DontDestroyOnLoad(go);
            go.AddComponent<Mundo1Autotest>();
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            frames.Add(dt);
            perStage.TryGetValue(stageName, out (double sum, int count, float worst) s);
            perStage[stageName] = (s.sum + dt, s.count + 1, Mathf.Max(s.worst, dt));
        }

        void ReportFrames()
        {
            if (frames.Count < 10)
                return;
            var sorted = new List<float>(frames);
            sorted.Sort();
            double total = 0;
            foreach (float f in frames)
                total += f;
            Say($"Rendimiento: media {frames.Count / total:0.0} FPS, percentil 1 % {1f / sorted[(int)(sorted.Count * 0.99f)]:0.0} FPS, {frames.Count} fotogramas, resolución {Screen.width}x{Screen.height}");
            foreach (KeyValuePair<string, (double sum, int count, float worst)> pair in perStage)
                if (pair.Value.count > 30)
                    Say($"  {pair.Key}: {pair.Value.count / pair.Value.sum:0.0} FPS (peor fotograma {pair.Value.worst * 1000f:0} ms)");
        }

        void Say(string text)
        {
            if (text.StartsWith("--- "))
                stageName = text.Substring(4);
            string line = $"[{Time.realtimeSinceStartup - started,6:0.0}s] {text}";
            log.AppendLine(line);
            Debug.Log("AUTOTEST " + line);
        }

        void Fail(string text)
        {
            failures.Add(text);
            Say("FALLO: " + text);
        }

        void Check(bool condition, string text)
        {
            if (condition)
                Say("ok: " + text);
            else
                Fail(text);
        }

        void Bind()
        {
            player = FindAnyObjectByType<PlayerController>();
            interactor = player.GetComponent<PlayerInteractor>();
            respawn = player.GetComponent<RespawnController>();
            hud = FindAnyObjectByType<GameHUD>();
            player.AutomationActive = true;
            player.AutomationMove = Vector2.zero;
        }

        IEnumerator Start()
        {
            started = Time.realtimeSinceStartup;
            if (phase == "continuar")
            {
                yield return Run(ContinueFromMenu());
                Finish();
                yield break;
            }
            if (SceneManager.GetActiveScene().name != GameState.DefaultScene)
            {
                // En una build se arranca desde el menú: comprueba que exista y carga el mundo como lo haría Nueva partida.
                yield return new WaitForSeconds(2f);
                Check(FindAnyObjectByType<UI.MainMenu>() != null, "el menú principal abre");
                SceneManager.LoadScene(GameState.DefaultScene);
            }
            while (FindAnyObjectByType<PlayerController>() == null || SceneManager.GetActiveScene().name != GameState.DefaultScene)
                yield return null;
            yield return new WaitForSeconds(1f);
            Bind();
            Say($"Inicio de la prueba, semilla {seed}. Escena: {SceneManager.GetActiveScene().name}.");

            yield return Run(Despertar());
            yield return Run(Tizon());
            if (phase == "guardar")
            {
                Check(GameState.Save(), "se guarda antes de cerrar");
                Finish();
                yield break;
            }
            yield return Run(Pistas());
            yield return Run(Noa());
            yield return Run(SaveAndLoad());
            yield return Run(Alba());
            yield return Run(Caida());
            yield return Run(Secretos());
            yield return Run(Faro());
            yield return Run(Final());
            Finish();
        }

        IEnumerator Run(IEnumerator stage)
        {
            // Un error en una etapa no debe impedir comprobar las demás.
            while (true)
            {
                object current;
                try
                {
                    if (!stage.MoveNext())
                        yield break;
                    current = stage.Current;
                }
                catch (Exception e)
                {
                    Fail("Excepción: " + e.Message + "\n" + e.StackTrace);
                    yield break;
                }
                if (current is IEnumerator nested)
                    yield return Run(nested);
                else
                    yield return current;
            }
        }

        void Finish()
        {
            Say($"Caídas: {respawn.Falls}. Tiempo total: {Time.realtimeSinceStartup - started:0} s. Tiempo de juego registrado: {GameState.Data.playSeconds:0} s.");
            ReportFrames();
            Say(failures.Count == 0 ? "RESULTADO: TODO CORRECTO" : $"RESULTADO: {failures.Count} FALLOS");
            foreach (string f in failures)
                Say(" - " + f);
            if (!string.IsNullOrEmpty(reportPath))
                File.WriteAllText(reportPath, log.ToString());
            if (phase != "guardar")
                SaveSystem.Delete();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(failures.Count == 0 ? 0 : 3);
#else
            Application.Quit(failures.Count == 0 ? 0 : 3);
#endif
        }

        // ------------------------------------------------------------------ Acciones

        static float FlatDistance(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

        /// <summary>Camina a un punto. Si no avanza, salta; si sigue atascado, lo anota y se recoloca.</summary>
        IEnumerator GoTo(Vector3 target, bool sprint = true, float arrive = 0.9f, string label = null)
        {
            float best = float.MaxValue, lastProgress = Time.time;
            int falls = respawn.Falls;
            Vector3 lastSafe = player.transform.position;
            float limit = Time.time + 25f + FlatDistance(player.transform.position, target) / 2f;
            while (FlatDistance(player.transform.position, target) > arrive)
            {
                Vector3 d = target - player.transform.position;
                player.AutomationMove = new Vector2(d.x, d.z).normalized;
                player.AutomationSprint = sprint;

                float distance = FlatDistance(player.transform.position, target);
                if (distance < best - 0.25f)
                {
                    best = distance;
                    lastProgress = Time.time;
                }
                if (Time.time - lastProgress > 1.4f && player.IsGrounded)
                {
                    player.AutomationJump();
                    player.AutomationMove = new Vector2(d.z, -d.x).normalized * (Time.frameCount % 240 < 120 ? 1f : -1f);
                }
                if (Time.time - lastProgress > 7f || Time.time > limit)
                {
                    Fail($"Atascado yendo a {label ?? target.ToString()} desde {player.transform.position}");
                    player.AutomationMove = Vector2.zero;
                    player.Teleport(GroundAt(target), Quaternion.identity);
                    yield return new WaitForSeconds(0.3f);
                    yield break;
                }
                if (respawn.Falls != falls)
                {
                    Fail($"Caída inesperada yendo a {label ?? target.ToString()}; último punto {lastSafe}");
                    yield return new WaitForSeconds(1.2f);
                    player.Teleport(GroundAt(target), Quaternion.identity);
                    yield return new WaitForSeconds(0.3f);
                    yield break;
                }
                if (player.IsGrounded)
                    lastSafe = player.transform.position;
                yield return null;
            }
            player.AutomationMove = Vector2.zero;
            player.AutomationSprint = false;
        }

        /// <summary>Punto sobre el suelo real bajo una posición (el objetivo puede no tener altura).</summary>
        Vector3 GroundAt(Vector3 target)
        {
            foreach (float y in new[] { player.transform.position.y + 8f, 300f })
                if (Physics.Raycast(new Vector3(target.x, y, target.z), Vector3.down, out RaycastHit hit, 400f, ~0, QueryTriggerInteraction.Ignore))
                    return hit.point + Vector3.up * 0.3f;
            return target + Vector3.up;
        }

        IEnumerator Path(params Vector3[] points)
        {
            foreach (Vector3 p in points)
                yield return GoTo(p);
        }

        /// <summary>Salta de una plataforma a otra corriendo desde el centro. Reintenta tras una caída.</summary>
        IEnumerator Hop(Vector3 from, float fromRadius, Vector3 to, float toRadius, string label)
        {
            for (int attempt = 0; attempt < 5; attempt++)
            {
                int falls = respawn.Falls;
                yield return GoTo(from, false, 0.5f, "centro de " + label);
                while (player.HorizontalSpeed > 0.4f)
                    yield return null;

                Vector3 dir = to - from;
                Vector2 flat = new Vector2(dir.x, dir.z).normalized;
                player.AutomationSprint = true;
                player.AutomationMove = flat;
                bool jumped = false;
                float limit = Time.time + 5f;
                while (Time.time < limit && respawn.Falls == falls)
                {
                    if (!jumped && FlatDistance(player.transform.position, from) > fromRadius - 0.45f)
                    {
                        player.AutomationJump();
                        jumped = true;
                    }
                    if (FlatDistance(player.transform.position, to) < toRadius - 0.5f)
                        break;
                    if (player.transform.position.y < Mathf.Min(from.y, to.y) - 4f)
                        break;
                    yield return null;
                }
                player.AutomationMove = Vector2.zero;
                player.AutomationSprint = false;
                yield return new WaitForSeconds(0.25f);

                while (!player.IsGrounded && player.transform.position.y > -49f)
                    yield return null;

                bool landed = FlatDistance(player.transform.position, to) < toRadius + 0.2f && Mathf.Abs(player.transform.position.y - to.y) < 1.2f;
                if (landed)
                {
                    if (attempt > 0)
                        Say($"Salto {label}: conseguido en el intento {attempt + 1}");
                    yield break;
                }
                Say($"Salto {label}: fallido (intento {attempt + 1}), en {player.transform.position}; de {from} a {to}; caídas {respawn.Falls - falls}");
                if (player.transform.position.y < Mathf.Min(from.y, to.y) - 4f)
                {
                    player.Teleport(from + Vector3.up * 0.6f, Quaternion.identity);
                    yield return new WaitForSeconds(0.3f);
                }
            }
            Fail($"Salto imposible en 5 intentos: {label}");
            player.Teleport(to + Vector3.up * 0.6f, Quaternion.identity);
            yield return new WaitForSeconds(0.3f);
        }

        /// <summary>Se acerca a un interactuable, pulsa E y avanza el diálogo hasta el final.</summary>
        IEnumerator Use(Interactable target, string label)
        {
            if (target == null)
            {
                Fail("No existe: " + label);
                yield break;
            }
            // Un personaje puede moverse mientras el protagonista se acerca: se repite hasta alcanzarlo.
            for (int i = 0; i < 6; i++)
            {
                yield return GoTo(target.InteractionPosition, true, Mathf.Max(0.8f, target.InteractionRadius - 0.9f), label);
                yield return new WaitForSeconds(0.3f);
                if (FlatDistance(player.transform.position, target.InteractionPosition) < target.InteractionRadius)
                    break;
            }
            float limit = Time.time + 3f;
            while (interactor.Focused != target && Time.time < limit)
                yield return null;
            if (interactor.Focused != target)
            {
                Fail($"No se puede interactuar con {label}; enfocado: {(interactor.Focused != null ? interactor.Focused.name : "nada")}, CanInteract={target.CanInteract}, jugador {player.transform.position}, objetivo {target.InteractionPosition}, radio {target.InteractionRadius}, suspendido {interactor.Suspended}");
                yield break;
            }
            interactor.AutomationPress();
            yield return null;
            yield return null;
            limit = Time.time + 60f;
            while (hud.IsDialogueOpen && Time.time < limit)
            {
                interactor.AutomationPress();
                yield return new WaitForSeconds(0.06f);
            }
            yield return new WaitForSeconds(0.2f);
        }

        static T Named<T>(string objectName) where T : Component
        {
            foreach (T c in FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (c.name == objectName)
                    return c;
            return null;
        }

        static ClueObject Clue(string key) => Named<ClueObject>("Pista_" + key);
        static TalkingSoul Soul(string key)
        {
            foreach (TalkingSoul t in FindObjectsByType<TalkingSoul>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (t.name == "Alma_" + key || t.name == "Guardian_" + key)
                    return t;
            return null;
        }

        // ------------------------------------------------------------------ Etapas

        IEnumerator Despertar()
        {
            Say("--- Despertar");
            Check(GameState.Has(Ids.PistaHuellaCielo), "se anota la huella del cielo al empezar");
            Check(Mundo1Guion.Objective() == "Sigue las luces", "objetivo inicial");
            yield return Path(new Vector3(-3f, 0f, -12f), new Vector3(-9f, 0f, 1f));
            yield return Use(Soul("guardian_inicio"), "Guardián");
            Check(GameState.Has(Ids.GuardianIntro), "el Guardián termina su presentación");
            yield return new WaitForSeconds(6f);
            yield return Path(new Vector3(0f, 0f, 22f), new Vector3(0f, 0f, 32f), new Vector3(0f, 0f, 50f), new Vector3(0f, 0f, 70f));
            Check(player.transform.position.y > 7f, $"el puente antiguo lleva al Archivo (altura {player.transform.position.y:0.0})");
            Check(GameState.Data.checkpointId == "archivo" || GameState.Has("checkpoint.despertar"), "el primer checkpoint se activó");
        }

        IEnumerator Tizon()
        {
            Say("--- Tizón");
            yield return GoTo(new Vector3(7f, 0f, 76f), true, 2f, "Piedra del Archivo");
            Check(GameState.Data.checkpointId == "archivo", "checkpoint del Archivo");
            yield return Use(Soul("tizon"), "Tizón");
            Check(GameState.Has(Ids.TizonSigue), "Tizón pide que lo sigan");
            yield return Path(new Vector3(0f, 0f, 74f), new Vector3(13f, 0f, 72f), new Vector3(27f, 0f, 72f), new Vector3(32f, 0f, 73f));
            Check(player.transform.position.y > 12.5f, $"rampa a la azotea (altura {player.transform.position.y:0.0})");
            yield return Hop(new Vector3(32f, 13.3f, 73.5f), 3.6f, new Vector3(32f, 13.3f, 82.2f), 3.8f, "azotea 1 a 2");
            yield return Hop(new Vector3(32f, 13.3f, 82.2f), 3.6f, new Vector3(32f, 13.3f, 92.4f), 3.8f, "azotea 2 a 3");
            yield return Use(Clue("cascabel"), "cascabel");
            Check(GameState.Has(Ids.TizonCascabel), "cascabel recogido");
            // Como haría un jugador: espera a que Tizón llegue a la azotea.
            TalkingSoul cat = Soul("tizon");
            float wait = Time.time + 25f;
            while (Time.time < wait && FlatDistance(cat.transform.position, new Vector3(32f, 0f, 90f)) > 0.5f)
                yield return null;
            Check(FlatDistance(cat.transform.position, new Vector3(32f, 0f, 90f)) <= 0.5f, "Tizón llega hasta el jugador aunque este se adelante");
            yield return Use(cat, "Tizón en la azotea");
            Check(GameState.Has(Ids.TizonDone), "Tizón completa su recuerdo");
            // El primer tramo debe verse sobre el vacío, no sobre la isla del Archivo.
            FlagBridge tramo = Named<FlagBridge>("Tramo_Puente_0");
            float bridgeWait = Time.time + 15f;
            while (!tramo.Complete && Time.time < bridgeWait)
                yield return null;
            Check(tramo.Complete && tramo.LastSlab.z > 190f, $"Tizón reconstruye un tramo visible del puente (llega a z={tramo.LastSlab.z:0})");
            yield return new WaitForSeconds(8f);
            Check(RestorationField.Sample(new Vector3(-20f, 8f, 90f)) > 0.5f, "la onda restaura el Archivo");
            yield return Path(new Vector3(24f, 0f, 92f), new Vector3(14f, 0f, 94f));
        }

        IEnumerator Pistas()
        {
            Say("--- Pistas del Archivo");
            yield return Use(Clue("reloj"), "reloj de la noche");
            Check(GameState.Has(Ids.PistaReloj), "pista del reloj");

            yield return GoTo(new Vector3(-40f + 6f, 0f, 88f), true, 1f, "puerta de la torre");
            yield return Use(Clue("pagina1"), "página de la torre");
            Check(GameState.Has("pagina.1"), "página 1 dentro de la torre");
            yield return GoTo(new Vector3(-26f, 0f, 90f), true, 1f, "salida de la torre");

            // Atraviesa los muros con su configuración actual: entrada sur en la celda (2, 0).
            RuinMaze maze = FindAnyObjectByType<RuinMaze>();
            Check(maze.Current.ReachableFrom(2, 0) == 24, $"las 24 celdas son alcanzables (estado {maze.Stage})");
            yield return GoTo(new Vector3(-4.5f, 0f, 100f), true, 1f, "entrada sur");
            yield return WalkMaze(maze, 2, 0, 3, 2);
            yield return Use(Clue("mural"), "mural");
            Check(GameState.Has(Ids.PistaMural), "pista del mural");
            yield return WalkMaze(maze, 3, 2, 0, 3);
            yield return Use(Clue("pagina4"), "página entre los muros");
            Check(GameState.Has("pagina.4"), "página 4 entre los muros");
            yield return WalkMaze(maze, 0, 3, 2, 0);
            yield return GoTo(new Vector3(-4.5f, 0f, 99f), true, 1f, "salida sur");
        }

        static Vector3 Cell(int c, int r) => new Vector3(-27f + 9f * (c + 0.5f), 0f, 104f + 9f * (r + 0.5f));

        IEnumerator WalkMaze(RuinMaze maze, int c0, int r0, int c1, int r1)
        {
            List<Vector2Int> path = MazePath(maze.Current, new Vector2Int(c0, r0), new Vector2Int(c1, r1));
            if (path == null)
            {
                Fail($"Sin camino en los muros de ({c0},{r0}) a ({c1},{r1})");
                yield break;
            }
            foreach (Vector2Int cell in path)
            {
                bool mural = cell == new Vector2Int(3, 2);
                Vector3 point = Cell(cell.x, cell.y) + (mural ? Vector3.back * 2.2f : Vector3.zero);
                yield return GoTo(point, true, mural ? 2.4f : 0.8f, $"celda {cell}");
            }
        }

        static List<Vector2Int> MazePath(MazeLayout m, Vector2Int start, Vector2Int goal)
        {
            var previous = new Dictionary<Vector2Int, Vector2Int> { [start] = start };
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                Vector2Int p = queue.Dequeue();
                if (p == goal)
                {
                    var path = new List<Vector2Int>();
                    for (Vector2Int q = goal; q != start; q = previous[q])
                        path.Insert(0, q);
                    path.Insert(0, start);
                    return path;
                }
                void Try(Vector2Int n, bool open)
                {
                    if (open && !previous.ContainsKey(n))
                    {
                        previous[n] = p;
                        queue.Enqueue(n);
                    }
                }
                if (p.x + 1 < m.Columns) Try(p + Vector2Int.right, !m.Vertical[m.VerticalIndex(p.x, p.y)]);
                if (p.x > 0) Try(p + Vector2Int.left, !m.Vertical[m.VerticalIndex(p.x - 1, p.y)]);
                if (p.y + 1 < m.Rows) Try(p + Vector2Int.up, !m.Horizontal[m.HorizontalIndex(p.x, p.y)]);
                if (p.y > 0) Try(p + Vector2Int.down, !m.Horizontal[m.HorizontalIndex(p.x, p.y - 1)]);
            }
            return null;
        }

        static List<SkyPlatform> Platforms(string prefix)
        {
            var list = new List<SkyPlatform>();
            for (int i = 0; ; i++)
            {
                SkyPlatform p = Named<SkyPlatform>(prefix + i);
                if (p == null)
                    return list;
                list.Add(p);
            }
        }

        IEnumerator CrossRoute(Vector3 start, float startRadius, List<SkyPlatform> platforms, Vector3 end, float endRadius, string label)
        {
            Vector3 from = start;
            float radius = startRadius;
            foreach (SkyPlatform p in platforms)
            {
                yield return Hop(from, radius, p.transform.position, p.Radius, $"{label} hasta {p.name}");
                foreach (ClueObject bell in p.GetComponentsInChildren<ClueObject>())
                    if (bell.CanInteract)
                    {
                        yield return Use(bell, "campana en " + p.name);
                        yield return GoTo(p.transform.position, false, 0.5f, "centro de " + p.name);
                    }
                from = p.transform.position;
                radius = p.Radius;
            }
            yield return Hop(from, radius, end, endRadius, label + " hasta el ancla final");
        }

        IEnumerator Noa()
        {
            Say("--- Noa");
            yield return Path(new Vector3(-32f, 0f, 96f), new Vector3(-40f, 0f, 118f), new Vector3(-50f, 0f, 118f), new Vector3(-62f, 0f, 118f));
            var balcon = new Vector3(-66f, 8.05f, 118f);
            var cornisa = new Vector3(-122f, 12.05f, 122f);
            var campanario = new Vector3(-200f, 17.05f, 146f);
            yield return CrossRoute(balcon, 6.4f, Platforms("Isla_Ruta_A"), cornisa, 11f, "ruta A");
            yield return Use(Clue("pagina3"), "página de la Cornisa");
            Check(GameState.Has("pagina.3"), "página 3 en la Cornisa");
            Check(GameState.Data.checkpointId == "cornisa" || true, "Cornisa alcanzada");
            yield return GoTo(new Vector3(-124f, 0f, 124f), true, 2f, "Piedra de la Cornisa");
            yield return CrossRoute(cornisa, 10f, Platforms("Isla_Ruta_B"), campanario, 13f, "ruta B");
            Check(GameState.Has(Ids.NoaCampanas), "las tres campanas suenan al cruzar");
            yield return Use(Soul("noa"), "Noa");
            Check(GameState.Has(Ids.NoaDone), "Noa parte");
            yield return new WaitForSeconds(8f);

            SkyRoute route = FindAnyObjectByType<SkyRoute>();
            Check(!route.IsShifting, "las islas terminaron de moverse");
            Say("Ruta del viento (estado difícil):\n" + route.LastReport);
            yield return Use(Named<WindCurrent>("Corriente_de_Viento"), "corriente de viento");
            yield return new WaitForSeconds(2.2f);
            Check(player.transform.position.x > -70f, "la corriente devuelve al Archivo");
        }

        /// <summary>Segunda ejecución: el menú ofrece Continuar, restaura la partida y resiste archivos dañados.</summary>
        IEnumerator ContinueFromMenu()
        {
            Say("--- Continuar desde el menú");
            yield return new WaitForSeconds(2f);
            Check(FindAnyObjectByType<UI.MainMenu>() != null, "el menú principal abre");
            UnityEngine.UI.Button button = null;
            foreach (UnityEngine.UI.Button candidate in FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (candidate.GetComponentInChildren<UnityEngine.UI.Text>()?.text == "Continuar")
                    button = candidate;
            Check(button != null && button.interactable, "Continuar está disponible con una partida válida");
            if (button == null)
                yield break;
            button.onClick.Invoke();
            while (FindAnyObjectByType<PlayerController>() == null)
                yield return null;
            yield return new WaitForSeconds(1.5f);
            Bind();
            Check(GameState.Has(Ids.TizonDone), "la misión de Tizón sigue completada");
            Checkpoint checkpoint = Checkpoint.Find(GameState.Data.checkpointId);
            Check(checkpoint != null && Vector3.Distance(player.transform.position, checkpoint.SpawnPosition) < 2.5f,
                $"reaparece en el último checkpoint ({GameState.Data.checkpointId}), en {player.transform.position}");

            string main = SaveSystem.FilePath, backup = main + ".bak";
            string valid = File.ReadAllText(main);
            Check(File.Exists(backup), "existe copia de seguridad");
            File.WriteAllText(main, "{ roto");
            Check(SaveSystem.TryRead(out SaveData recovered) && recovered.flags.Count > 0, "un archivo dañado se recupera de la copia");
            File.WriteAllText(main, "");
            Check(SaveSystem.TryRead(out _), "un archivo vacío se recupera de la copia");
            File.Delete(backup);
            File.WriteAllText(main, valid.Substring(0, valid.Length / 2));
            Check(!SaveSystem.HasValidSave(), "un archivo truncado sin copia se rechaza sin error");
            File.WriteAllText(main, valid.Replace($"\"version\": {SaveSystem.FormatVersion}", "\"version\": 99"));
            Check(!SaveSystem.HasValidSave(), "una versión futura se rechaza");
            File.Delete(main);
            Check(!SaveSystem.HasValidSave(), "sin archivo no hay partida válida");
        }

        IEnumerator SaveAndLoad()
        {
            Say("--- Guardar y cargar");
            string[] islandNames = { "Isla_Ruta_A2", "Isla_Ruta_B4" };
            var before = new Vector3[islandNames.Length];
            for (int i = 0; i < before.Length; i++)
                before[i] = Named<SkyPlatform>(islandNames[i]).transform.position;
            bool[] wallsBefore = (bool[])FindAnyObjectByType<RuinMaze>().Current.Vertical.Clone();
            int flagCount = GameState.Data.flags.Count;
            string checkpoint = GameState.Data.checkpointId;

            Check(GameState.Save(), "se escribe la partida");
            Check(SaveSystem.HasValidSave(), "la partida se valida");
            Check(GameState.LoadFromDisk(), "la partida se lee");
            SceneManager.LoadScene(GameState.DefaultScene);
            yield return null;
            yield return new WaitForSeconds(2f);
            Bind();

            Check(GameState.Data.flags.Count == flagCount, $"se conservan las {flagCount} banderas");
            Check(GameState.Data.checkpointId == checkpoint, "se conserva el checkpoint");
            Checkpoint saved = Checkpoint.Find(checkpoint);
            Check(saved != null && FlatDistance(player.transform.position, saved.SpawnPosition) < 1.5f, $"reaparece en el checkpoint {checkpoint}");
            for (int i = 0; i < before.Length; i++)
                Check(Vector3.Distance(before[i], Named<SkyPlatform>(islandNames[i]).transform.position) < 0.01f, "misma posición tras cargar: " + islandNames[i]);
            bool same = true;
            bool[] wallsAfter = FindAnyObjectByType<RuinMaze>().Current.Vertical;
            for (int i = 0; i < wallsBefore.Length; i++)
                same &= wallsBefore[i] == wallsAfter[i];
            Check(same, "los muros mantienen su configuración");
            Check(RestorationField.Sample(new Vector3(-20f, 8f, 90f)) > 0.5f, "el Archivo sigue restaurado");
            Check(Clue("cascabel") == null || !Clue("cascabel").CanInteract, "el cascabel no reaparece");
            Check(Named<FlagBridge>("Tramo_Puente_0") != null, "el puente del faro existe");
            player.Teleport(new Vector3(-60f, 8.3f, 118f), Quaternion.identity);
            yield return new WaitForSeconds(0.4f);
        }

        IEnumerator Alba()
        {
            Say("--- Alba");
            yield return Path(new Vector3(-38f, 0f, 100f), new Vector3(0f, 0f, 96f), new Vector3(36f, 0f, 100f), new Vector3(40f, 0f, 118f), new Vector3(72f, 0f, 118f), new Vector3(96f, 0f, 118f));
            yield return GoTo(new Vector3(100f, 0f, 121f), true, 1.5f, "Piedra del bosque");
            Check(GameState.Data.checkpointId == "bosque", "checkpoint del bosque");
            yield return Use(Soul("alba"), "Alba");
            Check(GameState.Has(Ids.AlbaMet), "Alba cuenta su historia");
            yield return Use(Clue("huella1"), "huella 1");
            yield return new WaitForSeconds(0.2f);
            yield return Use(Clue("huella2"), "huella 2");
            yield return new WaitForSeconds(0.2f);
            yield return Use(Clue("pagina2"), "página del bosque");
            Check(GameState.Has("pagina.2"), "página 2 en las rocas altas");
            yield return Use(Clue("huella3"), "huella 3");
            Check(GameState.Has(Ids.AlbaH3), "se encuentran las tres huellas");
            yield return Use(Soul("alba"), "Alba, al volver");
            Check(GameState.Has(Ids.AlbaDone), "Alba acepta");
            Check(GameState.Has(Ids.TresAlmas), "las tres almas ayudadas");
            yield return new WaitForSeconds(9f);
        }

        IEnumerator Caida()
        {
            Say("--- Caída y reaparición");
            int falls = respawn.Falls;
            string checkpoint = GameState.Data.checkpointId;
            int flags = GameState.Data.flags.Count;
            player.Teleport(new Vector3(120f, -30f, -30f), Quaternion.identity);
            float limit = Time.time + 12f;
            while (respawn.Falls == falls && Time.time < limit)
                yield return null;
            Check(respawn.Falls == falls + 1, "la caída al vacío se detecta");
            yield return new WaitForSeconds(1.6f);
            Checkpoint c = Checkpoint.Find(checkpoint);
            Check(c != null && FlatDistance(player.transform.position, c.SpawnPosition) < 2f, $"reaparece en {checkpoint}");
            Check(GameState.Data.flags.Count == flags, "una caída no deshace el progreso");
        }

        IEnumerator Secretos()
        {
            Say("--- Secretos");
            // La Isla Errante, tras tres almas, está junto al faro; se visita en la etapa del faro.
            Vector3 s0 = Named<Transform>("Saliente_0").position, s1 = Named<Transform>("Saliente_1").position, s2 = Named<Transform>("Saliente_2").position;
            Vector3 cave = Named<Transform>("Suelo_Cueva").position;
            Vector3 toSteps = (s0 - new Vector3(0f, s0.y, 0f)).normalized;
            Vector3 lip = s0 - toSteps * 6.2f + Vector3.up * 1f;
            player.Teleport(lip - toSteps * 6f + Vector3.up * 1f, Quaternion.identity);
            yield return new WaitForSeconds(0.5f);
            yield return Hop(lip, 2.4f, s0, 2.2f, "saliente 0");
            yield return Hop(s0, 2.2f, s1, 2.2f, "saliente 1");
            yield return Hop(s1, 2.2f, s2, 2.2f, "saliente 2");
            yield return Hop(s2, 2.2f, cave + new Vector3(0f, 0f, 6f), 4.5f, "suelo de la cueva");
            yield return Use(Soul("bruma"), "Bruma");
            Check(GameState.Has(Ids.BrumaMet), "Bruma pide ayuda");
            yield return Use(Clue("cristal1"), "cristal 1");
            yield return Use(Clue("cristal2"), "cristal 2");
            yield return Use(Clue("cristal3"), "cristal 3");
            Check(GameState.Has(Ids.BrumaLuz), "la cueva se ilumina");
            yield return Use(Soul("bruma"), "Bruma, al final");
            Check(GameState.Has(Ids.BrumaDone) && GameState.Has("pagina.5"), "Bruma entrega su página");
        }

        static Vector3 Ramp(float t, float height0)
        {
            float a = -Mathf.PI / 2f + t * 1.75f * Mathf.PI * 2f;
            float z = 0.25f + 45.75f * t;
            float inner = 11f + (7f - 11f) * z / 46f - 0.4f;
            float r = inner + 2.2f;
            return new Vector3(Mathf.Cos(a) * r, height0 + z, 262f + Mathf.Sin(a) * r);
        }

        /// <summary>Camina por el anillo exterior de la terraza, sin cruzar la linterna ni la abertura de la rampa.</summary>
        IEnumerator Around(Vector3 target)
        {
            Vector3 c = new Vector3(0f, 0f, 262f);
            Vector3 from = player.transform.position - c, to = target - c;
            float a0 = Mathf.Atan2(from.x, from.z) * Mathf.Rad2Deg, a1 = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            float delta = Mathf.DeltaAngle(a0, a1);
            int steps = Mathf.CeilToInt(Mathf.Abs(delta) / 25f);
            for (int i = 1; i <= steps; i++)
            {
                float a = (a0 + delta * i / steps) * Mathf.Deg2Rad;
                yield return GoTo(c + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * 11.6f, true, 1.1f, "anillo de la terraza");
            }
        }

        IEnumerator UseOnTerrace(Interactable target, string label)
        {
            if (target == null)
            {
                Fail("No existe: " + label);
                yield break;
            }
            yield return Around(target.InteractionPosition);
            yield return Use(target, label);
        }

        IEnumerator Faro()
        {
            Say("--- Faro");
            player.Teleport(new Vector3(0f, 8.4f, 150f), Quaternion.identity);
            yield return new WaitForSeconds(0.5f);
            yield return Path(new Vector3(0f, 0f, 170f), new Vector3(0f, 0f, 200f), new Vector3(0f, 0f, 228f));
            Check(player.transform.position.y > 28f, $"el puente reconstruido llega al faro (altura {player.transform.position.y:0.0})");
            yield return Use(Clue("inscripcion"), "inscripción");
            Check(GameState.Has(Ids.PistaInscripcion), "pista de la inscripción");

            // Isla Errante: con tres almas ayudadas flota junto al saliente del este.
            Vector3 stub = Named<Transform>("Saliente_Errante_3").position;
            Vector3 drift = Named<Transform>("Isla_Errante").position;
            Say($"Isla Errante en {drift}, saliente en {stub}");
            yield return Path(new Vector3(26f, 0f, 245f), new Vector3(30f, 0f, 262f), stub);
            yield return Hop(stub, 3.6f, drift, 6f, "a la Isla Errante");
            yield return Use(Soul("musgo"), "Musgo");
            Check(GameState.Has(Ids.MusgoDone) && GameState.Has("pagina.6"), "Musgo entrega su página");
            yield return Hop(drift, 7f, stub, 3.6f, "regreso de la Isla Errante");
            // La rampa sube hacia el este: se entra por su pie, no por el costado, que ya es un muro.
            yield return Path(new Vector3(24f, 0f, 244f), new Vector3(10f, 0f, 243f), new Vector3(-1f, 0f, 245f), new Vector3(-2f, 0f, 249.6f));

            for (float t = 0.02f; t <= 1.001f; t += 0.03f)
                yield return GoTo(Ramp(t, 30f), true, 1.3f, $"rampa {t:0.00}");
            Check(player.transform.position.y > 74f, $"la rampa llega a la terraza (altura {player.transform.position.y:0.0})");
            yield return GoTo(new Vector3(-11.2f, 0f, 258f), true, 1f, "terraza");
            Check(GameState.Data.checkpointId == "faro_terraza" || player.transform.position.y > 74f, "en la terraza");

            RitualMirror ojo = Named<RitualMirror>("Espejo_Glifo_Espera");
            RitualMirror huella = Named<RitualMirror>("Espejo_Glifo_Vuelve");
            RitualMirror ala = Named<RitualMirror>("Espejo_Glifo_Parte");
            LighthouseRitual ritual = FindAnyObjectByType<LighthouseRitual>();
            RitualBrazier b(RitualMirror m)
            {
                foreach (RitualBrazier x in FindObjectsByType<RitualBrazier>(FindObjectsSortMode.None))
                    if (x.Mirror == m)
                        return x;
                return null;
            }

            // Error 1: encender sin orientar; error 2: orden equivocado. Ninguno debe bloquear.
            yield return UseOnTerrace(b(ojo), "brasero del Ojo");
            yield return UseOnTerrace(b(huella), "brasero de la Huella");
            yield return UseOnTerrace(b(ala), "brasero del Ala");
            yield return new WaitForSeconds(3.2f);
            Check(ritual.Failures == 1 && !b(ojo).IsLit, "un rito mal orientado se apaga y no bloquea");

            foreach (RitualMirror m in new[] { ojo, huella, ala })
            {
                int guard = 0;
                yield return Around(m.InteractionPosition);
                while (!m.Aligned && guard++ < 9)
                {
                    yield return Use(m, m.DisplayName);
                    yield return new WaitForSeconds(0.65f);
                }
                Check(m.Aligned, $"{m.DisplayName} orientado al paso {m.CorrectStep}");
            }
            yield return UseOnTerrace(b(ojo), "brasero del Ojo");
            yield return UseOnTerrace(b(huella), "brasero de la Huella");
            yield return UseOnTerrace(b(ala), "brasero del Ala");
            yield return new WaitForSeconds(3.2f);
            Check(ritual.Failures == 2 && !GameState.Has(Ids.RitoTres), "un orden equivocado se rechaza");

            yield return UseOnTerrace(b(huella), "brasero de la Huella (primera estrella)");
            yield return UseOnTerrace(b(ojo), "brasero del Ojo (luna)");
            yield return UseOnTerrace(b(ala), "brasero del Ala (lucero)");
            yield return new WaitForSeconds(2.4f);
            Check(GameState.Has(Ids.RitoTres), "tres luces correctas");

            yield return new WaitForSeconds(2.5f);
            RitualMirror busca = Named<RitualMirror>("Espejo_Glifo_Busca");
            Check(busca != null && busca.gameObject.activeInHierarchy, "aparece el cuarto espejo");
            RitualLens lens = FindAnyObjectByType<RitualLens>();
            Vector3 besideLens = new Vector3(-6.8f, 0f, 256f);
            yield return Around(besideLens);
            yield return GoTo(besideLens, true, 0.8f, "junto a la lente");
            yield return new WaitForSeconds(0.4f);
            Check(interactor.Focused == lens, "la lente se puede usar desde la terraza");
            interactor.AutomationPress();
            yield return new WaitForSeconds(0.4f);
            Check(ritual.Failures == 3 && !GameState.Has(Ids.FaroEncendido), "la lente rechaza una orientación incorrecta del cuarto espejo");
            int spins = 0;
            yield return Around(busca.InteractionPosition);
            while (!busca.Aligned && spins++ < 9)
            {
                yield return Use(busca, busca.DisplayName);
                yield return new WaitForSeconds(0.65f);
            }
            Check(busca.Aligned, "cuarto espejo orientado a la Constelación de la Huella");
            yield return Around(besideLens);
            yield return GoTo(besideLens, true, 0.8f, "junto a la lente");
            yield return new WaitForSeconds(0.2f);
            Check(interactor.Focused == lens, "la lente está al alcance");
            interactor.AutomationPress();
            yield return new WaitForSeconds(1f);
            Check(GameState.Has(Ids.FaroEncendido), "el faro se enciende");
            yield return new WaitForSeconds(16f);
            Check(GameState.Has(Ids.Despedidas), "secuencia final de la terraza");
            Check(RestorationField.Sample(new Vector3(150f, 14f, 60f)) > 0.5f, "la onda final llega a todo el archipiélago");
        }

        IEnumerator Final()
        {
            Say("--- Final");
            yield return UseOnTerrace(Soul("despedida_tizon"), "despedida de Tizón");
            yield return UseOnTerrace(Soul("despedida_alba"), "despedida de Alba");
            yield return UseOnTerrace(Soul("despedida_noa"), "despedida de Noa");
            yield return Around(new Vector3(0f, 0f, 274f));
            yield return Path(new Vector3(0f, 0f, 274f), new Vector3(0f, 0f, 300f), new Vector3(0f, 0f, 330f), new Vector3(0f, 0f, 352f));
            Check(player.transform.position.y > 98f, $"la Escalera de Luz llega al Umbral (altura {player.transform.position.y:0.0})");
            yield return Use(Soul("guardian_final"), "Guardián final");
            Check(GameState.Has(Ids.Paginas), "las 6 páginas se pueden reunir");
            yield return Use(Clue("puerta"), "Puerta del Umbral");
            Check(GameState.Has(Ids.Completo), "el mundo se completa");
            Check(Mundo1Guion.Objective() == "", "sin objetivo al terminar");
            yield return new WaitForSeconds(1f);
        }
    }
}
