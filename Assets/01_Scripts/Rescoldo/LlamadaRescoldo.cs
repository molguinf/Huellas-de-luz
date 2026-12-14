using System.Collections;
using System.Collections.Generic;
using HuellasDeLuz.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace HuellasDeLuz.Rescoldo
{
    /// <summary>Q local: suelo comprobado, obstáculos y límite del Ojo. Nunca guía hacia los hitos todavía inaccesibles.</summary>
    public class LlamadaRescoldo : MonoBehaviour
    {
        const float Paso = 1.25f;
        [SerializeField] Material materialLlamada;
        [SerializeField] AudioClip sonidoLlamada;
        class Nodo
        {
            public Vector2Int celda;
            public Vector3 punto;
            public float coste = float.PositiveInfinity, estimacion;
            public bool cerrado;
            public Nodo anterior;
        }
        RescoldoSesion sesion;
        PlayerController player;
        CharacterController capsula;
        LimiteDeVista limite;
        ParticleSystem estrellas;
        AudioSource sonido;
        Material material;
        Texture2D textura;
        Coroutine estela;
        float listo;
        readonly List<Vector3> ultimaRuta = new List<Vector3>();
        public IReadOnlyList<Vector3> UltimaRuta => ultimaRuta;
        public int SolicitudesAceptadas { get; private set; }
        public int ParticulasEmitidas { get; private set; }
        public int EstrellasVivas => estrellas.particleCount;
        public static Vector3 Observatorio => RescoldoMapa.Ojo + new Vector3(0, 0, 21);
        public Vector3 DestinoActual
        {
            get
            {
                if (sesion.Paso != null && sesion.Paso.Activo) return sesion.Paso.Destino();
                if (sesion.A1 != null && sesion.A1.Activo) return sesion.A1.Destino();
                if (sesion.A0 != null && (sesion.Progreso.Tiene(ContenidoRescoldo.Guardian) ||
                    sesion.Progreso.Tiene(ContenidoRescoldo.AmparoDescubierta))) return sesion.A0.Destino;
                if (sesion.Progreso.Tiene(ContenidoRescoldo.Guardian)) return Observatorio;
                DialogoRescoldo guardian = FindAnyObjectByType<DialogoRescoldo>();
                if (guardian == null) return player.transform.position;
                Vector3 haciaJugador = player.transform.position - guardian.transform.position; haciaJugador.y = 0;
                return guardian.transform.position + haciaJugador.normalized * 1.8f;
            }
        }
        void Awake()
        {
            sesion = GetComponent<RescoldoSesion>(); player = sesion.Protagonista;
            capsula = player.GetComponent<CharacterController>();
            limite = player.GetComponent<LimiteDeVista>();
            CrearEstrellas();
            sonido = gameObject.AddComponent<AudioSource>();
            sonido.playOnAwake = false;
            sonido.spatialBlend = 0f;
        }
        void Update()
        {
            if (sesion.Hud.Modal || player.Guiada || sesion.EnCinematica) Detener();
            if (!sesion.Lista || sesion.Hud.Modal || !player.IsGrounded || !sesion.Progreso.Tiene(ContenidoRescoldo.Guardian) || sesion.Progreso.Tiene(ContenidoRescoldo.Panorama)) return;
            Vector3 delta = player.transform.position - Observatorio; delta.y = 0;
            if (delta.magnitude < 2.4f) sesion.Progreso.Activar(ContenidoRescoldo.Panorama);
        }
        void Detener()
        {
            if (estela == null) return;
            StopCoroutine(estela); estela = null; estrellas.Clear();
        }
        public bool Solicitar()
        {
            if (!sesion.Lista || sesion.Hud.Modal || player.Guiada || player.GetComponent<RegresoDeCeniza>().Recuperando) return false;
            if (Time.time < listo) { sesion.Hud.Avisar("Espera un instante a que vuelva la luz del medallón."); return false; }
            Detener(); ultimaRuta.Clear();
            ultimaRuta.AddRange(sesion.Paso?.Ruta(player.transform.position) ?? Camino(player.transform.position, DestinoActual));
            if (ultimaRuta.Count == 0)
            {
                if (sesion.A1 == null || !sesion.A1.PedirAyuda())
                    sesion.Hud.Avisar("Vuelve a un suelo despejado para seguir la señal.");
                else listo = Time.time + 6;
                return false;
            }
            SolicitudesAceptadas++; ParticulasEmitidas = 0; listo = Time.time + 6;
            estrellas.Play();
            if (sonidoLlamada != null) sonido.PlayOneShot(sonidoLlamada, 0.5f);
            if (sesion.Paso != null && sesion.Paso.Activo) sesion.Paso.Ayuda();
            else sesion.A1?.PedirAyuda();
            sesion.RecordarObjetivo();
            estela = StartCoroutine(Recorrer());
            return true;
        }
        bool Suelo(Vector3 p, out Vector3 apoyado)
        {
            apoyado = default;
            // A0: la estela nunca pasa por encima de una costra (la placa aguanta la búsqueda, pero no a la protagonista).
            if (SendaRescoldo.EnZonaSinHuella(p)) return false;
            float distancia = float.MaxValue;
            Vector3 origen = new Vector3(p.x, Mathf.Max(player.transform.position.y, 1) + 6, p.z);
            foreach (RaycastHit hit in Physics.RaycastAll(origen, Vector3.down, 14, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform.IsChildOf(player.transform) || hit.normal.y < Mathf.Cos(capsula.slopeLimit * Mathf.Deg2Rad) || hit.distance >= distancia) continue;
                apoyado = hit.point + Vector3.up * 0.08f; distancia = hit.distance;
            }
            if (distancia == float.MaxValue) return false;
            Vector3 centro = apoyado + Vector3.up * (capsula.height * 0.5f);
            float mitad = capsula.height * 0.5f - capsula.radius;
            foreach (Collider c in Physics.OverlapCapsule(centro + Vector3.up * mitad, centro - Vector3.up * mitad, capsula.radius * 0.9f, ~0, QueryTriggerInteraction.Ignore))
                if (!c.transform.IsChildOf(player.transform)) return false;
            return true;
        }
        bool PasoLibre(Vector3 a, Vector3 b)
        {
            Vector3 delta = b - a;
            if (Mathf.Abs(delta.y) > 1.5f) return false;
            Vector3 centro = a + Vector3.up * (capsula.height * 0.5f);
            float mitad = capsula.height * 0.5f - capsula.radius;
            foreach (RaycastHit hit in Physics.CapsuleCastAll(centro + Vector3.up * mitad, centro - Vector3.up * mitad,
                         capsula.radius * 0.9f, delta.normalized, delta.magnitude, ~0, QueryTriggerInteraction.Ignore))
                if (!hit.transform.IsChildOf(player.transform) && hit.normal.y < Mathf.Cos(capsula.slopeLimit * Mathf.Deg2Rad)) return false;
            return true;
        }
        public List<Vector3> Camino(Vector3 desde, Vector3 hasta)
        {
            var resultado = new List<Vector3>();
            Vector3 origen = RescoldoMapa.Ojo;
            Vector2Int Celda(Vector3 p) => new Vector2Int(Mathf.RoundToInt((p.x - origen.x) / Paso), Mathf.RoundToInt((p.z - origen.z) / Paso));
            var cache = new Dictionary<Vector2Int, Nodo>();
            Nodo Obtener(Vector2Int c)
            {
                if (cache.TryGetValue(c, out Nodo existente)) return existente;
                Nodo nodo = null;
                Vector3 candidato = origen + new Vector3(c.x * Paso, 0, c.y * Paso);
                if ((limite == null || limite.Permitido(candidato)) && Suelo(candidato, out Vector3 p))
                    nodo = new Nodo { celda = c, punto = p };
                cache[c] = nodo; return nodo;
            }
            if (sesion.A0 != null && sesion.Progreso.Tiene(ContenidoRescoldo.Conversacion) &&
                !(sesion.A1 != null && sesion.A1.Activo))
            {
                float avance = SendaRescoldo.Proyectar(desde, out float lateral);
                float destino = SendaRescoldo.Proyectar(hasta, out _);
                if (Mathf.Abs(destino - avance) > 35f)
                    hasta = SendaRescoldo.Punto(Mathf.MoveTowards(avance, destino, lateral > 6f ? 12f : 30f));
            }
            Nodo inicio = Obtener(Celda(desde)), fin = Obtener(Celda(hasta));
            if (inicio == null || fin == null || !Suelo(desde, out Vector3 apoyoInicial) || !PasoLibre(apoyoInicial, inicio.punto)) return resultado;
            var abiertos = new List<Nodo> { inicio }; inicio.coste = 0; inicio.estimacion = Vector3.Distance(inicio.punto, fin.punto);
            for (int iteracion = 0; abiertos.Count > 0 && iteracion < 3000; iteracion++)
            {
                Nodo actual = abiertos[0];
                foreach (Nodo n in abiertos) if (n.coste + n.estimacion < actual.coste + actual.estimacion) actual = n;
                abiertos.Remove(actual); actual.cerrado = true;
                if (actual == fin)
                {
                    for (Nodo n = fin; n != null; n = n.anterior) resultado.Insert(0, n.punto);
                    resultado.Insert(0, apoyoInicial);
                    if (Suelo(hasta, out Vector3 apoyoFinal) && PasoLibre(fin.punto, apoyoFinal)) resultado.Add(apoyoFinal);
                    return resultado;
                }
                for (int x = -1; x <= 1; x++) for (int z = -1; z <= 1; z++)
                {
                    if (x == 0 && z == 0) continue;
                    Nodo vecino = Obtener(actual.celda + new Vector2Int(x, z));
                    if (vecino == null || vecino.cerrado || !PasoLibre(actual.punto, vecino.punto)) continue;
                    if (x != 0 && z != 0 && (Obtener(actual.celda + new Vector2Int(x, 0)) == null || Obtener(actual.celda + new Vector2Int(0, z)) == null)) continue;
                    float coste = actual.coste + Vector3.Distance(actual.punto, vecino.punto);
                    if (coste >= vecino.coste) continue;
                    vecino.coste = coste; vecino.anterior = actual; vecino.estimacion = Vector3.Distance(vecino.punto, fin.punto);
                    if (!abiertos.Contains(vecino)) abiertos.Add(vecino);
                }
            }
            return resultado;
        }
        IEnumerator Recorrer()
        {
            Vector3 p = ultimaRuta[0]; float recorrido = 0;
            for (int i = 1; i < ultimaRuta.Count && recorrido < 30;)
            {
                Vector3 siguiente = Vector3.MoveTowards(p, ultimaRuta[i], Time.deltaTime * 9);
                recorrido += Vector3.Distance(p, siguiente); p = siguiente;
                var e = new ParticleSystem.EmitParams
                {
                    position = p + Vector3.up * 0.35f + Random.insideUnitSphere * 0.25f,
                    applyShapeToPosition = false
                };
                estrellas.Emit(e, 2); ParticulasEmitidas += 2;
                if (Vector3.Distance(p, ultimaRuta[i]) < 0.04f) i++;
                yield return null;
            }
            estela = null;
        }
        void CrearEstrellas()
        {
            var go = new GameObject("Senal_Rescoldo"); go.transform.SetParent(transform, false);
            estrellas = go.AddComponent<ParticleSystem>(); estrellas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = estrellas.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startSpeed = 0.2f;
            main.startLifetime = 2.4f;
            main.startSize = 0.2f;
            main.startColor = new Color(1f, 0.82f, 0.46f);
            main.maxParticles = 700;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emision = estrellas.emission; emision.enabled = false;
            var forma = estrellas.shape; forma.enabled = false;
            if (materialLlamada != null)
            {
                go.GetComponent<ParticleSystemRenderer>().sharedMaterial = materialLlamada;
                return;
            }
            var color = estrellas.colorOverLifetime; color.enabled = true;
            var gradiente = new Gradient(); gradiente.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) }); color.color = gradiente;
            textura = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++)
            {
                Vector2 v = new Vector2((x - 15.5f) / 32, (y - 15.5f) / 32);
                float borde = 0.28f + 0.14f * Mathf.Cos(Mathf.Atan2(v.y, v.x) * 5);
                textura.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01((borde - v.magnitude) * 70)));
            }
            textura.Apply();
            material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            material.SetTexture("_BaseMap", textura); material.SetFloat("_Surface", 1); material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); material.SetFloat("_DstBlend", (float)BlendMode.One); material.SetFloat("_ZWrite", 0); material.renderQueue = 3000;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = material;
        }
        void OnDestroy() { if (material != null) Destroy(material); if (textura != null) Destroy(textura); }
    }
}
