using System.IO;
using System.Text;
using HuellasDeLuz.Player;
using HuellasDeLuz.Rescoldo;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HuellasDeLuz.EditorTools
{
    /// <summary>
    /// Comprobación física de lo transitable tras el rediseño artístico (sin Play Mode, sin guardar nada en la escena):
    /// en cada camino del mapa busca suelo con colisión a la altura prevista, mide su pendiente y prueba con una cápsula
    /// del tamaño de la protagonista si algo corta el paso. También revisa los puntos clave de las diez zonas.
    /// Uso: -executeMethod HuellasDeLuz.EditorTools.RescoldoArteComprobacion.Comprobar
    /// </summary>
    public static class RescoldoArteComprobacion
    {
        const string Ruta = "Docs/Revisiones/Rescoldo/Arte_2026-11-25/comprobacion_transitable.txt";

        [MenuItem("Huellas de Luz/Mundo 2/Comprobar lo transitable (rediseño)")]
        public static void Comprobar()
        {
            EditorSceneManager.OpenScene(RescoldoBuilder.ScenePath, OpenSceneMode.Single);
            Physics.SyncTransforms();
            Transform pj = Object.FindAnyObjectByType<PlayerController>().transform;
            var informe = new StringBuilder();
            int fallos = 0;
            var caminos = new (string, Vector3[], float)[]
            {
                ("Senda de Amparo", RescoldoMapa.Senda_Amparo, 3.0f),
                ("Borde de la Herida", RescoldoMapa.Borde_Herida, 3.5f),
                ("Puente de Escoria", RescoldoMapa.Puente_Escoria, 0.6f),
                ("Puente de la Veta", RescoldoMapa.Puente_Veta, 0.6f),
                ("Cornisa del Viento", RescoldoMapa.Cornisa_Viento, 0.7f),
                ("Senda de la Brecha", RescoldoMapa.Senda_Brecha, 0.7f),
            };
            foreach ((string nombre, Vector3[] pts, float tolerancia) in caminos)
            {
                int muestras = 0, sinSuelo = 0, empinado = 0, cortado = 0;
                var detalle = new StringBuilder();
                Vector3? previo = null;
                for (int i = 0; i < pts.Length - 1; i++)
                {
                    float largo = Vector3.Distance(pts[i], pts[i + 1]);
                    for (float d = 0f; d < largo; d += 1.5f)
                    {
                        Vector3 p = Vector3.Lerp(pts[i], pts[i + 1], d / largo);
                        // La Senda de la Brecha se corta a propósito entre 244° y 248°: allí van los tres saltos.
                        float ang = Mathf.Repeat(Mathf.Atan2(p.z, p.x) * Mathf.Rad2Deg, 360f);
                        if (nombre == "Senda de la Brecha" && ang > 243.5f && ang < 248.5f) { previo = null; continue; }
                        muestras++;
                        if (!SueloEn(p, tolerancia, pj, out RaycastHit h))
                        {
                            sinSuelo++;
                            if (sinSuelo <= 3) detalle.AppendLine($"    sin suelo cerca de {p}");
                            previo = null;
                            continue;
                        }
                        if (Vector3.Angle(h.normal, Vector3.up) > 50f) empinado++;
                        Vector3 pie = h.point + Vector3.up * 0.45f;
                        if (previo.HasValue)
                        {
                            Vector3 dir = pie - previo.Value;
                            if (Physics.CapsuleCast(previo.Value, previo.Value + Vector3.up * 0.9f, 0.3f, dir.normalized, out RaycastHit golpe,
                                    dir.magnitude, ~0, QueryTriggerInteraction.Ignore) && !golpe.collider.transform.IsChildOf(pj)
                                && Vector3.Angle(golpe.normal, Vector3.up) > 55f)
                            {
                                cortado++;
                                if (cortado <= 3) detalle.AppendLine($"    algo corta el paso en {golpe.point}: {golpe.collider.name}");
                            }
                        }
                        previo = pie;
                    }
                }
                bool ok = sinSuelo == 0 && empinado == 0 && cortado == 0;
                if (!ok) fallos++;
                informe.AppendLine($"{(ok ? "ok   " : "FALLO")} {nombre}: {muestras} muestras, sin suelo {sinSuelo}, más de 50° {empinado}, paso cortado {cortado}");
                informe.Append(detalle);
            }
            var puntos = new (string, Vector3)[]
            {
                ("Ojo", RescoldoMapa.Ojo), ("Junto a Amparo", RescoldoMapa.Amparo + new Vector3(2f, 0f, 2f)), ("Celdas, pie", RescoldoMapa.Celdas_Pie),
                ("Celdas, nivel 60 (puente)", RescoldoMapa.Celdas_Nivel_60), ("Celda de Lía", RescoldoMapa.Celda_Lia),
                ("Celdas, nivel 80 sur", RescoldoMapa.Celdas_Nivel_80_Sur), ("Fragua, punto de control", RescoldoMapa.CP_Fragua),
                ("Fragua, llegada oeste", RescoldoMapa.Fragua_Oeste + new Vector3(4f, 0f, 0f)), ("Fragua, llegada este", RescoldoMapa.Fragua_Este + new Vector3(-4f, 0f, 0f)),
                ("Fragua, salida norte", RescoldoMapa.Fragua_Norte + new Vector3(0f, 0f, -3f)), ("Bastián, dentro del salón", RescoldoMapa.Bastian),
                ("Cantera, entrada", RescoldoMapa.Obsidiana_Entrada), ("Vera", RescoldoMapa.Vera), ("Cantera alta", RescoldoMapa.Obsidiana_Alta),
                ("Jardín de Vidrio", RescoldoMapa.Jardin_Vidrio), ("Fuelles", RescoldoMapa.Fuelles), ("Damián", RescoldoMapa.Damian),
                ("Pie de la Escala", RescoldoMapa.Pie_Escala), ("Rellano", RescoldoMapa.Rellano), ("Puerta del Alba (Borde)", RescoldoMapa.Puerta_Alba),
                ("Brecha", RescoldoMapa.Brecha),
            };
            foreach ((string nombre, Vector3 p) in puntos)
            {
                // En el terreno (cota 0 a 6) el suelo real sigue al talud; en las obras, tolerancia estricta.
                bool terreno = p.y < 7f || nombre.StartsWith("Junto");
                bool hay = SueloEn(p, terreno ? 3.5f : 0.9f, pj, out RaycastHit h);
                bool libre = hay && Libre(h.point, pj);
                if (!hay) informe.AppendLine("    " + Golpes(p, pj));
                if (!(hay && libre)) fallos++;
                informe.AppendLine($"{(hay && libre ? "ok   " : "FALLO")} {nombre}: suelo {(hay ? h.point.y.ToString("0.00") : "no")}" +
                                   $"{(hay && !libre ? ", ocupado" : "")} (previsto {p.y:0.0})");
            }
            informe.AppendLine(fallos == 0 ? "RESULTADO: todo transitable" : $"RESULTADO: {fallos} problemas");
            Directory.CreateDirectory(Path.GetDirectoryName(Ruta));
            File.WriteAllText(Ruta, informe.ToString());
            Debug.Log("RESCOLDO comprobación\n" + informe);
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        static bool Libre(Vector3 suelo, Transform pj)
        {
            foreach (Collider c in Physics.OverlapCapsule(suelo + Vector3.up * 0.5f, suelo + Vector3.up * 1.45f, 0.3f, ~0, QueryTriggerInteraction.Ignore))
                if (!c.transform.IsChildOf(pj)) return false;
            return true;
        }

        static string Golpes(Vector3 p, Transform pj)
        {
            var s = new StringBuilder("golpes:");
            foreach (RaycastHit h in Physics.RaycastAll(p + Vector3.up * 20f, Vector3.down, 60f, ~0, QueryTriggerInteraction.Ignore))
                if (!h.collider.transform.IsChildOf(pj)) s.Append($" {h.collider.name}@{h.point.y:0.0}(n.y {h.normal.y:0.00})");
            return s.ToString();
        }

        static bool SueloEn(Vector3 p, float tolerancia, Transform pj, out RaycastHit mejor)
        {
            mejor = default;
            float d = float.MaxValue;
            foreach (RaycastHit h in Physics.RaycastAll(p + Vector3.up * 6f, Vector3.down, 12f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.collider.transform.IsChildOf(pj) || h.normal.y < 0.3f) continue;
                float e = Mathf.Abs(h.point.y - p.y);
                if (e < d) { d = e; mejor = h; }
            }
            return d <= tolerancia;
        }
    }
}
