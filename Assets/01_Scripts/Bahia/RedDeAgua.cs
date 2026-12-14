using System;
using System.Collections;
using System.Collections.Generic;
using HuellasDeLuz.Audio;
using HuellasDeLuz.Interaction;
using HuellasDeLuz.Quests;
using HuellasDeLuz.Save;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>
    /// El agua de Alba. Nace en el manantial, llena el estanque y sale por su compuerta; cuatro partidores deciden
    /// por dónde corre después, y el agua sigue los canales tallados en el suelo hasta su destino: la poza del árbol,
    /// el acueducto o los desagües del acantilado.
    /// El instinto falla dos veces a propósito: directo al árbol solo lo moja, y directo al acueducto olvida el árbol.
    /// La solución es el camino largo, por las terrazas que cuidaba Rocío.
    /// </summary>
    public class RedDeAgua : MonoBehaviour
    {
        [Serializable]
        public class Canal
        {
            public string nombre;
            public Renderer agua;
            [Tooltip("Nivel que tiene antes de que corra el agua (el estanque nunca se vacía del todo).")]
            public float minimo;
            [Tooltip("Si es mayor que cero, el agua sube esa altura al llenarse en vez de avanzar a lo largo (estanque y poza).")]
            public float subida;
            [Tooltip("Segundos en llenarse; 0 usa el tiempo común.")]
            public float tiempo;
            [HideInInspector] public float nivel;
            [HideInInspector] public float objetivo;
            [HideInInspector] public Vector3 reposo;
        }

        static readonly int Llenado = Shader.PropertyToID("_Llenado");
        public const string Poza = "Poza_Arbol";

        [SerializeField] Canal[] canales = null;
        [SerializeField] Partidor[] partidores = null;
        [SerializeField] float tiempoCanal = 2.2f;
        [Tooltip("Divide todos los tiempos: el agua corre más deprisa y no se espera sin nada que hacer.")]
        [SerializeField] float rapidez = 2.5f;
        [SerializeField] GameHUD hud = null;

        MaterialPropertyBlock bloque;
        Coroutine corriendo;
        ParticleSystem chispas;
        readonly Dictionary<Renderer, (float u, Vector3 p)[]> trazos = new Dictionary<Renderer, (float, Vector3)[]>();
        bool siguiendo;

        public bool Resuelto => GameState.Has(BahiaIds.AguaLlega);
        public IReadOnlyList<Partidor> Partidores => partidores;
        /// <summary>El recorrido elegido moja el árbol, las terrazas y el acueducto: la poza desborda hacia algo.</summary>
        public bool RutaCompleta { get; private set; }

        public Partidor SiguientePartidor
        {
            get
            {
                // Señala el primer desvío que interrumpe el recorrido completo del agua.
                if (partidores == null || partidores.Length < 4) return null;
                for (int i = 0; i < 4; i++)
                    if (partidores[i] != null && partidores[i].Salida == 0)
                        return partidores[i];
                return null;
            }
        }

        static readonly string[] Solucion =
            { "Estanque", "Estanque_P1", "P1_T1", "P2_T2", "P3_Arbol", Poza, "Arbol_P4", "P4_Acueducto", "Cano_Acueducto", "Acueducto", "Cascada_Acueducto" };

        void Awake()
        {
            bloque = new MaterialPropertyBlock();
            foreach (Canal c in canales)
            {
                if (c.agua != null)
                    c.reposo = c.agua.transform.localPosition;
                c.objetivo = c.nivel = c.minimo;
            }
        }

        void Start()
        {
            if (Resuelto)
            {
                foreach (Partidor p in partidores)
                    p.FijarSolucion();
                foreach (Canal c in canales)
                    c.objetivo = c.nivel = Array.IndexOf(Solucion, c.nombre) >= 0 ? 1f : c.minimo;
                RutaCompleta = true;
            }
            foreach (Canal c in canales)
                Pintar(c);
            if (!Resuelto && GameState.Has(BahiaIds.AlbaRuta))
                Recalcular();
        }

        void Pintar(Canal c)
        {
            if (c.agua == null)
                return;
            c.agua.enabled = c.nivel > 0.001f;
            c.agua.GetPropertyBlock(bloque);
            if (c.subida > 0f)
            {
                bloque.SetFloat(Llenado, 1f);
                c.agua.transform.localPosition = c.reposo + Vector3.up * (c.nivel - 1f) * c.subida;
            }
            else
                bloque.SetFloat(Llenado, c.nivel);
            c.agua.SetPropertyBlock(bloque);
        }

        Canal Buscar(string nombre) => Array.Find(canales, c => c.nombre == nombre);

        /// <summary>Superficie de agua de un tramo, para revisarla.</summary>
        public Renderer Agua(string nombre) => Buscar(nombre)?.agua;

        /// <summary>Nivel actual de un tramo (0 seco, 1 lleno).</summary>
        public float Nivel(string nombre)
        {
            Canal c = Buscar(nombre);
            return c != null ? c.nivel : 0f;
        }

        /// <summary>Sigue el agua desde el manantial. Devuelve los tramos por orden con el nivel que alcanzan, y si moja cada destino.</summary>
        public List<(string tramo, float nivel)> Trazar(out bool arbol, out bool terrazas, out bool acueducto)
        {
            var ruta = new List<(string, float)> { ("Estanque", 1f), ("Estanque_P1", 1f) };
            arbol = terrazas = acueducto = false;
            if (partidores[0].Salida == 0)
            {
                // Alba regaba así: un hilo de agua, que moja el árbol y no da para llenar la poza ni desbordarla.
                ruta.Add(("P1_Arbol", 1f));
                ruta.Add((Poza, 0.35f));
                arbol = true;
                return ruta;
            }
            ruta.Add(("P1_T1", 1f));
            if (partidores[1].Salida == 0)
            {
                ruta.Add(("P2_Desague", 1f));
                ruta.Add(("Cascada_P2", 1f));
                return ruta;
            }
            terrazas = true;
            ruta.Add(("P2_T2", 1f));
            if (partidores[2].Salida == 0)
            {
                ruta.Add(("P3_Acueducto", 1f));
                AlAcueducto(ruta);
                acueducto = true;
                return ruta;
            }
            ruta.Add(("P3_Arbol", 1f));
            ruta.Add((Poza, 1f));
            arbol = true;
            ruta.Add(("Arbol_P4", 1f));
            if (partidores[3].Salida == 0)
            {
                ruta.Add(("P4_Desague", 1f));
                ruta.Add(("Cascada_P4", 1f));
                return ruta;
            }
            ruta.Add(("P4_Acueducto", 1f));
            AlAcueducto(ruta);
            acueducto = true;
            return ruta;
        }

        static void AlAcueducto(List<(string, float)> ruta)
        {
            ruta.Add(("Cano_Acueducto", 1f));
            ruta.Add(("Acueducto", 1f));
            ruta.Add(("Cascada_Acueducto", 1f));
        }

        public void Recalcular()
        {
            if (Resuelto)
                return;
            if (corriendo != null)
                StopCoroutine(corriendo);
            corriendo = StartCoroutine(Correr());
        }

        /// <summary>Puntos del eje de una cinta de agua ordenados por avance (uv.x), para saber dónde va el frente.</summary>
        (float u, Vector3 p)[] Trazo(Renderer r)
        {
            if (trazos.TryGetValue(r, out var t))
                return t;
            t = null;
            MeshFilter mf = r.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null && mf.sharedMesh.isReadable)
            {
                Mesh m = mf.sharedMesh;
                var uv = new List<Vector2>();
                m.GetUVs(0, uv);
                Vector3[] v = m.vertices;
                if (uv.Count == v.Length && v.Length > 1)
                {
                    var lista = new List<(float, Vector3)>();
                    for (int i = 0; i < v.Length; i++)
                        lista.Add((uv[i].x, r.transform.TransformPoint(v[i])));
                    lista.Sort((a, b) => a.Item1.CompareTo(b.Item1));
                    t = lista.ToArray();
                }
            }
            trazos[r] = t;
            return t;
        }

        static Vector3 Frente((float u, Vector3 p)[] t, float nivel)
        {
            Vector3 suma = Vector3.zero;
            int n = 0;
            float mejor = float.MaxValue;
            foreach (var (u, p) in t)
                mejor = Mathf.Min(mejor, Mathf.Abs(u - nivel));
            foreach (var (u, p) in t)
                if (Mathf.Abs(u - nivel) <= mejor + 0.02f) { suma += p; n++; }
            return n > 0 ? suma / n : t[0].p;
        }

        void Chispas(Vector3 p)
        {
            if (chispas == null)
            {
                var go = new GameObject("Chispas_FrenteDeAgua");
                go.transform.SetParent(transform, false);
                chispas = go.AddComponent<ParticleSystem>();
                chispas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = chispas.main;
                main.loop = false;
                main.playOnAwake = false;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 1.2f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.2f);
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.75f, 0.9f, 1f, 0.9f), new Color(1f, 0.92f, 0.7f, 0.9f));
                main.gravityModifier = -0.05f;
                main.maxParticles = 400;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                var em = chispas.emission;
                em.rateOverTime = 0f;
                var sh = chispas.shape;
                sh.enabled = false;
                Material m = FindAnyObjectByType<Llamada>()?.MaterialEstrellas;
                var pr = go.GetComponent<ParticleSystemRenderer>();
                if (m != null) pr.sharedMaterial = m;
                else pr.enabled = false;
            }
            var e = new ParticleSystem.EmitParams { position = p + Vector3.up * 0.15f + UnityEngine.Random.insideUnitSphere * 0.3f, applyShapeToPosition = false };
            chispas.Emit(e, 1);
        }

        IEnumerator Correr()
        {
            List<(string tramo, float nivel)> ruta = Trazar(out bool arbol, out bool terrazas, out bool acueducto);
            RutaCompleta = arbol && terrazas && acueducto;
            siguiendo = RutaCompleta;
            foreach (Canal c in canales)
                if (!ruta.Exists(r => r.tramo == c.nombre))
                    c.objetivo = c.minimo;
            AudioDirector.Sfx("muros", 0.3f);
            AudioDirector.Sfx("agua", 0.7f);
            foreach ((string tramo, float nivel) in ruta)
            {
                Canal c = Buscar(tramo);
                if (c == null)
                    continue;
                c.objetivo = nivel;
                while (c.nivel < nivel - 0.02f)
                    yield return null;
            }
            if (siguiendo)
                CameraSystem.OrbitCameraInput.Instancia?.Soltar();
            siguiendo = false;
            yield return new WaitForSeconds(0.3f);
            if (RutaCompleta)
            {
                GameState.Set(BahiaIds.AguaLlega);
                AudioDirector.Sfx("restauracion");
                hud.ShowBanner("El agua ha vuelto a los Jardines", 4f);
            }
            else if (arbol && !terrazas)
            {
                GameState.Set("agua.solo.arbol");
                hud.ShowToast("Un hilo de agua llega a la poza del árbol, y no da para llenarla. Las terrazas siguen secas.", 4.5f);
            }
            else if (acueducto && !arbol)
            {
                GameState.Set("agua.solo.reloj");
                hud.ShowToast("El agua se marcha por el acueducto. La poza del árbol sigue seca.", 4.5f);
            }
            else if (!acueducto)
            {
                hud.ShowToast("El agua se pierde por el desagüe y cae por el acantilado.", 3.5f);
            }
        }

        void Update()
        {
            foreach (Canal c in canales)
            {
                if (Mathf.Approximately(c.nivel, c.objetivo))
                    continue;
                float t = (c.tiempo > 0f ? c.tiempo : tiempoCanal) / Mathf.Max(0.1f, rapidez);
                bool sube = c.objetivo > c.nivel;
                c.nivel = Mathf.MoveTowards(c.nivel, c.objetivo, Time.deltaTime / t);
                Pintar(c);
                // El frente del agua se ve avanzar: chispas de luz donde llega ahora, y en la ruta buena la mirada lo sigue.
                if (sube && c.agua != null && c.subida <= 0f && Trazo(c.agua) is var tr && tr != null)
                {
                    Vector3 f = Frente(tr, c.nivel);
                    if (UnityEngine.Random.value < 0.6f) Chispas(f);
                    if (siguiendo && CameraSystem.OrbitCameraInput.Instancia != null)
                    {
                        Transform j = GameObject.FindWithTag("Player")?.transform;
                        if (j != null && (f - j.position).sqrMagnitude < 90f * 90f)
                        {
                            Vector3 d = f - j.position;
                            CameraSystem.OrbitCameraInput.Instancia.Guiar(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 18f, 0f, 2f, 1.2f);
                        }
                    }
                }
            }
        }
    }
}
