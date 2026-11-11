using System.Collections;
using HuellasDeLuz.Audio;
using HuellasDeLuz.Player;
using HuellasDeLuz.Save;
using HuellasDeLuz.World;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>
    /// Al soltar una campana en su peñasco, su cuerda vuelve sola al puesto de Noa: la campana se mece,
    /// un hilo de luz baja por el aire hasta el campanario y allí aparece la cuerda. El hilo se queda, tenue,
    /// uniendo campana y cuerda: así se ve que son partes del mismo mecanismo.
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

        const int Puntos = 48;
        static readonly Color Claro = new Color(0.75f, 0.86f, 1f, 1f);
        static readonly Color Tenue = new Color(0.75f, 0.86f, 1f, 0.28f);

        Quaternion campana0;

        /// <summary>Terminó de llegar (para las pruebas).</summary>
        public bool Llegada { get; private set; }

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

        Vector3 Origen => campana.position + Vector3.down * 0.6f;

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

        IEnumerator Volver()
        {
            cuerda.Esperando = true;
            if (cuerdaVisual != null)
                cuerdaVisual.SetActive(false);
            StartCoroutine(Mecer());
            LightBurst.Spawn(Origen, Claro, particulas, burstCount: 30, speed: 3f, size: 0.18f, lifetime: 1.1f);

            // La primera vez, la cámara acompaña al hilo para que se entienda adónde va.
            bool primera = PrimeraEnVolver();
            float duracion = Mathf.Clamp(Vector3.Distance(Origen, destino) / 28f, 2.2f, 4f);
            if (primera && CinematicDirector.Instance != null && !Mundo1Sequences.SkipPresentation)
            {
                Transform p = FindAnyObjectByType<PlayerController>().transform;
                Vector3 atras = p.position - destino;
                atras.y = 0f;
                Vector3 desde = p.position + atras.normalized * 4f + Vector3.up * 3f;
                var plano = new CameraShot { from = desde, to = desde + Vector3.up * 1.5f - atras.normalized * 2f, lookFrom = Origen, lookTo = destino, seconds = duracion + 1.6f };
                CinematicDirector.Instance.Enqueue(() => CinematicDirector.Instance.Shots(new[] { plano }));
                yield return new WaitForSeconds(1.4f);
            }

            ParticleSystem chispa = LightBurst.Spawn(Origen, Claro, particulas, burstCount: 0, speed: 0.4f, size: 0.22f, lifetime: 0.7f, loop: true, rate: 70f, radius: 0.1f);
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

            // Llega al puesto: estalla en luz y aparece la cuerda, desenrollándose hacia abajo.
            LightBurst.Spawn(destino, Claro, particulas, burstCount: 40, speed: 2.4f, size: 0.2f, lifetime: 1.2f);
            AudioDirector.SfxTono("campana", tono, 0.5f);
            cuerda.Esperando = false;
            Llegada = true;
            if (todas != null && GameState.Count(todas) == todas.Length && CinematicDirector.Instance != null)
                CinematicDirector.Instance.Hud.ShowToast("Las cuatro cuerdas han vuelto al puesto de Noa.", 4f);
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
