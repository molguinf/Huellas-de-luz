using System;
using System.Collections.Generic;
using UnityEngine;

namespace HuellasDeLuz.EditorTools.Ruinas
{
    /// <summary>Entrada del inventario técnico para Codex (se genera con las posiciones reales de la escena).</summary>
    public class Entrada
    {
        public string Zona, Categoria, Id, Nota;
        public Transform T;
    }

    /// <summary>
    /// Ayudas comunes para construir las nueve zonas: tríos de variantes, puertas, anclas, vegetación y registro.
    /// </summary>
    public static partial class Mundo3
    {
        public const string CarpetaPrefabs = "Assets/02_Prefabs/RuinasDelRecuerdo";
        public static readonly List<Entrada> Inventario = new List<Entrada>();
        public static readonly List<(string zona, string desde, string hacia, string requisito, string nota)> Conexiones =
            new List<(string, string, string, string, string)>();
        /// <summary>Puntos de la ruta principal (en el estado restaurado), para la prueba de recorrido.</summary>
        public static readonly List<(string tramo, Vector3[] puntos)> Recorridos = new List<(string, Vector3[])>();

        public static void Registrar(Obra o, string categoria, string id, Transform t, string nota = "")
        {
            Inventario.Add(new Entrada { Zona = o.Id, Categoria = categoria, Id = id, T = t, Nota = nota });
        }

        // ------------------------------------------------------------------ variantes de eco

        /// <summary>
        /// Construye las tres variantes de un elemento con el mismo pivote:
        ///  - <id>_Presente (en Presente, activo): la ruina, con colisión solo en lo que existe;
        ///  - <id>_Eco (en EcoTemporal, inactivo): la forma recordada en material espectral, con su colisión de hijo;
        ///  - <id>_Restaurado (en Restaurado, inactivo): la misma forma en piedra con vetas, colisión estable.
        /// <paramref name="ruina"/> dibuja el presente; <paramref name="forma"/> la forma completa (se usa dos veces).
        /// </summary>
        public static (GameObject presente, GameObject eco, GameObject restaurado) Variantes(Obra o, string id, Vector3 pivote, Quaternion giro,
            Action<Pieza> ruina, Action<Pieza> forma, string nota, bool prefab = true)
        {
            GameObject goP = null;
            if (ruina != null)
            {
                var p = new Pieza(id + "_Presente", pivote, giro) { GrupoColision = null, Estatico = false };
                ruina(p);
                if (!p.Vacia)
                    goP = o.Cerrar(p, "Presente", false);
            }
            var baseGeo = new Pieza(id + "_Forma", pivote, giro);
            forma(baseGeo);

            var eco = new Pieza(id + "_Eco", pivote, giro) { Estatico = false, Activa = false, Sombras = false };
            foreach (var kv in baseGeo.Mallas)
            {
                Mat destino = kv.Key == Mat.Agua || kv.Key == Mat.Cascada ? kv.Key : Mat.Eco;
                if (kv.Key == Mat.Alma || kv.Key == Mat.EcoFigura)
                    destino = Mat.EcoFigura;
                eco[destino].Anadir(kv.Value);
            }
            eco.Colision.Anadir(baseGeo.Colision);
            GameObject goE = o.Cerrar(eco, "EcoTemporal", false);

            var res = new Pieza(id + "_Restaurado", pivote, giro) { Estatico = false, Activa = false };
            foreach (var kv in baseGeo.Mallas)
            {
                Mat destino = kv.Key == Mat.Piedra || kv.Key == Mat.Roca ? Mat.Restaurado : kv.Key;
                res[destino].Anadir(kv.Value);
            }
            res.Colision.Anadir(baseGeo.Colision);
            GameObject goR = o.Cerrar(res, "Restaurado", false);

            AnadirParticulasEco(goE);
            if (goP != null) Registrar(o, "Variante presente", id + "_Presente", goP.transform, nota);
            Registrar(o, "Variante eco", id + "_Eco", goE.transform, nota);
            Registrar(o, "Variante restaurada", id + "_Restaurado", goR.transform, nota);
            if (prefab)
            {
                if (goP != null) Obra.HacerPrefab(goP, CarpetaPrefabs + "/Variantes");
                Obra.HacerPrefab(goE, CarpetaPrefabs + "/Variantes");
                Obra.HacerPrefab(goR, CarpetaPrefabs + "/Variantes");
            }
            return (goP, goE, goR);
        }

        public static Material MatParticula;

