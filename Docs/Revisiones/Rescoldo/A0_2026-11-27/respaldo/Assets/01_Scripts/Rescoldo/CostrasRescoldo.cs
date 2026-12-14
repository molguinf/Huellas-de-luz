using System.Collections;
using System.Collections.Generic;
using HuellasDeLuz.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace HuellasDeLuz.Rescoldo
{
    /// <summary>
    /// A0 — La senda de Amparo (diseño §7 A0 y §15.4). Enseñanza, no acertijo: la ceniza del Llano esconde costras
    /// sobre brasas. Cada costra (RescoldoMapa.Costras_A0) es una placa de ceniza sobre un hueco de 1 m tallado en el
    /// terreno. Se reconoce porque la ceniza sube en remolinos y asoman grietas rojas tenues; la senda barrida es firme.
    /// Al pisarla cruje, suelta chispas y cede: la protagonista cae 1 m. Puede salir saltando; si sigue en el hueco
    /// 0,6 s, un fundido la devuelve a la senda barrida, mirando hacia donde iba. Sin castigo.
    /// La placa se rehace sola cuando ella se aleja. Amparo (AmparoRescoldo) enseña y completa A0.
    /// Solo usa piezas de El Rescoldo; no cambia el movimiento de la protagonista.
    /// </summary>
    public class CostrasRescoldo : MonoBehaviour
    {
        [SerializeField] Material materialCostra = null;   // M_Rescoldo_Roca: la placa usa la misma ceniza que el suelo
        [SerializeField] Material materialCeniza = null;   // M_Rescoldo_Ceniza: remolinos
        [SerializeField] Material materialChispa = null;   // M_Rescoldo_Chispa: chispas y grietas
        [Tooltip("Desde que se pisa hasta que cede (cruje y suelta chispas).")]
        [SerializeField] float aviso = 0.35f;
        [Tooltip("Tiempo en el hueco antes de volver a la senda (§15.4).")]
        [SerializeField] float esperaEnHueco = 0.6f;
        [Tooltip("Segundos tras ceder antes de rehacerse (solo si ella ya no está cerca).")]
        [SerializeField] float rehacer = 3f;

        enum Estado { Entera, Avisando, Rota }

        class Costra
        {
            public Vector3 centro;
            public float radio, altura, t;
            public Estado estado;
            public GameObject placa;
            public MeshCollider colision;
            public Renderer grietas;
            public ParticleSystem remolino, chispas;
            public AudioSource sonido;
            public MaterialPropertyBlock bloque;
        }

        static readonly int Fuerza = Shader.PropertyToID("_Fuerza");
        readonly List<Costra> costras = new List<Costra>();
        RescoldoSesion sesion;
        PlayerController player;
        bool volviendo;
        float enHueco;
        AudioClip crujido, siseo;

        void Start()
        {
            sesion = FindAnyObjectByType<RescoldoSesion>();
            player = sesion != null ? sesion.Protagonista : FindAnyObjectByType<PlayerController>();
            crujido = Crujido();
            siseo = Siseo();
            for (int i = 0; i < RescoldoMapa.Costras_A0.Length; i++)
                costras.Add(Crear(i, RescoldoMapa.Costras_A0[i], RescoldoMapa.Costras_A0_Radio[i]));
            CrearAmparo();
        }

        void OnDestroy()
        {
            if (crujido != null) Destroy(crujido);
            if (siseo != null) Destroy(siseo);
        }

        // ------------------------------------------------------------------ construcción

        float AlturaDelSuelo(Vector3 centro, float radio)
        {
            float suma = 0f;
            int n = 0;
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI / 4f;
                Vector3 o = centro + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (radio + 0.9f) + Vector3.up * 30f;
                float mejor = float.NegativeInfinity;
                foreach (RaycastHit hit in Physics.RaycastAll(o, Vector3.down, 60f, ~0, QueryTriggerInteraction.Ignore))
                    if (hit.normal.y > 0.6f && (player == null || !hit.transform.IsChildOf(player.transform)) && hit.point.y > mejor)
                        mejor = hit.point.y;
                if (!float.IsNegativeInfinity(mejor)) { suma += mejor; n++; }
            }
            return n > 0 ? suma / n : centro.y;
        }

        Costra Crear(int indice, Vector3 centro, float radio)
        {
            var c = new Costra { radio = radio, bloque = new MaterialPropertyBlock() };
            c.altura = AlturaDelSuelo(centro, radio);
            c.centro = new Vector3(centro.x, c.altura, centro.z);

            c.placa = new GameObject($"Costra_A0_{indice}");
            c.placa.transform.SetParent(transform, false);
            c.placa.transform.position = c.centro;
            var marca = c.placa.AddComponent<MarcaSueloRescoldo>();
            marca.PermiteHuella = false;

            // Placa de ceniza, un poco abombada, con una brasa muy tenue que el sombreador convierte en venas.
            Mesh disco = Disco(radio + 0.15f, 28, new Color(0.47f, 0.43f, 0.42f, 1f), 0.16f);
            var vista = new GameObject("Placa");
            vista.transform.SetParent(c.placa.transform, false);
            vista.AddComponent<MeshFilter>().sharedMesh = disco;
            var r = vista.AddComponent<MeshRenderer>();
            r.sharedMaterial = materialCostra;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            c.colision = vista.AddComponent<MeshCollider>();
            c.colision.sharedMesh = disco;

            // Grietas rojas tenues: hilos que salen del centro, un poco por encima de la placa.
            var grietas = new GameObject("Grietas");
            grietas.transform.SetParent(c.placa.transform, false);
            grietas.AddComponent<MeshFilter>().sharedMesh = Grietas(radio, indice);
            var rg = grietas.AddComponent<MeshRenderer>();
            rg.sharedMaterial = materialChispa;
            rg.shadowCastingMode = ShadowCastingMode.Off;
            c.grietas = rg;

            c.remolino = Remolino(c.placa.transform, radio);
            c.chispas = Chispas(c.placa.transform, radio);

            c.sonido = c.placa.AddComponent<AudioSource>();
            c.sonido.playOnAwake = false;
            c.sonido.spatialBlend = 1f;
            c.sonido.minDistance = 3f;
            c.sonido.maxDistance = 35f;
            c.sonido.volume = 0.85f;
            AplicarGrietas(c, 1f);
            return c;
        }

        void CrearAmparo()
        {
            var amparo = new GameObject("Amparo_A0");
            amparo.transform.SetParent(transform, false);
            Vector3 p = RescoldoMapa.Amparo;
            float y = p.y;
            foreach (RaycastHit hit in Physics.RaycastAll(p + Vector3.up * 20f, Vector3.down, 40f, ~0, QueryTriggerInteraction.Ignore))
                if (hit.normal.y > 0.6f && (player == null || !hit.transform.IsChildOf(player.transform))) { y = hit.point.y; break; }
            amparo.transform.position = new Vector3(p.x, y, p.z);
            amparo.AddComponent<AmparoRescoldo>();
        }

        static Mesh Disco(float radio, int lados, Color color, float brasa)
        {
            var v = new Vector3[lados * 2 + 1];
            var col = new Color[v.Length];
            var uv1 = new Vector2[v.Length];
            var n = new Vector3[v.Length];
            var tri = new List<int>();
            v[0] = new Vector3(0f, 0.03f, 0f);
            for (int k = 0; k < lados; k++)
            {
                float a = k * Mathf.PI * 2f / lados;
                float ondula = 1f + 0.06f * Mathf.Sin(a * 3f + radio);
                v[1 + k] = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (radio * 0.55f * ondula) + Vector3.up * 0.02f;
                v[1 + lados + k] = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (radio * ondula) + Vector3.up * 0.005f;
            }
            for (int i = 0; i < v.Length; i++)
            {
                float claro = 0.92f + 0.12f * Mathf.PerlinNoise(v[i].x * 1.7f + 3f, v[i].z * 1.7f + 7f);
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
                int tramos = 5;
                for (int s = 0; s < tramos; s++)
                {
                    a += ((float)rnd.NextDouble() - 0.5f) * 0.9f;
                    Vector3 q = p + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (radio * 0.85f / tramos);
                    Vector3 lado = Vector3.Cross(Vector3.up, (q - p).normalized) * 0.025f;
                    int b = v.Count;
                    float alfa = 0.35f * (1f - s / (float)tramos);
                    foreach (Vector3 w in new[] { p - lado, p + lado, q + lado, q - lado })
                    {
                        v.Add(w + Vector3.up * 0.045f);
                        col.Add(new Color(1f, 0.32f, 0.08f, alfa));
                        uv.Add(new Vector2(0.5f, 0.5f));
                    }
                    tri.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
                    p = q;
                }
            }
            var m = new Mesh { name = "Grietas_A0" };
            m.SetVertices(v);
            m.SetColors(col);
            m.SetUVs(0, uv);
            m.SetTriangles(tri, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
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
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.24f);
            main.startColor = new Color(0.86f, 0.83f, 0.86f, 0.6f);
            main.gravityModifier = -0.03f;
            main.maxParticles = 40;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emision = ps.emission;
            emision.rateOverTime = 4.5f;
            var forma = ps.shape;
            forma.shapeType = ParticleSystemShapeType.Circle;
            forma.radius = radio * 0.8f;
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            // Cada grupo de curvas tiene que ir en el mismo modo (dos constantes).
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
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 4.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.1f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.55f, 0.18f, 1f), new Color(1f, 0.3f, 0.06f, 1f));
            main.gravityModifier = 0.7f;
            main.maxParticles = 80;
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
            Costra hueco = null;
            foreach (Costra c in costras)
            {
                float plano = new Vector2(p.x - c.centro.x, p.z - c.centro.z).magnitude;
                switch (c.estado)
                {
                    case Estado.Entera:
                        // Late despacio: la brasa respira bajo la ceniza.
                        AplicarGrietas(c, 1f + 0.35f * Mathf.Sin(Time.time * 1.3f + c.centro.x));
                        if (listo && !volviendo && player.IsGrounded && !player.Guiada && plano < c.radio - 0.25f && Mathf.Abs(p.y - c.altura) < 0.5f)
                        {
                            c.estado = Estado.Avisando; c.t = 0f;
                            c.chispas.Emit(10);
                            c.sonido.PlayOneShot(crujido);
                        }
                        break;
                    case Estado.Avisando:
                        c.t += dt;
                        AplicarGrietas(c, Mathf.Lerp(2f, 9f, c.t / aviso));
                        if (c.t >= aviso) Ceder(c, plano);
                        break;
                    case Estado.Rota:
                        c.t += dt;
                        if (c.t >= rehacer && plano > c.radio + 1.2f && !volviendo) Rehacer(c);
                        else if (plano < c.radio && p.y < c.altura - 0.5f) hueco = c;
                        break;
                }
            }
            // §15.4: tras 0,6 s en el hueco, vuelta a lo barrido. Si salta fuera antes, no pasa nada.
            enHueco = hueco != null && player.IsGrounded ? enHueco + dt : 0f;
            if (enHueco >= esperaEnHueco && !volviendo) StartCoroutine(VolverALaSenda());
        }

        void Ceder(Costra c, float plano)
        {
            c.estado = Estado.Rota; c.t = 0f;
            c.colision.enabled = false;
            c.colision.GetComponent<MeshRenderer>().enabled = false;
            c.grietas.enabled = false;
            c.chispas.Emit(45);
            c.sonido.PlayOneShot(siseo);
            if (sesion != null)
            {
                bool primera = !sesion.Progreso.Tiene(ContenidoRescoldo.CostraRota);
                if (primera) sesion.Progreso.Activar(ContenidoRescoldo.CostraRota);
                // La respuesta de Amparo, de lejos, si está cerca y todavía no la ha escuchado enseñar.
                else if (!sesion.Progreso.Tiene(ContenidoRescoldo.A0) && Vector3.Distance(c.centro, RescoldoMapa.Amparo) < 60f)
                    sesion.Hud.Avisar("Amparo, desde la senda: «¡Por lo barrido, hija!»");
            }
        }

        void Rehacer(Costra c)
        {
            c.estado = Estado.Entera; c.t = 0f;
            c.colision.enabled = true;
            c.colision.GetComponent<MeshRenderer>().enabled = true;
            c.grietas.enabled = true;
            c.remolino.Emit(6);
        }

        Vector3 PuntoDeSenda(Vector3 p)
        {
            Vector3[] senda = RescoldoMapa.Senda_Amparo;
            Vector2 q = new Vector2(p.x, p.z), mejor = q;
            float distancia = float.MaxValue;
            for (int i = 0; i < senda.Length - 1; i++)
            {
                Vector2 a = new Vector2(senda[i].x, senda[i].z), b = new Vector2(senda[i + 1].x, senda[i + 1].z);
                Vector2 ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(q - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-4f));
                Vector2 c = a + ab * t;
                float d = (q - c).sqrMagnitude;
                if (d < distancia) { distancia = d; mejor = c; }
            }
            Vector3 punto = new Vector3(mejor.x, p.y, mejor.y);
            foreach (RaycastHit hit in Physics.RaycastAll(punto + Vector3.up * 20f, Vector3.down, 40f, ~0, QueryTriggerInteraction.Ignore))
                if (hit.normal.y > 0.6f && !hit.transform.IsChildOf(player.transform) && !hit.transform.IsChildOf(transform))
                {
                    punto.y = hit.point.y + 0.06f;
                    break;
                }
            return punto;
        }

        IEnumerator VolverALaSenda()
        {
            volviendo = true;
            RescoldoHUD hud = sesion != null ? sesion.Hud : null;
            for (float t = 0; t < 0.22f; t += Time.unscaledDeltaTime) { hud?.OpacidadFundido(t / 0.22f); yield return null; }
            player.Teleport(PuntoDeSenda(player.transform.position), player.transform.rotation);
            enHueco = 0f;
            yield return null;
            for (float t = 0; t < 0.3f; t += Time.unscaledDeltaTime) { hud?.OpacidadFundido(1f - t / 0.3f); yield return null; }
            hud?.OpacidadFundido(0f);
            volviendo = false;
        }

        // ------------------------------------------------------------------ sonido (generado: no hay audio de El Rescoldo)

        static AudioClip Crujido()
        {
            const int frecuencia = 44100, n = 18000;
            var m = new float[n];
            var rnd = new System.Random(7);
            for (int golpe = 0; golpe < 14; golpe++)
            {
                int inicio = (int)(Mathf.Pow((float)rnd.NextDouble(), 1.6f) * (n - 2200));
                float fuerza = 0.35f + 0.5f * (float)rnd.NextDouble();
                for (int i = 0; i < 2200; i++)
                    m[inicio + i] += ((float)rnd.NextDouble() * 2f - 1f) * fuerza * Mathf.Exp(-i / 180f);
            }
            for (int i = 1; i < n; i++) m[i] = m[i] * 0.6f + m[i - 1] * 0.4f;
            var clip = AudioClip.Create("Rescoldo_Costra_Crujido", n, 1, frecuencia, false);
            clip.SetData(m, 0);
            return clip;
        }

        static AudioClip Siseo()
        {
            const int frecuencia = 44100, n = 40000;
            var m = new float[n];
            var rnd = new System.Random(11);
            float suave = 0f;
            for (int i = 0; i < n; i++)
            {
                float ruido = (float)rnd.NextDouble() * 2f - 1f;
                suave = suave * 0.55f + ruido * 0.45f;
                float env = Mathf.Min(1f, i / 600f) * Mathf.Exp(-i / 14000f);
                float hundir = i < 6000 ? Mathf.Sin(i * 2f * Mathf.PI * 70f / frecuencia) * Mathf.Exp(-i / 2500f) * 0.6f : 0f;
                m[i] = (suave * 0.45f + hundir) * env;
            }
            var clip = AudioClip.Create("Rescoldo_Costra_Cede", n, 1, frecuencia, false);
            clip.SetData(m, 0);
            return clip;
        }
    }
}
