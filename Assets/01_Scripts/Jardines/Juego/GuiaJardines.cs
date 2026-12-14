using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HuellasDeLuz.Jardines
{
    /// <summary>
    /// Q en Los Jardines: la misma estela de luz que en Las Ruinas, hacia el destino del objetivo actual, y una pista que
    /// se vuelve más clara si se insiste (tres niveles). La estela sigue los senderos del mundo y nunca atraviesa un paso
    /// cerrado (el muro de raíces, los nenúfares antes de que vuelva el agua): cada compuerta depende del progreso.
    /// </summary>
    public class GuiaJardines : MonoBehaviour
    {
        struct Arista { public int a, b; public Func<bool> abierta; }
        public struct Compuerta { public Vector3 centro; public float radio; public Func<bool> abierta; }

        const float LargoEstela = 36f;

        /// <summary>
        /// Recorridos: los senderos de MundoJardines (la misma geografía con la que se construyó la escena), troceados
        /// cada 4 m y a la cota del suelo tallado; los tramos sin tallar (puente, arco, nenúfares) van en línea recta.
        /// </summary>
        static List<Vector3[]> Recorridos()
        {
            var lista = new List<Vector3[]>();
            foreach (Sendero s in MundoJardines.Senderos)
            {
                var r = new List<Vector3> { s.P[0] };
                for (int i = 0; i + 1 < s.P.Length; i++)
                {
                    Vector3 a = s.P[i], b = s.P[i + 1];
                    bool recto = !s.Tallar || s.Puentes.Contains(i);
                    int n = recto ? 1 : Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a, b) / 4f));
                    for (int k = 1; k <= n; k++)
                    {
                        Vector3 q = Vector3.Lerp(a, b, k / (float)n);
                        if (!recto && k < n) q.y = MundoJardines.Altura(q.x, q.z);
                        r.Add(q);
                    }
                }
                lista.Add(r.ToArray());
            }
            return lista;
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        readonly List<Vector3> nodos = new List<Vector3>();
        readonly List<Arista> aristas = new List<Arista>();
        readonly List<Compuerta> compuertas = new List<Compuerta>();
        readonly List<Vector3> ultimaRuta = new List<Vector3>();
        SesionJardines sesion;
        ParticleSystem estrellas;
        Material material;
        Texture2D textura;
        Coroutine estela;
        float listo;
        string claveAyuda;
        int nivelAyuda;

        public IReadOnlyList<Vector3> UltimaRuta => ultimaRuta;
        public int Solicitudes { get; private set; }
        public int NivelAyuda => nivelAyuda;

        public void Conectar(SesionJardines s, IEnumerable<Compuerta> puertas)
        {
            sesion = s;
            compuertas.AddRange(puertas);
            Construir();
            CrearEstrellas();
        }

        void Construir()
        {
            var rangos = new List<(int ini, int fin)>();
            foreach (Vector3[] r in Recorridos())
            {
                int ini = nodos.Count;
                for (int i = 0; i < r.Length; i++)
                {
                    nodos.Add(r[i]);
                    if (i > 0) Unir(nodos.Count - 2, nodos.Count - 1);
                }
                rangos.Add((ini, nodos.Count));
            }
            // Empalmes entre recorridos distintos: puntos a menos de 1 m y a la misma cota (los senderos nacen de un punto
            // de otro sendero).
            for (int i = 0; i < nodos.Count; i++)
                for (int j = i + 1; j < nodos.Count; j++)
                {
                    if (MismoRecorrido(rangos, i, j)) continue;
                    Vector3 d = nodos[j] - nodos[i];
                    if (Mathf.Abs(d.y) < 1.5f && new Vector2(d.x, d.z).magnitude < 1f) Unir(i, j);
                }
        }

        /// <summary>Todas las aristas del grafo (pruebas: comprobar que ninguna atraviesa geometría).</summary>
        public IEnumerable<(Vector3 a, Vector3 b)> Aristas()
        {
            foreach (Arista r in aristas) yield return (nodos[r.a], nodos[r.b]);
        }

        static bool MismoRecorrido(List<(int ini, int fin)> rangos, int i, int j)
        {
            foreach (var r in rangos) if (i >= r.ini && i < r.fin) return j >= r.ini && j < r.fin;
            return false;
        }

        void Unir(int a, int b)
        {
            Func<bool> condicion = null;
            foreach (Compuerta c in compuertas)
                if (Cruza(nodos[a], nodos[b], c))
                {
                    Func<bool> previa = condicion, propia = c.abierta;
                    condicion = previa == null ? propia : () => previa() && propia();
                }
            aristas.Add(new Arista { a = a, b = b, abierta = condicion });
        }

        static bool Cruza(Vector3 a, Vector3 b, Compuerta c)
        {
            if (Mathf.Abs((a.y + b.y) * 0.5f - c.centro.y) > 3f && Mathf.Abs(a.y - c.centro.y) > 3f) return false;
            Vector2 p = new Vector2(c.centro.x, c.centro.z), u = new Vector2(a.x, a.z), w = new Vector2(b.x, b.z);
            Vector2 d = w - u;
            float t = d.sqrMagnitude < 1e-4f ? 0f : Mathf.Clamp01(Vector2.Dot(p - u, d) / d.sqrMagnitude);
            return Vector2.Distance(u + d * t, p) < c.radio;
        }

        /// <summary>Camino por los recorridos desde «desde» hasta «hasta», respetando las compuertas cerradas.</summary>
        public List<Vector3> Camino(Vector3 desde, Vector3 hasta)
        {
            var resultado = new List<Vector3>();
            int inicio = Cercano(desde, true), fin = Cercano(hasta, false);
            if (inicio < 0 || fin < 0) return resultado;
            var coste = new float[nodos.Count];
            var previo = new int[nodos.Count];
            var cerrado = new bool[nodos.Count];
            for (int i = 0; i < coste.Length; i++) { coste[i] = float.PositiveInfinity; previo[i] = -1; }
            coste[inicio] = 0f;
            for (int k = 0; k < nodos.Count; k++)
            {
                int u = -1;
                for (int i = 0; i < nodos.Count; i++)
                    if (!cerrado[i] && (u < 0 || coste[i] < coste[u])) u = i;
                if (u < 0 || float.IsPositiveInfinity(coste[u])) break;
                cerrado[u] = true;
                if (u == fin) break;
                foreach (Arista e in aristas)
                {
                    int v = e.a == u ? e.b : e.b == u ? e.a : -1;
                    if (v < 0 || cerrado[v] || (e.abierta != null && !e.abierta())) continue;
                    float c = coste[u] + Vector3.Distance(nodos[u], nodos[v]);
                    if (c < coste[v]) { coste[v] = c; previo[v] = u; }
                }
            }
            if (float.IsPositiveInfinity(coste[fin])) return resultado;
            for (int n = fin; n >= 0; n = previo[n]) resultado.Insert(0, nodos[n]);
            resultado.Insert(0, desde);
            resultado.Add(hasta);
            return resultado;
        }

        int Cercano(Vector3 p, bool conVista)
        {
            int mejor = -1;
            float mejorD = float.MaxValue;
            for (int i = 0; i < nodos.Count; i++)
            {
                Vector3 d = nodos[i] - p;
                float dist = new Vector2(d.x, d.z).magnitude + Mathf.Abs(d.y) * 3f;
                if (dist >= mejorD) continue;
                if (conVista && dist > 2f && Tapado(p + Vector3.up * 1.2f, nodos[i] + Vector3.up * 1.2f)) continue;
                mejor = i; mejorD = dist;
            }
            if (mejor < 0 && conVista) return Cercano(p, false);
            return mejor;
        }

        bool Tapado(Vector3 a, Vector3 b)
        {
            Transform yo = sesion.Protagonista.transform;
            foreach (RaycastHit hit in Physics.RaycastAll(a, (b - a).normalized, Vector3.Distance(a, b), ~0, QueryTriggerInteraction.Ignore))
                if (!hit.transform.IsChildOf(yo)) return true;
            return false;
        }

        /// <summary>Q: estela hacia el destino del objetivo y una pista; insistir sobre el mismo objetivo sube el nivel de la pista.</summary>
        public bool Solicitar()
        {
            if (!sesion.Lista || sesion.Hud.Modal || sesion.EnCinematica || sesion.Regreso.Recuperando) return false;
            if (Time.time < listo) { sesion.Hud.Avisar("Espera un instante a que vuelva la luz."); return false; }
            listo = Time.time + 4f;
            Solicitudes++;
            AcertijoJardines a = sesion.AcertijoActual;
            string clave = a != null ? a.ClaveAyuda : "fin";
            if (clave != claveAyuda) { claveAyuda = clave; nivelAyuda = 0; }
            string[] pistas = a?.Pistas();
            if (pistas != null && pistas.Length > 0)
            {
                sesion.Hud.Avisar(pistas[Mathf.Min(nivelAyuda, pistas.Length - 1)]);
                nivelAyuda = Mathf.Min(nivelAyuda + 1, pistas.Length - 1);
            }
            sesion.RecordarObjetivo();
            Vector3? destino = a?.Destino();
            Detener();
            ultimaRuta.Clear();
            if (destino == null) return true;
            ultimaRuta.AddRange(Camino(sesion.Protagonista.transform.position, destino.Value));
            if (ultimaRuta.Count < 2) return true;
            SonidosJardines.Tocar("eco", 0.35f);
            estrellas.Play();
            estela = StartCoroutine(Recorrer());
            return true;
        }

        void Update()
        {
            if (sesion != null && (sesion.Hud.Modal || sesion.EnCinematica)) Detener();
        }

        void Detener()
        {
            if (estela == null) return;
            StopCoroutine(estela); estela = null; estrellas.Clear();
        }

        IEnumerator Recorrer()
        {
            Vector3 p = ultimaRuta[0];
            float recorrido = 0f;
            for (int i = 1; i < ultimaRuta.Count && recorrido < LargoEstela;)
            {
                Vector3 siguiente = Vector3.MoveTowards(p, ultimaRuta[i], Time.deltaTime * 9f);
                recorrido += Vector3.Distance(p, siguiente);
                p = siguiente;
                var e = new ParticleSystem.EmitParams { position = p + Vector3.up * 0.4f + UnityEngine.Random.insideUnitSphere * 0.25f, applyShapeToPosition = false };
                estrellas.Emit(e, 2);
                if (Vector3.Distance(p, ultimaRuta[i]) < 0.05f) i++;
                yield return null;
            }
            estela = null;
        }

        void CrearEstrellas()
        {
            var go = new GameObject("Estela_Jardines");
            go.transform.SetParent(transform, false);
            estrellas = go.AddComponent<ParticleSystem>();
            estrellas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = estrellas.main;
            main.loop = false; main.playOnAwake = false;
            main.startSpeed = 0.2f; main.startLifetime = 2.6f; main.startSize = 0.2f;
            main.startColor = new Color(1f, 0.9f, 0.62f);
            main.maxParticles = 800;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emision = estrellas.emission; emision.enabled = false;
            var forma = estrellas.shape; forma.enabled = false;
            var color = estrellas.colorOverLifetime; color.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
            color.color = g;
            textura = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                {
                    Vector2 v = new Vector2((x - 15.5f) / 32, (y - 15.5f) / 32);
                    float borde = 0.28f + 0.14f * Mathf.Cos(Mathf.Atan2(v.y, v.x) * 5);
                    textura.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01((borde - v.magnitude) * 70)));
                }
            textura.Apply();
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) return;
            material = new Material(shader);
            material.SetTexture("_BaseMap", textura);
            material.SetFloat("_Surface", 1); material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); material.SetFloat("_DstBlend", (float)BlendMode.One);
            material.SetFloat("_ZWrite", 0); material.renderQueue = 3000;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = material;
        }

        void OnDestroy() { if (material != null) Destroy(material); if (textura != null) Destroy(textura); }
    }
}