        /// <summary>Partículas del eco: motas cian que suben desde la pieza. Detenidas: Codex las reproduce al materializar.</summary>
        public static void AnadirParticulasEco(GameObject eco)
        {
            var mf = eco.GetComponent<MeshFilter>();
            var go = new GameObject("Particulas_Eco");
            go.transform.SetParent(eco.transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.duration = 4f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.8f, 3.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.25f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.16f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.64f, 0.88f, 0.93f, 0.9f), new Color(0.9f, 0.9f, 0.86f, 0.8f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 600;
            main.gravityModifier = -0.02f;
            var em = ps.emission;
            em.rateOverTime = 70f;
            var sh = ps.shape;
            if (mf != null && mf.sharedMesh != null)
            {
                sh.shapeType = ParticleSystemShapeType.Mesh;
                sh.meshShapeType = ParticleSystemMeshShapeType.Triangle;
                sh.mesh = mf.sharedMesh;
            }
            else
                sh.shapeType = ParticleSystemShapeType.Sphere;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = MatParticula;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        // ------------------------------------------------------------------ puertas

        /// <summary>
        /// Portal en arco con dos hojas cerradas (Interactivos). El marco está en el centro del umbral; Z del marco mira
        /// hacia donde se sale. Cada hoja es independiente, con su pivote en la bisagra y su colisión:
        /// para abrir, Codex gira la hoja izquierda +100° y la derecha -100° en Y local (se abren hacia +Z).
        /// </summary>
        public static void Puerta(Obra o, Pieza muro, string id, Marco m, float ancho, float alto, float W, float H, float grosor,
            string simbolo, string requisito, TipoArco tipo = TipoArco.Lobulado, bool hojas = true)
        {
            float hs = alto - ancho * 0.5f;
            Kit.ArcoMuro(muro, new Marco(m.O, m.Rot * Quaternion.Euler(0f, 0f, 0f)), W, H, grosor, ancho, hs, tipo);
            // Pilastras con farol a cada lado.
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 b = m.P(s * (ancho * 0.5f + 1.1f), 0f, -grosor * 0.5f - 0.6f);
                muro.Piedra.Col = Kit.PiedraClara;
                muro.Piedra.Caja(new Marco(b, m.Rot), new Vector3(0f, 0.6f, 0f), new Vector3(1.2f, 1.2f, 1.2f));
                Kit.Farol(muro, m.P(s * (ancho * 0.5f + 1.1f), 4.2f, -grosor * 0.5f - 0.05f), Kit.TipoFarol.Pared, -m.Z);
            }
            if (simbolo != null)
                Kit.Relieve(muro, new Marco(m.P(0f, Kit.Clave(tipo, ancho, hs) + 1.6f, -grosor * 0.5f - 0.12f), m.Rot), simbolo, 0.6f, true);
            if (!hojas)
                return;
            foreach (int s in new[] { -1, 1 })
            {
                string nombre = $"{id}_Hoja{(s < 0 ? "Izq" : "Der")}";
                Vector3 bisagra = m.P(s * ancho * 0.5f, 0f, 0f);
                var hoja = new Pieza(nombre, bisagra, m.Rot) { Estatico = false };
                var mh = new Marco(bisagra, m.Rot);
                float w = ancho * 0.5f;
                // Hoja: tablero de madera azulada con herrajes, recortada por el arco.
                // Contorno de la hoja en coordenadas de su bisagra: la mitad del arco que le corresponde.
                List<Vector2> curva = Kit.CurvaArco(tipo, ancho, hs, 24);
                var mitad = new List<Vector2>();
                foreach (Vector2 q in curva)
                    if ((s < 0 && q.x <= 0.001f) || (s > 0 && q.x >= -0.001f))
                        mitad.Add(new Vector2(q.x - s * w, q.y - 0.05f));
                var poli = new List<Vector2> { new Vector2(0f, 0f), new Vector2(-s * w, 0f) };
                if (s < 0)
                {
                    // Izquierda: la mitad va del arranque (bisagra) a la clave; se recorre de la clave al arranque.
                    for (int i = mitad.Count - 1; i >= 0; i--)
                        poli.Add(mitad[i]);
                }
                else
                {
                    // Derecha: la mitad va de la clave al arranque (bisagra); se recorre igual, empezando por la clave.
                    poli = new List<Vector2> { new Vector2(0f, 0f) };
                    for (int i = mitad.Count - 1; i >= 0; i--)
                        poli.Add(mitad[i]);
                    poli.Add(new Vector2(-w, 0f));
                }
                hoja.Liso.Col = Kit.Madera;
                Kit.ExtruirXY(hoja.Liso, mh.Mover(0f, 0.02f, 0f), poli, -0.12f, 0.12f);
                hoja.Liso.Col = Kit.Metal;
                for (int k = 1; k <= 3; k++)
                    hoja.Liso.Caja(mh, new Vector3(-s * w * 0.5f, alto * 0.22f * k, -0.14f), new Vector3(w * 0.92f, 0.16f, 0.06f));
                for (int k = 0; k < 6; k++)
                    hoja.Liso.Caja(mh, new Vector3(-s * w * 0.5f + (k - 2.5f) * w * 0.15f, alto * 0.45f, -0.16f), new Vector3(0.08f, 0.08f, 0.06f));
                hoja.Luz.Col = Kit.Cian;
                hoja.Luz.Emision = 0.35f;
                hoja.Luz.Eco = 1f;
                if (simbolo != null)
                    RuinasSimbolos.Tallar(hoja.Luz, new Marco(mh.P(-s * w * 0.55f, alto * 0.5f, -0.15f), m.Rot), simbolo, 0.32f, 0.05f, 0.03f);
                hoja.Colision.Caja(mh, new Vector3(-s * w * 0.5f, alto * 0.45f, 0f), new Vector3(w, alto * 0.9f, 0.3f));
                GameObject go = o.Cerrar(hoja, "Interactivos", false);
                Registrar(o, "Puerta (hoja)", nombre, go.transform, $"Cerrada. Abrir: rotación Y local {(s < 0 ? "+100" : "-100")}°. Requisito: {requisito}");
            }
            o.Punto("Puntos", id + "_Umbral", m.P(0f, 0f, 0f), m.P(0f, 0f, 5f));
        }

        // ------------------------------------------------------------------ anclas

        /// <summary>Ancla de eco con su símbolo, núcleo e interacción. Grupo Anclas; prefab independiente.</summary>
        public static Transform Ancla(Obra o, string id, Vector3 pos, Vector3 hacia, string simbolo, float escala, string nota)
        {
            var estela = new Pieza(id, pos, Quaternion.LookRotation(new Vector3(hacia.x, 0, hacia.z))) { Estatico = false };
            var sim = new Pieza("Simbolo", pos, estela.Pivote.rotation) { Estatico = false };
            var nuc = new Pieza("Nucleo", pos, estela.Pivote.rotation) { Estatico = false };
            Vector3 punto = Kit.Ancla(estela, sim, nuc, pos, hacia, simbolo, escala);
            GameObject go = o.Cerrar(estela, "Anclas", false);
            GameObject gs = o.Cerrar(sim, "Anclas", false);
            GameObject gn = o.Cerrar(nuc, "Anclas", false);
            gs.transform.SetParent(go.transform, true);
            gn.transform.SetParent(go.transform, true);
            Vector3 cristal = pos + Vector3.up * (2.05f * escala + 0.16f * escala);
            GameObject halo = o.Halo("Halo", cristal, 1.6f * escala, Kit.Cian, "Anclas", go.transform);
            var pi = new GameObject("PuntoInteraccion").transform;
            pi.SetParent(go.transform, false);
            pi.position = punto;
            pi.rotation = Quaternion.LookRotation(pos - punto);
            o.LuzPuntual("Luz_" + id, cristal, Kit.Cian, 6f * escala, 0.8f, "Anclas").transform.SetParent(go.transform, true);
            Registrar(o, "Ancla", id, go.transform, $"Símbolo «{simbolo}». {nota}");
            Registrar(o, "Punto de interacción", id + "/PuntoInteraccion", pi, "Suelo firme frente a la estela.");
            Obra.HacerPrefab(go, CarpetaPrefabs + "/Anclas");
            return go.transform;
        }

        // ------------------------------------------------------------------ faroles: halos y luces

        /// <summary>Crea los halos de todos los faroles registrados por el kit en esta zona y algunas luces puntuales.</summary>
        public static void HalosYLuces(Obra o, int cadaCuantosLuz = 3, float alcance = 9f, float intensidad = 1.2f)
        {
            int i = 0;
            foreach (Kit.FarolInfo f in Kit.Faroles)
            {
                o.Halo($"Halo_{i:000}", f.Cristal, f.Tam, Kit.LuzFarol);
                if (cadaCuantosLuz > 0 && i % cadaCuantosLuz == 0)
                    o.LuzPuntual($"Luz_Farol_{i:000}", f.Cristal, new Color(0.55f, 0.9f, 1f), alcance, intensidad);
                i++;
            }
            Kit.Faroles.Clear();
        }

        // ------------------------------------------------------------------ vegetación

        /// <summary>Siembra hierba azul y flores en un polígono, evitando círculos libres (caminos, puertas).</summary>
        public static void Jardin(Pieza p, IList<Vector2> poli, float y, float densidad, int semilla, float flores = 0.35f,
            IList<Vector3> libres = null, Color? baseC = null, Color? punta = null, float alto = 0.55f)
        {
            var rng = new System.Random(semilla);
            Bounds b = new Bounds(new Vector3(poli[0].x, 0, poli[0].y), Vector3.zero);
            foreach (Vector2 q in poli)
                b.Encapsulate(new Vector3(q.x, 0, q.y));
            float area = Mathf.Abs(Malla.Area(poli));
            int n = Mathf.RoundToInt(area * densidad * DensidadVegetacion);
            for (int i = 0; i < n; i++)
            {
                Vector2 q = new Vector2(Mathf.Lerp(b.min.x, b.max.x, (float)rng.NextDouble()), Mathf.Lerp(b.min.z, b.max.z, (float)rng.NextDouble()));
                if (!Dentro(q, poli))
                    continue;
                bool libre = true;
                if (libres != null)
                    foreach (Vector3 l in libres)
                        if ((q - new Vector2(l.x, l.y)).sqrMagnitude < l.z * l.z)
                            libre = false;
                if (!libre)
                    continue;
                Vector3 c = new Vector3(q.x, y, q.y);
                if (rng.NextDouble() < flores)
                    Kit.Flores(p.Follaje, c, 0.45f, 3 + rng.Next(4), alto * 0.9f, rng);
                else
                    Kit.Hierba(p.Follaje, c, 0.5f, 9 + rng.Next(6), alto, rng, baseC, punta);
            }
        }

        /// <summary>Factor global de densidad de la hierba y las flores (rendimiento en gráficos integrados).</summary>
        public const float DensidadVegetacion = 0.6f;

        public static bool Dentro(Vector2 p, IList<Vector2> poli)
        {
            bool dentro = false;
            for (int i = 0, j = poli.Count - 1; i < poli.Count; j = i++)
            {
                Vector2 a = poli[i], b = poli[j];
                if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y + 1e-6f) + a.x)
                    dentro = !dentro;
            }
            return dentro;
        }

