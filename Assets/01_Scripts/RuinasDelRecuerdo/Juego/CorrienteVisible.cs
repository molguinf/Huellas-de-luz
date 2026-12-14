using System.Collections.Generic;
using UnityEngine;

namespace HuellasDeLuz.Ruinas
{
    /// <summary>
    /// Lectura del acueducto (A3): una fila de gotas de luz por encima de cada tramo de agua, visible por encima de los
    /// pretiles. El agua de los canales queda abajo, tras la piedra; las gotas dicen desde la pasarela qué está unido y qué no:
    ///  · tramo seco: gotas muy tenues (se adivina el trazado, y el hueco de un canal roto se ve como un hueco);
    ///  · el agua avanza: las gotas se encienden en orden, de aguas arriba a aguas abajo, con un pulso que corre;
    ///  · el agua se pierde (desagüe o tramo roto): las gotas se vuelven ámbar y laten.
    /// Usa el material y la malla de los halos que la escena ya trae (Huellas/Ruinas/Halo); no añade recursos.
    /// </summary>
    public class CorrienteVisible : MonoBehaviour
    {
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int EncendidoId = Shader.PropertyToID("_Encendido");
        static readonly Color Seco = new Color(0.42f, 0.55f, 0.66f), Vivo = new Color(0.62f, 0.95f, 1.0f),
            Perdida = new Color(1.0f, 0.66f, 0.38f), Oro = new Color(1.0f, 0.86f, 0.55f);

        sealed class Segmento
        {
            public string Id;
            public System.Func<float> Nivel;
            public bool Perdida;
            public readonly List<Vector3> Puntos = new List<Vector3>();
            public readonly List<Renderer> Gotas = new List<Renderer>();
            public float Inicio;   // posición de la primera gota a lo largo de toda la red (para el pulso de oro)
        }

        readonly List<Segmento> tramos = new List<Segmento>();
        readonly Dictionary<string, Segmento> porId = new Dictionary<string, Segmento>();
        MaterialPropertyBlock bloque;
        Material material;
        Mesh malla;
        float pulsoOro = -1f, pulsoInicio;

        public bool Lista => material != null && malla != null;
        public int Gotas { get { int n = 0; foreach (Segmento t in tramos) n += t.Gotas.Count; return n; } }

        /// <summary>Busca en la escena un halo de las Ruinas para copiar su malla y su material.</summary>
        public bool Preparar(Transform escena)
        {
            bloque = new MaterialPropertyBlock();
            foreach (MeshRenderer r in escena.GetComponentsInChildren<MeshRenderer>(true))
            {
                Material m = r.sharedMaterial;
                if (m == null || m.shader == null || m.shader.name != "Huellas/Ruinas/Halo") continue;
                MeshFilter f = r.GetComponent<MeshFilter>();
                if (f == null || f.sharedMesh == null) continue;
                material = m;
                malla = f.sharedMesh;
                return true;
            }
            Debug.LogWarning("Ruinas A3: no se encontró ningún halo en la escena; las gotas de luz del acueducto no se mostrarán.");
            return false;
        }

        /// <summary>
        /// Añade un tramo a partir de un objeto de agua de la escena. <paramref name="desde"/> es el punto por donde le llega
        /// el agua (el final del tramo anterior); la fila de gotas sigue la malla desde ahí.
        /// </summary>
        public Vector3 Tramo(string id, GameObject agua, Vector3? desde, System.Func<float> nivel, bool perdida = false, float altura = 1.25f)
        {
            if (!Lista || agua == null) return desde ?? Vector3.zero;
            var t = new Segmento { Id = id, Nivel = nivel, Perdida = perdida };
            var puntos = new List<Vector3>();
            float techo = float.MinValue;
            foreach (MeshFilter f in agua.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh m = f.sharedMesh;
                if (m == null) continue;
                if (m.isReadable)
                {
                    Vector3[] v = m.vertices;
                    int paso = Mathf.Max(1, v.Length / 400);
                    for (int i = 0; i < v.Length; i += paso) puntos.Add(f.transform.TransformPoint(v[i]));
                }
                else
                {
                    Bounds b = f.GetComponent<Renderer>().bounds;
                    puntos.Add(b.min); puntos.Add(b.max);
                    puntos.Add(new Vector3(b.min.x, b.max.y, b.max.z)); puntos.Add(new Vector3(b.max.x, b.max.y, b.min.z));
                }
            }
            if (puntos.Count == 0) return desde ?? agua.transform.position;
            foreach (Vector3 p in puntos) techo = Mathf.Max(techo, p.y);

            // Extremo de entrada: el más cercano a «desde» (o, sin anterior, el más alto: el agua nace arriba).
            Vector3 entrada = puntos[0];
            float mejor = float.MaxValue;
            foreach (Vector3 p in puntos)
            {
                float d = desde.HasValue ? (p - desde.Value).sqrMagnitude : -p.y;
                if (d < mejor) { mejor = d; entrada = p; }
            }
            // Línea central: los vértices agrupados por distancia a la entrada, cada 2,6 m.
            const float Cubo = 2.6f;
            var suma = new SortedDictionary<int, Vector3>();
            var cuenta = new Dictionary<int, int>();
            foreach (Vector3 p in puntos)
            {
                Vector2 dh = new Vector2(p.x - entrada.x, p.z - entrada.z);
                int k = Mathf.FloorToInt(dh.magnitude / Cubo);
                suma[k] = (suma.TryGetValue(k, out Vector3 s) ? s : Vector3.zero) + p;
                cuenta[k] = (cuenta.TryGetValue(k, out int c) ? c : 0) + 1;
            }
            foreach (var kv in suma)
            {
                Vector3 c = kv.Value / cuenta[kv.Key];
                t.Puntos.Add(new Vector3(c.x, Mathf.Max(c.y, techo - 0.6f) + altura, c.z));
            }
            if (t.Puntos.Count == 1) t.Puntos.Add(t.Puntos[0]);

            var grupo = new GameObject("Gotas_" + id).transform;
            grupo.SetParent(transform, false);
            for (int i = 0; i < t.Puntos.Count; i++)
            {
                var go = new GameObject("Gota_" + i);
                go.transform.SetParent(grupo, false);
                go.transform.position = t.Puntos[i];
                go.transform.localScale = Vector3.one * 0.55f;
                go.AddComponent<MeshFilter>().sharedMesh = malla;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = material;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                t.Gotas.Add(r);
            }
            tramos.Add(t);
            porId[id] = t;
            // Salida: el punto más alejado de la entrada.
            Vector3 salida = entrada;
            mejor = -1f;
            foreach (Vector3 p in puntos)
            {
                float d = new Vector2(p.x - entrada.x, p.z - entrada.z).sqrMagnitude;
                if (d > mejor) { mejor = d; salida = p; }
            }
            return salida;
        }

