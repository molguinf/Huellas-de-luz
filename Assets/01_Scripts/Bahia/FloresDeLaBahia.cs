using System.Collections.Generic;
using HuellasDeLuz.Interaction;
using HuellasDeLuz.Quests;
using HuellasDeLuz.Save;
using HuellasDeLuz.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace HuellasDeLuz.Bahia
{
    /// <summary>
    /// Flores diminutas de tonos apagados a los lados de los caminos de la Bahía. Cuando vuelve el agua a los Jardines
    /// crecen un poco y ganan algo de color, en una ola que sale del árbol de Rocío y recorre la bahía.
    /// Se siembran al cargar la escena (sobre el terreno natural, nunca encima del camino, de un objeto con el que se
    /// interactúa ni dentro de una roca) y se juntan en pocas mallas para no pesar en gráficos integrados.
    /// </summary>
    public class FloresDeLaBahia : MonoBehaviour
    {
        static readonly int Vida = Shader.PropertyToID("_FloresVida");

        // Apagados (antes del agua) y algo más vivos (después). Fríos al principio, un poco más cálidos al final.
        static readonly (Color apagado, Color vivo)[] Tonos =
        {
            (new Color(0.50f, 0.47f, 0.60f), new Color(0.66f, 0.54f, 0.84f)), // lavanda
            (new Color(0.60f, 0.49f, 0.54f), new Color(0.86f, 0.56f, 0.64f)), // rosa ceniza
            (new Color(0.47f, 0.54f, 0.64f), new Color(0.52f, 0.68f, 0.92f)), // azul pizarra
            (new Color(0.64f, 0.59f, 0.46f), new Color(0.92f, 0.78f, 0.46f)), // ocre pálido
            (new Color(0.66f, 0.66f, 0.70f), new Color(0.92f, 0.92f, 0.96f)), // blanco gastado
        };
        static readonly Color TalloApagado = new Color(0.30f, 0.38f, 0.34f), TalloVivo = new Color(0.33f, 0.52f, 0.36f);

        const float Trozo = 40f;
        const int MaxMatas = 2200;

        float vida, objetivo;

        class Malla
        {
            public readonly List<Vector3> v = new List<Vector3>();
            public readonly List<Vector3> n = new List<Vector3>();
            public readonly List<Color> c = new List<Color>();
            public readonly List<Vector4> raiz = new List<Vector4>();
            public readonly List<Vector4> vivo = new List<Vector4>();
            public readonly List<int> t = new List<int>();
        }

        public int Matas { get; private set; }

        void Start()
        {
            vida = objetivo = GameState.Has(BahiaIds.AguaLlega) ? 1f : 0f;
            Shader.SetGlobalFloat(Vida, vida);
            GameState.FlagSet += AlMarcar;
            Sembrar();
        }

        void OnDestroy()
        {
            GameState.FlagSet -= AlMarcar;
            Shader.SetGlobalFloat(Vida, 0f);
        }

        void AlMarcar(string bandera)
        {
            if (bandera == BahiaIds.AguaLlega)
                objetivo = 1f;
        }

        void Update()
        {
            if (Mathf.Approximately(vida, objetivo))
                return;
            // La ola tarda unos 12 s en cruzar la bahía desde el árbol.
            vida = Mathf.MoveTowards(vida, objetivo, Time.deltaTime / 12f);
            Shader.SetGlobalFloat(Vida, vida);
        }

        // ------------------------------------------------------------------ Siembra

        void Sembrar()
        {
            Shader shader = Shader.Find("Huellas/Flor");
            if (shader == null)
                shader = Resources.Load<Shader>("Huellas/Shaders/HuellasFlor");
            if (shader == null)
            {
                Debug.LogWarning("BAHIA flores: no se encontró el shader Huellas/Flor.");
                return;
            }
            var material = new Material(shader) { name = "M_Flores_Bahia", enableInstancing = false };

            // Segmentos de los caminos: las flores van a los lados, nunca encima.
            var segmentos = new List<(Vector3 a, Vector3 b)>();
            foreach (Vector3[] t in BahiaGrafo.Tramos())
                for (int i = 0; i + 1 < t.Length; i++)
                    segmentos.Add((t[i], t[i + 1]));
            var interactuables = new List<Vector3>();
            foreach (Interactable it in FindObjectsByType<Interactable>(FindObjectsSortMode.None))
                interactuables.Add(it.transform.position);

            float marea = MareaDeNubes.Instancia != null ? MareaDeNubes.Instancia.Nivel : -999f;
            var rng = new System.Random(1717);
            var trozos = new Dictionary<Vector2Int, Malla>();
            Vector3 arbol = BahiaMapa.Arbol_Rocio;

            void Probar(Vector3 p)
            {
                if (Matas >= MaxMatas)
                    return;
                if (!Physics.Raycast(p + Vector3.up * 4f, Vector3.down, out RaycastHit hit, 9f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                    return;
                if (hit.normal.y < 0.86f || hit.point.y < marea + 1.5f || hit.point.y < -30f)
                    return;
                string nombre = hit.collider.name;
                // Solo terreno natural y los bancales de los Jardines: no sobre losas, muros ni tejados.
                if (!(nombre.StartsWith("Loseta") || nombre.Contains("Colision") || nombre.Contains("Cerca") || nombre.StartsWith("Zona_Jardines")))
                    return;
                Vector3 q = hit.point;
                foreach (var (a, b) in segmentos)
                    if (DistanciaPlana(q, a, b) < 2.6f && Mathf.Abs(q.y - Mathf.Lerp(a.y, b.y, 0.5f)) < 12f)
                        return;
                foreach (Vector3 it in interactuables)
                    if ((it - q).sqrMagnitude < 4f)
                        return;
                // Nada encima: ni dentro de una roca ni bajo un banco.
                if (Physics.CheckSphere(q + Vector3.up * 0.45f, 0.3f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                    return;
                var clave = new Vector2Int(Mathf.FloorToInt(q.x / Trozo), Mathf.FloorToInt(q.z / Trozo));
                if (!trozos.TryGetValue(clave, out Malla m))
                    trozos[clave] = m = new Malla();
                float retraso = Mathf.Clamp01(Vector3.Distance(q, arbol) / 650f);
                Mata(m, q, hit.normal, retraso, rng);
                Matas++;
            }

            foreach (var (a, b) in segmentos)
            {
                Vector3 d = b - a;
                d.y = 0f;
                float largo = d.magnitude;
                if (largo < 0.5f)
                    continue;
                Vector3 dir = d / largo, lado = Vector3.Cross(Vector3.up, dir);
                for (float s = 0f; s < largo; s += 3.2f)
                {
                    if (rng.NextDouble() > 0.6)
                        continue;
                    float k = s / largo;
                    float signo = rng.NextDouble() < 0.5 ? -1f : 1f;
                    float fuera = 2.9f + (float)rng.NextDouble() * 3.4f;
                    Probar(Vector3.Lerp(a, b, k) + lado * signo * fuera + dir * ((float)rng.NextDouble() - 0.5f) * 2f);
                }
            }
            // Alrededor del árbol de Rocío y de los Jardines, un poco más: ahí vuelve primero el agua.
            for (int i = 0; i < 260; i++)
            {
                float ang = (float)rng.NextDouble() * Mathf.PI * 2f, r = 4f + (float)rng.NextDouble() * 34f;
                Probar(arbol + new Vector3(Mathf.Cos(ang) * r, 2f, Mathf.Sin(ang) * r));
            }

            foreach (var kv in trozos)
                Cerrar(kv.Key, kv.Value, material);
            Debug.Log($"BAHIA flores: {Matas} matas en {trozos.Count} trozos.");
        }

        static float DistanciaPlana(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector2 pp = new Vector2(p.x, p.z), aa = new Vector2(a.x, a.z), bb = new Vector2(b.x, b.z);
            Vector2 ab = bb - aa;
            float t = Mathf.Clamp01(Vector2.Dot(pp - aa, ab) / Mathf.Max(ab.sqrMagnitude, 1e-4f));
            return Vector2.Distance(pp, aa + ab * t);
        }

        /// <summary>Una mata: de tres a seis flores de un mismo tono, con tallos de alturas distintas.</summary>
        static void Mata(Malla m, Vector3 centro, Vector3 normal, float retraso, System.Random rng)
        {
            var (apagado, vivo) = Tonos[rng.Next(Tonos.Length)];
            int n = 3 + rng.Next(4);
            for (int i = 0; i < n; i++)
            {
                float ang = (float)rng.NextDouble() * Mathf.PI * 2f, r = (float)rng.NextDouble() * 0.32f;
                Vector3 raiz = centro + new Vector3(Mathf.Cos(ang) * r, -0.02f, Mathf.Sin(ang) * r);
                float alto = 0.12f + (float)rng.NextDouble() * 0.16f;
                float azar = (float)rng.NextDouble();
                Vector3 inclina = new Vector3(((float)rng.NextDouble() - 0.5f) * 0.08f, 0f, ((float)rng.NextDouble() - 0.5f) * 0.08f);
                Vector3 cabeza = raiz + Vector3.up * alto + inclina;
                var r4 = new Vector4(raiz.x, raiz.y, raiz.z, retraso);
                float tono = 0.9f + (float)rng.NextDouble() * 0.2f;
                Color a = apagado * tono, v = vivo * tono;
                a.a = v.a = 1f;

                // Tallo: una cinta fina.
                Vector3 ancho = new Vector3(-Mathf.Sin(ang), 0f, Mathf.Cos(ang)) * 0.007f;
                int b0 = m.v.Count;
                Vertice(m, raiz - ancho, normal, TalloApagado, TalloVivo, r4, azar);
                Vertice(m, raiz + ancho, normal, TalloApagado, TalloVivo, r4, azar);
                Vertice(m, cabeza + ancho, normal, TalloApagado, TalloVivo, r4, azar);
                Vertice(m, cabeza - ancho, normal, TalloApagado, TalloVivo, r4, azar);
                m.t.AddRange(new[] { b0, b0 + 1, b0 + 2, b0, b0 + 2, b0 + 3 });

                // Corola de cinco pétalos, abierta hacia arriba.
                float radio = 0.035f + (float)rng.NextDouble() * 0.035f;
                int c0 = m.v.Count;
                Vertice(m, cabeza + Vector3.up * 0.008f, Vector3.up, a * 1.15f, v * 1.15f, r4, azar);
                float giro = (float)rng.NextDouble() * Mathf.PI;
                for (int k = 0; k < 5; k++)
                {
                    float g0 = giro + k * Mathf.PI * 2f / 5f - 0.42f, g1 = giro + k * Mathf.PI * 2f / 5f + 0.42f;
                    Vector3 p0 = cabeza + new Vector3(Mathf.Cos(g0), 0.45f, Mathf.Sin(g0)) * radio;
                    Vector3 p1 = cabeza + new Vector3(Mathf.Cos(g1), 0.45f, Mathf.Sin(g1)) * radio;
                    int i0 = m.v.Count;
                    Vertice(m, p0, Vector3.up, a, v, r4, azar);
                    Vertice(m, p1, Vector3.up, a, v, r4, azar);
                    m.t.AddRange(new[] { c0, i0, i0 + 1 });
                }
            }
        }

        static void Vertice(Malla m, Vector3 p, Vector3 n, Color apagado, Color vivo, Vector4 raiz, float azar)
        {
            m.v.Add(p);
            m.n.Add(n);
            m.c.Add(apagado);
            m.raiz.Add(raiz);
            m.vivo.Add(new Vector4(vivo.r, vivo.g, vivo.b, azar));
        }

        void Cerrar(Vector2Int clave, Malla m, Material material)
        {
            if (m.v.Count == 0)
                return;
            var mesh = new Mesh { name = $"Flores_{clave.x}_{clave.y}", indexFormat = m.v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(m.v);
            mesh.SetNormals(m.n);
            mesh.SetColors(m.c);
            mesh.SetUVs(0, m.raiz);
            mesh.SetUVs(1, m.vivo);
            mesh.SetTriangles(m.t, 0);
            mesh.RecalculateBounds();
            // El viento y el crecimiento mueven los vértices un poco: margen en los límites.
            Bounds b = mesh.bounds;
            b.Expand(1f);
            mesh.bounds = b;
            var go = new GameObject(mesh.name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }
    }
}
