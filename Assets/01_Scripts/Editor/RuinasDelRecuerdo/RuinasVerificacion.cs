using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using HuellasDeLuz.Ruinas;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace HuellasDeLuz.EditorTools.Ruinas
{
    /// <summary>
    /// Verificación de la construcción del Mundo 3 dentro de Unity (sin lógica de juego):
    ///  1. recorrido físico de todas las rutas con una cápsula del tamaño de la protagonista (estado restaurado, puertas abiertas);
    ///  2. capturas reales desde cada punto de cámara en los tres estados (presente, eco, restaurado) y a la altura del jugador;
    ///  3. brillo medio de cada captura (aviso de zonas oscuras);
    ///  4. estadísticas de la escena y tiempo de render por vista.
    /// Resultado: Docs/Mundo3/VERIFICACION.md y Docs/Mundo3/Capturas/.
    /// </summary>
    public static class RuinasVerificacion
    {
        const string Salida = "Docs/Mundo3";
        const string Capturas = Salida + "/Capturas";
        const string RecorridosPath = "Library/Ruinas_Recorridos.txt";

        [MenuItem("Huellas de Luz/Mundo 3/Verificar Las Ruinas (recorrido y capturas)")]
        static void VerificarDesdeMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                Verificar();
        }

        /// <summary>Batch: construye la escena y la verifica en la misma sesión.</summary>
        public static void BatchConstruirYVerificar()
        {
            try
            {
                RuinasBuilder.Build();
                GuardarRecorridos();
                Verificar();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError("RUINAS fallo: " + e);
                EditorApplication.Exit(1);
            }
        }

        public static void BatchVerificar()
        {
            try
            {
                Verificar();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError("RUINAS fallo de verificación: " + e);
                EditorApplication.Exit(1);
            }
        }

        // ---------------------------------------------------------------- recorridos persistidos

        public static void GuardarRecorridos()
        {
            var sb = new StringBuilder();
            foreach (var r in Mundo3.Recorridos)
                sb.AppendLine(r.tramo + "|" + string.Join(";", r.puntos.Select(p => string.Join(",", new[] { p.x, p.y, p.z }.Select(f => f.ToString("R", System.Globalization.CultureInfo.InvariantCulture))))));
            File.WriteAllText(RecorridosPath, sb.ToString());
        }

        static List<(string tramo, Vector3[] puntos)> LeerRecorridos()
        {
            var l = new List<(string, Vector3[])>();
            if (!File.Exists(RecorridosPath))
                return l;
            foreach (string linea in File.ReadAllLines(RecorridosPath))
            {
                if (string.IsNullOrWhiteSpace(linea))
                    continue;
                string[] partes = linea.Split('|');
                Vector3[] pts = partes[1].Split(';').Select(s =>
                {
                    string[] c = s.Split(',');
                    return new Vector3(float.Parse(c[0], System.Globalization.CultureInfo.InvariantCulture),
                        float.Parse(c[1], System.Globalization.CultureInfo.InvariantCulture),
                        float.Parse(c[2], System.Globalization.CultureInfo.InvariantCulture));
                }).ToArray();
                l.Add((partes[0], pts));
            }
            return l;
        }

        // ---------------------------------------------------------------- estados

        enum Estado { Presente, Eco, Restaurado }

        static List<GameObject> todos;

        static IEnumerable<GameObject> EnGrupo(string grupo) =>
            todos.Where(g => g.transform.parent != null && Ancestro(g.transform, grupo) && g.transform.parent.name != "Ruinas_del_Recuerdo");

        static bool Ancestro(Transform t, string nombre)
        {
            for (Transform p = t.parent; p != null; p = p.parent)
                if (p.name == nombre)
                    return true;
            return false;
        }

        static readonly Dictionary<GameObject, bool> inicial = new Dictionary<GameObject, bool>();
        static readonly Dictionary<Transform, Quaternion> giroInicial = new Dictionary<Transform, Quaternion>();

        static void Poner(Estado e)
        {
            foreach (var kv in inicial)
                kv.Key.SetActive(kv.Value);
            foreach (var kv in giroInicial)
                kv.Key.localRotation = kv.Value;
            if (e == Estado.Presente)
                return;
            if (e == Estado.Eco)
            {
                foreach (GameObject g in EnGrupo("EcoTemporal"))
                    g.SetActive(true);
                return;
            }
            // Restaurado: todo lo restaurado encendido, el presente que tiene su par restaurado apagado,
            // agua en su sitio, puertas abiertas y ecos apagados.
            var restaurados = new HashSet<string>();
            foreach (GameObject g in EnGrupo("Restaurado"))
            {
                g.SetActive(true);
                if (g.name.EndsWith("_Restaurado"))
                    restaurados.Add(g.name.Substring(0, g.name.Length - "_Restaurado".Length));
            }
            foreach (GameObject g in EnGrupo("Presente"))
                if (g.name.EndsWith("_Presente") && restaurados.Contains(g.name.Substring(0, g.name.Length - "_Presente".Length)))
                    g.SetActive(false);
            foreach (GameObject g in todos)
            {
                if (g.name.StartsWith("A3_AGUA") || (g.name == "Agua" && g.transform.parent != null && g.transform.parent.name.StartsWith("A3_DEPOSITO")))
                    g.SetActive(true);
                if (g.name.EndsWith("_HojaIzq"))
                    g.transform.localRotation = giroInicial[g.transform] * Quaternion.Euler(0f, 100f, 0f);
                if (g.name.EndsWith("_HojaDer"))
                    g.transform.localRotation = giroInicial[g.transform] * Quaternion.Euler(0f, -100f, 0f);
            }
            Physics.SyncTransforms();
        }

        // ---------------------------------------------------------------- verificación

        public static void Verificar()
        {
            Directory.CreateDirectory(Capturas);
            EditorSceneManager.OpenScene(RuinasBuilder.ScenePath, OpenSceneMode.Single);
            Object.FindAnyObjectByType<AtmosferaRuinas>().Publicar();
            todos = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).Select(t => t.gameObject).ToList();
            inicial.Clear();
            giroInicial.Clear();
            foreach (GameObject g in todos)
            {
                inicial[g] = g.activeSelf;
                if (g.name.EndsWith("_HojaIzq") || g.name.EndsWith("_HojaDer"))
                    giroInicial[g.transform] = g.transform.localRotation;
            }
            foreach (ParticleSystem ps in Object.FindObjectsByType<ParticleSystem>())
                ps.Simulate(12f, true, true);
            // La protagonista no debe tapar las vistas ni chocar con la cápsula de prueba.
            var prota = GameObject.Find("Protagonista");
            if (prota != null)
            {
                prota.SetActive(false);
                inicial[prota] = false;
            }

            var informe = new StringBuilder();
            informe.AppendLine("# Mundo 3 — Verificación en Unity");
            informe.AppendLine();
            informe.AppendLine($"Generado {DateTime.Now:yyyy-MM-dd HH:mm} por `RuinasVerificacion` sobre `{RuinasBuilder.ScenePath}`. GPU: {SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsDeviceType}).");
            informe.AppendLine();
            Estadisticas(informe);

            Poner(Estado.Restaurado);
            Recorrer(informe);

            var cams = todos.Where(g => g.transform.parent != null && g.transform.parent.name == "Camaras").Select(g => g.transform).ToList();
            var tiempos = new List<(string, double)>();
            var oscuras = new List<string>();
            foreach (Estado e in new[] { Estado.Presente, Estado.Eco, Estado.Restaurado })
            {
                Poner(e);
                string dir = $"{Capturas}/{e}";
                Directory.CreateDirectory(dir);
                foreach (Transform c in cams)
                {
                    string zona = c.parent.parent.name.Substring(0, 3);
                    var (ms, lum) = Foto(dir, $"{zona}_{c.name}", c.position, c.position + c.forward, 55f, e == Estado.Presente);
                    if (e == Estado.Presente)
                        tiempos.Add(($"{zona}_{c.name}", ms));
                    if (lum < 0.16f)
                        oscuras.Add($"{e}/{zona}_{c.name} (luminancia {lum:0.00})");
                }
            }
            // Vistas a la altura del jugador (cámara de juego: 6 m detrás, 2,4 m arriba) en el presente.
            Poner(Estado.Presente);
            string dirJ = $"{Capturas}/Jugador";
            Directory.CreateDirectory(dirJ);
            int k = 0;
            foreach (var r in LeerRecorridos())
            {
                for (int i = 0; i + 1 < r.puntos.Length; i += Mathf.Max(1, r.puntos.Length / 2))
                {
                    Vector3 a = r.puntos[i], b = r.puntos[i + 1];
                    Vector3 d = b - a;
                    d.y = 0;
                    if (d.sqrMagnitude < 0.01f)
                        continue;
                    d.Normalize();
                    Vector3 ojo = a - d * 6f + Vector3.up * 3.2f;
                    var (ms, lum) = Foto(dirJ, $"{++k:00}_{Limpio(r.tramo)}", ojo, a + d * 8f + Vector3.up * 1.2f, 52f, true);
                    tiempos.Add(($"jugador {k:00} {r.tramo}", ms));
                    if (lum < 0.16f)
                        oscuras.Add($"Jugador/{k:00} {r.tramo} (luminancia {lum:0.00})");
                }
            }
            Poner(Estado.Presente);

            informe.AppendLine("## Render por vista (1280×720, posproceso incluido)");
            informe.AppendLine();
            if (tiempos.Count > 0)
            {
                informe.AppendLine($"Media {tiempos.Average(t => t.Item2):0.0} ms · máximo {tiempos.Max(t => t.Item2):0.0} ms ({tiempos.OrderByDescending(t => t.Item2).First().Item1}).");
                informe.AppendLine("Tiempo de pared de `Camera.Render` + lectura en este equipo (incluye la sincronización con la GPU); orientativo, no sustituye al perfilador en juego.");
                informe.AppendLine();
                informe.AppendLine("| Vista | ms |");
                informe.AppendLine("|---|---|");
                foreach (var t in tiempos.OrderByDescending(t => t.Item2).Take(12))
                    informe.AppendLine($"| {t.Item1} | {t.Item2:0.0} |");
            }
            informe.AppendLine();
            informe.AppendLine("## Vistas oscuras (luminancia media < 0,16)");
            informe.AppendLine();
            informe.AppendLine(oscuras.Count == 0 ? "Ninguna." : string.Join("\n", oscuras.Select(o => "- " + o)));
            File.WriteAllText($"{Salida}/VERIFICACION.md", informe.ToString(), new UTF8Encoding(false));
            Debug.Log("RUINAS verificación escrita en " + Path.GetFullPath($"{Salida}/VERIFICACION.md"));
        }

        static string Limpio(string s)
        {
            var sb = new StringBuilder();
            foreach (char c in s)
                sb.Append(char.IsLetterOrDigit(c) ? c : '_');
            return sb.ToString();
        }

        // ---------------------------------------------------------------- estadísticas

        static void Estadisticas(StringBuilder sb)
        {
            sb.AppendLine("## Escena");
            sb.AppendLine();
            sb.AppendLine("| Zona | Renderers activos | Triángulos activos | Renderers inactivos (variantes, recuerdos) | Colliders | Luces puntuales | Sistemas de partículas |");
            sb.AppendLine("|---|---|---|---|---|---|---|");
            Transform raiz = GameObject.Find("Ruinas_del_Recuerdo").transform;
            long triTotal = 0;
            int renTotal = 0, lucesTotal = 0;
            foreach (Transform z in raiz)
            {
                var rs = z.GetComponentsInChildren<MeshRenderer>(true);
                int activos = 0, inactivos = 0;
                long tris = 0;
                foreach (MeshRenderer r in rs)
                {
                    if (r.gameObject.activeInHierarchy)
                    {
                        activos++;
                        var mf = r.GetComponent<MeshFilter>();
                        if (mf != null && mf.sharedMesh != null)
                            tris += mf.sharedMesh.triangles.Length / 3;
                    }
                    else
                        inactivos++;
                }
                int cols = z.GetComponentsInChildren<Collider>(true).Length;
                int luces = z.GetComponentsInChildren<Light>(false).Count(l => l.type == LightType.Point && l.gameObject.activeInHierarchy);
                int ps = z.GetComponentsInChildren<ParticleSystem>(true).Length;
                sb.AppendLine($"| {z.name} | {activos} | {tris:N0} | {inactivos} | {cols} | {luces} | {ps} |");
                triTotal += tris;
                renTotal += activos;
                lucesTotal += luces;
            }
            sb.AppendLine($"| **Total** | **{renTotal}** | **{triTotal:N0}** | | | **{lucesTotal}** | |");
            sb.AppendLine();
            var mats = new HashSet<Material>();
            foreach (MeshRenderer r in raiz.GetComponentsInChildren<MeshRenderer>(true))
                foreach (Material m in r.sharedMaterials)
                    mats.Add(m);
            sb.AppendLine($"Materiales distintos: {mats.Count}. Pipeline: {GraphicsSettings.currentRenderPipeline?.name}.");
            sb.AppendLine();
        }

        // ---------------------------------------------------------------- recorrido físico

        static void Recorrer(StringBuilder sb)
        {
            sb.AppendLine("## Recorrido físico (estado restaurado, puertas abiertas)");
            sb.AppendLine();
            sb.AppendLine("Cápsula de 1,8 m × 0,35 m, escalón 0,4 m, pendiente 45°, 4 m/s, gravedad 20 m/s². Se marca **atasco** si avanza menos de 0,3 m en 1,5 s y **caída** si baja más de 2,5 m respecto al tramo.");
            sb.AppendLine();
            var go = new GameObject("PruebaCapsula");
            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.4f;
            cc.slopeLimit = 45f;
            cc.skinWidth = 0.05f;
            int problemas = 0;
            sb.AppendLine("| Tramo | Metros | Resultado |");
            sb.AppendLine("|---|---|---|");
            foreach (var r in LeerRecorridos())
            {
                var fallos = new List<string>();
                float metros = 0f;
                cc.enabled = false;
                go.transform.position = r.puntos[0] + Vector3.up * 0.1f;
                cc.enabled = true;
                Physics.SyncTransforms();
                float vy = 0f;
                for (int i = 1; i < r.puntos.Length; i++)
                {
                    Vector3 objetivo = r.puntos[i];
                    float minY = Mathf.Min(r.puntos[i - 1].y, objetivo.y);
                    float tiempo = 0f, ultimo = float.MaxValue, reloj = 0f;
                    const float dt = 0.02f;
                    while (true)
                    {
                        Vector3 p = go.transform.position;
                        Vector3 h = objetivo - p;
                        h.y = 0f;
                        float dist = h.magnitude;
                        if (dist < 0.35f)
                            break;
                        vy = cc.isGrounded ? -2f : Mathf.Max(vy - 20f * dt, -30f);
                        Vector3 mov = h / dist * Mathf.Min(4f * dt, dist) + Vector3.up * vy * dt;
                        Vector3 antes = p;
                        cc.Move(mov);
                        metros += Vector3.Distance(antes, go.transform.position);
                        tiempo += dt;
                        reloj += dt;
                        if (go.transform.position.y < minY - 2.5f)
                        {
                            fallos.Add($"caída cerca de {F(go.transform.position)} (hacia el punto {i})");
                            Teletransportar(cc, objetivo);
                            break;
                        }
                        if (reloj >= 1.5f)
                        {
                            if (ultimo - dist < 0.3f)
                            {
                                fallos.Add($"atasco en {F(go.transform.position)} (hacia el punto {i} {F(objetivo)})");
                                Teletransportar(cc, objetivo);
                                break;
                            }
                            ultimo = dist;
                            reloj = 0f;
                        }
                        if (tiempo > 240f)
                        {
                            fallos.Add($"tiempo agotado hacia el punto {i}");
                            break;
                        }
                    }
                }
                problemas += fallos.Count;
                sb.AppendLine($"| {r.tramo} | {metros:0} | {(fallos.Count == 0 ? "sin problemas" : string.Join("; ", fallos))} |");
            }
            Object.DestroyImmediate(go);
            sb.AppendLine();
            sb.AppendLine(problemas == 0 ? "**Todas las rutas se recorren sin atascos ni caídas.**" : $"**{problemas} problemas en el recorrido.**");
            sb.AppendLine();
            Debug.Log($"RUINAS recorrido: {problemas} problemas");
        }

        static void Teletransportar(CharacterController cc, Vector3 p)
        {
            cc.enabled = false;
            cc.transform.position = p + Vector3.up * 0.1f;
            cc.enabled = true;
            Physics.SyncTransforms();
        }

        static string F(Vector3 v) => $"({v.x:0.0}, {v.y:0.0}, {v.z:0.0})";

        // ---------------------------------------------------------------- diagnóstico de rendimiento

        /// <summary>Mide las vistas más pesadas quitando un ingrediente cada vez, y lista las mallas con más triángulos.</summary>
        public static void BatchDiagnostico()
        {
            try
            {
                Diagnostico();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError("RUINAS fallo de diagnóstico: " + e);
                EditorApplication.Exit(1);
            }
        }

        public static void Diagnostico()
        {
            EditorSceneManager.OpenScene(RuinasBuilder.ScenePath, OpenSceneMode.Single);
            Object.FindAnyObjectByType<AtmosferaRuinas>().Publicar();
            var prota = GameObject.Find("Protagonista");
            if (prota != null) prota.SetActive(false);
            var sb = new StringBuilder();
            sb.AppendLine("# Diagnóstico de rendimiento");
            sb.AppendLine();
            sb.AppendLine($"GPU {SystemInfo.graphicsDeviceName}. URP: {GraphicsSettings.currentRenderPipeline?.name}.");
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null)
                sb.AppendLine($"Sombras: distancia {urp.shadowDistance} m, cascadas {urp.shadowCascadeCount}, resolución {urp.mainLightShadowmapResolution}. Escala de render {urp.renderScale}. MSAA {urp.msaaSampleCount}.");
            sb.AppendLine();
            // Mallas con más triángulos.
            var lista = new List<(string, int)>();
            foreach (MeshRenderer r in Object.FindObjectsByType<MeshRenderer>())
            {
                var mf = r.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                    lista.Add((Ruta(r.transform) + " [" + string.Join(",", r.sharedMaterials.Select(m => m != null ? m.name.Replace("M_Ruinas_", "") : "-")) + "]", mf.sharedMesh.triangles.Length / 3));
            }
            sb.AppendLine("| Malla activa | Triángulos |");
            sb.AppendLine("|---|---|");
            foreach (var x in lista.OrderByDescending(x => x.Item2).Take(30))
                sb.AppendLine($"| {x.Item1} | {x.Item2:N0} |");
            sb.AppendLine();

            var cams = Object.FindObjectsByType<Transform>().Where(t => t.parent != null && t.parent.name == "Camaras").ToList();
            // Vistas de jugador (6 m detrás, 3,2 m arriba) al empezar el Atrio y el Puente: las más pesadas.
            foreach (var r in LeerRecorridos().Where(r => r.tramo == "Atrio" || r.tramo == "Puente"))
            {
                Vector3 a0 = r.puntos[0], d = r.puntos[1] - a0;
                d.y = 0;
                d.Normalize();
                var t = new GameObject("Jugador_" + r.tramo).transform;
                t.position = a0 - d * 6f + Vector3.up * 3.2f;
                t.rotation = Quaternion.LookRotation(a0 + d * 8f + Vector3.up * 1.2f - t.position);
                cams.Add(t);
            }
            string[] vistas = { "Jugador_Atrio", "Jugador_Puente", "A2_CAM_Relojes", "A3_CAM_Canal01", "A3_CAM_Jardin", "A4_CAM_Galerias" };
            Light sol = GameObject.Find("Luz_Blanca").GetComponent<Light>();
            var puntuales = Object.FindObjectsByType<Light>().Where(l => l.type == LightType.Point).ToList();
            Func<string, List<Renderer>> porMaterial = nombre => Object.FindObjectsByType<Renderer>()
                .Where(r => r.sharedMaterials.Any(m => m != null && m.name.Contains(nombre))).ToList();
            var velos = porMaterial("Niebla").Concat(porMaterial("Rayo")).ToList();
            var halos = porMaterial("Halo");
            var follaje = porMaterial("Follaje");
            var entorno = GameObject.Find("Z00_Entorno");
            var parts = Object.FindObjectsByType<ParticleSystemRenderer>().ToList();
            var pruebas = new (string nombre, Action quitar, Action poner)[]
            {
                ("base", () => { }, () => { }),
                ("sin sombras del sol", () => sol.shadows = LightShadows.None, () => sol.shadows = LightShadows.Soft),
                ("sin luces puntuales", () => puntuales.ForEach(l => l.enabled = false), () => puntuales.ForEach(l => l.enabled = true)),
                ("sin niebla ni haces", () => velos.ForEach(r => r.enabled = false), () => velos.ForEach(r => r.enabled = true)),
                ("sin halos", () => halos.ForEach(r => r.enabled = false), () => halos.ForEach(r => r.enabled = true)),
                ("sin follaje", () => follaje.ForEach(r => r.enabled = false), () => follaje.ForEach(r => r.enabled = true)),
                ("sin entorno lejano", () => entorno.SetActive(false), () => entorno.SetActive(true)),
                ("sin partículas", () => parts.ForEach(r => r.enabled = false), () => parts.ForEach(r => r.enabled = true)),
                ("sin posproceso", () => Posproceso(false), () => Posproceso(true)),
            };
            sb.AppendLine("| Vista | " + string.Join(" | ", pruebas.Select(p => p.nombre)) + " |");
            sb.AppendLine("|---|" + string.Join("", pruebas.Select(p => "---|")));
            string dir = "Temp/RuinasDiag";
            Directory.CreateDirectory(dir);
            foreach (string v in vistas)
            {
                Transform c = cams.FirstOrDefault(t => t.name == v);
                if (c == null) continue;
                var fila = new List<string>();
                foreach (var p in pruebas)
                {
                    p.quitar();
                    double mejor = double.MaxValue;
                    for (int i = 0; i < 2; i++)
                        mejor = Math.Min(mejor, Foto(dir, "d", c.position, c.position + c.forward, 55f, true).ms);
                    p.poner();
                    fila.Add($"{mejor:0}");
                }
                sb.AppendLine($"| {v} | " + string.Join(" | ", fila) + " |");
            }
            // Referencia: la misma medida en las escenas de los mundos 1 y 2 (se abren sin guardar nada).
            sb.AppendLine();
            sb.AppendLine("Referencia con la misma medida (cámara principal de cada escena, tal como se guardó):");
            sb.AppendLine();
            foreach (string escena in new[] { "Assets/00_Scenes/Mundo1_Bahia.unity", "Assets/00_Scenes/Mundo2_Rescoldo.unity" })
            {
                if (!File.Exists(escena)) continue;
                EditorSceneManager.OpenScene(escena, OpenSceneMode.Single);
                camara = null;
                Camera main = Camera.main;
                if (main == null) continue;
                double mejor = double.MaxValue;
                for (int i = 0; i < 2; i++)
                    mejor = Math.Min(mejor, Foto(dir, "ref", main.transform.position, main.transform.position + main.transform.forward, main.fieldOfView, true).ms);
                sb.AppendLine($"- {Path.GetFileNameWithoutExtension(escena)}: {mejor:0} ms");
            }
            File.WriteAllText($"{Salida}/DIAGNOSTICO_RENDIMIENTO.md", sb.ToString(), new UTF8Encoding(false));
            Debug.Log("RUINAS diagnóstico escrito");
        }

        static void Posproceso(bool si)
        {
            if (camara != null)
                camara.GetUniversalAdditionalCameraData().renderPostProcessing = si;
        }

        static string Ruta(Transform t)
        {
            var partes = new List<string>();
            for (Transform c = t; c != null; c = c.parent)
                partes.Add(c.name);
            partes.Reverse();
            return string.Join("/", partes);
        }

        /// <summary>Batch: lista los colliders que toca una cápsula de jugador en los puntos de -sondas "x,y,z;x,y,z" (estado restaurado).</summary>
        public static void BatchSondear()
        {
            try
            {
                string arg = "";
                string[] args = Environment.GetCommandLineArgs();
                for (int i = 0; i < args.Length - 1; i++)
                    if (args[i] == "-sondas") arg = args[i + 1];
                EditorSceneManager.OpenScene(RuinasBuilder.ScenePath, OpenSceneMode.Single);
                todos = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).Select(t => t.gameObject).ToList();
                inicial.Clear();
                giroInicial.Clear();
                foreach (GameObject g in todos)
                {
                    inicial[g] = g.activeSelf;
                    if (g.name.EndsWith("_HojaIzq") || g.name.EndsWith("_HojaDer"))
                        giroInicial[g.transform] = g.transform.localRotation;
                }
                Poner(Estado.Restaurado);
                var sb = new StringBuilder();
                var ci = System.Globalization.CultureInfo.InvariantCulture;
                foreach (string sp in arg.Split(';'))
                {
                    string[] c = sp.Split(',');
                    var p = new Vector3(float.Parse(c[0], ci), float.Parse(c[1], ci), float.Parse(c[2], ci));
                    sb.AppendLine($"Sonda {F(p)}:");
                    foreach (Collider col in Physics.OverlapCapsule(p + Vector3.up * 0.4f, p + Vector3.up * 1.45f, 0.42f))
                        sb.AppendLine($"  toca {Ruta(col.transform)} ({col.GetType().Name}) límites {F(col.bounds.min)}–{F(col.bounds.max)}");
                    if (Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out RaycastHit h, 10f))
                        sb.AppendLine($"  suelo a y {h.point.y:0.00} ({Ruta(h.collider.transform)})");
                    foreach (Vector3 d in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
                        if (Physics.Raycast(p + Vector3.up * 0.6f, d, out RaycastHit hh, 3f))
                            sb.AppendLine($"  hacia {d}: {hh.distance:0.00} m → {Ruta(hh.collider.transform)}");
                }
                File.WriteAllText("Library/RuinasSondas.txt", sb.ToString());
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError("RUINAS fallo de sondeo: " + e);
                EditorApplication.Exit(1);
            }
        }

        // ---------------------------------------------------------------- capturas

        static Camera camara;

        static (double ms, float lum) Foto(string dir, string nombre, Vector3 desde, Vector3 hacia, float fov, bool medir)
        {
            if (camara == null)
            {
                var go = new GameObject("CapturaTemporal") { hideFlags = HideFlags.DontSave };
                camara = go.AddComponent<Camera>();
                camara.clearFlags = CameraClearFlags.Skybox;
                camara.farClipPlane = 4000f;
                camara.nearClipPlane = 0.15f;
                camara.enabled = false;
                UniversalAdditionalCameraData data = camara.GetUniversalAdditionalCameraData();
                data.renderPostProcessing = true;
                data.requiresDepthTexture = true;
                data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            }
            camara.transform.SetPositionAndRotation(desde, Quaternion.LookRotation(hacia - desde, Vector3.up));
            camara.fieldOfView = fov;
            const int w = 1280, h = 720;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            camara.targetTexture = rt;
            camara.Render();
            double ms = 0;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            if (medir)
            {
                // Dos renders de calentamiento y siete medidos (cada uno espera a la GPU con una lectura); mediana.
                camara.Render();
                var medidas = new List<double>();
                for (int i = 0; i < 7; i++)
                {
                    var sw = Stopwatch.StartNew();
                    camara.Render();
                    RenderTexture.active = rt;
                    tex.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);
                    medidas.Add(sw.Elapsed.TotalMilliseconds);
                }
                medidas.Sort();
                ms = medidas[3];
            }
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            camara.targetTexture = null;
            Object.DestroyImmediate(rt);
            Color32[] px = tex.GetPixels32();
            double suma = 0;
            for (int i = 0; i < px.Length; i += 7)
                suma += (0.2126 * px[i].r + 0.7152 * px[i].g + 0.0722 * px[i].b) / 255.0;
            float lum = (float)(suma / (px.Length / 7.0));
            File.WriteAllBytes(Path.Combine(dir, nombre + ".png"), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            return (ms, lum);
        }
    }
}
