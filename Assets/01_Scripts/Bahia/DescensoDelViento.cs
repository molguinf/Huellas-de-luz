using System.Collections;
using System.Collections.Generic;
using HuellasDeLuz.Audio;
using HuellasDeLuz.CameraSystem;
using HuellasDeLuz.Interaction;
using HuellasDeLuz.Player;
using HuellasDeLuz.World;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>
    /// La bajada al puerto no se camina: al empezar a bajar, el viento la lleva. Se agacha y se desliza por la ladera
    /// siguiendo el camino, se inclina en las curvas, deja una estela de luz y suena la música del descenso.
    /// Se puede inclinar a un lado y a otro, sin salirse del camino. Abajo, se pone en pie y sigue andando.
    /// </summary>
    public class DescensoDelViento : MonoBehaviour
    {
        [SerializeField] Vector3[] ruta = null;
        [SerializeField] PlayerController player = null;
        [SerializeField] PlayerInteractor interactor = null;
        [SerializeField] AnimacionProtagonista anim = null;
        [SerializeField] TrailRenderer[] estelas = null;
        [SerializeField] ParticleSystem viento = null;
        [SerializeField] AudioSource sonido = null;
        [SerializeField] Material particulas = null;
        [SerializeField] string musica = "descenso";
        [SerializeField] float arranque = 4f;
        [SerializeField] float velocidadMaxima = 13f;
        [SerializeField] float margen = 1.3f;

        /// <summary>Las pruebas automáticas caminan la bajada; solo la revisión del descenso deja que el viento la lleve.</summary>
        public static bool PermitirEnPruebas;

        readonly List<Vector3> camino = new List<Vector3>();
        readonly List<float> largo = new List<float>();
        bool armado = true;

        public bool Deslizando { get; private set; }
        public int Descensos { get; private set; }
        public float VelocidadMaxima { get; private set; }

        void Start()
        {
            if (anim == null)
                anim = player.GetComponent<AnimacionProtagonista>();
            Trazar();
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
            const int ventana = 5;
            for (int i = 0; i < crudo.Count; i++)
            {
                Vector3 suma = Vector3.zero;
                int c = 0;
                for (int k = -ventana; k <= ventana; k++)
                {
                    int j = Mathf.Clamp(i + k, 0, crudo.Count - 1);
                    suma += crudo[j];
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
            if (player.Guiada)
                return;
            if (player.AutomationActive && !PermitirEnPruebas)
                return;
            Vector3 inicio = En(arranque, out Vector3 t);
            Vector3 d = player.transform.position - inicio;
            float plano = new Vector2(d.x, d.z).magnitude;
            if (plano > 9f)
                armado = true;
            // Empieza cuando entra en la bajada andando cuesta abajo.
            Vector3 v = player.GetComponent<CharacterController>().velocity;
            Vector3 tPlano = new Vector3(t.x, 0f, t.z).normalized;
            if (armado && plano < 2.6f && Mathf.Abs(d.y) < 2f && Vector3.Dot(new Vector3(v.x, 0f, v.z), tPlano) > 0.8f)
                StartCoroutine(Deslizar());
        }

        IEnumerator Deslizar()
        {
            Deslizando = true;
            armado = false;
            Descensos++;
            VelocidadMaxima = 0f;
            player.Guiar(true);
            interactor.Suspended = true;
            anim.Poner(AnimacionProtagonista.Postura.Deslizar);
            MusicaDeZona.Pausada = true;
            AudioDirector.Music(musica);
            AudioDirector.Sfx("rafaga", 0.8f);
            LightBurst.Spawn(player.transform.position + Vector3.up, new Color(0.75f, 0.86f, 1f), particulas, burstCount: 36, speed: 4f, size: 0.14f, lifetime: 1.2f, radius: 0.6f);

            float s = arranque, v = Mathf.Max(player.HorizontalSpeed, 3f), lado = 0f, inclina = 0f;
            Vector3 pos = player.transform.position;
            Quaternion giro = player.transform.rotation;
            while (s < Total - 0.05f)
            {
                float dt = Time.deltaTime;
                Vector3 centro = En(s, out Vector3 tan);
                En(s + 4f, out Vector3 tanLejos);
                float curva = Vector3.Angle(new Vector3(tan.x, 0f, tan.z), new Vector3(tanLejos.x, 0f, tanLejos.z));
                float giroSigno = Mathf.Sign(Vector3.Cross(tan, tanLejos).y);
                float pendiente = -tan.y / Mathf.Max(new Vector2(tan.x, tan.z).magnitude, 0.2f);
                float meta = Mathf.Clamp(4.5f + pendiente * 26f, 5f, velocidadMaxima) * Mathf.Lerp(1f, 0.7f, Mathf.InverseLerp(20f, 60f, curva));
                if (Total - s < 8f)
                    meta = Mathf.Lerp(2.5f, meta, (Total - s) / 8f);
                v = Mathf.MoveTowards(v, meta, (meta > v ? 4.5f : 7f) * dt);
                VelocidadMaxima = Mathf.Max(VelocidadMaxima, v);
                s += v * dt;

                // El jugador se inclina a un lado y a otro, sin salirse del camino.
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
                player.VelocidadGuiada(tan * v);

                inclina = Mathf.Lerp(inclina, Mathf.Clamp(entrada.x * 0.8f + giroSigno * curva / 70f, -1f, 1f), 1f - Mathf.Exp(-5f * dt));
                anim.Inclinacion = inclina;
                float yaw = Mathf.Atan2(tan.x, tan.z) * Mathf.Rad2Deg;
                OrbitCameraInput.Instancia?.Guiar(yaw, 14f, 9f * v / velocidadMaxima, 1.4f, 2.4f);
                Efectos(true, v / velocidadMaxima);
                yield return null;
            }

            // Abajo: se pone en pie y vuelve a ser suya.
            anim.Inclinacion = 0f;
            anim.Poner(AnimacionProtagonista.Postura.Normal);
            OrbitCameraInput.Instancia?.Soltar();
            Efectos(false, 0f);
            yield return new WaitForSeconds(0.35f);
            player.Guiar(false);
            interactor.Suspended = false;
            Deslizando = false;
            // La música del descenso sigue un poco más y luego vuelve la de la zona.
            yield return new WaitForSeconds(7f);
            MusicaDeZona.Pausada = false;
        }

        /// <summary>Altura del suelo bajo el punto, sin tomar por suelo lo que está muy por encima del camino.</summary>
        float Suelo(Vector3 p, float camino)
        {
            float mejor = float.NegativeInfinity;
            foreach (RaycastHit h in Physics.RaycastAll(p + Vector3.up * 2.5f, Vector3.down, 7f, ~0, QueryTriggerInteraction.Ignore))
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
