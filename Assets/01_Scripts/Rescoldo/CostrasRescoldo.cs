using System;
using System.Collections;
using System.Collections.Generic;
using HuellasDeLuz.Player;
using UnityEngine;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

namespace HuellasDeLuz.Rescoldo
{
    /// <summary>
    /// A0 — las costras del Llano (diseño §7 A0 y §15.4). Cada costra (RescoldoMapa.Costras_A0) es una placa de ceniza
    /// sobre un hueco de 1 m tallado en el terreno. Se reconoce antes de pisarla: placa abombada y más clara, remolinos de
    /// ceniza que suben solos, un halo de grietas rojas que late y un siseo muy bajo. La senda barrida es firme.
    ///
    /// Al pisarla: cruje, las grietas se encienden, la placa tiembla y suelta ceniza durante <see cref="tiempoAviso"/> s.
    /// Si ella sale antes, la costra se calma y no pasa nada. Si se queda, la placa se parte en fragmentos que se hunden
    /// con ella un metro. Puede salir saltando; si sigue en el fondo 0,6 s (§15.4), RegresoDeCeniza la devuelve a la senda
    /// barrida, mirando hacia donde iba. Sin castigo y sin perder nada. La placa se rehace sola cuando ella se aleja.
    /// La colisión es la de la placa: se apaga en el mismo instante en que empieza a hundirse lo que se ve.
    /// </summary>
    public class CostrasRescoldo : MonoBehaviour
    {
        [SerializeField] Material materialCostra = null;   // M_Rescoldo_Roca: la placa usa la misma ceniza que el suelo
        [SerializeField] Material materialCeniza = null;   // M_Rescoldo_Ceniza: remolinos
        [SerializeField] Material materialChispa = null;   // M_Rescoldo_Chispa: chispas y grietas
        [Tooltip("Desde que se pisa hasta que cede. Si se sale antes, no cede.")]
        [SerializeField] float tiempoAviso = 0.9f;
        [Tooltip("Tiempo en el fondo del hueco antes de volver a la senda (§15.4).")]
        [SerializeField] float esperaEnHueco = 0.6f;
        [Tooltip("Segundos tras ceder antes de rehacerse (solo si ella ya no está cerca).")]
        [SerializeField] float rehacer = 3f;
        [Tooltip("Un hueco más bajo que esto no deja hundirse: esa costra no se crea (se avisa en la consola).")]
        [SerializeField] float huecoMinimo = 0.5f;
        [Tooltip("Primera costra con hueco transitable en el terreno de esta escena.")]
        [SerializeField, Min(0)] int primeraCostra;

        public enum Estado { Entera, Avisando, Rota }

        class Costra
        {
            public int indice;
            public Vector3 centro;
            public float radio, altura, t;
            public Estado estado;
            public GameObject placa;
            public Transform vista;
            public MeshCollider colision;
            public MeshRenderer render;
            public Renderer grietas;
            public ParticleSystem remolino, chispas;
            public AudioSource sonido, brasa;
            public MaterialPropertyBlock bloque;
            public readonly List<Transform> fragmentos = new List<Transform>();
            public readonly List<Vector3> caidaFragmento = new List<Vector3>();
            public int crujidos;
        }

        /// <summary>Se dispara al ceder una costra (centro). Amparo lo oye y se vuelve.</summary>
        public static event Action<Vector3> Cedio;

        static readonly int Fuerza = Shader.PropertyToID("_Fuerza");
        readonly List<Costra> costras = new List<Costra>();
        RescoldoSesion sesion;
        PlayerController player;
        RegresoDeCeniza regreso;
        bool volviendo;
        float enHueco;
        AudioClip crujido, fractura, piedras, siseo;

        public int Cantidad => costras.Count;
        public int Cedidas { get; private set; }
        public int Avisos { get; private set; }
        public int Calmadas { get; private set; }
        public int Regresos { get; private set; }
        public Estado EstadoDe(int i) => costras[i].estado;
        public Vector3 CentroDe(int i) => costras[i].centro;
        public float RadioDe(int i) => costras[i].radio;