        /// <summary>Las posiciones de las gotas de un tramo (para que la cámara siga el agua).</summary>
        public IReadOnlyList<Vector3> Puntos(string id) => porId.TryGetValue(id, out Segmento t) ? t.Puntos : null;

        /// <summary>Recorrido de varios tramos seguidos, aguas abajo, a la altura del agua (sin la elevación de las gotas).</summary>
        public List<Vector3> Recorrido(float bajar, params string[] ids)
        {
            var r = new List<Vector3>();
            foreach (string id in ids)
                if (porId.TryGetValue(id, out Segmento t))
                    foreach (Vector3 p in t.Puntos) r.Add(p - Vector3.up * bajar);
            return r;
        }

        /// <summary>Un pulso de oro que recorre toda la red de aguas arriba a aguas abajo en <paramref name="segundos"/>.</summary>
        public void PulsoDeOro(float segundos)
        {
            float total = 0f;
            foreach (Segmento t in tramos) { if (t.Perdida) continue; t.Inicio = total; total += t.Gotas.Count; }
            pulsoOro = Mathf.Max(1f, total);
            pulsoInicio = Time.time - 0.0001f;
            duracionPulso = segundos;
        }

        float duracionPulso = 1f;

        void LateUpdate()
        {
            if (!Lista) return;
            float tiempo = Time.time;
            float frente = pulsoOro > 0f ? (tiempo - pulsoInicio) / duracionPulso * (pulsoOro + 6f) : -100f;
            if (pulsoOro > 0f && frente > pulsoOro + 12f) pulsoOro = -1f;
            foreach (Segmento t in tramos)
            {
                float nivel = Mathf.Clamp01(t.Nivel());
                int n = t.Gotas.Count;
                for (int i = 0; i < n; i++)
                {
                    float u = n <= 1 ? 1f : i / (float)(n - 1);
                    // Encendida cuando el agua ha pasado por debajo; un poco antes, a medio encender.
                    float llega = Mathf.Clamp01((nivel - u * 0.92f) / 0.08f);
                    Color c;
                    float e;
                    if (llega <= 0.001f)
                    {
                        c = Seco;
                        e = t.Perdida ? 0f : 0.16f + 0.04f * Mathf.Sin(tiempo * 0.8f + i * 0.7f);
                    }
                    else if (t.Perdida)
                    {
                        c = Perdida;
                        e = llega * (0.55f + 0.35f * Mathf.Sin(tiempo * 4.2f - i * 0.9f));
                    }
                    else
                    {
                        c = Color.Lerp(Seco, Vivo, llega);
                        // El pulso que corre aguas abajo dice hacia dónde va el agua.
                        float pulso = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(tiempo * 2.4f - i * 0.55f)), 6f);
                        e = Mathf.Lerp(0.16f, 0.75f, llega) + 0.45f * pulso * llega;
                    }
                    if (!t.Perdida && pulsoOro > 0f)
                    {
                        float d = Mathf.Abs(frente - (t.Inicio + i));
                        float oro = Mathf.Clamp01(1f - d / 4f);
                        c = Color.Lerp(c, Oro, oro);
                        e = Mathf.Max(e, oro * 1.6f);
                    }
                    Renderer r = t.Gotas[i];
                    bool ver = e > 0.01f;
                    if (r.enabled != ver) r.enabled = ver;
                    if (!ver) continue;
                    r.GetPropertyBlock(bloque);
                    bloque.SetColor(ColorId, c);
                    bloque.SetFloat(EncendidoId, e);
                    r.SetPropertyBlock(bloque);
                }
            }
        }
    }
}
