using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using HuellasDeLuz.Bahia;
using HuellasDeLuz.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HuellasDeLuz.EditorTools
{
    /// <summary>
    /// Auditoría física de la Bahía, sin guardar la escena: recorre todos los caminos transitables cada medio metro y
    /// compara la superficie que se ve con la que se pisa (colisión). Anota escalones, pendientes que hacen resbalar,
    /// huecos sin suelo y sitios donde los pies se hunden o flotan, y fotografía los peores.
    /// Uso: -executeMethod HuellasDeLuz.EditorTools.BahiaAuditoria.Batch -out carpeta [-fotos N]
    /// </summary>
    public static class BahiaAuditoria
    {
        const int CapaVisual = 31;
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public struct Hallazgo
        {
            public string tipo, objeto, camino;
            public Vector3 punto;
            public float valor;
            public override string ToString() => string.Format(Inv, "{0,-9} {1,7:0.00}  ({2:0.0}, {3:0.0}, {4:0.0})  {5}  [{6}]", tipo, valor, punto.x, punto.y, punto.z, objeto, camino);
        }

        public static void Batch()
        {
            string salida = "Docs/Revisiones/Bahia/Pulido_Auditoria";
            int fotos = 30;
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-out") salida = args[i + 1];
                if (args[i] == "-fotos") fotos = int.Parse(args[i + 1]);
            }
            int codigo = 0;
            try
            {
                Auditar(salida, fotos);
            }
            catch (Exception e)
            {
                Debug.LogError("BAHIA auditoría: " + e);
                codigo = 2;
            }
            EditorApplication.Exit(codigo);
        }

        /// <summary>Fotos sueltas de la escena: -shot nombre:x,y,z:x,y,z (varias). Sin guardar nada.</summary>
        public static void Fotos()
        {
            string salida = "Docs/Revisiones/Bahia/Pulido_Fotos";
            var tomas = new List<string>();
            float fov = 60f;
            int hora = 1;
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-out") salida = args[i + 1];
                if (args[i] == "-shot") tomas.Add(args[i + 1]);
                if (args[i] == "-fov") fov = float.Parse(args[i + 1], Inv);
                if (args[i] == "-hora") hora = int.Parse(args[i + 1], Inv);
            }
            try
            {
                Directory.CreateDirectory(salida);
                EditorSceneManager.OpenScene(BahiaBuilder.ScenePath, OpenSceneMode.Single);
                MareaDeNubes marea = Object.FindFirstObjectByType<MareaDeNubes>();
                if (marea != null) marea.Fijar(hora);
                Camera cam = Camera.main;
                foreach (string t in tomas)
                {
                    string[] p = t.Split(':');
                    Foto(cam, marea, V(p[1]), V(p[2]), fov, Path.Combine(salida, p[0] + ".png"));
                }
            }
            catch (Exception e)
            {
                Debug.LogError("BAHIA fotos: " + e);
            }
            EditorApplication.Exit(0);
        }

        /// <summary>
        /// Sonda de alturas: -box x0,z0,x1,z1 [-paso 0.5]. Rayos verticales en rejilla; escribe en el log la superficie
        /// más alta que se pisa (no disparadores) en cada punto y qué la forma. Sin guardar nada.
        /// </summary>
        public static void Sonda()
        {
            float x0 = 0, z0 = 0, x1 = 0, z1 = 0, paso = 0.5f;
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-box") { string[] c = args[i + 1].Split(','); x0 = float.Parse(c[0], Inv); z0 = float.Parse(c[1], Inv); x1 = float.Parse(c[2], Inv); z1 = float.Parse(c[3], Inv); }
                if (args[i] == "-paso") paso = float.Parse(args[i + 1], Inv);
            }
            try
            {
                EditorSceneManager.OpenScene(BahiaBuilder.ScenePath, OpenSceneMode.Single);
                Physics.SyncTransforms();
                var sb = new StringBuilder("BAHIA sonda\n");
                for (float z = z1; z >= z0 - 0.001f; z -= paso)
                {
                    sb.Append(string.Format(Inv, "z={0,6:0.0} |", z));
                    for (float x = x0; x <= x1 + 0.001f; x += paso)
                    {
                        if (Physics.Raycast(new Vector3(x, 400f, z), Vector3.down, out RaycastHit h, 800f, ~0, QueryTriggerInteraction.Ignore))
                            sb.Append(string.Format(Inv, " {0,5:0.0}{1}", h.point.y, Sigla(h.collider.name)));
                        else
                            sb.Append("    --  ");
                    }
                    sb.Append('\n');
                }
                sb.Append("x: ");
                for (float x = x0; x <= x1 + 0.001f; x += paso)
                    sb.Append(string.Format(Inv, " {0,6:0.0} ", x));
                sb.Append("\nleyenda: ");
                var vistos = new HashSet<string>();
                for (float z = z0; z <= z1; z += paso)
                    for (float x = x0; x <= x1; x += paso)
                        if (Physics.Raycast(new Vector3(x, 400f, z), Vector3.down, out RaycastHit h, 800f, ~0, QueryTriggerInteraction.Ignore) && vistos.Add(h.collider.name))
                            sb.Append(Sigla(h.collider.name) + "=" + h.collider.name + "  ");
                Debug.Log(sb.ToString());
            }
            catch (Exception e)
            {
                Debug.LogError("BAHIA sonda: " + e);
            }
            EditorApplication.Exit(0);
        }

        static string Sigla(string n) => n.Length > 0 ? n.Substring(0, 1).ToLowerInvariant() + (n.Length > 6 ? n.Substring(n.Length - 1) : "") : "?";

        static Vector3 V(string s)
        {
            string[] c = s.Split(',');
            return new Vector3(float.Parse(c[0], Inv), float.Parse(c[1], Inv), float.Parse(c[2], Inv));
        }

        /// <summary>Los caminos por los que se espera que ande la protagonista.</summary>
        public static IEnumerable<(string nombre, Vector3[] puntos)> Caminos()
        {
            int k = 0;
            foreach (Vector3[] t in BahiaGrafo.Tramos())
                yield return ("tramo" + k++, t);
            yield return ("Paseo_Jardines", BahiaMapa.Paseo_Jardines);
            yield return ("Cabo", BahiaMapa.Cabo);
        }

        static void Auditar(string salida, int maxFotos)
        {
            Directory.CreateDirectory(salida);
            EditorSceneManager.OpenScene(BahiaBuilder.ScenePath, OpenSceneMode.Single);
            MareaDeNubes marea = Object.FindFirstObjectByType<MareaDeNubes>();
            if (marea != null)
                marea.Fijar(1);

            // Copia invisible de todo lo que se ve, en su propia capa: así se puede preguntar «qué se ve aquí» aparte de «qué se pisa».
            var visuales = new List<GameObject>();
            foreach (MeshRenderer mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                MeshFilter mf = mr.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null || !mr.enabled || !mr.gameObject.activeInHierarchy)
                    continue;
                string n = mr.name;
                if (n.StartsWith("Mar") || n.Contains("Cielo") || n.Contains("Niebla") || n.Contains("Bruma") || n.StartsWith("Agua_") || n.Contains("Brillo")
                    || n.Contains("Velas_") || n.Contains("Destello") || n.Contains("Hierba") || n.Contains("Haz") || mr.GetComponentInParent<SoulMotion>() != null)
                    continue;
                var copia = new GameObject("VIS_" + mr.name);
                copia.layer = CapaVisual;
                copia.transform.SetPositionAndRotation(mr.transform.position, mr.transform.rotation);
                copia.transform.localScale = mr.transform.lossyScale;
                copia.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                visuales.Add(copia);
            }
            Physics.SyncTransforms();
            int mascaraFisica = ~(1 << CapaVisual) & ~(1 << 2);

            var hallazgos = new List<Hallazgo>();
            var informe = new StringBuilder();
            int muestras = 0;
            foreach ((string nombre, Vector3[] puntos) in Caminos())
            {
                List<Vector3> denso = Densificar(puntos, 0.5f);
                foreach (float lado in new[] { 0f, -1.1f, 1.1f })
                {
                    float? previo = null;
                    for (int i = 0; i < denso.Count; i++)
                    {
                        Vector3 p = denso[i];
                        Vector3 tan = denso[Mathf.Min(i + 1, denso.Count - 1)] - denso[Mathf.Max(i - 1, 0)];
                        tan.y = 0f;
                        Vector3 der = tan.sqrMagnitude > 0.001f ? Vector3.Cross(Vector3.up, tan.normalized) : Vector3.right;
                        p += der * lado;
                        muestras++;
                        bool fisico = Suelo(p, mascaraFisica, out RaycastHit hf);
                        bool visual = Suelo(p, 1 << CapaVisual, out RaycastHit hv);
                        if (!fisico)
                        {
                            if (lado == 0f)
                                hallazgos.Add(new Hallazgo { tipo = "SIN_SUELO", punto = p, valor = 0f, objeto = visual ? hv.collider.name : "-", camino = nombre });
                            previo = null;
                            continue;
                        }
                        // Algo a la altura del cuerpo que tapa el paso (cápsula de la protagonista sobre el suelo).
                        if (lado == 0f)
                        {
                            Vector3 pie = hf.point + Vector3.up * 0.75f, cabeza = hf.point + Vector3.up * 1.55f;
                            foreach (Collider c in Physics.OverlapCapsule(pie, cabeza, 0.32f, mascaraFisica, QueryTriggerInteraction.Ignore))
                            {
                                if (c == hf.collider || c.GetComponentInParent<CharacterController>() != null) continue;
                                hallazgos.Add(new Hallazgo { tipo = "OBSTACULO", punto = hf.point, valor = 1f, objeto = c.name, camino = nombre });
                                break;
                            }
                        }
                        // Borde sin protección: a un lado del camino hay caída de más de 2 m y nada que pare.
                        else if (!Physics.Raycast(hf.point + der * Mathf.Sign(lado) * 1.0f + Vector3.up * 0.5f, Vector3.down, 2.5f, mascaraFisica, QueryTriggerInteraction.Ignore)
                                 && !Physics.Raycast(hf.point + Vector3.up * 0.8f, der * Mathf.Sign(lado), 1.4f, mascaraFisica, QueryTriggerInteraction.Ignore))
                            hallazgos.Add(new Hallazgo { tipo = "BORDE", punto = p, valor = 1f, objeto = hf.collider.name, camino = nombre });
                        float angulo = Vector3.Angle(hf.normal, Vector3.up);
                        if (angulo > 44f && angulo < 86f)
                            hallazgos.Add(new Hallazgo { tipo = "PENDIENTE", punto = hf.point, valor = angulo, objeto = hf.collider.name, camino = nombre });
                        if (visual)
                        {
                            float d = hv.point.y - hf.point.y;
                            if (d > 0.12f && d < 3f)
                                hallazgos.Add(new Hallazgo { tipo = "HUNDE", punto = hf.point, valor = d, objeto = hv.collider.name.Replace("VIS_", "") + " sobre " + hf.collider.name, camino = nombre });
                            else if (d < -0.2f && d > -3f)
                                hallazgos.Add(new Hallazgo { tipo = "FLOTA", punto = hf.point, valor = -d, objeto = hf.collider.name + " sobre " + hv.collider.name.Replace("VIS_", ""), camino = nombre });
                        }
                        if (previo.HasValue && lado == 0f)
                        {
                            float salto = hf.point.y - previo.Value;
                            if (Mathf.Abs(salto) > 0.38f && Mathf.Abs(salto) < 2.5f)
                                hallazgos.Add(new Hallazgo { tipo = salto > 0 ? "ESCALON+" : "ESCALON-", punto = hf.point, valor = Mathf.Abs(salto), objeto = hf.collider.name, camino = nombre });
                        }
                        previo = hf.point.y;
                    }
                }
            }

            // Agrupa los hallazgos cercanos del mismo tipo: un solo sitio con un problema, no cien muestras.
            var grupos = new List<(Hallazgo h, int n)>();
            foreach (Hallazgo h in hallazgos.OrderByDescending(x => x.valor))
            {
                int g = grupos.FindIndex(x => x.h.tipo == h.tipo && (x.h.punto - h.punto).magnitude < 4f);
                if (g < 0) grupos.Add((h, 1));
                else grupos[g] = (grupos[g].h, grupos[g].n + 1);
            }
            informe.AppendLine($"Muestras: {muestras}. Hallazgos: {hallazgos.Count} en {grupos.Count} sitios.");
            foreach (string tipo in new[] { "SIN_SUELO", "OBSTACULO", "BORDE", "HUNDE", "FLOTA", "ESCALON+", "ESCALON-", "PENDIENTE" })
            {
                var deTipo = grupos.Where(g => g.h.tipo == tipo).ToList();
                informe.AppendLine($"\n== {tipo}: {deTipo.Count} sitios");
                foreach ((Hallazgo h, int n) in deTipo.Take(80))
                    informe.AppendLine($"  x{n,-3} {h}");
            }
            informe.AppendLine();
            informe.Append(AuditarAgua(mascaraFisica | (1 << CapaVisual)));
            File.WriteAllText(Path.Combine(salida, "auditoria_fisica.txt"), informe.ToString());
            Debug.Log("BAHIA auditoría:\n" + informe);

            foreach (GameObject v in visuales)
                Object.DestroyImmediate(v);

            // Fotos de los peores sitios, con una esfera roja donde está el problema.
            Camera cam = Camera.main;
            string dirFotos = Path.Combine(salida, "Sitios");
            Directory.CreateDirectory(dirFotos);
            var marca = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(marca.GetComponent<Collider>());
            marca.transform.localScale = Vector3.one * 0.35f;
            var rojo = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { color = new Color(1f, 0.1f, 0.1f) };
            marca.GetComponent<MeshRenderer>().sharedMaterial = rojo;
            int f = 0;
            foreach ((Hallazgo h, int n) in grupos.Where(g => g.h.tipo != "PENDIENTE" || g.n > 2).OrderByDescending(g => g.n * Mathf.Min(g.h.valor, 2f)).Take(maxFotos))
            {
                marca.transform.position = h.punto + Vector3.up * 0.1f;
                Vector3 desde = Despejado(h.punto, 5.5f, 2.6f);
                Foto(cam, marea, desde, h.punto, 55f, Path.Combine(dirFotos, string.Format(Inv, "{0:00}_{1}_{2:0}_{3:0}_{4:0}.png", f++, h.tipo.Replace("+", "sube").Replace("-", "baja"), h.punto.x, h.punto.y, h.punto.z)));
            }
            Object.DestroyImmediate(marca);

            // Lo que ve quien llega por primera vez: a la altura de los ojos, al principio de cada camino.
            string dirVistas = Path.Combine(salida, "Vistas");
            Directory.CreateDirectory(dirVistas);
            foreach ((string nombre, Vector3[] puntos) in Caminos())
            {
                if (puntos.Length < 2)
                    continue;
                Vector3 a = puntos[0], b = puntos[Mathf.Min(2, puntos.Length - 1)];
                Vector3 dir = b - a;
                dir.y = 0f;
                if (dir.sqrMagnitude < 0.01f)
                    continue;
                Vector3 ojo = a - dir.normalized * 4f + Vector3.up * 2.6f;
                Foto(cam, marea, ojo, b + Vector3.up * 1.2f, 62f, Path.Combine(dirVistas, nombre + ".png"));
            }
            foreach (string linea in File.ReadAllLines(Path.Combine(salida, "auditoria_fisica.txt")).Take(3))
                Debug.Log("BAHIA " + linea);
        }

        /// <summary>
        /// Canales: por cada cinta de agua, si sus bordes se meten en la piedra, si flota sobre el lecho o si queda
        /// enterrada bajo él. Mide sobre la colisión de la escena (los canales tallados la tienen).
        /// </summary>
        static string AuditarAgua(int mascara)
        {
            var r = new StringBuilder("== CANALES (cintas de agua)\n");
            foreach (MeshRenderer mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (!mr.name.StartsWith("Agua_") || mr.name.Contains("Cascada") || mr.name.Contains("Manantial"))
                    continue;
                Mesh m = mr.GetComponent<MeshFilter>().sharedMesh;
                if (m == null || mr.name == "Agua_Estanque" || mr.name == "Agua_Poza_Arbol")
                    continue;
                Vector3[] v = m.vertices;
                int pares = v.Length / 2, borde = 0, flota = 0, enterrada = 0;
                float peorFlota = 0f;
                for (int i = 0; i < pares; i++)
                {
                    Vector3 a = mr.transform.TransformPoint(v[i * 2]), b = mr.transform.TransformPoint(v[i * 2 + 1]);
                    Vector3 c = (a + b) * 0.5f;
                    foreach (Vector3 e in new[] { Vector3.Lerp(c, a, 0.92f), Vector3.Lerp(c, b, 0.92f) })
                        if (Physics.CheckSphere(e + Vector3.up * 0.06f, 0.05f, mascara, QueryTriggerInteraction.Ignore))
                            borde++;
                    if (Physics.Raycast(c + Vector3.up * 0.02f, Vector3.down, out RaycastHit h, 3f, mascara, QueryTriggerInteraction.Ignore))
                    {
                        float hueco = c.y - h.point.y;
                        if (hueco > 0.45f) { flota++; peorFlota = Mathf.Max(peorFlota, hueco); }
                    }
                    if (Physics.Raycast(c + Vector3.up * 1.5f, Vector3.down, out RaycastHit arriba, 1.48f, mascara, QueryTriggerInteraction.Ignore) && arriba.point.y > c.y + 0.03f)
                        enterrada++;
                }
                r.AppendLine(string.Format(Inv, "  {0,-26} tramos {1,3}  bordes en la piedra {2,3}  flota {3,3} (peor {4:0.00} m)  bajo el lecho {5,3}", mr.name, pares, borde, flota, peorFlota, enterrada));
            }
            return r.ToString();
        }

        static List<Vector3> Densificar(Vector3[] pts, float paso)
        {
            var r = new List<Vector3>();
            for (int i = 0; i + 1 < pts.Length; i++)
            {
                int n = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(pts[i], pts[i + 1]) / paso));
                for (int k = 0; k < n; k++)
                    r.Add(Vector3.Lerp(pts[i], pts[i + 1], k / (float)n));
            }
            if (pts.Length > 0)
                r.Add(pts[pts.Length - 1]);
            return r;
        }

        static bool Suelo(Vector3 p, int mascara, out RaycastHit hit)
        {
            hit = default;
            RaycastHit[] hits = Physics.RaycastAll(p + Vector3.up * 4f, Vector3.down, 10f, mascara, QueryTriggerInteraction.Ignore);
            float mejor = float.MaxValue;
            bool ok = false;
            foreach (RaycastHit h in hits)
            {
                if (h.collider.GetComponentInParent<SoulMotion>() != null || h.collider.GetComponentInParent<Player.PlayerController>() != null)
                    continue;
                if (h.distance < mejor)
                {
                    mejor = h.distance;
                    hit = h;
                    ok = true;
                }
            }
            return ok;
        }

        static Vector3 Despejado(Vector3 p, float distancia, float alto)
        {
            Vector3 mira = p + Vector3.up * 0.3f;
            for (int k = 0; k < 16; k++)
            {
                float giro = k * 22.5f;
                Vector3 desde = p + Quaternion.Euler(0f, giro, 0f) * Vector3.forward * distancia + Vector3.up * alto;
                if (!Physics.Linecast(desde, mira, ~(1 << CapaVisual)) && !Physics.CheckSphere(desde, 0.3f))
                    return desde;
            }
            return p + Vector3.up * (alto + 6f) + Vector3.back * 2f;
        }

        static void Foto(Camera cam, MareaDeNubes marea, Vector3 desde, Vector3 hacia, float fov, string ruta)
        {
            cam.transform.position = desde;
            cam.transform.rotation = Quaternion.LookRotation(hacia - desde, Vector3.up);
            cam.fieldOfView = fov;
            if (marea != null)
                marea.transform.position = new Vector3(desde.x, 0f, desde.z);
            CaptureTools.Render(cam, ruta, 960, 540);
        }
    }
}
