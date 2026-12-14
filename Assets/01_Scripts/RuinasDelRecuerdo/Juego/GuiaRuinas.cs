using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HuellasDeLuz.Ruinas
{
    /// <summary>
    /// Q en Las Ruinas: la misma estela de luz que en El Rescoldo, hacia el destino del objetivo actual, y una pista que se
    /// vuelve más clara si se insiste (tres niveles). La estela sigue los recorridos que la verificación física de la escena
    /// ya comprobó (Library/Ruinas_Recorridos.txt) y nunca cruza un hueco o una puerta que todavía no existen: cada paso
    /// por un eco, un tramo o una puerta está condicionado a que se pueda pisar.
    /// </summary>
    public class GuiaRuinas : MonoBehaviour
    {
        struct Arista { public int a, b; public Func<bool> abierta; }
        public struct Compuerta { public Vector3 centro; public float radio; public Func<bool> abierta; }

        const float LargoEstela = 36f;

        // Recorridos verificados (mismas coordenadas que RuinasVerificacion): Atrio → Puente → Barrio → Plaza → puertas.
        static readonly Vector3[][] Recorridos =
        {
            new[] { V(0, 4, -33), V(0, 4, -27), V(0, 0, -17.5f), V(0, 0, 16), V(0, 0, 23), V(0, 0, 28.5f), V(0, 0, 32), V(0, 6, 42.5f), V(0, 6, 46.5f), V(0, 12, 57) },
            new[] { V(0, 12, 58), V(0, 12, 63.5f), V(0, 12, 81), V(0, 12, 99), V(0, 12, 118), V(-8, 12, 126), V(-24, 12, 136.5f) },
            new[] { V(-24, 12, 136.5f), V(-31, 12, 141.5f), V(-41, 18.5f, 154), V(-51, 18.5f, 162), V(-59, 25, 175), V(-67, 25, 183) },
            new[] { V(-67, 25, 183), V(-90, 25, 205), V(-101, 25, 212) },
            new[] { V(-116.5f, 25, 214), V(-133.6f, 25, 210), V(-140.7f, 25, 211) },
            new[] { V(-108, 25, 225), V(-108, 25, 237.6f), V(-109.5f, 25, 244.7f) },
            new[] { V(-114.5f, 25, 208), V(-124.6f, 25, 186), V(-128, 25, 186), V(-131.7f, 25, 188.5f) },
            new[] { V(-101, 25, 222), V(-95, 25, 232), V(-80, 25, 250), V(-66, 25, 257) },
            // Anillo de losas de la placita, alrededor del pozo (centro -108, 216; radio libre 5,5 m).
            new[] { V(-102.5f, 25, 216), V(-104.1f, 25, 219.9f), V(-108, 25, 221.5f), V(-111.9f, 25, 219.9f), V(-113.5f, 25, 216),
                    V(-111.9f, 25, 212.1f), V(-108, 25, 210.5f), V(-104.1f, 25, 212.1f), V(-102.5f, 25, 216) },
            new[] { V(-66, 25, 257), V(-60, 25, 265), V(-56, 33, 284.5f), V(-50, 33, 292), V(-48, 41, 312.5f), V(-48, 41, 318), V(-47.5f, 48, 335.5f), V(-43, 48, 335.5f) },
            new[] { V(-43, 48, 335.5f), V(-18, 48, 326), V(-17.1f, 48, 328.4f), V(0, 48, 320.5f), V(17.1f, 48, 328.4f), V(0, 48, 331.6f) },
            new[] { V(0, 48, 320), V(43, 48, 325) },
            new[] { V(-12, 48, 340), V(-30, 48, 383) },
            new[] { V(-18, 48, 326), V(-12, 48, 340), V(0, 48, 331.6f) },
            new[] { V(46, 48, 325), V(54, 48, 325), V(74, 57.5f, 316), V(82, 57.5f, 312), V(100, 67, 301), V(104.5f, 67, 300) },
            new[] { V(-30, 48, 386.5f), V(-36, 48, 394), V(-52, 56.5f, 408), V(-58, 56.5f, 414), V(-72, 65, 428), V(-78, 65, 431) },
            // A3–A5 (Library/Ruinas_Recorridos.txt): acueducto, jardines, atajo, archivo, palacio, escalinata y puerta.
            new[] { V(105.75f, 67, 300), V(105.75f, 67, 244), V(102.5f, 67, 244), V(105.75f, 67, 214), V(105.75f, 67, 180), V(102.5f, 67, 180), V(105.75f, 67, 166), V(107, 67, 161.5f) },
            new[] { V(105.75f, 67, 300), V(105.75f, 65.26923f, 350), V(105.75f, 63.4f, 404) },
            new[] { V(105.75f, 63.4f, 404.5f), V(104.5f, 63.4f, 421), V(104.5f, 63.4f, 427), V(116, 63.4f, 427) },
            new[] { V(104.5f, 63.4f, 427), V(92, 63.4f, 435.6f), V(92, 72, 452.5f), V(104, 72, 470), V(110, 72, 474.6f), V(110, 81, 492.5f), V(96, 81, 508), V(89.2f, 81, 514.6f) },
            new[] { V(73, 63.4f, 411), V(64, 63.4f, 404), V(48, 55.7f, 394), V(40, 55.7f, 399), V(30, 48, 386.5f) },
            new[] { V(86, 81, 516), V(78, 81, 522), V(68, 90.5f, 543), V(66, 90.5f, 551), V(64, 100, 572), V(58, 100, 578) },
            new[] { V(-110, 65, 437), V(-110, 65, 446), V(-110, 65, 466), V(-124, 65, 470), V(-128.6f, 65, 478), V(-124, 65, 470), V(-124, 65, 446), V(-127, 65, 443.5f),
                    V(-127, 73, 458.6f), V(-127, 73, 478), V(-127, 73, 495.5f), V(-110, 73, 495.5f), V(-93, 73, 495.5f), V(-93, 73, 478), V(-90.4f, 73, 482),
                    V(-93, 73, 478), V(-93, 73, 495.5f), V(-110, 73, 495.5f), V(-110, 73, 504) },
            new[] { V(-110, 73, 507), V(-100, 73, 514), V(-86, 82, 528), V(-80, 82, 534), V(-72, 91, 552), V(-70, 91, 558), V(-64, 100, 576), V(-58, 100, 579) },
            new[] { V(-58, 100, 579), V(-24, 100, 579), V(-8, 100, 592), V(-15, 100, 598), V(0, 100, 604), V(15, 100, 598), V(0, 100, 604), V(0, 100, 622), V(0, 100, 629) },
            new[] { V(0, 100, 629), V(0, 110, 651), V(0, 120, 675), V(0, 130, 698) },
            new[] { V(0, 130, 698), V(0, 130, 726), V(0, 130.57f, 733.5f) },
            // Empalmes que el registro no traía: patio → puerta del Archivo, T1 → atajo, nicho de la casa vacía, ala este del
            // salón y los relieves del muro sur. Se recorren en la prueba de juego.
            new[] { V(-78, 65, 431), V(-84, 65, 431.5f), V(-110, 65, 436), V(-110, 65, 437) },
            new[] { V(-110, 65, 466), V(-104, 65, 468), V(-104, 65, 488), V(-110, 65, 491), V(-110, 65, 492.5f) },
            new[] { V(105.75f, 63.4f, 404.5f), V(90, 63.4f, 408), V(74.5f, 63.4f, 410), V(73, 63.4f, 411) },
            new[] { V(58, 100, 578), V(24, 100, 579), V(8, 100, 592), V(0, 100, 604) },
            new[] { V(-24, 100, 579), V(-8, 100, 572), V(0, 100, 567) },
            // Plaza → puerta del atajo: espejo de la calle verificada hacia la puerta del Archivo (la plaza es simétrica).
            new[] { V(0, 48, 331.6f), V(12, 48, 340) },
            new[] { V(12, 48, 340), V(30, 48, 383) },
        };

        // Empalmes automáticos que la geometría bloquea: no se unen aunque estén a menos de 5 m.
        // (-111,9; 212,1) → (-116,5; 214) atraviesa el banco oeste de la placita de Mara (-114,8; 212,4);
        // el anillo ya llega a la calle de la taza por (-113,5; 216).
        static readonly Vector3[][] SinEmpalme =
        {
            new[] { V(-111.9f, 25, 212.1f), V(-116.5f, 25, 214) },
        };

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        readonly List<Vector3> nodos = new List<Vector3>();
        readonly List<Arista> aristas = new List<Arista>();
        readonly List<Compuerta> compuertas = new List<Compuerta>();
        readonly List<Vector3> ultimaRuta = new List<Vector3>();
        SesionRuinas sesion;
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

        public void Conectar(SesionRuinas s, IEnumerable<Compuerta> puertas)
        {
            sesion = s;
            compuertas.AddRange(puertas);
            Construir();
            CrearEstrellas();
        }

        void Construir()
        {
            var rangos = new List<(int ini, int fin)>();
            foreach (Vector3[] r in Recorridos)
            {
                int ini = nodos.Count;
                for (int i = 0; i < r.Length; i++)
                {
                    nodos.Add(r[i]);
                    if (i > 0) Unir(nodos.Count - 2, nodos.Count - 1);
                }
                rangos.Add((ini, nodos.Count));
            }
            // Empalmes entre recorridos distintos: extremos a menos de 5 m y a la misma cota.
            for (int i = 0; i < nodos.Count; i++)
                for (int j = i + 1; j < nodos.Count; j++)
                {
                    if (MismoRecorrido(rangos, i, j)) continue;
                    Vector3 d = nodos[j] - nodos[i];
                    if (Mathf.Abs(d.y) < 1.5f && new Vector2(d.x, d.z).magnitude < 5f && !Excluido(nodos[i], nodos[j])) Unir(i, j);
                }
        }

        static bool Excluido(Vector3 a, Vector3 b)
        {
            foreach (Vector3[] e in SinEmpalme)
                if ((Vector3.Distance(a, e[0]) < 0.05f && Vector3.Distance(b, e[1]) < 0.05f) ||
                    (Vector3.Distance(a, e[1]) < 0.05f && Vector3.Distance(b, e[0]) < 0.05f)) return true;
            return false;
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
            AcertijoRuinas a = sesion.AcertijoActual;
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
            SonidosRuinas.Tocar("eco", 0.35f);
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
            var go = new GameObject("Estela_Ruinas");
            go.transform.SetParent(transform, false);
            estrellas = go.AddComponent<ParticleSystem>();
            estrellas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = estrellas.main;
            main.loop = false; main.playOnAwake = false;
            main.startSpeed = 0.2f; main.startLifetime = 2.6f; main.startSize = 0.2f;
            main.startColor = new Color(0.72f, 0.92f, 0.98f);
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