        void Start()
        {
            sesion = FindAnyObjectByType<RescoldoSesion>();
            player = sesion != null ? sesion.Protagonista : FindAnyObjectByType<PlayerController>();
            regreso = player != null ? player.GetComponent<RegresoDeCeniza>() : null;
            crujido = SonidoCrujido(); fractura = SonidoFractura(); piedras = SonidoPiedras(); siseo = SonidoSiseo();
            for (int i = primeraCostra; i < RescoldoMapa.Costras_A0.Length; i++)
            {
                Costra c = Crear(i, RescoldoMapa.Costras_A0[i], RescoldoMapa.Costras_A0_Radio[i]);
                if (c != null) costras.Add(c);
            }
        }

        void OnDestroy()
        {
            foreach (AudioClip a in new[] { crujido, fractura, piedras, siseo }) if (a != null) Destroy(a);
        }

        // ------------------------------------------------------------------ construcción

        float AlturaDelSuelo(Vector3 centro, float radio)
        {
            float suma = 0f;
            int n = 0;
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI / 4f;
                Vector3 o = centro + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (radio + 0.9f);
                if (SendaRescoldo.Suelo(o, player != null ? player.transform : null, out Vector3 p, 30f)) { suma += p.y; n++; }
            }
            return n > 0 ? suma / n : centro.y;
        }

