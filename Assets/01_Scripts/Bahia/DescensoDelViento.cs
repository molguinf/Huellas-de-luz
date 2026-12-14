using System.Collections;
using System.Collections.Generic;
using HuellasDeLuz.Audio;
using HuellasDeLuz.CameraSystem;
using HuellasDeLuz.Interaction;
using HuellasDeLuz.Player;
using HuellasDeLuz.Quests;
using HuellasDeLuz.Save;
using HuellasDeLuz.World;
using Unity.Cinemachine;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>
    /// El descenso al puerto por la Puerta del Viento. Cuando el reloj vuelve a andar, el viento sopla por la bajada:
    /// al cruzar la puerta, la protagonista se pone de lado y se desliza ladera abajo, cada vez más rápido, con la
    /// música creciendo, estelas en los pies y polvo de luz. La cámara se separa y la acompaña en cuatro tiempos:
    /// desde atrás, de costado con la bahía al fondo, de frente mientras viene hacia nosotros y, al final, alta,
    /// descubriendo el puerto. Abajo frena, se pone en pie y vuelve a ser del jugador, que puede inclinarse un poco
    /// a cada lado durante la bajada. Si algo la interrumpe (reinicio, cambio de escena), todo vuelve a su estado.
    /// </summary>
    public class DescensoDelViento : MonoBehaviour
    {
        [SerializeField] Vector3[] ruta = null;
        [SerializeField] PlayerController player = null;
        [SerializeField] PlayerInteractor interactor = null;
        [SerializeField] PosturaDeDescenso postura = null;
        [SerializeField] TrailRenderer[] estelas = null;
        [SerializeField] ParticleSystem viento = null;
        [SerializeField] ParticleSystem polvo = null;
        [SerializeField] AudioSource sonido = null;
        [SerializeField] Material particulas = null;
        [SerializeField] CinemachineCamera camara = null;
        [SerializeField] GameHUD hud = null;
        [SerializeField] string musica = "descenso";
        [Tooltip("Bandera que abre la Puerta del Viento. Antes la bajada se camina sin más.")]
        [SerializeField] string requiere = BahiaIds.RelojMarcha;
        [SerializeField] float arranque = 4f;
        [SerializeField] float velocidadMaxima = 12.5f;
        [SerializeField] float margen = 1.3f;
        [Tooltip("Segundos hasta poder ir a toda velocidad: la emoción crece, no empieza de golpe.")]
        [SerializeField] float crecida = 9f;

        /// <summary>Las pruebas automáticas caminan la bajada salvo que pidan el descenso.</summary>
        public static bool PermitirEnPruebas;

        readonly List<Vector3> camino = new List<Vector3>();
        readonly List<float> largo = new List<float>();
        bool armado = true;
        Coroutine rutina;
        Vector3 camPos;
        float camFov;

        public bool Deslizando { get; private set; }
        public int Descensos { get; private set; }
        public float VelocidadMaxima { get; private set; }
        public float Duracion { get; private set; }
        /// <summary>Peor distancia de la cámara a la geometría durante el último descenso (para las pruebas).</summary>
        public int CamaraTapada { get; private set; }
        public float PeorHuecoPies { get; private set; }
        public bool Abierta => string.IsNullOrEmpty(requiere) || GameState.Has(requiere);
        public Vector3 Inicio => En(arranque, out _);
        public Vector3 Final => camino.Count > 0 ? camino[camino.Count - 1] : transform.position;

        void Start()
        {
            MusicaDeZona.Pausada = false;
            if (postura == null)
                postura = player.GetComponent<PosturaDeDescenso>();
            Trazar();
            Efectos(false, 0f);
            if (camara != null)
                camara.gameObject.SetActive(false);
        }

        void OnDisable() => Restaurar();

        /// <summary>Deja todo como estaba aunque el descenso no haya terminado.</summary>
        void Restaurar()
        {
            if (!Deslizando)
                return;
            Deslizando = false;
            if (postura != null) postura.Cortar();
            if (player != null) player.Guiar(false);
            if (interactor != null) interactor.Suspended = false;
            if (camara != null) camara.gameObject.SetActive(false);
            OrbitCameraInput.Instancia?.Soltar();
            MusicaDeZona.Pausada = false;
            Efectos(false, 0f);
        }

        /// <summary>El camino cada medio metro, con las esquinas redondeadas para que el giro sea suave.</summary>
        void Trazar()
        {
            var crudo = new List<Vector3>();
            for (int i = 0; i + 1 < ruta.Length; i++)
            {
                int n = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(ruta[i], ruta[i + 1]) / 0.5f));
                for (int k = 0; k < n; k++)
                    crudo.Add(Vector3.Lerp(ruta[i], ruta[i + 1], k / (float)n));
            }
            crudo.Add(ruta[ruta.Length - 1]);
            const int ventana = 7;
            for (int i = 0; i < crudo.Count; i++)
            {
                Vector3 suma = Vector3.zero;
                int c = 0;
                for (int k = -ventana; k <= ventana; k++)
                {
                    suma += crudo[Mathf.Clamp(i + k, 0, crudo.Count - 1)];
                    c++;
                }
                camino.Add(i == 0 || i == crudo.Count - 1 ? crudo[i] : suma / c);
            }
            largo.Add(0f);
            for (int i = 1; i < camino.Count; i++)
                largo.Add(largo[i - 1] + Vector3.Distance(camino[i - 1], camino[i]));
        }

        float Total => largo[largo.Count - 1];

        Vector3 En(float s, out Vector3 tangente)
        {
            s = Mathf.Clamp(s, 0f, Total);
            int i = largo.BinarySearch(s);
            if (i < 0) i = ~i;
            i = Mathf.Clamp(i, 1, camino.Count - 1);
            float t = Mathf.InverseLerp(largo[i - 1], largo[i], s);
            tangente = (camino[i] - camino[i - 1]).normalized;
            return Vector3.Lerp(camino[i - 1], camino[i], t);
        }

        void Update()
        {
            if (Deslizando || player == null)
                return;
            Efectos(false, 0f);
            if (!Abierta || player.Guiada || hud != null && hud.IsDialogueOpen)
                return;
            if (player.AutomationActive && !PermitirEnPruebas)
                return;
            if (CinematicDirector.Instance != null && CinematicDirector.Instance.IsPlaying)
                return;
            Vector3 inicio = En(arranque, out Vector3 t);
            Vector3 d = player.transform.position - inicio;
            float plano = new Vector2(d.x, d.z).magnitude;
            if (plano > 9f)
                armado = true;
            // Empieza al cruzar la puerta andando cuesta abajo; subir desde el puerto no la lanza.
            Vector3 v = player.GetComponent<CharacterController>().velocity;
            Vector3 tPlano = new Vector3(t.x, 0f, t.z).normalized;
            if (armado && plano < 2.8f && Mathf.Abs(d.y) < 2f && Vector3.Dot(new Vector3(v.x, 0f, v.z), tPlano) > 0.6f)
                rutina = StartCoroutine(Deslizar());
        }

        IEnumerator Deslizar()
        {
            Deslizando = true;
            armado = false;
            Descensos++;
            VelocidadMaxima = 0f;
            CamaraTapada = 0;
            PeorHuecoPies = 0f;
            float t0 = Time.time;
            bool primera = Descensos == 1;
            player.Guiar(true);
            interactor.Suspended = true;
            postura.Activar(true);
            MusicaDeZona.Pausada = true;
            AudioDirector.Music(musica);
            AudioDirector.Sfx("rafaga", 0.8f);
            LightBurst.Spawn(player.transform.position + Vector3.up, new Color(0.75f, 0.86f, 1f), particulas, burstCount: 36, speed: 4f, size: 0.14f, lifetime: 1.2f, radius: 0.6f);

            float s = arranque, v = Mathf.Max(player.HorizontalSpeed, 3f), lado = 0f, inclina = 0f;
            Vector3 pos = player.transform.position;
            Quaternion giro = player.transform.rotation;
            En(s, out Vector3 tan0);
            camPos = pos - tan0 * 6f + Vector3.up * 2.6f;
            camFov = 52f;
            if (camara != null)
            {
                UnityEngine.Camera principal = UnityEngine.Camera.main;
                camara.transform.SetPositionAndRotation(principal != null ? principal.transform.position : camPos, principal != null ? principal.transform.rotation : Quaternion.identity);
                camPos = camara.transform.position;
                camara.gameObject.SetActive(true);
            }

            while (s < Total - 0.05f && Time.time - t0 < 70f)
            {
                float dt = Time.deltaTime;
                float edad = Time.time - t0;
                Vector3 centro = En(s, out Vector3 tan);
                En(s + 5f, out Vector3 tanLejos);
                float curva = Vector3.Angle(new Vector3(tan.x, 0f, tan.z), new Vector3(tanLejos.x, 0f, tanLejos.z));
                float giroSigno = Mathf.Sign(Vector3.Cross(tan, tanLejos).y);
                float pendiente = -tan.y / Mathf.Max(new Vector2(tan.x, tan.z).magnitude, 0.2f);
                float tope = Mathf.Lerp(6f, velocidadMaxima, Mathf.SmoothStep(0f, 1f, edad / crecida));
                float meta = Mathf.Clamp(5f + pendiente * 24f, 6f, tope) * Mathf.Lerp(1f, 0.72f, Mathf.InverseLerp(20f, 60f, curva));
                float resta = Total - s;
                if (resta < 14f)
                    meta = Mathf.Lerp(2.2f, meta, resta / 14f);
                v = Mathf.MoveTowards(v, meta, (meta > v ? 3.5f : 6f) * dt);
                VelocidadMaxima = Mathf.Max(VelocidadMaxima, v);
                s += v * dt;

                Vector2 entrada = player.Movimiento;
                lado = Mathf.Clamp(lado + entrada.x * 2.4f * dt, -margen, margen);
                if (Mathf.Abs(entrada.x) < 0.1f)
                    lado = Mathf.MoveTowards(lado, 0f, 0.6f * dt);
                Vector3 derecha = Vector3.Cross(Vector3.up, new Vector3(tan.x, 0f, tan.z)).normalized;
                Vector3 meta3 = centro + derecha * lado;
                meta3.y = Suelo(meta3, centro.y);
                pos = Vector3.Lerp(pos, meta3, 1f - Mathf.Exp(-14f * dt));
                giro = Quaternion.Slerp(giro, Quaternion.LookRotation(new Vector3(tan.x, 0f, tan.z), Vector3.up), 1f - Mathf.Exp(-6f * dt));
                player.transform.SetPositionAndRotation(pos, giro);
                // Sin velocidad para el Animator: debajo de la postura no corre nada.
                player.VelocidadGuiada(Vector3.zero);

                float fuerza = v / velocidadMaxima;
                inclina = Mathf.Lerp(inclina, Mathf.Clamp(entrada.x * 0.8f + giroSigno * curva / 70f, -1f, 1f), 1f - Mathf.Exp(-5f * dt));
                postura.Inclinacion = inclina;
                postura.Fuerza = fuerza;
                if (postura.Peso > 0.95f)
                    PeorHuecoPies = Mathf.Max(PeorHuecoPies, Mathf.Abs(postura.HuecoPies));
                Efectos(true, fuerza);
                Camara(s / Total, pos, tan, derecha, fuerza, dt);
                yield return null;
            }
            if (s < Total - 0.05f)
            {
                // Algo la retuvo demasiado: termina abajo sin quedarse colgada.
                Vector3 fin = Final;
                fin.y = Suelo(fin, fin.y);
                player.transform.position = fin;
            }
            Duracion = Time.time - t0;

            // Abajo: se pone en pie y vuelve a ser suya, mirando hacia el puerto.
            postura.Activar(false);
            Efectos(false, 0f);
            En(Total, out Vector3 tanFin);
            float yaw = Mathf.Atan2(tanFin.x, tanFin.z) * Mathf.Rad2Deg;
            OrbitCameraInput.Instancia?.Guiar(yaw, 10f, 0f, 0f, 3f);
            if (camara != null)
                camara.gameObject.SetActive(false);
            GameState.Set(BahiaIds.PuertoLlegada);
            if (hud != null && primera)
                StartCoroutine(hud.ShowTitle("El Puerto", "donde la marea trabaja", 2.4f));
            yield return new WaitForSeconds(0.9f);
            player.Guiar(false);
            interactor.Suspended = false;
            Deslizando = false;
            yield return new WaitForSeconds(1.2f);
            OrbitCameraInput.Instancia?.Soltar();
            // La música del descenso termina sola y luego vuelve la de la zona.
            yield return new WaitForSeconds(7f);
            MusicaDeZona.Pausada = false;
            rutina = null;
        }

        /// <summary>
        /// Cámara en cuatro tiempos que se funden entre sí. Nunca atraviesa nada: si el sitio ideal queda dentro de
        /// la roca, se acerca a la protagonista por el lado libre.
        /// </summary>
        void Camara(float u, Vector3 p, Vector3 tan, Vector3 der, float fuerza, float dt)
        {
            if (camara == null)
                return;
            Vector3 t = new Vector3(tan.x, 0f, tan.z).normalized;
            // Del lado de la bahía: el lado con más aire.
            float ladoAbierto = Abierto(p, der) >= Abierto(p, -der) ? 1f : -1f;
            Vector3 lado = der * ladoAbierto;

            Vector3 a = -t * 7f + Vector3.up * 3f;                       // desde atrás
            Vector3 b = lado * 10f - t * 2f + Vector3.up * 3.5f;          // de costado, con la bahía
            Vector3 c = t * 9f + lado * 4.5f + Vector3.up * 2.2f;         // de frente, viene hacia nosotros
            Vector3 d = -t * 8f + lado * 5f + Vector3.up * 8f;            // alta, descubre el puerto
            Vector3 off = Mezcla(u, a, b, c, d);
            Vector3 mira = p + Vector3.up * 1.1f + t * Mathf.Lerp(3f, 8f, Mathf.InverseLerp(0.75f, 1f, u));

            Vector3 deseada = p + off;
            Vector3 ojo = p + Vector3.up * 1.4f;
            Vector3 dir = deseada - ojo;
            int mascara = ~((1 << 2) | (1 << 31));
            if (Physics.SphereCast(ojo, 0.45f, dir.normalized, out RaycastHit h, dir.magnitude, mascara, QueryTriggerInteraction.Ignore)
                && h.collider.transform.root != player.transform.root)
            {
                deseada = ojo + dir.normalized * Mathf.Max(1.2f, h.distance - 0.3f);
                CamaraTapada++;
            }
            camPos = Vector3.Lerp(camPos, deseada, 1f - Mathf.Exp(-4.5f * dt));
            // El suavizado no puede llevarla a través de nada: si la línea desde la cabeza choca, se queda delante.
            Vector3 aCam = camPos - ojo;
            if (Physics.SphereCast(ojo, 0.35f, aCam.normalized, out RaycastHit h2, aCam.magnitude, mascara, QueryTriggerInteraction.Ignore)
                && h2.collider.transform.root != player.transform.root)
                camPos = ojo + aCam.normalized * Mathf.Max(0.9f, h2.distance - 0.15f);
            camara.transform.SetPositionAndRotation(camPos, Quaternion.Slerp(camara.transform.rotation, Quaternion.LookRotation(mira - camPos), 1f - Mathf.Exp(-7f * dt)));
            camFov = Mathf.Lerp(camFov, Mathf.Lerp(50f, 64f, fuerza), 1f - Mathf.Exp(-2f * dt));
            LensSettings lens = camara.Lens;
            lens.FieldOfView = camFov;
            camara.Lens = lens;
        }

        static Vector3 Mezcla(float u, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            float k1 = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.10f, 0.22f, u));
            float k2 = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.42f, 0.54f, u));
            float k3 = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.74f, 0.86f, u));
            return Vector3.Lerp(Vector3.Lerp(Vector3.Lerp(a, b, k1), c, k2), d, k3);
        }

        static float Abierto(Vector3 p, Vector3 dir)
        {
            Vector3 o = p + Vector3.up * 2f;
            return Physics.Raycast(o, dir, out RaycastHit h, 14f, ~((1 << 2) | (1 << 31)), QueryTriggerInteraction.Ignore) ? h.distance : 14f;
        }

        /// <summary>Altura del suelo bajo el punto, sin tomar por suelo lo que está muy por encima del camino.</summary>
        float Suelo(Vector3 p, float camino)
        {
            float mejor = float.NegativeInfinity;
            foreach (RaycastHit h in Physics.RaycastAll(p + Vector3.up * 2.5f, Vector3.down, 7f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                if (h.collider.GetComponentInParent<PlayerController>() == null && h.point.y <= camino + 1.2f)
                    mejor = Mathf.Max(mejor, h.point.y);
            return float.IsNegativeInfinity(mejor) ? camino : mejor;
        }

        void Efectos(bool activos, float fuerza)
        {
            if (estelas != null)
                foreach (TrailRenderer e in estelas)
                    if (e != null)
                        e.emitting = activos && fuerza > 0.25f;
            if (viento != null)
            {
                var em = viento.emission;
                em.rateOverTime = activos ? Mathf.Lerp(10f, 90f, fuerza) : 0f;
                if (activos && !viento.isPlaying)
                    viento.Play();
            }
            if (polvo != null)
            {
                var em = polvo.emission;
                em.rateOverTime = activos ? Mathf.Lerp(8f, 70f, fuerza) : 0f;
                if (activos && !polvo.isPlaying)
                    polvo.Play();
            }
            if (sonido != null)
            {
                if (activos && !sonido.isPlaying)
                    sonido.Play();
                sonido.volume = Mathf.MoveTowards(sonido.volume, activos ? Mathf.Lerp(0.15f, 0.75f, fuerza) * UI.GameSettings.EffectsVolume : 0f, Time.deltaTime * 1.5f);
                sonido.pitch = Mathf.Lerp(0.8f, 1.35f, fuerza);
                if (!activos && sonido.volume <= 0.01f)
                    sonido.Stop();
            }
        }
    }
}