        public static Vector2[] Rect(float x0, float z0, float x1, float z1) =>
            new[] { new Vector2(x0, z0), new Vector2(x1, z0), new Vector2(x1, z1), new Vector2(x0, z1) };

        public static Vector2[] Poli(params float[] xz)
        {
            var l = new Vector2[xz.Length / 2];
            for (int i = 0; i < l.Length; i++)
                l[i] = new Vector2(xz[i * 2], xz[i * 2 + 1]);
            return l;
        }

        public static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// <summary>Pretil a lo largo de los bordes de un polígono a la altura y, excepto en los huecos (centro xz, radio).</summary>
        public static void PretilBorde(Pieza p, IList<Vector2> poli, float y, IList<Vector3> huecos, bool balaustrada = false, bool cerrado = true)
        {
            int n = poli.Count;
            int lim = cerrado ? n : n - 1;
            for (int i = 0; i < lim; i++)
            {
                Vector2 a = poli[i], b = poli[(i + 1) % n];
                float largo = Vector2.Distance(a, b);
                int pasos = Mathf.Max(1, Mathf.CeilToInt(largo / 2f));
                var tramo = new List<Vector3>();
                for (int k = 0; k <= pasos; k++)
                {
                    Vector2 q = Vector2.Lerp(a, b, k / (float)pasos);
                    bool enHueco = false;
                    if (huecos != null)
                        foreach (Vector3 h in huecos)
                            if ((q - new Vector2(h.x, h.y)).sqrMagnitude < h.z * h.z)
                                enHueco = true;
                    if (enHueco)
                    {
                        if (tramo.Count >= 2)
                            Kit.Pretil(p, tramo, balaustrada);
                        tramo.Clear();
                        continue;
                    }
                    // El pretil va 0,35 m hacia dentro del borde para no colgar sobre el acantilado.
                    Vector2 dir = (b - a).normalized;
                    Vector2 dentro = new Vector2(-dir.y, dir.x) * (Malla.Area(poli) > 0 ? 1f : -1f);
                    Vector2 qq = q + dentro * 0.35f;
                    tramo.Add(new Vector3(qq.x, y, qq.y));
                }
                if (tramo.Count >= 2)
                    Kit.Pretil(p, tramo, balaustrada);
            }
        }

        /// <summary>Hueco para PretilBorde: (x, z, radio).</summary>
        public static Vector3 Hueco(float x, float z, float r) => new Vector3(x, z, r);

        /// <summary>Recorrido de cámara para las capturas y la verificación: punto de cámara con su objetivo.</summary>
        public static void Camara(Obra o, string id, Vector3 pos, Vector3 mira, string nota = "")
        {
            Transform t = o.Punto("Camaras", id, pos, mira);
            Registrar(o, "Punto de cámara", id, t, nota);
        }

        public static void Checkpoint(Obra o, string id, Vector3 pos, Vector3 mira, string nota = "")
        {
            Transform t = o.PuntoSuelo("Checkpoints", id, pos, mira);
            Registrar(o, "Checkpoint", id, t, nota);
        }

        public static void PuntoInteres(Obra o, string id, Vector3 pos, Vector3 mira, string nota = "")
        {
            Transform t = o.PuntoSuelo("Puntos", id, pos, mira);
            Registrar(o, "Punto", id, t, nota);
        }
    }
}