        Costra Crear(int indice, Vector3 centro, float radio)
        {
            float altura = AlturaDelSuelo(centro, radio);
            SendaRescoldo.Suelo(new Vector3(centro.x, altura, centro.z), player != null ? player.transform : null, out Vector3 fondo, 3f);
            float hueco = altura - fondo.y;
            if (hueco < huecoMinimo)
            {
                // Una placa sin hueco debajo no podría hundirse: sería una trampa falsa. Mejor no ponerla.
                Debug.LogWarning($"RESCOLDO A0: la costra {indice} en {centro} no tiene hueco debajo ({hueco:0.00} m); no se crea.");
                return null;
            }
            var c = new Costra { indice = indice, radio = radio, bloque = new MaterialPropertyBlock(), altura = altura };
            c.centro = new Vector3(centro.x, altura, centro.z);
            SendaRescoldo.RegistrarSinHuella(c.centro, radio + 0.6f);

            c.placa = new GameObject($"Costra_A0_{indice}");
            c.placa.transform.SetParent(transform, false);
            c.placa.transform.position = c.centro;
            c.placa.AddComponent<MarcaSueloRescoldo>().PermiteHuella = false;

            // Placa de ceniza, abombada y algo más clara que el suelo: se distingue por la forma, no solo por el color.
            Mesh disco = Disco(radio + 0.15f, 28, new Color(0.53f, 0.49f, 0.48f, 1f), 0.16f);
            var vista = new GameObject("Placa");
            vista.transform.SetParent(c.placa.transform, false);
            vista.AddComponent<MeshFilter>().sharedMesh = disco;
            c.render = vista.AddComponent<MeshRenderer>();
            c.render.sharedMaterial = materialCostra;
            c.render.shadowCastingMode = ShadowCastingMode.Off;
            c.render.receiveShadows = false;
            c.colision = vista.AddComponent<MeshCollider>();
            c.colision.sharedMesh = disco;
            c.vista = vista.transform;

            var grietas = new GameObject("Grietas");
            grietas.transform.SetParent(vista.transform, false);
            grietas.AddComponent<MeshFilter>().sharedMesh = Grietas(radio, indice);
            var rg = grietas.AddComponent<MeshRenderer>();
            rg.sharedMaterial = materialChispa;
            rg.shadowCastingMode = ShadowCastingMode.Off;
            c.grietas = rg;

            // Fragmentos: la placa partida en cuñas, ocultos hasta que cede. Solo se ven; no tienen colisión.
            int cunas = 7 + indice % 3;
            for (int k = 0; k < cunas; k++)
            {
                var f = new GameObject("Fragmento_" + k);
                f.transform.SetParent(c.placa.transform, false);
                f.AddComponent<MeshFilter>().sharedMesh = Cuna(radio + 0.12f, k, cunas, indice, new Color(0.5f, 0.46f, 0.45f, 1f));
                var fr = f.AddComponent<MeshRenderer>();
                fr.sharedMaterial = materialCostra;
                fr.shadowCastingMode = ShadowCastingMode.Off;
                f.SetActive(false);
                c.fragmentos.Add(f.transform);
                float a = (k + 0.5f) * Mathf.PI * 2f / cunas;
                c.caidaFragmento.Add(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)));
            }

            c.remolino = Remolino(c.placa.transform, radio);
            c.chispas = Chispas(c.placa.transform, radio);

            c.sonido = Fuente(c.placa, 0.9f, 35f);
            c.brasa = Fuente(c.placa, 0.0f, 9f);
            c.brasa.clip = siseo; c.brasa.loop = true; c.brasa.volume = 0.05f;
            c.brasa.time = Random.Range(0f, 2f);
            c.brasa.Play();
            AplicarGrietas(c, 1f);
            return c;
        }

        static AudioSource Fuente(GameObject go, float volumen, float alcance)
        {
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 1f;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = 2f;
            s.maxDistance = alcance;
            s.volume = volumen;
            s.dopplerLevel = 0f;
            return s;
        }

        static Mesh Disco(float radio, int lados, Color color, float brasa)
        {
            var v = new Vector3[lados * 2 + 1];
            var col = new Color[v.Length];
            var uv1 = new Vector2[v.Length];
            var n = new Vector3[v.Length];
            var tri = new List<int>();
            v[0] = new Vector3(0f, 0.07f, 0f);
            for (int k = 0; k < lados; k++)
            {
                float a = k * Mathf.PI * 2f / lados;
                float ondula = 1f + 0.06f * Mathf.Sin(a * 3f + radio);
                v[1 + k] = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (radio * 0.55f * ondula) + Vector3.up * 0.05f;
                v[1 + lados + k] = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (radio * ondula) + Vector3.up * 0.005f;
            }
            for (int i = 0; i < v.Length; i++)
            {
                float claro = 0.92f + 0.14f * Mathf.PerlinNoise(v[i].x * 1.7f + 3f, v[i].z * 1.7f + 7f);
                col[i] = new Color(color.r * claro, color.g * claro, color.b * claro, 1f);
                uv1[i] = new Vector2(brasa, 0f);
                n[i] = Vector3.up;
            }
            for (int k = 0; k < lados; k++)
            {
                int a = 1 + k, b = 1 + (k + 1) % lados;
                tri.AddRange(new[] { 0, b, a });
                tri.AddRange(new[] { a, b, b + lados });
                tri.AddRange(new[] { a, b + lados, a + lados });
            }
            var m = new Mesh { name = "Costra_A0", vertices = v, colors = col, uv2 = uv1, normals = n };
            m.SetTriangles(tri, 0);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Cuña k de la placa, con grosor y borde quemado: es lo que se ve hundirse.</summary>
        static Mesh Cuna(float radio, int k, int total, int semilla, Color color)
        {
            var rnd = new System.Random(911 + semilla * 13 + k);
            float a0 = k * Mathf.PI * 2f / total, a1 = (k + 1) * Mathf.PI * 2f / total;
            var arriba = new List<Vector3> { new Vector3(0.06f * ((float)rnd.NextDouble() - 0.5f), 0.06f, 0.06f * ((float)rnd.NextDouble() - 0.5f)) };
            const int pasos = 4;
            for (int s = 0; s <= pasos; s++)
            {
                float a = Mathf.Lerp(a0, a1, s / (float)pasos) + (s == 0 || s == pasos ? 0f : ((float)rnd.NextDouble() - 0.5f) * 0.05f);
                float r = radio * (0.93f + 0.07f * (float)rnd.NextDouble());
                arriba.Add(new Vector3(Mathf.Cos(a) * r, 0.01f, Mathf.Sin(a) * r));
            }
            var v = new List<Vector3>();
            var col = new List<Color>();
            var uv2 = new List<Vector2>();
            var tri = new List<int>();
            int n = arriba.Count;
            foreach (Vector3 p in arriba) { v.Add(p); col.Add(color); uv2.Add(new Vector2(0.1f, 0f)); }
            foreach (Vector3 p in arriba) { v.Add(p - Vector3.up * 0.07f); col.Add(color * 0.35f); uv2.Add(new Vector2(0.9f, 0f)); }
            for (int i = 1; i < n - 1; i++) { tri.AddRange(new[] { 0, i + 1, i }); tri.AddRange(new[] { n, n + i, n + i + 1 }); }
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                tri.AddRange(new[] { i, j, n + j, i, n + j, n + i });
            }
            var m = new Mesh { name = "Costra_A0_Fragmento" };
            m.SetVertices(v); m.SetColors(col); m.SetUVs(1, uv2); m.SetTriangles(tri, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        static Mesh Grietas(float radio, int semilla)
        {
            var rnd = new System.Random(4127 + semilla * 31);
            var v = new List<Vector3>();
            var col = new List<Color>();
            var uv = new List<Vector2>();
            var tri = new List<int>();
            int ramas = 6 + semilla % 3;
            for (int k = 0; k < ramas; k++)
            {
                float a = (k + (float)rnd.NextDouble() * 0.6f) * Mathf.PI * 2f / ramas;
                Vector3 p = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (radio * 0.08f);
                const int tramos = 5;
                for (int s = 0; s < tramos; s++)
                {
                    a += ((float)rnd.NextDouble() - 0.5f) * 0.9f;
                    Vector3 q = p + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (radio * 0.85f / tramos);
                    Vector3 lado = Vector3.Cross(Vector3.up, (q - p).normalized) * 0.03f;
                    int b = v.Count;
                    float alfa = 0.4f * (1f - s / (float)tramos);
                    float alto = Mathf.Lerp(0.085f, 0.03f, s / (float)tramos);
                    foreach (Vector3 w in new[] { p - lado, p + lado, q + lado, q - lado })
                    {
                        v.Add(w + Vector3.up * alto);
                        col.Add(new Color(1f, 0.32f, 0.08f, alfa));
                        uv.Add(new Vector2(0.5f, 0.5f));
                    }
                    tri.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
                    p = q;
                }
            }
            var m = new Mesh { name = "Grietas_A0" };
            m.SetVertices(v); m.SetColors(col); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        ParticleSystem Remolino(Transform padre, float radio)
        {
            var go = new GameObject("Remolinos");
            go.transform.SetParent(padre, false);
            go.transform.localPosition = Vector3.up * 0.05f;
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.8f, 3.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.35f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.26f);
            main.startColor = new Color(0.86f, 0.83f, 0.86f, 0.6f);
            main.gravityModifier = -0.03f;
            main.maxParticles = 90;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emision = ps.emission;
            emision.rateOverTime = 5f;
            var forma = ps.shape;
            forma.shapeType = ParticleSystemShapeType.Circle;
            forma.radius = radio * 0.8f;
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(1.2f, 2.2f);
            vel.x = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.y = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.z = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
            var color = ps.colorOverLifetime;
            color.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0f, 1f) });
            color.color = g;
            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = materialCeniza;
            rend.shadowCastingMode = ShadowCastingMode.Off;
            ps.Play();
            return ps;
        }

        ParticleSystem Chispas(Transform padre, float radio)
        {
            var go = new GameObject("Chispas");
            go.transform.SetParent(padre, false);
            go.transform.localPosition = Vector3.up * 0.1f;
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 3.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.1f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.55f, 0.18f, 1f), new Color(1f, 0.3f, 0.06f, 1f));
            main.gravityModifier = 0.7f;
            main.maxParticles = 120;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emision = ps.emission;
            emision.rateOverTime = 0f;
            var forma = ps.shape;
            forma.shapeType = ParticleSystemShapeType.Hemisphere;
            forma.radius = radio * 0.6f;
            var color = ps.colorOverLifetime;
            color.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.4f, 0.2f), 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            color.color = g;
            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = materialChispa;
            rend.shadowCastingMode = ShadowCastingMode.Off;
            return ps;
        }

        // ------------------------------------------------------------------ juego

        void AplicarGrietas(Costra c, float fuerza)
        {
            if (c.grietas == null) return;
            c.grietas.GetPropertyBlock(c.bloque);
            c.bloque.SetFloat(Fuerza, fuerza);
            c.grietas.SetPropertyBlock(c.bloque);
        }

        void Update()
        {
            if (player == null) return;
            Vector3 p = player.transform.position;
            float dt = Time.deltaTime;
            bool listo = sesion == null || sesion.Lista;
            bool recuperando = volviendo || (regreso != null && regreso.Recuperando);
            Costra hueco = null;
            foreach (Costra c in costras)
            {
                float plano = new Vector2(p.x - c.centro.x, p.z - c.centro.z).magnitude;
                bool encima = plano < c.radio - 0.12f && Mathf.Abs(p.y - c.altura) < 0.8f;
                switch (c.estado)
                {
                    case Estado.Entera:
                        // La brasa respira bajo la ceniza: las grietas laten despacio.
                        AplicarGrietas(c, 2.65f + 0.65f * Mathf.Sin(Time.time * 1.3f + c.centro.x));
                        c.vista.localPosition = Vector3.MoveTowards(c.vista.localPosition, Vector3.zero, dt * 0.2f);
                        if (listo && !recuperando && player.IsGrounded && !player.Guiada && encima)
                        {
                            c.estado = Estado.Avisando; c.t = 0f; c.crujidos = 0; Avisos++;
                            c.chispas.Emit(8);
                            c.remolino.Emit(10);
                        }
                        break;
                    case Estado.Avisando:
                        c.t += dt;
                        float k = Mathf.Clamp01(c.t / tiempoAviso);
                        // Crujido progresivo: tres golpes que suben de volumen y de tono.
                        if (c.crujidos < 3 && c.t >= c.crujidos * tiempoAviso * 0.33f)
                        {
                            c.sonido.pitch = 0.9f + 0.12f * c.crujidos;
                            c.sonido.PlayOneShot(crujido, 0.45f + 0.25f * c.crujidos);
                            c.crujidos++;
                        }
                        AplicarGrietas(c, Mathf.Lerp(4.5f, 13f, k));
                        c.brasa.volume = Mathf.Lerp(0.05f, 0.35f, k);
                        // La placa tiembla y se hunde unos centímetros: el aviso se ve y se siente bajo los pies.
                        float temblor = 0.012f + 0.02f * k;
                        c.vista.localPosition = new Vector3(Random.Range(-temblor, temblor), -0.05f * k, Random.Range(-temblor, temblor));
                        if (Random.value < dt * (6f + 18f * k)) c.remolino.Emit(1 + (int)(k * 3));
                        if (Random.value < dt * 10f * k) c.chispas.Emit(1);
                        if (plano > c.radio + 0.1f || recuperando)
                        {
                            // Salió a tiempo: la costra se calma y no cede.
                            c.estado = Estado.Entera; c.t = 0f; Calmadas++;
                            c.brasa.volume = 0.05f;
                        }
                        else if (c.t >= tiempoAviso && encima && player.IsGrounded) StartCoroutine(Ceder(c));
                        else if (c.t >= tiempoAviso && !player.IsGrounded) c.t = tiempoAviso; // en el aire sobre ella: espera a ver dónde cae
                        break;
                    case Estado.Rota:
                        c.t += dt;
                        if (c.t >= rehacer && plano > c.radio + 1.2f && !recuperando) StartCoroutine(Rehacer(c));
                        else if (plano < c.radio && p.y < c.altura - 0.5f) hueco = c;
                        break;
                }
            }
            // §15.4: tras 0,6 s apoyada en el fondo del hueco, vuelta a lo barrido. Si salta antes, no pasa nada.
            enHueco = hueco != null && player.IsGrounded && !recuperando ? enHueco + dt : 0f;
            if (enHueco >= esperaEnHueco) StartCoroutine(VolverALaSenda());
        }

        IEnumerator Ceder(Costra c)
        {
            c.estado = Estado.Rota; c.t = 0f; Cedidas++;
            // La colisión y la placa visible desaparecen a la vez; en su lugar caen los fragmentos.
            c.colision.enabled = false;
            c.render.enabled = false;
            c.grietas.enabled = false;
            c.vista.localPosition = Vector3.zero;
            c.chispas.Emit(45);
            c.remolino.Emit(24);
            c.sonido.pitch = 1f;
            c.sonido.PlayOneShot(fractura, 1f);
            c.sonido.PlayOneShot(piedras, 0.8f);
            c.brasa.volume = 0.45f;
            Cedio?.Invoke(c.centro);
            if (sesion != null)
            {
                bool primera = !sesion.Progreso.Tiene(ContenidoRescoldo.CostraRota);
                if (primera)
                {
                    sesion.Progreso.Activar(ContenidoRescoldo.CostraRota);
                    sesion.Hud.Avisar("Salta [Espacio] para salir del hueco, o espera: la ceniza te devuelve a lo barrido.");
                }
                else if (!sesion.Progreso.Tiene(ContenidoRescoldo.Conversacion) && sesion.A0 != null &&
                         Vector3.Distance(c.centro, sesion.A0.Amparo.transform.position) < 30f)
                    sesion.Hud.Avisar("Amparo, desde la senda: «¡Por lo barrido, pequeña!»");
            }
            for (int i = 0; i < c.fragmentos.Count; i++)
            {
                c.fragmentos[i].gameObject.SetActive(true);
                c.fragmentos[i].localPosition = Vector3.zero;
                c.fragmentos[i].localRotation = Quaternion.identity;
            }
            float hondo = Mathf.Max(0.3f, c.altura - AlturaFondo(c) - 0.04f);
            for (float t = 0f; t < 0.55f; t += Time.deltaTime)
            {
                float k = t / 0.55f, e = k * k;
                for (int i = 0; i < c.fragmentos.Count; i++)
                {
                    Vector3 fuera = c.caidaFragmento[i];
                    float giro = (i % 2 == 0 ? 1f : -1f) * (9f + 4f * (i % 3));
                    c.fragmentos[i].localPosition = fuera * (0.12f * k) - Vector3.up * (hondo * e) * (0.85f + 0.15f * ((i * 7) % 5) / 4f);
                    c.fragmentos[i].localRotation = Quaternion.AngleAxis(giro * k, Vector3.Cross(Vector3.up, fuera));
                }
                yield return null;
            }
            yield return new WaitForSeconds(1.5f);
            c.brasa.volume = 0.18f;
        }

        float AlturaFondo(Costra c)
        {
            SendaRescoldo.Suelo(c.centro, player.transform, out Vector3 fondo, 0.3f);
            return fondo.y;
        }

        IEnumerator Rehacer(Costra c)
        {
            c.estado = Estado.Entera; c.t = 0f;
            foreach (Transform f in c.fragmentos) f.gameObject.SetActive(false);
            c.colision.enabled = true;
            c.render.enabled = true;
            c.grietas.enabled = true;
            c.brasa.volume = 0.05f;
            c.remolino.Emit(14);
            // La ceniza vuelve a posarse: la placa se cierra desde el borde.
            for (float t = 0f; t < 0.7f; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0.3f, 1f, t / 0.7f);
                c.vista.localScale = new Vector3(k, 1f, k);
                yield return null;
            }
            c.vista.localScale = Vector3.one;
        }

        /// <summary>El punto de la senda barrida más cercano que no esté sobre una costra.</summary>
        Vector3 PuntoDeSenda(Vector3 p)
        {
            float d = SendaRescoldo.Proyectar(p, out _);
            for (int intento = 0; intento < 40; intento++)
            {
                Vector3 q = SendaRescoldo.PuntoApoyado(d, player.transform);
                if (!SendaRescoldo.EnZonaSinHuella(q)) return q + Vector3.up * 0.06f;
                d -= 1f;
            }
            return SendaRescoldo.PuntoApoyado(0f, player.transform) + Vector3.up * 0.06f;
        }

        IEnumerator VolverALaSenda()
        {
            volviendo = true;
            enHueco = 0f;
            Vector3 destino = PuntoDeSenda(player.transform.position);
            Vector3 mira = player.transform.forward; mira.y = 0f;
            Quaternion giro = mira.sqrMagnitude > 0.01f ? Quaternion.LookRotation(mira) : player.transform.rotation;
            Regresos++;
            if (regreso != null && regreso.RecuperarHacia(destino, giro))
            {
                while (regreso.Recuperando) yield return null;
            }
            else
            {
                // Sin RegresoDeCeniza (no debería ocurrir en la escena): mismo destino, sin fundido.
                player.Teleport(destino, giro);
                yield return null;
            }
            volviendo = false;
        }

        // ------------------------------------------------------------------ sonido (generado: no hay audio grabado de El Rescoldo)

        static AudioClip Clip(string nombre, float[] m)
        {
            var clip = AudioClip.Create(nombre, m.Length, 1, 44100, false);
            clip.SetData(m, 0);
            return clip;
        }

        /// <summary>Crujido seco de costra: chasquidos cortos y graves.</summary>
        static AudioClip SonidoCrujido()
        {
            const int n = 14000;
            var m = new float[n];
            var rnd = new System.Random(7);
            for (int golpe = 0; golpe < 11; golpe++)
            {
                int inicio = (int)(Mathf.Pow((float)rnd.NextDouble(), 1.4f) * (n - 2400));
                float fuerza = 0.3f + 0.5f * (float)rnd.NextDouble();
                for (int i = 0; i < 2200; i++)
                    m[inicio + i] += ((float)rnd.NextDouble() * 2f - 1f) * fuerza * Mathf.Exp(-i / 160f);
            }
            for (int i = 1; i < n; i++) m[i] = m[i] * 0.5f + m[i - 1] * 0.5f;
            return Clip("Rescoldo_Costra_Crujido", m);
        }

        /// <summary>Fractura: golpe grave que se abre en un desgarro.</summary>
        static AudioClip SonidoFractura()
        {
            const int n = 30000;
            var m = new float[n];
            var rnd = new System.Random(19);
            float suave = 0f;
            for (int i = 0; i < n; i++)
            {
                float ruido = (float)rnd.NextDouble() * 2f - 1f;
                suave = suave * 0.7f + ruido * 0.3f;
                float golpe = Mathf.Sin(i * 2f * Mathf.PI * 55f / 44100f) * Mathf.Exp(-i / 3200f) * 0.8f;
                float desgarro = suave * Mathf.Min(1f, i / 300f) * Mathf.Exp(-i / 9000f) * 0.7f;
                m[i] = golpe + desgarro;
            }
            return Clip("Rescoldo_Costra_Fractura", m);
        }

        /// <summary>Fragmentos de piedra que ruedan y se asientan.</summary>
        static AudioClip SonidoPiedras()
        {
            const int n = 40000;
            var m = new float[n];
            var rnd = new System.Random(23);
            for (int golpe = 0; golpe < 16; golpe++)
            {
                int inicio = (int)(Mathf.Pow((float)rnd.NextDouble(), 0.8f) * (n - 3000));
                float f = 300f + 900f * (float)rnd.NextDouble();
                float fuerza = 0.15f + 0.35f * (float)rnd.NextDouble() * (1f - inicio / (float)n);
                for (int i = 0; i < 2600; i++)
                    m[inicio + i] += Mathf.Sin(i * 2f * Mathf.PI * f / 44100f) * fuerza * Mathf.Exp(-i / 420f);
            }
            return Clip("Rescoldo_Costra_Piedras", m);
        }

        /// <summary>Siseo de brasa bajo la costra (en bucle, muy bajo hasta que cede).</summary>
        static AudioClip SonidoSiseo()
        {
            const int n = 88200;
            var m = new float[n];
            var rnd = new System.Random(11);
            float suave = 0f;
            for (int i = 0; i < n; i++)
            {
                float ruido = (float)rnd.NextDouble() * 2f - 1f;
                suave = suave * 0.35f + ruido * 0.65f;
                float lento = 0.6f + 0.4f * Mathf.Sin(i * 2f * Mathf.PI / n * 3f);
                float chasquido = rnd.NextDouble() < 0.0006 ? 0.8f : 0f;
                m[i] = suave * 0.25f * lento + chasquido;
            }
            // Bucle sin salto: los extremos se funden.
            for (int i = 0; i < 2000; i++) { float k = i / 2000f; m[i] *= k; m[n - 1 - i] *= k; }
            return Clip("Rescoldo_Costra_Brasa", m);
        }
    }
}
