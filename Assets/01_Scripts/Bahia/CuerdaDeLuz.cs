using System.Collections;
using HuellasDeLuz.Audio;
using HuellasDeLuz.Save;
using HuellasDeLuz.World;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>
    /// Al soltar una campana en su peñasco, su cuerda vuelve sola al puesto de Noa: la campana se mece,
    /// un hilo de luz cruza el aire hasta el campanario y allí aparece la cuerda. El hilo se queda, tenue,
    /// uniendo campana y cuerda: así se ve que son partes del mismo mecanismo.
    /// Cada vez hay una escena corta en tres planos (la campana, el viaje del hilo, la llegada al puesto) con
    /// la cámara siempre en un sitio libre: nunca dentro de la campana ni detrás de la roca.
    /// </summary>
    public class CuerdaDeLuz : MonoBehaviour
    {
        [SerializeField] string bandera = "";
        [SerializeField] Transform campana = null;
        [SerializeField] Vector3 destino = Vector3.zero;
        [SerializeField] LineRenderer hilo = null;
        [SerializeField] CuerdaCampana cuerda = null;
        [SerializeField] GameObject cuerdaVisual = null;
        [SerializeField] Material particulas = null;
        [SerializeField] float tono = 1f;
        [SerializeField] string[] todas = null;
        [Tooltip("Desde dónde mira quien está en el puesto de Noa: la cámara de llegada se pone de ese lado.")]
        [SerializeField] Vector3 miradorPuesto = Vector3.zero;

        const int Puntos = 48;
        static readonly Color Claro = new Color(0.75f, 0.86f, 1f, 1f);
        static readonly Color Tenue = new Color(0.75f, 0.86f, 1f, 0.28f);
        static readonly Color Latido = new Color(1f, 0.86f, 0.55f, 1f);

        Quaternion campana0;
        Coroutine latido;

        /// <summary>Terminó de llegar (para las pruebas).</summary>
        public bool Llegada { get; private set; }
        /// <summary>Planos usados en la última escena (para las pruebas de cámara).</summary>
        public CameraShot[] UltimosPlanos { get; private set; }
        public Vector3 Origen => campana.position + Vector3.down * 0.6f;
        public Vector3 Destino => destino;

        void Start()
        {
            campana0 = campana != null ? campana.localRotation : Quaternion.identity;
            if (GameState.Has(bandera))
            {
                Dibujar(1f, Tenue);
                Llegada = true;
            }
            else
                hilo.positionCount = 0;
            GameState.FlagSet += AlMarcar;
        }

        void OnDestroy() => GameState.FlagSet -= AlMarcar;

        void AlMarcar(string f)
        {
            if (f == bandera && !Llegada)
                StartCoroutine(Volver());
        }

        Vector3 Punto(float t)
        {
            Vector3 a = Origen, b = destino;
            float comba = Mathf.Min(Vector3.Distance(a, b) * 0.12f, 14f);
            return Vector3.Lerp(a, b, t) + Vector3.down * comba * 4f * t * (1f - t);
        }

        void Dibujar(float hasta, Color color)
        {
            int n = Mathf.Max(2, Mathf.CeilToInt(Puntos * hasta));
            hilo.positionCount = n;
            for (int i = 0; i < n; i++)
                hilo.SetPosition(i, Punto(hasta * i / (n - 1)));
            hilo.startColor = hilo.endColor = color;
        }

        /// <summary>El hilo late en dorado: suena su cuerda o la canción vuelve entera.</summary>
        public void Latir()
        {
            if (!Llegada)
                return;
            if (latido != null)
                StopCoroutine(latido);
            latido = StartCoroutine(Latiendo());
        }

        IEnumerator Latiendo()
        {
            for (float t = 0f; t < 1.4f; t += Time.deltaTime)
            {
                hilo.startColor = hilo.endColor = Color.Lerp(Latido, Tenue, t / 1.4f);
                yield return null;
            }
            hilo.startColor = hilo.endColor = Tenue;
            latido = null;
        }

        float Duracion => Mathf.Clamp(Vector3.Distance(Origen, destino) / 24f, 2.6f, 4.2f);

        /// <summary>Los tres planos de la escena, todos en sitios libres y con lo importante a la vista.</summary>
        public CameraShot[] Planos(bool primera)
        {
            Vector3 o = Origen, d = destino, mitad = Punto(0.5f);
            Vector3 viaje = d - o;
            viaje.y = 0f;
            Vector3 lado = Vector3.Cross(Vector3.up, viaje.normalized);
            // Del lado desde el que se ve el puesto: así el último plano no queda de espaldas.
            Vector3 hacia = miradorPuesto - mitad;
            hacia.y = 0f;
            if (Vector3.Dot(lado, hacia) < 0f)
                lado = -lado;
            Vector3 bell = campana.position;

            Vector3 pA = EncuadreSeguro.Buscar(bell, lado - viaje.normalized * 0.4f, 8.5f, 0.8f, bell, o);
            CameraShot a = EncuadreSeguro.Plano(pA, Vector3.Lerp(pA, bell, 0.12f), bell, bell + Vector3.down * 0.3f, primera ? 2.0f : 1.3f);

            float lejos = Mathf.Clamp(viaje.magnitude * 0.6f, 16f, 40f);
            Vector3 pB = EncuadreSeguro.Buscar(mitad, lado, lejos, 5f, o, mitad, d);
            Vector3 pB2 = pB + viaje.normalized * Mathf.Min(6f, viaje.magnitude * 0.15f);
            if (!EncuadreSeguro.Libre(pB2, new[] { d }))
                pB2 = pB;
            CameraShot b = EncuadreSeguro.Plano(pB, pB2, o, d, Duracion);

            // Llegada: de frente al puesto, con la cuerda nueva y la partitura en el mismo encuadre.
            Vector3 cuerdaCentro = cuerda.transform.position + Vector3.up * 2.2f;
            Vector3 frente = miradorPuesto - cuerdaCentro;
            Vector3 pC = EncuadreSeguro.Buscar(cuerdaCentro, frente, 10f, 2.4f, cuerdaCentro, destino + Vector3.down * 1.5f, cuerda.transform.position + new Vector3(0f, 1f, -2.6f));
            CameraShot c = EncuadreSeguro.Plano(pC, Vector3.Lerp(pC, cuerdaCentro, 0.1f), destino + Vector3.down * 1.5f, cuerdaCentro + Vector3.down * 0.8f, primera ? 2.8f : 2.0f);

            // Vuelta: un plano corto junto a la protagonista, para que la cámara no cruce media bahía al devolverse.
            Transform jugador = GameObject.FindWithTag("Player")?.transform;
            if (jugador == null)
                return new[] { a, b, c };
            Vector3 cabeza = jugador.position + Vector3.up * 1.4f;
            Vector3 pD = EncuadreSeguro.Buscar(cabeza, -jugador.forward, 6f, 1.6f, cabeza);
            CameraShot dPlano = EncuadreSeguro.Plano(pD, pD, cabeza + Vector3.up * 0.5f, cabeza, 1.2f);
            return new[] { a, b, c, dPlano };
        }

        IEnumerator Volver()
        {
            cuerda.Esperando = true;
            if (cuerdaVisual != null)
                cuerdaVisual.SetActive(false);
            LightBurst.Spawn(Origen, Claro, particulas, burstCount: 30, speed: 3f, size: 0.18f, lifetime: 1.1f);

            CinematicDirector director = CinematicDirector.Instance;
            bool conEscena = director != null && !Mundo1Sequences.SkipPresentation;
            if (!conEscena)
            {
                StartCoroutine(Mecer());
                yield return Viaje();
                yield return Llegar();
                yield break;
            }
            bool primera = PrimeraEnVolver();
            CameraShot[] planos = Planos(primera);
            UltimosPlanos = planos;
            bool terminado = false;
            director.Enqueue(() => Escena(director, planos, () => terminado = true));
            while (!terminado)
                yield return null;
        }

        IEnumerator Escena(CinematicDirector director, CameraShot[] planos, System.Action fin)
        {
            // El hilo sale justo cuando empieza el segundo plano: la campana ya se ha visto mecerse.
            // 1,6 s: la mezcla del CinemachineBrain de la Bahía (BahiaBuilder.BuildCamera).
            StartCoroutine(Sincronizado(1.6f, planos[0].seconds));
            yield return director.Shots(planos);
            fin();
        }

        IEnumerator Sincronizado(float mezcla, float primerPlano)
        {
            yield return new WaitForSeconds(mezcla * 0.6f);
            StartCoroutine(Mecer());
            AudioDirector.SfxTono("campana", tono, 0.6f);
            yield return new WaitForSeconds(mezcla * 0.4f + primerPlano);
            yield return Viaje();
            yield return Llegar();
        }

        IEnumerator Viaje()
        {
            float duracion = Duracion;
            ParticleSystem chispa = LightBurst.Spawn(Origen, Claro, particulas, burstCount: 0, speed: 0.4f, size: 0.26f, lifetime: 0.8f, loop: true, rate: 80f, radius: 0.12f);
            if (chispa != null)
                chispa.Play();
            AudioDirector.SfxTono("voz", 0.8f, 0.5f);
            for (float t = 0f; t < duracion; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / duracion);
                Dibujar(k, Claro);
                if (chispa != null)
                    chispa.transform.position = Punto(k);
                yield return null;
            }
            Dibujar(1f, Claro);
            if (chispa != null)
            {
                chispa.Stop();
                Destroy(chispa.gameObject, 1.5f);
            }
        }

        /// <summary>Llega al puesto: estalla en luz y aparece la cuerda, desenrollándose hacia abajo.</summary>
        IEnumerator Llegar()
        {
            LightBurst.Spawn(destino, Claro, particulas, burstCount: 40, speed: 2.4f, size: 0.2f, lifetime: 1.2f);
            AudioDirector.SfxTono("campana", tono, 0.5f);
            cuerda.Esperando = false;
            Llegada = true;
            if (CinematicDirector.Instance != null)
            {
                int n = todas != null ? GameState.Count(todas) : 0;
                string texto = n >= 4
                    ? "Las cuatro cuerdas han vuelto al puesto de Noa."
                    : $"La cuerda de {CancionDeNoa.Campana(cuerda.Nota)} ha llegado al puesto de Noa ({n}/4).";
                CinematicDirector.Instance.Hud.ShowToast(texto, 4f);
            }
            if (cuerdaVisual != null)
            {
                Transform v = cuerdaVisual.transform;
                Vector3 escala = v.localScale, pos = v.position;
                cuerdaVisual.SetActive(true);
                for (float t = 0f; t < 0.8f; t += Time.deltaTime)
                {
                    float k = Mathf.SmoothStep(0f, 1f, t / 0.8f);
                    v.localScale = new Vector3(escala.x, escala.y * k, escala.z);
                    v.position = pos + Vector3.up * escala.y * (1f - k);
                    yield return null;
                }
                v.localScale = escala;
                v.position = pos;
            }
            for (float t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                hilo.startColor = hilo.endColor = Color.Lerp(Claro, Tenue, t / 1.5f);
                yield return null;
            }
        }

        bool PrimeraEnVolver()
        {
            int n = 0;
            if (todas != null)
                foreach (string f in todas)
                    if (GameState.Has(f))
                        n++;
            return n <= 1;
        }

        IEnumerator Mecer()
        {
            if (campana == null)
                yield break;
            for (float t = 0f; t < 3.5f; t += Time.deltaTime)
            {
                float a = Mathf.Sin(t * 5.5f) * 22f * Mathf.Exp(-t * 0.9f);
                campana.localRotation = campana0 * Quaternion.Euler(a, 0f, a * 0.3f);
                yield return null;
            }
            campana.localRotation = campana0;
        }
    }
}
